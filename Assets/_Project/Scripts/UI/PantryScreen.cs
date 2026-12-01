using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RecipeGen.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The pantry management screen (report 3.1.5 and 5.4.2).
// One shared filter (keyword + any number of categories) applies to both lists.
// Left: every supported ingredient, with quick Add buttons.
// Right: what the user has, with editable quantities and Remove buttons.
public class PantryScreen : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private DataLoader bootstrap;
    [SerializeField] private PantryManager pantryManager;

    [Header("Browser (left)")]
    [SerializeField] private TMP_InputField searchInput;
    [SerializeField] private Transform categoryToggleContainer;
    [SerializeField] private CategoryToggle categoryTogglePrefab;
    [SerializeField] private Button clearCategoriesButton;
    [SerializeField] private Transform browserContent;
    [SerializeField] private IngredientBrowserRow browserRowPrefab;
    [SerializeField] private TMP_Text resultCountText;

    [Header("Pantry (right)")]
    [SerializeField] private Transform pantryContent;
    [SerializeField] private PantryRow pantryRowPrefab;
    [SerializeField] private TMP_Text pantryTitleText;
    [SerializeField] private GameObject emptyPantryMessage;
    [SerializeField] private TMP_Text emptyPantryText;
    [SerializeField] private Button clearPantryButton;
    [SerializeField] private TMP_Text clearPantryLabel;
    [Tooltip("Seconds the button waits for the confirming second click")]
    [SerializeField] private float clearConfirmSeconds = 3f;
    [Tooltip("Text colour while asking for confirmation")]
    [SerializeField] private Color confirmTextColour = new Color(0.8f, 0.1f, 0.1f);
    [Tooltip("Button background while asking for confirmation")]
    [SerializeField] private Color confirmButtonColour = new Color(1f, 0.85f, 0.85f);

    [Header("Defaults")]
    [SerializeField] private float defaultQuantity = 1f;
    [SerializeField] private Unit defaultUnit = Unit.Portion;

    // Ticked categories. Empty means "no category filter", so everything shows.
    private readonly HashSet<string> selectedCategories = new HashSet<string>();
    private readonly List<CategoryToggle> categoryToggles = new List<CategoryToggle>();
    private Coroutine clearConfirmRoutine;   // running while the Clear pantry button is waiting for confirmation
    private const string ClearPantryText = "Clear pantry";
    private Color normalTextColour;      // remembered so the button can go back to how it was designed
    private Color normalButtonColour;
    private Image clearPantryImage;

    private UserPantry Pantry => pantryManager.Pantry;
    private IngredientDatabase Database => bootstrap.Database;

    private void Start()
    {
        if (Database == null)
        {
            Debug.LogError("PantryScreen: ingredient database not loaded.");
            return;
        }

        BuildCategoryToggles();

        searchInput.onValueChanged.AddListener(_ => RefreshAll());
        if (clearCategoriesButton != null) clearCategoriesButton.onClick.AddListener(ClearFilters);
        if (clearPantryButton != null)
        {
            clearPantryButton.onClick.AddListener(OnClearPantryClicked);
            clearPantryImage = clearPantryButton.targetGraphic as Image;
            if (clearPantryImage != null) normalButtonColour = clearPantryImage.color;
        }
        if (clearPantryLabel != null) normalTextColour = clearPantryLabel.color;
        Pantry.Changed += RefreshAll;

        RefreshAll();
    }

    private void OnDestroy()
    {
        if (pantryManager != null) Pantry.Changed -= RefreshAll;
    }

    private void RefreshAll()
    {
        RefreshBrowser();
        RefreshPantry();
    }

    // ---------- Left: category filter ----------

    private void BuildCategoryToggles()
    {
        ClearChildren(categoryToggleContainer);
        foreach (var category in Database.Categories)
        {
            var toggle = Instantiate(categoryTogglePrefab, categoryToggleContainer);
            toggle.Bind(category, FormatCategoryName(category), OnCategoryToggled);
            categoryToggles.Add(toggle);
        }
    }

    private void OnCategoryToggled(string category, bool isOn)
    {
        if (isOn) selectedCategories.Add(category);
        else selectedCategories.Remove(category);
        RefreshAll();
    }

    // Resets the search box and every category tickbox, then refreshes the list once.
    private void ClearFilters()
    {
        if (selectedCategories.Count == 0 && searchInput.text.Length == 0) return;

        searchInput.SetTextWithoutNotify("");
        foreach (var toggle in categoryToggles) toggle.SetOffWithoutNotify();
        selectedCategories.Clear();

        RefreshAll();
    }

    // ---------- Shared filter ----------

    private bool IsFiltering => selectedCategories.Count > 0 || searchInput.text.Trim().Length > 0;

    // True if the ingredient passes both the category tickboxes and the search box.
    // Used by both lists, so they always filter the same way.
    private bool MatchesFilters(Ingredient ingredient)
    {
        if (selectedCategories.Count > 0 && !selectedCategories.Contains(ingredient.Category))
            return false;

        string search = searchInput.text.Trim();
        return search.Length == 0 ||
               ingredient.Name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // ---------- Left: ingredient browser ----------

    private void RefreshBrowser()
    {
        ClearChildren(browserContent);

        var matches = FilteredIngredients().ToList();
        foreach (var ingredient in matches)
        {
            var row = Instantiate(browserRowPrefab, browserContent);
            row.Bind(ingredient, Pantry.Contains(ingredient), AddToPantry);
        }

        string count = matches.Count == 1 ? "1 ingredient" : $"{matches.Count} ingredients";
        resultCountText.text = selectedCategories.Count == 0
            ? $"{count} (all categories)"
            : $"{count} in {string.Join(", ", selectedCategories.OrderBy(c => c).Select(FormatCategoryName))}";
    }

    private IEnumerable<Ingredient> FilteredIngredients() =>
        Database.All.Where(MatchesFilters).OrderBy(i => i.Name);

    private void AddToPantry(Ingredient ingredient)
    {
        if (!Pantry.Contains(ingredient))
            Pantry.AddIngredient(ingredient, defaultQuantity, defaultUnit);   // Changed fires, both lists refresh, and it saves
    }

    // ---------- Right: the user's pantry ----------

    private void RefreshPantry()
    {
        ClearChildren(pantryContent);

        var items = Pantry.Items
            .Where(i => MatchesFilters(i.Ingredient))
            .OrderBy(i => i.Ingredient.Name, System.StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var item in items)
        {
            var row = Instantiate(pantryRowPrefab, pantryContent);
            row.Bind(item, (ing, qty, unit) => Pantry.SetAmount(ing, qty, unit), ing => Pantry.RemoveIngredient(ing));
        }

        // "My pantry (12)" normally, "My pantry (3 of 12)" while a filter hides some items.
        pantryTitleText.text = IsFiltering
            ? $"My pantry ({items.Count} of {Pantry.Count})"
            : $"My pantry ({Pantry.Count})";

        // Nothing to clear when the pantry is empty. Any pending confirmation is cancelled on every refresh,
        // so the count shown in "Remove all N items?" can never be out of date.
        ResetClearButton();
        if (clearPantryButton != null) clearPantryButton.interactable = Pantry.Count > 0;

        // Two different empty states: nothing in the pantry, or nothing matching the filter.
        bool showMessage = items.Count == 0;
        emptyPantryMessage.SetActive(showMessage);
        if (showMessage && emptyPantryText != null)
        {
            emptyPantryText.text = Pantry.Count == 0
                ? "Your pantry is empty. Add ingredients from the list on the left."
                : "Nothing in your pantry matches these filters.";
        }
    }

    // ---------- Clear pantry (two-click confirm) ----------

    // First click asks for confirmation; a second click within a few seconds clears everything.
    // Clearing can't be undone, so one stray click shouldn't be enough (Nielsen: error prevention).
    private void OnClearPantryClicked()
    {
        if (clearConfirmRoutine == null)
        {
            clearConfirmRoutine = StartCoroutine(WaitForClearConfirm());
            return;
        }

        ResetClearButton();
        Pantry.Clear();   // Changed fires: both lists refresh and the empty pantry is saved
    }

    private IEnumerator WaitForClearConfirm()
    {
        clearPantryLabel.text = Pantry.Count == 1 ? "Remove 1 item?" : $"Remove all {Pantry.Count} items?";
        SetClearButtonColours(confirmTextColour, confirmButtonColour);

        yield return new WaitForSeconds(clearConfirmSeconds);

        clearConfirmRoutine = null;
        clearPantryLabel.text = ClearPantryText;
        SetClearButtonColours(normalTextColour, normalButtonColour);
    }

    private void ResetClearButton()
    {
        if (clearConfirmRoutine != null) StopCoroutine(clearConfirmRoutine);
        clearConfirmRoutine = null;
        if (clearPantryLabel != null) clearPantryLabel.text = ClearPantryText;
        SetClearButtonColours(normalTextColour, normalButtonColour);
    }

    private void SetClearButtonColours(Color text, Color background)
    {
        if (clearPantryLabel != null) clearPantryLabel.color = text;
        if (clearPantryImage != null) clearPantryImage.color = background;
    }

    // ---------- Helpers ----------

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    // "fish/seafood" -> "Fish/seafood"
    public static string FormatCategoryName(string category) =>
        string.IsNullOrEmpty(category) ? category : char.ToUpper(category[0]) + category.Substring(1);
}
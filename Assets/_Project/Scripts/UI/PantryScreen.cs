using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RecipeGen.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The pantry management screen (report 3.1.5 and 5.4.2).
// One shared filter (keyword + any number of categories) applies to both lists.
// right: every supported ingredient, with quick Add buttons.
// left: what the user has, with editable quantities and Remove buttons.
public class PantryScreen : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private DataLoader bootstrap;
    [SerializeField] private PantryManager pantryManager;

    [Header("Browser (right)")]
    [SerializeField] private TMP_InputField searchInput;
    [SerializeField] private Transform categoryToggleContainer;
    [SerializeField] private CategoryToggle categoryTogglePrefab;
    [SerializeField] private Button clearCategoriesButton;
    [SerializeField] private Accordion categoryAccordion;
    [SerializeField] private Transform browserContent;
    [SerializeField] private IngredientBrowserRow browserRowPrefab;
    [SerializeField] private TMP_Text resultCountText;

    [Header("Pantry (left)")]
    [SerializeField] private Transform pantryContent;
    [SerializeField] private PantryRow pantryRowPrefab;
    [SerializeField] private TMP_Text pantryTitleText;
    [SerializeField] private GameObject emptyPantryMessage;
    [SerializeField] private TMP_Text emptyPantryText;
    [SerializeField] private Button clearPantryButton;
    [SerializeField] private TMP_Text clearPantryLabel;
    [Tooltip("Seconds the button waits for the confirming second click")]
    [SerializeField] private float clearConfirmSeconds = 3f;

    [Header("Defaults")]
    [SerializeField] private float defaultQuantity = 1f;
    [SerializeField] private Unit defaultUnit = Unit.Portion;

    // Ticked categories. Empty means "no category filter", so everything shows.
    private readonly HashSet<string> selectedCategories = new HashSet<string>();
    private readonly List<CategoryToggle> categoryToggles = new List<CategoryToggle>();
    private Coroutine clearConfirmRoutine;   // running while the Clear pantry button is waiting for confirmation
    private const string ClearPantryText = "Clear pantry";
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

        //categories to filter per report section 5.1.2
        BuildCategoryToggles(); //checks how many categories loaded and creates the ui elements

        searchInput.onValueChanged.AddListener(_ => RefreshAll()); //'listens' to the search bar in the filter panel
        if (clearCategoriesButton != null) clearCategoriesButton.onClick.AddListener(ClearFilters); 
        if (clearPantryButton != null)
        {
            clearPantryButton.onClick.AddListener(OnClearPantryClicked);
            clearPantryImage = clearPantryButton.targetGraphic as Image;
        }
        Pantry.Changed += RefreshAll; //assign a method that gets called whenver action is invoked

        RefreshAll();
    }

    private void OnDestroy()
    {
        if (pantryManager != null) Pantry.Changed -= RefreshAll; //clear method assignment to action
    }

    private void RefreshAll()
    {
        RefreshBrowser();
        RefreshPantry();
    }

    //category filters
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

    //when ticking a category filter, call this - adds category to tracked list, and refrewshes the pantry and ingredient browser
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

    // Header text on the collapsed category section, so active filters stay visible when it's closed.
    private void UpdateCategorySummary()
    {
        if (categoryAccordion == null) return;

        string summary;
        if (selectedCategories.Count == 0) summary = "All";
        else if (selectedCategories.Count <= 2)
            summary = string.Join(", ", selectedCategories.OrderBy(c => c).Select(FormatCategoryName));
        else summary = $"{selectedCategories.Count} selected";

        categoryAccordion.SetSummary(summary);
    }

    //filter
    private bool IsFiltering => selectedCategories.Count > 0 || searchInput.text.Trim().Length > 0; //if no categories are ticked or search input is emptry, flag 

    // True if the ingredient passes both the category tickboxes and the search box
    // Used by both lists, so they always filter the same way
    private bool MatchesFilters(Ingredient ingredient)
    {
        if (selectedCategories.Count > 0 && !selectedCategories.Contains(ingredient.Category))
            return false;

        string search = searchInput.text.Trim();
        return search.Length == 0 ||
               ingredient.Name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    //supported ingredient browser
    private void RefreshBrowser()
    {
        ClearChildren(browserContent); //clear list of current items

        var matches = FilteredIngredients().ToList(); //read list of current filtered ingredients
        foreach (var ingredient in matches)
        {
            var row = Instantiate(browserRowPrefab, browserContent); //generate the ui element
            row.Bind(ingredient, Pantry.Contains(ingredient), AddToPantry);
        }

        UpdateCategorySummary(); //update the messaging for filter selection

        string count = matches.Count == 1 ? "1 ingredient" : $"{matches.Count} ingredients";
        resultCountText.text = selectedCategories.Count == 0 // update the result count text
            ? $"{count} (all categories)"
            : $"{count} in {string.Join(", ", selectedCategories.OrderBy(c => c).Select(FormatCategoryName))}";
    }

    private IEnumerable<Ingredient> FilteredIngredients() =>
        Database.All.Where(MatchesFilters).OrderBy(i => i.Name); //store a list of all ingredients that match the current filter

    private void AddToPantry(Ingredient ingredient)
    {
        if (!Pantry.Contains(ingredient))
            Pantry.AddIngredient(ingredient, defaultQuantity, defaultUnit);   // Changed fires, both lists refresh, and it saves
    }

    //pantry browser  - this works mostly the same as the ingredient browser, but we check the pantry ingredients, instead of the supported ingredients
    private void RefreshPantry()
    {
        ClearChildren(pantryContent);

        var items = Pantry.Items
            .Where(i => MatchesFilters(i.Ingredient))
            .OrderBy(i => i.Ingredient.Category)
            .ThenBy(i => i.Ingredient.Name)
            .ToList();

        foreach (var item in items)
        {
            var row = Instantiate(pantryRowPrefab, pantryContent);
            row.Bind(item, (ing, qty, unit) => Pantry.SetAmount(ing, qty, unit), ing => Pantry.RemoveIngredient(ing));
        }

        // if we have no filter show 'my pantry n', if we are filtering show 'my pantry n of t'
        pantryTitleText.text = IsFiltering
            ? $"My pantry ({items.Count} of {Pantry.Count})"
            : $"My pantry ({Pantry.Count})";

        // Nothing to clear when the pantry is empty. Any pending confirmation is cancelled on every refresh,
        // so the count shown in "Remove all n items?" can never be out of date.
        ResetClearButton();
        if (clearPantryButton != null) clearPantryButton.interactable = Pantry.Count > 0;

        // Two different empty states - nothing in the pantry, or nothing matching the filter.
        bool showMessage = items.Count == 0;
        emptyPantryMessage.SetActive(showMessage);
        if (showMessage && emptyPantryText != null)
        {
            emptyPantryText.text = Pantry.Count == 0
                ? "Your pantry is empty. Add ingredients from the list on the left."
                : "No ingredients match these filters.";
        }
    }

    // First click asks for confirmation - a second click within a few seconds clears everything. Clearing can't be undone, so one stray click shouldn't be enough 
    private void OnClearPantryClicked()
    {
        if (clearConfirmRoutine == null)
        {
            clearConfirmRoutine = StartCoroutine(WaitForClearConfirm());
            return;
        }

        ResetClearButton();
        Pantry.Clear();   // changed fires - both lists refresh and the empty pantry is saved
    }

    private IEnumerator WaitForClearConfirm()
    {
        clearPantryLabel.text = Pantry.Count == 1 ? "Remove 1 item?" : $"Remove all {Pantry.Count} items?";
        SetClearButtonConfirming(true);

        yield return new WaitForSeconds(clearConfirmSeconds);

        clearConfirmRoutine = null;
        clearPantryLabel.text = ClearPantryText;
        SetClearButtonConfirming(false);
    }

    private void ResetClearButton()
    {
        if (clearConfirmRoutine != null) StopCoroutine(clearConfirmRoutine);
        clearConfirmRoutine = null;
        if (clearPantryLabel != null) clearPantryLabel.text = ClearPantryText;
        SetClearButtonConfirming(false);
    }

    // Confirming - the current theme's danger colours. Not confirming: hand back to each ui element,
    // so the button always returns to the right colour for whichever theme is active.
    private void SetClearButtonConfirming(bool confirming)
    {
        var theme = ThemeManager.Current;
        if (confirming && theme != null)
        {
            if (clearPantryLabel != null) clearPantryLabel.color = theme.Get(ThemeRole.Danger);
            if (clearPantryImage != null) clearPantryImage.color = theme.Get(ThemeRole.DangerBackground);
            return;
        }

        RestoreThemeColour(clearPantryLabel);
        RestoreThemeColour(clearPantryImage);
    }

    private static void RestoreThemeColour(Component target)
    {
        if (target != null && target.TryGetComponent(out ThemedUIElement themed)) themed.Apply();
    }

    
    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    // clean the category name by capitalising first letter 
    public static string FormatCategoryName(string category) =>
        string.IsNullOrEmpty(category) ? category : char.ToUpper(category[0]) + category.Substring(1);
}
using System.Collections.Generic;
using System.Linq;
using RecipeGen.Core;
using TMPro;
using UnityEngine;

// The pantry management screen (report 3.1.5 and 5.4.2).
// Left: every supported ingredient, filterable by keyword and category, with quick Add buttons.
// Right: what the user has, with editable quantities and Remove buttons.
public class PantryScreen : MonoBehaviour
{
    private const string AllCategories = "All categories";

    [Header("Data")]
    [SerializeField] private DataLoader bootstrap;
    [SerializeField] private PantryManager pantryManager;

    [Header("Browser (left)")]
    [SerializeField] private TMP_InputField searchInput;
    [SerializeField] private TMP_Dropdown categoryDropdown;
    [SerializeField] private Transform browserContent;
    [SerializeField] private IngredientBrowserRow browserRowPrefab;
    [SerializeField] private TMP_Text resultCountText;

    [Header("Pantry (right)")]
    [SerializeField] private Transform pantryContent;
    [SerializeField] private PantryRow pantryRowPrefab;
    [SerializeField] private TMP_Text pantryTitleText;
    [SerializeField] private GameObject emptyPantryMessage;

    [Header("Defaults")]
    [SerializeField] private float defaultQuantity = 1f;
    [SerializeField] private Unit defaultUnit = Unit.Portion;

    private List<string> categoryOptions;
    private UserPantry Pantry => pantryManager.Pantry;
    private IngredientDatabase Database => bootstrap.Database;

    private void Start()
    {
        if (Database == null)
        {
            Debug.LogError("PantryScreen: ingredient database not loaded.");
            return;
        }

        // Category filter: "All categories" first, then each dataset category.
        categoryOptions = new List<string> { AllCategories };
        categoryOptions.AddRange(Database.Categories);
        categoryDropdown.ClearOptions();
        categoryDropdown.AddOptions(categoryOptions.Select(PrettyCategory).ToList());

        searchInput.onValueChanged.AddListener(_ => RefreshBrowser());
        categoryDropdown.onValueChanged.AddListener(_ => RefreshBrowser());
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

        resultCountText.text = matches.Count == 1 ? "1 ingredient" : $"{matches.Count} ingredients";
    }

    private IEnumerable<Ingredient> FilteredIngredients()
    {
        string search = searchInput.text.Trim();
        string category = categoryOptions[categoryDropdown.value];

        return Database.All
            .Where(i => category == AllCategories || i.Category == category)
            .Where(i => search.Length == 0 ||
                        i.Name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0)
            .OrderBy(i => i.Name);
    }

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
            .OrderBy(i => i.Ingredient.Category)
            .ThenBy(i => i.Ingredient.Name);

        foreach (var item in items)
        {
            var row = Instantiate(pantryRowPrefab, pantryContent);
            row.Bind(item, (ing, qty, unit) => Pantry.SetAmount(ing, qty, unit), ing => Pantry.RemoveIngredient(ing) );
        }

        pantryTitleText.text = $"My pantry ({Pantry.Count})";
        emptyPantryMessage.SetActive(Pantry.Count == 0);
    }

    // ---------- Helpers ----------

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    // "fish/seafood" -> "Fish/seafood"
    public static string PrettyCategory(string category) =>
        string.IsNullOrEmpty(category) ? category : char.ToUpper(category[0]) + category.Substring(1);
}
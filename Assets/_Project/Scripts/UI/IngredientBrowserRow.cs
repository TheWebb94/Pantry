using System;
using RecipeGen.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One row in the "all ingredients" list: name, category and an Add button.
// Lives on the IngredientBrowserRow prefab.
public class IngredientBrowserRow : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text categoryText;
    [SerializeField] private Button addButton;
    [SerializeField] private TMP_Text addButtonLabel;

    private Ingredient ingredient;
    private Action<Ingredient> onAdd;

    public void Bind(Ingredient ingredient, bool alreadyInPantry, Action<Ingredient> onAdd)
    {
        this.ingredient = ingredient;
        this.onAdd = onAdd;

        nameText.text = ingredient.Name;
        categoryText.text = PantryScreen.FormatCategoryName(ingredient.Category);

        // already owned -  show it, but stop it being added twice per report 5.4.2 quick add
        addButton.interactable = !alreadyInPantry;
        addButtonLabel.text = alreadyInPantry ? "In pantry" : "Add";
    }

    private void Awake() => addButton.onClick.AddListener(() => onAdd?.Invoke(ingredient));
}
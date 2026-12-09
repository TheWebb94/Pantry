using System;
using System.Linq;
using RecipeGen.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One row in the "my pantry" list - name, editable quantity, unit and a remove button
public class PantryRow : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_InputField quantityInput;
    [SerializeField] private TMP_Dropdown unitDropdown;
    [SerializeField] private Button removeButton;
    [SerializeField] private TMP_Text categoryText;

    // Dropdown option i corresponds to Units[i]. Built from the enum so it stays correct if units are added.
    private static readonly Unit[] Units = (Unit[])Enum.GetValues(typeof(Unit));

    private PantryItem item;
    private Action<Ingredient, float, Unit> onChange;
    private Action<Ingredient> onRemove;

    private void Awake()
    {
        //reset unit options
        unitDropdown.ClearOptions(); 
        unitDropdown.AddOptions(Units.Select(UnitLabel).ToList());

        //listen to quantity entry - quantity value isnt actually used yet
        quantityInput.contentType = TMP_InputField.ContentType.DecimalNumber;
        quantityInput.onEndEdit.AddListener(_ => SubmitChange());
        unitDropdown.onValueChanged.AddListener(_ => SubmitChange());
        removeButton.onClick.AddListener(() => onRemove?.Invoke(item.Ingredient));
    }

    public void Bind(PantryItem item, Action<Ingredient, float, Unit> onChange, Action<Ingredient> onRemove)
    {
        this.item = item;
        this.onChange = onChange;
        this.onRemove = onRemove;

        nameText.text = item.Ingredient.Name;
        // setWithoutNotify fill in the values without firing the change events.
        quantityInput.SetTextWithoutNotify(item.Quantity.ToString("0.##"));
        unitDropdown.SetValueWithoutNotify(Array.IndexOf(Units, item.Unit));
        categoryText.text = PantryScreen.FormatCategoryName(item.Ingredient.Category); //formats the category name to make cleaner - capitalising first letter
    }

    private void SubmitChange()
    {
        if (item == null) return;

        // Invalid or zero input - put the old value back rather than storing invalid entry
        if (!float.TryParse(quantityInput.text, out float quantity) || quantity <= 0)
        {
            quantityInput.SetTextWithoutNotify(item.Quantity.ToString("0.##"));
            return;
        }

        var unit = Units[unitDropdown.value];
        if (Mathf.Approximately(quantity, item.Quantity) && unit == item.Unit) return;

        onChange?.Invoke(item.Ingredient, quantity, unit);
    }

    public static string UnitLabel(Unit unit)
    {
        switch (unit)
        {
            case Unit.Gram: return "g";
            case Unit.Millilitre: return "ml";
            case Unit.Portion: return "portions";
            default: return unit.ToString();
        }
    }
}
using System.Linq;
using TMPro;
using UnityEngine;

// A dropdown that lists the themes and switches between them
[RequireComponent(typeof(TMP_Dropdown))]
public class ThemeSelector : MonoBehaviour
{
    private void Start()
    {
        var dropdown = GetComponent<TMP_Dropdown>();
        dropdown.ClearOptions();
        dropdown.AddOptions(Themes.All.Select(t => t.Name).ToList());
        dropdown.SetValueWithoutNotify(ThemeManager.CurrentIndex);
        dropdown.onValueChanged.AddListener(ThemeManager.SetTheme);
    }
}
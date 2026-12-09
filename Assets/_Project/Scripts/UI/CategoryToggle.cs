using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
 
// One tickbox in the category filter that lives on the CategoryToggle prefab.
public class CategoryToggle : MonoBehaviour
{
    [SerializeField] private Toggle toggle;
    [SerializeField] private TMP_Text label;
 
    public string Category { get; private set; }
    public bool IsOn => toggle.isOn;
 
    public void Bind(string category, string displayName, Action<string, bool> onChanged)
    {
        Category = category;
        label.text = displayName;
        toggle.SetIsOnWithoutNotify(false);
        toggle.onValueChanged.RemoveAllListeners();
        toggle.onValueChanged.AddListener(isOn => onChanged?.Invoke(category, isOn));
    }
    
    public void SetOffWithoutNotify() => toggle.SetIsOnWithoutNotify(false);
}
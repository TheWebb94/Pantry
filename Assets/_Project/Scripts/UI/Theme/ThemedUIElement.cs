using UnityEngine;
using UnityEngine.UI;

// Colours this Image or text tmp text from the current theme.
// Works on anything that is a graphic (image, text etc)
// rows spawned at runtime pick up the current theme as soon as they're enabled
[RequireComponent(typeof(Graphic))]
public class ThemedUIElement : MonoBehaviour
{
    [SerializeField] private ThemeRole role = ThemeRole.Panel;
   
    private Graphic graphic;

    private void OnEnable()
    {
        graphic = GetComponent<Graphic>();
        ThemeManager.ThemeChanged += OnThemeChanged; //add onThemeChanged method to themeChanged action
        Apply();
    }

    // Always unassign - a destroyed row must not stay attached to a static event.
    private void OnDisable() => ThemeManager.ThemeChanged -= OnThemeChanged;

    private void OnThemeChanged(ThemeColours theme) => Apply(); //listens for themechanged action, and apply new colours to ui elements with this script

    // Public so other scripts can restore the theme colour after temporarily changing it.
    public void Apply()
    {
        if (graphic == null) return;
        var colour = ThemeManager.Current.Get(role);
        graphic.color = colour;
    }
}
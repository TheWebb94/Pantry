using System;
using UnityEngine;

// Keeps track of the current theme, saves the choice, and announces changes.
// It's a static class: no GameObject needed, and any script can call ThemeManager.SetTheme(...).
public static class ThemeManager
{
    private const string PrefKey = "theme";

    public static ThemeColours Current { get; private set; } = Themes.All[0];
    public static int CurrentIndex { get; private set; }

    // Every ThemedUIElement listens to this and recolours itself.
    public static event Action<ThemeColours> ThemeChanged;

    // Unity runs this automatically before the first scene loads, so the saved theme is in place
    // before any UI appears. (PlayerPrefs can't be read any earlier than this.)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadSavedTheme()
    {
        string saved = PlayerPrefs.GetString(PrefKey, Themes.All[0].Name);
        int index = Array.FindIndex(Themes.All, t => t.Name == saved);
        Apply(Mathf.Max(0, index), save: false);
    }

    public static void SetTheme(int index)
    {
        if (index < 0 || index >= Themes.All.Length || index == CurrentIndex) return;
        Apply(index, save: true);
    }

    private static void Apply(int index, bool save)
    {
        CurrentIndex = index;
        Current = Themes.All[index];

        // Saved by name, so reordering Themes.All later doesn't swap people's theme.
        if (save)
        {
            PlayerPrefs.SetString(PrefKey, Current.Name);
            PlayerPrefs.Save();
        }

        ThemeChanged?.Invoke(Current);
    }
}
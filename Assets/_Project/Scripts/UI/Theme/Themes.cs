using UnityEngine;

// The colour roles in the UI - elements ask for a role, never a specific colour
public enum ThemeRole
{
    Background,   // behind everything
    Panel,        // panels, rows, inputs
    Border,       // dividers, tickbox outlines, scrollbar handles
    Text,         // names, titles
    MutedText,    // categories, counts, placeholders
    Primary,      // Add buttons
    PrimaryText,    // text on top of a primary coloured image
    Danger,       // remove/clear pantry buttons
    DangerBackground // danger bacground
}

// One complete theme 
public sealed class ThemeColours
{
    public readonly string Name;
    public readonly Color Background, Panel, Border, Text, MutedText, Primary, OnPrimary, Danger,  DangerBackground;

    public ThemeColours(string name, string background, string panel, string border, string text,
                        string mutedText, string primary, string onPrimary, string danger, string  dangerBackground)
    {
        Name = name;
        Background = Hex(background);
        Panel = Hex(panel);
        Border = Hex(border);
        Text = Hex(text);
        MutedText = Hex(mutedText);
        Primary = Hex(primary);
        OnPrimary = Hex(onPrimary);
        Danger = Hex(danger);
        DangerBackground = Hex(dangerBackground);
    }

    //all UI elements that need colouring will be given a role - they then use this getter to work out what colour it should be depending on the selected theme
    public Color Get(ThemeRole role)
    {
        switch (role)
        {
            case ThemeRole.Background:    return Background;
            case ThemeRole.Panel:         return Panel;
            case ThemeRole.Border:        return Border;
            case ThemeRole.Text:          return Text;
            case ThemeRole.MutedText:     return MutedText;
            case ThemeRole.Primary:       return Primary;
            case ThemeRole.PrimaryText:     return OnPrimary;
            case ThemeRole.Danger:        return Danger;
            case ThemeRole.DangerBackground: return DangerBackground;
            default:                      return Color.magenta;   // bold colour to spot any missed components
        }
    }

    // Bright magenta if a hex code is mistyped, so the mistake is easy to spot.
    private static Color Hex(string hex) =>
        ColorUtility.TryParseHtmlString(hex, out var colour) ? colour : Color.magenta;
}

// All the themes in the app, default is light - these hold the colour values for each theme hardcoded - 
public static class Themes
{
    public static readonly ThemeColours Light =
        new ThemeColours("Light",               "#F6F1E0", "#FFFFFF", "#E6DED2", "#2B2925", "#7A736A", "#3E7B57", "#FFFFFF", "#B8412F", "#F8E8E5");

    public static readonly ThemeColours Dark =
        new ThemeColours("Dark",                "#1C1A18", "#2A2724", "#3F3A35", "#F2EDE4", "#A9A196", "#7CC49A", "#14261B", "#F08A78", "#442B27");
    
    // Colours based on the Okabe-Ito palette https://vizcept.com/blog/okabe-ito-palette-guide
    public static readonly ThemeColours ColourBlind =
        new ThemeColours("Colour-blind safe",   "#F6F1E0", "#FFFFFF", "#E6DED2", "#2B2925", "#6B655D", "#0072B2", "#FFFFFF", "#D55E00", "#FBE9DC");
   
    public static readonly ThemeColours[] All = { Light, Dark, ColourBlind };
}
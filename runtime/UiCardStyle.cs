using Godot;

namespace MaxGodotUI;

/// <summary>Shared type and color settings for the portrait card template.</summary>
[GlobalClass]
public partial class UiCardStyle : UiStyles
{
    [Export] public Font? HeadingFont { get; set; }
    [Export] public Color Ink { get; set; } = Colors.Black;
    [Export] public Color Paper { get; set; } = Colors.White;
    [Export] public Color Trim { get; set; } = Colors.Gray;
    [Export] public Color Rivet { get; set; } = Colors.Silver;
    [Export] public Color GildedTrim { get; set; } = Colors.SaddleBrown;
    [Export] public Color MutedPaper { get; set; } = Colors.LightGray;
    [Export] public Color MutedArt { get; set; } = new(.6f, .6f, .6f, .75f);

    internal void Heading(Label label, bool outlined)
    {
        if (HeadingFont != null) label.AddThemeFontOverride("font", HeadingFont);
        label.AddThemeColorOverride("font_outline_color", Ink);
        label.AddThemeConstantOverride("outline_size", outlined ? 2 : 0);
        label.AddThemeColorOverride("font_shadow_color", new Color(Ink, outlined ? .92f : .1f));
        label.AddThemeConstantOverride("shadow_offset_x", outlined ? 2 : 0);
        label.AddThemeConstantOverride("shadow_offset_y", outlined ? 2 : 1);
    }
}

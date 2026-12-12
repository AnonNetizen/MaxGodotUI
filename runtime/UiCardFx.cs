using Godot;

namespace MaxGodotUI;

/// <summary>Generic 2D card surface VFX helpers: holographic foil overlay, chromatic glitch distortion, and off-register overlay control.</summary>
[GlobalClass]
public partial class UiCardFx : RefCounted
{
    public static ColorRect AddHoloOverlay(Control parent, Rect2 rect, float intensity = 1.0f, float maskY = 0.51f, bool animate = true)
    {
        var mat = UiShaders.Material("holo_foil_2d");
        mat.SetShaderParameter("intensity", intensity);
        mat.SetShaderParameter("text_box_y", maskY);
        mat.SetShaderParameter("animate", animate ? 1.0f : 0.0f);
        var overlay = new ColorRect
        {
            Name = "HoloOverlay",
            Position = rect.Position,
            Size = rect.Size,
            Color = Colors.White,
            Material = mat,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        parent.AddChild(overlay);
        return overlay;
    }

    public static ShaderMaterial CreateGlitchMaterial(bool animate = true)
    {
        var mat = UiShaders.Material("glitch_shift_2d");
        mat.SetShaderParameter("animate", animate ? 1.0f : 0.0f);
        return mat;
    }

    public static void AddChromaticGhostLabel(
        Control parent,
        string text,
        Rect2 rect,
        int fontSize,
        HorizontalAlignment alignment,
        Font? font = null)
    {
        var cyan = CreateGhostLabel(text, new(rect.Position.X - 3f, rect.Position.Y + 1.5f, rect.Size.X, rect.Size.Y),
            fontSize, new Color("00F0FF", 0.78f), alignment, font);
        var magenta = CreateGhostLabel(text, new(rect.Position.X + 3f, rect.Position.Y - 1.5f, rect.Size.X, rect.Size.Y),
            fontSize, new Color("FF1E6E", 0.78f), alignment, font);
        parent.AddChild(cyan);
        parent.AddChild(magenta);
    }

    private static Label CreateGhostLabel(string text, Rect2 rect, int fontSize, Color color, HorizontalAlignment alignment, Font? font)
    {
        var lbl = new Label
        {
            Position = rect.Position,
            Size = rect.Size,
            Text = text,
            HorizontalAlignment = alignment,
            VerticalAlignment = VerticalAlignment.Center,
            MaxLinesVisible = 1,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        if (font != null) lbl.AddThemeFontOverride("font", font);
        lbl.AddThemeFontSizeOverride("font_size", fontSize);
        lbl.AddThemeColorOverride("font_color", color);
        return lbl;
    }
}

/// <summary>Generic off-register cyan/magenta printing plate overlay with tear bars and corner crop marks.</summary>
[GlobalClass]
public partial class UiGlitchOverlay : Control
{
    [Export] public bool CompactRow { get; set; }

    public UiGlitchOverlay()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        float w = Size.X;
        float h = Size.Y;
        if (CompactRow)
        {
            DrawRect(new Rect2(2f, 3f, w - 5f, h - 5f), new Color("00F0FF", 0.75f), filled: false, width: 2.2f);
            DrawRect(new Rect2(4f, 1f, w - 5f, h - 5f), new Color("FF1E6E", 0.75f), filled: false, width: 2.2f);
            DrawRect(new Rect2(8f, h * 0.24f, 22f, 3f), new Color("00F0FF", 0.85f));
            DrawRect(new Rect2(w - 30f, h * 0.68f, 22f, 3f), new Color("FF1E6E", 0.85f));
            return;
        }

        DrawRect(new Rect2(4f, 6f, w - 10f, h - 10f), new Color("00F0FF", 0.82f), filled: false, width: 3.0f);
        DrawRect(new Rect2(8f, 3f, w - 10f, h - 10f), new Color("FF1E6E", 0.82f), filled: false, width: 3.0f);

        DrawRect(new Rect2(6f, 64f, 88f, 5f), new Color("00F0FF", 0.90f));
        DrawRect(new Rect2(22f, 69f, 56f, 3f), new Color("FF1E6E", 0.85f));
        DrawRect(new Rect2(w - 118f, 128f, 110f, 5f), new Color("FF1E6E", 0.90f));
        DrawRect(new Rect2(w - 94f, 133f, 70f, 3f), new Color("00F0FF", 0.85f));
        DrawRect(new Rect2(14f, 174f, 64f, 4f), new Color("00F0FF", 0.78f));

        DrawRegMark(new(w - 22f, 22f), new Color("FF1E6E", 0.92f));
        DrawRegMark(new(22f, h - 22f), new Color("00F0FF", 0.92f));
    }

    private void DrawRegMark(Vector2 c, Color col)
    {
        DrawArc(c, 7f, 0f, System.MathF.Tau, 16, col, 1.8f, antialiased: true);
        DrawLine(c + new Vector2(-10f, 0f), c + new Vector2(10f, 0f), col, 1.6f, antialiased: true);
        DrawLine(c + new Vector2(0f, -10f), c + new Vector2(0f, 10f), col, 1.6f, antialiased: true);
    }
}

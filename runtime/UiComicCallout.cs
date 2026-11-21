using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Pop-in inked comic starburst + bold tilted callout word driven by caller progress.</summary>
[GlobalClass]
public partial class UiComicCallout : Control
{
    public string Text { get; set; } = "";
    public Color Ink { get; set; } = new(1.0f, 0.30f, 0.28f, 1.0f);
    public Color CoreInk { get; set; } = new(1.0f, 0.85f, 0.26f, 1.0f);
    public Color OutlineInk { get; set; } = new(0.02f, 0.03f, 0.06f, 1.0f);
    public Color ChromaticInkA { get; set; } = Colors.Transparent;
    public Color ChromaticInkB { get; set; } = Colors.Transparent;
    public long Seed { get; set; }
    public float TiltDegrees { get; set; } = -6.0f;
    public int FontSize { get; set; } = 36;
    public Font? DisplayFont { get; set; }
    public float Progress { get; private set; }
    public bool Detailed { get; private set; } = true;

    private Label? label;

    public UiComicCallout()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new(220, 120);
        PivotOffset = Size / 2;
    }

    public void Configure(string text, Color ink, Color coreInk, Color outlineInk, long seed = 0,
        float tiltDegrees = -6.0f, int fontSize = 36, Font? displayFont = null)
    {
        Text = text;
        Ink = ink;
        CoreInk = coreInk;
        OutlineInk = outlineInk;
        Seed = seed;
        TiltDegrees = tiltDegrees;
        FontSize = Math.Max(14, fontSize);
        DisplayFont = displayFont;
        EnsureLabel();
        PivotOffset = Size / 2;
        RotationDegrees = TiltDegrees;
        QueueRedraw();
    }

    public void Sample(float progress, bool detailed = true)
    {
        Progress = Math.Clamp(progress, 0.0f, 1.0f);
        Detailed = detailed;
        PivotOffset = Size / 2;
        float pop;
        if (!detailed) pop = 1.0f;
        else if (Progress < 0.20f)
        {
            float t = UiTimeline.Ease(Progress / 0.20f);
            pop = Mathf.Lerp(0.32f, 1.24f, t);
        }
        else if (Progress < 0.34f)
        {
            float t = (Progress - 0.20f) / 0.14f;
            pop = Mathf.Lerp(1.24f, 0.96f, t);
        }
        else if (Progress < 0.72f)
        {
            pop = Mathf.Lerp(0.96f, 1.02f, (Progress - 0.34f) / 0.38f);
        }
        else
        {
            float t = (Progress - 0.72f) / 0.28f;
            pop = Mathf.Lerp(1.02f, 1.12f, t);
        }
        Scale = Vector2.One * pop;
        float alpha = Progress < 0.70f ? 1.0f : 1.0f - Mathf.Pow((Progress - 0.70f) / 0.30f, 1.7f);
        Modulate = new(1, 1, 1, Math.Clamp(alpha, 0.0f, 1.0f));
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 c = Size / 2;
        float rx = Size.X * 0.46f;
        float ry = Size.Y * 0.44f;

        if (Detailed)
        {
            // Hard black + chromatic Spider-Verse offset starburst shadows.
            if (ChromaticInkB.A > 0.01f)
                Starburst(c + new Vector2(-5, -3), rx * 1.02f, ry * 1.02f, new Color(ChromaticInkB, 0.92f));
            if (ChromaticInkA.A > 0.01f)
                Starburst(c + new Vector2(6, 5), rx * 1.02f, ry * 1.02f, new Color(ChromaticInkA, 0.92f));
            Starburst(c + new Vector2(4, 6), rx, ry, new Color(OutlineInk, 0.92f));
            Starburst(c, rx, ry, OutlineInk);
            Starburst(c, rx * 0.89f, ry * 0.86f, Ink);
            Starburst(c, rx * 0.68f, ry * 0.64f, CoreInk);
            Starburst(c, rx * 0.44f, ry * 0.42f, Colors.White);

            int speckCount = ChromaticInkA.A > 0.01f ? 10 : 6;
            for (int i = 0; i < speckCount; i++)
            {
                float angle = i * Mathf.Tau / speckCount + (Seed % 17) * 0.19f;
                float dist = 0.86f + Progress * 0.34f + (i % 2) * 0.12f;
                Vector2 dot = c + new Vector2(MathF.Cos(angle) * rx * dist, MathF.Sin(angle) * ry * dist);
                float r = i % 2 == 0 ? 4.8f : 3.2f;
                DrawCircle(dot, r + 2.0f, OutlineInk, true, -1, true);
                Color dotCol = ChromaticInkA.A > 0.01f && i % 3 == 1 ? ChromaticInkA
                    : ChromaticInkB.A > 0.01f && i % 3 == 2 ? ChromaticInkB
                    : i % 3 == 0 ? Colors.White : Ink;
                DrawCircle(dot, r, dotCol, true, -1, true);
            }
        }
        else
        {
            DrawColoredPolygon([new(12, 18), new(Size.X - 6, 12), new(Size.X - 14, Size.Y - 14), new(4, Size.Y - 8)], Ink);
        }
    }

    private void Starburst(Vector2 center, float rx, float ry, Color color)
    {
        const int pointsCount = 20;
        var pts = new Vector2[pointsCount];
        for (int i = 0; i < pointsCount; i++)
        {
            float a = i * Mathf.Tau / pointsCount + (Seed % 11) * 0.07f;
            float rScale = i % 2 == 0 ? (i % 4 == 0 ? 1.06f : 0.90f) : 0.56f;
            pts[i] = center + new Vector2(MathF.Cos(a) * rx * rScale, MathF.Sin(a) * ry * rScale);
        }
        DrawColoredPolygon(pts, color);
    }

    private void EnsureLabel()
    {
        if (label == null || !IsInstanceValid(label))
        {
            label = new Label
            {
                Name = "CalloutLabel",
                Position = Vector2.Zero,
                Size = Size,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore,
                AutowrapMode = TextServer.AutowrapMode.Off,
            };
            AddChild(label);
        }
        label.Size = Size;
        label.Text = Text;
        if (DisplayFont != null) label.AddThemeFontOverride("font", DisplayFont);
        label.AddThemeFontSizeOverride("font_size", FontSize);
        label.AddThemeColorOverride("font_color", Colors.White);
        label.AddThemeColorOverride("font_outline_color", OutlineInk);
        label.AddThemeConstantOverride("outline_size", 8);
        label.AddThemeColorOverride("font_shadow_color", OutlineInk);
        label.AddThemeConstantOverride("shadow_offset_x", 3);
        label.AddThemeConstantOverride("shadow_offset_y", 4);
    }
}

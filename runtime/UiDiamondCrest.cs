using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Sculpted rotated diamond jewel crest with obsidian ink rim, gilded filigree wings, and cel-shaded jewel facets.</summary>
[GlobalClass]
public partial class UiDiamondCrest : Control
{
    [Export] public Color JewelColor { get; set; } = new("14E6D2");
    [Export] public Color TrimColor { get; set; } = new("D4A44C");
    [Export] public Color ShellColor { get; set; } = new("130F24");
    [Export] public Color InkColor { get; set; } = new("07050C");
    [Export] public bool ShowWings { get; set; } = true;
    [Export] public bool DrawDiamondSocket { get; set; } = true;

    public UiDiamondCrest()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    public void Configure(Color jewel, Color trim, Color shell, Color ink, bool wings = true, bool socket = true)
    {
        JewelColor = jewel;
        TrimColor = trim;
        ShellColor = shell;
        InkColor = ink;
        ShowWings = wings;
        DrawDiamondSocket = socket;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float w = Size.X, h = Size.Y;
        if (w < 8f || h < 8f) return;
        Vector2 c = Size * 0.5f;
        float r = MathF.Min(w, h) * 0.44f;

        if (ShowWings)
        {
            float wingOut = MathF.Min(w * 0.49f, r * 1.48f);
            Vector2[] lw = [c + new Vector2(-r * 0.72f, -r * 0.34f), c + new Vector2(-wingOut, 0f), c + new Vector2(-r * 0.72f, r * 0.34f)];
            Vector2[] rw = [c + new Vector2(r * 0.72f, -r * 0.34f), c + new Vector2(wingOut, 0f), c + new Vector2(r * 0.72f, r * 0.34f)];
            foreach (var wing in new[] { lw, rw })
            {
                UiVector.DrawPolygonAA(this, wing, TrimColor);
                UiVector.DrawPolylineAA(this, wing, InkColor, MathF.Max(2f, r * 0.10f), closed: true);
            }
        }

        if (!DrawDiamondSocket) return;

        Vector2[] outer = [c + new Vector2(0, -r), c + new Vector2(r, 0), c + new Vector2(0, r), c + new Vector2(-r, 0)];
        DrawSetTransform(new(2f, 3f));
        UiVector.DrawPolygonAA(this, outer, new Color(InkColor, 0.90f));
        DrawSetTransform(Vector2.Zero);

        UiVector.DrawPolygonAA(this, outer, ShellColor);
        UiVector.DrawPolylineAA(this, outer, InkColor, MathF.Max(2.5f, r * 0.14f), closed: true);

        float ri = r * 0.78f;
        Vector2[] rim = [c + new Vector2(0, -ri), c + new Vector2(ri, 0), c + new Vector2(0, ri), c + new Vector2(-ri, 0)];
        UiVector.DrawPolylineAA(this, rim, TrimColor, MathF.Max(1.4f, r * 0.08f), closed: true);

        float rj = r * 0.58f;
        Vector2[] jewel = [c + new Vector2(0, -rj), c + new Vector2(rj, 0), c + new Vector2(0, rj), c + new Vector2(-rj, 0)];
        UiVector.DrawPolygonAA(this, jewel, JewelColor);
        // Cel-shaded top-left highlight & bottom-right deep facet
        UiVector.DrawPolygonAA(this, [c, jewel[0], jewel[3]], JewelColor.Lightened(0.45f));
        UiVector.DrawPolygonAA(this, [c, jewel[1], jewel[2]], JewelColor.Darkened(0.32f));
        UiVector.DrawPolylineAA(this, jewel, InkColor, MathF.Max(1.6f, r * 0.08f), closed: true);
    }
}

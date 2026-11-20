using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Deterministic local geometry; the caller reserves its particle budget with the timeline.</summary>
[GlobalClass]
public partial class UiBurst : Control
{
    public string Shape { get; set; } = "rays";
    public long Seed { get; set; }
    public int Particles { get; set; }
    public float Progress { get; set; }
    public Color Ink { get; set; } = Colors.White;
    public Color OutlineInk { get; set; } = new(0.02f, 0.03f, 0.06f, 1.0f);
    public bool ComicStyle { get; set; }
    public Label? FloatingLabel { get; set; }
    public Vector2 LabelOrigin { get; set; }
    private ShaderMaterial? ripple;

    public void EnableRipple(bool fractured = false)
    {
        if (ripple != null) return;
        ripple = UiShaders.Material("ripple");
        ripple.SetShaderParameter("ink", Ink);
        ripple.SetShaderParameter("fractured", fractured ? 1f : 0f);
        AddChild(new ColorRect { Size = Size, Material = ripple, MouseFilter = MouseFilterEnum.Ignore });
    }

    public void Sample(float progress, bool detailed = true)
    {
        Progress = detailed ? progress : .35f;
        ripple?.SetShaderParameter("progress", progress);
        QueueRedraw();
        Modulate = new(1, 1, 1, 1 - progress * progress);
        if (FloatingLabel != null && detailed)
        {
            FloatingLabel.Position = LabelOrigin - new Vector2(0, (ComicStyle ? 30f : 24f) * UiTimeline.Ease(progress));
            FloatingLabel.PivotOffset = FloatingLabel.Size / 2;
            float pop = ComicStyle
                ? 1f + 0.32f * MathF.Sin(Math.Min(1f, progress * 3.4f) * Mathf.Pi)
                : 1f + 0.12f * MathF.Sin(Math.Min(1f, progress * 3f) * Mathf.Pi);
            FloatingLabel.Scale = Vector2.One * pop;
        }
    }

    public override void _Draw()
    {
        Vector2 c = Size / 2;
        float radiusScale = Math.Min(Size.X, Size.Y) / 180f;
        float r = (16 + 66 * UiTimeline.Ease(Progress)) * radiusScale;
        if (Shape == "cross")
        {
            if (ComicStyle)
            {
                DrawLine(c + new Vector2(-r / 2, 0), c + new Vector2(r / 2, 0), OutlineInk, 8);
                DrawLine(c + new Vector2(0, -r / 2), c + new Vector2(0, r / 2), OutlineInk, 8);
            }
            DrawLine(c + new Vector2(-r / 2, 0), c + new Vector2(r / 2, 0), Ink, 4);
            DrawLine(c + new Vector2(0, -r / 2), c + new Vector2(0, r / 2), Ink, 4);
        }
        else if (Shape == "rays")
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2 n = Vector2.Right.Rotated(Mathf.Pi / 4 + i * Mathf.Pi / 2);
                if (ComicStyle) DrawLine(c + n * r * .65f, c + n * r, OutlineInk, 7, true);
                DrawLine(c + n * r * .65f, c + n * r, Ink, 3, true);
            }
        }
        else if (Shape == "segments")
        {
            for (int i = 0; i < 6; i++)
            {
                if (ComicStyle) DrawArc(c, r, i * Mathf.Tau / 6, (i + .65f) * Mathf.Tau / 6, 8, OutlineInk, 7, true);
                DrawArc(c, r, i * Mathf.Tau / 6, (i + .65f) * Mathf.Tau / 6, 8, Ink, 3, true);
            }
        }
        else
        {
            if (ComicStyle) DrawArc(c, r, 0, Mathf.Tau, 32, OutlineInk, 5.5f, true);
            DrawArc(c, r, 0, Mathf.Tau, 32, Ink, 2, true);
        }
        for (int i = 0; i < Particles; i++)
        {
            float angle = i * 2.39996f + (Seed % 97) * .17f;
            Vector2 n = Vector2.Right.Rotated(angle), point = c + n * r * (1 + i % 3 * .12f);
            if (ComicStyle) DrawCircle(point, 2.8f, new Color(OutlineInk, 1 - Progress), true, -1, true);
            DrawLine(point, point + n * (3 + i % 4), new Color(Ink, 1 - Progress), ComicStyle ? 3 : 2, true);
        }
    }
}

using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Content-free comic print styling parameters for parallax layers and scene props (halftone dots, ink outlines, color grading).</summary>
[GlobalClass]
public partial class ComicLayerStyle : Resource
{
    [Export] public Color InkColor { get; set; } = new("141a4a");
    [Export] public float OutlineWidth { get; set; } = 0f;
    [Export] public float CreaseStrength { get; set; } = 0f;
    [Export] public float CreaseThreshold { get; set; } = 0.18f;
    [Export] public float HalftoneStrength { get; set; } = 0f;
    [Export] public float HighlightDotStrength { get; set; } = 0f;
    [Export] public float ShadowCutoff { get; set; } = 0.54f;
    [Export] public float HighlightCutoff { get; set; } = 0.84f;
    [Export] public float DotPitch { get; set; } = 6.5f;
    [Export] public bool ScreenSpaceDots { get; set; } = true;
    [Export] public float Brightness { get; set; } = 1.0f;
    [Export] public float Saturation { get; set; } = 1.0f;
    [Export] public Color WashColor { get; set; } = new(0.08f, 0.14f, 0.30f, 1.0f);
    [Export] public float WashStrength { get; set; } = 0f;
    [Export] public float PrintOffset { get; set; } = 0f;

    public ShaderMaterial CreateMaterial(Vector2 layerSize)
    {
        var material = UiShaders.Material("comic_layer");
        ApplyTo(material, layerSize);
        return material;
    }

    public void ApplyTo(ShaderMaterial material, Vector2 layerSize)
    {
        material.SetShaderParameter("ink_color", InkColor);
        material.SetShaderParameter("outline_width", Math.Max(0f, OutlineWidth));
        material.SetShaderParameter("crease_strength", Math.Clamp(CreaseStrength, 0f, 1f));
        material.SetShaderParameter("crease_threshold", Math.Clamp(CreaseThreshold, 0.02f, 0.9f));
        material.SetShaderParameter("halftone_strength", Math.Clamp(HalftoneStrength, 0f, 1f));
        material.SetShaderParameter("highlight_dot_strength", Math.Clamp(HighlightDotStrength, 0f, 1f));
        material.SetShaderParameter("shadow_cutoff", Math.Clamp(ShadowCutoff, 0.08f, 0.95f));
        material.SetShaderParameter("highlight_cutoff", Math.Clamp(HighlightCutoff, 0.1f, 0.99f));
        material.SetShaderParameter("dot_pitch", Math.Max(2f, DotPitch));
        material.SetShaderParameter("screen_space_dots", ScreenSpaceDots);
        material.SetShaderParameter("layer_size", new Vector2(Math.Max(1f, layerSize.X), Math.Max(1f, layerSize.Y)));
        material.SetShaderParameter("brightness", Math.Clamp(Brightness, 0.1f, 2f));
        material.SetShaderParameter("saturation", Math.Clamp(Saturation, 0f, 2f));
        material.SetShaderParameter("wash_color", WashColor);
        material.SetShaderParameter("wash_strength", Math.Clamp(WashStrength, 0f, 1f));
        material.SetShaderParameter("print_offset", Math.Max(0f, PrintOffset));
    }
}

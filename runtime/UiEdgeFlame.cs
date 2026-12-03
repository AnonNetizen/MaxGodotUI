using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Cel-shaded graphic edge flame aura for primary CTAs, selected cards, and showcase previews.</summary>
[GlobalClass]
public partial class UiEdgeFlame : ColorRect
{
    [Export] public Color FlameOuter { get; set; } = new("FF6B1A");
    [Export] public Color FlameInner { get; set; } = new("FFE270");
    [Export] public Color InkColor { get; set; } = new("07050C");
    [Export] public float PadPx { get; set; } = 20f;
    [Export] public float Intensity { get; set; } = 1.0f;

    private ShaderMaterial? material;
    private int detail = 2;

    public UiEdgeFlame()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += SyncStatic;
    }

    public override void _EnterTree()
    {
        EnsureMaterial();
        SyncStatic();
    }

    public override void _ExitTree()
    {
        Material = null;
        if (material != null && GodotObject.IsInstanceValid(material))
            material.Dispose();
        material = null;
    }

    public void Configure(Color outer, Color inner, Color ink, float padPx = 20f, float intensity = 1.0f)
    {
        FlameOuter = outer;
        FlameInner = inner;
        InkColor = ink;
        PadPx = Math.Max(6f, padPx);
        Intensity = Math.Clamp(intensity, 0f, 1.5f);
        if (IsInsideTree()) { EnsureMaterial(); SyncStatic(); }
    }

    public void SetIntensity(float intensity)
    {
        Intensity = Math.Clamp(intensity, 0f, 1.5f);
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("intensity", Intensity);
    }

    public void UpdateSurface(double clock, int detailLevel)
    {
        detail = Math.Clamp(detailLevel, 0, 2);
        EnsureMaterial();
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("time_sec", detail >= 2 ? (float)clock : 0f);
        material.SetShaderParameter("detail", detail);
    }

    private void EnsureMaterial()
    {
        if (material != null && GodotObject.IsInstanceValid(material)) return;
        material = UiShaders.Material("comic_edge_flame");
        Material = material;
    }

    private void SyncStatic()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("flame_outer", FlameOuter);
        material.SetShaderParameter("flame_inner", FlameInner);
        material.SetShaderParameter("ink_color", InkColor);
        material.SetShaderParameter("pad_px", PadPx);
        material.SetShaderParameter("intensity", Intensity);
        material.SetShaderParameter("detail", detail);
    }
}

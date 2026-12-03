using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Painted scene backdrop paired with subtle non-geometric GPU parallax, ambient light breath, and embers.</summary>
[GlobalClass]
public partial class UiBackdropStage : TextureRect
{
    [Export] public Color TintColor { get; set; } = Colors.White;
    [Export] public Color AmberColor { get; set; } = new("FF9B26");
    [Export] public Color TealColor { get; set; } = new("14E6D2");
    [Export] public float VignetteStrength { get; set; } = 0.42f;

    public int Detail { get; private set; } = 2;
    private ShaderMaterial? material;

    public UiBackdropStage()
    {
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCovered;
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

    public void Configure(Texture2D? texture, Color tint, Color amberColor, Color tealColor, float vignette = 0.42f)
    {
        Texture = texture;
        TintColor = tint;
        AmberColor = amberColor;
        TealColor = tealColor;
        VignetteStrength = Math.Clamp(vignette, 0f, 1f);
        if (IsInsideTree()) { EnsureMaterial(); SyncStatic(); }
    }

    public void UpdateSurface(double clock, Vector2 normalizedPointer, int detail)
    {
        Detail = Math.Clamp(detail, 0, 2);
        EnsureMaterial();
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("time_sec", Detail >= 2 ? (float)clock : 0f);
        material.SetShaderParameter("pointer", normalizedPointer.Clamp(new(-1f, -1f), Vector2.One));
        material.SetShaderParameter("detail", Detail);
    }

    private void EnsureMaterial()
    {
        if (material != null && GodotObject.IsInstanceValid(material)) return;
        material = UiShaders.Material("comic_backdrop_fx");
        Material = material;
    }

    private void SyncStatic()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("tint_color", TintColor);
        material.SetShaderParameter("amber_color", AmberColor);
        material.SetShaderParameter("teal_color", TealColor);
        material.SetShaderParameter("vignette_strength", VignetteStrength);
        material.SetShaderParameter("detail", Detail);
    }
}

using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Comic graphic or painted scene backdrop paired with subtle GPU parallax, sweeping cel light beams, and embers.</summary>
[GlobalClass]
public partial class UiBackdropStage : TextureRect
{
    [Export] public Color TintColor { get; set; } = Colors.White;
    [Export] public Color BaseColor { get; set; } = new("0E3073");
    [Export] public Color MidColor { get; set; } = new("1659C9");
    [Export] public Color AmberColor { get; set; } = new("FF6E3A");
    [Export] public Color TealColor { get; set; } = new("2AD8FF");
    [Export] public float VignetteStrength { get; set; } = 0.22f;

    public int Detail { get; private set; } = 2;
    private ShaderMaterial? material;
    private bool useTexture;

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
        useTexture = texture != null;
        TintColor = tint;
        AmberColor = amberColor;
        TealColor = tealColor;
        VignetteStrength = Math.Clamp(vignette, 0f, 1f);
        if (IsInsideTree()) { EnsureMaterial(); SyncStatic(); }
    }

    public void ConfigureGraphic(Color baseColor, Color midColor, Color accentA, Color accentB, float vignette = 0.22f)
    {
        Texture = null;
        useTexture = false;
        TintColor = Colors.White;
        BaseColor = baseColor;
        MidColor = midColor;
        AmberColor = accentA;
        TealColor = accentB;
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
        material.SetShaderParameter("use_texture", useTexture ? 1f : 0f);
        material.SetShaderParameter("tint_color", TintColor);
        material.SetShaderParameter("base_color", BaseColor);
        material.SetShaderParameter("mid_color", MidColor);
        material.SetShaderParameter("amber_color", AmberColor);
        material.SetShaderParameter("teal_color", TealColor);
        material.SetShaderParameter("vignette_strength", VignetteStrength);
        material.SetShaderParameter("detail", Detail);
    }
}

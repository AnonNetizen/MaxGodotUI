using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Procedural showcase spotlight & rarity/type aura shader behind shop offers, packs, and cards.</summary>
[GlobalClass]
public partial class UiShowcaseAura : ColorRect
{
    [Export] public int AuraMode { get; set; }
    [Export] public Color PrimaryColor { get; set; } = new("FFBE2E");
    [Export] public Color SecondaryColor { get; set; } = new("14E6D2");
    [Export] public float SpotlightStrength { get; set; } = 0.85f;
    [Export] public float HoverBoost { get; set; }

    private ShaderMaterial? material;
    private int detail = 2;

    public UiShowcaseAura()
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

    public void Configure(int auraMode, Color primary, Color secondary, float spotlight = 0.85f)
    {
        AuraMode = auraMode;
        PrimaryColor = primary;
        SecondaryColor = secondary;
        SpotlightStrength = Math.Clamp(spotlight, 0f, 1f);
        if (IsInsideTree()) { EnsureMaterial(); SyncStatic(); }
    }

    public void SetHover(float boost)
    {
        HoverBoost = Math.Clamp(boost, 0f, 1f);
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("hover_boost", HoverBoost);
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
        material = UiShaders.Material("comic_showcase_aura");
        Material = material;
    }

    private void SyncStatic()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("aura_mode", AuraMode);
        material.SetShaderParameter("primary_color", PrimaryColor);
        material.SetShaderParameter("secondary_color", SecondaryColor);
        material.SetShaderParameter("spotlight_strength", SpotlightStrength);
        material.SetShaderParameter("hover_boost", HoverBoost);
        material.SetShaderParameter("detail", detail);
    }
}

using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Hades-style blazing graphic crescent slash and starburst impact control driven by host animation progress.</summary>
[GlobalClass]
public partial class UiSlashArc : ColorRect
{
    [Export] public float AngleRadians { get; set; } = -0.55f;
    [Export] public Color OuterColor { get; set; } = new("FF5A24");
    [Export] public Color MidColor { get; set; } = new("FFBE2E");
    [Export] public Color AccentColor { get; set; } = new("14E6D2");
    [Export] public Color InkColor { get; set; } = new("07050C");
    [Export] public float SeedValue { get; set; } = 1.0f;

    private ShaderMaterial? material;

    public UiSlashArc()
    {
        MouseFilter = MouseFilterEnum.Ignore;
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

    public void Configure(float angleRadians, Color outer, Color mid, Color accent, Color ink, float seed = 1.0f)
    {
        AngleRadians = angleRadians;
        OuterColor = outer;
        MidColor = mid;
        AccentColor = accent;
        InkColor = ink;
        SeedValue = seed;
        if (IsInsideTree()) { EnsureMaterial(); SyncStatic(); }
    }

    public void Sample(float progress)
    {
        EnsureMaterial();
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("progress", Math.Clamp(progress, 0f, 1f));
    }

    private void EnsureMaterial()
    {
        if (material != null && GodotObject.IsInstanceValid(material)) return;
        material = UiShaders.Material("comic_slash_arc");
        Material = material;
    }

    private void SyncStatic()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("angle_rad", AngleRadians);
        material.SetShaderParameter("outer_color", OuterColor);
        material.SetShaderParameter("mid_color", MidColor);
        material.SetShaderParameter("accent_color", AccentColor);
        material.SetShaderParameter("ink_color", InkColor);
        material.SetShaderParameter("seed", SeedValue);
    }
}

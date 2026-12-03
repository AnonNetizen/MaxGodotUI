using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Hard-edged cel-shaded flowing plasma progress bar with leading starburst flare.</summary>
[GlobalClass]
public partial class UiEnergyBar : ColorRect
{
    [Export] public float FillRatio { get; set; } = 0.5f;
    [Export] public bool Overdrive { get; set; }
    [Export] public Color BgColor { get; set; } = new("0D0A1A");
    [Export] public Color FillColorA { get; set; } = new("0FA39A");
    [Export] public Color FillColorB { get; set; } = new("18DF9B");
    [Export] public Color HotColor { get; set; } = new("FFFDF2");
    [Export] public Color TrimColor { get; set; } = new("D4A44C");
    [Export] public Color InkColor { get; set; } = new("07050C");

    private ShaderMaterial? material;
    private int detail = 2;

    public UiEnergyBar()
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

    public void SetProgress(float ratio, bool overdrive)
    {
        FillRatio = Math.Clamp(ratio, 0f, 1f);
        Overdrive = overdrive;
        if (material != null && GodotObject.IsInstanceValid(material))
        {
            material.SetShaderParameter("fill_ratio", FillRatio);
            material.SetShaderParameter("overdrive", Overdrive ? 1f : 0f);
        }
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
        material = UiShaders.Material("comic_energy_bar");
        Material = material;
    }

    private void SyncStatic()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("fill_ratio", FillRatio);
        material.SetShaderParameter("overdrive", Overdrive ? 1f : 0f);
        material.SetShaderParameter("bg_color", BgColor);
        material.SetShaderParameter("fill_a", FillColorA);
        material.SetShaderParameter("fill_b", FillColorB);
        material.SetShaderParameter("hot_color", HotColor);
        material.SetShaderParameter("trim_color", TrimColor);
        material.SetShaderParameter("ink_color", InkColor);
        material.SetShaderParameter("detail", detail);
    }
}

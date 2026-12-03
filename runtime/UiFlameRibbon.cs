using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Jagged crimson comic hazard banner with animated cel-shaded flame tail wisps.</summary>
[GlobalClass]
public partial class UiFlameRibbon : ColorRect
{
    [Export] public Color FillDark { get; set; } = new("4A0C1B");
    [Export] public Color FillMid { get; set; } = new("A8192E");
    [Export] public Color FlameHot { get; set; } = new("FF6B35");
    [Export] public Color TrimColor { get; set; } = new("D4A44C");
    [Export] public Color InkColor { get; set; } = new("07050C");

    private ShaderMaterial? material;
    private int detail = 2;

    public UiFlameRibbon()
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

    public void Configure(Color fillDark, Color fillMid, Color flameHot, Color trim, Color ink)
    {
        FillDark = fillDark;
        FillMid = fillMid;
        FlameHot = flameHot;
        TrimColor = trim;
        InkColor = ink;
        if (IsInsideTree()) { EnsureMaterial(); SyncStatic(); }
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
        material = UiShaders.Material("comic_flame_ribbon");
        Material = material;
    }

    private void SyncStatic()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("fill_dark", FillDark);
        material.SetShaderParameter("fill_mid", FillMid);
        material.SetShaderParameter("flame_hot", FlameHot);
        material.SetShaderParameter("trim_color", TrimColor);
        material.SetShaderParameter("ink_color", InkColor);
        material.SetShaderParameter("detail", detail);
    }
}

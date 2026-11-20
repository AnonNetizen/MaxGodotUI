using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Single-pass GPU comic book panel with heavy ink borders, chamfered corners and Ben-Day halftone dots.</summary>
[GlobalClass]
public partial class UiComicPanel : ColorRect
{
    [Export] public Color FillColor { get; set; } = new(0.10f, 0.13f, 0.21f, 0.96f);
    [Export] public Color AccentColor { get; set; } = new(0.23f, 0.91f, 0.82f, 1.0f);
    [Export] public Color InkColor { get; set; } = new(0.02f, 0.03f, 0.06f, 1.0f);
    [Export] public float BorderWidth { get; set; } = 3.5f;
    [Export] public float CutSize { get; set; } = 14.0f;
    [Export] public float HalftoneStrength { get; set; } = 0.20f;
    [Export] public float HalftoneScale { get; set; } = 9.0f;

    public int Detail { get; private set; } = 2;
    public float SheenProgress { get; private set; } = -1.0f;
    public bool MaterialActive => material != null && GodotObject.IsInstanceValid(material);

    private ShaderMaterial? material;

    public UiComicPanel()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += SyncParameters;
    }

    public override void _EnterTree()
    {
        EnsureMaterial();
        SyncParameters();
    }

    public override void _ExitTree() => ReleaseMaterial();

    public void Configure(Color fill, Color accent, Color ink, float borderWidth = 3.5f,
        float cutSize = 14.0f, float halftoneStrength = 0.20f, float halftoneScale = 9.0f)
    {
        FillColor = fill;
        AccentColor = accent;
        InkColor = ink;
        BorderWidth = Math.Max(0.5f, borderWidth);
        CutSize = Math.Max(0.0f, cutSize);
        HalftoneStrength = Math.Clamp(halftoneStrength, 0.0f, 1.0f);
        HalftoneScale = Math.Max(4.0f, halftoneScale);
        if (IsInsideTree()) { EnsureMaterial(); SyncParameters(); }
    }

    public void SetDetail(int level)
    {
        Detail = Math.Clamp(level, 0, 2);
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("detail", Detail);
    }

    public void SetSheen(float progress)
    {
        SheenProgress = Math.Clamp(progress, -1.0f, 1.2f);
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("sheen_progress", SheenProgress);
    }

    private void EnsureMaterial()
    {
        if (material != null && GodotObject.IsInstanceValid(material)) return;
        material = UiShaders.Material("comic_panel");
        Material = material;
    }

    private void SyncParameters()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("fill_color", FillColor);
        material.SetShaderParameter("accent_color", AccentColor);
        material.SetShaderParameter("ink_color", InkColor);
        material.SetShaderParameter("border_width", BorderWidth);
        material.SetShaderParameter("cut_size", CutSize);
        material.SetShaderParameter("halftone_strength", HalftoneStrength);
        material.SetShaderParameter("halftone_scale", HalftoneScale);
        material.SetShaderParameter("sheen_progress", SheenProgress);
        material.SetShaderParameter("detail", Detail);
    }

    private void ReleaseMaterial()
    {
        Material = null;
        if (material != null && GodotObject.IsInstanceValid(material))
            material.Dispose();
        material = null;
    }
}

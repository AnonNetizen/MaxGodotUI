using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Single-pass GPU comic book panel with heavy ink borders, optional skew, dual chromatic drop shadows and Ben-Day halftone dots.</summary>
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

    [Export] public float SkewX { get; set; }
    [Export] public Vector2 ShadowOffset { get; set; } = Vector2.Zero;
    [Export] public Color ShadowColorA { get; set; } = Colors.Transparent;
    [Export] public Color ShadowColorB { get; set; } = Colors.Transparent;
    [Export] public Color HalftoneColor { get; set; } = Colors.Transparent;
    [Export] public int HalftoneMode { get; set; }
    [Export] public int CelStyle { get; set; }
    [Export] public float InnerTrimWidth { get; set; }
    [Export] public Color InnerTrimColor { get; set; } = Colors.Transparent;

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

    public void ConfigurePop(Color fill, Color accent, Color ink, float borderWidth, float cutSize,
        float skewX, Vector2 shadowOffset, Color shadowColorA, Color shadowColorB,
        float halftoneStrength = 0.24f, float halftoneScale = 9.0f, Color halftoneColor = default, int halftoneMode = 1)
    {
        SkewX = Math.Clamp(skewX, -0.45f, 0.45f);
        ShadowOffset = shadowOffset;
        ShadowColorA = shadowColorA;
        ShadowColorB = shadowColorB;
        HalftoneColor = halftoneColor;
        HalftoneMode = Math.Clamp(halftoneMode, 0, 2);
        Configure(fill, accent, ink, borderWidth, cutSize, halftoneStrength, halftoneScale);
    }

    public void ConfigurePlaque(Color fill, Color accent, Color ink, Color innerTrim,
        float borderWidth = 3.8f, float cutSize = 9.0f, Vector2 shadowOffset = default, float innerTrimWidth = 1.8f)
    {
        CelStyle = 1;
        SkewX = 0f;
        ShadowOffset = shadowOffset == Vector2.Zero ? new(4f, 5f) : shadowOffset;
        ShadowColorA = new Color(ink, 0.92f);
        ShadowColorB = Colors.Transparent;
        HalftoneColor = Colors.Transparent;
        HalftoneMode = 0;
        InnerTrimColor = innerTrim;
        InnerTrimWidth = Math.Max(0f, innerTrimWidth);
        Configure(fill, accent, ink, borderWidth, cutSize, 0f, 9f);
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
        material.SetShaderParameter("skew_x", SkewX);
        material.SetShaderParameter("shadow_offset", ShadowOffset);
        material.SetShaderParameter("shadow_color_a", ShadowColorA);
        material.SetShaderParameter("shadow_color_b", ShadowColorB);
        material.SetShaderParameter("halftone_color", HalftoneColor);
        material.SetShaderParameter("halftone_mode", HalftoneMode);
        material.SetShaderParameter("cel_style", CelStyle);
        material.SetShaderParameter("inner_trim_width", InnerTrimWidth);
        material.SetShaderParameter("inner_trim_color", InnerTrimColor);
    }

    private void ReleaseMaterial()
    {
        Material = null;
        if (material != null && GodotObject.IsInstanceValid(material))
            material.Dispose();
        material = null;
    }
}

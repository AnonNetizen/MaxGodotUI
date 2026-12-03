using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Dark crimson obsidian hazard panel with procedural glowing magma fracture fissures.</summary>
[GlobalClass]
public partial class UiFracturePanel : ColorRect
{
    [Export] public Color BaseColor { get; set; } = new("260C18");
    [Export] public Color CrackColor { get; set; } = new("FF3B4E");
    [Export] public Color CrackCore { get; set; } = new("FFD180");
    [Export] public Color BorderColor { get; set; } = new("D44B58");
    [Export] public Color InkColor { get; set; } = new("07050C");

    private ShaderMaterial? material;
    private int detail = 2;

    public UiFracturePanel()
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

    public void Configure(Color baseColor, Color crackColor, Color crackCore, Color borderColor, Color inkColor)
    {
        BaseColor = baseColor;
        CrackColor = crackColor;
        CrackCore = crackCore;
        BorderColor = borderColor;
        InkColor = inkColor;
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
        material = UiShaders.Material("comic_fracture_panel");
        Material = material;
    }

    private void SyncStatic()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("base_color", BaseColor);
        material.SetShaderParameter("crack_color", CrackColor);
        material.SetShaderParameter("crack_core", CrackCore);
        material.SetShaderParameter("border_color", BorderColor);
        material.SetShaderParameter("ink_color", InkColor);
        material.SetShaderParameter("detail", detail);
    }
}

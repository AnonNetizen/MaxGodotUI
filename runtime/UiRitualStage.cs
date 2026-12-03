using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Single-pass procedural GPU stage backdrop (astrolabe star-gate, hard-edged light shafts, ink clouds, embers).</summary>
[GlobalClass]
public partial class UiRitualStage : ColorRect
{
    [Export] public int StageMode { get; set; }
    [Export] public Color VoidColor { get; set; } = new("0B0816");
    [Export] public Color MidColor { get; set; } = new("1A1136");
    [Export] public Color AmberColor { get; set; } = new("FF9B26");
    [Export] public Color TealColor { get; set; } = new("14E6D2");
    [Export] public Color GoldColor { get; set; } = new("D4A44C");
    [Export] public Vector2 RingCenter { get; set; } = new(0.70f, 0.50f);
    [Export] public float RingScale { get; set; } = 1.0f;

    public int Detail { get; private set; } = 2;
    private ShaderMaterial? material;

    public UiRitualStage()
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

    public void Configure(int mode, Color voidColor, Color midColor, Color amberColor, Color tealColor,
        Color goldColor, Vector2 ringCenter, float ringScale = 1.0f)
    {
        StageMode = mode;
        VoidColor = voidColor;
        MidColor = midColor;
        AmberColor = amberColor;
        TealColor = tealColor;
        GoldColor = goldColor;
        RingCenter = ringCenter;
        RingScale = Math.Max(0.25f, ringScale);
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
        material = UiShaders.Material("comic_ritual_stage");
        Material = material;
    }

    private void SyncStatic()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("mode", StageMode);
        material.SetShaderParameter("void_color", VoidColor);
        material.SetShaderParameter("mid_color", MidColor);
        material.SetShaderParameter("amber_color", AmberColor);
        material.SetShaderParameter("teal_color", TealColor);
        material.SetShaderParameter("gold_color", GoldColor);
        material.SetShaderParameter("ring_center", RingCenter);
        material.SetShaderParameter("ring_scale", RingScale);
        material.SetShaderParameter("detail", Detail);
    }
}

using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Polygonal-SDF molten contour glow & micro-spark aura hugging buttons and cut panels.</summary>
[GlobalClass]
public partial class UiEdgeFlame : ColorRect
{
    [Export] public Color FlameOuter { get; set; } = new("FF6B1A");
    [Export] public Color FlameInner { get; set; } = new("FFE270");
    [Export] public Color InkColor { get; set; } = new("07050C");
    [Export] public float PadPx { get; set; } = 20f;
    [Export] public float Intensity { get; set; } = 1.0f;
    [Export] public string ShapeMode { get; set; } = "cut";
    [Export] public float CutSize { get; set; } = 10f;
    [Export] public Vector2 HostSize { get; set; }

    private ShaderMaterial? material;
    private int detail = 2;

    public UiEdgeFlame()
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

    public void Configure(Color outer, Color inner, Color ink, float padPx = 20f, float intensity = 1.0f,
        string shapeMode = "cut", float cutSize = 10f, Vector2 hostSize = default)
    {
        FlameOuter = outer;
        FlameInner = inner;
        InkColor = ink;
        PadPx = Math.Max(6f, padPx);
        Intensity = Math.Clamp(intensity, 0f, 1.5f);
        ShapeMode = string.IsNullOrEmpty(shapeMode) ? "cut" : shapeMode;
        CutSize = Math.Max(0f, cutSize);
        HostSize = hostSize;
        if (IsInsideTree()) { EnsureMaterial(); SyncStatic(); }
    }

    /// <summary>Mounts directly behind a UiComicButton so hover/press/pulse transforms keep silhouette alignment 100% locked.</summary>
    public static UiEdgeFlame AttachToButton(UiComicButton btn, Color outer, Color inner, Color ink,
        float padPx = 22f, float intensity = 1.0f)
    {
        var flame = new UiEdgeFlame
        {
            Name = "ButtonContourAura",
            ShowBehindParent = true,
            MouseFilter = MouseFilterEnum.Ignore
        };
        void SyncHost()
        {
            if (!IsInstanceValid(btn) || !IsInstanceValid(flame)) return;
            flame.Position = new Vector2(-padPx, -padPx);
            flame.Size = btn.Size + new Vector2(padPx * 2f, padPx * 2f);
            flame.Configure(outer, inner, ink, padPx, intensity, btn.ShapeMode, btn.CutSize, btn.Size);
        }
        SyncHost();
        btn.AddChild(flame);
        btn.Resized += SyncHost;
        return flame;
    }

    public void SetIntensity(float intensity)
    {
        Intensity = Math.Clamp(intensity, 0f, 1.5f);
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("intensity", Intensity);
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
        material = UiShaders.Material("comic_edge_flame");
        Material = material;
    }

    private void SyncStatic()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        int modeIdx = ShapeMode switch
        {
            "blade" => 1,
            "blade_left" => 2,
            "blade_right" => 3,
            _ => 0
        };
        Vector2 resolvedHost = HostSize.X > 4f ? HostSize : new Vector2(MathF.Max(8f, Size.X - PadPx * 2f), MathF.Max(8f, Size.Y - PadPx * 2f));
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("host_size", resolvedHost);
        material.SetShaderParameter("shape_mode", modeIdx);
        material.SetShaderParameter("cut_size", CutSize);
        material.SetShaderParameter("flame_outer", FlameOuter);
        material.SetShaderParameter("flame_inner", FlameInner);
        material.SetShaderParameter("ink_color", InkColor);
        material.SetShaderParameter("pad_px", PadPx);
        material.SetShaderParameter("intensity", Intensity);
        material.SetShaderParameter("detail", detail);
    }
}

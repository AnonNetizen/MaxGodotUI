using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Input-transparent radial comic action speedlines driven strictly by host clock and intensity.</summary>
[GlobalClass]
public partial class UiSpeedlines : ColorRect
{
    [Export] public Vector2 Focus { get; set; } = new(0.5f, 0.5f);
    [Export] public Color InkColor { get; set; } = new(1.0f, 0.74f, 0.23f, 1.0f);
    [Export] public Color SecondaryInk { get; set; } = Colors.Transparent;
    [Export] public Color EdgeInk { get; set; } = new(0.02f, 0.03f, 0.06f, 1.0f);
    [Export] public float Seed { get; set; } = 13.0f;

    public int Detail { get; private set; } = 2;
    public float Intensity { get; private set; }
    public double ClockTime { get; private set; }
    public bool MaterialActive => material != null && GodotObject.IsInstanceValid(material);

    private ShaderMaterial? material;

    public UiSpeedlines()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _EnterTree()
    {
        EnsureMaterial();
        SyncParameters();
    }

    public override void _ExitTree() => ReleaseMaterial();

    public void Configure(Vector2 focus, Color ink, Color edgeInk, float seed = 13.0f)
    {
        Focus = focus;
        InkColor = ink;
        SecondaryInk = Colors.Transparent;
        EdgeInk = edgeInk;
        Seed = seed;
        if (IsInsideTree()) { EnsureMaterial(); SyncParameters(); }
    }

    public void ConfigureChromatic(Vector2 focus, Color ink, Color secondaryInk, Color edgeInk, float seed = 13.0f)
    {
        Focus = focus;
        InkColor = ink;
        SecondaryInk = secondaryInk;
        EdgeInk = edgeInk;
        Seed = seed;
        if (IsInsideTree()) { EnsureMaterial(); SyncParameters(); }
    }

    public void SetDetail(int level)
    {
        Detail = Math.Clamp(level, 0, 2);
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("detail", Detail);
        Visible = Detail > 0 && Intensity > 0.001f;
    }

    public void SetIntensity(float intensity)
    {
        Intensity = Math.Clamp(intensity, 0.0f, 1.0f);
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("intensity", Intensity);
        Visible = Detail > 0 && Intensity > 0.001f;
    }

    public void UpdateSurface(double time)
    {
        ClockTime = Detail == 2 ? time : 0.0;
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("clock", ClockTime);
    }

    private void EnsureMaterial()
    {
        if (material != null && GodotObject.IsInstanceValid(material)) return;
        material = UiShaders.Material("comic_speedlines");
        Material = material;
    }

    private void SyncParameters()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("focus", Focus);
        material.SetShaderParameter("ink_color", InkColor);
        material.SetShaderParameter("secondary_ink", SecondaryInk);
        material.SetShaderParameter("edge_ink", EdgeInk);
        material.SetShaderParameter("seed", Seed);
        material.SetShaderParameter("intensity", Intensity);
        material.SetShaderParameter("clock", ClockTime);
        material.SetShaderParameter("detail", Detail);
        Visible = Detail > 0 && Intensity > 0.001f;
    }

    private void ReleaseMaterial()
    {
        Material = null;
        if (material != null && GodotObject.IsInstanceValid(material))
            material.Dispose();
        material = null;
    }
}

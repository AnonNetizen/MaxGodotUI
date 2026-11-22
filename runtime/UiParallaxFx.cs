using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Input-transparent single-pass GPU comic effect node (holographic rings, energy beams/plumes, beacons/sparks) driven by host clock.</summary>
[GlobalClass]
public partial class UiParallaxFx : ColorRect
{
    public string ShaderName { get; private set; } = "comic_holo_ring";
    public int Detail { get; private set; } = 2;
    public double ClockTime { get; private set; }
    public bool MaterialActive => material != null && GodotObject.IsInstanceValid(material);

    private ShaderMaterial? material;
    private readonly System.Collections.Generic.Dictionary<string, Variant> uniforms = new();

    public UiParallaxFx()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Color = Colors.White;
    }

    public override void _EnterTree()
    {
        EnsureMaterial();
        SyncUniforms();
    }

    public override void _ExitTree() => ReleaseMaterial();

    public void ConfigureHoloRing(Color primary, Color secondary, Color ink, int style = 0,
        float spinSpeed = 1.1f, float tiltY = 0.32f, float glowStrength = 1.0f, float seed = 1.0f)
    {
        SelectShader("comic_holo_ring");
        SetUniform("primary_color", primary);
        SetUniform("secondary_color", secondary);
        SetUniform("ink_color", ink);
        SetUniform("ring_style", style);
        SetUniform("spin_speed", spinSpeed);
        SetUniform("tilt_y", Math.Clamp(tiltY, 0.18f, 1.0f));
        SetUniform("glow_strength", Math.Max(0.0f, glowStrength));
        SetUniform("seed", seed);
        ApplyDirtyState();
    }

    public void ConfigureEnergyFx(Color primary, Color secondary, Color accent, int style = 0,
        float speed = 1.4f, float intensity = 1.0f, float seed = 3.0f)
    {
        SelectShader("comic_energy_fx");
        SetUniform("primary_color", primary);
        SetUniform("secondary_color", secondary);
        SetUniform("accent_color", accent);
        SetUniform("fx_style", style);
        SetUniform("speed", speed);
        SetUniform("intensity", Math.Clamp(intensity, 0.0f, 1.5f));
        SetUniform("seed", seed);
        ApplyDirtyState();
    }

    public void ConfigureBeaconSpark(Color primary, Color secondary, int style = 0,
        float speed = 2.4f, float phase = 0.0f, float intensity = 1.0f)
    {
        SelectShader("comic_beacon_spark");
        SetUniform("primary_color", primary);
        SetUniform("secondary_color", secondary);
        SetUniform("fx_style", style);
        SetUniform("speed", speed);
        SetUniform("phase", phase);
        SetUniform("intensity", Math.Clamp(intensity, 0.0f, 1.5f));
        ApplyDirtyState();
    }

    public void SetDetail(int level)
    {
        int clamped = Math.Clamp(level, 0, 2);
        if (Detail == clamped && MaterialActive) return;
        Detail = clamped;
        if (material != null && GodotObject.IsInstanceValid(material))
        {
            material.SetShaderParameter("detail", Detail);
            material.SetShaderParameter("clock", Detail == 2 ? ClockTime : 0.0);
        }
    }

    public void UpdateSurface(double time)
    {
        ClockTime = Detail == 2 ? Math.Max(0.0, time) : 0.0;
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("clock", ClockTime);
    }

    private void SelectShader(string shaderName)
    {
        if (ShaderName != shaderName)
        {
            ShaderName = shaderName;
            ReleaseMaterial();
            uniforms.Clear();
        }
    }

    private void SetUniform(string name, Variant value) => uniforms[name] = value;

    private void ApplyDirtyState()
    {
        if (!IsInsideTree()) return;
        EnsureMaterial();
        SyncUniforms();
    }

    private void EnsureMaterial()
    {
        if (material != null && GodotObject.IsInstanceValid(material)) return;
        material = UiShaders.Material(ShaderName);
        Material = material;
    }

    private void SyncUniforms()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        foreach (var pair in uniforms)
            material.SetShaderParameter(pair.Key, pair.Value);
        material.SetShaderParameter("detail", Detail);
        material.SetShaderParameter("clock", Detail == 2 ? ClockTime : 0.0);
    }

    private void ReleaseMaterial()
    {
        Material = null;
        if (material != null && GodotObject.IsInstanceValid(material))
            material.Dispose();
        material = null;
    }
}

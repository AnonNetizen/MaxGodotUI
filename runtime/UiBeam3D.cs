using Godot;
using System.Collections.Generic;

namespace MaxGodotUI;

/// <summary>Generic 3D crossed energy beam and impact ring manager using MaxGodotUI shaders.</summary>
[GlobalClass]
public partial class UiBeam3D : Node3D
{
    private readonly List<(Node3D Root, IReadOnlyList<ShaderMaterial> Mats, float Life, float MaxLife)> active = [];

    public void SpawnBeam(Vector3 from, Vector3 to, Color color, float duration = 0.34f, float clock = 0f, float ringSize = 0.95f)
    {
        float len = from.DistanceTo(to);
        if (len < 0.05f) return;

        var beamMat = UiShaders.Material("energy_beam_3d");
        beamMat.SetShaderParameter("beam_color", color);
        beamMat.SetShaderParameter("life_alpha", 1f);
        beamMat.SetShaderParameter("time_sec", clock);
        beamMat.SetShaderParameter("is_ring", 0f);

        var beamRoot = new Node3D
        {
            Name = "EnergyBeam",
            Position = (from + to) * 0.5f
        };
        beamRoot.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(0.28f, len) },
            Basis = new Basis(Vector3.Right, Vector3.Forward, Vector3.Up),
            MaterialOverride = beamMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        beamRoot.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(0.18f, len) },
            Basis = new Basis(Vector3.Up, Vector3.Forward, Vector3.Left),
            MaterialOverride = beamMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        AddChild(beamRoot);
        beamRoot.LookAt(to, Vector3.Up);

        var ringMat = UiShaders.Material("energy_beam_3d");
        ringMat.SetShaderParameter("beam_color", color);
        ringMat.SetShaderParameter("life_alpha", 1f);
        ringMat.SetShaderParameter("time_sec", clock);
        ringMat.SetShaderParameter("is_ring", 1f);
        var ringNode = new MeshInstance3D
        {
            Name = "BeamImpactRing",
            Mesh = new QuadMesh { Size = new Vector2(ringSize, ringSize) },
            Position = to - new Vector3(0f, 0.06f, 0f),
            Basis = new Basis(Vector3.Right, Vector3.Forward, Vector3.Up),
            MaterialOverride = ringMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(ringNode);

        float dur = Mathf.Max(0.05f, duration);
        active.Add((beamRoot, [beamMat], dur, dur));
        active.Add((ringNode, [ringMat], Mathf.Max(0.05f, dur - 0.02f), Mathf.Max(0.05f, dur - 0.02f)));
    }

    public void UpdateBeams(double delta, float clock, int detail)
    {
        float dt = (float)delta;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var entry = active[i];
            float nextLife = entry.Life - dt;
            if (nextLife <= 0f)
            {
                RemoveChild(entry.Root);
                entry.Root.QueueFree();
                active.RemoveAt(i);
                continue;
            }
            float t = nextLife / entry.MaxLife;
            float animTime = detail >= 2 ? clock : 0f;
            foreach (var mat in entry.Mats)
            {
                mat.SetShaderParameter("life_alpha", t);
                mat.SetShaderParameter("time_sec", animTime);
            }
            active[i] = (entry.Root, entry.Mats, nextLife, entry.MaxLife);
        }
    }

    public void Clear()
    {
        foreach (var entry in active)
        {
            if (IsInstanceValid(entry.Root))
            {
                RemoveChild(entry.Root);
                entry.Root.QueueFree();
            }
        }
        active.Clear();
    }

    public override void _ExitTree() => Clear();
}

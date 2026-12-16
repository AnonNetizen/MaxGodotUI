using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Two independently textured faces on a solid core. The caller owns both textures and the clock.</summary>
[GlobalClass]
public partial class UiSolidCard3D : Node3D
{
    private readonly BoxMesh core = new();
    private readonly QuadMesh print = new();
    private readonly ShaderMaterial front = UiShaders.Material("card_print_3d");
    private readonly ShaderMaterial back = UiShaders.Material("card_print_3d");
    private readonly MeshInstance3D face;
    private readonly MeshInstance3D reverse;

    public UiSolidCard3D()
    {
        AddChild(new MeshInstance3D { Name = "Core", Mesh = core });
        face = new MeshInstance3D { Name = "Front", Mesh = print, MaterialOverride = front };
        reverse = new MeshInstance3D { Name = "Back", Mesh = print, MaterialOverride = back,
            Rotation = Vector3.Up * Mathf.Pi };
        AddChild(face);
        AddChild(reverse);
    }

    public void Configure(Vector2 size, float thickness, Color edge, Color glint)
    {
        if (size.X <= 0 || size.Y <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        if (thickness <= 0) throw new ArgumentOutOfRangeException(nameof(thickness));
        core.Size = new(size.X, size.Y, thickness);
        core.Material = new StandardMaterial3D { AlbedoColor = edge, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        print.Size = size;
        face.Position = Vector3.Back * (.51f * thickness);
        reverse.Position = -face.Position;
        front.SetShaderParameter("glint", glint);
        back.SetShaderParameter("glint", glint);
    }

    public void SetFaces(Texture2D frontTexture, Texture2D backTexture)
    {
        front.SetShaderParameter("print_texture", frontTexture);
        back.SetShaderParameter("print_texture", backTexture);
    }

    /// <summary>0 = back, 0.5 = edge, 1 = front. Apply any extra pose to the parent.</summary>
    public void SampleFlip(float progress)
    {
        Rotation = Vector3.Up * (Mathf.Pi * (1 - Math.Clamp(progress, 0, 1)));
    }
}

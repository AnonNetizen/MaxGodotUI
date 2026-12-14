using Godot;
using System;
using System.Runtime.InteropServices;
using Format = Godot.Mesh.ArrayFormat;
using Channel = Godot.Mesh.ArrayType;

namespace MaxGodotUI;

/// <summary>Fixed-capacity, flat-shaded triangle stream with independently fading edge lights.</summary>
[GlobalClass]
public partial class UiFacetMesh3D : MeshInstance3D
{
    // The uncompressed attribute stream is interleaved in array-channel order.
    // CUSTOM0 carries the flat normal and path, CUSTOM1 the opposite-edge gains.
    [StructLayout(LayoutKind.Sequential)]
    private struct Attributes
    {
        public uint Tint;
        public Vector4 NormalPath;
        public Vector3 Gains;
    }

    private readonly ArrayMesh surface = new();
    private Vector3[] points = [];
    private Attributes[] attributes = [];
    private int used, previous;
    public int FaceCount => used / 3;
    public ShaderMaterial SurfaceMaterial { get; } = UiShaders.Material("seam_light_3d");

    /// <summary>Set the maximum number of simultaneous triangles and bounds of every pose.</summary>
    public void Configure(int capacity, Aabb bounds)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (!bounds.HasVolume()) throw new ArgumentOutOfRangeException(nameof(bounds));
        int count = checked(capacity * 3);
        points = new Vector3[count];
        attributes = new Attributes[count];
        previous = used = 0;
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Channel.Max);
        arrays[(int)Channel.Vertex] = points;
        arrays[(int)Channel.Color] = new Color[count];
        arrays[(int)Channel.Custom0] = new float[count * 4];
        arrays[(int)Channel.Custom1] = new float[count * 3];
        const Format flags = Format.FlagUseDynamicUpdate |
            (Format)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Format.FormatCustom0Shift) |
            (Format)((long)Godot.Mesh.ArrayCustomFormat.RgbFloat << (int)Format.FormatCustom1Shift);
        surface.ClearSurfaces();
        surface.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays, flags: flags);
        surface.CustomAabb = bounds;
        SurfaceMaterial.SetShaderParameter("streamed", true);
        surface.SurfaceSetMaterial(0, SurfaceMaterial);
        Mesh = surface;
    }

    public void BeginFaces() => used = 0;

    /// <summary>Clockwise vertices. Edge gains are opposite A, B, C. Path values are in cycles at A, B, C.</summary>
    public void AddFace(Vector3 a, Vector3 b, Vector3 c, Color tint, Vector3 gains = default, Vector3 path = default)
    {
        if (used >= points.Length) throw new InvalidOperationException("Facet mesh capacity exceeded.");
        var normal = (c - a).Cross(b - a).Normalized();
        var data = new Attributes
        {
            Tint = tint.ToAbgr32(), Gains = gains, NormalPath = new Vector4(normal.X, normal.Y, normal.Z, path.X)
        };
        points[used] = a;
        attributes[used++] = data;
        points[used] = b;
        data.NormalPath.W = path.Y;
        attributes[used++] = data;
        points[used] = c;
        data.NormalPath.W = path.Z;
        attributes[used++] = data;
    }

    /// <summary>Publish in place. Collapse retired triangles without rebuilding the surface.</summary>
    public void EndFaces()
    {
        if (previous > used) System.Array.Clear(points, used, previous - used);
        int dirty = Math.Max(used, previous);
        if (dirty > 0) surface.SurfaceUpdateVertexRegion(0, 0, MemoryMarshal.AsBytes(points.AsSpan(0, dirty)));
        if (used > 0) surface.SurfaceUpdateAttributeRegion(0, 0, MemoryMarshal.AsBytes(attributes.AsSpan(0, used)));
        previous = used;
    }
}

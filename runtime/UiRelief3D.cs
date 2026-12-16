using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Extruded, closed UI silhouette. The front lies at local Z = 0.
/// The contour is in canvas pixels relative to a caller-defined pivot.</summary>
[GlobalClass]
public partial class UiRelief3D : MeshInstance3D
{
    private readonly StandardMaterial3D face = Flat();
    private readonly StandardMaterial3D edge = Flat();
    private static StandardMaterial3D Flat() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        VertexColorUseAsAlbedo = true
    };
    public Color Fill { get => face.AlbedoColor; set => face.AlbedoColor = value; }
    public Color Side { get => edge.AlbedoColor; set => edge.AlbedoColor = value; }

    public void Build(Vector2[] contour, float thickness, Vector2 offset, Color front, Color sides)
    {
        var indices = Geometry2D.TriangulatePolygon(contour);
        if (indices.Length == 0 || thickness <= 0)
            throw new ArgumentException("Supply a simple polygon with positive thickness.");
        var mesh = new ArrayMesh();
        Vector3 Point(int i) => new(contour[i].X, -contour[i].Y, 0);
        var depth = new Vector3(offset.X, -offset.Y, -thickness);
        using var cap = new SurfaceTool();
        cap.Begin(Godot.Mesh.PrimitiveType.Triangles);
        cap.SetMaterial(face);
        foreach (int i in indices) cap.AddVertex(Point(i));
        cap.Commit(mesh);
        using var rim = new SurfaceTool();
        rim.Begin(Godot.Mesh.PrimitiveType.Triangles);
        rim.SetMaterial(edge);
        rim.SetColor(Colors.White);
        foreach (int i in indices) rim.AddVertex(Point(i) + depth);
        for (int i = 0; i < contour.Length; i++)
        {
            var a = Point(i);
            var b = Point((i + 1) % contour.Length);
            float tone = .64f + .36f * Math.Abs((b - a).Normalized().X);
            rim.SetColor(new Color(tone, tone, tone));
            rim.AddVertex(a); rim.AddVertex(b); rim.AddVertex(b + depth);
            rim.AddVertex(a); rim.AddVertex(b + depth); rim.AddVertex(a + depth);
        }
        rim.Commit(mesh);
        Fill = front;
        Side = sides;
        Mesh = mesh;
        CastShadow = ShadowCastingSetting.Off;
    }
}

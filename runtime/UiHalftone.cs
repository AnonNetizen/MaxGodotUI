using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Shared seamless procedural Ben-Day halftone pattern texture with reference-counted lifecycle for single-draw-call GPU clipping across arbitrary polygons.</summary>
[GlobalClass]
public partial class UiHalftone : RefCounted
{
    private const int TextureSize = 64;
    private static ImageTexture? sharedTexture;
    private static int refCount;

    public static int ActiveUsers => refCount;

    public static Texture2D Acquire()
    {
        if (sharedTexture == null || !GodotObject.IsInstanceValid(sharedTexture))
        {
            using var image = Image.CreateEmpty(TextureSize, TextureSize, false, Image.Format.Rgba8);
            const float radius = 10.5f;
            const float aa = 1.6f;
            // Two staggered dots inside a square tile yield a seamless 45-degree Ben-Day lattice.
            ReadOnlySpan<Vector2> centers = [new(16f, 16f), new(48f, 48f)];
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float minDist = float.MaxValue;
                    for (int i = 0; i < centers.Length; i++)
                    {
                        float dx = Math.Abs(x + 0.5f - centers[i].X);
                        float dy = Math.Abs(y + 0.5f - centers[i].Y);
                        if (dx > TextureSize * 0.5f) dx = TextureSize - dx;
                        if (dy > TextureSize * 0.5f) dy = TextureSize - dy;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        if (d < minDist) minDist = d;
                    }
                    float alpha = 1f - Math.Clamp((minDist - (radius - aa)) / aa, 0f, 1f);
                    // Pure white RGB so vertex tint multiplies alpha cleanly without dark halos.
                    image.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            image.GenerateMipmaps();
            sharedTexture = ImageTexture.CreateFromImage(image);
        }
        refCount++;
        return sharedTexture;
    }

    public static void Release()
    {
        if (refCount > 0) refCount--;
        if (refCount == 0 && sharedTexture != null)
        {
            if (GodotObject.IsInstanceValid(sharedTexture))
                sharedTexture.Dispose();
            sharedTexture = null;
        }
    }

    public static void DrawPolygon(CanvasItem canvas, Texture2D? texture, Vector2[] polygon, Color[] colors, float dotSpacing = 11f)
    {
        if (texture == null || !GodotObject.IsInstanceValid(texture) || polygon.Length < 3 || colors.Length != polygon.Length) return;
        float tile = Math.Max(6f, dotSpacing) * 1.41421356f;
        var uvs = new Vector2[polygon.Length];
        for (int i = 0; i < polygon.Length; i++)
            uvs[i] = polygon[i] / tile;
        canvas.DrawPolygon(polygon, colors, uvs, texture);
    }
}

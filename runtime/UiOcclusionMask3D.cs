using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MaxGodotUI;

/// <summary>Depth-limited screen ellipses and a projected horizontal mask shared by a viewport's occluders.</summary>
[GlobalClass]
public partial class UiOcclusionMask3D : RefCounted
{
    private readonly List<ShaderMaterial> materials = new();
    private readonly ImageTexture texture = new();
    private byte[] pixels = new byte[8 * RowBytes];
    private byte[] uploadedPixels = Array.Empty<byte>();
    private const int RowBytes = 8 * sizeof(float);
    private int count, uploaded = -1;
    private Rect2 coverage, uploadedCoverage;
    private Texture2D? planeMask;
    private Vector4 planeBounds;
    private Vector3 planeSettings;

    public void Bind(ShaderMaterial material, float minWorldY)
    {
        if (!materials.Contains(material)) materials.Add(material);
        material.SetShaderParameter("occlusion_base", minWorldY);
        material.SetShaderParameter("occlusion_count", Math.Max(0, uploaded));
        material.SetShaderParameter("occlusion_bounds", Bounds(uploadedCoverage));
        BindPlane(material);
        if (texture.GetWidth() > 0)
        {
            using var sampler = Variant.From(texture);
            material.SetShaderParameter("occlusion_regions", sampler);
        }
    }

    // The two masks have independent lifetimes. Moving a screen ellipse doesn't
    // require rebinding (or re-uploading) a stationary world-space texture.
    public void Clear() => count = 0;

    /// <summary>Project the red channel onto an XZ rectangle. Feather is measured in texels.</summary>
    public void SetPlaneMask(Texture2D mask, Rect2 bounds, float worldY, float strength = 1f, float feather = 1f)
    {
        if (bounds.Size.X <= 0 || bounds.Size.Y <= 0 || strength <= 0)
        {
            ClearPlaneMask();
            return;
        }
        planeMask = mask;
        planeBounds = new(bounds.Position.X, bounds.Position.Y, 1 / bounds.Size.X, 1 / bounds.Size.Y);
        planeSettings = new(worldY, Math.Min(1, strength), Math.Clamp(feather, .001f, 1));
        foreach (var material in materials) BindPlane(material);
    }

    public void ClearPlaneMask()
    {
        if (planeMask == null) return;
        planeMask = null;
        planeSettings = default;
        foreach (var material in materials)
            if (IsInstanceValid(material)) BindPlane(material);
    }

    private void BindPlane(ShaderMaterial material)
    {
        material.SetShaderParameter("occlusion_plane_settings", planeSettings);
        if (planeMask == null)
        {
            material.SetShaderParameter("occlusion_plane_map", default);
            return;
        }
        material.SetShaderParameter("occlusion_plane_bounds", planeBounds);
        using var sampler = Variant.From(planeMask);
        material.SetShaderParameter("occlusion_plane_map", sampler);
    }

    private static Vector4 Bounds(Rect2 r) => new(r.Position.X, r.Position.Y, r.End.X, r.End.Y);

    public void Release()
    {
        ClearPlaneMask();
        foreach (var m in materials)
        {
            if (!IsInstanceValid(m)) continue;
            m.SetShaderParameter("occlusion_count", 0);
            m.SetShaderParameter("occlusion_regions", default);
        }
        materials.Clear();
        texture.Dispose();
    }

    // Center and radii are in viewport pixels. Depth is positive along the camera's forward axis.
    public void AddEllipse(Vector2 center, Vector2 radii, float depth, float strength, float feather)
    {
        if (depth <= 0 || strength <= 0 || radii.X <= 0 || radii.Y <= 0) return;
        var area = new Rect2(center - radii, radii * 2);
        coverage = count == 0 ? area : coverage.Merge(area);
        if (count == pixels.Length / RowBytes) Array.Resize(ref pixels, pixels.Length * 2);
        var row = MemoryMarshal.Cast<byte, float>(pixels.AsSpan(count++ * RowBytes, RowBytes));
        row[0] = center.X;
        row[1] = center.Y;
        row[2] = 1 / radii.X;
        row[3] = 1 / radii.Y;
        row[4] = depth;
        row[5] = Math.Min(strength, 1);
        row[6] = Math.Clamp(feather, .001f, 1);
    }

    public void Upload()
    {
        if (count > 0)
        {
            // Pointer motion can re-submit the same ellipses without changing the view.
            var rows = pixels.AsSpan(0, count * RowBytes);
            if (uploaded == count && rows.SequenceEqual(uploadedPixels.AsSpan(0, rows.Length))) return;
            if (uploadedPixels.Length < rows.Length) uploadedPixels = new byte[pixels.Length];
            rows.CopyTo(uploadedPixels);
            if (coverage != uploadedCoverage)
            {
                uploadedCoverage = coverage;
                var bounds = Bounds(coverage);
                foreach (var m in materials) m.SetShaderParameter("occlusion_bounds", bounds);
            }
            int height = pixels.Length / RowBytes;
            using var data = Image.CreateFromData(2, height, false, Image.Format.Rgbaf, pixels);
            if (texture.GetHeight() == height) texture.Update(data);
            else
            {
                texture.SetImage(data);
                // Each temporary Variant holds a native texture reference until disposed.
                using var sampler = Variant.From(texture);
                foreach (var m in materials) m.SetShaderParameter("occlusion_regions", sampler);
            }
        }
        if (uploaded == count) return;
        uploaded = count;
        foreach (var m in materials) m.SetShaderParameter("occlusion_count", count);
    }
}

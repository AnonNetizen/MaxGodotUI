using Godot;
using System;
using System.Collections.Generic;

namespace MaxGodotUI;

/// <summary>Edge-feathered 2D polygon and polyline drawer for smooth anti-aliased comic shapes on backends without 2D MSAA.</summary>
public static class UiVector
{
    public static void DrawPolygonAA(CanvasItem canvas, Vector2[] polygon, Color color, float feather = 1.25f)
    {
        if (polygon.Length < 3 || color.A <= 0.001f) return;
        float effFeather = ResolveFeather(canvas, feather);
        if (effFeather <= 0.01f)
        {
            canvas.DrawColoredPolygon(polygon, color);
            return;
        }

        var pts = CleanPoints(polygon, closed: true);
        int n = pts.Length;
        if (n < 3) return;

        float signedArea = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = pts[i], b = pts[(i + 1) % n];
            signedArea += a.X * b.Y - b.X * a.Y;
        }
        if (MathF.Abs(signedArea) < 0.01f) return;
        float sign = signedArea > 0f ? 1f : -1f;

        canvas.DrawColoredPolygon(pts, color);

        var normals = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 d = pts[(i + 1) % n] - pts[i];
            float len = d.Length();
            normals[i] = len > 0.0001f ? new Vector2(d.Y * sign / len, -d.X * sign / len) : Vector2.Zero;
        }

        Color clear = new(color.R, color.G, color.B, 0f);
        var verts = new Vector2[n * 8];
        var cols = new Color[n * 8];
        var idx = new int[n * 12];
        int vCount = 0;
        int iCount = 0;

        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;
            Vector2 a = pts[i], b = pts[next];
            Vector2 ni = normals[i];
            if (ni == Vector2.Zero) continue;

            int b0 = vCount;
            verts[vCount] = a;                   cols[vCount++] = color;
            verts[vCount] = b;                   cols[vCount++] = color;
            verts[vCount] = b + ni * effFeather; cols[vCount++] = clear;
            verts[vCount] = a + ni * effFeather; cols[vCount++] = clear;

            idx[iCount++] = b0; idx[iCount++] = b0 + 1; idx[iCount++] = b0 + 2;
            idx[iCount++] = b0; idx[iCount++] = b0 + 2; idx[iCount++] = b0 + 3;

            Vector2 nj = normals[next];
            if (nj == Vector2.Zero) continue;
            float turn = (ni.X * nj.Y - ni.Y * nj.X) * sign;
            if (turn > 0.001f)
            {
                if (ni.Dot(nj) < 0.3f)
                {
                    Vector2 mid = ni + nj;
                    float mLen = mid.Length();
                    Vector2 mNorm = mLen > 0.001f ? mid / mLen : new Vector2(-ni.Y * sign, ni.X * sign);
                    int c0 = vCount;
                    verts[vCount] = b;                      cols[vCount++] = color;
                    verts[vCount] = b + ni * effFeather;    cols[vCount++] = clear;
                    verts[vCount] = b + mNorm * effFeather; cols[vCount++] = clear;
                    verts[vCount] = b + nj * effFeather;    cols[vCount++] = clear;
                    idx[iCount++] = c0; idx[iCount++] = c0 + 1; idx[iCount++] = c0 + 2;
                    idx[iCount++] = c0; idx[iCount++] = c0 + 2; idx[iCount++] = c0 + 3;
                }
                else
                {
                    int c0 = vCount;
                    verts[vCount] = b;                   cols[vCount++] = color;
                    verts[vCount] = b + ni * effFeather; cols[vCount++] = clear;
                    verts[vCount] = b + nj * effFeather; cols[vCount++] = clear;
                    idx[iCount++] = c0; idx[iCount++] = c0 + 1; idx[iCount++] = c0 + 2;
                }
            }
        }

        if (iCount > 0)
            RenderingServer.CanvasItemAddTriangleArray(
                canvas.GetCanvasItem(),
                idx[..iCount],
                verts[..vCount],
                cols[..vCount]);
    }

    public static void DrawPolylineAA(CanvasItem canvas, Vector2[] points, Color color, float width, bool closed = false, float feather = 1.2f)
        => DrawStrokeAA(canvas, points, color, width, width, closed, feather);

    internal static void DrawStrokeAA(CanvasItem canvas, Vector2[] points, Color color, float width, float endWidth,
        bool closed = false, float feather = 1.2f)
    {
        if (color.A <= 0.001f || width <= 0.01f || endWidth <= 0.01f) return;
        var pts = CleanPoints(points, closed);
        int n = pts.Length;
        if (n < 2 || (closed && n < 3)) return;

        float effFeather = Math.Max(0.25f, ResolveFeather(canvas, feather));
        float startHalf = Math.Max(0.2f, (width - effFeather) * 0.5f);
        float endHalf = Math.Max(0.2f, (endWidth - effFeather) * 0.5f);

        int segCount = closed ? n : n - 1;
        var dirs = new Vector2[segCount];
        var normals = new Vector2[segCount];
        for (int i = 0; i < segCount; i++)
        {
            Vector2 d = pts[(i + 1) % n] - pts[i];
            float len = d.Length();
            dirs[i] = len > 0.0001f ? d / len : Vector2.Right;
            normals[i] = new Vector2(-dirs[i].Y, dirs[i].X);
        }

        var offsets = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            if (!closed && i == 0) { offsets[i] = normals[0]; continue; }
            if (!closed && i == n - 1) { offsets[i] = normals[segCount - 1]; continue; }

            Vector2 n0 = normals[(i - 1 + segCount) % segCount];
            Vector2 n1 = normals[i % segCount];
            float denom = 1f + n0.Dot(n1);
            Vector2 sum = n0 + n1;
            if (denom > 0.28f && sum.LengthSquared() > 1e-6f)
            {
                Vector2 miter = sum / denom;
                float mLen = miter.Length();
                offsets[i] = mLen > 2.2f ? miter * (2.2f / mLen) : miter;
            }
            else if (sum.LengthSquared() > 1e-6f)
            {
                offsets[i] = sum.Normalized() * 1.4f;
            }
            else
            {
                offsets[i] = n0;
            }
        }

        Color clear = new(color.R, color.G, color.B, 0f);
        int extraCapVerts = closed ? 0 : 4;
        int extraCapIdx = closed ? 0 : 24;
        var verts = new Vector2[n * 4 + extraCapVerts];
        var cols = new Color[n * 4 + extraCapVerts];
        var idx = new int[segCount * 18 + extraCapIdx];

        for (int i = 0; i < n; i++)
        {
            Vector2 p = pts[i], off = offsets[i];
            int b = i * 4;
            float coreHalf = Mathf.Lerp(startHalf, endHalf, i / (float)(n - 1));
            float outerHalf = coreHalf + effFeather;
            verts[b] = p + off * outerHalf;     cols[b] = clear;
            verts[b + 1] = p + off * coreHalf;  cols[b + 1] = color;
            verts[b + 2] = p - off * coreHalf;  cols[b + 2] = color;
            verts[b + 3] = p - off * outerHalf; cols[b + 3] = clear;
        }

        int iCount = 0;
        for (int s = 0; s < segCount; s++)
        {
            int bA = s * 4;
            int bB = ((s + 1) % n) * 4;
            for (int r = 0; r < 3; r++)
            {
                int a0 = bA + r, a1 = bA + r + 1;
                int c0 = bB + r, c1 = bB + r + 1;
                idx[iCount++] = a0; idx[iCount++] = c0; idx[iCount++] = c1;
                idx[iCount++] = a0; idx[iCount++] = c1; idx[iCount++] = a1;
            }
        }

        if (!closed)
        {
            int vCount = n * 4;
            Vector2 capOut0 = pts[0] - dirs[0] * effFeather + normals[0] * startHalf;
            Vector2 capOut1 = pts[0] - dirs[0] * effFeather - normals[0] * startHalf;
            verts[vCount] = capOut0;     cols[vCount] = clear;
            verts[vCount + 1] = capOut1; cols[vCount + 1] = clear;
            idx[iCount++] = 1; idx[iCount++] = vCount;     idx[iCount++] = vCount + 1;
            idx[iCount++] = 1; idx[iCount++] = vCount + 1; idx[iCount++] = 2;
            idx[iCount++] = 0; idx[iCount++] = vCount;     idx[iCount++] = 1;
            idx[iCount++] = 2; idx[iCount++] = vCount + 1; idx[iCount++] = 3;

            int last = n - 1, lb = last * 4;
            Vector2 lDir = dirs[segCount - 1], lNorm = normals[segCount - 1];
            Vector2 endOut0 = pts[last] + lDir * effFeather + lNorm * endHalf;
            Vector2 endOut1 = pts[last] + lDir * effFeather - lNorm * endHalf;
            verts[vCount + 2] = endOut0; cols[vCount + 2] = clear;
            verts[vCount + 3] = endOut1; cols[vCount + 3] = clear;
            idx[iCount++] = lb + 1; idx[iCount++] = vCount + 2; idx[iCount++] = vCount + 3;
            idx[iCount++] = lb + 1; idx[iCount++] = vCount + 3; idx[iCount++] = lb + 2;
            idx[iCount++] = lb;     idx[iCount++] = vCount + 2; idx[iCount++] = lb + 1;
            idx[iCount++] = lb + 2; idx[iCount++] = vCount + 3; idx[iCount++] = lb + 3;
        }

        RenderingServer.CanvasItemAddTriangleArray(
            canvas.GetCanvasItem(),
            idx,
            verts,
            cols);
    }

    public static void DrawLineAA(CanvasItem canvas, Vector2 from, Vector2 to, Color color, float width, float feather = 1.2f)
        => DrawPolylineAA(canvas, [from, to], color, width, closed: false, feather);

    private static float ResolveFeather(CanvasItem canvas, float feather)
    {
        if (feather <= 0.01f) return 0f;
        if (!canvas.IsInsideTree()) return feather;
        Transform2D xform = (canvas.GetViewport()?.GetFinalTransform() ?? Transform2D.Identity) * canvas.GetGlobalTransformWithCanvas();
        float scale = MathF.Min(xform.X.Length(), xform.Y.Length());
        if (!float.IsFinite(scale) || scale <= 0.001f) return feather;
        return feather / Math.Clamp(scale, 0.25f, 2.0f);
    }

    private static Vector2[] CleanPoints(Vector2[] source, bool closed)
    {
        var list = new List<Vector2>(source.Length);
        for (int i = 0; i < source.Length; i++)
        {
            Vector2 p = source[i];
            if (list.Count == 0 || list[^1].DistanceSquaredTo(p) > 1e-4f)
                list.Add(p);
        }
        if (closed && list.Count > 1 && list[0].DistanceSquaredTo(list[^1]) <= 1e-4f)
            list.RemoveAt(list.Count - 1);
        return list.ToArray();
    }
}

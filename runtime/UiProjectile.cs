using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Input-transparent directional trajectory, energy beam or slash effect driven by caller progress.</summary>
[GlobalClass]
public partial class UiProjectile : Control
{
    public Vector2 Origin { get; set; }
    public Vector2 Tip { get; set; }
    public Color Ink { get; set; } = Colors.White;
    public Color ChromaticInk { get; set; } = Colors.Transparent;
    public Color CoreInk { get; set; } = new(1f, .98f, .92f, 1f);
    public Color OutlineInk { get; set; } = new(.04f, .06f, .11f, .92f);
    public string Style { get; set; } = "beam";
    public float Width { get; set; } = 12f;
    public long Seed { get; set; }
    public int Particles { get; set; }
    public bool InkFlecks { get; set; }
    public float Progress { get; private set; }
    public bool Detailed { get; private set; } = true;

    public UiProjectile()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Configure(Vector2 origin, Vector2 tip, Color ink, string style = "beam", float width = 12f, long seed = 0, int particles = 0)
    {
        Origin = origin;
        Tip = tip;
        Ink = ink;
        Style = style;
        Width = Math.Max(2f, width);
        Seed = seed;
        Particles = Math.Max(0, particles);
        QueueRedraw();
    }

    public void Sample(float progress, bool detailed = true)
    {
        Progress = Math.Clamp(progress, 0f, 1f);
        Detailed = detailed;
        float alpha = Style == "slash"
            ? MathF.Sin(Math.Min(1f, Progress * 1.15f) * MathF.PI * .5f) * (1f - Progress * Progress)
            : 1f - MathF.Pow(Math.Max(0f, (Progress - .45f) / .55f), 2f);
        Modulate = new(1f, 1f, 1f, Math.Clamp(alpha, 0f, 1f));
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 delta = Tip - Origin;
        float length = delta.Length();
        if (length < 4f) return;
        Vector2 dir = delta / length;
        Vector2 normal = dir.Orthogonal();

        if (Style == "slash")
        {
            DrawSlash(Tip, dir, normal);
            return;
        }
        if (Style == "arc")
        {
            DrawArcStream(dir, normal, length);
            return;
        }
        if (Style == "bolt")
        {
            DrawBolt(dir, normal, length);
            return;
        }
        if (Style == "lightning")
        {
            DrawLightning(dir, normal, length);
            return;
        }
        if (Style == "shockwave")
        {
            DrawShockwave();
            return;
        }
        DrawBeam(dir, normal, length);
    }

    private void DrawLightning(Vector2 dir, Vector2 normal, float length)
    {
        float reach = UiTimeline.Ease(Math.Clamp(Progress / 0.45f, 0f, 1f));
        int segs = Detailed ? 7 : 4;
        var pts = new Vector2[segs + 1];
        pts[0] = Origin;
        for (int i = 1; i < segs; i++)
        {
            float t = i / (float)segs;
            float amp = (i % 2 == 0 ? 1f : -1f) * (14f + (Seed + i * 11) % 13) * MathF.Sin(t * MathF.PI);
            pts[i] = Origin + dir * (length * reach * t) + normal * amp;
        }
        pts[segs] = Origin + dir * (length * reach);

        float fade = 1f - Progress * Progress * 0.8f;
        float w = Width * (1.1f - 0.45f * Progress);
        bool chromatic = ChromaticInk.A > 0.01f;
        if (Detailed) DrawPolyline(pts, new Color(chromatic ? ChromaticInk : Ink, 0.28f * fade), w * 2.2f, true);
        DrawPolyline(pts, new Color(OutlineInk, OutlineInk.A * fade), w + 6f, true);
        if (chromatic)
        {
            var offPts = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) offPts[i] = pts[i] + normal * (w * 0.55f);
            DrawPolyline(offPts, new Color(ChromaticInk, 0.90f * fade), Math.Max(3f, w * 0.72f), true);
        }
        DrawPolyline(pts, new Color(Ink, 0.96f * fade), w, true);
        DrawPolyline(pts, new Color(CoreInk, 0.96f * fade), Math.Max(2f, w * 0.42f), true);
        if (InkFlecks && Detailed) DrawInkFlecks(Origin, Origin + dir * (length * reach), dir, normal, fade);
        if (Detailed && segs >= 5)
        {
            Vector2 forkRoot = pts[segs / 2];
            Vector2 forkTip = forkRoot + dir * (length * 0.16f) + normal * (((Seed % 2 == 0) ? 1f : -1f) * 34f);
            DrawLine(forkRoot, forkTip, new Color(OutlineInk, 0.9f * fade), w * 0.7f + 3f, true);
            DrawLine(forkRoot, forkTip, new Color(chromatic ? ChromaticInk : Ink, 0.9f * fade), w * 0.55f, true);
        }
    }

    private void DrawShockwave()
    {
        float r = 18f + (Width * 18f + 160f) * UiTimeline.Ease(Progress);
        float fade = 1f - Progress * Progress;
        float ringW = Math.Max(3f, Width * (1.25f - 0.7f * Progress));
        DrawArc(Origin, r, 0, Mathf.Tau, 36, new Color(OutlineInk, 0.92f * fade), ringW + 6f, true);
        if (ChromaticInk.A > 0.01f)
            DrawArc(Origin + new Vector2(4f, -3f), r * 0.94f, 0, Mathf.Tau, 32, new Color(ChromaticInk, 0.88f * fade), Math.Max(3f, ringW * 0.75f), true);
        DrawArc(Origin, r, 0, Mathf.Tau, 36, new Color(Ink, 0.95f * fade), ringW, true);
        DrawArc(Origin, r, 0, Mathf.Tau, 36, new Color(CoreInk, 0.90f * fade), Math.Max(2f, ringW * 0.36f), true);
        if (Detailed)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.Tau / 8f + (Seed % 17) * 0.12f;
                Vector2 v = Vector2.Right.Rotated(a);
                Color spokeCol = ChromaticInk.A > 0.01f && i % 2 == 1 ? ChromaticInk : Ink;
                DrawLine(Origin + v * (r * 0.85f), Origin + v * (r * 1.18f), new Color(spokeCol, 0.88f * fade), 4f, true);
            }
        }
    }

    private void DrawBeam(Vector2 dir, Vector2 normal, float length)
    {
        float reach = UiTimeline.Ease(Math.Clamp(Progress / .34f, 0f, 1f));
        float tail = UiTimeline.Ease(Math.Clamp((Progress - .28f) / .72f, 0f, 1f));
        Vector2 start = Origin + dir * (length * tail * .68f);
        Vector2 end = Origin + dir * (length * reach);
        if (start.DistanceTo(end) < 3f) return;

        float fade = 1f - Progress * Progress * .75f;
        float w = Width * (1.15f - .55f * Progress);
        bool chromatic = ChromaticInk.A > 0.01f;
        if (Detailed) DrawLine(start, end, new Color(chromatic ? ChromaticInk : Ink, .24f * fade), w * 2.4f, true);
        DrawLine(start, end, new Color(OutlineInk, OutlineInk.A * fade), w + 6f, true);
        if (chromatic)
            DrawLine(start + normal * (w * 0.48f), end + normal * (w * 0.48f), new Color(ChromaticInk, 0.92f * fade), Math.Max(3f, w * 0.72f), true);
        DrawLine(start, end, new Color(Ink, .95f * fade), w, true);
        DrawLine(start, end, new Color(CoreInk, .95f * fade), Math.Max(2f, w * .44f), true);

        if (Detailed)
        {
            float headR = w * (1.2f + .5f * (1f - Progress));
            DrawCircle(end, headR * 1.35f, new Color(chromatic ? ChromaticInk : Ink, .28f * fade), true, -1, true);
            DrawCircle(end, headR * .65f, new Color(CoreInk, .92f * fade), true, -1, true);
            DrawSparks(start, end, dir, normal, fade);
            if (InkFlecks) DrawInkFlecks(start, end, dir, normal, fade);
        }
    }

    private void DrawBolt(Vector2 dir, Vector2 normal, float length)
    {
        float headT = UiTimeline.Ease(Math.Clamp(Progress / .72f, 0f, 1f));
        float tailT = Math.Max(0f, headT - (Detailed ? .38f : .22f));
        Vector2 head = Origin + dir * (length * headT);
        Vector2 tail = Origin + dir * (length * tailT);
        float w = Width * (1f - .35f * Progress);
        float fade = 1f - Progress * Progress * .6f;

        Vector2[] spear = [
            head + dir * (w * 1.4f),
            head - dir * (w * .5f) + normal * (w * .75f),
            tail,
            head - dir * (w * .5f) - normal * (w * .75f)
        ];
        bool chromatic = ChromaticInk.A > 0.01f;
        if (Detailed) DrawLine(tail, head, new Color(chromatic ? ChromaticInk : Ink, .24f * fade), w * 2.2f, true);
        if (chromatic)
        {
            DrawSetTransform(normal * (w * 0.42f));
            DrawColoredPolygon(spear, new Color(ChromaticInk, .90f * fade));
            DrawSetTransform(Vector2.Zero);
        }
        DrawColoredPolygon(spear, new Color(Ink, .96f * fade));
        DrawPolyline([spear[0], spear[1], spear[2], spear[3], spear[0]], new Color(OutlineInk, .9f * fade), 2.5f, true);

        Vector2[] core = [
            head + dir * (w * .85f),
            head - dir * (w * .3f) + normal * (w * .32f),
            head.Lerp(tail, .65f),
            head - dir * (w * .3f) - normal * (w * .32f)
        ];
        DrawColoredPolygon(core, new Color(CoreInk, .95f * fade));
        if (Detailed)
        {
            DrawSparks(tail, head, dir, normal, fade);
            if (InkFlecks) DrawInkFlecks(tail, head, dir, normal, fade);
        }
    }

    private void DrawArcStream(Vector2 dir, Vector2 normal, float length)
    {
        Vector2 side = normal.Y < 0 ? normal : -normal;
        float lift = Math.Min(150f, length * .32f);
        Vector2 control = Origin.Lerp(Tip, .5f) + side * lift;
        float headT = UiTimeline.Ease(Math.Clamp(Progress / .76f, 0f, 1f));
        float tailT = Math.Max(0f, headT - .42f);
        const int steps = 16;
        var points = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = Mathf.Lerp(tailT, headT, i / (float)steps);
            points[i] = Quadratic(Origin, control, Tip, t);
        }
        float fade = 1f - Progress * Progress * .7f;
        float w = Width * .85f;
        bool chromatic = ChromaticInk.A > 0.01f;
        if (Detailed) DrawPolyline(points, new Color(chromatic ? ChromaticInk : Ink, .24f * fade), w * 2.3f, true);
        DrawPolyline(points, new Color(OutlineInk, .85f * fade), w + 5f, true);
        if (chromatic)
        {
            DrawSetTransform(normal * (w * 0.48f));
            DrawPolyline(points, new Color(ChromaticInk, .90f * fade), Math.Max(3f, w * .72f), true);
            DrawSetTransform(Vector2.Zero);
        }
        DrawPolyline(points, new Color(Ink, .94f * fade), w, true);
        DrawPolyline(points, new Color(CoreInk, .9f * fade), Math.Max(2f, w * .4f), true);
        if (Detailed)
        {
            DrawCircle(points[^1], w * .95f, new Color(CoreInk, .92f * fade), true, -1, true);
            if (InkFlecks) DrawInkFlecks(points[0], points[^1], dir, normal, fade);
        }
    }

    private void DrawSlash(Vector2 center, Vector2 dir, Vector2 normal)
    {
        float sweep = UiTimeline.Ease(Math.Clamp(Progress / .55f, 0f, 1f));
        float radius = Width * 4.4f + Progress * 18f;
        float baseAngle = dir.Angle();
        float startAngle = baseAngle - 1.18f;
        float endAngle = Mathf.Lerp(startAngle + .25f, baseAngle + 1.18f, sweep);
        const int segs = 12;
        var outer = new Vector2[segs + 1];
        var inner = new Vector2[segs + 1];
        float thickness = Width * 1.45f * (1f - Progress * .65f);
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float angle = Mathf.Lerp(startAngle, endAngle, u);
            float taper = MathF.Sin(u * MathF.PI);
            Vector2 radial = Vector2.Right.Rotated(angle);
            Vector2 arcCenter = center - dir * (radius * .35f);
            outer[i] = arcCenter + radial * (radius + thickness * .45f * taper);
            inner[segs - i] = arcCenter + radial * (radius - thickness * .65f * taper);
        }
        var crescent = new Vector2[(segs + 1) * 2];
        Array.Copy(outer, 0, crescent, 0, segs + 1);
        Array.Copy(inner, 0, crescent, segs + 1, segs + 1);
        float fade = 1f - Progress * Progress;
        bool chromatic = ChromaticInk.A > 0.01f;
        if (Detailed) DrawPolyline(outer, new Color(chromatic ? ChromaticInk : Ink, .32f * fade), thickness * 1.7f, true);
        if (chromatic)
        {
            DrawSetTransform(normal * (thickness * 0.36f));
            DrawColoredPolygon(crescent, new Color(ChromaticInk, .92f * fade));
            DrawSetTransform(Vector2.Zero);
        }
        DrawColoredPolygon(crescent, new Color(Ink, .94f * fade));
        DrawPolyline(outer, new Color(OutlineInk, .92f * fade), 3.2f, true);
        DrawPolyline(outer, new Color(CoreInk, .96f * fade), Math.Max(2f, thickness * .34f), true);
        if (InkFlecks && Detailed) DrawInkFlecks(center - dir * radius, center + dir * (radius * 0.5f), dir, normal, fade);
    }

    private void DrawInkFlecks(Vector2 start, Vector2 end, Vector2 dir, Vector2 normal, float fade)
    {
        for (int i = 0; i < 8; i++)
        {
            float frac = 0.25f + (i * 0.11f) % 0.72f;
            float side = (i % 2 == 0 ? 1f : -1f) * (10f + (i * 9 + Math.Abs(Seed % 13)) % 22f) * (0.7f + Progress * 0.6f);
            Vector2 pos = start.Lerp(end, frac) + normal * side + dir * ((i % 3) * 6f);
            float r = i % 3 == 0 ? 4.2f : 2.6f;
            DrawCircle(pos, r, new Color(OutlineInk, 0.92f * fade), true, -1, true);
        }
    }

    private void DrawSparks(Vector2 start, Vector2 end, Vector2 dir, Vector2 normal, float fade)
    {
        int count = Math.Min(Particles, 12);
        for (int i = 0; i < count; i++)
        {
            float frac = ((i * .37f + (Seed % 31) * .03f) % 1f);
            float side = ((i % 2 == 0 ? 1f : -1f) * (6f + (i * 7 % 17)) * (1f + Progress * .8f));
            Vector2 pos = start.Lerp(end, frac) + normal * side;
            Vector2 tail = pos - dir * (8f + i % 5 * 3f);
            DrawLine(pos, tail, new Color(i % 3 == 0 ? CoreInk : Ink, .85f * fade), 2f, true);
        }
    }

    private static Vector2 Quadratic(Vector2 a, Vector2 b, Vector2 c, float t)
    {
        float inv = 1f - t;
        return inv * inv * a + 2f * inv * t * b + t * t * c;
    }
}

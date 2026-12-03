using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Input-transparent comic book panel/portrait frame and speech-bubble container with white comic gutters, dual chromatic drop shadows, halftone dots and unbroken ink outlines.</summary>
[GlobalClass]
public partial class UiComicFrame : Control
{
    [Export] public Color FillColor { get; set; } = new(0.11f, 0.14f, 0.30f, 1.0f);
    [Export] public Color GutterColor { get; set; } = new(1.0f, 0.97f, 0.91f, 1.0f);
    [Export] public Color InkColor { get; set; } = new(0.02f, 0.024f, 0.047f, 1.0f);
    [Export] public Color AccentColor { get; set; } = new(0.0f, 0.94f, 1.0f, 1.0f);
    [Export] public Color ShadowColorA { get; set; } = new(0.0f, 0.94f, 1.0f, 0.95f);
    [Export] public Color ShadowColorB { get; set; } = new(1.0f, 0.12f, 0.43f, 0.92f);
    [Export] public Vector2 ShadowOffsetA { get; set; } = new(-7f, 7f);
    [Export] public Vector2 ShadowOffsetB { get; set; } = new(8f, 8f);
    [Export] public float GutterWidth { get; set; } = 6f;
    [Export] public float BorderWidth { get; set; } = 4.5f;
    [Export] public float SkewPixels { get; set; }
    [Export] public float TopTiltPixels { get; set; }
    [Export] public float HalftoneStrength { get; set; } = 0.22f;
    [Export] public float HalftoneScale { get; set; } = 11f;
    [Export] public bool HasTail { get; set; }
    [Export] public float TailOffsetRatio { get; set; } = 0.36f;
    [Export] public float TailWidth { get; set; } = 16f;
    [Export] public Vector2 TailTipOffset { get; set; } = new(-10f, 22f);
    [Export] public float ChamferSize { get; set; }
    [Export] public Color InnerTrimColor { get; set; } = Colors.Transparent;
    [Export] public float InnerTrimWidth { get; set; }
    [Export] public bool CornerNotches { get; set; }
    [Export] public float HeaderHeight { get; set; }
    [Export] public Color HeaderColor { get; set; } = Colors.Transparent;
    [Export] public float LipDepth { get; set; } = 6f;

    public int Detail { get; private set; } = 2;
    private Texture2D? halftoneTexture;
    private Viewport? boundViewport;

    public UiComicFrame()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = false;
        TextureRepeat = TextureRepeatEnum.Enabled;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Resized += QueueRedraw;
    }

    public override void _EnterTree()
    {
        halftoneTexture ??= UiHalftone.Acquire();
        if (boundViewport != GetViewport())
        {
            if (boundViewport != null && GodotObject.IsInstanceValid(boundViewport))
                boundViewport.SizeChanged -= QueueRedraw;
            boundViewport = GetViewport();
            if (boundViewport != null)
                boundViewport.SizeChanged += QueueRedraw;
        }
        QueueRedraw();
    }

    public override void _ExitTree()
    {
        if (boundViewport != null && GodotObject.IsInstanceValid(boundViewport))
            boundViewport.SizeChanged -= QueueRedraw;
        boundViewport = null;
        if (halftoneTexture == null) return;
        halftoneTexture = null;
        UiHalftone.Release();
    }

    public void ConfigureFrame(Color fill, Color gutter, Color ink, Color accent, float gutterWidth = 6f,
        float borderWidth = 4.5f, float skewPixels = 0f, float topTiltPixels = 0f,
        Vector2 shadowOffsetA = default, Color shadowColorA = default,
        Vector2 shadowOffsetB = default, Color shadowColorB = default,
        float halftoneStrength = 0.22f)
    {
        FillColor = fill;
        GutterColor = gutter;
        InkColor = ink;
        AccentColor = accent;
        GutterWidth = Math.Max(0f, gutterWidth);
        BorderWidth = Math.Max(1f, borderWidth);
        SkewPixels = skewPixels;
        TopTiltPixels = topTiltPixels;
        if (shadowOffsetA != Vector2.Zero) ShadowOffsetA = shadowOffsetA;
        ShadowColorA = shadowColorA;
        if (shadowOffsetB != Vector2.Zero) ShadowOffsetB = shadowOffsetB;
        ShadowColorB = shadowColorB;
        HalftoneStrength = Math.Clamp(halftoneStrength, 0f, 1f);
        QueueRedraw();
    }

    public void ConfigureBubble(Color fill, Color ink, Color shadow, float borderWidth = 4f, float skewPixels = 8f,
        float tailOffsetRatio = 0.36f, float tailWidth = 16f, Vector2 tailTipOffset = default, float halftoneStrength = 0.18f)
    {
        FillColor = fill;
        GutterColor = Colors.Transparent;
        GutterWidth = 0f;
        InkColor = ink;
        AccentColor = fill.Lightened(0.25f);
        ShadowColorA = shadow;
        ShadowOffsetA = new(4f, 5f);
        ShadowColorB = Colors.Transparent;
        BorderWidth = Math.Max(1.5f, borderWidth);
        SkewPixels = skewPixels;
        TopTiltPixels = 0f;
        HasTail = true;
        TailOffsetRatio = Math.Clamp(tailOffsetRatio, 0.15f, 0.85f);
        TailWidth = Math.Max(6f, tailWidth);
        TailTipOffset = tailTipOffset == Vector2.Zero ? new(-10f, 20f) : tailTipOffset;
        HalftoneStrength = Math.Clamp(halftoneStrength, 0f, 1f);
        QueueRedraw();
    }

    public void SetDetail(int level)
    {
        Detail = Math.Clamp(level, 0, 2);
        QueueRedraw();
    }

    public override void _Draw()
    {
        float w = Size.X, h = Size.Y;
        if (w < 6f || h < 6f) return;

        Vector2[] outer = BuildOuterPolygon(w, h);
        Vector2[] inner = BuildInnerPolygon(w, h);

        if (ShadowColorB.A > 0.01f)
        {
            DrawSetTransform(ShadowOffsetB);
            UiVector.DrawPolygonAA(this, outer, ShadowColorB);
            DrawSetTransform(Vector2.Zero);
        }
        if (ShadowColorA.A > 0.01f)
        {
            DrawSetTransform(ShadowOffsetA);
            UiVector.DrawPolygonAA(this, outer, ShadowColorA);
            DrawSetTransform(Vector2.Zero);
        }

        if (GutterWidth > 0.5f && GutterColor.A > 0.01f)
        {
            UiVector.DrawPolygonAA(this, outer, GutterColor);
            UiVector.DrawPolylineAA(this, outer, InkColor, BorderWidth, closed: true);
            UiVector.DrawPolygonAA(this, inner, FillColor);
            DrawHalftoneInside(inner, w, h);
            UiVector.DrawPolylineAA(this, inner, InkColor, Math.Max(2f, BorderWidth * 0.72f), closed: true);
        }
        else
        {
            if (LipDepth > 0.5f && FillColor.A > 0.25f)
            {
                DrawSetTransform(new(0f, LipDepth));
                UiVector.DrawPolygonAA(this, outer, AccentColor.Darkened(0.42f));
                UiVector.DrawPolylineAA(this, outer, InkColor, BorderWidth, closed: true);
                DrawSetTransform(Vector2.Zero);
            }

            float bezel = Math.Clamp(BorderWidth + 2.5f, 5.5f, Math.Min(w, h) * 0.14f);
            Vector2[] innerWell = BuildChamferedInset(w, h, bezel);
            bool drawTray = w > 28f && h > 28f && AccentColor.A > 0.05f;

            if (drawTray)
            {
                UiVector.DrawPolygonAA(this, outer, AccentColor);
                float cTop = ChamferSize > 0.5f ? Math.Clamp(ChamferSize, 2f, Math.Min(w, h) * 0.28f) : 4f;
                UiVector.DrawLineAA(this, new(cTop + 2f, BorderWidth * 0.55f), new(w - cTop - 2f, BorderWidth * 0.55f),
                    AccentColor.Lightened(0.30f), 2.5f);
                UiVector.DrawPolygonAA(this, innerWell, FillColor);

                if (HeaderHeight > 10f && HeaderHeight < h - bezel - 6f)
                {
                    float hdrBot = Math.Min(HeaderHeight, h - bezel - 6f);
                    Vector2[] hdrPoly = ClipPolygonAboveY(innerWell, hdrBot);
                    if (hdrPoly.Length >= 3)
                    {
                        Color hdrFill = HeaderColor.A > 0.01f ? HeaderColor : FillColor.Darkened(0.24f);
                        UiVector.DrawPolygonAA(this, hdrPoly, hdrFill);
                        UiVector.DrawLineAA(this, new(bezel, hdrBot), new(w - bezel, hdrBot), AccentColor, 3.0f);
                    }
                }
                else
                {
                    float cIn = ChamferSize > 0.5f ? Math.Clamp(ChamferSize - bezel * 0.4f, 2f, Math.Min(w, h) * 0.25f) : 2f;
                    UiVector.DrawLineAA(this, new(bezel + cIn, bezel + 1.5f), new(w - bezel - cIn, bezel + 1.5f),
                        new Color(InkColor, 0.36f), 3.0f);
                }

                DrawHalftoneInside(innerWell, w, h);
                UiVector.DrawPolylineAA(this, innerWell, new Color(InkColor, 0.85f), 2.0f, closed: true);
            }
            else
            {
                UiVector.DrawPolygonAA(this, outer, FillColor);
                DrawHalftoneInside(outer, w, h);
            }

            UiVector.DrawPolylineAA(this, outer, InkColor, BorderWidth, closed: true);
        }
    }

    private static Vector2[] ClipPolygonAboveY(Vector2[] poly, float yMax)
    {
        if (poly.Length < 3) return [];
        var result = new System.Collections.Generic.List<Vector2>(poly.Length + 2);
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
            bool aIn = a.Y <= yMax;
            bool bIn = b.Y <= yMax;
            if (aIn) result.Add(a);
            if (aIn != bIn && Math.Abs(b.Y - a.Y) > 0.001f)
            {
                float t = (yMax - a.Y) / (b.Y - a.Y);
                result.Add(a.Lerp(b, t));
            }
        }
        return [.. result];
    }

    private void DrawHalftoneInside(Vector2[] clipPoly, float w, float h)
    {
        if (Detail < 1 || HalftoneStrength <= 0.001f || FillColor.A <= 0.05f || clipPoly.Length < 3) return;
        var colors = new Color[clipPoly.Length];
        float invW = 1f / Math.Max(1f, w), invH = 1f / Math.Max(1f, h);
        for (int i = 0; i < clipPoly.Length; i++)
        {
            float u = Math.Clamp(clipPoly[i].X * invW, 0f, 1f);
            float v = Math.Clamp(clipPoly[i].Y * invH, 0f, 1f);
            float edge = Math.Max(u, 1f - v) * 0.85f;
            float alpha = Math.Max(0f, edge - 0.18f) * HalftoneStrength;
            colors[i] = new Color(AccentColor.R, AccentColor.G, AccentColor.B, alpha);
        }
        UiHalftone.DrawPolygon(this, halftoneTexture, clipPoly, colors, Math.Max(8f, HalftoneScale));
    }

    private Vector2[] BuildOuterPolygon(float w, float h)
    {
        if (ChamferSize > 0.5f && !HasTail && MathF.Abs(SkewPixels) < 0.5f && MathF.Abs(TopTiltPixels) < 0.5f)
        {
            float c = Math.Clamp(ChamferSize, 2f, Math.Min(w, h) * 0.28f);
            return [
                new(c, 0f), new(w - c, 0f),
                new(w, c), new(w, h - c),
                new(w - c, h), new(c, h),
                new(0f, h - c), new(0f, c)
            ];
        }
        float s = Math.Clamp(SkewPixels, -w * 0.25f, w * 0.25f);
        float sTop = Math.Max(0f, s), sBot = Math.Max(0f, -s);
        float topDropL = TopTiltPixels < 0f ? -TopTiltPixels : 0f;
        float topDropR = TopTiltPixels > 0f ? TopTiltPixels : 0f;

        Vector2 tl = new(sTop, topDropL);
        Vector2 tr = new(w - sBot, topDropR);
        Vector2 br = new(w - sTop, h);
        Vector2 bl = new(sBot, h);

        if (!HasTail)
            return [tl, tr, br, bl];

        Vector2 baseMid = bl.Lerp(br, TailOffsetRatio);
        Vector2 edgeDir = (br - bl).Normalized();
        Vector2 tR = baseMid + edgeDir * (TailWidth * 0.5f);
        Vector2 tL = baseMid - edgeDir * (TailWidth * 0.5f);
        Vector2 tip = baseMid + TailTipOffset;
        return [tl, tr, br, tR, tip, tL, bl];
    }

    private Vector2[] BuildChamferedInset(float w, float h, float inset)
    {
        float c = ChamferSize > 0.5f ? Math.Clamp(ChamferSize - inset * 0.4f, 2f, Math.Min(w, h) * 0.25f) : 0f;
        if (c > 0.5f)
        {
            return [
                new(inset + c, inset), new(w - inset - c, inset),
                new(w - inset, inset + c), new(w - inset, h - inset - c),
                new(w - inset - c, h - inset), new(inset + c, h - inset),
                new(inset, h - inset - c), new(inset, inset + c)
            ];
        }
        float s = Math.Clamp(SkewPixels, -w * 0.25f, w * 0.25f);
        float sTop = Math.Max(0f, s), sBot = Math.Max(0f, -s);
        float topDropL = TopTiltPixels < 0f ? -TopTiltPixels : 0f;
        float topDropR = TopTiltPixels > 0f ? TopTiltPixels : 0f;
        return [
            new(sTop + inset, topDropL + inset),
            new(w - sBot - inset, topDropR + inset),
            new(w - sTop - inset, h - inset),
            new(sBot + inset, h - inset)
        ];
    }

    private Vector2[] BuildInnerPolygon(float w, float h)
    {
        float pad = Math.Max(0f, GutterWidth);
        if (pad <= 0.1f) return BuildOuterPolygon(w, h);
        float s = Math.Clamp(SkewPixels, -w * 0.25f, w * 0.25f);
        float sTop = Math.Max(0f, s), sBot = Math.Max(0f, -s);
        float topDropL = TopTiltPixels < 0f ? -TopTiltPixels : 0f;
        float topDropR = TopTiltPixels > 0f ? TopTiltPixels : 0f;
        return [
            new(sTop + pad, topDropL + pad),
            new(w - sBot - pad, topDropR + pad),
            new(w - sTop - pad, h - pad),
            new(sBot + pad, h - pad)
        ];
    }
}

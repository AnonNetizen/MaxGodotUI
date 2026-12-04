using Godot;
using System;
using System.Collections.Generic;

namespace MaxGodotUI;

public sealed record UiSpotlightTarget(Func<Rect2?> ResolveRect, Color AccentColor, float Padding = 10f);

public sealed record UiSpotlightArrow(Func<Rect2?> ResolveFrom, Func<Rect2?> ResolveTo, Color Ink);

public sealed class UiSpotlightStyle
{
    public Font? HeadingFont { get; set; }
    public Font? BodyFont { get; set; }
    public Color ScrimColor { get; set; } = new("070c18");
    public Color PanelFill { get; set; } = new("182842", 0.97f);
    public Color HeaderFill { get; set; } = new("101c30", 1.0f);
    public Color Ink { get; set; } = new("0b1322", 1.0f);
    public Color Accent { get; set; } = new("18e4eb", 1.0f);
    public Color SecondaryAccent { get; set; } = new("ffd93d", 1.0f);
    public Color TextColor { get; set; } = Colors.White;
    public Color BodyColor { get; set; } = new("d7e7fa", 1.0f);
    public Color ConfirmFill { get; set; } = new("18c973", 1.0f);
    public Color SkipFill { get; set; } = new("253a59", 1.0f);
}

/// <summary>Input-transparent spotlight mask, animated comic focus brackets, directional arrow, and compact coach card.</summary>
[GlobalClass]
public partial class UiSpotlightGuide : Control
{
    public UiSpotlightStyle Style { get; set; } = new();
    public Vector2 CanvasSize { get; set; } = new(1920f, 1080f);

    private readonly ColorRect scrim;
    private readonly SpotlightVectorLayer vectorLayer;
    private readonly Control coachCard;
    private readonly UiComicFrame coachFrame;
    private readonly Label tagLbl;
    private readonly Label titleLbl;
    private readonly Label bodyLbl;
    private readonly UiComicButton confirmBtn;
    private readonly UiComicButton skipBtn;

    private ShaderMaterial? scrimMaterial;
    private IReadOnlyList<UiSpotlightTarget> targets = [];
    private UiSpotlightArrow? arrow;
    private Func<IReadOnlyList<Rect2>, Rect2>? coachRectResolver;
    private Rect2 fallbackCoachRect = new(560f, 24f, 800f, 150f);
    private float scrimAlpha = 0.52f;
    private double clock;
    private int detail = 2;
    private float pulseTimer;
    private Action? onConfirm;
    private Action? onSkip;

    private readonly List<(Rect2 Rect, Color Accent)> resolvedTargets = new(4);
    private (Vector2 From, Vector2 To, Color Ink)? resolvedArrow;

    public string CurrentStepTag => tagLbl.Text;
    public string CurrentTitle => titleLbl.Text;

    public UiSpotlightGuide()
    {
        Name = "UiSpotlightGuide";
        MouseFilter = MouseFilterEnum.Ignore;
        Position = Vector2.Zero;
        Size = CanvasSize;

        scrim = new ColorRect
        {
            Name = "SpotlightScrim",
            Position = Vector2.Zero,
            Size = CanvasSize,
            MouseFilter = MouseFilterEnum.Ignore,
            Color = Colors.White
        };
        AddChild(scrim);

        vectorLayer = new SpotlightVectorLayer
        {
            Name = "SpotlightVectors",
            GuideOwner = this,
            Position = Vector2.Zero,
            Size = CanvasSize,
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(vectorLayer);

        coachCard = new Control
        {
            Name = "CoachCard",
            Position = fallbackCoachRect.Position,
            Size = fallbackCoachRect.Size,
            PivotOffset = fallbackCoachRect.Size * 0.5f,
            MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(coachCard);

        coachFrame = new UiComicFrame
        {
            Name = "CoachFrame",
            Position = Vector2.Zero,
            Size = fallbackCoachRect.Size,
            MouseFilter = MouseFilterEnum.Ignore
        };
        coachCard.AddChild(coachFrame);

        tagLbl = new Label
        {
            Name = "StepTag",
            Position = new(18f, 8f),
            Size = new(170f, 32f),
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        coachCard.AddChild(tagLbl);

        titleLbl = new Label
        {
            Name = "Title",
            Position = new(18f, 8f),
            Size = new(420f, 34f),
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            MouseFilter = MouseFilterEnum.Ignore
        };
        coachCard.AddChild(titleLbl);

        skipBtn = new UiComicButton
        {
            Name = "SkipGuideButton",
            Position = new(0f, 7f),
            Size = new(126f, 34f),
            MouseFilter = MouseFilterEnum.Stop
        };
        skipBtn.Pressed += () => onSkip?.Invoke();
        coachCard.AddChild(skipBtn);

        bodyLbl = new Label
        {
            Name = "Body",
            Position = new(18f, 54f),
            Size = new(420f, 80f),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore
        };
        coachCard.AddChild(bodyLbl);

        confirmBtn = new UiComicButton
        {
            Name = "ConfirmGuideButton",
            Position = new(0f, 0f),
            Size = new(220f, 44f),
            MouseFilter = MouseFilterEnum.Stop,
            Visible = false
        };
        confirmBtn.Pressed += () => onConfirm?.Invoke();
        coachCard.AddChild(confirmBtn);
    }

    public override void _ExitTree()
    {
        scrim.Material = null;
        scrimMaterial = null;
    }

    public void ConfigureStep(
        IReadOnlyList<UiSpotlightTarget> targets,
        UiSpotlightArrow? arrow,
        Rect2 fallbackCoachRect,
        Func<IReadOnlyList<Rect2>, Rect2>? coachRectResolver,
        string stepTag,
        string title,
        string body,
        float scrimAlpha = 0.52f,
        string? confirmText = null,
        Action? onConfirm = null,
        string? skipText = null,
        Action? onSkip = null)
    {
        this.targets = targets;
        this.arrow = arrow;
        this.fallbackCoachRect = fallbackCoachRect;
        this.coachRectResolver = coachRectResolver;
        this.scrimAlpha = Math.Clamp(scrimAlpha, 0f, 0.90f);
        this.onConfirm = onConfirm;
        this.onSkip = onSkip;

        tagLbl.Text = stepTag;
        titleLbl.Text = title;
        bodyLbl.Text = body;

        bool hasConfirm = !string.IsNullOrEmpty(confirmText) && onConfirm != null;
        confirmBtn.Visible = hasConfirm;
        confirmBtn.Disabled = !hasConfirm;
        confirmBtn.Text = confirmText ?? "";

        bool hasSkip = !string.IsNullOrEmpty(skipText) && onSkip != null;
        skipBtn.Visible = hasSkip;
        skipBtn.Disabled = !hasSkip;
        skipBtn.Text = skipText ?? "";

        ApplyStyle();
        UpdateSurface(clock, detail);
    }

    public void PulseCoach()
    {
        pulseTimer = 0.34f;
    }

    public void UpdateSurface(double hostClock, int hostDetail, double delta = 0.016)
    {
        clock = hostClock;
        detail = Math.Clamp(hostDetail, 0, 2);
        Size = CanvasSize;
        scrim.Size = CanvasSize;
        vectorLayer.Size = CanvasSize;

        resolvedTargets.Clear();
        var rects = new List<Rect2>(targets.Count);
        foreach (var t in targets)
        {
            if (t.ResolveRect() is { } r && r.Size.X > 1f && r.Size.Y > 1f)
            {
                Rect2 padded = r.Grow(t.Padding);
                resolvedTargets.Add((padded, t.AccentColor));
                rects.Add(padded);
            }
        }

        resolvedArrow = null;
        if (arrow != null && arrow.ResolveFrom() is { } fromRect && arrow.ResolveTo() is { } toRect)
        {
            Vector2 fromCenter = fromRect.GetCenter();
            Vector2 toCenter = toRect.GetCenter();
            if (fromCenter.DistanceTo(toCenter) > 18f)
            {
                Vector2 dir = (toCenter - fromCenter).Normalized();
                Vector2 start = IntersectRectBorder(fromRect, fromCenter, dir) + dir * 10f;
                Vector2 end = IntersectRectBorder(toRect, toCenter, -dir) - dir * 12f;
                if (start.DistanceTo(end) > 12f)
                    resolvedArrow = (start, end, arrow.Ink);
            }
        }

        Rect2 nextCoach = coachRectResolver != null ? coachRectResolver(rects) : fallbackCoachRect;
        LayoutCoachCard(nextCoach);

        if (pulseTimer > 0f && detail > 0)
        {
            pulseTimer = MathF.Max(0f, pulseTimer - (float)Math.Max(0.0, delta));
            float t = MathF.Sin((pulseTimer / 0.34f) * MathF.PI);
            coachCard.Scale = Vector2.One * (1f + 0.06f * t);
        }
        else
        {
            coachCard.Scale = Vector2.One;
        }

        UpdateScrimShader();
        skipBtn.SetDetail(detail);
        confirmBtn.SetDetail(detail);
        if (detail == 2 && confirmBtn.Visible)
        {
            confirmBtn.IdlePulse = true;
            confirmBtn.UpdatePulse(clock);
        }
        vectorLayer.QueueRedraw();
    }

    private void ApplyStyle()
    {
        coachFrame.FillColor = Style.PanelFill;
        coachFrame.GutterColor = Colors.Transparent;
        coachFrame.GutterWidth = 0f;
        coachFrame.InkColor = Style.Ink;
        coachFrame.AccentColor = Style.Accent;
        coachFrame.BorderWidth = 4.2f;
        coachFrame.ChamferSize = 12f;
        coachFrame.HeaderHeight = 46f;
        coachFrame.HeaderColor = Style.HeaderFill;
        coachFrame.LipDepth = 6f;
        coachFrame.HalftoneStrength = 0f;
        coachFrame.ShadowOffsetA = new(6f, 7f);
        coachFrame.ShadowColorA = new Color(Style.Ink, 0.92f);
        coachFrame.ShadowOffsetB = Vector2.Zero;
        coachFrame.ShadowColorB = Colors.Transparent;
        coachFrame.SetDetail(detail);

        StyleLabel(tagLbl, Style.HeadingFont, 14, Style.SecondaryAccent, Style.Ink, 3);
        StyleLabel(titleLbl, Style.HeadingFont, 19, Style.TextColor, Style.Ink, 4);
        StyleLabel(bodyLbl, Style.BodyFont, 18, Style.BodyColor, Style.Ink, 2);

        skipBtn.ConfigureStyle("cut", Style.SkipFill, Style.SkipFill.Lightened(0.16f), Style.SkipFill.Darkened(0.14f),
            Style.SkipFill.Darkened(0.28f), Style.Ink, new Color(Style.Ink, 0.85f), Colors.Transparent, Style.Accent,
            borderWidth: 2.6f, cutSize: 7f, halftoneStrength: 0f);
        skipBtn.AddThemeFontSizeOverride("font_size", 14);
        skipBtn.AddThemeColorOverride("font_color", Style.BodyColor);
        if (Style.HeadingFont != null) skipBtn.AddThemeFontOverride("font", Style.HeadingFont);

        confirmBtn.ConfigureStyle("blade", Style.ConfirmFill, Style.ConfirmFill.Lightened(0.14f), Style.ConfirmFill.Darkened(0.15f),
            Style.ConfirmFill.Darkened(0.35f), Style.Ink, Style.Ink, Colors.Transparent, Style.SecondaryAccent,
            borderWidth: 3.4f, skewPixels: 10f, halftoneStrength: 0f);
        confirmBtn.AddThemeFontSizeOverride("font_size", 18);
        confirmBtn.AddThemeColorOverride("font_color", Colors.White);
        if (Style.HeadingFont != null) confirmBtn.AddThemeFontOverride("font", Style.HeadingFont);
    }

    private static void StyleLabel(Label lbl, Font? font, int fontSize, Color fontColor, Color outline, int outlineSize)
    {
        if (font != null) lbl.AddThemeFontOverride("font", font);
        lbl.AddThemeFontSizeOverride("font_size", fontSize);
        lbl.AddThemeColorOverride("font_color", fontColor);
        lbl.AddThemeColorOverride("font_outline_color", outline);
        lbl.AddThemeConstantOverride("outline_size", outlineSize);
    }

    private void LayoutCoachCard(Rect2 rect)
    {
        coachCard.Position = rect.Position;
        coachCard.Size = rect.Size;
        coachCard.PivotOffset = rect.Size * 0.5f;
        coachFrame.Size = rect.Size;

        float w = rect.Size.X;
        float h = rect.Size.Y;
        float skipW = 98f;
        float rightPad = skipBtn.Visible ? skipW + 18f : 16f;
        tagLbl.Position = new(14f, 6f);
        tagLbl.Size = new(96f, 34f);

        titleLbl.Position = new(112f, 6f);
        titleLbl.Size = new(MathF.Max(140f, w - 112f - rightPad), 34f);

        if (skipBtn.Visible)
        {
            skipBtn.Position = new(w - skipW - 12f, 7f);
            skipBtn.Size = new(skipW, 32f);
        }

        float bottomReserved = confirmBtn.Visible ? 60f : 12f;
        bodyLbl.Position = new(18f, 54f);
        bodyLbl.Size = new(MathF.Max(140f, w - 36f), MathF.Max(40f, h - 54f - bottomReserved));

        if (confirmBtn.Visible)
        {
            float btnW = MathF.Min(290f, w - 36f);
            confirmBtn.Position = new((w - btnW) * 0.5f, h - 52f);
            confirmBtn.Size = new(btnW, 40f);
        }
    }

    private void UpdateScrimShader()
    {
        if (scrimAlpha <= 0.001f)
        {
            scrim.Visible = false;
            return;
        }
        scrim.Visible = true;
        scrimMaterial ??= UiShaders.Material("spotlight_mask");
        if (scrim.Material != scrimMaterial) scrim.Material = scrimMaterial;

        scrimMaterial.SetShaderParameter("scrim_color", new Color(Style.ScrimColor, scrimAlpha));
        int count = Math.Min(4, resolvedTargets.Count);
        scrimMaterial.SetShaderParameter("cutout_count", count);
        scrimMaterial.SetShaderParameter("feather", detail == 0 ? 3f : 12f);
        scrimMaterial.SetShaderParameter("corner_radius", 12f);
        for (int i = 0; i < 4; i++)
        {
            Vector4 vec = i < count
                ? new Vector4(resolvedTargets[i].Rect.Position.X, resolvedTargets[i].Rect.Position.Y,
                    resolvedTargets[i].Rect.Size.X, resolvedTargets[i].Rect.Size.Y)
                : Vector4.Zero;
            scrimMaterial.SetShaderParameter($"cutout_{i}", vec);
        }
    }

    private static Vector2 IntersectRectBorder(Rect2 rect, Vector2 center, Vector2 dir)
    {
        Vector2 half = rect.Size * 0.5f;
        float rx = MathF.Abs(dir.X) > 0.001f ? half.X / MathF.Abs(dir.X) : float.PositiveInfinity;
        float ry = MathF.Abs(dir.Y) > 0.001f ? half.Y / MathF.Abs(dir.Y) : float.PositiveInfinity;
        float scale = MathF.Min(rx, ry);
        return center + dir * (float.IsFinite(scale) ? scale : 0f);
    }

    private void DrawVectors(Control canvas)
    {
        float pulse = detail == 2 ? 0.5f + 0.5f * MathF.Sin((float)(clock * 4.4)) : 0.5f;
        float expand = detail == 2 ? pulse * 5f : 0f;

        foreach (var (rect, accent) in resolvedTargets)
        {
            Rect2 r = rect.Grow(expand);
            float x = r.Position.X;
            float y = r.Position.Y;
            float w = r.Size.X;
            float h = r.Size.Y;
            float c = 10f;
            Vector2[] frame =
            [
                new(x + c, y), new(x + w - c, y), new(x + w, y + c), new(x + w, y + h - c),
                new(x + w - c, y + h), new(x + c, y + h), new(x, y + h - c), new(x, y + c)
            ];
            UiVector.DrawPolylineAA(canvas, frame, new Color(Style.Ink, 0.92f), 7f, closed: true);
            UiVector.DrawPolylineAA(canvas, frame, accent, 3.4f, closed: true);

            // Bold comic L-brackets on the four corners
            float arm = Math.Clamp(MathF.Min(w, h) * 0.22f, 12f, 28f);
            float pad = 7f;
            Vector2[][] corners =
            [
                [new(x - pad, y - pad + arm), new(x - pad, y - pad), new(x - pad + arm, y - pad)],
                [new(x + w + pad - arm, y - pad), new(x + w + pad, y - pad), new(x + w + pad, y - pad + arm)],
                [new(x + w + pad, y + h + pad - arm), new(x + w + pad, y + h + pad), new(x + w + pad - arm, y + h + pad)],
                [new(x - pad + arm, y + h + pad), new(x - pad, y + h + pad), new(x - pad, y + h + pad - arm)]
            ];
            foreach (var corner in corners)
            {
                UiVector.DrawPolylineAA(canvas, corner, Style.Ink, 8f);
                UiVector.DrawPolylineAA(canvas, corner, Style.SecondaryAccent, 4f);
            }
        }

        if (resolvedArrow is { } seg)
        {
            DrawRibbonArrow(canvas, seg.From, seg.To, seg.Ink, pulse);
        }
    }

    private void DrawRibbonArrow(Control canvas, Vector2 from, Vector2 to, Color ink, float pulse)
    {
        Vector2 delta = to - from;
        float dist = delta.Length();
        if (dist < 16f) return;
        Vector2 dir = delta / dist;
        Vector2 perp = new(-dir.Y, dir.X);
        // Subtle upward arch so the ribbon stays legible over cards/tables
        float arch = Math.Clamp(dist * 0.16f, 24f, 110f);
        Vector2 ctrl = (from + to) * 0.5f + new Vector2(0f, -arch) + perp * (dir.Y * 14f);

        Vector2 tipDir = (to - ctrl);
        if (tipDir.LengthSquared() < 1f) tipDir = dir;
        tipDir = tipDir.Normalized();
        Vector2 end = to - tipDir * 22f;

        const int segs = 24;
        var pts = new Vector2[segs + 1];
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            float inv = 1f - t;
            pts[i] = inv * inv * from + 2f * inv * t * ctrl + t * t * end;
        }

        UiVector.DrawPolylineAA(canvas, pts, new Color(Style.Ink, 0.94f), 14f);
        UiVector.DrawPolylineAA(canvas, pts, ink, 7.5f);
        UiVector.DrawPolylineAA(canvas, pts, new Color(Colors.White, 0.55f + 0.30f * pulse), 2.5f);

        if (detail > 0)
        {
            float phase = (float)((clock * 1.45) % 1.0);
            for (int k = 0; k < 3; k++)
            {
                float t = (phase + k / 3f) % 1f;
                int idx = Math.Clamp((int)(t * (segs - 1)), 0, segs - 1);
                Vector2 pos = pts[idx];
                Vector2 tang = (pts[idx + 1] - pts[idx]).Normalized();
                Vector2 n = new(-tang.Y, tang.X);
                Vector2[] chev = [pos - tang * 7f + n * 7f, pos + tang * 4f, pos - tang * 7f - n * 7f];
                UiVector.DrawPolylineAA(canvas, chev, Colors.White, 3f);
            }
        }

        Vector2 tipPerp = new(-tipDir.Y, tipDir.X);
        Vector2[] head =
        [
            to,
            end + tipPerp * 15f,
            end + tipDir * 4f,
            end - tipPerp * 15f
        ];
        UiVector.DrawPolygonAA(canvas, head, ink);
        UiVector.DrawPolylineAA(canvas, head, Style.Ink, 3.6f, closed: true);
    }

    private sealed partial class SpotlightVectorLayer : Control
    {
        public UiSpotlightGuide GuideOwner { get; set; } = null!;

        public override void _Draw()
        {
            GuideOwner.DrawVectors(this);
        }
    }
}

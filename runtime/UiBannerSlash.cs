using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Non-blocking diagonal comic announcement banner sliding across the canvas.</summary>
[GlobalClass]
public partial class UiBannerSlash : Control
{
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public Color Accent { get; set; } = new(1.0f, 0.74f, 0.23f, 1.0f);
    public Color Fill { get; set; } = new(0.09f, 0.12f, 0.20f, 0.96f);
    public Color Ink { get; set; } = new(0.02f, 0.03f, 0.06f, 1.0f);
    public Color TextInk { get; set; } = new(1.0f, 0.97f, 0.90f, 1.0f);
    public Color ChromaticInkA { get; set; } = Colors.Transparent;
    public Color ChromaticInkB { get; set; } = Colors.Transparent;
    public Font? DisplayFont { get; set; }
    public float Progress { get; private set; }
    public bool Detailed { get; private set; } = true;

    private Control ribbon = null!;
    private Label? titleLabel, subtitleLabel;
    private float canvasWidth = 1920f;

    public UiBannerSlash()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new(1920, 128);
    }

    public void Configure(string title, string subtitle, Color accent, Color fill, Color ink, Color textInk,
        Font? displayFont = null, float width = 1920f)
    {
        Title = title;
        Subtitle = subtitle;
        Accent = accent;
        Fill = fill;
        Ink = ink;
        TextInk = textInk;
        DisplayFont = displayFont;
        canvasWidth = Math.Max(320f, width);
        Size = new(canvasWidth, 128);
        EnsureRibbon();
        Sample(0f, Detailed);
    }

    public void Sample(float progress, bool detailed = true)
    {
        Progress = Math.Clamp(progress, 0.0f, 1.0f);
        Detailed = detailed;
        EnsureRibbon();
        if (!detailed)
        {
            ribbon.Position = Vector2.Zero;
            float fade = Progress < 0.2f ? Progress / 0.2f : Progress > 0.75f ? 1f - (Progress - 0.75f) / 0.25f : 1f;
            Modulate = new(1, 1, 1, Math.Clamp(fade, 0f, 1f));
        }
        else
        {
            float xOffset;
            float alpha = 1f;
            if (Progress < 0.20f)
            {
                float t = UiTimeline.Ease(Progress / 0.20f);
                xOffset = Mathf.Lerp(-canvasWidth * 0.65f, -18f, t);
                alpha = Mathf.Clamp(Progress / 0.10f, 0f, 1f);
            }
            else if (Progress < 0.78f)
            {
                float drift = (Progress - 0.20f) / 0.58f;
                xOffset = Mathf.Lerp(-18f, 18f, drift);
            }
            else
            {
                float t = (Progress - 0.78f) / 0.22f;
                float eased = t * t * t;
                xOffset = Mathf.Lerp(18f, canvasWidth * 0.70f, eased);
                alpha = 1f - t;
            }
            ribbon.Position = new(xOffset, 0);
            Modulate = new(1, 1, 1, Math.Clamp(alpha, 0f, 1f));
        }
        ribbon.QueueRedraw();
        QueueRedraw();
    }

    private void EnsureRibbon()
    {
        if (ribbon == null || !IsInstanceValid(ribbon))
        {
            ribbon = new BannerRibbonSurface { Size = Size, MouseFilter = MouseFilterEnum.Ignore, OwnerBanner = this };
            AddChild(ribbon);
            titleLabel = new Label
            {
                Name = "Title",
                Position = new(0, 12),
                Size = new(canvasWidth, 64),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            ribbon.AddChild(titleLabel);
            subtitleLabel = new Label
            {
                Name = "Subtitle",
                Position = new(0, 74),
                Size = new(canvasWidth, 38),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            ribbon.AddChild(subtitleLabel);
        }
        ribbon.Size = Size;
        bool hasSub = !string.IsNullOrWhiteSpace(Subtitle);
        titleLabel!.Size = new(canvasWidth, hasSub ? 64 : 104);
        titleLabel.Position = new(0, hasSub ? 14 : 12);
        titleLabel.Text = Title;
        if (DisplayFont != null) titleLabel.AddThemeFontOverride("font", DisplayFont);
        titleLabel.AddThemeFontSizeOverride("font_size", 46);
        titleLabel.AddThemeColorOverride("font_color", TextInk);
        titleLabel.AddThemeColorOverride("font_outline_color", Ink);
        titleLabel.AddThemeConstantOverride("outline_size", 7);

        subtitleLabel!.Visible = hasSub;
        subtitleLabel.Size = new(canvasWidth, 38);
        subtitleLabel.Text = Subtitle;
        if (DisplayFont != null) subtitleLabel.AddThemeFontOverride("font", DisplayFont);
        subtitleLabel.AddThemeFontSizeOverride("font_size", 22);
        subtitleLabel.AddThemeColorOverride("font_color", Accent.Lightened(0.25f));
        subtitleLabel.AddThemeColorOverride("font_outline_color", Ink);
        subtitleLabel.AddThemeConstantOverride("outline_size", 4);
    }

    private partial class BannerRibbonSurface : Control
    {
        public UiBannerSlash OwnerBanner = null!;

        public override void _Draw()
        {
            float w = Size.X;
            float h = Size.Y;
            float bandW = Math.Min(w * 0.72f, 920f);
            float left = (w - bandW) * 0.5f;
            float right = left + bandW;
            const float skew = 34f;

            Vector2[] poly = [new(left + skew, 6), new(right + skew, 6), new(right - skew, h - 6), new(left - skew, h - 6)];
            if (OwnerBanner.ChromaticInkB.A > 0.01f)
            {
                DrawSetTransform(new(11, 11));
                DrawColoredPolygon(poly, new Color(OwnerBanner.ChromaticInkB, 0.90f));
            }
            if (OwnerBanner.ChromaticInkA.A > 0.01f)
            {
                DrawSetTransform(new(-8, -4));
                DrawColoredPolygon(poly, new Color(OwnerBanner.ChromaticInkA, 0.90f));
            }
            // Offset black ink block shadow.
            DrawSetTransform(new(7, 8));
            DrawColoredPolygon(poly, new Color(OwnerBanner.Ink, 0.94f));
            DrawSetTransform(Vector2.Zero);

            DrawColoredPolygon(poly, OwnerBanner.Fill);
            // Diagonal left & right comic accent slashes.
            DrawColoredPolygon([poly[0], poly[0] + new Vector2(22, 0), poly[3] + new Vector2(22, 0), poly[3]], OwnerBanner.Accent);
            DrawColoredPolygon([poly[1] - new Vector2(18, 0), poly[1], poly[2], poly[2] - new Vector2(18, 0)], OwnerBanner.Accent);
            DrawLine(poly[0], poly[1], OwnerBanner.Accent, 4f, true);
            DrawLine(poly[3], poly[2], OwnerBanner.Accent, 4f, true);
            DrawPolyline([.. poly, poly[0]], OwnerBanner.Ink, 4.5f, true);

            // Speed streaks trailing behind the banner.
            if (OwnerBanner.Detailed)
            {
                for (int i = 0; i < 4; i++)
                {
                    float y = 20 + i * 28;
                    Color streak = OwnerBanner.ChromaticInkB.A > 0.01f && i % 2 == 1 ? OwnerBanner.ChromaticInkB : OwnerBanner.Accent;
                    DrawLine(new(left - 220 + i * 35, y), new(left - 18 + skew * (1 - y / h), y), new Color(streak, 0.84f), 4.5f, true);
                }
            }
        }
    }
}

using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Layered 5:7 comic card. Supply textures, presentation colors and already formatted text.</summary>
[GlobalClass]
public partial class UiCardFace : Control
{
    public enum Finish { Plain, Matte, Riveted, Striped, Gilded }

    public static readonly Vector2 DesignSize = new(360, 504);
    private static readonly UiControls Controls = new();

    [Export] public UiCardStyle Style { get; set; } = new();
    [Export(PropertyHint.Range, "0,2")] public int Detail { get; set; } = 2;

    public bool RenderFoilOverlay { get; set; } = true;
    private ShaderMaterial? foil;
    public bool HasFoil => foil != null;

    // Use the angle of the hand card instead of the shader's unpausable TIME.
    public void SetFoilAngle(float x, bool full)
    {
        if (foil != null) foil.SetShaderParameter("intensity", full ? .68f + .55f * MathF.Abs(2 * x - 1) : .48f);
    }

    public UiCardFace()
    {
        Size = DesignSize;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    private string? renderKey;

    public bool BeginFace(string key)
    {
        if (key == renderKey) return false;
        renderKey = key;
        foil = null;

        foreach (var child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        return true;
    }

    public void PaperFrame(Texture2D? art, Color frameFill, Color outerBorder, Color accent, bool misprint,
        bool thick = false, bool muted = false)
    {
        var backing = Style.Box(outerBorder, Style.Ink, 3, 3);
        backing.BorderWidthBottom = 7;
        backing.ShadowColor = new Color(Style.Ink, .94f);
        backing.ShadowSize = 1;
        backing.ShadowOffset = new(5, 6);
        Controls.Panel(this, new(2, 2, Size.X - 4, Size.Y - 4), backing);
        AddChild(new UiRoundedFrame
        {
            Name = "CardSurface",
            Size = Size,
            FillColor = frameFill,
            BorderColor = outerBorder,
            Radius = 5f,
            BorderWidths = thick ? new(6f, 6f, 6f, 9f) : new(4f, 4f, 4f, 7f)
        });

        Controls.Rule(this, new(9, 5, Size.X - 18, 7), accent);

        var artRect = new Rect2(11, 64, 338, 204);
        Controls.Rule(this, new(artRect.Position.X - 2, artRect.Position.Y - 2, artRect.Size.X + 4, artRect.Size.Y + 4), Style.Ink);
        AddChild(new ColorRect { Position = artRect.Position, Size = artRect.Size, Color = Style.Background, MouseFilter = MouseFilterEnum.Ignore });

        if (art is { } tex)
        {
            var artNode = new TextureRect
            {
                Name = "Art",
                Position = artRect.Position,
                Size = artRect.Size,
                Texture = tex,
                Modulate = muted ? Style.MutedArt : Colors.White,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                MouseFilter = MouseFilterEnum.Ignore
            };
            if (misprint)
                artNode.Material = UiCardFx.CreateGlitchMaterial(animate: false);
            AddChild(artNode);
        }

        PanelLayer(new(11, 274, 338, 218),
            muted ? Style.MutedPaper : Style.Paper, Style.Ink,
            skewX: 0f, border: 3.5f, shadowOffset: new(0, 3));
    }

    private void PanelLayer(Rect2 rect, Color fill, Color line, float skewX, float border, Vector2 shadowOffset)
    {
        var panel = new UiComicPanel { Position = rect.Position, Size = rect.Size, MouseFilter = MouseFilterEnum.Ignore };
        panel.ConfigurePop(fill, line, Style.Ink, border, 10f, skewX, shadowOffset,
            Style.Ink, Colors.Transparent, 0f, 9f, line, 1);
        panel.CelStyle = 1;
        panel.InnerTrimColor = new Color(Style.Trim, .78f);
        panel.InnerTrimWidth = 1.6f;
        panel.SetDetail(Detail);
        AddChild(panel);
    }

    public void AddTitlePlate(Finish finish, Color fill, Color bevel, Color shine, Color gem, bool socket)
    {
        AddChild(new TitlePlate
        {
            Palette = Style, BannerFill = fill, Bevel = bevel, Shine = shine,
            GemFill = gem, Surface = finish, ShowColorGem = socket,
            Size = Size, MouseFilter = MouseFilterEnum.Ignore
        });
    }

    public void TitleText(string title, Rect2 titleRect, int fontSize, Color color, bool outlined)
    {
        var label = Controls.Label(this, title, titleRect, fontSize, color);
        label.Name = "CardTitle";
        Style.Heading(label, outlined);
        FitTitle(label);
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
    }

    public void ValueBadge(string text, Color fill, string name)
    {
        PanelLayer(new(8, 6, 70, 54), fill, Style.Ink,
            skewX: -0.14f, border: 4f, shadowOffset: new(4, 5));
        var badge = Controls.Label(this, text, new(9, 6, 68, 54), text.Length >= 4 ? 21 : 27, Style.Ink, HorizontalAlignment.Center);
        badge.Name = name;
        badge.VerticalAlignment = VerticalAlignment.Center;
        Style.Heading(badge, false);
    }

    public void CategoryTag(string text, Color fill, Color line, int fontSize = 20)
    {
        PanelLayer(new(8, 8, 84, 48), fill, line, skewX: -.14f, border: 3.5f,
            shadowOffset: new(4, 4));
        var tag = Controls.Label(this, text, new(10, 8, 80, 48), fontSize, Style.Accent, HorizontalAlignment.Center);
        tag.VerticalAlignment = VerticalAlignment.Center;
        Style.Heading(tag, true);
    }

    public void RulesBody(string formatted, int top = 284, int height = 172, int fontSize = 23, bool dark = false)
    {
        int margin = dark ? 22 : 20;
        var descLbl = new RichTextLabel
        {
            Name = "Description",
            Position = new(margin, top),
            Size = new(Size.X - 2 * margin, height),
            BbcodeEnabled = true,
            ScrollActive = false,
            ClipContents = true,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore
        };
        if (Style.HeadingFont is { } font)
        {
            descLbl.AddThemeFontOverride("normal_font", font);
            descLbl.AddThemeFontOverride("bold_font", font);
        }
        descLbl.AddThemeFontSizeOverride("normal_font_size", fontSize);
        descLbl.AddThemeFontSizeOverride("bold_font_size", fontSize);
        descLbl.AddThemeColorOverride("default_color", dark ? Style.Text : Style.Ink);
        descLbl.Text = formatted;
        AddChild(descLbl);
        FitDescription(descLbl);
    }

    public void PrintVariants(bool isFoil, bool isMisprint)
    {
        if (isMisprint)
            AddChild(new UiGlitchOverlay { Name = "MisprintOverlay", Size = Size });
        if (isFoil && RenderFoilOverlay)
            foil = UiCardFx.AddHoloOverlay(this, new(Vector2.Zero, Size), intensity: .78f, maskY: .51f, animate: false).Material as ShaderMaterial;
    }

    private static void FitTitle(Label label)
    {
        var font = label.GetThemeFont("font");
        int size = label.GetThemeFontSize("font_size");
        while (size > 15 && font.GetStringSize(label.Text, fontSize: size).X > label.Size.X - 4)
            size--;
        label.AddThemeFontSizeOverride("font_size", size);
        label.MaxLinesVisible = 1;
        if (font.GetStringSize(label.Text, fontSize: size).X > label.Size.X - 4)
        {
            label.MaxLinesVisible = 2;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
    }

    private static void FitDescription(RichTextLabel body)
    {
        // Measure the parsed text, since the keyword color tags have no printed width.
        int size = body.GetThemeFontSize("normal_font_size");
        while (size > 14 && body.GetContentHeight() > body.Size.Y)
        {
            size--;
            body.AddThemeFontSizeOverride("normal_font_size", size);
            body.AddThemeFontSizeOverride("bold_font_size", size);
        }
    }

    private sealed partial class TitlePlate : Control
    {
        public UiCardStyle Palette { get; init; } = null!;
        private Color Ink => Palette.Ink;
        public Color BannerFill { get; init; }
        public Color Bevel { get; init; }
        public Color Shine { get; init; }
        public Color GemFill { get; init; } = Colors.White;
        public Finish Surface { get; init; }
        public bool ShowColorGem { get; init; } = true;

        public override void _Draw()
        {
            Vector2[] shadow = [new(10f, 14f), new(356f, 12f), new(352f, 60f), new(10f, 62f)];
            Vector2[] banner = [new(6f, 10f), new(354f, 8f), new(350f, 56f), new(8f, 58f)];
            Vector2[] bottomBevel = [new(8f, 49f), new(351f, 47f), new(350f, 56f), new(8f, 58f)];

            if (Surface == Finish.Gilded)
            {
                Vector2[] leftWing = [new(6f, 10f), new(2f, 1f), new(26f, 9f)];
                Vector2[] rightWing = [new(354f, 8f), new(358f, 0f), new(330f, 8f)];
                UiVector.DrawPolygonAA(this, leftWing, BannerFill);
                UiVector.DrawPolylineAA(this, leftWing, Ink, 3.2f, closed: true);
                UiVector.DrawPolygonAA(this, rightWing, BannerFill);
                UiVector.DrawPolylineAA(this, rightWing, Ink, 3.2f, closed: true);
            }

            UiVector.DrawPolygonAA(this, shadow, Ink);
            UiVector.DrawPolygonAA(this, banner, BannerFill);
            if (Surface != Finish.Plain) UiVector.DrawPolygonAA(this, bottomBevel, Bevel);
            float stroke = 4f;
            switch (Surface)
            {
                case Finish.Matte:
                    UiVector.DrawLineAA(this, new(8f, 13f), new(352f, 11f), Shine, 2.4f);
                    stroke = 3.8f;
                    break;
                case Finish.Riveted:
                    UiVector.DrawLineAA(this, new(8f, 13f), new(352f, 11f), Shine, 3f);
                    if (!ShowColorGem)
                    {
                        DrawSteelRivet(new(341f, 17f), 2.5f);
                        DrawSteelRivet(new(340f, 49f), 2.5f);
                    }
                    break;
                case Finish.Striped:
                    UiVector.DrawPolygonAA(this, [new(244f, 9f), new(260f, 9f), new(246f, 57f), new(230f, 57f)], new Color(1f, 1f, 1f, 0.28f));
                    UiVector.DrawPolygonAA(this, [new(270f, 9f), new(282f, 9f), new(268f, 57f), new(256f, 57f)], new Color(1f, 1f, 1f, 0.20f));
                    UiVector.DrawLineAA(this, new(8f, 13f), new(352f, 11f), Shine, 3.2f);
                    break;
                case Finish.Gilded:
                    UiVector.DrawPolygonAA(this, [new(212f, 9f), new(242f, 9f), new(224f, 57f), new(194f, 57f)], new Color(1f, 0.98f, 0.78f, 0.34f));
                    UiVector.DrawPolygonAA(this, [new(254f, 9f), new(268f, 9f), new(250f, 57f), new(236f, 57f)], new Color(1f, 0.98f, 0.78f, 0.24f));
                    UiVector.DrawLineAA(this, new(8f, 13f), new(352f, 11f), Shine, 3.5f);
                    UiVector.DrawPolylineAA(this, [new(11f, 13f), new(349f, 11f), new(345f, 52f), new(12f, 54f)], Palette.GildedTrim, 1.8f, closed: true);
                    stroke = 4.2f;
                    break;
            }
            UiVector.DrawPolylineAA(this, banner, Ink, stroke, closed: true);

            if (ShowColorGem)
            {
                Vector2 center = new(330f, 33f);
                UiVector.DrawPolygonAA(this, RegularPolygon(center, 17f, 16), Ink);
                UiVector.DrawPolygonAA(this, RegularPolygon(center, 12.5f, 16), GemFill.Darkened(0.45f));
            }
        }

        private void DrawSteelRivet(Vector2 center, float radius)
        {
            DrawCircle(center, radius, Ink);
            DrawCircle(center, radius - 1f, Palette.Rivet);
            DrawCircle(center + new Vector2(-0.6f, -0.6f), 0.9f, Colors.White);
        }

        private static Vector2[] RegularPolygon(Vector2 center, float radius, int sides)
        {
            var pts = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = MathF.Tau * i / sides;
                pts[i] = center + new Vector2(MathF.Cos(a) * radius, MathF.Sin(a) * radius);
            }
            return pts;
        }
    }
}

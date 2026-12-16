using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Vector-drawn American comic book button inheriting Godot.Button with skew, starburst, or cut shapes, dual chromatic drop shadows, halftone dots and tactile spring feedback.</summary>
[GlobalClass]
public partial class UiComicButton : Button
{
    [Export] public string ShapeMode { get; set; } = "skew";
    [Export] public float SkewPixels { get; set; } = 12f;
    [Export] public float CutSize { get; set; } = 10f;
    [Export] public float BorderWidth { get; set; } = 4.2f;
    [Export] public float HalftoneStrength { get; set; } = 0.22f;
    [Export] public float HalftoneScale { get; set; } = 10f;
    [Export] public float TiltDegrees { get; set; }
    [Export] public bool IdlePulse { get; set; }
    [Export] public float IdlePhase { get; set; }
    [Export] public float PulseSpeed { get; set; } = 3.8f;

    [Export] public Color FillColor { get; set; } = new(0.14f, 0.16f, 0.34f, 1.0f);
    [Export] public Color HoverFillColor { get; set; } = new(0.20f, 0.24f, 0.48f, 1.0f);
    [Export] public Color PressedFillColor { get; set; } = new(0.10f, 0.12f, 0.26f, 1.0f);
    [Export] public Color DisabledFillColor { get; set; } = new(0.12f, 0.13f, 0.22f, 0.88f);
    [Export] public Color InkColor { get; set; } = new(0.02f, 0.024f, 0.047f, 1.0f);
    [Export] public Color AccentColor { get; set; } = new(0.0f, 0.94f, 1.0f, 1.0f);
    [Export] public Color HalftoneColor { get; set; } = Colors.Transparent;
    [Export] public Color SecondaryBurstColor { get; set; } = new(1.0f, 0.12f, 0.43f, 1.0f);
    [Export] public Color ShadowColorA { get; set; } = new(0.0f, 0.94f, 1.0f, 0.95f);
    [Export] public Color ShadowColorB { get; set; } = new(0.02f, 0.024f, 0.047f, 0.92f);
    [Export] public Vector2 ShadowOffsetA { get; set; } = new(4f, 5f);
    [Export] public Vector2 ShadowOffsetB { get; set; } = new(8f, 9f);
    [Export] public bool HardCelShading { get; set; }
    [Export] public Color InnerTrimColor { get; set; } = Colors.Transparent;
    [Export] public Color SlashSheenColor { get; set; } = new(1.0f, 0.99f, 0.92f, 0.90f);

    public int Detail { get; private set; } = 2;
    /// <summary>Use an external surface while keeping the label, input and spring state on this button.</summary>
    public bool ExternalSurface
    {
        get => !visual.Visible;
        set { visual.Visible = !value; ApplyAnimatedTransform(); }
    }
    public bool VisualActive => IsInsideTree() && visual != null && GodotObject.IsInstanceValid(visual);

    private readonly ComicButtonVisual visual;
    private float hoverAmount;
    private float hoverVelocity;
    private float pressAmount;
    private float sheenProgress = -1f;
    private float autoSheenProgress = -1f;
    private bool pointerOver;
    private bool pointerDown;
    private bool lastDisabled;
    private double pulseClock;
    private bool pulseActive;

    public UiComicButton()
    {
        ClipContents = false;
        FocusMode = FocusModeEnum.None;
        var empty = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "hover", "pressed", "disabled", "focus" })
            AddThemeStyleboxOverride(state, empty);

        visual = new ComicButtonVisual { OwnerButton = this, Name = "ComicVisual", MouseFilter = MouseFilterEnum.Ignore, ShowBehindParent = true };
        AddChild(visual);
        Resized += SyncVisualBounds;
        MouseEntered += OnPointerEnter;
        MouseExited += OnPointerExit;
        ButtonDown += OnButtonDown;
        ButtonUp += OnButtonUp;
    }

    public override void _Ready()
    {
        lastDisabled = Disabled;
        SyncVisualBounds();
        RotationDegrees = TiltDegrees;
    }

    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == NotificationDraw && Disabled != lastDisabled && visual != null && GodotObject.IsInstanceValid(visual))
        {
            lastDisabled = Disabled;
            ApplyAnimatedTransform();
            visual.QueueRedraw();
        }
    }

    public void ConfigureStyle(string shapeMode, Color fill, Color hoverFill, Color pressedFill, Color disabledFill,
        Color ink, Color shadowA, Color shadowB, Color accent, float borderWidth = 4.2f, float skewPixels = 12f,
        float cutSize = 10f, float halftoneStrength = 0.22f, Color secondaryBurst = default, Color halftoneColor = default)
    {
        ShapeMode = shapeMode;
        FillColor = fill;
        HoverFillColor = hoverFill;
        PressedFillColor = pressedFill;
        DisabledFillColor = disabledFill;
        InkColor = ink;
        ShadowColorA = shadowA;
        ShadowColorB = shadowB;
        AccentColor = accent;
        BorderWidth = Math.Max(1.5f, borderWidth);
        SkewPixels = skewPixels;
        CutSize = Math.Max(0f, cutSize);
        HalftoneStrength = Math.Clamp(halftoneStrength, 0f, 1f);
        if (secondaryBurst.A > 0.001f) SecondaryBurstColor = secondaryBurst;
        HalftoneColor = halftoneColor;
        SyncVisualBounds();
        visual.QueueRedraw();
    }

    public void SetDetail(int level)
    {
        Detail = Math.Clamp(level, 0, 2);
        if (Detail < 2)
        {
            sheenProgress = -1f;
            autoSheenProgress = -1f;
            hoverVelocity = 0f;
            hoverAmount = pointerOver ? 1f : 0f;
            pressAmount = pointerDown ? 1f : 0f;
            ApplyAnimatedTransform();
        }
        visual.QueueRedraw();
    }

    public void UpdatePulse(double clock)
    {
        pulseClock = clock;
        pulseActive = Detail == 2 && !Disabled && !pointerOver && !pointerDown;
        float nextAutoSheen = -1f;
        if (IdlePulse && pulseActive && ShapeMode != "starburst")
        {
            float cycle = (float)((pulseClock + IdlePhase) % 4.5);
            if (cycle < 0f) cycle += 4.5f;
            if (cycle < 0.42f)
                nextAutoSheen = Mathf.Lerp(-0.08f, 1.18f, cycle / 0.42f);
        }
        if (Math.Abs(nextAutoSheen - autoSheenProgress) > 0.001f)
        {
            autoSheenProgress = nextAutoSheen;
            visual.QueueRedraw();
        }
        ApplyAnimatedTransform();
    }

    private void SyncVisualBounds()
    {
        PivotOffset = Size / 2f;
        visual.Size = Size;
        visual.PivotOffset = Size / 2f;
        visual.QueueRedraw();
    }

    private void OnPointerEnter()
    {
        pointerOver = true;
        if (Detail == 2 && !Disabled)
        {
            sheenProgress = -0.1f;
            hoverVelocity = Math.Max(hoverVelocity, 5.5f);
        }
        visual.QueueRedraw();
    }

    private void OnPointerExit()
    {
        pointerOver = false;
        pointerDown = false;
        visual.QueueRedraw();
    }

    private void OnButtonDown()
    {
        if (Disabled) return;
        pointerDown = true;
        visual.QueueRedraw();
    }

    private void OnButtonUp()
    {
        pointerDown = false;
        visual.QueueRedraw();
    }

    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, 0.05);
        bool dirty = false;
        float targetHover = pointerOver && !Disabled ? 1f : 0f;
        float targetPress = pointerDown && !Disabled ? 1f : 0f;
        if (Disabled != lastDisabled)
        {
            lastDisabled = Disabled;
            dirty = true;
        }

        if (Detail < 2)
        {
            hoverVelocity = 0f;
            if (Math.Abs(hoverAmount - targetHover) > 0.001f || Math.Abs(pressAmount - targetPress) > 0.001f)
            {
                hoverAmount = targetHover;
                pressAmount = targetPress;
                dirty = true;
            }
            if (sheenProgress >= -0.2f || autoSheenProgress >= -0.2f) { sheenProgress = -1f; autoSheenProgress = -1f; dirty = true; }
        }
        else
        {
            if (Math.Abs(hoverAmount - targetHover) > 0.001f || Math.Abs(hoverVelocity) > 0.01f)
            {
                hoverVelocity += ((targetHover - hoverAmount) * 260f - hoverVelocity * 18f) * dt;
                hoverAmount = Math.Clamp(hoverAmount + hoverVelocity * dt, -0.05f, 1.22f);
                if (Math.Abs(hoverAmount - targetHover) < 0.001f && Math.Abs(hoverVelocity) < 0.01f)
                { hoverAmount = targetHover; hoverVelocity = 0f; }
                dirty = true;
            }
            if (Math.Abs(pressAmount - targetPress) > 0.001f)
            { pressAmount = Mathf.Lerp(pressAmount, targetPress, Math.Min(1f, dt * 24f)); dirty = true; }
            if (sheenProgress >= -0.2f && sheenProgress <= 1.25f)
            {
                sheenProgress += dt * 3.1f;
                if (sheenProgress > 1.25f) sheenProgress = -1f;
                dirty = true;
            }
        }

        if (dirty)
        {
            ApplyAnimatedTransform();
            visual.QueueRedraw();
        }
    }

    private void ApplyAnimatedTransform()
    {
        PivotOffset = Size / 2f;
        if (ExternalSurface) { Scale = Vector2.One; RotationDegrees = 0; return; }
        if (Detail < 2 || Disabled)
        {
            hoverVelocity = 0f;
            Scale = Vector2.One;
            RotationDegrees = TiltDegrees;
            visual.Position = Vector2.Zero;
            return;
        }

        float speed = PulseSpeed > 0.1f ? PulseSpeed : 3.8f;
        float pulse = 0f;
        float pulseRot = 0f;
        if (pulseActive)
        {
            if (ShapeMode == "starburst")
            {
                pulse = MathF.Sin((float)pulseClock * speed) * 0.028f;
                pulseRot = MathF.Sin((float)pulseClock * (speed * 0.63f)) * 1.15f;
            }
            else if (IdlePulse)
            {
                pulse = MathF.Sin((float)pulseClock * 2.4f + IdlePhase) * 0.014f;
                pulseRot = MathF.Sin((float)pulseClock * 1.6f + IdlePhase) * 0.45f;
            }
        }
        float hoverScale = ShapeMode == "starburst" ? 0.068f : 0.036f;
        float clampedHover = Math.Max(0f, hoverAmount);
        float sx = 1f + clampedHover * hoverScale + pressAmount * 0.055f + pulse;
        float sy = 1f + clampedHover * hoverScale - pressAmount * 0.075f + pulse;
        Scale = new Vector2(sx, sy);
        RotationDegrees = TiltDegrees + pulseRot;
        visual.Position = new Vector2(pressAmount * 2f - clampedHover * 1.5f, pressAmount * 3f - clampedHover * 2.5f);
    }

    public float HoverAmount => hoverAmount;
    public float PressAmount => pressAmount;
    internal float ActiveSheenProgress => sheenProgress >= -0.05f ? sheenProgress : autoSheenProgress;

    private partial class ComicButtonVisual : Control
    {
        public UiComicButton OwnerButton = null!;
        private Texture2D? halftoneTexture;
        private Viewport? boundViewport;

        public ComicButtonVisual()
        {
            TextureRepeat = TextureRepeatEnum.Enabled;
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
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

        public override void _Draw()
        {
            float w = Size.X, h = Size.Y;
            if (w < 6f || h < 6f) return;

            bool disabled = OwnerButton.Disabled;
            float hover = disabled ? 0f : Math.Clamp(OwnerButton.HoverAmount, 0f, 1f);
            float press = disabled ? 0f : Math.Clamp(OwnerButton.PressAmount, 0f, 1f);
            Color fill = disabled
                ? OwnerButton.DisabledFillColor
                : OwnerButton.FillColor.Lerp(OwnerButton.HoverFillColor, hover).Lerp(OwnerButton.PressedFillColor, press);
            Color ink = disabled ? new Color(OwnerButton.InkColor, 0.85f) : OwnerButton.InkColor;

            if (OwnerButton.ShapeMode == "starburst")
            {
                DrawStarburst(w, h, fill, ink, hover, press, disabled);
                return;
            }

            Vector2[] poly = OwnerButton.ShapeMode switch
            {
                "cut" => BuildCutPoly(w, h, OwnerButton.CutSize),
                "blade" => BuildBladePoly(w, h, OwnerButton.CutSize, 0),
                "blade_left" => BuildBladePoly(w, h, OwnerButton.CutSize, -1),
                "blade_right" => BuildBladePoly(w, h, OwnerButton.CutSize, 1),
                _ => BuildSkewPoly(w, h, OwnerButton.SkewPixels)
            };

            float shadowScale = disabled ? 0.5f : (1f + hover * 0.35f) * (1f - press * 0.78f);
            if (OwnerButton.ShadowColorB.A > 0.01f && shadowScale > 0.05f)
            {
                DrawSetTransform(OwnerButton.ShadowOffsetB * shadowScale);
                UiVector.DrawPolygonAA(this, poly, disabled ? new Color(ink, 0.35f) : OwnerButton.ShadowColorB);
                DrawSetTransform(Vector2.Zero);
            }
            if (OwnerButton.ShadowColorA.A > 0.01f && shadowScale > 0.05f)
            {
                DrawSetTransform(OwnerButton.ShadowOffsetA * shadowScale);
                UiVector.DrawPolygonAA(this, poly, disabled ? new Color(ink, 0.45f) : OwnerButton.ShadowColorA);
                DrawSetTransform(Vector2.Zero);
            }

            UiVector.DrawPolygonAA(this, poly, fill);

            // Top specular highlight band clipped comfortably inside border.
            if (!disabled)
            {
                if (OwnerButton.HardCelShading)
                {
                    Vector2 cCenter = new(w * 0.5f, h * 0.5f);
                    if (h <= 110f)
                    {
                        // Pixel-clamped crisp catchlight & sturdy 3D lower push-button lip
                        float topRatio = Math.Min(0.18f, 7f / Math.Max(16f, h));
                        float botRatio = Math.Min(0.20f, 8f / Math.Max(16f, h)) * (1f - press * 0.45f);
                        Vector2[] topFacet = BuildHorizontalSlice(poly, 0.0f, topRatio);
                        if (topFacet.Length >= 3)
                            UiVector.DrawPolygonAA(this, topFacet, fill.Lightened(0.22f));
                        if (botRatio > 0.02f)
                        {
                            Vector2[] botFacet = BuildHorizontalSlice(poly, 1.0f - botRatio, 1.0f);
                            if (botFacet.Length >= 3)
                                UiVector.DrawPolygonAA(this, botFacet, fill.Darkened(0.28f));
                        }
                        if (OwnerButton.InnerTrimColor.A > 0.01f)
                        {
                            var trimPoly = InsetPoly(poly, cCenter, OwnerButton.BorderWidth * 0.65f + 1.8f);
                            UiVector.DrawPolylineAA(this, trimPoly, OwnerButton.InnerTrimColor, 2.2f, closed: true);
                        }
                    }
                    else
                    {
                        // Tall display tile (e.g. 428x420 shop offer): crisp outer colored rim, subtle 3px catchlight, 6px bottom lip
                        float trimW = 4.2f;
                        if (OwnerButton.InnerTrimColor.A > 0.01f)
                        {
                            var outerRim = InsetPoly(poly, cCenter, OwnerButton.BorderWidth * 0.5f + 1.5f);
                            UiVector.DrawPolylineAA(this, outerRim, OwnerButton.InnerTrimColor, trimW, closed: true);
                        }
                        float botRatio = Math.Min(0.06f, 6.5f / Math.Max(40f, h));
                        Vector2[] botFacet = BuildHorizontalSlice(poly, 1.0f - botRatio, 1.0f);
                        if (botFacet.Length >= 3)
                            UiVector.DrawPolygonAA(this, botFacet, fill.Darkened(0.24f));
                        float topRatio = Math.Min(0.03f, 3.5f / Math.Max(40f, h));
                        Vector2[] topFacet = BuildHorizontalSlice(poly, 0.0f, topRatio);
                        if (topFacet.Length >= 3)
                            UiVector.DrawPolygonAA(this, topFacet, fill.Lightened(0.18f));
                    }
                }
                else
                {
                    Vector2 topL = poly[0].Lerp(poly[3], 0.14f);
                    Vector2 topR = poly[1].Lerp(poly[2], 0.14f);
                    Vector2 topInset = poly[0].Lerp(poly[1], 0.04f);
                    Vector2 topInsetR = poly[1].Lerp(poly[0], 0.04f);
                    UiVector.DrawPolygonAA(this, [topInset, topInsetR, topR, topL], new Color(1f, 1f, 1f, 0.24f + hover * 0.14f));
                }
            }

            // Ben-Day halftone corner dots inside polygon (single GPU textured polygon pass).
            if (OwnerButton.Detail >= 1 && OwnerButton.HalftoneStrength > 0.001f && !disabled && w >= 46f)
            {
                Color ht = OwnerButton.HalftoneColor.A > 0.01f
                    ? OwnerButton.HalftoneColor
                    : OwnerButton.AccentColor;
                var htColors = new Color[poly.Length];
                float invW = 1f / Math.Max(1f, w), invH = 1f / Math.Max(1f, h);
                for (int i = 0; i < poly.Length; i++)
                {
                    float u = Math.Clamp(poly[i].X * invW, 0f, 1f);
                    float v = Math.Clamp(poly[i].Y * invH, 0f, 1f);
                    float fade = Math.Max(0f, (u - 0.35f) / 0.65f) * (1f - v * 0.65f);
                    htColors[i] = new Color(ht.R, ht.G, ht.B, OwnerButton.HalftoneStrength * fade);
                }
                UiHalftone.DrawPolygon(this, halftoneTexture, poly, htColors, Math.Max(7.5f, OwnerButton.HalftoneScale));
            }

            // Hover or idle comic sheen stripe (tapered cel-slash when HardCelShading is active).
            float sheen = OwnerButton.ActiveSheenProgress;
            if (OwnerButton.Detail == 2 && sheen >= -0.05f && sheen <= 1.15f && !disabled)
            {
                float sx = Mathf.Lerp(-24f, w + 24f, sheen);
                float bw = Math.Max(16f, w * (OwnerButton.HardCelShading ? 0.065f : 0.11f));
                Vector2[] streak = [
                    new(Math.Clamp(sx, 2f, w - 2f), 2f),
                    new(Math.Clamp(sx + bw, 2f, w - 2f), 2f),
                    new(Math.Clamp(sx + bw - 24f, 2f, w - 2f), h - 2f),
                    new(Math.Clamp(sx - 24f, 2f, w - 2f), h - 2f)
                ];
                if (streak[1].X > streak[0].X + 2f)
                {
                    Color sheenCol = OwnerButton.HardCelShading ? OwnerButton.SlashSheenColor : new Color(1f, 1f, 1f, 0.34f);
                    UiVector.DrawPolygonAA(this, streak, sheenCol);
                }
            }

            // Thick black ink border.
            UiVector.DrawPolylineAA(this, poly, ink, OwnerButton.BorderWidth, closed: true);
        }

        private void DrawStarburst(float w, float h, Color fill, Color ink, float hover, float press, bool disabled)
        {
            Vector2 center = new(w * 0.5f, h * 0.5f);
            float rx = w * 0.54f;
            float ry = h * 0.56f;
            const int points = 24;

            Vector2[] BuildBurst(float s, float phase, float outerVar)
            {
                var pts = new Vector2[points];
                for (int i = 0; i < points; i++)
                {
                    float a = i * Mathf.Tau / points + phase;
                    bool tip = i % 2 == 0;
                    float radial = tip ? (i % 4 == 0 ? 1.08f + outerVar : 0.94f) : 0.69f;
                    pts[i] = center + new Vector2(MathF.Cos(a) * rx * radial * s, MathF.Sin(a) * ry * radial * s);
                }
                return pts;
            }

            float shadowScale = disabled ? 0.5f : (1f + hover * 0.25f) * (1f - press * 0.72f);
            Vector2[] baseBurst = BuildBurst(1.0f, -0.06f, 0.08f);
            Vector2[] accentBurst = BuildBurst(1.03f, 0.09f, 0.05f);
            Vector2[] inkShell = BuildBurst(1.08f, -0.06f, 0.09f);
            Vector2[] innerCore = BuildBurst(0.76f, -0.06f, 0.02f);

            if (!disabled && shadowScale > 0.05f)
            {
                DrawSetTransform(OwnerButton.ShadowOffsetB * shadowScale);
                UiVector.DrawPolygonAA(this, baseBurst, OwnerButton.ShadowColorB);
                DrawSetTransform(OwnerButton.ShadowOffsetA * shadowScale);
                UiVector.DrawPolygonAA(this, baseBurst, OwnerButton.ShadowColorA);
                DrawSetTransform(Vector2.Zero);
            }

            // Heavy black ink outer burst shell.
            UiVector.DrawPolygonAA(this, inkShell, ink);

            // Secondary pop burst spikes peeking out (hot magenta behind yellow).
            if (!disabled)
            {
                UiVector.DrawPolygonAA(this, accentBurst, OwnerButton.SecondaryBurstColor);
                UiVector.DrawPolylineAA(this, accentBurst, ink, 2.8f, closed: true);
            }

            // Primary acid-yellow (or hovered) main comic burst.
            UiVector.DrawPolygonAA(this, baseBurst, fill);
            UiVector.DrawPolylineAA(this, baseBurst, ink, 3.6f, closed: true);

            // Inner lighter reading center so text stays razor sharp.
            if (!disabled)
                UiVector.DrawPolygonAA(this, innerCore, fill.Lightened(0.22f));
        }

        private static Vector2[] BuildSkewPoly(float w, float h, float skewPx)
        {
            float s = Math.Clamp(Math.Abs(skewPx), 0f, Math.Min(w * 0.24f, 24f));
            float inset = 2f;
            if (skewPx >= 0f)
                return [new(inset + s, inset), new(w - inset, inset), new(w - inset - s, h - inset), new(inset, h - inset)];
            return [new(inset, inset), new(w - inset - s, inset), new(w - inset, h - inset), new(inset + s, h - inset)];
        }

        private static Vector2[] BuildCutPoly(float w, float h, float cut)
        {
            float c = Math.Clamp(cut, 2f, Math.Min(w, h) * 0.3f);
            const float o = 2f;
            return [new(o + c, o), new(w - o - c, o), new(w - o, o + c), new(w - o, h - o - c),
                new(w - o - c, h - o), new(o + c, h - o), new(o, h - o - c), new(o, o + c)];
        }

        private static Vector2[] BuildBladePoly(float w, float h, float cut, int side)
        {
            const float o = 2f;
            float topBevel = Math.Clamp(cut * 0.55f, 3f, h * 0.22f);
            float taper = Math.Clamp(Math.Min(h * 0.42f, w * 0.10f), 10f, 34f);
            float leftSlope = side > 0 ? 4f : taper;
            float rightSlope = side < 0 ? 4f : taper;
            return [
                new(o + topBevel, o),
                new(w - o - topBevel, o),
                new(w - o, o + topBevel),
                new(w - o - rightSlope, h - o - topBevel * 0.5f),
                new(w - o - rightSlope - topBevel * 0.6f, h - o),
                new(o + leftSlope + topBevel * 0.6f, h - o),
                new(o + leftSlope, h - o - topBevel * 0.5f),
                new(o, o + topBevel)
            ];
        }

        private static Vector2[] BuildHorizontalSlice(Vector2[] poly, float yStartRatio, float yEndRatio)
        {
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var pt in poly) { if (pt.Y < minY) minY = pt.Y; if (pt.Y > maxY) maxY = pt.Y; }
            float y0 = Mathf.Lerp(minY, maxY, yStartRatio);
            float y1 = Mathf.Lerp(minY, maxY, yEndRatio);
            var clipped = ClipY(poly, y0, keepBelow: true);
            clipped = ClipY(clipped, y1, keepBelow: false);
            return clipped;
        }

        private static Vector2[] ClipY(Vector2[] poly, float yCut, bool keepBelow)
        {
            if (poly.Length < 3) return [];
            var result = new System.Collections.Generic.List<Vector2>(poly.Length + 2);
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                bool aIn = keepBelow ? a.Y >= yCut : a.Y <= yCut;
                bool bIn = keepBelow ? b.Y >= yCut : b.Y <= yCut;
                if (aIn) result.Add(a);
                if (aIn != bIn && Math.Abs(b.Y - a.Y) > 0.001f)
                {
                    float t = (yCut - a.Y) / (b.Y - a.Y);
                    result.Add(a.Lerp(b, t));
                }
            }
            return [.. result];
        }

        private static Vector2[] InsetPoly(Vector2[] poly, Vector2 center, float insetPx)
        {
            var res = new Vector2[poly.Length];
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 d = poly[i] - center;
                float len = d.Length();
                res[i] = len > insetPx + 2f ? poly[i] - (d / len) * insetPx : poly[i];
            }
            return res;
        }
    }
}

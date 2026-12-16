using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Interactive metallic foil booster pouch with swipe-to-tear and click-to-rip GPU shader support.</summary>
[GlobalClass]
public partial class UiPackPouch : Control
{
    [Export] public Texture2D? PackTexture { get; set; }
    [Export] public Color SeamGlowColor { get; set; } = new("18e4eb");
    [Export] public Color HoloColor { get; set; } = new("ffd93d");
    [Export] public float SeamRatio { get; set; } = 0.19f;
    [Export] public string TargetButtonName { get; set; } = "PackTearTarget";
    /// <summary>Set before entering the tree to drive an external model from TearProgress and SplitFly.</summary>
    [Export] public bool InputOnly { get; set; }

    public float TearProgress { get; private set; }
    public float SplitFly { get; private set; }
    public bool IsOpened { get; private set; }
    public bool IsRipping { get; private set; }
    public int Detail { get; private set; } = 2;

    public event Action<float>? TearProgressChanged;
    public event Action? Opened;

    private TextureRect shadowRect = null!;
    private TextureRect bodyRect = null!;
    private Button hitButton = null!;
    private Control chevronGuide = null!;
    private ShaderMaterial? material;

    private Vector2 baseOrigin;
    private bool baseOriginCaptured;
    private bool dragging;
    private float pressStartX;
    private float pressStartTear;
    private float dragTravelX;
    private float lastNotifiedTear;
    private float autoRipElapsed;
    private float autoRipStart;
    private float autoRipDuration;
    private float currentTiltDeg;
    private Vector2 currentScale = Vector2.One;
    private Vector2 currentPtrTilt = Vector2.Zero;

    public override void _Ready()
    {
        if (!baseOriginCaptured)
        {
            baseOrigin = Position;
            baseOriginCaptured = true;
        }
        PivotOffset = Size * 0.5f;

        if (!InputOnly) BuildFoil();
        BuildTarget();
        SyncShader();
    }

    private void BuildFoil()
    {
        shadowRect = new TextureRect
        {
            Name = "PouchShadow",
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Texture = PackTexture,
            Position = new Vector2(12f, 16f),
            Size = Size,
            Modulate = new Color(0.02f, 0.04f, 0.09f, 0.72f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(shadowRect);

        EnsureMaterial();
        bodyRect = new TextureRect
        {
            Name = "PouchBody",
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Texture = PackTexture,
            Position = Vector2.Zero,
            Size = Size,
            Material = material,
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(bodyRect);

        chevronGuide = new TearChevronGuide
        {
            Name = "TearChevronGuide",
            Position = new Vector2(10f, Size.Y * SeamRatio - 18f),
            Size = new Vector2(Mathf.Max(120f, Size.X - 20f), 36f),
            AccentColor = SeamGlowColor,
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(chevronGuide);
    }

    private void BuildTarget()
    {
        hitButton = new Button
        {
            Name = TargetButtonName,
            Position = Vector2.Zero,
            Size = Size,
            Flat = true,
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            Modulate = new Color(1f, 1f, 1f, 0f)
        };
        var emptyStyle = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "hover", "pressed", "disabled", "focus" })
            hitButton.AddThemeStyleboxOverride(state, emptyStyle);
        hitButton.Pressed += OnTargetButtonPressed;
        hitButton.GuiInput += OnTargetGuiInput;
        AddChild(hitButton);
    }

    public override void _ExitTree()
    {
        if (bodyRect != null && GodotObject.IsInstanceValid(bodyRect))
            bodyRect.Material = null;
        if (material != null && GodotObject.IsInstanceValid(material))
            material.Dispose();
        material = null;
    }

    public void Configure(Texture2D? texture, Color seamGlow, Color holo, float seamRatio = 0.19f, string? targetName = null)
    {
        PackTexture = texture;
        SeamGlowColor = seamGlow;
        HoloColor = holo;
        SeamRatio = seamRatio;
        if (!string.IsNullOrEmpty(targetName)) TargetButtonName = targetName;
        if (IsInsideTree())
        {
            if (shadowRect != null && GodotObject.IsInstanceValid(shadowRect)) shadowRect.Texture = texture;
            if (bodyRect != null && GodotObject.IsInstanceValid(bodyRect)) bodyRect.Texture = texture;
            if (hitButton != null && GodotObject.IsInstanceValid(hitButton)) hitButton.Name = TargetButtonName;
            if (chevronGuide is TearChevronGuide guide && GodotObject.IsInstanceValid(guide))
            {
                guide.AccentColor = seamGlow;
                guide.Position = new Vector2(10f, Size.Y * SeamRatio - 18f);
                guide.QueueRedraw();
            }
            if (!InputOnly) EnsureMaterial();
            SyncShader();
        }
    }

    public void QuickRip()
    {
        if (IsOpened || IsRipping) return;
        if (Detail <= 0)
        {
            TearProgress = 1f;
            SyncShader();
            TriggerOpen();
            return;
        }
        IsRipping = true;
        dragging = false;
        autoRipElapsed = 0f;
        autoRipStart = TearProgress;
        autoRipDuration = Detail == 1 ? 0.15f : 0.28f;
        if (hitButton != null && GodotObject.IsInstanceValid(hitButton))
            hitButton.Disabled = true;
    }

    public void SampleExit(float progress)
    {
        SplitFly = Math.Clamp(progress, 0f, 1f);
        if (InputOnly) return;
        float dropY = UiTimeline.Ease(SplitFly) * 90f;
        Position = baseOrigin + new Vector2(0f, dropY);
        Modulate = new Color(1f, 1f, 1f, Math.Clamp(1f - SplitFly * 1.15f, 0f, 1f));
        if (shadowRect != null && GodotObject.IsInstanceValid(shadowRect))
            shadowRect.Visible = SplitFly < 0.08f;
        SyncShader();
    }

    public void UpdateSurface(double clock, double delta, Vector2 localPointer, bool pointerValid, int detail)
    {
        Detail = Math.Clamp(detail, 0, 2);
        if (!baseOriginCaptured)
        {
            baseOrigin = Position;
            baseOriginCaptured = true;
        }

        if (IsRipping && !IsOpened)
        {
            autoRipElapsed += (float)Math.Max(0.0, delta);
            float t = autoRipDuration <= 0.001f ? 1f : Math.Clamp(autoRipElapsed / autoRipDuration, 0f, 1f);
            float eased = 1f - MathF.Pow(1f - t, 2.2f);
            AdvanceTear(Mathf.Lerp(autoRipStart, 1f, eased));
            if (t >= 0.85f) TriggerOpen();
        }

        if (InputOnly) return;
        if (!IsOpened && chevronGuide is TearChevronGuide guide && GodotObject.IsInstanceValid(guide))
        {
            guide.Visible = Detail > 0 && !IsRipping && TearProgress < 0.05f;
            if (guide.Visible)
            {
                guide.Phase = (float)clock;
                guide.QueueRedraw();
            }
        }

        if (!IsOpened)
        {
            Rect2 rect = new(baseOrigin, Size);
            bool inside = pointerValid && rect.HasPoint(localPointer);
            Vector2 targetTilt = inside
                ? ((localPointer - rect.GetCenter()) / (Size * 0.5f)).Clamp(-Vector2.One, Vector2.One)
                : Vector2.Zero;
            float lerpRate = delta > 0 ? 1f - MathF.Exp(-14f * (float)delta) : 1f;
            currentPtrTilt = currentPtrTilt.Lerp(targetTilt, lerpRate);

            float bobY = Detail == 2 && !dragging && !IsRipping ? MathF.Sin((float)clock * 2.4f) * 5.0f : 0f;
            float targetRot = Detail == 0 ? 0f
                : dragging ? (TearProgress - 0.35f) * 5.5f
                : IsRipping ? 3.5f
                : currentPtrTilt.X * 2.8f + (Detail == 2 ? MathF.Sin((float)clock * 1.6f) * 1.2f : 0f);
            Vector2 targetScale = Detail == 0 ? Vector2.One
                : inside || dragging || IsRipping ? new Vector2(1.035f, 1.035f) : Vector2.One;

            currentTiltDeg = Mathf.Lerp(currentTiltDeg, targetRot, lerpRate);
            currentScale = currentScale.Lerp(targetScale, lerpRate);

            PivotOffset = Size * 0.5f;
            Position = baseOrigin + new Vector2(dragging ? TearProgress * 6f : 0f, bobY);
            RotationDegrees = currentTiltDeg;
            Scale = currentScale;
        }

        SyncShader((float)clock);
    }

    private void OnTargetButtonPressed()
    {
        // Fires on programmatic EmitSignal(Pressed) in tests or clean clicks without drag travel.
        if (!IsOpened && !IsRipping) QuickRip();
    }

    private void OnTargetGuiInput(InputEvent @event)
    {
        if (IsOpened || IsRipping) return;
        if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
        {
            if (mb.Pressed)
            {
                dragging = true;
                pressStartX = mb.Position.X;
                pressStartTear = TearProgress;
                dragTravelX = 0f;
            }
            else if (dragging)
            {
                bool wasClick = dragTravelX < 16f && TearProgress < 0.65f;
                dragging = false;
                if (wasClick)
                {
                    QuickRip();
                    GetViewport().SetInputAsHandled();
                }
            }
        }
        else if (@event is InputEventMouseMotion mm && dragging)
        {
            float dx = mm.Position.X - pressStartX;
            dragTravelX = MathF.Max(dragTravelX, MathF.Abs(dx));
            if (dragTravelX >= 12f)
            {
                float next = pressStartTear + MathF.Max(0f, dx) / MathF.Max(140f, Size.X * 0.68f);
                AdvanceTear(next);
                if (TearProgress >= 0.65f)
                {
                    dragging = false;
                    TriggerOpen();
                }
                GetViewport().SetInputAsHandled();
            }
        }
    }

    private void AdvanceTear(float next)
    {
        float clamped = Math.Clamp(next, 0f, 1f);
        if (clamped <= TearProgress) return;
        TearProgress = clamped;
        if (TearProgress - lastNotifiedTear >= 0.12f || TearProgress >= 0.65f)
        {
            lastNotifiedTear = TearProgress;
            TearProgressChanged?.Invoke(TearProgress);
        }
        SyncShader();
    }

    private void TriggerOpen()
    {
        if (IsOpened) return;
        IsOpened = true;
        IsRipping = false;
        dragging = false;
        TearProgress = 1f;
        if (chevronGuide != null && GodotObject.IsInstanceValid(chevronGuide))
            chevronGuide.Visible = false;
        if (hitButton != null && GodotObject.IsInstanceValid(hitButton))
            hitButton.Disabled = true;
        SyncShader();
        Opened?.Invoke();
    }

    private void EnsureMaterial()
    {
        if (material != null && GodotObject.IsInstanceValid(material)) return;
        material = UiShaders.Material("comic_pack_tear");
    }

    private void SyncShader(float clock = 0f)
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("tear_progress", TearProgress);
        material.SetShaderParameter("seam_y", SeamRatio);
        material.SetShaderParameter("split_fly", SplitFly);
        material.SetShaderParameter("time_sec", Detail >= 2 ? clock : 0f);
        material.SetShaderParameter("detail", Detail);
        material.SetShaderParameter("pointer_tilt", currentPtrTilt);
        material.SetShaderParameter("seam_glow_color", SeamGlowColor);
        material.SetShaderParameter("holo_color", HoloColor);
    }

    private sealed partial class TearChevronGuide : Control
    {
        public Color AccentColor { get; set; } = new("18e4eb");
        public float Phase { get; set; }

        public override void _Draw()
        {
            float shift = ((Phase * 0.9f) % 1f) * 28f;
            float baseX = 4f + shift;
            float cy = Size.Y * 0.5f;
            float alpha = 0.92f * (1f - Math.Clamp((shift - 18f) / 10f, 0f, 1f));
            for (int i = 0; i < 3; i++)
            {
                float x = baseX + i * 24f;
                float a = alpha * (1f - i * 0.20f);
                DrawPolyline(
                    [new(x - 7f, cy - 9f), new(x + 7f, cy), new(x - 7f, cy + 9f)],
                    new Color(0.03f, 0.05f, 0.10f, a), 7.0f, true);
                DrawPolyline(
                    [new(x - 7f, cy - 9f), new(x + 7f, cy), new(x - 7f, cy + 9f)],
                    new Color(AccentColor, a), 4.2f, true);
                DrawPolyline(
                    [new(x - 7f, cy - 9f), new(x + 7f, cy), new(x - 7f, cy + 9f)],
                    new Color(1f, 1f, 1f, a * 0.85f), 1.8f, true);
            }
        }
    }
}

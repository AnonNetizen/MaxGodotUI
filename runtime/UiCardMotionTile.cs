using Godot;
using System;

namespace MaxGodotUI;

/// <summary>
/// Interactive card container for grids (decks, archives, rewards) providing staggered entrance,
/// organic idle breath/tilt, 2.5D pointer-following tilt, hover Z-lift, and smooth in-place zoom.
/// </summary>
[GlobalClass]
public partial class UiCardMotionTile : Control
{
	private readonly Control visualHost = new()
	{
		Name = "VisualHost",
		MouseFilter = MouseFilterEnum.Ignore,
	};

	private readonly Control hoverRim = new()
	{
		Name = "HoverRim",
		MouseFilter = MouseFilterEnum.Ignore,
		Visible = false,
	};

	private Control? cardVisual;
	private UiCardTilt3D? tilt3D;
	private Vector2? mountedHostSize;
	private StyleBoxFlat? rimStyle;
	private Panel? rimPanel;
	private bool hovered;
	private bool entering;
	private float rimAlpha;
	private Vector2 lastLocalPointer;
	private Tween? entranceTween;

	public SurfaceMotion Motion { get; } = new()
	{
		IdleEnabled = false,
		Inertial = true,
		Resting = false,
		Stable = false,
		IdleTiltDegrees = 1.4f,
		IdleBobAmplitude = 2.6f,
		IdleBreathScale = 0.009f,
		IdleSpeed = 2.0f,
		MaxHoverTiltDegrees = 6.5f,
		HoverScaleBoost = 0.18f,
	};

	public Control VisualHost => visualHost;
	public UiCardTilt3D? Tilt3D => tilt3D;
	public int BaseZIndex { get; set; }
	public int HoverZIndex { get; set; } = 40;
	public float HoverScale { get; set; } = 1.18f;
	public float EntranceDelay { get; set; }
	public bool IdleWhenUnhovered { get; set; }
	public bool Enable3DTilt { get; set; } = true;
	public float MaxTiltYawDegrees { get; set; } = 16f;
	public float MaxTiltPitchDegrees { get; set; } = 14f;
	public bool IsHovered => hovered;
	public bool IsEntering => entering;
	public bool ShowHoverRim { get; set; } = true;
	public Color HoverRimColor { get; set; } = new(1.0f, 0.86f, 0.28f, 0.92f);

	private bool lockedStyle;
	public bool LockedStyle
	{
		get => lockedStyle;
		set
		{
			lockedStyle = value;
			ApplyMotionProfile();
		}
	}

	public Func<Control?>? GetDetail { get; set; }
	public Action? OnHovered { get; set; }
	public Action? OnPressed { get; set; }

	private Control? detailNode;

	public UiCardMotionTile()
	{
		MouseFilter = MouseFilterEnum.Stop;
		ClipContents = false;
		AddChild(visualHost);

		rimPanel = new Panel { Name = "HoverRimPanel", MouseFilter = MouseFilterEnum.Ignore };
		rimStyle = new StyleBoxFlat
		{
			BgColor = Colors.Transparent,
			DrawCenter = false,
			BorderWidthLeft = 3,
			BorderWidthTop = 3,
			BorderWidthRight = 3,
			BorderWidthBottom = 3,
			BorderColor = HoverRimColor,
			CornerRadiusTopLeft = 10,
			CornerRadiusTopRight = 10,
			CornerRadiusBottomLeft = 10,
			CornerRadiusBottomRight = 10,
			ShadowColor = new Color(HoverRimColor.R, HoverRimColor.G, HoverRimColor.B, 0.42f),
			ShadowSize = 8,
		};
		rimPanel.AddThemeStyleboxOverride("panel", rimStyle);
		hoverRim.AddChild(rimPanel);
		visualHost.AddChild(hoverRim);
	}

	public UiCardMotionTile(Vector2 tileSize, int index = 0) : this()
	{
		CustomMinimumSize = tileSize;
		Size = tileSize;
		EntranceDelay = Math.Clamp(index * 0.016f, 0f, 0.28f);
		Motion.Phase = index * 0.57f;
	}

	/// <summary>Mounts a visual control inside the motion host so idle/hover tilt move the whole face cleanly.</summary>
	public void MountVisual(Control visual, Vector2? hostSize = null, bool ignoreNonButtons = true)
	{
		if (cardVisual is not null && IsInstanceValid(cardVisual))
			cardVisual.QueueFree();
		cardVisual = visual;
		if (ignoreNonButtons)
			SetNonButtonsIgnore(visual);

		Vector2 targetSize = hostSize ?? (CustomMinimumSize.X > 0 && CustomMinimumSize.Y > 0 ? CustomMinimumSize : Size);
		mountedHostSize = targetSize;
		visual.Position = Vector2.Zero;
		if (Enable3DTilt && targetSize.X > 1f && targetSize.Y > 1f)
		{
			if (tilt3D is null || !IsInstanceValid(tilt3D))
			{
				tilt3D = new UiCardTilt3D { Name = "Tilt3D", MouseFilter = MouseFilterEnum.Ignore };
				visualHost.AddChild(tilt3D);
			}
			tilt3D.Configure(targetSize, oversampleScale: 1.25f);
			tilt3D.MountContent(visual);
			if (hoverRim.GetParent() != tilt3D.ContentRoot)
				hoverRim.Reparent(tilt3D.ContentRoot, keepGlobalTransform: false);
			hoverRim.MoveToFront();
		}
		else
		{
			if (tilt3D is not null && IsInstanceValid(tilt3D))
			{
				tilt3D.QueueFree();
				tilt3D = null;
			}
			if (hoverRim.GetParent() != visualHost)
				hoverRim.Reparent(visualHost, keepGlobalTransform: false);
			visualHost.AddChild(visual);
			hoverRim.MoveToFront();
		}
		ApplyHostBounds(targetSize);
	}

	public override void _Ready()
	{
		ApplyMotionProfile();
		ApplyHostBounds(GetHostSize());
		Motion.Visual = visualHost;
		MouseEntered += HandleMouseEntered;
		MouseExited += HandleMouseExited;
		Resized += () => ApplyHostBounds(GetHostSize());

		if (EntranceDelay > 0f && IsInsideTree())
		{
			entering = true;
			visualHost.Scale = new Vector2(0.94f, 0.94f);
			visualHost.Position = new Vector2(0f, 10f);
			entranceTween?.Kill();
			entranceTween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
			entranceTween.SetParallel(true);
			entranceTween.TweenProperty(visualHost, "scale", Vector2.One, 0.22).SetDelay(EntranceDelay)
				.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
			entranceTween.TweenProperty(visualHost, "position", Vector2.Zero, 0.22).SetDelay(EntranceDelay)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			entranceTween.Chain().TweenCallback(Callable.From(() =>
			{
				entering = false;
				Vector2 hs = GetHostSize();
				Motion.Step(0.016, hs * 0.5f, new Vector2(0.5f, 0.5f), true, false, 1f, true);
			}));
		}
		else
		{
			Vector2 hs = GetHostSize();
			Motion.Step(0.016, hs * 0.5f, new Vector2(0.5f, 0.5f), true, false, 1f, true);
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (hovered && @event is InputEventMouseMotion motion &&
			!new Rect2(Vector2.Zero, Size).HasPoint(GetGlobalTransformWithCanvas().AffineInverse() * motion.Position))
		{
			SetHovered(false);
		}
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseMotion motion)
		{
			lastLocalPointer = motion.Position;
			if (!hovered)
				SetHovered(true);
		}
		else if (@event is InputEventMouseButton button && button.Pressed && button.ButtonIndex == MouseButton.Left && OnPressed is not null)
		{
			OnPressed();
			AcceptEvent();
		}
	}

	public override void _Process(double delta)
	{
		if (entering)
		{
			if (hovered)
			{
				entranceTween?.Kill();
				entering = false;
				visualHost.Scale = Vector2.One;
				visualHost.Position = Vector2.Zero;
			}
			else
			{
				return;
			}
		}

		Vector2 hostSize = GetHostSize();
		Vector2 pointer = hostSize * 0.5f;
		Vector2 normalized = new(0.5f, 0.5f);
		if (hovered && hostSize.X > 1f && hostSize.Y > 1f)
		{
			pointer = lastLocalPointer;
			normalized = new Vector2(
				Math.Clamp(lastLocalPointer.X / hostSize.X, 0f, 1f),
				Math.Clamp(lastLocalPointer.Y / hostSize.Y, 0f, 1f));
		}

		Motion.Visual = visualHost;
		bool allowIdle = IdleWhenUnhovered || hovered;
		Motion.IdleEnabled = allowIdle;
		Motion.Resting = allowIdle;
		Motion.Step(delta, pointer, normalized, true, false);
		tilt3D?.SetTiltTarget(hovered, normalized, lockedStyle ? 9f : MaxTiltYawDegrees, lockedStyle ? 8f : MaxTiltPitchDegrees);

		float targetRim = hovered && ShowHoverRim && !lockedStyle ? 1f : 0f;
		if (Mathf.Abs(rimAlpha - targetRim) > 0.005f)
		{
			rimAlpha = Mathf.MoveToward(rimAlpha, targetRim, (float)delta * 9f);
			if (rimStyle is not null)
			{
				rimStyle.BorderColor = new Color(HoverRimColor.R, HoverRimColor.G, HoverRimColor.B, HoverRimColor.A * rimAlpha);
				rimStyle.ShadowColor = new Color(HoverRimColor.R, HoverRimColor.G, HoverRimColor.B, 0.42f * rimAlpha);
			}
			hoverRim.Visible = rimAlpha > 0.01f;
			tilt3D?.RequestCapture(2);
		}
		else if (targetRim <= 0f && hoverRim.Visible)
		{
			hoverRim.Visible = false;
			tilt3D?.RequestCapture(2);
		}
	}

	public void SetHovered(bool value)
	{
		if (hovered == value)
			return;
		hovered = value;
		ZIndex = value ? HoverZIndex : BaseZIndex;
		if (value)
			lastLocalPointer = GetLocalMousePosition();
		else
			lastLocalPointer = GetHostSize() * 0.5f;

		bool allowIdle = IdleWhenUnhovered || value;
		Motion.IdleEnabled = allowIdle;
		Motion.Resting = allowIdle;

		Vector2 hostSize = GetHostSize();
		float direction = value && hostSize.X > 1f
			? Math.Clamp((lastLocalPointer.X / hostSize.X - 0.5f) * 2f, -1f, 1f)
			: 0f;
		Motion.SetHover(value, value ? lastLocalPointer : hostSize * 0.5f, direction, true);
		Vector2 normPtr = value && hostSize.X > 1f && hostSize.Y > 1f
			? new Vector2(Math.Clamp(lastLocalPointer.X / hostSize.X, 0f, 1f), Math.Clamp(lastLocalPointer.Y / hostSize.Y, 0f, 1f))
			: new Vector2(0.5f, 0.5f);
		tilt3D?.SetTiltTarget(value, normPtr, lockedStyle ? 9f : MaxTiltYawDegrees, lockedStyle ? 8f : MaxTiltPitchDegrees);

		if (value)
		{
			OnHovered?.Invoke();
			if (detailNode is null && GetDetail is not null)
			{
				detailNode = GetDetail();
				if (detailNode is not null)
					visualHost.AddChild(detailNode);
			}
			if (detailNode is not null)
				detailNode.Visible = true;
		}
		else if (detailNode is not null)
		{
			detailNode.Visible = false;
		}
	}

	private void HandleMouseEntered()
	{
		lastLocalPointer = GetLocalMousePosition();
		SetHovered(true);
	}

	private void HandleMouseExited()
	{
		SetHovered(false);
	}

	private void ApplyMotionProfile()
	{
		bool allowIdle = IdleWhenUnhovered || hovered;
		Motion.IdleEnabled = allowIdle;
		Motion.Resting = allowIdle;
		if (lockedStyle)
		{
			Motion.IdleTiltDegrees = 0.4f;
			Motion.IdleBobAmplitude = 1.4f;
			Motion.IdleBreathScale = 0.004f;
			Motion.MaxHoverTiltDegrees = 1.0f;
			Motion.HoverScaleBoost = 0.06f;
		}
		else
		{
			Motion.IdleTiltDegrees = 0.6f;
			Motion.IdleBobAmplitude = 2.6f;
			Motion.IdleBreathScale = 0.009f;
			Motion.MaxHoverTiltDegrees = 1.6f;
			Motion.HoverScaleBoost = Math.Max(0f, HoverScale - 1f);
		}
	}

	private Vector2 GetHostSize()
	{
		if (mountedHostSize is { } ms && ms.X > 1f && ms.Y > 1f)
			return ms;
		if (Size.X > 1f && Size.Y > 1f)
			return Size;
		return CustomMinimumSize;
	}

	private void ApplyHostBounds(Vector2 size)
	{
		if (size.X <= 0f || size.Y <= 0f)
			return;
		visualHost.Size = size;
		visualHost.PivotOffset = size * 0.5f;
		if (tilt3D is not null && IsInstanceValid(tilt3D))
		{
			tilt3D.Position = Vector2.Zero;
			hoverRim.Size = size;
			hoverRim.Position = Vector2.Zero;
		}
		else
		{
			hoverRim.Size = size + new Vector2(4f, 4f);
			hoverRim.Position = new Vector2(-2f, -2f);
		}
		if (rimPanel is not null)
		{
			rimPanel.Size = hoverRim.Size;
			rimPanel.Position = Vector2.Zero;
		}
	}

	private static void SetNonButtonsIgnore(Node root)
	{
		foreach (Node child in root.GetChildren())
		{
			if (child is Control ctrl && ctrl is not BaseButton)
				ctrl.MouseFilter = MouseFilterEnum.Ignore;
			SetNonButtonsIgnore(child);
		}
	}
}

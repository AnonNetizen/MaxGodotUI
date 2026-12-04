using Godot;
using System;

namespace MaxGodotUI;

/// <summary>
/// Captures 2D card UI inside an offscreen SubViewport and renders it through a true perspective
/// ray-plane shader so whichever edge or corner the cursor touches pitches away and casts depth shadow.
/// </summary>
[GlobalClass]
public partial class UiCardTilt3D : Control
{
	private readonly SubViewport viewport = new()
	{
		Name = "TiltViewport",
		Disable3D = true,
		TransparentBg = false,
		GuiDisableInput = true,
		RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
	};

	private readonly Control contentRoot = new()
	{
		Name = "TiltContentRoot",
		MouseFilter = MouseFilterEnum.Ignore,
	};

	private readonly ColorRect backingRect = new()
	{
		Name = "TiltBacking",
		Color = new Color("070a12"),
		MouseFilter = MouseFilterEnum.Ignore,
	};

	private readonly TextureRect quad = new()
	{
		Name = "TiltQuad",
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
		StretchMode = TextureRect.StretchModeEnum.Scale,
		TextureFilter = TextureFilterEnum.Linear,
		MouseFilter = MouseFilterEnum.Ignore,
	};

	private ShaderMaterial? material;
	private Vector2 displaySize = new(240f, 336f);
	private float oversample = 1.25f;
	private int captureFrames = 3;
	private Vector2 currentTilt;
	private Vector2 tiltVelocity;
	private Vector2 targetTilt;
	private float hoverAmount;
	private float targetHover;
	private bool hovered;
	private bool paramsDirty = true;

	public Control ContentRoot => contentRoot;
	public Vector2 CurrentTiltRadians => currentTilt;
	public float HoverAmount => hoverAmount;
	public bool TiltEnabled { get; set; } = true;
	public bool LiveUpdateWhenHovered { get; set; } = true;
	public float SheenStrength { get; set; } = 0.24f;
	public float ShadowStrength { get; set; } = 0.42f;
	public float Perspective { get; set; } = 2.65f;
	public float Pad { get; set; } = 0.18f;

	public UiCardTilt3D()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = false;
		AddChild(viewport);
		viewport.AddChild(contentRoot);
		contentRoot.AddChild(backingRect);
		material = UiShaders.Material("card_tilt_3d");
		quad.Material = material;
		quad.Texture = viewport.GetTexture();
		AddChild(quad);
	}

	public void Configure(Vector2 cardDisplaySize, float oversampleScale = 1.25f)
	{
		if (cardDisplaySize.X <= 1f || cardDisplaySize.Y <= 1f)
			return;
		displaySize = cardDisplaySize;
		oversample = Math.Clamp(oversampleScale, 1f, 2f);
		Size = displaySize;
		CustomMinimumSize = displaySize;

		viewport.Size = new Vector2I(
			Math.Max(2, Mathf.RoundToInt(displaySize.X * oversample)),
			Math.Max(2, Mathf.RoundToInt(displaySize.Y * oversample)));
		contentRoot.Size = displaySize;
		contentRoot.Scale = Vector2.One * oversample;
		backingRect.Size = displaySize;

		quad.Position = -displaySize * Pad;
		quad.Size = displaySize * (1f + 2f * Pad);
		ApplyStaticUniforms();
		RequestCapture(3);
	}

	public void MountContent(Control child)
	{
		child.MouseFilter = MouseFilterEnum.Ignore;
		contentRoot.AddChild(child);
		RequestCapture(4);
	}

	public void RequestCapture(int frames = 3)
	{
		captureFrames = Math.Max(captureFrames, frames);
		if (viewport.RenderTargetUpdateMode != SubViewport.UpdateMode.Always)
			viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
	}

	public void SetTiltTarget(bool isHovered, Vector2 normalizedPointer, float maxYawDeg = 16f, float maxPitchDeg = 14f)
	{
		hovered = isHovered && TiltEnabled;
		targetHover = hovered ? 1f : 0f;
		if (hovered)
		{
			Vector2 offset = new Vector2(
				Math.Clamp(normalizedPointer.X, 0f, 1f) - 0.5f,
				Math.Clamp(normalizedPointer.Y, 0f, 1f) - 0.5f) * 2f;
			targetTilt = new Vector2(
				offset.X * Mathf.DegToRad(maxYawDeg),
				offset.Y * Mathf.DegToRad(maxPitchDeg));
			if (LiveUpdateWhenHovered)
				viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
		}
		else
		{
			targetTilt = Vector2.Zero;
		}
	}

	public override void _Ready()
	{
		ApplyStaticUniforms();
		RequestCapture(3);
	}

	public override void _Process(double delta)
	{
		double clamped = Math.Clamp(delta, 0.0, 0.05);
		int substeps = Math.Max(1, (int)Math.Ceiling(clamped * 120.0));
		float dt = (float)(clamped / substeps);
		if (dt > 0f)
		{
			float omega = targetHover > 0.5f ? 22f : 15f;
			float k = omega * omega;
			float c = 2f * omega;
			for (int i = 0; i < substeps; i++)
			{
				tiltVelocity += (k * (targetTilt - currentTilt) - c * tiltVelocity) * dt;
				currentTilt += tiltVelocity * dt;
			}
			float nextHover = Mathf.Lerp(hoverAmount, targetHover, 1f - MathF.Exp(-16f * (float)clamped));
			if (targetHover <= 0f && nextHover < 0.002f && currentTilt.LengthSquared() < 0.000001f && tiltVelocity.LengthSquared() < 0.0001f)
			{
				nextHover = 0f;
				currentTilt = Vector2.Zero;
				tiltVelocity = Vector2.Zero;
			}
			if (Mathf.Abs(nextHover - hoverAmount) > 0.0001f || (targetTilt - currentTilt).LengthSquared() > 0.0000002f || currentTilt != Vector2.Zero)
				paramsDirty = true;
			hoverAmount = nextHover;
		}

		if (paramsDirty && material is not null)
		{
			ApplyStaticUniforms();
			material.SetShaderParameter("tilt", TiltEnabled ? currentTilt : Vector2.Zero);
			material.SetShaderParameter("hover_amount", TiltEnabled ? hoverAmount : 0f);
			paramsDirty = currentTilt != Vector2.Zero || targetTilt != Vector2.Zero || hoverAmount > 0.001f || targetHover > 0.5f;
		}

		if (captureFrames > 0)
			captureFrames--;
		if (captureFrames == 0 && !(hovered && LiveUpdateWhenHovered))
		{
			if (viewport.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled)
				viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
		}
		else if (hovered && LiveUpdateWhenHovered && viewport.RenderTargetUpdateMode != SubViewport.UpdateMode.Always)
		{
			viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
		}
	}

	private void ApplyStaticUniforms()
	{
		if (material is null) return;
		float aspect = displaySize.Y > 1f ? displaySize.X / displaySize.Y : 0.7142857f;
		material.SetShaderParameter("aspect", aspect);
		material.SetShaderParameter("perspective", Perspective);
		material.SetShaderParameter("pad", Pad);
		material.SetShaderParameter("sheen_strength", SheenStrength);
		material.SetShaderParameter("shadow_strength", ShadowStrength);
	}
}

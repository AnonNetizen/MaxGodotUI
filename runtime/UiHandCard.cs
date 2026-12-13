using System;
using Godot;

namespace MaxGodotUI;

/// <summary>Presentation layers of one item created and owned by UiCardHand.</summary>
public partial class UiHandCard : Control
{
    public Control FaceLayer { get; }
    public UiCardTilt3D Tilt3D { get; }
    public UiCardFace Face { get; }
    public SurfaceMotion Motion { get; }
    private bool pointerHovered;
    private Vector2 localPointer;

    public long Id { get; }

    internal UiHandCard(long instId, UiCardFace face)
    {
        Id = instId;
        Name = $"HandCard_{instId}";
        Size = face.Size;
        PivotOffset = face.Size / 2;
        MouseFilter = MouseFilterEnum.Ignore;

        FaceLayer = new Control
        {
            Name = "FaceLayer",
            Size = face.Size,
            PivotOffset = face.Size / 2,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(FaceLayer);

        Tilt3D = new UiCardTilt3D
        {
            Name = "Tilt3D",
            ShadowStrength = 0.44f,
            SheenStrength = 0.32f,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        Tilt3D.Configure(face.Size, oversampleScale: 1.0f);
        FaceLayer.AddChild(Tilt3D);

        Face = face;
        Face.Name = "Face";
        Tilt3D.MountContent(Face);

        Motion = new SurfaceMotion
        {
            Visual = FaceLayer,
            IdleEnabled = true,
            Inertial = true,
            Resting = true,
            Stable = false,
            ReadingTop = 0.56f,
            IdleTiltDegrees = 0.75f,
            IdleBobAmplitude = 3.0f,
            IdleBreathScale = 0.008f,
            IdleSpeed = 2.0f,
            MaxHoverTiltDegrees = 1.8f,
            HoverScaleBoost = 0f,
            Phase = Math.Abs(instId % 23) * 0.43f,
        };
    }

    /// <summary>Mount a host-provided marker on the tilted face. It can be toggled without rebuilding the card.</summary>
    public void SetMarker(bool visible, Callable factory)
    {
        if (marker != null && (!IsInstanceValid(marker) || marker.GetParent() != Face)) marker = null;
        if (marker == null && !visible) return;
        if (marker == null)
        {
            marker = UiCallback.Invoke(factory, Size).As<Control>()
                ?? throw new InvalidOperationException("Expected a marker Control.");
            marker.MouseFilter = MouseFilterEnum.Ignore;
            Face.AddChild(marker);
        }
        marker.Visible = visible;
        Tilt3D.RequestCapture();
    }
    private Control? marker;

    public bool IsPointerHovered => pointerHovered;

    internal void SetPointerHover(bool hovered, Vector2 globalPointer)
    {
        pointerHovered = hovered;
        Vector2 sz = FaceLayer.Size;
        localPointer = hovered ? FaceLayer.GetGlobalTransform().AffineInverse() * globalPointer : sz * 0.5f;
        float dir = hovered && sz.X > 1f ? Math.Clamp((localPointer.X / sz.X - 0.5f) * 2f, -1f, 1f) : 0f;
        Motion.SetHover(hovered, hovered ? localPointer : sz * 0.5f, dir, true);
        Vector2 norm = hovered && sz.X > 1f && sz.Y > 1f
            ? new Vector2(Math.Clamp(localPointer.X / sz.X, 0f, 1f), Math.Clamp(localPointer.Y / sz.Y, 0f, 1f))
            : new Vector2(0.5f, 0.5f);
        Tilt3D.SetTiltTarget(hovered, norm, 16f, 14f);
    }

    internal void UpdatePointer(Vector2 globalPointer)
    {
        if (!pointerHovered) return;
        localPointer = FaceLayer.GetGlobalTransform().AffineInverse() * globalPointer;
    }

    public override void _Process(double delta)
    {
        Vector2 sz = FaceLayer.Size;
        Vector2 ptr = pointerHovered ? localPointer : sz * 0.5f;
        Vector2 norm = pointerHovered && sz.X > 1f && sz.Y > 1f
            ? new Vector2(Math.Clamp(localPointer.X / sz.X, 0f, 1f), Math.Clamp(localPointer.Y / sz.Y, 0f, 1f))
            : new Vector2(0.5f, 0.5f);
        if (GetParent() is not UiCardHand hand) return;
        Motion.Selected = hand.SelectedId == Id;
        bool full = hand.DetailTier == 2;
        Motion.Step(delta, ptr, norm, full, false);
        Tilt3D.TiltEnabled = full;
        Tilt3D.SetTiltTarget(full && pointerHovered, norm, 16f, 14f);
        if (Face.HasFoil) Face.SetFoilAngle(norm.X, full);
    }
}

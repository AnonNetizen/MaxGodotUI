using Godot;
using System;

namespace MaxGodotUI;

/// <summary>Pointer, idle floating, drag banking and squash-stretch response on a visual child. The layout and input owner never move.</summary>
[GlobalClass]
public partial class SurfaceMotion : RefCounted
{
    [Signal] public delegate void TransformedEventHandler();
    public Control? Visual { get; set; }
    public StyleBoxFlat? Shadow { get; set; }
    public bool Inertial { get; set; }
    public bool Stable { get; set; }
    public bool Resting { get; set; }
    public bool Selected { get; set; }
    public bool ShakeEnabled { get; set; }
    public bool IdleEnabled { get; set; }
    public bool IdleFloatUpwardOnly { get; set; }
    public bool Dragging { get; set; }
    public float IdleTiltDegrees { get; set; } = 1.5f;
    public float IdleBobAmplitude { get; set; } = 3.2f;
    public float IdleBreathScale { get; set; } = 0.008f;
    public float IdleSpeed { get; set; } = 2.15f;
    public float MaxHoverTiltDegrees { get; set; } = 3f;
    public float MaxDragBankDegrees { get; set; } = 10.5f;
    public float HoverScaleBoost { get; set; }
    public float ReadingTop { get; set; } = float.PositiveInfinity;
    public float Phase { get; set; }
    public Vector2 Offset { get; set; }
    public float Impact => Math.Max(0, 1 - impulseAge / .20f);
    public bool Triggered => impulseAge < .20f;
    public float CurrentTiltDegrees => currentTiltDegrees;

    private bool hovered;
    private float hoverAge, impulseAge = 1, juiceAge = 1, shakeAge = 1, juiceIntensity = 1;
    private float angle, velocity, time, pointerStillAge, hoverSpring, hoverVelocity, currentTiltDegrees;
    private Vector2 previousPointer;

    public void SetHover(bool value, Vector2 pointer, float direction, bool enabled)
    {
        if (hovered == value) return;
        hovered = value; hoverAge = 0; previousPointer = pointer; pointerStillAge = 0;
        if (enabled && value) hoverVelocity = Math.Max(hoverVelocity, 6.5f);
        if (Inertial && enabled) velocity = value ? direction * 54 : velocity * .5f;
    }

    public void Trigger() => JuiceUp(1f);

    public void JuiceUp(float intensity = 1f)
    {
        impulseAge = 0;
        juiceAge = 0;
        juiceIntensity = Math.Clamp(intensity, 0.4f, 1.8f);
    }

    public void Shake() => shakeAge = 0;

    public bool Step(double delta, Vector2 pointer, Vector2 normalized, bool enabled, bool frozen, float triggerSpeed = 1, bool force = false)
    {
        if (Visual == null || !IsInstanceValid(Visual)) return false;
        float dt = (float)Math.Min(Math.Max(delta, 0), 0.05);
        if (!frozen)
        {
            hoverAge += (float)delta;
            impulseAge += (float)delta * triggerSpeed;
            juiceAge += (float)delta * triggerSpeed;
            shakeAge += (float)delta;
        }
        bool hoverSpringActive = enabled && !Stable && (hoverVelocity != 0f || Math.Abs(hoverSpring - (hovered ? 1f : 0f)) > 0.001f);
        bool active = force || hovered || Selected || Dragging || hoverAge <= .26f || impulseAge <= .22f || juiceAge <= .28f ||
            shakeAge <= .20f || hoverSpringActive || enabled && (Inertial || IdleEnabled) ||
            Offset != Vector2.Zero || Math.Abs(Visual.Rotation) > .0001f || Visual.Position != Vector2.Zero || Visual.Scale != Vector2.One;
        if (!active || frozen && enabled) return false;

        if (!enabled)
        {
            hoverSpring = hoverVelocity = angle = velocity = currentTiltDegrees = 0;
            previousPointer = pointer; pointerStillAge = 0;
            Visual.Rotation = 0;
            Visual.Position = Vector2.Zero;
            Visual.Scale = Vector2.One;
            if (Shadow != null) { Shadow.ShadowSize = 7; Shadow.ShadowOffset = new(0, 4); }
            EmitSignal(SignalName.Transformed);
            return true;
        }

        if (Visual.Size != Vector2.Zero && Visual.PivotOffset == Vector2.Zero)
            Visual.PivotOffset = Visual.Size / 2f;

        if (!frozen && (Inertial || IdleEnabled)) time += dt;

        // Damped second-order spring for snappy Balatro hover lift overshoot.
        float targetHover = hovered && !Stable ? 1f : 0f;
        if (!frozen)
        {
            hoverVelocity += ((targetHover - hoverSpring) * 260f - hoverVelocity * 19f) * dt;
            hoverSpring = Math.Clamp(hoverSpring + hoverVelocity * dt, -0.05f, 1.18f);
            if (Math.Abs(targetHover - hoverSpring) < 0.001f && Math.Abs(hoverVelocity) < 0.01f)
            { hoverSpring = targetHover; hoverVelocity = 0; }
        }

        bool useSpringTilt = Inertial || Dragging;
        float tilt = (hovered || Selected) && !Stable ? Mathf.Clamp((normalized.X - .5f) * 6f, -MaxHoverTiltDegrees, MaxHoverTiltDegrees) : 0f;
        if (useSpringTilt) tilt = Sway(dt, pointer, normalized, !frozen);
        else if (IdleEnabled && !Stable && !hovered && !Selected)
            tilt += IdleTiltDegrees * MathF.Sin(time * IdleSpeed + Phase);

        if (IdleEnabled && !Stable && !useSpringTilt && !Dragging && hovered && pointerStillAge > .35f && normalized.Y >= ReadingTop)
            tilt = Mathf.Lerp(tilt, 0f, Math.Min(1f, dt * 16f));

        // Squash-and-stretch + damped twist impulse (clamp non-drag rotation to MaxHoverTiltDegrees).
        float sx = 1f, sy = 1f, juiceHopY = 0f, twistDeg = 0f;
        if (juiceAge < .26f)
        {
            float u = juiceAge / .26f;
            float env = 1f - u;
            float stretch = MathF.Sin(u * MathF.PI * 2f) * env * 0.12f * juiceIntensity;
            float pop = MathF.Sin(Math.Min(1f, u * 1.6f) * MathF.PI) * 0.06f * juiceIntensity;
            sx += stretch + pop;
            sy += -stretch * 0.72f + pop * 0.85f;
            juiceHopY = -7f * MathF.Sin(Math.Min(1f, u * 1.5f) * MathF.PI) * juiceIntensity;
            twistDeg = MathF.Sin(u * MathF.PI * 2.5f) * env * 2.4f * juiceIntensity;
        }
        else if (impulseAge < .20f)
        {
            float kick = MathF.Sin(impulseAge / .20f * MathF.PI);
            sx += .035f * kick; sy += .035f * kick;
            juiceHopY = -5f * kick;
        }

        float maxDeg = Dragging ? MaxDragBankDegrees : MaxHoverTiltDegrees;
        float finalTilt = Math.Clamp(tilt + twistDeg, -maxDeg, maxDeg);
        currentTiltDegrees = finalTilt;
        Visual.Rotation = useSpringTilt ? Mathf.DegToRad(finalTilt)
            : Mathf.Lerp(Visual.Rotation, Mathf.DegToRad(finalTilt), Math.Min(1f, dt * 22f));

        float hoverWeight = Math.Clamp(hoverSpring, 0f, 1f);
        float idleBob = IdleEnabled && !Stable && !Dragging
            ? (IdleFloatUpwardOnly
                ? -IdleBobAmplitude * 0.5f * (1f + MathF.Sin(time * (IdleSpeed * 0.85f) + Phase + 0.9f))
                : IdleBobAmplitude * MathF.Sin(time * (IdleSpeed * 0.85f) + Phase + 0.9f)) * (1f - hoverWeight * 0.85f)
            : 0f;
        float idleBreath = IdleEnabled && !Stable && !Dragging ? IdleBreathScale * MathF.Sin(time * (IdleSpeed * 0.65f) + Phase + 1.8f) * (1f - hoverWeight) : 0f;
        float hoverLift = !Stable ? -5.5f * hoverSpring : 0f;
        float recoil = ShakeEnabled && shakeAge < .18f ? MathF.Sin(shakeAge * 135f) * (1f - shakeAge / .18f) * 4f : 0f;

        Visual.Position = Offset + new Vector2(recoil, hoverLift + idleBob + juiceHopY);
        float hoverScale = !Stable ? HoverScaleBoost * hoverSpring : 0f;
        Visual.Scale = new Vector2(sx + idleBreath + hoverScale, sy + idleBreath + hoverScale);

        if (Shadow != null)
        {
            Shadow.ShadowSize = Dragging ? 18 : hovered ? 14 : 7;
            Shadow.ShadowOffset = Dragging
                ? new(-finalTilt * 0.9f, 12f)
                : new(finalTilt * -.6f, hovered ? 8f : 4f);
        }
        EmitSignal(SignalName.Transformed);
        return true;
    }

    private float Sway(float step, Vector2 pointer, Vector2 local, bool integrate)
    {
        if (integrate)
        {
            Vector2 travel = pointer - previousPointer; previousPointer = pointer;
            pointerStillAge = travel.LengthSquared() > 1 ? 0 : pointerStillAge + step;
            float maxVel = Dragging ? 220f : 75f;
            float velGain = Dragging ? 145f : 65f;
            if (hovered || Dragging)
                velocity = Mathf.Clamp(velocity + travel.X / Math.Max(1f, Visual!.Size.X) * velGain, -maxVel, maxVel);
        }
        bool reading = !Dragging && pointerStillAge > .35f && local.Y >= ReadingTop;
        float target = (hovered || Dragging) && !reading ? Mathf.Clamp((local.X - .5f) * 4.4f, -2.2f, 2.2f) : 0f;
        if (!Dragging && Resting && !reading)
        {
            if (IdleEnabled)
                target += IdleTiltDegrees * MathF.Sin(time * IdleSpeed + Phase) * (hovered ? 0.25f : 1f);
            else
                target += .38f * MathF.Sin(time * 2.3f + Phase);
        }
        float maxDeg = Dragging ? MaxDragBankDegrees : MaxHoverTiltDegrees;
        if (integrate)
        {
            for (float remaining = step; remaining > 0;)
            {
                float dt = Math.Min(remaining, 1f / 120);
                float stiffness = Dragging ? 165f : 190f;
                float damping = Dragging ? 13f : 15f;
                velocity += ((target - angle) * stiffness - velocity * damping) * dt;
                angle += velocity * dt;
                if (Math.Abs(angle) > maxDeg) { angle = Mathf.Clamp(angle, -maxDeg, maxDeg); velocity = 0; }
                remaining -= dt;
            }
        }
        return angle;
    }
}

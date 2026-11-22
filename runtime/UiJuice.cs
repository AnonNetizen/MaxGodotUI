using Godot;
using System;
using System.Collections.Generic;

namespace MaxGodotUI;

/// <summary>Drives synchronized Balatro-style idle floating and whole-card hover lift/tilt/scale across sibling controls without reparenting them.</summary>
[GlobalClass]
public partial class UiFloatRig : Node
{
    private sealed class TargetEntry
    {
        public required Control Node;
        public required bool PositionOnly;
        public Vector2 BasePosition;
        public Vector2 BaseCenter;
        public float BaseRotation;
        public Vector2 BaseScale;
        public Vector2 BasePivotOffset;
    }

    public Rect2 HoverBounds { get; set; }
    public Vector2 Pivot { get; set; }
    public float Phase { get; set; }
    public float IdleBob { get; set; } = 3.5f;
    public float IdleTiltDegrees { get; set; } = 1.25f;
    public float IdleSpeed { get; set; } = 2.0f;
    public float HoverLift { get; set; } = 9f;
    public float HoverScale { get; set; } = 1.032f;
    public float HoverTiltDegrees { get; set; } = 2.3f;
    public int Detail { get; private set; } = 2;
    public bool IsHovered => hovered;
    public Vector2 CurrentOffset => currentOffset;
    public float CurrentTiltDegrees => currentTiltDegrees;

    private readonly List<TargetEntry> targets = [];
    private bool hovered;
    private float hoverAmount, hoverVelocity, currentTiltDegrees;
    private Vector2 currentOffset;
    private Vector2 enterOffset;
    private double enterElapsed, enterDelay, enterDuration;
    private bool enterActive, dirtyReset = true;

    public void Configure(Rect2 hoverBounds, float phase = 0f, float idleBob = 3.5f, float idleTilt = 1.25f,
        float hoverLift = 9f, float hoverScale = 1.032f, float hoverTilt = 2.3f)
    {
        HoverBounds = hoverBounds;
        Pivot = hoverBounds.GetCenter();
        Phase = phase;
        IdleBob = idleBob;
        IdleTiltDegrees = idleTilt;
        HoverLift = hoverLift;
        HoverScale = hoverScale;
        HoverTiltDegrees = hoverTilt;
    }

    public void TriggerEntrance(Vector2 slideOffset, double delay = 0, double duration = 0.28, int detail = 2)
    {
        if (detail <= 0)
        {
            enterActive = false;
            return;
        }
        enterOffset = detail == 1 ? Vector2.Zero : slideOffset;
        enterDelay = detail == 1 ? Math.Min(delay, 0.06) : Math.Max(0.0, delay);
        enterDuration = detail == 1 ? 0.12 : Math.Max(0.08, duration);
        enterElapsed = 0;
        enterActive = true;
        ApplyEntranceOnly(detail == 2);
    }

    private void ApplyEntranceOnly(bool detailed)
    {
        float alpha = enterDelay > 0 ? 0f : 0.01f;
        float s = detailed ? 0.94f : 1f;
        foreach (var entry in targets)
        {
            var node = entry.Node;
            if (!IsInstanceValid(node)) continue;
            node.Modulate = new Color(node.Modulate.R, node.Modulate.G, node.Modulate.B, alpha);
            node.Position = entry.BasePosition + enterOffset;
            if (!entry.PositionOnly && detailed)
            {
                node.PivotOffset = Pivot - entry.BasePosition;
                node.Scale = entry.BaseScale * s;
            }
        }
    }

    public void AddTarget(Control? target, bool positionOnly = false)
    {
        if (target == null || !IsInstanceValid(target)) return;
        foreach (var existing in targets)
            if (existing.Node == target) return;
        bool posOnly = positionOnly || target is UiComicButton;
        targets.Add(new TargetEntry
        {
            Node = target,
            PositionOnly = posOnly,
            BasePosition = target.Position,
            BaseCenter = target.Position + target.Size / 2f,
            BaseRotation = target.Rotation,
            BaseScale = target.Scale,
            BasePivotOffset = target.PivotOffset
        });
        dirtyReset = true;
    }

    public void UpdateSurface(double clock, double delta, Vector2 localPointer, bool pointerValid, int detail, bool frozen)
    {
        Detail = Math.Clamp(detail, 0, 2);
        targets.RemoveAll(t => !IsInstanceValid(t.Node));
        if (targets.Count == 0) return;

        float enterScale = 1f;
        float enterAlpha = 1f;
        Vector2 enterShift = Vector2.Zero;
        if (enterActive)
        {
            if (Detail == 0)
            {
                enterActive = false;
                dirtyReset = true;
            }
            else if (!frozen)
            {
                enterElapsed += Math.Max(0.0, delta);
                float local = (float)Math.Clamp((enterElapsed - enterDelay) / Math.Max(0.05, enterDuration), 0.0, 1.0);
                if (local >= 1f)
                {
                    enterActive = false;
                }
                else
                {
                    enterAlpha = Detail == 1 ? UiTimeline.Ease(local) : Math.Clamp(local * 2.2f, 0f, 1f);
                    if (Detail == 2)
                    {
                        float back = UiJuice.BackOut(local);
                        enterShift = enterOffset * (1f - back);
                        enterScale = 0.94f + 0.06f * back;
                    }
                }
            }
        }

        if (Detail < 2)
        {
            hovered = false;
            hoverAmount = hoverVelocity = currentTiltDegrees = 0f;
            currentOffset = Vector2.Zero;
            if (dirtyReset || enterActive)
            {
                RestoreTargets(enterAlpha);
                dirtyReset = false;
            }
            return;
        }
        if (frozen && !enterActive) return;

        bool nextHover = pointerValid && HoverBounds.Size != Vector2.Zero && HoverBounds.HasPoint(localPointer);
        if (nextHover != hovered)
        {
            hovered = nextHover;
            if (hovered) hoverVelocity = Math.Max(hoverVelocity, 5.5f);
        }

        float dt = (float)Math.Clamp(delta, 0.0, 0.05);
        float target = hovered ? 1f : 0f;
        hoverVelocity += ((target - hoverAmount) * 240f - hoverVelocity * 18f) * dt;
        hoverAmount = Math.Clamp(hoverAmount + hoverVelocity * dt, -0.04f, 1.16f);
        if (Math.Abs(target - hoverAmount) < 0.001f && Math.Abs(hoverVelocity) < 0.01f)
        {
            hoverAmount = target;
            hoverVelocity = 0f;
        }

        float idleY = IdleBob * MathF.Sin((float)clock * IdleSpeed + Phase) * (1f - Math.Clamp(hoverAmount, 0f, 1f) * 0.7f);
        float idleRot = IdleTiltDegrees * MathF.Sin((float)clock * (IdleSpeed * 0.78f) + Phase + 1.1f) * (1f - Math.Clamp(hoverAmount, 0f, 1f) * 0.75f);
        float pointerNormX = HoverBounds.Size.X > 1f
            ? Math.Clamp((localPointer.X - HoverBounds.Position.X) / HoverBounds.Size.X - 0.5f, -0.5f, 0.5f) * 2f
            : 0f;
        float mouseRot = hovered ? pointerNormX * HoverTiltDegrees * Math.Clamp(hoverAmount, 0f, 1f) : 0f;

        currentOffset = new Vector2(0f, idleY - HoverLift * hoverAmount) + enterShift;
        currentTiltDegrees = idleRot + mouseRot;
        float scale = (1f + (HoverScale - 1f) * hoverAmount) * enterScale;
        float rotRad = Mathf.DegToRad(currentTiltDegrees);

        foreach (var entry in targets)
        {
            var node = entry.Node;
            if (Math.Abs(node.Modulate.A - enterAlpha) > 0.001f)
                node.Modulate = new Color(node.Modulate.R, node.Modulate.G, node.Modulate.B, enterAlpha);
            if (entry.PositionOnly)
            {
                Vector2 rel = entry.BaseCenter - Pivot;
                Vector2 moved = Pivot + currentOffset + rel.Rotated(rotRad) * scale;
                node.Position = moved - node.Size / 2f;
            }
            else
            {
                node.PivotOffset = Pivot - entry.BasePosition;
                node.Position = entry.BasePosition + currentOffset;
                node.Scale = entry.BaseScale * scale;
                node.Rotation = entry.BaseRotation + rotRad;
            }
        }
        dirtyReset = true;
    }

    public void Reset()
    {
        hovered = false;
        hoverAmount = hoverVelocity = currentTiltDegrees = 0f;
        currentOffset = Vector2.Zero;
        enterActive = false;
        RestoreTargets(1f);
        dirtyReset = false;
    }

    private void RestoreTargets(float alpha = 1f)
    {
        foreach (var entry in targets)
        {
            if (!IsInstanceValid(entry.Node)) continue;
            entry.Node.Position = entry.BasePosition;
            if (Math.Abs(entry.Node.Modulate.A - alpha) > 0.001f)
                entry.Node.Modulate = new Color(entry.Node.Modulate.R, entry.Node.Modulate.G, entry.Node.Modulate.B, alpha);
            if (!entry.PositionOnly)
            {
                entry.Node.Rotation = entry.BaseRotation;
                entry.Node.Scale = entry.BaseScale;
                entry.Node.PivotOffset = entry.BasePivotOffset;
            }
        }
    }

    public override void _ExitTree()
    {
        targets.Clear();
    }
}

/// <summary>Generic Balatro-style squash-stretch punch, counter roll and comic stamp impact helpers built on UiTimeline.</summary>
public static class UiJuice
{
    public static float BackOut(float t)
    {
        float p = Math.Clamp(t, 0f, 1f) - 1f;
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return Math.Max(0f, 1f + c3 * p * p * p + c1 * p * p);
    }

    public static void Punch(UiTimeline timeline, Control? target, int channel = 0, float scaleBoost = 0.22f,
        float twistDegrees = 5f, double duration = 0.22, bool detailed = true, Color? flashColor = null)
    {
        if (timeline == null || target == null || !GodotObject.IsInstanceValid(target) || !target.IsInsideTree()) return;
        if (!detailed)
        {
            if (flashColor is Color fallback) timeline.Pulse(target, fallback, channel);
            return;
        }
        Vector2 originPivot = target.PivotOffset;
        if (target.Size != Vector2.Zero) target.PivotOffset = target.Size / 2f;
        float boost = Math.Clamp(scaleBoost, 0.04f, 0.55f);
        float twist = Math.Clamp(twistDegrees, -15f, 15f);
        timeline.Animate(target, Math.Max(0.05, duration), Callable.From<float>(p =>
        {
            if (!GodotObject.IsInstanceValid(target)) return;
            float env = 1f - p;
            float pop = MathF.Sin(Math.Min(1f, p * 1.4f) * MathF.PI) * boost;
            float squash = MathF.Sin(p * MathF.PI * 2f) * env * boost * 0.42f;
            target.Scale = new Vector2(1f + pop + squash, 1f + pop - squash * 0.72f);
            target.RotationDegrees = MathF.Sin(p * MathF.PI * 2.5f) * env * twist;
            if (flashColor is Color flash)
                target.SelfModulate = flash.Lerp(Colors.White, UiTimeline.Ease(p));
        }), channel, Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(target)) return;
            target.Scale = Vector2.One;
            target.RotationDegrees = 0f;
            target.SelfModulate = Colors.White;
            target.PivotOffset = originPivot;
        }));
    }

    public static void RollInt(UiTimeline timeline, Label? label, int channel, int from, int to,
        Func<int, string> format, Color flashColor, Color baseColor, double duration = 0.22,
        bool detailed = true, bool immediate = false)
    {
        if (label == null || !GodotObject.IsInstanceValid(label)) return;
        if (immediate || timeline == null || from == to || !label.IsInsideTree())
        {
            label.Text = format(to);
            label.Scale = Vector2.One;
            label.Modulate = baseColor;
            return;
        }
        Vector2 originPivot = label.PivotOffset;
        if (label.Size != Vector2.Zero) label.PivotOffset = label.Size / 2f;
        timeline.Animate(label, Math.Max(0.05, duration), Callable.From<float>(p =>
        {
            if (!GodotObject.IsInstanceValid(label)) return;
            float eased = UiTimeline.Ease(p);
            int value = (int)Math.Round(Mathf.Lerp(from, to, eased));
            label.Text = format(value);
            label.Modulate = flashColor.Lerp(baseColor, eased);
            if (detailed)
            {
                float s = 1f + MathF.Sin(p * MathF.PI) * 0.24f * (1f - p * 0.35f);
                label.Scale = new Vector2(s, s);
            }
        }), channel, Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(label)) return;
            label.Text = format(to);
            label.Scale = Vector2.One;
            label.Modulate = baseColor;
            label.PivotOffset = originPivot;
        }));
    }

    public static void SlamStamp(UiTimeline timeline, Control? target, int channel = 0,
        float finalRotationDegrees = -12f, double duration = 0.26, bool detailed = true)
    {
        if (target == null || !GodotObject.IsInstanceValid(target)) return;
        if (target.Size != Vector2.Zero) target.PivotOffset = target.Size / 2f;
        if (!detailed || timeline == null || !target.IsInsideTree())
        {
            target.Scale = Vector2.One;
            target.RotationDegrees = finalRotationDegrees;
            target.Modulate = Colors.White;
            return;
        }
        timeline.Animate(target, Math.Max(0.08, duration), Callable.From<float>(p =>
        {
            if (!GodotObject.IsInstanceValid(target)) return;
            if (p < 0.45f)
            {
                float t = UiTimeline.Ease(p / 0.45f);
                float sx = Mathf.Lerp(1.95f, 1.10f, t);
                float sy = Mathf.Lerp(1.95f, 0.88f, t);
                target.Scale = new Vector2(sx, sy);
                target.RotationDegrees = Mathf.Lerp(finalRotationDegrees - 18f, finalRotationDegrees + 3f, t);
                target.Modulate = new Color(1f, 1f, 1f, Math.Clamp(t * 1.4f, 0f, 1f));
            }
            else
            {
                float u = (p - 0.45f) / 0.55f;
                float bounce = UiTimeline.Ease(u);
                float sx = Mathf.Lerp(1.10f, 1f, bounce);
                float sy = Mathf.Lerp(0.88f, 1f, bounce);
                target.Scale = new Vector2(sx, sy);
                target.RotationDegrees = Mathf.Lerp(finalRotationDegrees + 3f, finalRotationDegrees, bounce);
                target.Modulate = Colors.White;
            }
        }), channel, Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(target)) return;
            target.Scale = Vector2.One;
            target.RotationDegrees = finalRotationDegrees;
            target.Modulate = Colors.White;
        }));
    }

    public static void EnterElastic(UiTimeline timeline, Control? target, Vector2 slideOffset,
        double delay = 0, int channel = 0, double duration = 0.28, bool detailed = true, bool immediate = false)
    {
        if (target == null || !GodotObject.IsInstanceValid(target)) return;
        Vector2 basePos = target.Position;
        if (immediate || timeline == null || !target.IsInsideTree())
        {
            target.Position = basePos;
            target.Scale = Vector2.One;
            target.Modulate = Colors.White;
            return;
        }
        if (!detailed)
        {
            timeline.Enter(target, delay, channel);
            return;
        }
        if (target.Size != Vector2.Zero) target.PivotOffset = target.Size / 2f;
        double total = Math.Max(0.08, duration) + Math.Max(0.0, delay);
        timeline.Animate(target, total, Callable.From<float>(p =>
        {
            if (!GodotObject.IsInstanceValid(target)) return;
            float elapsed = (float)(p * total);
            float local = Math.Clamp((elapsed - (float)delay) / (float)Math.Max(0.08, duration), 0f, 1f);
            float back = BackOut(local);
            float alpha = Math.Clamp(local * 2.2f, 0f, 1f);
            target.Modulate = new Color(1f, 1f, 1f, alpha);
            target.Position = basePos + slideOffset * (1f - back);
            float s = 0.94f + 0.06f * back;
            target.Scale = new Vector2(s, s);
        }), channel, Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(target)) return;
            target.Position = basePos;
            target.Scale = Vector2.One;
            target.Modulate = Colors.White;
        }));
    }
}

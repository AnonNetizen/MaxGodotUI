using Godot;
using System;
using System.Collections.Generic;

namespace MaxGodotUI;

/// <summary>Generic arc-fan interactive 2D hand dock supporting arc layout, hover lift, click selection, and drag aiming.</summary>
[GlobalClass]
public partial class UiHandFan : Control
{
    private sealed class CardSlot
    {
        public required int Index;
        public required Control Holder;
        public required Control Visual;
        public required Button HitButton;
        public required Vector2 BasePosition;
        public required float BaseAngle;
        public bool Hovered;
        public float HoverLerp;
    }

    [Export] public string SlotNamePrefix { get; set; } = "HandSlot";
    [Export] public float CardSpacing { get; set; } = 16f;
    [Export] public float FanArcDrop { get; set; } = 18f;
    [Export] public float FanMaxDegrees { get; set; } = 6f;
    [Export] public float HoverLift { get; set; } = 28f;
    [Export] public float SelectedLift { get; set; } = 32f;
    [Export] public float DragThreshold { get; set; } = 12f;

    public HighlightStyle? SelectionHighlightStyle { get; set; }
    public Color AimArrowColor { get; set; } = new("00E6FF");
    public int SelectedIndex { get; private set; } = -1;
    public int DraggingIndex { get; private set; } = -1;
    public int Detail { get; private set; } = 2;

    public event Action<int?>? CardHovered;
    public event Action<int?>? CardSelected;
    public event Action<int, Vector2>? CardDragMoved;
    public event Action<int, Vector2>? CardDragDropped;
    public event Action<int>? CardDragCancelled;

    private readonly List<CardSlot> slots = [];
    private UiHighlight? selectionHighlight;
    private UiArrow? dragArrow;
    private Control? dragOverlayLayer;
    private int pressedIndex = -1;
    private Vector2 pressStartPos;
    private bool suppressNextPress;
    private double clock;
    private double dealElapsed;
    private bool dealActive;
    private Vector2 cardSize = new(198, 277);

    public UiHandFan()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        EnsureDecorators();
    }

    private void EnsureDecorators()
    {
        if (selectionHighlight == null || !IsInstanceValid(selectionHighlight))
        {
            selectionHighlight = new UiHighlight { Name = "SelectionHighlight", Radius = 8f, ZIndex = 60 };
            AddChild(selectionHighlight);
        }
        if (dragArrow == null || !IsInstanceValid(dragArrow))
        {
            dragArrow = new UiArrow { Name = "DragAimArrow", Path = UiArrowPath.Curved, TopLevel = true, ZIndex = 120 };
            AddChild(dragArrow);
        }
        if (dragOverlayLayer != null && IsInstanceValid(dragOverlayLayer) && IsInstanceValid(dragArrow))
        {
            dragArrow.Size = dragOverlayLayer.Size;
        }
    }

    public void AttachDragOverlay(Control? layer)
    {
        dragOverlayLayer = layer;
        if (dragArrow != null && IsInstanceValid(dragArrow) && layer != null && IsInstanceValid(layer))
        {
            dragArrow.Size = layer.Size;
        }
    }

    public void SetCards(IReadOnlyList<Control> visuals, Vector2 slotSize, int detail, bool playEntrance = true)
    {
        Detail = Math.Clamp(detail, 0, 2);
        cardSize = slotSize;
        SelectedIndex = -1;
        DraggingIndex = -1;
        pressedIndex = -1;
        suppressNextPress = false;

        foreach (var s in slots)
        {
            if (IsInstanceValid(s.Holder))
            {
                RemoveChild(s.Holder);
                s.Holder.QueueFree();
            }
        }
        slots.Clear();
        EnsureDecorators();
        selectionHighlight!.SetStyle(null, 0);
        dragArrow!.Visible = false;

        int n = visuals.Count;
        if (n == 0) return;

        float totalW = n * slotSize.X + Math.Max(0, n - 1) * CardSpacing;
        if (totalW > Size.X - 16f && n > 1)
        {
            float maxStep = (Size.X - 16f - slotSize.X) / (n - 1);
            totalW = slotSize.X + maxStep * (n - 1);
        }
        float stepX = n > 1 ? (totalW - slotSize.X) / (n - 1) : 0f;
        float startX = (Size.X - totalW) * 0.5f;
        float baseY = Math.Max(18f, Size.Y - slotSize.Y - 12f);

        for (int i = 0; i < n; i++)
        {
            float t = n <= 1 ? 0f : (i / (float)(n - 1)) * 2f - 1f;
            float archY = t * t * FanArcDrop;
            float angleDeg = t * FanMaxDegrees;
            Vector2 pos = new(startX + i * stepX, baseY + archY);

            var holder = new Control
            {
                Name = $"{SlotNamePrefix}Holder_{i}",
                Position = pos,
                Size = slotSize,
                PivotOffset = slotSize * 0.5f,
                RotationDegrees = angleDeg,
                MouseFilter = MouseFilterEnum.Ignore
            };
            AddChild(holder);

            var visual = visuals[i];
            visual.MouseFilter = MouseFilterEnum.Ignore;
            holder.AddChild(visual);

            var btn = CreateInvisibleHitButton($"{SlotNamePrefix}_{i}", slotSize);
            holder.AddChild(btn);

            int capIdx = i;
            var slot = new CardSlot
            {
                Index = i,
                Holder = holder,
                Visual = visual,
                HitButton = btn,
                BasePosition = pos,
                BaseAngle = angleDeg
            };
            slots.Add(slot);

            btn.MouseEntered += () => OnSlotMouseEntered(capIdx);
            btn.MouseExited += () => OnSlotMouseExited(capIdx);
            btn.Pressed += () => OnSlotPressed(capIdx);
            btn.GuiInput += ev => OnSlotGuiInput(capIdx, ev);
        }

        if (selectionHighlight != null && IsInstanceValid(selectionHighlight))
            MoveChild(selectionHighlight, GetChildCount() - 1);

        dealActive = playEntrance && Detail > 0;
        dealElapsed = 0;
        UpdateLayoutImmediate(0);
    }

    public void SetSelectedIndex(int index)
    {
        if (index < -1 || index >= slots.Count) index = -1;
        if (SelectedIndex == index) return;
        SelectedIndex = index;
        if (selectionHighlight != null && IsInstanceValid(selectionHighlight))
        {
            if (index >= 0 && index < slots.Count)
            {
                selectionHighlight.Source = slots[index].Holder;
                selectionHighlight.SetStyle(SelectionHighlightStyle ?? DefaultSelectionStyle(), Detail == 0 ? 0 : 0.12);
            }
            else
            {
                selectionHighlight.SetStyle(null, Detail == 0 ? 0 : 0.10);
            }
        }
        CardSelected?.Invoke(SelectedIndex >= 0 ? SelectedIndex : null);
    }

    public void SetDetail(int detail)
    {
        Detail = Math.Clamp(detail, 0, 2);
        selectionHighlight?.SetDetail(Detail);
        dragArrow?.SetDetail(Detail);
    }

    public override void _Process(double delta)
    {
        clock += delta;
        if (dealActive)
        {
            dealElapsed += delta;
            if (dealElapsed >= 0.45) dealActive = false;
        }
        UpdateLayoutImmediate(delta);
        if (selectionHighlight != null && IsInstanceValid(selectionHighlight))
            selectionHighlight.UpdateSurface(clock, delta);
        if (dragArrow != null && IsInstanceValid(dragArrow) && DraggingIndex >= 0 && DraggingIndex < slots.Count)
        {
            Vector2 canvasMouse = CanvasPointer();
            dragArrow.Size = dragOverlayLayer != null && IsInstanceValid(dragOverlayLayer)
                ? dragOverlayLayer.Size
                : new Vector2(1920, 1080);
            dragArrow.PointFrom(slots[DraggingIndex].Holder, cardSize * 0.5f, canvasMouse, AimArrowColor);
            dragArrow.UpdateSurface(clock);
        }
    }

    private void UpdateLayoutImmediate(double delta)
    {
        float dt = (float)delta;
        float k = dt > 0f ? 1f - MathF.Exp(-18f * dt) : 1f;
        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];
            if (!IsInstanceValid(s.Holder)) continue;
            bool isSel = SelectedIndex == i;
            bool isDrag = DraggingIndex == i;
            float targetHover = s.Hovered || isSel || isDrag ? 1f : 0f;
            s.HoverLerp = dt > 0f ? Mathf.Lerp(s.HoverLerp, targetHover, k) : targetHover;

            float entranceY = 0f;
            float entranceAlpha = 1f;
            if (dealActive)
            {
                float localT = Mathf.Clamp((float)((dealElapsed - i * 0.045) / 0.24), 0f, 1f);
                float ease = 1f - MathF.Pow(1f - localT, 3f);
                entranceY = (1f - ease) * 90f;
                entranceAlpha = localT;
            }

            float lift = isSel || isDrag ? SelectedLift : HoverLift * s.HoverLerp;
            Vector2 desiredPos = s.BasePosition + new Vector2(0f, -lift + entranceY);
            float desiredRot = Mathf.Lerp(s.BaseAngle, 0f, s.HoverLerp);
            float desiredScale = isDrag ? 1.07f : 1f + 0.055f * s.HoverLerp;

            s.Holder.Position = dt > 0f ? s.Holder.Position.Lerp(desiredPos, k) : desiredPos;
            s.Holder.RotationDegrees = dt > 0f ? Mathf.Lerp(s.Holder.RotationDegrees, desiredRot, k) : desiredRot;
            s.Holder.Scale = dt > 0f ? s.Holder.Scale.Lerp(Vector2.One * desiredScale, k) : Vector2.One * desiredScale;
            s.Holder.ZIndex = isDrag ? 90 : isSel ? 50 : s.Hovered ? 40 : 10 + i;
            s.Holder.Modulate = new Color(1f, 1f, 1f, entranceAlpha);
        }
    }

    private void OnSlotMouseEntered(int idx)
    {
        if (idx < 0 || idx >= slots.Count) return;
        slots[idx].Hovered = true;
        CardHovered?.Invoke(idx);
    }

    private void OnSlotMouseExited(int idx)
    {
        if (idx < 0 || idx >= slots.Count) return;
        slots[idx].Hovered = false;
        CardHovered?.Invoke(null);
    }

    private void OnSlotPressed(int idx)
    {
        if (suppressNextPress)
        {
            suppressNextPress = false;
            return;
        }
        SetSelectedIndex(SelectedIndex == idx ? -1 : idx);
    }

    private void OnSlotGuiInput(int idx, InputEvent ev)
    {
        if (idx < 0 || idx >= slots.Count) return;
        if (ev is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Right && mb.Pressed)
            {
                CancelDrag();
                SetSelectedIndex(-1);
                return;
            }
            if (mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.Pressed)
                {
                    pressedIndex = idx;
                    pressStartPos = CanvasPointer();
                    suppressNextPress = false;
                }
                else
                {
                    if (DraggingIndex == idx)
                    {
                        Vector2 dropPos = CanvasPointer();
                        int dropped = DraggingIndex;
                        DraggingIndex = -1;
                        pressedIndex = -1;
                        if (dragArrow != null && IsInstanceValid(dragArrow)) dragArrow.Visible = false;
                        suppressNextPress = true;
                        CardDragDropped?.Invoke(dropped, dropPos);
                    }
                    else
                    {
                        pressedIndex = -1;
                    }
                }
            }
        }
        else if (ev is InputEventMouseMotion && pressedIndex == idx)
        {
            Vector2 cur = CanvasPointer();
            if (DraggingIndex < 0 && cur.DistanceTo(pressStartPos) >= DragThreshold)
            {
                DraggingIndex = idx;
                SetSelectedIndex(idx);
                suppressNextPress = true;
            }
            if (DraggingIndex == idx)
                CardDragMoved?.Invoke(idx, cur);
        }
    }

    private void CancelDrag()
    {
        if (DraggingIndex < 0) return;
        int prev = DraggingIndex;
        DraggingIndex = -1;
        pressedIndex = -1;
        if (dragArrow != null && IsInstanceValid(dragArrow)) dragArrow.Visible = false;
        CardDragCancelled?.Invoke(prev);
    }

    private Vector2 CanvasPointer()
    {
        var vp = GetViewport();
        if (vp == null) return Vector2.Zero;
        return vp.GetCanvasTransform().AffineInverse() * vp.GetMousePosition();
    }

    private static Button CreateInvisibleHitButton(string name, Vector2 size)
    {
        var empty = new StyleBoxEmpty();
        var btn = new Button
        {
            Name = name,
            Position = Vector2.Zero,
            Size = size,
            Flat = true,
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        btn.AddThemeStyleboxOverride("normal", empty);
        btn.AddThemeStyleboxOverride("hover", empty);
        btn.AddThemeStyleboxOverride("pressed", empty);
        btn.AddThemeStyleboxOverride("focus", empty);
        btn.AddThemeStyleboxOverride("disabled", empty);
        return btn;
    }

    private static HighlightStyle DefaultSelectionStyle() => new()
    {
        Ink = new Color("00E6FF"),
        LineWidth = 3.5f,
        GlowWidth = 10f,
        GlowOpacity = 0.45f,
        CornerLength = 14f,
        BreathAmount = 0.22f,
        BreathPeriod = 1.6f,
        CoreBoost = 0.35f,
        FlowSpeed = 1.2f
    };
}

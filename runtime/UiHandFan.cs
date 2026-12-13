using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MaxGodotUI;

public sealed record UiHandArrivalPose(Vector2 Center, Vector2 Size, float Angle);

public sealed record UiHandDiscardSpec(long Id, Vector2 Destination, string Tag, Color Accent);

/// <summary>Generic arc-fan hand dock supporting incremental synchronization, draw/discard curves, hover inspection, selection, and native drag/aiming.</summary>
[GlobalClass]
public partial class UiHandFan : Control
{
    private readonly record struct SlotPose(Vector2 Center, float Angle, Vector2 CardSize)
    {
        public bool Contains(Vector2 point) => new Rect2(-CardSize / 2, CardSize)
            .HasPoint((point - Center).Rotated(-Angle));
    }

    private sealed class SpringPose
    {
        public Vector2 Center, CenterVel, Scale, ScaleVel, TargetCenter, TargetScale;
        public float Angle, AngleVel, TargetAngle;
        public bool IsHoveredTarget;
    }

    private readonly Dictionary<long, Control> items = [];
    private readonly Dictionary<long, Tween> movements = [];
    private readonly Dictionary<long, SpringPose> springs = [];
    private readonly Dictionary<long, Control> drawBacks = [];
    private readonly HashSet<long> departing = [];
    private readonly HashSet<long> drawingIds = [];
    private readonly Dictionary<long, SlotPose> slots = [];
    private readonly Control discardMotionHost = new() { Name = "DiscardMotionHost", MouseFilter = MouseFilterEnum.Ignore };
    private UiHighlight? selectionHighlight;
    private UiTimeline? internalTimeline;
    private double internalClock;
    private long[] order = [];
    private long[] fanOrder = [];
    private long? hovered, selected, highlightedId, pressed, dragging;
    private Vector2 pointer, lastHoverSwitch;
    private bool initialized, interactive, draggable, inspectable, suppressHover, hasPointer;
    private bool targetedDrag;
    private double transitionRemaining;
    private int drawEpoch, discardEpoch;

    public IReadOnlyDictionary<long, Control> Items => items;
    public IReadOnlyList<long> Order => order;
    public bool IsDeparting(long id) => departing.Contains(id);
    public long? HoveredId => hovered;
    public long? SelectedId => selected;
    public long? DraggingId => dragging;
    public Control? DragPreview { get; private set; }
    public UiArrow AimArrow { get; } = new() { ZIndex = 80 };
    public Vector2 PointerPosition => pointer;
    public bool IsAimLegal { get; protected set; }
    public bool IsTransitioning => transitionRemaining > 0;

    public Vector2 CanvasSize { get; set; } = new(1920, 1080);
    public Vector2 CardSize { get; set; } = new(220, 310);
    public float HandLeft { get; set; } = 286f;
    public float HandRight { get; set; } = 1634f;
    public float HandCenter { get; set; } = 960f;
    public float HandBaseY { get; set; } = 1013f;
    public float MaxSpacing { get; set; } = 204f;
    public float HorizontalPadding { get; set; } = 220f;
    public float EdgeMargin { get; set; } = 110f;
    public float ExpandedEdgeMargin { get; set; } = 190f;
    public float ArcDrop { get; set; } = 16f;
    public float MaxFanDegrees { get; set; } = 7f;
    public float FanSpreadDivisor { get; set; } = 6f;
    public float ExpandedY { get; set; } = 810f;
    public float HoverLiftY { get; set; } = 28f;
    public float HoverScale { get; set; } = 1.08f;
    public float BaseScale { get; set; } = 1f;
    public float SelectedLiftY { get; set; } = 22f;
    public float SelectedScale { get; set; } = 1f;
    public float NeighborShiftX { get; set; } = 28f;
    public bool ContinuousSpringLayout { get; set; }
    public bool TaperedNeighborShift { get; set; }
    public float SpringFrequency { get; set; } = 15.0f;
    public float HoverSpringFrequency { get; set; } = 18.5f;
    public bool MoveAimingCardToCenter { get; set; } = true;
    public Vector2 DefaultDrawOrigin { get; set; } = new(1788, 860);
    public Vector2 AimCenter { get; set; } = new(960, 936);
    public Color AimLegalColor { get; set; } = new("00E6FF");
    public Color AimBlockedColor { get; set; } = new("A45B62");
    public Vector2 DragPreviewScale { get; set; } = new(0.65f, 0.65f);
    public Vector2 DragPreviewOffset { get; set; } = Vector2.Zero;
    public HighlightStyle? SelectionHighlightStyle { get; set; }

    public UiTimeline? Timeline { get; set; }
    public int TimelineChannel { get; set; } = 1;
    public Func<int>? GetDetail { get; set; }
    public Func<double>? GetClock { get; set; }
    public Func<double, double> Duration { get; set; } = value => value;

    public Func<Control, Control>? GetVisualSurface { get; set; }
    public Func<Control, Control>? GetFrontLayer { get; set; }
    public Func<Control, Control>? CreateCardBack { get; set; }
    public Func<Control, Control?>? CreateDragPreview { get; set; }
    public Action<Control, bool>? OnCardExpandedChanged { get; set; }
    public Action<Control, bool>? OnCardPointerHoverChanged { get; set; }
    public Action<Control, Vector2>? OnCardPointerMoved { get; set; }
    public Action<Control, bool>? OnCardDraggableChanged { get; set; }
    public Action<Control>? OnCardPlayedJuice { get; set; }
    public Action<Control, Action>? BindVisualTransformChanged { get; set; }
    public Action<Control, Vector2>? OnDragPreviewMoved { get; set; }
    public Action<Control, bool>? OnDragPreviewActiveChanged { get; set; }

    public Action<long?>? HoverChanged { get; set; }
    public Func<long, bool>? RetainHover { get; set; }
    public Func<Vector2, bool>? PointerInExplanation { get; set; }
    public Action<long>? CardClicked { get; set; }
    public Action<long>? DragStarted { get; set; }
    public Action? DragCancelled { get; set; }
    public Action<Vector2, int>? OnDrawLaunch { get; set; }
    public Func<long, bool>? RequiresTarget { get; set; }
    public Func<long, bool>? PointerHasLegalTarget { get; set; }

    protected internal int DetailTier => Math.Clamp(GetDetail?.Invoke() ?? 2, 0, 2);
    private bool IsAiming(long id) => selected == id && RequiresTarget?.Invoke(id) == true;
    private Control SurfaceOf(Control card) => GetVisualSurface?.Invoke(card) ?? card;
    private Control FrontOf(Control card) => GetFrontLayer?.Invoke(card) ?? SurfaceOf(card);

    protected UiTimeline ResolveTimeline()
    {
        if (Timeline != null && IsInstanceValid(Timeline))
            return Timeline;
        if (internalTimeline == null || !IsInstanceValid(internalTimeline))
        {
            internalTimeline = new UiTimeline { Name = "InternalHandTimeline" };
            AddChild(internalTimeline);
        }
        return internalTimeline;
    }

    protected double ResolveClock() => GetClock?.Invoke() ?? internalClock;

    public UiHandFan()
    {
        Name = "Hand";
        Size = new Vector2(1920, 1080);
        ZIndex = 20;
        ProcessMode = ProcessModeEnum.Pausable;
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddChild(discardMotionHost);
        AddChild(AimArrow);
        AimArrow.Size = Size;
        MouseExited += () =>
        {
            if (dragging == null && pressed == null && !(hovered is long id &&
                (RetainHover?.Invoke(id) == true || VisibleContains(items[id], pointer))))
                SetHovered(null);
        };
    }

    public override void _Process(double delta)
    {
        internalClock += Math.Max(0, delta);
        if (Timeline == null && internalTimeline != null && IsInstanceValid(internalTimeline))
            internalTimeline.Advance(TimelineChannel, delta);

        transitionRemaining = Math.Max(0, transitionRemaining - delta);
        if (ContinuousSpringLayout)
            StepSprings(delta);
        if (hovered is long id && RetainHover?.Invoke(id) != true &&
            items.TryGetValue(id, out var hoveredCard) &&
            !VisibleContains(hoveredCard, pointer) && CardAt(pointer) == null)
        {
            SetHovered(null);
        }
        UpdateAim();
        UpdateSelectionHighlight(delta);
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventMouse mouse) return;
        hasPointer = true;
        pointer = GetGlobalTransformWithCanvas().AffineInverse() * mouse.Position;
        Vector2 canvasPointer = GetGlobalTransform() * pointer;
        if (OnCardPointerMoved != null)
        {
            foreach (var card in items.Values) OnCardPointerMoved(card, canvasPointer);
            if (DragPreview != null && IsInstanceValid(DragPreview))
                OnDragPreviewMoved?.Invoke(DragPreview, canvasPointer);
        }
        UpdateAim();
    }

    private void UpdateSelectionHighlight(double delta)
    {
        if (SelectionHighlightStyle == null)
        {
            if (selectionHighlight != null && IsInstanceValid(selectionHighlight))
                selectionHighlight.SetStyle(null, 0);
            highlightedId = null;
            return;
        }
        if (selectionHighlight == null || !IsInstanceValid(selectionHighlight))
        {
            selectionHighlight = new UiHighlight { Name = "SelectionHighlight", Radius = 8f, ZIndex = 45 };
            AddChild(selectionHighlight);
        }
        selectionHighlight.SetDetail(DetailTier);
        if (selected is long id && !departing.Contains(id) && items.TryGetValue(id, out var card) && IsInstanceValid(card) && card.Visible)
        {
            if (highlightedId != id)
            {
                highlightedId = id;
                selectionHighlight.Source = card;
                selectionHighlight.SetStyle(SelectionHighlightStyle, DetailTier == 0 ? 0 : 0.12);
            }
            selectionHighlight.UpdateSurface(ResolveClock(), delta);
        }
        else if (highlightedId != null)
        {
            highlightedId = null;
            selectionHighlight.SetStyle(null, DetailTier == 0 ? 0 : 0.10);
        }
        else
        {
            selectionHighlight.UpdateSurface(ResolveClock(), delta);
        }
    }

    protected virtual void UpdateAimVisual(Control card, Vector2 tip, bool legal)
    {
        IsAimLegal = legal;
        AimArrow.Size = CanvasSize;
        AimArrow.SetDetail(DetailTier);
        AimArrow.UpdateSurface(ResolveClock());
        AimArrow.PointFrom(SurfaceOf(card), new Vector2(card.Size.X / 2, 0), tip,
            legal ? AimLegalColor : AimBlockedColor);
    }

    protected virtual void HideAimVisual()
    {
        IsAimLegal = false;
        AimArrow.Hide();
    }

    private void UpdateAim()
    {
        if (!hasPointer || !interactive || !draggable || selected is not long id ||
            RequiresTarget?.Invoke(id) != true || !items.TryGetValue(id, out var card))
        {
            HideAimVisual();
            return;
        }
        UpdateAimVisual(card, pointer, PointerHasLegalTarget?.Invoke(id) == true);
    }

    public void Synchronize(IEnumerable<long> ids, Func<long, Control> create, Action<Control> refresh,
        bool animateInitial = false, IReadOnlyDictionary<long, Vector2>? enteringOrigins = null)
    {
        long[] next = ids.ToArray();
        bool changed = !next.SequenceEqual(order);
        foreach (long id in items.Keys.Except(next).ToArray())
        {
            StopMovement(id);
            springs.Remove(id);
            drawingIds.Remove(id);
            var card = items[id];
            RemoveChild(card);
            card.QueueFree();
            items.Remove(id);
            departing.Remove(id);
        }
        var entering = new HashSet<long>();
        foreach (long id in next)
        {
            if (!items.TryGetValue(id, out var card))
            {
                card = create(id);
                items.Add(id, card);
                AddChild(card);
                entering.Add(id);
                BindVisualTransformChanged?.Invoke(card, () => { if (selected == id) UpdateAim(); });
            }
            refresh(card);
            card.MouseFilter = MouseFilterEnum.Ignore;
        }
        order = next;
        if (hovered is long focus && !items.ContainsKey(focus)) hovered = null;
        if (selected is long chosen && !items.ContainsKey(chosen)) selected = null;
        BuildSlots();

        bool animateEntering = (initialized || animateInitial) && changed;
        int detail = DetailTier;
        var timeline = ResolveTimeline();
        if (animateEntering && entering.Count > 0 && detail > 0)
        {
            drawEpoch++;
            int epoch = drawEpoch;
            timeline.CancelTarget(this);
            drawingIds.Clear();
            foreach (long eid in entering) drawingIds.Add(eid);
            ApplyLayout(initialized ? Duration(.20) : 0, skipIds: entering);

            long[] enteringOrdered = next.Where(entering.Contains).ToArray();
            bool full = detail >= 2;
            bool isExplicitDraw = animateInitial || (enteringOrigins != null && enteringOrdered.Any(enteringOrigins.ContainsKey));
            float leadIn = full && isExplicitDraw && animateInitial ? .10f : 0f;
            float stagger = !full || enteringOrdered.Length <= 1 ? 0f
                : isExplicitDraw ? Math.Min(.090f, .36f / (enteringOrdered.Length - 1))
                : Math.Min(.024f, .08f / (enteringOrdered.Length - 1));
            float perCard = !full ? .11f
                : isExplicitDraw ? .40f
                : Math.Max(.18f, .25f - (enteringOrdered.Length - 1) * stagger);
            float total = leadIn + perCard + (enteringOrdered.Length - 1) * stagger;

            var animItems = new (long Id, Control Card, Control Front, Vector2 Origin, bool FromDeck, Vector2 Dest, float DestAngle, Control? Back, int Index)[enteringOrdered.Length];
            bool[] launched = new bool[enteringOrdered.Length];
            for (int i = 0; i < enteringOrdered.Length; i++)
            {
                long id = enteringOrdered[i];
                var card = items[id];
                var front = FrontOf(card);
                var pose = slots[id];
                Vector2 origin = enteringOrigins != null && enteringOrigins.TryGetValue(id, out var customOrigin)
                    ? customOrigin : DefaultDrawOrigin;
                bool fromDeck = full && (origin - DefaultDrawOrigin).LengthSquared() < 16f && CreateCardBack != null;
                Control? back = null;
                if (fromDeck)
                {
                    ClearDrawBack(id);
                    back = CreateCardBack!(card);
                    drawBacks[id] = back;
                    if (front != card) front.Hide();
                }
                else
                {
                    if (front != card) front.Show();
                }
                OnCardExpandedChanged?.Invoke(card, false);
                card.PivotOffset = card.Size / 2;
                card.ZIndex = 60 + i;
                if (full)
                {
                    card.Position = origin - card.Size / 2;
                    card.Scale = new Vector2(.62f, .62f) * BaseScale;
                    card.Rotation = Mathf.DegToRad(-28f + i * 4f);
                    card.Modulate = new(1, 1, 1, 0f);
                }
                else
                {
                    card.Position = pose.Center + new Vector2(40f, 0f) - card.Size / 2;
                    card.Scale = Vector2.One * BaseScale;
                    card.Rotation = pose.Angle;
                    card.Modulate = new(1, 1, 1, 0f);
                }
                animItems[i] = (id, card, front, origin, fromDeck, pose.Center, pose.Angle, back, Array.IndexOf(order, id));
            }

            transitionRemaining = double.PositiveInfinity;
            timeline.Animate(this, total, Callable.From<float>(p =>
            {
                if (epoch != drawEpoch) return;
                float elapsed = p * total;
                for (int i = 0; i < animItems.Length; i++)
                {
                    var item = animItems[i];
                    if (!IsInstanceValid(item.Card)) continue;
                    float local = Math.Clamp((elapsed - leadIn - i * stagger) / perCard, 0f, 1f);
                    if (local <= 0f)
                    {
                        item.Card.Modulate = new(1, 1, 1, 0f);
                        continue;
                    }
                    if (!launched[i])
                    {
                        launched[i] = true;
                        if (isExplicitDraw)
                            OnDrawLaunch?.Invoke(item.Origin, i);
                    }
                    if (!full)
                    {
                        float e = UiTimeline.Ease(local);
                        item.Card.Position = (item.Dest + new Vector2(40f * (1f - e), 0f)) - item.Card.Size / 2;
                        item.Card.Modulate = new(1, 1, 1, e);
                        continue;
                    }

                    float t = Mathf.Lerp(SmoothStep(local), EaseOutQuad(local), 0.55f);
                    Vector2 ctrl = new(Mathf.Lerp(item.Origin.X, item.Dest.X, 0.42f), Math.Min(item.Origin.Y, item.Dest.Y) - 290f);
                    Vector2 pos = QuadraticBezier(item.Origin, ctrl, item.Dest, t);
                    item.Card.Position = pos - item.Card.Size / 2;
                    item.Card.Rotation = Mathf.Lerp(Mathf.DegToRad(-28f + i * 4f), item.DestAngle, t);
                    float alpha = local < 0.06f ? Mathf.Lerp(0.35f, 1f, local / 0.06f) : 1f;
                    item.Card.Modulate = new(1, 1, 1, alpha);

                    float baseScale = local < 0.52f
                        ? Mathf.Lerp(.62f, 1.12f, EaseOutQuad(local / 0.52f))
                        : Mathf.Lerp(1.12f, 1.00f, SmoothStep((local - 0.52f) / 0.48f));
                    if (item.FromDeck && item.Back != null && IsInstanceValid(item.Back))
                    {
                        float flipX;
                        if (local < 0.30f)
                        {
                            flipX = 1f;
                            item.Back.Show();
                            if (item.Front != item.Card) item.Front.Hide();
                        }
                        else if (local < 0.50f)
                        {
                            float fp = (local - 0.30f) / 0.20f;
                            flipX = MathF.Max(0.06f, MathF.Cos(fp * MathF.PI * 0.5f));
                            item.Back.Show();
                            if (item.Front != item.Card) item.Front.Hide();
                        }
                        else if (local < 0.74f)
                        {
                            float fp = (local - 0.50f) / 0.24f;
                            flipX = MathF.Max(0.06f, MathF.Sin(fp * MathF.PI * 0.5f));
                            item.Back.Hide();
                            if (item.Front != item.Card) item.Front.Show();
                        }
                        else
                        {
                            flipX = 1f;
                            item.Back.Hide();
                            if (item.Front != item.Card) item.Front.Show();
                        }
                        item.Card.Scale = new Vector2(baseScale * flipX, baseScale) * BaseScale;
                    }
                    else
                    {
                        item.Card.Scale = new Vector2(baseScale, baseScale) * BaseScale;
                    }
                }
            }), TimelineChannel, Callable.From(() =>
            {
                if (epoch != drawEpoch) return;
                transitionRemaining = 0;
                drawingIds.Clear();
                for (int i = 0; i < animItems.Length; i++)
                {
                    var item = animItems[i];
                    ClearDrawBack(item.Id);
                    if (!IsInstanceValid(item.Card)) continue;
                    item.Card.Position = item.Dest - item.Card.Size / 2;
                    item.Card.Rotation = item.DestAngle;
                    item.Card.Scale = Vector2.One * BaseScale;
                    item.Card.Modulate = Colors.White;
                    item.Card.ZIndex = Math.Max(0, item.Index);
                    if (ContinuousSpringLayout)
                        SyncSpringPose(item.Id, item.Dest, item.DestAngle, Vector2.One * BaseScale);
                }
                if (ContinuousSpringLayout && hovered != null)
                    ApplyLayout(Duration(.14));
            }));
            initialized = true;
            return;
        }

        drawEpoch++;
        timeline.CancelTarget(this);
        drawingIds.Clear();
        foreach (long id in drawBacks.Keys.ToArray()) ClearDrawBack(id);
        transitionRemaining = 0;

        foreach (long id in entering)
        {
            var card = items[id];
            card.Position = ((initialized || animateInitial) ? DefaultDrawOrigin : slots[id].Center) - card.Size / 2;
            card.Rotation = (initialized || animateInitial) ? 0 : slots[id].Angle;
            card.Scale = ((initialized || animateInitial) ? new Vector2(.65f, .65f) : Vector2.One) * BaseScale;
        }
        ApplyLayout(initialized && changed ? Duration(.20) : 0, entering);
        if (initialized && changed) transitionRemaining = Duration(entering.Count > 0 ? .28 : .20);
        initialized = true;
    }

    private void BuildSlots()
    {
        slots.Clear();
        fanOrder = order.Where(id => !departing.Contains(id)).ToArray();
        float spacing = fanOrder.Length < 2 ? 0 : Math.Min(MaxSpacing, (HandRight - HandLeft - HorizontalPadding) / (fanOrder.Length - 1));
        float strength = FanSpreadDivisor > 0 ? Math.Min(1, (fanOrder.Length - 1) / FanSpreadDivisor) : 1f;
        for (int i = 0; i < fanOrder.Length; i++)
        {
            float u = fanOrder.Length < 2 ? 0 : (2f * i / (fanOrder.Length - 1) - 1);
            slots[fanOrder[i]] = new(
                new Vector2(HandCenter + (i - (fanOrder.Length - 1) / 2f) * spacing, HandBaseY + ArcDrop * u * u * strength),
                Mathf.DegToRad(MaxFanDegrees * u * strength),
                CardSize);
        }
    }

    public void SetInteraction(bool allowClick, bool allowDrag, bool allowInspect)
    {
        interactive = allowClick;
        draggable = allowDrag;
        inspectable = allowInspect;
        if (OnCardDraggableChanged != null)
            foreach (var card in items.Values) OnCardDraggableChanged(card, allowDrag);
        if (!allowInspect) SetHovered(null);
        UpdateAim();
    }

    public void SetSelected(long? id)
    {
        if (selected == id) return;
        bool changesAim = selected is long previous && IsAiming(previous) || id is long next && RequiresTarget?.Invoke(next) == true;
        if (hovered is long focus && items.TryGetValue(focus, out var hoveredCard))
            OnCardPointerHoverChanged?.Invoke(hoveredCard, false);
        selected = id;
        hovered = null;
        suppressHover = true;
        ApplyLayout(Duration(changesAim ? .20 : .14));
        UpdateAim();
    }

    public void SuspendGesture()
    {
        pressed = null;
        suppressHover = true;
        SetHovered(null);
        if (dragging != null) GetViewport().GuiCancelDrag();
        HideAimVisual();
    }

    public bool CancelDrag()
    {
        if (dragging == null) return false;
        GetViewport().GuiCancelDrag();
        return true;
    }

    public long? CardAt(Vector2 point)
    {
        if (!new Rect2(Vector2.Zero, CanvasSize).HasPoint(point)) return null;
        if (selected is long chosen && !departing.Contains(chosen) && items.TryGetValue(chosen, out var active) && VisibleContains(active, point)) return chosen;
        if (ContinuousSpringLayout && hovered is long hid && !departing.Contains(hid) && !IsAiming(hid) &&
            items.TryGetValue(hid, out var activeHover) && VisibleContains(activeHover, point))
            return hid;
        for (int i = fanOrder.Length - 1; i >= 0; i--)
            if (!IsAiming(fanOrder[i]) && slots[fanOrder[i]].Contains(point)) return fanOrder[i];
        if (hovered is long id && items.TryGetValue(id, out var focus) && VisibleContains(focus, point)) return id;
        return null;
    }

    private long? PressedCardAt(Vector2 point)
        => hovered is long id && items.TryGetValue(id, out var hoveredCard) && VisibleContains(hoveredCard, point) ? id : CardAt(point);

    public override bool _HasPoint(Vector2 point) => PointerInExplanation?.Invoke(GetGlobalTransform() * point) != true && CardAt(point) != null;

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            hasPointer = true;
            pointer = motion.Position;
            if (motion.Relative.LengthSquared() > 0) suppressHover = false;
            if (pressed == null && dragging == null && selected == null && inspectable && !suppressHover)
            {
                long? next = CardAt(pointer);
                if (next == hovered || hovered == null || next == null || Math.Abs(pointer.X - lastHoverSwitch.X) >= 6)
                    SetHovered(next);
            }
        }
        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button) return;
        pointer = button.Position;
        if (button.Pressed)
        {
            pressed = interactive ? PressedCardAt(pointer) : null;
            AcceptEvent();
        }
        else
        {
            long? clicked = pressed;
            pressed = null;
            if (interactive && dragging == null && clicked is long id && PressedCardAt(pointer) == id)
                CardClicked?.Invoke(id);
            AcceptEvent();
        }
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (!interactive || !draggable || pressed is not long id || !items.TryGetValue(id, out var card)) return default;
        OnCardPointerHoverChanged?.Invoke(card, false);
        dragging = id;
        pressed = null;
        hovered = null;
        suppressHover = true;
        DragStarted?.Invoke(id);
        targetedDrag = RequiresTarget?.Invoke(id) == true;
        ApplyLayout(Duration(targetedDrag ? .20 : .14));
        if (targetedDrag) return id;

        card.Hide();
        var wrapper = new Control { MouseFilter = MouseFilterEnum.Ignore };
        DragPreview = CreateDragPreview?.Invoke(card) ?? card;
        if (DragPreview == card)
        {
            DragPreview = new Control { MouseFilter = MouseFilterEnum.Ignore };
        }
        else
        {
            wrapper.AddChild(DragPreview);
            DragPreview.Scale = DragPreviewScale;
            DragPreview.PivotOffset = Vector2.Zero;
            DragPreview.Position = DragPreviewOffset;
            SetDragPreview(wrapper);
            OnDragPreviewActiveChanged?.Invoke(DragPreview, true);
            OnDragPreviewMoved?.Invoke(DragPreview, GetGlobalTransform() * pointer);
            OnCardPointerHoverChanged?.Invoke(DragPreview, true);
        }
        return id;
    }

    public override void _Notification(int what)
    {
        if (what != NotificationDragEnd || dragging is not long id) return;
        bool success = GetViewport().GuiIsDragSuccessful();
        bool wasTargeted = targetedDrag;
        targetedDrag = false;
        dragging = null;
        pressed = null;
        DragPreview = null;
        suppressHover = true;
        if (!items.TryGetValue(id, out var card)) return;
        if (success)
        {
            if (!departing.Contains(id)) { card.Show(); ApplyLayout(Duration(.20)); UpdateAim(); }
            return;
        }
        DragCancelled?.Invoke();
        if (wasTargeted) { ApplyLayout(Duration(.20)); return; }
        StopMovement(id);
        card.Show();
        OnCardExpandedChanged?.Invoke(card, true);
        card.Scale = DragPreviewScale;
        card.Rotation = 0;
        Vector2 center = GetLocalMousePosition();
        center = center.Clamp(new Vector2(130, 170), CanvasSize - new Vector2(130, 180));
        card.Position = center - card.Size / 2;
        ApplyLayout(Duration(.20));
    }

    private void SetHovered(long? id)
    {
        if (hovered == id) return;
        if (hovered is long old && items.TryGetValue(old, out var previous))
            OnCardPointerHoverChanged?.Invoke(previous, false);
        hovered = id;
        lastHoverSwitch = pointer;
        if (id is long next && items.TryGetValue(next, out var cur))
            OnCardPointerHoverChanged?.Invoke(cur, true);
        ApplyLayout(Duration(.14));
        HoverChanged?.Invoke(id);
    }

    private void ApplyLayout(double duration, HashSet<long>? entering = null, HashSet<long>? skipIds = null)
    {
        BuildSlots();
        int focusIndex = hovered is long focus ? Array.IndexOf(order, focus) : -1;
        int enteringStep = 0;
        for (int i = 0; i < order.Length; i++)
        {
            long id = order[i];
            if (departing.Contains(id) || skipIds?.Contains(id) == true) continue;
            var card = items[id];
            var pose = slots[id];
            StopMovement(id);
            bool expanded = id == hovered;
            OnCardExpandedChanged?.Invoke(card, expanded);
            card.ZIndex = expanded ? 40 : id == selected ? 25 : i;
            Vector2 center = pose.Center;
            Vector2 targetScale = Vector2.One * BaseScale;
            if (expanded)
            {
                float hoverFactor = OnCardExpandedChanged == null ? HoverScale : 1f;
                float maxCenterY = CanvasSize.Y - CardSize.Y * hoverFactor * 0.5f - 14f;
                center = new Vector2(Math.Clamp(center.X, HandLeft + ExpandedEdgeMargin, HandRight - ExpandedEdgeMargin),
                    OnCardExpandedChanged != null ? ExpandedY : Math.Clamp(Math.Min(ExpandedY, pose.Center.Y - HoverLiftY), 80f, maxCenterY));
                targetScale = Vector2.One * (BaseScale * hoverFactor);
            }
            else if (IsAiming(id) && MoveAimingCardToCenter)
            {
                center = AimCenter;
            }
            else if (id == selected)
            {
                center.Y -= SelectedLiftY;
                targetScale = Vector2.One * (BaseScale * SelectedScale);
            }
            else if (focusIndex >= 0)
            {
                int dist = Math.Abs(i - focusIndex);
                float taper = !TaperedNeighborShift ? 1f : dist == 1 ? 1.0f : dist == 2 ? 0.58f : 0.30f;
                center.X += (i < focusIndex ? -NeighborShiftX : NeighborShiftX) * taper;
            }

            if (!expanded)
                center.X = Math.Clamp(center.X, HandLeft + EdgeMargin, HandRight - EdgeMargin);

            bool isEntering = initialized && entering?.Contains(id) == true;
            double delay = isEntering ? Duration(Math.Min(.08, enteringStep++ * .020)) : 0;
            double time = isEntering ? Math.Max(Duration(.18), Duration(.28) - delay)
                : duration > 0 && focusIndex >= 0 && !expanded ? Duration(.20) : duration;
            MoveCard(id, center, expanded || id == selected ? 0 : pose.Angle, targetScale, time, delay, isEntering || expanded);
        }
    }

    private void MoveCard(long id, Vector2 center, float angle, Vector2 scale, double duration, double delay = 0, bool overshoot = false)
    {
        var card = items[id];
        if (ContinuousSpringLayout)
        {
            if (duration <= 0)
            {
                SyncSpringPose(id, center, angle, scale);
                card.Position = center - card.Size / 2;
                card.Rotation = angle;
                card.Scale = scale;
                return;
            }
            if (!springs.TryGetValue(id, out var spring))
            {
                spring = new SpringPose
                {
                    Center = card.Position + card.Size / 2,
                    Angle = card.Rotation,
                    Scale = card.Scale,
                };
                springs[id] = spring;
            }
            spring.TargetCenter = center;
            spring.TargetAngle = angle;
            spring.TargetScale = scale;
            spring.IsHoveredTarget = id == hovered;
            return;
        }
        if (duration <= 0)
        {
            card.Position = center - card.Size / 2;
            card.Rotation = angle;
            card.Scale = scale;
            return;
        }
        var tween = card.CreateTween().SetPauseMode(Tween.TweenPauseMode.Stop).SetParallel()
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        if (overshoot) tween.SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(card, "position", center - card.Size / 2, duration).SetDelay(delay);
        tween.TweenProperty(card, "rotation", angle, duration).SetDelay(delay);
        tween.TweenProperty(card, "scale", scale, duration).SetDelay(delay);
        movements[id] = tween;
    }

    private void SyncSpringPose(long id, Vector2 center, float angle, Vector2 scale)
    {
        if (!springs.TryGetValue(id, out var spring))
        {
            spring = new SpringPose();
            springs[id] = spring;
        }
        spring.Center = spring.TargetCenter = center;
        spring.Angle = spring.TargetAngle = angle;
        spring.Scale = spring.TargetScale = scale;
        spring.CenterVel = Vector2.Zero;
        spring.AngleVel = 0f;
        spring.ScaleVel = Vector2.Zero;
        spring.IsHoveredTarget = id == hovered;
    }

    private void StepSprings(double delta)
    {
        double clamped = Math.Clamp(delta, 0.0, 0.05);
        int substeps = Math.Max(1, (int)Math.Ceiling(clamped * 120.0));
        float dt = (float)(clamped / substeps);
        if (dt <= 0f) return;

        foreach (long id in order)
        {
            if (departing.Contains(id) || drawingIds.Contains(id) || !items.TryGetValue(id, out var card) || !IsInstanceValid(card))
                continue;
            if (!springs.TryGetValue(id, out var spring))
                continue;

            float omega = spring.IsHoveredTarget ? HoverSpringFrequency : SpringFrequency;
            float k = omega * omega;
            float c = 2f * omega;
            for (int step = 0; step < substeps; step++)
            {
                spring.CenterVel += (k * (spring.TargetCenter - spring.Center) - c * spring.CenterVel) * dt;
                spring.Center += spring.CenterVel * dt;

                spring.AngleVel += (k * (spring.TargetAngle - spring.Angle) - c * spring.AngleVel) * dt;
                spring.Angle += spring.AngleVel * dt;

                spring.ScaleVel += (k * (spring.TargetScale - spring.Scale) - c * spring.ScaleVel) * dt;
                spring.Scale += spring.ScaleVel * dt;
            }
            card.Position = spring.Center - card.Size / 2;
            card.Rotation = spring.Angle;
            card.Scale = spring.Scale;
        }
    }

    protected const double PlayedSeconds = .26;

    public void AnimatePlayed(long id)
    {
        if (!items.TryGetValue(id, out var card) || !departing.Add(id)) return;
        StopMovement(id);
        OnCardExpandedChanged?.Invoke(card, false);
        card.Show();
        OnCardPlayedJuice?.Invoke(card);
        selected = null;
        hovered = null;
        pressed = null;
        suppressHover = true;
        ApplyLayout(Duration(.20));
        UpdateAim();
        if (dragging == id && !targetedDrag)
        {
            card.Rotation = 0;
            card.Scale = Vector2.One;
            card.Position = GetLocalMousePosition() - card.Size / 2;
        }
        card.ZIndex = 50;
        var tween = card.CreateTween().SetPauseMode(Tween.TweenPauseMode.Stop).SetParallel()
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        card.PivotOffset = card.Size / 2;
        tween.TweenProperty(card, "position", card.Position + new Vector2(0, -86), Duration(.25));
        tween.TweenProperty(card, "scale", new Vector2(1.10f, 1.10f), Duration(.12));
        tween.TweenProperty(card, "rotation", card.Rotation + Mathf.DegToRad(-6f), Duration(.22));
        tween.TweenProperty(card, "modulate:a", 0f, Duration(PlayedSeconds));
        movements[id] = tween;
    }

    public double AnimateDiscarded(
        IReadOnlyList<UiHandDiscardSpec> specs,
        Action<string, Color, Vector2, int>? onArrive = null)
    {
        var animItems = new List<(Control Card, Vector2 StartCenter, float StartAngle, Vector2 StartScale, Vector2 Dest, string Tag, Color Ink)>();
        bool selectionCleared = false;
        foreach (var spec in specs)
        {
            if (!items.TryGetValue(spec.Id, out var card) || !departing.Add(spec.Id)) continue;
            StopMovement(spec.Id);
            OnCardExpandedChanged?.Invoke(card, false);
            card.Show();
            var front = FrontOf(card);
            if (front != card) front.Show();
            card.PivotOffset = card.Size / 2;
            card.ZIndex = 55 + animItems.Count;
            if (hovered == spec.Id) { hovered = null; selectionCleared = true; }
            if (selected == spec.Id) { selected = null; selectionCleared = true; }
            if (pressed == spec.Id) { pressed = null; }
            animItems.Add((card, card.Position + card.Size / 2, card.Rotation, card.Scale, spec.Destination, spec.Tag, spec.Accent));
        }
        if (animItems.Count == 0) return 0;
        if (selectionCleared) { HoverChanged?.Invoke(null); UpdateAim(); }
        ApplyLayout(Duration(.18));

        int detail = DetailTier;
        if (detail <= 0)
        {
            foreach (var item in animItems) item.Card.Hide();
            return 0;
        }

        discardEpoch++;
        int epoch = discardEpoch;
        var timeline = ResolveTimeline();
        timeline.CancelTarget(discardMotionHost);
        bool full = detail >= 2;
        float stagger = !full || animItems.Count <= 1 ? 0f : Math.Min(.055f, .22f / (animItems.Count - 1));
        float perCard = full ? .28f : .10f;
        float total = perCard + (animItems.Count - 1) * stagger;
        bool[] arrived = new bool[animItems.Count];

        timeline.Animate(discardMotionHost, total, Callable.From<float>(p =>
        {
            if (epoch != discardEpoch) return;
            float elapsed = p * total;
            for (int i = 0; i < animItems.Count; i++)
            {
                var item = animItems[i];
                if (!IsInstanceValid(item.Card)) continue;
                float local = Math.Clamp((elapsed - i * stagger) / perCard, 0f, 1f);
                if (local <= 0f) continue;

                if (!full)
                {
                    float e = UiTimeline.Ease(local);
                    item.Card.Position = (item.StartCenter + new Vector2(48f * e, 0f)) - item.Card.Size / 2;
                    item.Card.Modulate = new(1, 1, 1, 1f - e);
                    continue;
                }

                float t = SmoothStep(local);
                Vector2 mid = (item.StartCenter + item.Dest) * 0.5f;
                Vector2 ctrl = mid + new Vector2(55f, -155f);
                item.Card.Position = QuadraticBezier(item.StartCenter, ctrl, item.Dest, t) - item.Card.Size / 2;
                item.Card.Scale = item.StartScale.Lerp(new(.34f, .34f), t);
                item.Card.Rotation = Mathf.Lerp(item.StartAngle, Mathf.DegToRad(34f), t);
                item.Card.Modulate = new(1, 1, 1, local < 0.74f ? 1f : Math.Clamp((1f - local) / 0.26f, 0f, 1f));
                if (!arrived[i] && local >= 0.85f)
                {
                    arrived[i] = true;
                    onArrive?.Invoke(item.Tag, item.Ink, item.Dest, i);
                }
            }
        }), TimelineChannel, Callable.From(() =>
        {
            if (epoch != discardEpoch) return;
            for (int i = 0; i < animItems.Count; i++)
            {
                var item = animItems[i];
                if (!arrived[i]) { arrived[i] = true; onArrive?.Invoke(item.Tag, item.Ink, item.Dest, i); }
                if (IsInstanceValid(item.Card)) item.Card.Hide();
            }
        }));
        return total;
    }

    public void FinishTransitions()
    {
        drawEpoch++;
        discardEpoch++;
        drawingIds.Clear();
        var timeline = ResolveTimeline();
        timeline.CancelTarget(this);
        timeline.CancelTarget(discardMotionHost);
        transitionRemaining = 0;
        foreach (long id in drawBacks.Keys.ToArray()) ClearDrawBack(id);
        foreach (var id in movements.Keys.ToArray()) StopMovement(id);
        foreach (var (id, card) in items)
        {
            if (departing.Contains(id)) card.Hide();
            else
            {
                card.Modulate = Colors.White;
                var front = FrontOf(card);
                if (front != card) front.Show();
            }
        }
        ApplyLayout(0);
    }

    public void ArriveFrom(IReadOnlyDictionary<long, UiHandArrivalPose> poses, double seconds)
    {
        SuspendGesture();
        BuildSlots();
        foreach (var (id, pose) in poses)
        {
            if (!items.TryGetValue(id, out var card)) continue;
            StopMovement(id);
            OnCardExpandedChanged?.Invoke(card, false);
            card.Position = pose.Center - card.Size / 2;
            card.Scale = pose.Size / card.Size;
            card.Rotation = pose.Angle;
        }
        transitionRemaining = double.PositiveInfinity;
        bool full = DetailTier >= 2;
        ResolveTimeline().Animate(this, seconds, Callable.From<float>(p =>
        {
            float t = UiTimeline.Ease(p);
            foreach (var (id, from) in poses)
            {
                if (!items.TryGetValue(id, out var card)) continue;
                var to = slots[id];
                card.Position = (full ? from.Center.Lerp(to.Center, t) : to.Center) - card.Size / 2;
                card.Scale = full ? (from.Size / card.Size).Lerp(Vector2.One, t) : Vector2.One;
                card.Rotation = full ? Mathf.Lerp(from.Angle, to.Angle, t) : to.Angle;
                card.Modulate = new(1, 1, 1, full ? 1 : t);
            }
        }), TimelineChannel, Callable.From(() => transitionRemaining = 0));
    }

    private void StopMovement(long id)
    {
        ClearDrawBack(id);
        if (movements.Remove(id, out var tween) && tween.IsValid()) tween.Kill();
    }

    private void ClearDrawBack(long id)
    {
        if (drawBacks.Remove(id, out var back) && IsInstanceValid(back))
        {
            back.GetParent()?.RemoveChild(back);
            back.QueueFree();
        }
        if (items.TryGetValue(id, out var card) && IsInstanceValid(card))
        {
            var front = FrontOf(card);
            if (front != card) front.Show();
        }
    }

    public static Vector2 QuadraticBezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
    {
        float inv = 1f - t;
        return inv * inv * p0 + 2f * inv * t * p1 + t * t * p2;
    }

    private static float EaseOutQuad(float u) => 1f - (1f - u) * (1f - u);
    private static float SmoothStep(float u) => u * u * (3f - 2f * u);

    public override void _ExitTree()
    {
        foreach (var id in movements.Keys.ToArray()) StopMovement(id);
        foreach (long id in drawBacks.Keys.ToArray()) ClearDrawBack(id);
    }

    public Vector2 ExposedPoint(long id)
    {
        var safeBounds = new Rect2(new(4, 4), CanvasSize - new Vector2(8, 12));
        if (selected == id)
            return items[id].GetTransform() * new Vector2(20, 28);
        var pose = slots[id];
        for (float y = 28; y < CardSize.Y; y += 12)
        {
            Vector2 point = pose.Center + new Vector2(-CardSize.X / 2 + 20, -CardSize.Y / 2 + y).Rotated(pose.Angle);
            if (safeBounds.HasPoint(point) && CardAt(point) == id) return point;
        }
        return pose.Center.Clamp(safeBounds.Position, safeBounds.End);
    }

    private bool VisibleContains(Control card, Vector2 point)
    {
        var surf = SurfaceOf(card);
        Transform2D tr = surf == card ? card.GetTransform() : card.GetTransform() * surf.GetTransform();
        return new Rect2(Vector2.Zero, card.Size).HasPoint(tr.AffineInverse() * point);
    }

    public static Rect2 Bounds(Control card, Func<Control, Control>? getVisualSurface = null)
    {
        Control surf = getVisualSurface?.Invoke(card) ?? card;
        Transform2D tr = surf == card ? card.GetTransform() : card.GetTransform() * surf.GetTransform();
        var corners = new[] { Vector2.Zero, new Vector2(card.Size.X, 0), card.Size, new Vector2(0, card.Size.Y) }
            .Select(point => tr * point).ToArray();
        return new(new(corners.Min(p => p.X), corners.Min(p => p.Y)),
            new(corners.Max(p => p.X) - corners.Min(p => p.X), corners.Max(p => p.Y) - corners.Min(p => p.Y)));
    }
}

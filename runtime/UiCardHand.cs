using System;
using System.Linq;
using Godot;

namespace MaxGodotUI;

/// <summary>Ready-to-bind hand with a tilted card surface, drag preview and incremental dealing.</summary>
[GlobalClass]
public partial class UiCardHand : UiHandFan
{
    public Func<UiCardFace> CreateFace { get; set; } = () => new UiCardFace();
    public Action<UiCardFace, long>? DisplayFace { get; set; }
    public Action? OnDiscardLaunch { get; set; }
    public Func<double>? GetTransitionClock { get; set; }
    public Color DiscardAccent { get; set; } = Colors.White;
    public bool HasPendingDeal => pending != null;

    private long[]? pending;
    private double dealAt;
    private double TransitionTime => GetTransitionClock?.Invoke() ?? ResolveClock();

    [Signal] public delegate void CardPressedEventHandler(long id);

    public UiCardHand()
    {
        BaseScale = .45f;
        CardSize = UiCardFace.DesignSize * BaseScale;
        ContinuousSpringLayout = true;
        TaperedNeighborShift = true;
        MoveAimingCardToCenter = false;
        HoverLiftY = 169;
        HoverScale = 2.12f;
        SelectedLiftY = 74;
        SelectedScale = 1.08f;
        NeighborShiftX = 64;
        CardClicked = id => EmitSignal(SignalName.CardPressed, id);
        GetFrontLayer = card => ((UiHandCard)card).FaceLayer;
        OnCardPointerMoved = (card, pos) => (card as UiHandCard)?.UpdatePointer(pos);
        OnCardPointerHoverChanged = (card, over) =>
            (card as UiHandCard)?.SetPointerHover(over, GetGlobalTransform() * PointerPosition);
        OnCardPlayedJuice = card => ((UiHandCard)card).Motion.JuiceUp(1.2f);
        CreateDragPreview = card =>
        {
            var preview = CreateFace();
            DisplayFace?.Invoke(preview, ((UiHandCard)card).Id);
            return preview;
        };
    }

    /// <summary>Script bridge. Each factory call must return a fresh unparented face.</summary>
    public void BindFaces(Callable create, Callable display)
    {
        if (!UiCallback.Valid(create) || !UiCallback.Valid(display))
            throw new ArgumentException("Provide a card factory and a display callback.");
        CreateFace = () => UiCallback.Invoke(create).As<UiCardFace>()
            ?? throw new InvalidOperationException("Expected a UiCardFace.");
        DisplayFace = (face, id) => UiCallback.Invoke(display, face, id);
    }

    public UiHandCard GetCard(long id) => (UiHandCard)Items[id];

    public void ShowCards(long[] ids, bool animateInitial = false)
    {
        pending = null;
        // A reshuffle can return the same physical card in the very same deal.
        if (ids.Any(IsDeparting))
            Synchronize(Order.Where(id => !IsDeparting(id)), CreateItem, _ => { });
        Synchronize(ids, CreateItem, card =>
        {
            var item = (UiHandCard)card;
            DisplayFace?.Invoke(item.Face, item.Id);
            item.Tilt3D.RequestCapture(3);
        }, animateInitial);
    }

    private Control CreateItem(long id) => new UiHandCard(id, CreateFace());

    public double Discard(long[] ids, Vector2 destination)
    {
        var specs = ids.Where(id => !IsDeparting(id))
            .Select(id => new UiHandDiscardSpec(id, destination, "discard", DiscardAccent)).ToArray();
        double duration = specs.Length == 0 ? 0 : AnimateDiscarded(specs);
        if (duration > 0) OnDiscardLaunch?.Invoke();
        return duration;
    }

    /// <summary>Play or discard outgoing cards, then reconcile with the latest ID list. Pass -1 for no played card.</summary>
    public void ChangeCards(long[] ids, Vector2 discardTarget, long played = -1, bool redraw = false)
    {
        var next = ids.ToArray();
        SetSelected(null);
        if (pending == null && !redraw && played == -1 && next.SequenceEqual(Order)) return;
        if (pending != null || IsTransitioning) FinishTransitions();
        if (DetailTier == 0)
        {
            ShowCards(next, false);
            return;
        }
        if (played != -1) AnimatePlayed(played);
        double discard = Discard(Order.Where(id => redraw || !next.Contains(id)).ToArray(), discardTarget);
        double delay = Math.Max(discard, played != -1 ? PlayedSeconds : 0);
        if (delay == 0) ShowCards(next, false);
        else
        {
            pending = next;
            dealAt = TransitionTime + Math.Min(delay, ResolveTimeline().DurationLimit);
        }
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (pending != null && (TransitionTime >= dealAt || DetailTier == 0))
            ShowCards(pending, false);
    }
}

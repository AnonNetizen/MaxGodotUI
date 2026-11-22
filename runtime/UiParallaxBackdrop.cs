using Godot;
using System;
using System.Collections.Generic;

namespace MaxGodotUI;

/// <summary>Multi-depth 2.5D parallax backdrop container with overscan textures, deterministic prop motion, pause freeze and automatic UiParallaxFx clock propagation.</summary>
[GlobalClass]
public partial class UiParallaxBackdrop : Control
{
    private enum MotionKind { Static, Bob, Swing, Slide, Cruise, PulseScale }

    private sealed class Entry
    {
        public required Control Node;
        public float Depth;
        public MotionKind Kind;
        public Vector2 BasePosition;
        public Vector2 EndPosition;
        public Vector2 Amplitude;
        public Vector2 MinScale = Vector2.One;
        public Vector2 MaxScale = Vector2.One;
        public float Frequency = 1f;
        public float Phase;
        public float TiltRadians;
        public float CycleSeconds = 8f;
        public bool FadeEdges;
        public bool MotionOnly;
        public Vector2 OverscanPad;
        public bool IsFullLayer;
    }

    private sealed class StyledEntry
    {
        public required CanvasItem Target;
        public required ShaderMaterial Material;
        public bool IsFullLayer;
        public Vector2 OverscanPad;
    }

    [Export] public Vector2 MaxTravel { get; set; } = new(46f, 26f);
    [Export] public float Damping { get; set; } = 7.5f;
    [Export] public Vector2 IdlePointerSway { get; set; } = new(0.14f, 0.10f);

    public Vector2 CurrentPointer { get; private set; }
    public int Detail { get; private set; } = 2;
    public int LayerCount => entries.Count;
    public int StyledCount => styledEntries.Count;
    public bool IsFrozen { get; private set; }
    public double ClockTime { get; private set; }

    private readonly List<Entry> entries = new();
    private readonly List<UiParallaxFx> fxNodes = new();
    private readonly List<StyledEntry> styledEntries = new();
    private bool initialized;
    private Vector2 lastSize;

    public UiParallaxBackdrop()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    public override void _ExitTree()
    {
        ReleaseStyledMaterials();
        entries.Clear();
        fxNodes.Clear();
        initialized = false;
    }

    public ShaderMaterial ApplyComicStyle(CanvasItem target, ComicLayerStyle style, Vector2 layerSize)
    {
        var material = style.CreateMaterial(layerSize);
        material.SetShaderParameter("detail", Detail);
        material.SetShaderParameter("clock", Detail == 2 ? ClockTime : 0.0);
        target.Material = material;
        styledEntries.Add(new StyledEntry
        {
            Target = target,
            Material = material
        });
        return material;
    }

    public TextureRect AddTextureLayer(Texture2D texture, float depth, Vector2 idleDrift, float idlePeriod, Color modulate)
        => AddTextureLayer(texture, depth, idleDrift, idlePeriod, modulate, null);

    public TextureRect AddTextureLayer(Texture2D texture, float depth, Vector2 idleDrift, float idlePeriod, Color modulate, ComicLayerStyle? comicStyle)
    {
        float d = Math.Max(0f, depth);
        float padX = MathF.Ceiling(MaxTravel.X * d + MathF.Abs(idleDrift.X) + 18f);
        float padY = MathF.Ceiling(MaxTravel.Y * d + MathF.Abs(idleDrift.Y) + 14f);
        Vector2 pad = new(padX, padY);
        Vector2 basePos = -pad;

        var rect = new TextureRect
        {
            Texture = texture,
            Position = basePos,
            Size = Size + pad * 2f,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            Modulate = modulate,
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(rect);
        entries.Add(new Entry
        {
            Node = rect,
            Depth = d,
            Kind = idleDrift == Vector2.Zero ? MotionKind.Static : MotionKind.Bob,
            BasePosition = basePos,
            Amplitude = idleDrift,
            Frequency = idlePeriod > 0.05f ? MathF.Tau / idlePeriod : 0f,
            OverscanPad = pad,
            IsFullLayer = true
        });
        if (comicStyle != null)
        {
            var mat = ApplyComicStyle(rect, comicStyle, rect.Size);
            var styled = styledEntries[^1];
            styled.IsFullLayer = true;
            styled.OverscanPad = pad;
            mat.SetShaderParameter("layer_size", rect.Size);
        }
        return rect;
    }

    public void AddParallaxChild(Control node, float depth, Vector2 basePosition, bool motionOnly = false)
    {
        if (node.GetParent() != this) AddChild(node);
        node.Position = basePosition;
        entries.Add(new Entry
        {
            Node = node,
            Depth = Math.Max(0f, depth),
            Kind = MotionKind.Static,
            BasePosition = basePosition,
            MotionOnly = motionOnly
        });
        RegisterSubtree(node);
    }

    public void AddMotionBob(Control node, float depth, Vector2 basePosition, Vector2 amplitude, float frequency = 2.0f, float phase = 0f, float tiltRadians = 0f)
    {
        if (node.GetParent() != this) AddChild(node);
        node.Position = basePosition;
        entries.Add(new Entry
        {
            Node = node,
            Depth = Math.Max(0f, depth),
            Kind = MotionKind.Bob,
            BasePosition = basePosition,
            Amplitude = amplitude,
            Frequency = frequency,
            Phase = phase,
            TiltRadians = tiltRadians
        });
        RegisterSubtree(node);
    }

    public void AddMotionSwing(Control node, float depth, Vector2 pivotPosition, float maxAngleRadians, float frequency = 1.1f, float phase = 0f)
    {
        if (node.GetParent() != this) AddChild(node);
        node.Position = pivotPosition;
        entries.Add(new Entry
        {
            Node = node,
            Depth = Math.Max(0f, depth),
            Kind = MotionKind.Swing,
            BasePosition = pivotPosition,
            Frequency = frequency,
            Phase = phase,
            TiltRadians = maxAngleRadians
        });
        RegisterSubtree(node);
    }

    public void AddMotionSlide(Control node, float depth, Vector2 basePosition, Vector2 range, float frequency = 0.75f, float phase = 0f)
    {
        if (node.GetParent() != this) AddChild(node);
        node.Position = basePosition;
        entries.Add(new Entry
        {
            Node = node,
            Depth = Math.Max(0f, depth),
            Kind = MotionKind.Slide,
            BasePosition = basePosition,
            Amplitude = range,
            Frequency = frequency,
            Phase = phase
        });
        RegisterSubtree(node);
    }

    public void AddMotionCruise(Control node, float depth, Vector2 startPosition, Vector2 endPosition, float cycleSeconds, float phase = 0f, bool fadeEdges = true)
    {
        if (node.GetParent() != this) AddChild(node);
        entries.Add(new Entry
        {
            Node = node,
            Depth = Math.Max(0f, depth),
            Kind = MotionKind.Cruise,
            BasePosition = startPosition,
            EndPosition = endPosition,
            CycleSeconds = Math.Max(0.5f, cycleSeconds),
            Phase = phase,
            FadeEdges = fadeEdges
        });
        RegisterSubtree(node);
    }

    public void AddMotionPulseScale(Control node, float depth, Vector2 basePosition, Vector2 minScale, Vector2 maxScale, float frequency = 2.0f, float phase = 0f)
    {
        if (node.GetParent() != this) AddChild(node);
        node.Position = basePosition;
        entries.Add(new Entry
        {
            Node = node,
            Depth = Math.Max(0f, depth),
            Kind = MotionKind.PulseScale,
            BasePosition = basePosition,
            MinScale = minScale,
            MaxScale = maxScale,
            Frequency = frequency,
            Phase = phase
        });
        RegisterSubtree(node);
    }

    public void ClearLayers()
    {
        ReleaseStyledMaterials();
        foreach (Node child in GetChildren())
            child.QueueFree();
        entries.Clear();
        fxNodes.Clear();
        initialized = false;
    }

    public void UpdateSurface(double time, double delta, Vector2 normalizedPointer, int detail, bool frozen)
    {
        int nextDetail = Math.Clamp(detail, 0, 2);
        IsFrozen = frozen;

        if (!Size.IsEqualApprox(lastSize))
        {
            lastSize = Size;
            foreach (var entry in entries)
                if (entry.IsFullLayer && GodotObject.IsInstanceValid(entry.Node))
                    entry.Node.Size = Size + entry.OverscanPad * 2f;
            foreach (var styled in styledEntries)
                if (styled.IsFullLayer && GodotObject.IsInstanceValid(styled.Material))
                    styled.Material.SetShaderParameter("layer_size", Size + styled.OverscanPad * 2f);
        }

        if (frozen && (nextDetail == 2 || nextDetail == Detail))
        {
            foreach (var fx in fxNodes)
            {
                if (!GodotObject.IsInstanceValid(fx)) continue;
                fx.SetDetail(nextDetail);
            }
            SyncStyledMaterials(nextDetail, ClockTime);
            Detail = nextDetail;
            return;
        }

        Detail = nextDetail;
        if (Detail == 2)
        {
            ClockTime = Math.Max(0.0, time);
            Vector2 sway = new(
                MathF.Sin((float)ClockTime * 0.45f) * IdlePointerSway.X,
                MathF.Cos((float)ClockTime * 0.35f) * IdlePointerSway.Y);
            Vector2 target = (normalizedPointer.Clamp(-Vector2.One, Vector2.One) + sway).Clamp(-Vector2.One, Vector2.One);
            if (!initialized || delta <= 0.0 || Damping <= 0f)
            {
                CurrentPointer = target;
                initialized = true;
            }
            else
            {
                float alpha = 1f - MathF.Exp(-Damping * (float)Math.Clamp(delta, 0.0, 0.25));
                CurrentPointer = CurrentPointer.Lerp(target, alpha);
            }
        }
        else
        {
            ClockTime = 0.0;
            CurrentPointer = Vector2.Zero;
            initialized = false;
        }

        float t = Detail == 2 ? (float)ClockTime : 0f;
        foreach (var entry in entries)
        {
            if (!GodotObject.IsInstanceValid(entry.Node)) continue;
            if (Detail == 0 && entry.MotionOnly)
            {
                entry.Node.Visible = false;
                continue;
            }
            entry.Node.Visible = true;
            ApplyEntry(entry, t);
        }

        foreach (var fx in fxNodes)
        {
            if (!GodotObject.IsInstanceValid(fx)) continue;
            fx.SetDetail(Detail);
            fx.UpdateSurface(ClockTime);
        }
        SyncStyledMaterials(Detail, ClockTime);
    }

    private void SyncStyledMaterials(int detail, double time)
    {
        double shaderClock = detail == 2 ? time : 0.0;
        for (int i = styledEntries.Count - 1; i >= 0; i--)
        {
            var entry = styledEntries[i];
            if (!GodotObject.IsInstanceValid(entry.Target) || !GodotObject.IsInstanceValid(entry.Material))
            {
                if (GodotObject.IsInstanceValid(entry.Material)) entry.Material.Dispose();
                styledEntries.RemoveAt(i);
                continue;
            }
            entry.Material.SetShaderParameter("detail", detail);
            entry.Material.SetShaderParameter("clock", shaderClock);
        }
    }

    private void ReleaseStyledMaterials()
    {
        foreach (var entry in styledEntries)
        {
            if (GodotObject.IsInstanceValid(entry.Target))
                entry.Target.Material = null;
            if (GodotObject.IsInstanceValid(entry.Material))
                entry.Material.Dispose();
        }
        styledEntries.Clear();
    }

    private void ApplyEntry(Entry entry, float t)
    {
        Vector2 parallax = -CurrentPointer * MaxTravel * entry.Depth;
        Control node = entry.Node;

        switch (entry.Kind)
        {
            case MotionKind.Static:
                node.Position = entry.BasePosition + parallax;
                break;

            case MotionKind.Bob:
            {
                float s = Detail == 2 ? MathF.Sin(t * entry.Frequency + entry.Phase) : 0f;
                node.Position = entry.BasePosition + parallax + entry.Amplitude * s;
                if (entry.TiltRadians != 0f)
                    node.Rotation = Detail == 2 ? MathF.Sin(t * entry.Frequency * 0.7f + entry.Phase) * entry.TiltRadians : 0f;
                break;
            }

            case MotionKind.Swing:
            {
                node.Position = entry.BasePosition + parallax;
                node.Rotation = Detail == 2 ? MathF.Sin(t * entry.Frequency + entry.Phase) * entry.TiltRadians : 0f;
                break;
            }

            case MotionKind.Slide:
            {
                float s = Detail == 2 ? MathF.Sin(t * entry.Frequency + entry.Phase) : 0f;
                node.Position = entry.BasePosition + parallax + entry.Amplitude * s;
                break;
            }

            case MotionKind.Cruise:
            {
                float u = Detail == 2
                    ? PosMod(t / entry.CycleSeconds + entry.Phase, 1f)
                    : PosMod(entry.Phase, 1f);
                node.Position = entry.BasePosition.Lerp(entry.EndPosition, u) + parallax;
                if (entry.FadeEdges)
                {
                    float fade = Math.Clamp(MathF.Min(u / 0.12f, (1f - u) / 0.12f), 0f, 1f);
                    Color mod = node.Modulate;
                    mod.A = fade;
                    node.Modulate = mod;
                }
                break;
            }

            case MotionKind.PulseScale:
            {
                node.Position = entry.BasePosition + parallax;
                float weight = Detail == 2 ? 0.5f + 0.5f * MathF.Sin(t * entry.Frequency + entry.Phase) : 0.5f;
                node.Scale = entry.MinScale.Lerp(entry.MaxScale, weight);
                break;
            }
        }
    }

    private void RegisterSubtree(Node root)
    {
        if (root is Control ctrl)
            ctrl.MouseFilter = MouseFilterEnum.Ignore;
        if (root is UiParallaxFx fx && !fxNodes.Contains(fx))
            fxNodes.Add(fx);
        foreach (Node child in root.GetChildren())
            RegisterSubtree(child);
    }

    private static float PosMod(float x, float m)
    {
        float r = x % m;
        return r < 0f ? r + m : r;
    }
}

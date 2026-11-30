using Godot;

namespace MaxGodotUI;

/// <summary>Generic floating score/status text with optional UiBurst accent controlled by detail tier.</summary>
[GlobalClass]
public partial class UiFloatingText : RefCounted
{
    public static void Spawn(
        Control layer,
        Vector2 canvasCenter,
        string caption,
        Color color,
        Color outlineInk,
        Font? font = null,
        int fontSize = 32,
        bool emphasized = false,
        int detail = 2,
        Vector2? jitter = null)
    {
        if (!GodotObject.IsInstanceValid(layer) || !layer.IsInsideTree()) return;
        Vector2 origin = canvasCenter + (jitter ?? Vector2.Zero) - new Vector2(72f, 22f);

        if (emphasized && detail >= 2)
        {
            var burst = new UiBurst
            {
                Position = canvasCenter - new Vector2(68f, 68f),
                Size = new Vector2(136f, 136f),
                Shape = "rays",
                Ink = color,
                OutlineInk = outlineInk,
                ComicStyle = true,
                Particles = 6,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            layer.AddChild(burst);
            var btw = burst.CreateTween();
            btw.TweenMethod(Callable.From<float>(p => { if (GodotObject.IsInstanceValid(burst)) burst.Sample(p, true); }),
                0f, 1f, 0.42f);
            btw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(burst)) burst.QueueFree(); }));
        }

        var lbl = new Label
        {
            Position = origin,
            Size = new Vector2(144f, 44f),
            Text = caption,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            PivotOffset = new Vector2(72f, 22f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        if (font != null) lbl.AddThemeFontOverride("font", font);
        lbl.AddThemeFontSizeOverride("font_size", fontSize);
        lbl.AddThemeColorOverride("font_color", color);
        lbl.AddThemeColorOverride("font_outline_color", outlineInk);
        lbl.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(lbl);

        if (detail <= 0)
        {
            var twOff = lbl.CreateTween();
            twOff.TweenInterval(0.45f);
            twOff.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(lbl)) lbl.QueueFree(); }));
            return;
        }

        lbl.Scale = emphasized ? Vector2.One * 1.28f : Vector2.One * 1.12f;
        var tw = lbl.CreateTween();
        tw.SetParallel(true);
        tw.TweenProperty(lbl, "position:y", origin.Y - (emphasized ? 72f : 56f), 0.68f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(lbl, "scale", Vector2.One, 0.24f)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(lbl, "modulate:a", 0f, 0.68f).SetDelay(0.18f);
        tw.Chain().TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(lbl)) lbl.QueueFree(); }));
    }
}

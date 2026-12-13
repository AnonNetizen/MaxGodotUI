using Godot;

namespace MaxGodotUI;

/// <summary>Antialiased rounded frame with independent side widths and a padded drawing area.</summary>
[GlobalClass]
public partial class UiRoundedFrame : Control
{
    public Color FillColor { get; set; }
    public Color BorderColor { get; set; } = Colors.Black;
    public float Radius { get; set; } = 5f;
    public Vector4 BorderWidths { get; set; } = new(4f, 4f, 4f, 7f);
    public float Pad { get; set; } = 4f;
    public bool Antialias { get; set; } = true;
    private ShaderMaterial? material;

    public UiRoundedFrame()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += SyncParameters;
    }

    public void Configure(Color fill, Color border, float cornerRadius, Vector4 borders)
    {
        FillColor = fill;
        BorderColor = border;
        Radius = cornerRadius;
        BorderWidths = borders;
        SyncParameters();
        QueueRedraw();
    }

    public override void _EnterTree()
    {
        EnsureMaterial();
        SyncParameters();
        QueueRedraw();
    }

    public override void _ExitTree()
    {
        Material = null;
        material?.Dispose();
        material = null;
    }

    public void SetAntialias(bool enabled)
    {
        Antialias = enabled;
        if (material != null && GodotObject.IsInstanceValid(material))
            material.SetShaderParameter("antialias", enabled);
    }

    private void EnsureMaterial()
    {
        if (material != null && GodotObject.IsInstanceValid(material)) return;
        material = UiShaders.Material("rounded_frame");
        Material = material;
    }

    private void SyncParameters()
    {
        if (material == null || !GodotObject.IsInstanceValid(material)) return;
        material.SetShaderParameter("rect_origin", Vector2.Zero);
        material.SetShaderParameter("rect_size", Size);
        material.SetShaderParameter("fill_color", FillColor);
        material.SetShaderParameter("border_color", BorderColor);
        material.SetShaderParameter("radius", Radius);
        material.SetShaderParameter("border_widths", BorderWidths);
        material.SetShaderParameter("antialias", Antialias);
    }

    public override void _Draw()
        => DrawRect(new(-Pad, -Pad, Size.X + Pad * 2f, Size.Y + Pad * 2f), Colors.White);
}

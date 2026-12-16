using Godot;

namespace MaxGodotUI;

/// <summary>One transparent, pixel-aligned orthographic stage shared by a group of controls.</summary>
[GlobalClass]
public partial class UiStage3D : TextureRect
{
    public SubViewport Surface { get; } = new()
    {
        Name = "Surface", TransparentBg = true, OwnWorld3D = true,
        GuiDisableInput = true, HandleInputLocally = false, Msaa3D = Viewport.Msaa.Msaa4X,
        RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible
    };
    public Node3D World { get; } = new() { Name = "Stage" };
    public Camera3D Camera { get; } = new()
    {
        Name = "Camera", Current = true, Projection = Camera3D.ProjectionType.Orthogonal,
        Position = new(0, 0, 2048), Near = .1f, Far = 4096
    };

    public UiStage3D()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        AddChild(Surface);
        Surface.AddChild(Camera);
        Surface.AddChild(World);
        Texture = Surface.GetTexture();
    }

    public void Configure(Vector2 canvasSize)
    {
        Size = canvasSize;
        Surface.Size = (Vector2I)canvasSize;
        Camera.Size = canvasSize.Y;
    }

    public Vector3 At(Vector2 pixel, float depth = 0) =>
        new(pixel.X - Size.X / 2, Size.Y / 2 - pixel.Y, depth);
}

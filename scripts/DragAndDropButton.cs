using System;
using Godot;

public partial class DragAndDropButton : Button
{
    [Export]
    PackedScene componentPrefab;

    [Export]
    public ComponentLayout layout;

    public override void _Ready()
    {
        Pressed += OnPressed;

        Rect2 bounds = layout.GetBounds(CircuitManager.instance.gridSize);
        CustomMinimumSize = bounds.Size;
        if (layout.sprite != null)
        {
            CustomMinimumSize = layout.sprite.GetSize();
        }
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;

        Component c = componentPrefab.Instantiate<Component>();
        c.layout = layout;
        c.Position = -bounds.Position;
        AddChild(c);
    }

    public void OnPressed()
    {
        Component c = componentPrefab.Instantiate<Component>();
        c.layout = layout;
        AddChild(c);
        c.GlobalPosition = GetGlobalMousePosition();
        CircuitManager.instance.heldComponent = c;
    }
}

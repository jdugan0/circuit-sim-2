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
        Component c = componentPrefab.Instantiate<Component>();
        c.layout = layout;
        c.GlobalPosition = GlobalPosition;
        // c.ZIndex = -1;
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

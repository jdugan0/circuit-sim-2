using Godot;

public partial class DragAndDropButton : Button
{
    [Export]
    PackedScene scene;

    [Export]
    ComponentComputer computer;

    public override void _Ready()
    {
        Pressed += OnPressed;
        Component c = scene.Instantiate<Component>();
        c.GlobalPosition = GlobalPosition;
        // c.ZIndex = -1;
        AddChild(c);
    }

    public void OnPressed()
    {
        Component c = scene.Instantiate<Component>();
        c.computer = computer;
        AddChild(c);
        c.GlobalPosition = GetGlobalMousePosition();
        CircuitManager.instance.heldComponent = c;
    }
}

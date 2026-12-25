using System;
using Godot;

public partial class Wire : Node2D
{
    public Vector2 Start;
    public Vector2 End;

    public Vector2I StartCell => CircuitManager.instance.PositionToCell(Start);
    public Vector2I EndCell => CircuitManager.instance.PositionToCell(End);

    [Export]
    private float width = 5;

    [Export]
    private Color color;

    public override void _Ready()
    {
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawLine(Start, End, color, width);
    }
}

using System;
using System.Collections.Generic;
using Godot;

public partial class Component : Node2D
{
    [Export]
    PackedScene pin;

    [Export]
    public Godot.Collections.Array<Vector2I> pinResources;

    [Export]
    public Godot.Collections.Array<Vector2I> occupiedCells;

    public List<Pin> pins = new List<Pin>();

    [Export]
    public ComponentComputer computer;

    public double I = 0;

    public double V = 0;

    // Values at intermediate timestep gamma.
    public double Vg = 0;
    public double Ig = 0;

    private int rotationSteps;

    public override void _Ready()
    {
        foreach (Vector2I p in pinResources)
        {
            Pin pObj = pin.Instantiate<Pin>();
            pObj.parent = this;
            AddChild(pObj);
            pObj.Position = (Vector2)p * CircuitManager.instance.gridSize;
            pins.Add(pObj);
        }
    }

    public void RotateSteps(int steps)
    {
        rotationSteps = Mathf.PosMod(rotationSteps + steps, 4);
        RotationDegrees = rotationSteps * 90;
    }

    public IEnumerable<Vector2I> CellsAt(Vector2I center)
    {
        foreach (Vector2I cell in occupiedCells)
        {
            yield return center + RotateCell(cell);
        }
    }

    private Vector2I RotateCell(Vector2I cell) =>
        rotationSteps switch
        {
            1 => new Vector2I(-cell.Y, cell.X),
            2 => -cell,
            3 => new Vector2I(cell.Y, -cell.X),
            _ => cell,
        };

    public override void _Process(double delta)
    {
        if (computer is CapacitorComponent)
        {
            GD.Print($"V:{V}, I:{I}");
        }
    }
}

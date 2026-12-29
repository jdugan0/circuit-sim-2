using System;
using System.Collections.Generic;
using Godot;

public partial class Component : Node2D
{
    [Export]
    PackedScene pin;

    public List<Pin> pins = new List<Pin>();

    [Export]
    public ComponentLayout layout;

    public double I = 0;

    public double V = 0;

    // Values at intermediate timestep gamma.
    public double Vg = 0;
    public double Ig = 0;
    public Vector2I? lastCell = null;

    private int rotationSteps;
    private int lastRotationSteps;

    public Area2D col = null;
    public Sprite2D sprite = null;
    public bool placed = false;

    public override void _Ready()
    {
        foreach (Vector2I p in layout.pinPositions)
        {
            Pin pObj = pin.Instantiate<Pin>();
            pObj.parent = this;
            AddChild(pObj);
            pObj.Position = (Vector2)p * CircuitManager.instance.gridSize;
            pins.Add(pObj);
        }
        if (layout.sprite != null)
        {
            sprite = new Sprite2D();
            sprite.Texture = layout.sprite;
            AddChild(sprite);
            sprite.GlobalPosition = GlobalPosition;
            sprite.Position += layout.sprite.GetSize() / 2 + layout.spriteOffset;
        }
        if (layout.col != null)
        {
            Area2D col = new Area2D();
            CollisionPolygon2D polygon2D = new CollisionPolygon2D();
            polygon2D.Polygon = layout.col;
            col.AddChild(polygon2D);
            AddChild(col);
            col.MouseEntered += () =>
            {
                CircuitManager.instance.mouseOverComponent = this;
            };
            col.MouseExited += () =>
            {
                if (CircuitManager.instance.mouseOverComponent == this)
                {
                    CircuitManager.instance.mouseOverComponent = null;
                }
            };
            col.GlobalPosition = GlobalPosition;
            if (sprite != null)
            {
                col.Position += layout.sprite.GetSize() / 2 + layout.spriteOffset;
            }
        }
    }

    public void RotateSteps(int steps)
    {
        rotationSteps = Mathf.PosMod(rotationSteps + steps, 4);
        RotationDegrees = rotationSteps * 90;
    }

    public void RememberPlacement(Vector2I cell)
    {
        lastCell = cell;
        lastRotationSteps = rotationSteps;
    }

    public void RestoreLastRotation() => RotateSteps(lastRotationSteps - rotationSteps);

    public IEnumerable<Vector2I> CellsAt(Vector2I center, Godot.Collections.Array<Vector2I> L)
    {
        foreach (Vector2I cell in L)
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
        if (layout.computer is CapacitorComponent)
        {
            GD.Print($"V:{V}, I:{I}");
        }
    }
}

using System;
using System.Linq;
using Godot;

[GlobalClass]
public partial class ComponentLayout : Resource
{
    [Export]
    public Godot.Collections.Array<Vector2I> pinPositions;

    [Export]
    public Godot.Collections.Array<Vector2I> occupiedCells;

    [Export]
    public Vector2 spriteOffset;

    [Export]
    public Texture2D sprite = null;

    [Export]
    public Vector2[] col = null;

    [Export]
    public ComponentComputer computer;

    public Rect2 GetBounds(float gridSize)
    {
        if (sprite != null)
        {
            return new Rect2(spriteOffset, sprite.GetSize());
        }
        if (pinPositions.Count == 0)
        {
            return new Rect2();
        }
        Rect2I cells = occupiedCells
            .Concat(pinPositions)
            .Select(cell => new Rect2I(cell, Vector2I.One))
            .Aggregate((a, b) => a.Merge(b));
        Vector2 topLeft = cells.Position - new Vector2(0.5f, 0.5f);
        return new Rect2(topLeft * gridSize, (Vector2)cells.Size * gridSize);
    }
}

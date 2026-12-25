using System;
using Godot;

[GlobalClass]
public partial class ComponentLayout : Resource
{
    [Export]
    public Godot.Collections.Array<Vector2I> pinPositions;

    [Export]
    public Godot.Collections.Array<Vector2I> occupiedCells;

    [Export]
    public Texture2D sprite;

    [Export]
    public ComponentComputer computer;
}

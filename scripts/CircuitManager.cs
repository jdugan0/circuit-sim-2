using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

public partial class CircuitManager : Node2D
{
    [Export]
    private Vector2 origin;

    [Export]
    public float gridSize;

    [Export]
    private Color gridColor = new Color(0.3f, 0.3f, 0.3f);

    [Export]
    private float gridLineWidth = 1.0f;

    private DisjointSet<Vector2I> nodes = new DisjointSet<Vector2I>();
    private DisjointSet<Vector2I> connected = new DisjointSet<Vector2I>();

    [Export]
    private PackedScene pin;

    [Export]
    private PackedScene wire;

    private List<Component> components = new();
    private List<Wire> wires = new List<Wire>();

    private Dictionary<Vector2I, Component> occupied = new Dictionary<Vector2I, Component>();
    private Dictionary<Vector2I, Pin> pins = new Dictionary<Vector2I, Pin>();

    private Dictionary<Vector2I, double> nodeVoltages = new();

    public static CircuitManager instance;

    public Component heldComponent = null;
    Wire heldWire = null;

    public Component mouseOverComponent = null;

    public VoltMeterManager currentVoltMeter = null;
    public Dictionary<Component, VoltMeterManager> metersPlus = new();
    public Dictionary<Component, VoltMeterManager> metersMinus = new();
    public List<VoltMeterManager> incompleteMeters = new();

    private bool MouseInView() => GetViewportRect().HasPoint(GetViewport().GetMousePosition());

    private bool CellInView(Vector2I cell) =>
        GetViewportRect().HasPoint(GetCanvasTransform() * CellToPosition(cell));

    public override void _Ready()
    {
        instance = this;
    }

    private void RemoveVoltMeterLead(Component c)
    {
        if (metersPlus.Remove(c, out VoltMeterManager meter))
            meter.plus = null;
        else if (metersMinus.Remove(c, out meter))
            meter.minus = null;
        else
            return;

        currentVoltMeter = meter;
        if (meter.plus == null && meter.minus == null)
            incompleteMeters.Remove(meter);
        else
            incompleteMeters.Add(meter);
    }

    public void HandleMeters()
    {
        foreach (VoltMeterManager meter in metersPlus.Values)
        {
            if (
                incompleteMeters.Contains(meter)
                || !nodeVoltages.ContainsKey(nodes.Find(PositionToCell(meter.plus.GlobalPosition)))
                || !nodeVoltages.ContainsKey(nodes.Find(PositionToCell(meter.minus.GlobalPosition)))
            )
            {
                continue;
            }
            double v =
                nodeVoltages[nodes.Find(PositionToCell(meter.plus.GlobalPosition))]
                - nodeVoltages[nodes.Find(PositionToCell(meter.minus.GlobalPosition))];
            GD.Print($"Voltage: {v}");
        }
        foreach (Component component in components)
        {
            if (component.layout.computer is Ammeter)
            {
                GD.Print($"Current: {component.I}");
            }
            else if (component.layout.computer is Ohmmeter ohmmeter)
            {
                GD.Print($"Resistance: {ohmmeter.Resistance(component)}");
            }
        }
    }

    public override void _Process(double delta)
    {
        HandleMeters();
        Vector2I mouseCell = PositionToCell(GetGlobalMousePosition());
        QueueRedraw();
        if (Input.IsActionJustPressed("delete"))
        {
            DeleteAtMouse(delta);
        }

        if (heldComponent != null)
        {
            if (Input.IsActionJustPressed("rotate_cw"))
            {
                heldComponent.RotateSteps(1);
            }
            if (Input.IsActionJustPressed("rotate_ccw"))
            {
                heldComponent.RotateSteps(-1);
            }
        }

        if (Input.IsActionJustReleased("click") && heldComponent != null)
        {
            PlaceComponent(heldComponent, delta);
            heldComponent = null;
        }
        if (MouseInView() && Input.IsActionJustPressed("click"))
        {
            Vector2 mousePos = GetGlobalMousePosition();
            Component hovered = HoveredComponent();
            Wire hitWire = hovered == null ? WireAt(mousePos) : null;
            if (hitWire != null)
            {
                if (
                    hitWire.Start.DistanceSquaredTo(mousePos)
                    < hitWire.End.DistanceSquaredTo(mousePos)
                )
                {
                    (hitWire.Start, hitWire.End) = (hitWire.End, hitWire.Start);
                }
                wires.Remove(hitWire);
                RecomputeDSU();
                heldWire = hitWire;
            }
            else if ((hovered ?? occupied.GetValueOrDefault(mouseCell)) is Component toMove)
            {
                toMove.Reparent(GetTree().Root);
                RemoveComponentNoFree(toMove);
                heldComponent = toMove;
                currentVoltMeter =
                    metersPlus.GetValueOrDefault(toMove)
                    ?? metersMinus.GetValueOrDefault(toMove)
                    ?? currentVoltMeter;
            }
            else
            {
                heldWire = wire.Instantiate<Wire>();
                heldWire.Start = CellToPosition(mouseCell);
                AddChild(heldWire);
            }
        }
        if (Input.IsActionPressed("click") && heldWire != null)
        {
            heldWire.End = heldWire.GetGlobalMousePosition();
            heldWire.QueueRedraw();
        }
        if (Input.IsActionJustReleased("click") && heldComponent == null && heldWire != null)
        {
            if (
                MouseInView()
                && heldWire.StartCell != mouseCell
                // && nodes.Find(heldWire.StartCell) != nodes.Find(mouseCell)
                && !occupied.ContainsKey(heldWire.EndCell)
            )
            {
                AddWire();
            }
            else
            {
                heldWire.QueueFree();
                heldWire = null;
            }
        }
    }

    public void AddWire()
    {
        heldWire.End = CellToPosition(PositionToCell(GetGlobalMousePosition()));
        heldWire.QueueRedraw();
        wires.Add(heldWire);
        SplitAtPins(heldWire);
        RecomputeDSU();
        heldWire = null;
    }

    private void SplitAtPins(Wire segment)
    {
        Vector2I endCell = segment.EndCell;
        Vector2I span = endCell - segment.StartCell;
        if (span.X != 0 && span.Y != 0)
            return;

        Vector2I step = span.Sign();
        for (Vector2I cell = segment.StartCell + step; cell != endCell; cell += step)
        {
            if (!pins.ContainsKey(cell))
                continue;

            Wire remainder = wire.Instantiate<Wire>();
            remainder.Start = CellToPosition(cell);
            remainder.End = segment.End;
            segment.End = remainder.Start;
            AddChild(remainder);
            wires.Add(remainder);
            segment = remainder;
        }
    }

    private class Island
    {
        public readonly List<Component> Comps = new();
        public readonly List<Vector2I> Nodes = new();
        public readonly Dictionary<Vector2I, int> Index = new();
        public int VSourceCount;

        public int NumNodes => Nodes.Count - 1;
        public int Size => NumNodes + VSourceCount;
    }

    private Vector2I NodeRoot(Vector2I cell) => nodes.Find(cell);

    private Vector2I IslandKey(Vector2I cell) => connected.Find(nodes.Find(cell));

    public void Solve(double delta)
    {
        nodeVoltages.Clear();
        Dictionary<Vector2I, Island> islands = new();

        Island IslandFor(Vector2I key)
        {
            if (!islands.TryGetValue(key, out var island))
            {
                island = new Island();
                islands[key] = island;
            }
            return island;
        }
        foreach (var node in nodes.Roots())
        {
            var island = IslandFor(connected.Find(node));
            island.Index[node] = island.Nodes.Count - 1;
            island.Nodes.Add(node);
        }

        foreach (Component comp in components)
        {
            if (comp.pins.Count == 0)
            {
                continue;
            }
            var island = IslandFor(IslandKey(comp.pins[0].Cell));
            island.Comps.Add(comp);
            if (comp.layout.computer.IsVSource)
                island.VSourceCount++;
        }
        foreach (var island in islands.Values)
        {
            if (island.Comps.Count == 0)
                continue;

            var A = Matrix<double>.Build.Dense(island.Size, island.Size);
            Vector<double> b = Vector<double>.Build.Dense(island.Size);
            void Compute(int stage)
            {
                int vSourceIndex = 0;
                foreach (var comp in island.Comps)
                {
                    comp.layout.computer.Stamp(
                        A,
                        b,
                        island.Index,
                        comp.pins,
                        nodes,
                        island.NumNodes,
                        island.VSourceCount,
                        vSourceIndex,
                        comp,
                        delta,
                        stage
                    );
                    if (comp.layout.computer.IsVSource)
                        vSourceIndex++;
                }

                var x = A.Solve(b);
                nodeVoltages[island.Nodes[0]] = 0;
                foreach (var node in island.Nodes)
                {
                    int i = island.Index[node];
                    if (i >= 0)
                    {
                        nodeVoltages[node] = x[i];
                    }
                }
                int vs = 0;
                foreach (var comp in island.Comps)
                {
                    (stage == 0 ? ref comp.Ig : ref comp.I) = comp.layout.computer.ComputeCurrent(
                        x,
                        comp.pins,
                        nodes,
                        nodeVoltages,
                        island.NumNodes,
                        vs,
                        comp,
                        delta,
                        stage
                    );
                    (stage == 0 ? ref comp.Vg : ref comp.V) = comp.layout.computer.ComputeVoltage(
                        comp.pins,
                        nodes,
                        nodeVoltages
                    );
                    if (comp.layout.computer.IsVSource)
                        vs++;
                }
            }
            Compute(0);
            A.Clear();
            b.Clear();
            Compute(1);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (heldComponent != null)
        {
            heldComponent.GlobalPosition = heldComponent.GetGlobalMousePosition();
        }
        Solve(delta);
    }

    public void RecomputeDSU()
    {
        nodes.Clear();
        foreach (Wire w in wires)
        {
            nodes.Union(w.StartCell, w.EndCell);
        }
        connected.Clear();
        foreach (Component comp in components)
        {
            if (comp.pins.Count == 0)
            {
                continue;
            }
            Vector2I start = NodeRoot(comp.pins[0].Cell);
            foreach (Pin p in comp.pins)
            {
                Vector2I node = NodeRoot(p.Cell);
                if (node != start)
                {
                    connected.Union(node, start);
                }
            }
        }
    }

    public Vector2I PositionToCell(Vector2 worldPosition)
    {
        Vector2 local = (worldPosition - origin) / gridSize + new Vector2(0.5f, 0.5f);
        return new Vector2I(Mathf.RoundToInt(local.X), Mathf.RoundToInt(local.Y));
    }

    public Vector2 CellToPosition(Vector2I g)
    {
        return new Vector2(g.X - 0.5f, g.Y - 0.5f) * gridSize + origin;
    }

    public void PlaceComponent(Component c, double delta)
    {
        if (!MouseInView())
        {
            RemoveVoltMeterLead(c);
            c.QueueFree();
            return;
        }
        Vector2I cell = PositionToCell(GetGlobalMousePosition());
        IEnumerable<Vector2I> targetCells = c.CellsAt(cell, c.layout.pinPositions)
            .Concat(c.CellsAt(cell, c.layout.occupiedCells));
        foreach (Vector2I target in targetCells)
        {
            if (!CellInView(target))
            {
                c.QueueFree();
                return;
            }
            if (occupied.ContainsKey(target) || pins.ContainsKey(target))
            {
                if (!c.lastCell.HasValue)
                {
                    c.QueueFree();
                    return;
                }
                cell = c.lastCell.Value;
                c.RestoreLastRotation();
                break;
            }
        }
        components.Add(c);
        c.GlobalPosition = CellToPosition(cell);
        foreach (Vector2I occupiedCell in c.CellsAt(cell, c.layout.occupiedCells))
        {
            occupied.Add(occupiedCell, c);
        }
        foreach (Pin pin in c.pins)
        {
            pins.Add(pin.Cell, pin);
        }
        c.RememberPlacement(cell);
        c.Reparent(this, true);
        c.placed = true;
        RecomputeDSU();
    }

    private Component HoveredComponent() =>
        IsInstanceValid(mouseOverComponent)
        && mouseOverComponent.placed
        && mouseOverComponent != heldComponent
            ? mouseOverComponent
            : null;

    public void DeleteAtMouse(double delta)
    {
        Component hovered = HoveredComponent();
        if (hovered != null)
        {
            RemoveComponent(hovered);
            return;
        }

        Vector2 mousePos = GetGlobalMousePosition();
        Vector2I cell = PositionToCell(mousePos);

        if (occupied.TryGetValue(cell, out Component body))
        {
            RemoveComponent(body);
            return;
        }

        Wire hitWire = WireAt(mousePos);
        if (hitWire != null)
        {
            RemoveWire(hitWire);
            return;
        }

        if (pins.TryGetValue(cell, out Pin pin) && pin.parent != null)
        {
            RemoveComponent(pin.parent);
        }
    }

    private Wire WireAt(Vector2 worldPos)
    {
        float threshold = gridSize * 0.3f;
        Wire best = null;
        float bestDist = threshold;
        foreach (Wire w in wires)
        {
            Vector2 a = CellToPosition(w.StartCell);
            Vector2 b = CellToPosition(w.EndCell);
            Vector2 closest = Geometry2D.GetClosestPointToSegment(worldPos, a, b);
            float dist = worldPos.DistanceTo(closest);
            if (dist <= bestDist)
            {
                bestDist = dist;
                best = w;
            }
        }
        return best;
    }

    public void RemoveComponent(Component c)
    {
        RemoveComponentNoFree(c);
        RemoveVoltMeterLead(c);
        c.QueueFree();
    }

    public void RemoveComponentNoFree(Component c)
    {
        components.Remove(c);
        foreach (Pin pin in c.pins)
        {
            Vector2I pinCell = pin.Cell;
            if (pins.TryGetValue(pinCell, out Pin existing) && existing == pin)
            {
                pins.Remove(pinCell);
            }
        }
        Vector2I bodyCell = PositionToCell(c.GlobalPosition);
        foreach (Vector2I occupiedCell in c.CellsAt(bodyCell, c.layout.occupiedCells))
        {
            occupied.Remove(occupiedCell);
        }
        RecomputeDSU();
    }

    public void RemoveWire(Wire w)
    {
        wires.Remove(w);
        w.QueueFree();
        RecomputeDSU();
    }

    public override void _Draw()
    {
        if (gridSize <= 0f)
            return;

        Transform2D screenToWorld = GetViewportTransform().AffineInverse();
        Rect2 screen = GetViewportRect();
        Rect2 view = new Rect2(screenToWorld * screen.Position, Vector2.Zero).Expand(
            screenToWorld * (screen.Position + screen.Size)
        );
        float startX = origin.X + Mathf.Floor((view.Position.X - origin.X) / gridSize) * gridSize;
        float startY = origin.Y + Mathf.Floor((view.Position.Y - origin.Y) / gridSize) * gridSize;
        float endX = view.Position.X + view.Size.X;
        float endY = view.Position.Y + view.Size.Y;
        for (float x = startX; x <= endX; x += gridSize)
        {
            DrawLine(
                new Vector2(x, view.Position.Y),
                new Vector2(x, endY),
                gridColor,
                gridLineWidth
            );
        }
        for (float y = startY; y <= endY; y += gridSize)
        {
            DrawLine(
                new Vector2(view.Position.X, y),
                new Vector2(endX, y),
                gridColor,
                gridLineWidth
            );
        }
    }
}

using System;
using System.Numerics;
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
        if (layout.computer is VoltMeter v)
        {
            var incompleteMeters = CircuitManager.instance.incompleteMeters;
            if (!incompleteMeters.Contains(CircuitManager.instance.currentVoltMeter))
            {
                if (incompleteMeters.Count == 0)
                {
                    incompleteMeters.Add(new VoltMeterManager());
                }
                CircuitManager.instance.currentVoltMeter = incompleteMeters[0];
            }
            bool minus = v.minus;
            VoltMeterManager meter = CircuitManager.instance.currentVoltMeter;
            ref Component curr = ref (v.minus ? ref meter.minus : ref meter.plus);
            ref Component other = ref (v.minus ? ref meter.plus : ref meter.minus);

            if (!IsInstanceValid(curr))
            {
                curr = c;
                if (v.minus)
                    CircuitManager.instance.metersMinus[c] = meter;
                else
                    CircuitManager.instance.metersPlus[c] = meter;
            }
            else
            {
                c.QueueFree();
                return;
            }
            if (IsInstanceValid(other))
            {
                CircuitManager.instance.currentVoltMeter = null;
                incompleteMeters.Remove(meter);
            }
        }

        AddChild(c);
        c.GlobalPosition = GetGlobalMousePosition();
        CircuitManager.instance.heldComponent = c;
    }
}

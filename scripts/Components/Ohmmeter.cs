using System;
using System.Collections.Generic;
using Godot;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

[GlobalClass]
public partial class Ohmmeter : ComponentComputer
{
    private const double OpenCircuitCurrent = 1e-12;

    [Export]
    public double TestVoltage = 1.0;

    [Export]
    public double InternalR = 1000.0;

    public override void Stamp(
        Matrix<double> A,
        Vector<double> b,
        Dictionary<Vector2I, int> nodeIndex,
        List<Pin> pins,
        DisjointSet<Vector2I> nodes,
        int n,
        int m,
        int vSourceIndex,
        Component state,
        double delta,
        int stage
    )
    {
        var n1 = nodeIndex[nodes.Find(pins[0].Cell)];
        var n2 = nodeIndex[nodes.Find(pins[1].Cell)];
        double g = 1.0 / InternalR;
        double testCurrent = TestVoltage * g;
        if (n1 >= 0)
        {
            A[n1, n1] += g;
            b[n1] += testCurrent;
        }
        if (n2 >= 0)
        {
            A[n2, n2] += g;
            b[n2] -= testCurrent;
        }
        if (n1 >= 0 && n2 >= 0)
        {
            A[n1, n2] -= g;
            A[n2, n1] -= g;
        }
    }

    public override double ComputeVoltage(
        List<Pin> pins,
        DisjointSet<Vector2I> nodes,
        Dictionary<Vector2I, double> nodeVoltages
    )
    {
        return nodeVoltages[nodes.Find(pins[0].Cell)] - nodeVoltages[nodes.Find(pins[1].Cell)];
    }

    public override double ComputeCurrent(
        Vector<double> x,
        List<Pin> pins,
        DisjointSet<Vector2I> nodes,
        Dictionary<Vector2I, double> nodeVoltages,
        int n,
        int vSourceIndex,
        Component state,
        double delta,
        int stage
    )
    {
        return (ComputeVoltage(pins, nodes, nodeVoltages) - TestVoltage) / InternalR;
    }

    public double Resistance(Component state)
    {
        if (Math.Abs(state.I) < OpenCircuitCurrent)
            return double.PositiveInfinity;

        double r = -state.V / state.I;
        return r < 0 ? double.NaN : r;
    }
}

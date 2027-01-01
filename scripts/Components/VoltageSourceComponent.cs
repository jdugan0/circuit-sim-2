using System;
using System.Collections.Generic;
using Godot;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

[GlobalClass]
public partial class VoltageSourceComponent : ComponentComputer
{
    public override bool IsVSource => true;

    [Export]
    public double V;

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
        var pos = nodeIndex[nodes.Find(pins[0].Cell)];
        var neg = nodeIndex[nodes.Find(pins[1].Cell)];
        int row = n + vSourceIndex;
        if (pos >= 0)
        {
            A[pos, row] += 1;
            A[row, pos] += 1;
        }
        if (neg >= 0)
        {
            A[neg, row] -= 1;
            A[row, neg] -= 1;
        }
        A[row, row] -= 1e-4;
        b[row] = V;
    }

    public override double ComputeVoltage(
        List<Pin> pins,
        DisjointSet<Vector2I> nodes,
        Dictionary<Vector2I, double> nodeVoltages
    )
    {
        var pos = nodeVoltages[nodes.Find(pins[0].Cell)];
        var neg = nodeVoltages[nodes.Find(pins[1].Cell)];
        return pos - neg;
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
        return x[n + vSourceIndex];
    }
}

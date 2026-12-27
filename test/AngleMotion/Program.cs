using System;
using RanchPlus;

static class Program
{
    private static void Equal(float expected, float actual)
    {
        if (Math.Abs(expected - actual) > 0.0001f)
            throw new Exception($"Expected {expected}, got {actual}");
    }

    private static void Main()
    {
        Equal(20f, AngleMotion.Delta(350f, 10f));
        Equal(-20f, AngleMotion.Delta(10f, 350f));
        Equal(180f, AngleMotion.Delta(0f, -180f));
        Equal(355f, AngleMotion.MoveTowards(350f, 10f, 5f));
        Equal(5f, AngleMotion.MoveTowards(10f, 350f, 5f));
        Equal(10f, AngleMotion.MoveTowards(350f, 10f, 21f));
        Equal(370f, AngleMotion.MoveTowards(350f, 10f, 20f));
        Equal(45f, AngleMotion.MoveTowards(45f, 90f, 0f));
        Equal(180f, AngleMotion.MoveTowards(0f, -180f, 180f));
        Equal(0f, AngleMotion.Delta(370f, 10f));
        Console.WriteLine("Angle motion checks passed");
    }
}

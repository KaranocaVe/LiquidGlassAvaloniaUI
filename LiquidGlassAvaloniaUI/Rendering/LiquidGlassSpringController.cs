using System;

namespace LiquidGlassAvaloniaUI.Rendering;

/// <summary>
/// Unconditionally stable sub-stepped 2nd-order spring oscillator for liquid glass
/// press/drag deformation and velocity-driven squash/stretch animation.
/// </summary>
internal struct SpringScalar
{
    public double Value;
    public double Velocity;
    public double Target;

    private readonly double _stiffness;
    private readonly double _damping;
    private readonly double _epsilon;

    public SpringScalar(double stiffness, double dampingRatio, double epsilon = 0.001)
    {
        _stiffness = stiffness;
        _damping = 2.0 * dampingRatio * Math.Sqrt(stiffness);
        _epsilon = epsilon;
    }

    public void Snap(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0.0;
    }

    /// <summary>
    /// Advances the spring by <paramref name="dt"/> seconds. Returns true while still in motion.
    /// </summary>
    public bool Step(double dt)
    {
        dt = Math.Clamp(dt, 0.0, 0.05);
        if (dt <= 0.0)
            return !IsSettled();

        // Sub-step to <= 4ms so stiff springs remain rock-solid on 30Hz/60Hz/120Hz displays.
        const double maxStep = 0.004;
        int steps = Math.Max(1, (int)Math.Ceiling(dt / maxStep));
        double h = dt / steps;

        for (int i = 0; i < steps; i++)
        {
            double a = -_stiffness * (Value - Target) - _damping * Velocity;
            Velocity += a * h;
            Value += Velocity * h;
        }

        if (IsSettled())
        {
            Value = Target;
            Velocity = 0.0;
            return false;
        }

        return true;
    }

    public readonly bool IsSettled() =>
        Math.Abs(Value - Target) <= _epsilon && Math.Abs(Velocity) <= _epsilon;
}

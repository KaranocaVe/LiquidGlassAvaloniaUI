using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;

namespace LiquidGlassAvaloniaUI.Geometry;

/// <summary>
/// Apple-style G² curvature-continuous rounded rectangle geometry, matching
/// iyinchao/liquid-glass-studio's smoothShapeUtils.ts and contourUtils.ts.
/// </summary>
public static class ContinuousCornerMath
{
    public const int MaxContourPoints = 128;

    public readonly record struct CornerTransition(float B, float C, float D, float ExtraExtent)
    {
        public static CornerTransition Zero => new(0f, 0f, 0f, 0f);
        public float[] ToFloat4() => [B, C, D, ExtraExtent];
    }

    public readonly record struct ContourData(float[] Points, int Count, float ArcRate);

    private readonly record struct Sample(double X, double Y, double Length);
    private readonly record struct Piece(int A, int B, int Split, double Error);

    /// <summary>
    /// Unit-radius cubic curvature transition: P0=(0,0), P1=(2b,0), P2=(3b,0), P3=(3b+c,d).
    /// Curvature starts at 0 on the straight edge and ends at 1 where it meets the unit circle.
    /// </summary>
    private static CornerTransition ComputeTransition(double angle)
    {
        if (angle < 0.0001)
            return CornerTransition.Zero;

        double sine = Math.Sin(angle);
        double halfSin = Math.Sin(angle * 0.5);
        double d = 2.0 * halfSin * halfSin;
        double c = d / Math.Tan(angle);
        double b = 3.0 * d * d / (2.0 * sine * sine * sine);
        return new CornerTransition((float)b, (float)c, (float)d, (float)(3.0 * b + c - sine));
    }

    private static CornerTransition FitTransition(double smoothing, double available)
    {
        double low = 0.0;
        double high = Math.Clamp(smoothing, 0.0, 1.0) * (Math.PI * 0.25);
        if (ComputeTransition(high).ExtraExtent <= available)
            return ComputeTransition(high);

        for (int i = 0; i < 32; i++)
        {
            double mid = (low + high) * 0.5;
            if (ComputeTransition(mid).ExtraExtent > available)
                high = mid;
            else
                low = mid;
        }

        return ComputeTransition(low);
    }

    public static (CornerTransition Horizontal, CornerTransition Vertical) BuildSmoothCorners(
        double width,
        double height,
        double radius,
        double smoothing)
    {
        double r = ClampRadius(width, height, radius);
        if (r <= 1e-6 || smoothing <= 1e-6)
            return (CornerTransition.Zero, CornerTransition.Zero);

        double availH = Math.Max(0.0, (width * 0.5) / r - 1.0);
        double availV = Math.Max(0.0, (height * 0.5) / r - 1.0);
        return (FitTransition(smoothing, availH), FitTransition(smoothing, availV));
    }

    public static double ClampRadius(double width, double height, double radius)
    {
        if (double.IsNaN(radius) || radius <= 0.0)
            return 0.0;
        double maxR = Math.Max(0.0, Math.Min(width, height) * 0.5);
        return double.IsInfinity(radius) ? maxR : Math.Min(radius, maxR);
    }

    private static (double X, double Y) EvaluateTransition(double t, CornerTransition k)
    {
        double t2 = t * t;
        double t3 = t2 * t;
        return (k.B * (6.0 * t - 3.0 * t2) + k.C * t3, k.D * t3);
    }

    /// <summary>
    /// Samples the first quadrant counter-clockwise from right midpoint (w/2, 0) to top midpoint (0, h/2).
    /// </summary>
    public static List<(double X, double Y)> SampleSmoothQuarter(
        double width,
        double height,
        double radius,
        double smoothing,
        int segmentsPerPiece = 48)
    {
        double r = ClampRadius(width, height, radius);
        double w = width * 0.5;
        double h = height * 0.5;
        if (r <= 1e-6)
            return [(w, 0.0), (w, h), (0.0, h)];

        var (top, side) = BuildSmoothCorners(width, height, r, smoothing);
        var pts = new List<(double X, double Y)>(segmentsPerPiece * 3 + 8)
        {
            (w, 0.0),
            (w, Math.Max(0.0, h - r * (1.0 + side.ExtraExtent)))
        };

        if (side.D > 0f)
        {
            for (int i = 1; i <= segmentsPerPiece; i++)
            {
                var (x, y) = EvaluateTransition((double)i / segmentsPerPiece, side);
                pts.Add((w - r * y, h - r * (1.0 + side.ExtraExtent) + r * x));
            }
        }

        double from = side.D > 0f ? Math.Atan2(side.D, side.C) : 0.0;
        double to = Math.PI * 0.5 - (top.D > 0f ? Math.Atan2(top.D, top.C) : 0.0);
        for (int i = 0; i <= segmentsPerPiece; i++)
        {
            double angle = from + (to - from) * i / segmentsPerPiece;
            pts.Add((w - r + r * Math.Cos(angle), h - r + r * Math.Sin(angle)));
        }

        if (top.D > 0f)
        {
            for (int i = segmentsPerPiece - 1; i >= 0; i--)
            {
                var (x, y) = EvaluateTransition((double)i / segmentsPerPiece, top);
                pts.Add((w - r * (1.0 + top.ExtraExtent) + r * x, h - r * y));
            }
        }

        pts.Add((0.0, h));
        return pts;
    }

    /// <summary>
    /// Builds the adaptive local-space perimeter contour (up to 128 points) used by the dark-edge shader pass.
    /// </summary>
    public static ContourData BuildRectangleContour(
        double width,
        double height,
        double radius,
        double smoothing)
    {
        if (width <= 1e-4 || height <= 1e-4)
            return new ContourData(new float[MaxContourPoints * 4], 0, 0.01f);

        double halfWidth = width * 0.5;
        var samples = new List<Sample>(256) { new(halfWidth, 0.0, 0.0) };
        foreach (var (x, y) in SampleSmoothQuarter(width, height, radius, smoothing, segmentsPerPiece: 64))
        {
            var prev = samples[^1];
            double dist = double.Hypot(x - prev.X, y - prev.Y);
            if (dist > 1e-6)
                samples.Add(new Sample(x, y, prev.Length + dist));
        }

        double quarterLen = samples[^1].Length;
        if (quarterLen <= 1e-6)
            return new ContourData(new float[MaxContourPoints * 4], 0, 0.01f);

        Piece Fit(int a, int b)
        {
            var start = samples[a];
            var end = samples[b];
            double span = end.Length - start.Length;
            double error = 0.0;
            int split = a;
            for (int i = a + 1; i < b; i++)
            {
                var p = samples[i];
                double t = span > 1e-9 ? (p.Length - start.Length) / span : 0.0;
                double dev = double.Hypot(
                    p.X - start.X - (end.X - start.X) * t,
                    p.Y - start.Y - (end.Y - start.Y) * t);
                if (dev > error)
                {
                    error = dev;
                    split = i;
                }
            }
            return new Piece(a, b, split, error);
        }

        var pieces = new List<Piece> { Fit(0, samples.Count - 1) };
        while (pieces.Count < MaxContourPoints / 4)
        {
            int worst = -1;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i].Error > 0.1 && (worst < 0 || pieces[i].Error > pieces[worst].Error))
                    worst = i;
            }
            if (worst < 0)
                break;

            var p = pieces[worst];
            pieces.RemoveAt(worst);
            pieces.Insert(worst, Fit(p.Split, p.B));
            pieces.Insert(worst, Fit(p.A, p.Split));
        }

        var quarter = new List<Sample>(pieces.Count + 1);
        foreach (var p in pieces)
            quarter.Add(samples[p.A]);
        quarter.Add(samples[^1]);

        var points = new float[MaxContourPoints * 4];
        int segCount = quarter.Count - 1;
        int count = 0;
        float arcRate = (float)(1.0 / quarterLen);

        void Write(double x, double y, double len)
        {
            if (count >= MaxContourPoints)
                return;
            points[count * 4 + 0] = (float)x;
            points[count * 4 + 1] = (float)y;
            points[count * 4 + 2] = (float)(len / (4.0 * quarterLen));
            points[count * 4 + 3] = arcRate;
            count++;
        }

        for (int i = 0; i < segCount; i++) Write(quarter[i].X, quarter[i].Y, quarter[i].Length);
        for (int i = segCount; i > 0; i--) Write(-quarter[i].X, quarter[i].Y, 2.0 * quarterLen - quarter[i].Length);
        for (int i = 0; i < segCount; i++) Write(-quarter[i].X, -quarter[i].Y, 2.0 * quarterLen + quarter[i].Length);
        for (int i = segCount; i > 0; i--) Write(quarter[i].X, -quarter[i].Y, 4.0 * quarterLen - quarter[i].Length);

        return new ContourData(points, count, arcRate);
    }

    /// <summary>
    /// Builds an exact Avalonia <see cref="StreamGeometry"/> for content clipping so child visuals
    /// follow the exact G² continuous corner contour (not a circular Border approximation).
    /// </summary>
    public static Avalonia.Media.Geometry BuildClipGeometry(
        double width,
        double height,
        double radius,
        double smoothing)
    {
        var geometry = new StreamGeometry();
        if (width <= 0 || height <= 0)
            return geometry;

        double r = ClampRadius(width, height, radius);
        if (r <= 1e-6)
        {
            using var ctxRect = geometry.Open();
            ctxRect.BeginFigure(new Point(0, 0), true);
            ctxRect.LineTo(new Point(width, 0));
            ctxRect.LineTo(new Point(width, height));
            ctxRect.LineTo(new Point(0, height));
            ctxRect.EndFigure(true);
            return geometry;
        }

        // Sample smooth quarter around origin (0,0), mirror to all 4 quadrants around (w/2, h/2).
        var q = SampleSmoothQuarter(width, height, r, smoothing, segmentsPerPiece: 16);
        double cx = width * 0.5;
        double cy = height * 0.5;

        using var ctx = geometry.Open();
        ctx.BeginFigure(new Point(cx + q[0].X, cy - q[0].Y), true);
        // Q1: right -> top
        for (int i = 1; i < q.Count; i++)
            ctx.LineTo(new Point(cx + q[i].X, cy - q[i].Y));
        // Q2: top -> left
        for (int i = q.Count - 2; i >= 0; i--)
            ctx.LineTo(new Point(cx - q[i].X, cy - q[i].Y));
        // Q3: left -> bottom
        for (int i = 1; i < q.Count; i++)
            ctx.LineTo(new Point(cx - q[i].X, cy + q[i].Y));
        // Q4: bottom -> right
        for (int i = q.Count - 2; i >= 1; i--)
            ctx.LineTo(new Point(cx + q[i].X, cy + q[i].Y));
        ctx.EndFigure(true);

        return geometry;
    }

    /// <summary>
    /// True if the shape is geometrically an exact circle (equal width/height and full radius).
    /// </summary>
    public static bool IsExactCircle(double width, double height, double radius)
    {
        if (width <= 0 || height <= 0)
            return false;
        double r = ClampRadius(width, height, radius);
        return Math.Abs(width - height) <= 0.25 && Math.Abs(r - width * 0.5) <= 0.25;
    }
}

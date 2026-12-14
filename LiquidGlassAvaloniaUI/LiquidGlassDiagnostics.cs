using System.Threading;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Snapshot of lightweight rendering diagnostics collected by LiquidGlassAvaloniaUI v2.
/// </summary>
public readonly record struct LiquidGlassDiagnosticsSnapshot(
    long GlassDraws,
    long ShadowDraws,
    long GpuSnapshots,
    long CpuSnapshots,
    long BlurBypassed,
    long BlurGaussianPasses,
    long BlurKawasePasses,
    double LastTotalRenderMs,
    double LastSnapshotMs,
    double LastBlurMs,
    double LastCompositeMs);

/// <summary>
/// Thread-safe, zero-allocation rendering diagnostics for profiling and tests.
/// </summary>
public static class LiquidGlassDiagnostics
{
    private static long s_glassDraws;
    private static long s_shadowDraws;
    private static long s_gpuSnapshots;
    private static long s_cpuSnapshots;
    private static long s_blurBypassed;
    private static long s_blurGaussianPasses;
    private static long s_blurKawasePasses;
    private static long s_lastTotalRenderBits;
    private static long s_lastSnapshotBits;
    private static long s_lastBlurBits;
    private static long s_lastCompositeBits;

    public static LiquidGlassDiagnosticsSnapshot Snapshot => new(
        Volatile.Read(ref s_glassDraws),
        Volatile.Read(ref s_shadowDraws),
        Volatile.Read(ref s_gpuSnapshots),
        Volatile.Read(ref s_cpuSnapshots),
        Volatile.Read(ref s_blurBypassed),
        Volatile.Read(ref s_blurGaussianPasses),
        Volatile.Read(ref s_blurKawasePasses),
        System.BitConverter.Int64BitsToDouble(Volatile.Read(ref s_lastTotalRenderBits)),
        System.BitConverter.Int64BitsToDouble(Volatile.Read(ref s_lastSnapshotBits)),
        System.BitConverter.Int64BitsToDouble(Volatile.Read(ref s_lastBlurBits)),
        System.BitConverter.Int64BitsToDouble(Volatile.Read(ref s_lastCompositeBits)));

    public static void Reset()
    {
        Interlocked.Exchange(ref s_glassDraws, 0);
        Interlocked.Exchange(ref s_shadowDraws, 0);
        Interlocked.Exchange(ref s_gpuSnapshots, 0);
        Interlocked.Exchange(ref s_cpuSnapshots, 0);
        Interlocked.Exchange(ref s_blurBypassed, 0);
        Interlocked.Exchange(ref s_blurGaussianPasses, 0);
        Interlocked.Exchange(ref s_blurKawasePasses, 0);
        Volatile.Write(ref s_lastTotalRenderBits, 0);
        Volatile.Write(ref s_lastSnapshotBits, 0);
        Volatile.Write(ref s_lastBlurBits, 0);
        Volatile.Write(ref s_lastCompositeBits, 0);
    }

    internal static void RecordShadowDraw() => Interlocked.Increment(ref s_shadowDraws);
    internal static void RecordGlassDraw() => Interlocked.Increment(ref s_glassDraws);
    internal static void RecordGpuSnapshot() => Interlocked.Increment(ref s_gpuSnapshots);
    internal static void RecordCpuSnapshot() => Interlocked.Increment(ref s_cpuSnapshots);
    internal static void RecordBlurBypassed() => Interlocked.Increment(ref s_blurBypassed);
    internal static void RecordBlurGaussian() => Interlocked.Increment(ref s_blurGaussianPasses);
    internal static void RecordBlurKawase() => Interlocked.Increment(ref s_blurKawasePasses);

    internal static void RecordTimings(double totalMs, double snapshotMs, double blurMs, double compositeMs)
    {
        Volatile.Write(ref s_lastTotalRenderBits, System.BitConverter.DoubleToInt64Bits(totalMs));
        Volatile.Write(ref s_lastSnapshotBits, System.BitConverter.DoubleToInt64Bits(snapshotMs));
        Volatile.Write(ref s_lastBlurBits, System.BitConverter.DoubleToInt64Bits(blurMs));
        Volatile.Write(ref s_lastCompositeBits, System.BitConverter.DoubleToInt64Bits(compositeMs));
    }
}

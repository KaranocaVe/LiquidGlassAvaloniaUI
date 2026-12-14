using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Platform;
using SkiaSharp;

namespace LiquidGlassAvaloniaUI.Rendering;

/// <summary>
/// Thread-safe lazy loader and compiler for all embedded Liquid Glass SkSL shaders.
/// </summary>
internal static class LiquidGlassShaderRegistry
{
    private const string ShaderBaseUri = "avares://LiquidGlassAvaloniaUI/Assets/Shaders/";

    private static readonly object s_lock = new();
    private static bool s_initialized;
    private static SKRuntimeEffect? s_shadow;
    private static SKRuntimeEffect? s_single;
    private static SKRuntimeEffect? s_group;
    private static SKRuntimeEffect? s_kawaseDown;
    private static SKRuntimeEffect? s_kawaseUp;
    private static SKRuntimeEffect? s_chrome;
    private static SKRuntimeEffect? s_lens;
    private static SKRuntimeEffect? s_contentWarp;
    private static string? s_lastErrors;

    public static SKRuntimeEffect? Shadow { get { EnsureLoaded(); return s_shadow; } }
    public static SKRuntimeEffect? Single { get { EnsureLoaded(); return s_single; } }
    public static SKRuntimeEffect? Group { get { EnsureLoaded(); return s_group; } }
    public static SKRuntimeEffect? KawaseDown { get { EnsureLoaded(); return s_kawaseDown; } }
    public static SKRuntimeEffect? KawaseUp { get { EnsureLoaded(); return s_kawaseUp; } }
    public static SKRuntimeEffect? Chrome { get { EnsureLoaded(); return s_chrome; } }
    public static SKRuntimeEffect? Lens { get { EnsureLoaded(); return s_lens; } }
    public static SKRuntimeEffect? ContentWarp { get { EnsureLoaded(); return s_contentWarp; } }
    public static string? CompilationErrors { get { EnsureLoaded(); return s_lastErrors; } }

    public static void EnsureLoaded()
    {
        if (s_initialized)
            return;

        lock (s_lock)
        {
            if (s_initialized)
                return;

            var errors = new List<string>();
            s_shadow = Compile("LiquidGlassShadow.sksl", errors);
            s_single = Compile("LiquidGlassSingle.sksl", errors);
            s_group = Compile("LiquidGlassGroup.sksl", errors);
            s_kawaseDown = Compile("KawaseDown.sksl", errors);
            s_kawaseUp = Compile("KawaseUp.sksl", errors);
            s_chrome = Compile("LiquidGlassChrome.sksl", errors);
            s_lens = Compile("LiquidGlassLens.sksl", errors);
            s_contentWarp = Compile("LiquidGlassContentWarp.sksl", errors);
            s_lastErrors = errors.Count > 0 ? string.Join(" | ", errors) : null;
            s_initialized = true;
        }
    }

    private static SKRuntimeEffect? Compile(string fileName, List<string> errors)
    {
        try
        {
            var uri = new Uri(ShaderBaseUri + fileName);
            using Stream stream = AssetLoader.Open(uri);
            using var reader = new StreamReader(stream);
            string code = reader.ReadToEnd();

            var effect = SKRuntimeEffect.CreateShader(code, out string? errorText);
            if (effect is null)
                errors.Add($"{fileName}: {errorText}");
            return effect;
        }
        catch (Exception ex)
        {
            errors.Add($"{fileName}: {ex.Message}");
            return null;
        }
    }
}

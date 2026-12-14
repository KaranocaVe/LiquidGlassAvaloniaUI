# LiquidGlassAvaloniaUI

[![CI](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/actions/workflows/ci.yml/badge.svg)](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/actions/workflows/ci.yml)

Physically-based Apple Liquid Glass controls for **AvaloniaUI 12.2+** (`Avalonia.Skia` + `SkiaSharp 3.119+`).

v2 is a ground-up redesign implementing [iyinchao/liquid-glass-studio](https://github.com/iyinchao/liquid-glass-studio)'s optical model 1:1 on Avalonia 12.2's compositor backdrop pipeline:

- **Exact Apple G² continuous corners** — cubic curvature transitions (`CornerSmoothing`, `0..1`) in both SDF optics and content clipping.
- **Physical Snell refraction & 3-tap RGB dispersion** — curved bevel optics with selectable sharp/blurred edge meniscus (`BlurEdge`).
- **CIE D65 LCH Fresnel & directional specular glare** — perceptual specular highlight lifting with 5th-power rim falloff, plus arc-length perimeter dark-edge separation (`DarkEdge*`) and pre-backdrop refracted cast shadows.
- **Multi-shape SDF liquid fusion (`smin`)** — up to 8 mixed rounded rectangles and circles merging continuously inside `LiquidGlassContainer`, with optional VSync spring drag and velocity squash/stretch.
- **Zero-copy GPU pipeline** — uses Avalonia 12.2's `BackdropEffect` dirty-rect tracking (`VolatileBackdropEffectCache`), zero-copy `SKSurface.Snapshot`, and a pooled hybrid Gaussian / Dual-Kawase blur engine with zero reflection (`IsTrimmable=true`).

![Hero Showcase](docs/screenshots/showcase.png)

## Visual Fidelity & Studio Demo

| Interactive Studio Demo (`LiquidGlassAvaloniaUI.Demo`) | Optical Parity (Split · Stripes `smin` · Dispersion · Frosted `smin`) |
| --- | --- |
| ![Studio Demo](docs/screenshots/studio-demo.png) | ![Studio Parity](docs/screenshots/studio-parity.png) |

### Built-in Presets

![Presets](docs/screenshots/presets.png)

### Continuous Blur Curve (Gaussian → Pooled Dual-Kawase)

![Blur Continuity](docs/screenshots/blur-continuity.png)

## Requirements

- **AvaloniaUI 12.2.1+** with the Skia renderer (`Avalonia.Skia`)
- **.NET 8.0+** (library targets `net8.0`, trimmable and AOT-clean)

## Quick Start

Add the namespace in XAML:

```xml
xmlns:glass="using:LiquidGlassAvaloniaUI"
```

### Single Glass Surface (`LiquidGlassSurface`)

Pick a `Preset` and override any individual optical property cleanly:

```xml
<glass:LiquidGlassSurface Width="340"
                          Height="180"
                          CornerRadius="36"
                          Preset="Frosted"
                          IsInteractive="True"
                          Padding="24">
    <StackPanel Spacing="6" VerticalAlignment="Center">
        <TextBlock Text="Liquid Glass" FontSize="22" FontWeight="Bold" />
        <TextBlock Text="G² continuous corners, Snell optics, and spring press physics."
                   TextWrapping="Wrap" />
    </StackPanel>
</glass:LiquidGlassSurface>
```

Explicit properties override only that field on the selected preset:

```xml
<glass:LiquidGlassSurface Preset="Clear"
                          BlurRadius="8"
                          Dispersion="12"
                          Tint="#20007AFF"
                          CornerRadius="28" />
```

### Multi-Shape Liquid Fusion (`LiquidGlassContainer` + `LiquidGlassItem`)

Place up to 8 `LiquidGlassItem` controls (or programmatic `CustomShapes`) inside a `LiquidGlassContainer` to fuse them in a shared smooth-minimum (`smin`) pass:

```xml
<glass:LiquidGlassContainer Preset="Regular" MergeRadius="36">
    <Grid>
        <glass:LiquidGlassItem Width="320"
                               Height="66"
                               CornerRadius="33"
                               HorizontalAlignment="Center"
                               VerticalAlignment="Center"
                               Margin="-44,0,44,0">
            <!-- Tab bar content -->
        </glass:LiquidGlassItem>

        <glass:LiquidGlassItem Width="66"
                               Height="66"
                               IsCircle="True"
                               IsDraggable="True"
                               SpringSizeFactor="14"
                               HorizontalAlignment="Center"
                               VerticalAlignment="Center"
                               Margin="162,0,-162,0">
            <TextBlock Text="+" FontSize="28" HorizontalAlignment="Center" VerticalAlignment="Center" />
        </glass:LiquidGlassItem>
    </Grid>
</glass:LiquidGlassContainer>
```

### Optional `AppBuilder` Configuration

Controls work out of the box without any startup setup. For glass-heavy scenes with many surfaces, you can configure a larger Skia GPU resource cache:

```csharp
AppBuilder.Configure<App>()
    .UsePlatformDetect()
    .UseLiquidGlassDefaults();
```

## Presets

| Preset | Blur | `BlurEdge` | IOR | Dispersion | Tint | Intended Use |
| --- | ---: | :---: | ---: | ---: | --- | --- |
| `Clear` | `1` | `true` | `1.40` | `7.0` | Transparent | 1:1 `liquid-glass-studio` crystal glass |
| `Regular` | `10` | `true` | `1.42` | `5.5` | `#18FFFFFF` | Cards, navigation bars, floating controls |
| `Frosted` | `24` | `true` | `1.40` | `7.0` | `#20FFFFFF` | High-frost surfaces over busy photography |
| `Dark` | `18` | `true` | `1.42` | `5.5` | `#6010141C` | Smoked dark-mode panels and inspectors |
| `Lens` | `6` | `false` | `1.50` | `11.0` | Transparent | High-refraction lens with sharp unblurred rim |
| `Subtle` | `16` | `true` | `1.28` | `3.0` | `#1AFFFFFF` | Low-distortion toolbars and dense sidebars |

## Architecture & Notes

- **Decoupled shadow & optical hosts**: Cast shadows (`LiquidGlassShadow.sksl`) render in a pre-backdrop sibling visual before the optical host, so the glass naturally refracts its own cast shadow while keeping `BackdropEffect` invalidation bounds tight (`BackdropEffectBoundsSource.Layout` on `LiquidGlassSurface`, `Subtree` on `LiquidGlassContainer`).
- **Glass-over-glass stacking**: Works automatically on frame 1 with zero lag via Avalonia 12.2's `BackdropVolatilePass`.
- **Intermediate SaveLayers (`OpacityMask` / `Effect` ancestors)**: Plain `Opacity < 1` on an ancestor works directly. If a glass surface is placed *inside* an ancestor with an `OpacityMask` or `Effect` that isolates it into an offscreen SaveLayer, place `CacheMode="BitmapCache"` on the container inside that layer so sibling content below the glass is present on the active Skia surface.
- **Diagnostics**: Read `LiquidGlassDiagnostics.Snapshot` for atomic counters (`GlassDraws`, `ShadowDraws`, `GpuSnapshots`, `CpuSnapshots`, blur path breakdown, and per-phase timings).

## Running the Demo & Tests

Run the interactive Desktop Studio:

```sh
dotnet run --project LiquidGlassAvaloniaUI.Demo.Desktop/LiquidGlassAvaloniaUI.Demo.Desktop.csproj -c Release
```

Run the headless test suite:

```sh
dotnet test LiquidGlassAvaloniaUI.Tests/LiquidGlassAvaloniaUI.Tests.csproj -c Release
```

Regenerate README screenshots headlessly:

```sh
LIQUIDGLASS_README_SCREENSHOTS_DIR=./docs/screenshots \
  dotnet test LiquidGlassAvaloniaUI.Tests/LiquidGlassAvaloniaUI.Tests.csproj -c Release
```

## Credits

- Optical model, G² continuous corner geometry, and shader calibration ported from [iyinchao/liquid-glass-studio](https://github.com/iyinchao/liquid-glass-studio)

## License

MIT License — see [LICENSE](LICENSE).

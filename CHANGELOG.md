# Changelog

## [1.2.0](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/compare/v1.1.0...v1.2.0) (2026-12-15)


### Features

* **components:** overhaul LiquidGlassChrome optics and adaptive styling across component library ([48b1068](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/48b1068049281384ee45a627ab2670bcbb932c5a))
* **demo:** redesign Components Gallery with Glass default and responsive narrow-viewport layout ([f84a1ad](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/f84a1add2cb455f990bafb995477701b730018c0))


### Bug Fixes

* **chrome:** normalize G2 SDF unit-radius coordinates, capsule endcaps, and concentric showcase bezels ([da047a7](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/da047a725d34bb7a312d7fd42ad7121a689a3180))

## [1.1.0](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/compare/v1.0.0...v1.1.0) (2026-12-14)


### Features

* **components:** add 29 iOS 26/27 Liquid Glass UI components, vector symbols, and NuGet XMLNS ([497ea9c](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/497ea9c656cead0578bb8c9c87c94e582a39436d))
* **demo:** migrate Demo UI to Liquid Glass components and add Components Gallery ([9a46a0f](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/9a46a0f1c9761d658043d88518a80fca623747f4))
* **shaders:** add iOS 27 CoreAnimation chrome, liquid lens, and content-warp SkSL pipelines ([c032a9b](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/c032a9bf94921437942617e1a726aa817051a44f))

## [1.0.0](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/compare/v0.2.0...v1.0.0) (2026-12-14)


### ⚠ BREAKING CHANGES

* Replaces the v0.2 manual backdrop-cloning pipeline and LiquidGlassInteractiveSurface with a clean-slate Avalonia 12.2.1 + SkiaSharp 3.119.4 architecture:
    - Exact Apple G2 continuous corner SDF and content clipping (CornerSmoothing)
    - Physical Snell refraction, 3-tap RGB dispersion, CIE D65 LCH Fresnel/glare,
      arc-length DarkEdge rim, and pre-backdrop refracted cast shadows
    - Zero-copy GPU SKSurface.Snapshot via Avalonia 12.2 BackdropEffect dirty-rect
      tracking (decoupled shadow/optical hosts) and pooled hybrid Gaussian/Dual-Kawase blur
    - LiquidGlassSurface (with built-in IsInteractive VSync spring physics) and
      LiquidGlassContainer/LiquidGlassItem (up to 8-shape smin liquid fusion)
    - Curated presets (Clear, Regular, Frosted, Dark, Lens, Subtle) with explicit
      property override semantics, zero reflection (IsTrimmable=true)

### Features

* **demo:** rebuild interactive Liquid Glass Studio v2 demo ([b49b1aa](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/b49b1aac3518180e6fe0f2c74b8345fcc6041115))
* redesign LiquidGlassAvaloniaUI on Avalonia 12.2 with physical optics and SDF liquid fusion ([25ae43b](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/25ae43b2dff2c3de7e223d0ad6b8312e77e735ad))

## [0.2.0](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/compare/v0.1.0...v0.2.0) (2026-08-29)


### Features

* Add a new light theme wallpaper to demo assets ([f170bbf](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/f170bbfcf0d547aa813469cdc879450f0c7d63b5))
* Add Avalonia browser demo and Cloudflare deploy script ([2a220a6](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/2a220a6c18b34998a070f569452e607c873726ea))
* add backdrop transform and progressive blur shaders ([6516dea](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/6516dea725344889c82cb3f6f5580eba00cebcfc))
* Add feature screenshots to documentation ([29b0517](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/29b051799204f650f41b66bd5642a457f546002e))
* Add reflection on AvaloniaUI's visual effects capabilities ([5e072af](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/5e072af8210c262f86c2ff67c29563b17557b9ee))
* add shadow and inner shadow support to LiquidGlassSurface ([886aefd](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/886aefd03aab91e1001b9c760ee9d75c277b2990))
* **backdrop:** improve backdrop capture bounds for zoom and offset ([8a38c6e](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/8a38c6e9d89a8fe1a9ecd917c9db973152915c17))
* **demo:** add interactive scene controls and preset system ([039cc9b](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/039cc9b34b30a7293828ce25bddd1965348d73c6))
* **demo:** add liquid glass perf chart panel ([c51d02e](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/c51d02e3f509f269408295100d45da69b41a567d))
* **demo:** update UI and ViewModel for new LiquidGlass features ([c8e59b3](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/c8e59b3cc4febe81820c552b384387073103b902))
* extend LiquidGlass surface with backdrop transform and progressive blur ([0e6305d](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/0e6305d50f17fd7bc061018804c39a80fd761e08))
* implement adaptive luminance sampling logic ([325c6bd](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/325c6bd20f0a9ab388cb3965d58e6bf3ebb3e9b8))
* implement advanced color controls and gamma adjustment ([2f559ef](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/2f559ef1cb6da4161ce64106c984f9aabf7bc9f4))
* update derived controls and interactive surface with new parameters ([2879d85](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/2879d8577686f41bbaccbf56a0b0f41916e4eb12))


### Performance Improvements

* instrument and optimize liquid glass rendering ([2d85d03](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/2d85d03a0f56d21f758c85450ed58bf3c3dc0cef))
* optimize backdrop provider and recapture logic ([9608d11](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/9608d11cd7f7d8111122bcb12fc09f5cdc1d77b2))
* tighten liquid glass backdrop capture ([300ae53](https://github.com/KaranocaVe/LiquidGlassAvaloniaUI/commit/300ae535579cbc7ef5d705b492979f571d643414))

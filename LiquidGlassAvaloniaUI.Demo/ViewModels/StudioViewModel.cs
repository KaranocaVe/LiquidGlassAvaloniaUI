using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI.Demo.ViewModels;

public enum StudioTab
{
    Studio = 0,
    Components = 1,
    Showcase = 2,
    Presets = 3
}

public enum StudioBackdrop
{
    Tahoe = 0,
    Sunburst = 1,
    CloudLily = 2,
    HalfSplit = 3,
    OpticalStripes = 4
}

public sealed class StudioViewModel : INotifyPropertyChanged
{
    private StudioTab _activeTab = StudioTab.Studio;
    private StudioBackdrop _activeBackdrop = StudioBackdrop.Tahoe;
    private bool _showTypography = true;
    private bool _isInspectorOpen = true;
    private LiquidGlassPreset _selectedPreset = LiquidGlassPreset.Clear;

    // Shape & liquid fusion
    private double _shapeWidth = 260;
    private double _shapeHeight = 170;
    private double _shapeCornerRadius = 46;
    private double _cornerSmoothing = 1.0;
    private bool _showOrb = true;
    private double _orbSize = 114;
    private bool _showDroplet;
    private double _mergeRadius = 38;
    private double _springSizeFactor = 12;

    // Material & refraction
    private double _blurRadius;
    private bool _blurEdge;
    private double _refractionThickness;
    private double _refractionDistance;
    private double _indexOfRefraction;
    private double _dispersion;
    private Color _tintBaseColor = Colors.White;
    private double _tintAlpha;

    // Fresnel
    private double _fresnelIntensity;
    private double _fresnelRange;
    private double _fresnelHardness;

    // Glare
    private double _glareAngle;
    private double _glareIntensity;
    private double _glareRange;
    private double _glareHardness;
    private double _glareConvergence;
    private double _glareOppositeIntensity;

    // Dark edge
    private double _darkEdgeIntensity;
    private double _darkEdgeWidth;
    private double _darkEdgeRange;
    private double _darkEdgeFade;
    private double _darkEdgeSoftness;
    private double _darkEdgeLighting;

    // Shadow
    private double _shadowIntensity;
    private double _shadowExpand;
    private double _shadowOffsetY;

    // Components Gallery interactive state
    private bool _componentsLightMode;
    private bool _componentsSolidCards;
    private bool _notificationsEnabled = true;
    private bool _lowPowerEnabled;
    private double _continuousSlider = 0.52;
    private double _steppedSlider = 0.75;
    private int _selectedSegment;
    private double _stepperValue = 4;
    private int _currentPage = 1;
    private int _selectedNavTab;
    private bool _tabBarMinimized;
    private bool _isDialogOpen;
    private bool _isSheetOpen;
    private bool _isToastOpen;
    private string _toastMessage = "Liquid Glass toast notification triggered!";
    private GlassToastType _toastType = GlassToastType.Success;

    // Telemetry
    private string _telemetryHeadline = "Zero-Copy GPU Pipeline";
    private string _telemetryDetail = "Avalonia 12.2 · SkiaSharp 3.119 · Ready";

    public StudioViewModel()
    {
        ApplyPreset(LiquidGlassPreset.Clear);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    // --- Navigation & Scene ---

    public StudioTab ActiveTab
    {
        get => _activeTab;
        set
        {
            if (SetField(ref _activeTab, value))
            {
                OnPropertyChanged(nameof(ActiveTabIndex));
                OnPropertyChanged(nameof(IsStudioTab));
                OnPropertyChanged(nameof(IsComponentsTab));
                OnPropertyChanged(nameof(IsShowcaseTab));
                OnPropertyChanged(nameof(IsPresetsTab));
                OnPropertyChanged(nameof(ChromeThemeVariant));
                OnPropertyChanged(nameof(ShowBackdropTypography));
                OnPropertyChanged(nameof(ShowBottomBackdropBar));
            }
        }
    }

    public int ActiveTabIndex
    {
        get => (int)_activeTab;
        set
        {
            int clamped = Math.Clamp(value, 0, 3);
            ActiveTab = (StudioTab)clamped;
        }
    }

    public bool IsStudioTab => _activeTab == StudioTab.Studio;
    public bool IsComponentsTab => _activeTab == StudioTab.Components;
    public bool IsShowcaseTab => _activeTab == StudioTab.Showcase;
    public bool IsPresetsTab => _activeTab == StudioTab.Presets;

    // --- Components Gallery State ---

    public bool ComponentsLightMode
    {
        get => _componentsLightMode;
        set
        {
            if (SetField(ref _componentsLightMode, value))
            {
                OnPropertyChanged(nameof(ComponentsDarkMode));
                OnPropertyChanged(nameof(ComponentsThemeVariant));
                OnPropertyChanged(nameof(ChromeThemeVariant));
                OnPropertyChanged(nameof(ComponentsIsDarkGlass));
                OnPropertyChanged(nameof(ComponentsIsDarkSolid));
                OnPropertyChanged(nameof(ComponentsIsLightGlass));
                OnPropertyChanged(nameof(ComponentsIsLightSolid));
            }
        }
    }

    public bool ComponentsDarkMode => !_componentsLightMode;

    public Avalonia.Styling.ThemeVariant ComponentsThemeVariant =>
        _componentsLightMode ? Avalonia.Styling.ThemeVariant.Light : Avalonia.Styling.ThemeVariant.Dark;

    public Avalonia.Styling.ThemeVariant ChromeThemeVariant =>
        (_activeTab == StudioTab.Components && _componentsLightMode)
            ? Avalonia.Styling.ThemeVariant.Light
            : Avalonia.Styling.ThemeVariant.Dark;

    public bool ComponentsSolidCards
    {
        get => _componentsSolidCards;
        set
        {
            if (SetField(ref _componentsSolidCards, value))
            {
                OnPropertyChanged(nameof(ComponentsCardSurfaceStyle));
                OnPropertyChanged(nameof(ComponentsIsDarkGlass));
                OnPropertyChanged(nameof(ComponentsIsDarkSolid));
                OnPropertyChanged(nameof(ComponentsIsLightGlass));
                OnPropertyChanged(nameof(ComponentsIsLightSolid));
            }
        }
    }

    public GlassSurfaceStyle ComponentsCardSurfaceStyle =>
        _componentsSolidCards ? GlassSurfaceStyle.Solid : GlassSurfaceStyle.Glass;

    public bool ComponentsIsDarkGlass => !_componentsLightMode && !_componentsSolidCards;
    public bool ComponentsIsDarkSolid => !_componentsLightMode && _componentsSolidCards;
    public bool ComponentsIsLightGlass => _componentsLightMode && !_componentsSolidCards;
    public bool ComponentsIsLightSolid => _componentsLightMode && _componentsSolidCards;

    public bool ShowBackdropTypography => _showTypography && _activeTab != StudioTab.Components;
    public bool ShowBottomBackdropBar => _activeTab != StudioTab.Components;

    public string ActiveBackdropLabel => _activeBackdrop switch
    {
        StudioBackdrop.Tahoe => "Tahoe",
        StudioBackdrop.Sunburst => "Sunburst",
        StudioBackdrop.CloudLily => "Lily",
        StudioBackdrop.HalfSplit => "Split",
        _ => "Stripes"
    };

    public void CycleBackdrop()
    {
        ActiveBackdrop = _activeBackdrop switch
        {
            StudioBackdrop.Tahoe => StudioBackdrop.Sunburst,
            StudioBackdrop.Sunburst => StudioBackdrop.CloudLily,
            _ => StudioBackdrop.Tahoe
        };
    }

    public bool NotificationsEnabled
    {
        get => _notificationsEnabled;
        set => SetField(ref _notificationsEnabled, value);
    }

    public bool LowPowerEnabled
    {
        get => _lowPowerEnabled;
        set => SetField(ref _lowPowerEnabled, value);
    }

    public double ContinuousSlider
    {
        get => _continuousSlider;
        set
        {
            if (SetField(ref _continuousSlider, value))
                OnPropertyChanged(nameof(ContinuousSliderLabel));
        }
    }

    public string ContinuousSliderLabel => $"{Math.Round(_continuousSlider * 100):0}%";

    public double SteppedSlider
    {
        get => _steppedSlider;
        set
        {
            if (SetField(ref _steppedSlider, value))
                OnPropertyChanged(nameof(SteppedSliderLabel));
        }
    }

    public string SteppedSliderLabel => $"{Math.Round(_steppedSlider * 100):0}%";

    public int SelectedSegment
    {
        get => _selectedSegment;
        set => SetField(ref _selectedSegment, value);
    }

    public double StepperValue
    {
        get => _stepperValue;
        set => SetField(ref _stepperValue, value);
    }

    public int CurrentPage
    {
        get => _currentPage;
        set => SetField(ref _currentPage, value);
    }

    public int SelectedNavTab
    {
        get => _selectedNavTab;
        set => SetField(ref _selectedNavTab, value);
    }

    public bool TabBarMinimized
    {
        get => _tabBarMinimized;
        set => SetField(ref _tabBarMinimized, value);
    }

    public bool IsDialogOpen
    {
        get => _isDialogOpen;
        set => SetField(ref _isDialogOpen, value);
    }

    public bool IsSheetOpen
    {
        get => _isSheetOpen;
        set => SetField(ref _isSheetOpen, value);
    }

    public bool IsToastOpen
    {
        get => _isToastOpen;
        set => SetField(ref _isToastOpen, value);
    }

    public string ToastMessage
    {
        get => _toastMessage;
        set => SetField(ref _toastMessage, value);
    }

    public GlassToastType ToastType
    {
        get => _toastType;
        set => SetField(ref _toastType, value);
    }

    public StudioBackdrop ActiveBackdrop
    {
        get => _activeBackdrop;
        set
        {
            if (SetField(ref _activeBackdrop, value))
            {
                OnPropertyChanged(nameof(ActiveBackdropIndex));
                OnPropertyChanged(nameof(IsBackdropTahoe));
                OnPropertyChanged(nameof(IsBackdropSunburst));
                OnPropertyChanged(nameof(IsBackdropCloudLily));
                OnPropertyChanged(nameof(IsBackdropHalfSplit));
                OnPropertyChanged(nameof(IsBackdropOpticalStripes));
                OnPropertyChanged(nameof(ActiveBackdropLabel));
            }
        }
    }

    public int ActiveBackdropIndex
    {
        get => (int)_activeBackdrop;
        set
        {
            int clamped = Math.Clamp(value, 0, 4);
            ActiveBackdrop = (StudioBackdrop)clamped;
        }
    }

    public bool IsBackdropTahoe => _activeBackdrop == StudioBackdrop.Tahoe;
    public bool IsBackdropSunburst => _activeBackdrop == StudioBackdrop.Sunburst;
    public bool IsBackdropCloudLily => _activeBackdrop == StudioBackdrop.CloudLily;
    public bool IsBackdropHalfSplit => _activeBackdrop == StudioBackdrop.HalfSplit;
    public bool IsBackdropOpticalStripes => _activeBackdrop == StudioBackdrop.OpticalStripes;

    public bool ShowTypography
    {
        get => _showTypography;
        set
        {
            if (SetField(ref _showTypography, value))
                OnPropertyChanged(nameof(ShowBackdropTypography));
        }
    }

    public bool IsInspectorOpen
    {
        get => _isInspectorOpen;
        set => SetField(ref _isInspectorOpen, value);
    }

    public LiquidGlassPreset SelectedPreset
    {
        get => _selectedPreset;
        private set
        {
            if (SetField(ref _selectedPreset, value))
            {
                OnPropertyChanged(nameof(IsPresetClear));
                OnPropertyChanged(nameof(IsPresetRegular));
                OnPropertyChanged(nameof(IsPresetFrosted));
                OnPropertyChanged(nameof(IsPresetDark));
                OnPropertyChanged(nameof(IsPresetLens));
                OnPropertyChanged(nameof(IsPresetSubtle));
            }
        }
    }

    public bool IsPresetClear => _selectedPreset == LiquidGlassPreset.Clear;
    public bool IsPresetRegular => _selectedPreset == LiquidGlassPreset.Regular;
    public bool IsPresetFrosted => _selectedPreset == LiquidGlassPreset.Frosted;
    public bool IsPresetDark => _selectedPreset == LiquidGlassPreset.Dark;
    public bool IsPresetLens => _selectedPreset == LiquidGlassPreset.Lens;
    public bool IsPresetSubtle => _selectedPreset == LiquidGlassPreset.Subtle;

    // --- Shape & Fusion ---

    public double ShapeWidth
    {
        get => _shapeWidth;
        set => SetField(ref _shapeWidth, value);
    }

    public double ShapeHeight
    {
        get => _shapeHeight;
        set => SetField(ref _shapeHeight, value);
    }

    public double ShapeCornerRadius
    {
        get => _shapeCornerRadius;
        set
        {
            if (SetField(ref _shapeCornerRadius, value))
                OnPropertyChanged(nameof(ShapeCornerRadiusValue));
        }
    }

    public CornerRadius ShapeCornerRadiusValue => new(_shapeCornerRadius);

    public double CornerSmoothing
    {
        get => _cornerSmoothing;
        set => SetField(ref _cornerSmoothing, value);
    }

    public bool ShowOrb
    {
        get => _showOrb;
        set => SetField(ref _showOrb, value);
    }

    public double OrbSize
    {
        get => _orbSize;
        set => SetField(ref _orbSize, value);
    }

    public bool ShowDroplet
    {
        get => _showDroplet;
        set => SetField(ref _showDroplet, value);
    }

    public double MergeRadius
    {
        get => _mergeRadius;
        set => SetField(ref _mergeRadius, value);
    }

    public double SpringSizeFactor
    {
        get => _springSizeFactor;
        set => SetField(ref _springSizeFactor, value);
    }

    // --- Material & Refraction ---

    public double BlurRadius
    {
        get => _blurRadius;
        set => SetField(ref _blurRadius, value);
    }

    public bool BlurEdge
    {
        get => _blurEdge;
        set => SetField(ref _blurEdge, value);
    }

    public double RefractionThickness
    {
        get => _refractionThickness;
        set => SetField(ref _refractionThickness, value);
    }

    public double RefractionDistance
    {
        get => _refractionDistance;
        set => SetField(ref _refractionDistance, value);
    }

    public double IndexOfRefraction
    {
        get => _indexOfRefraction;
        set => SetField(ref _indexOfRefraction, value);
    }

    public double Dispersion
    {
        get => _dispersion;
        set => SetField(ref _dispersion, value);
    }

    public double TintAlpha
    {
        get => _tintAlpha;
        set
        {
            if (SetField(ref _tintAlpha, value))
                OnPropertyChanged(nameof(TintColor));
        }
    }

    public Color TintColor => Color.FromArgb(
        (byte)Math.Clamp(Math.Round(_tintAlpha), 0, 255),
        _tintBaseColor.R,
        _tintBaseColor.G,
        _tintBaseColor.B);

    // --- Fresnel ---

    public double FresnelIntensity
    {
        get => _fresnelIntensity;
        set => SetField(ref _fresnelIntensity, value);
    }

    public double FresnelRange
    {
        get => _fresnelRange;
        set => SetField(ref _fresnelRange, value);
    }

    public double FresnelHardness
    {
        get => _fresnelHardness;
        set => SetField(ref _fresnelHardness, value);
    }

    // --- Glare ---

    public double GlareAngle
    {
        get => _glareAngle;
        set => SetField(ref _glareAngle, value);
    }

    public double GlareIntensity
    {
        get => _glareIntensity;
        set => SetField(ref _glareIntensity, value);
    }

    public double GlareRange
    {
        get => _glareRange;
        set => SetField(ref _glareRange, value);
    }

    public double GlareHardness
    {
        get => _glareHardness;
        set => SetField(ref _glareHardness, value);
    }

    public double GlareConvergence
    {
        get => _glareConvergence;
        set => SetField(ref _glareConvergence, value);
    }

    public double GlareOppositeIntensity
    {
        get => _glareOppositeIntensity;
        set => SetField(ref _glareOppositeIntensity, value);
    }

    // --- Dark Edge ---

    public double DarkEdgeIntensity
    {
        get => _darkEdgeIntensity;
        set => SetField(ref _darkEdgeIntensity, value);
    }

    public double DarkEdgeWidth
    {
        get => _darkEdgeWidth;
        set => SetField(ref _darkEdgeWidth, value);
    }

    public double DarkEdgeRange
    {
        get => _darkEdgeRange;
        set => SetField(ref _darkEdgeRange, value);
    }

    public double DarkEdgeFade
    {
        get => _darkEdgeFade;
        set => SetField(ref _darkEdgeFade, value);
    }

    public double DarkEdgeSoftness
    {
        get => _darkEdgeSoftness;
        set => SetField(ref _darkEdgeSoftness, value);
    }

    public double DarkEdgeLighting
    {
        get => _darkEdgeLighting;
        set => SetField(ref _darkEdgeLighting, value);
    }

    // --- Shadow ---

    public double ShadowIntensity
    {
        get => _shadowIntensity;
        set => SetField(ref _shadowIntensity, value);
    }

    public double ShadowExpand
    {
        get => _shadowExpand;
        set => SetField(ref _shadowExpand, value);
    }

    public double ShadowOffsetY
    {
        get => _shadowOffsetY;
        set
        {
            if (SetField(ref _shadowOffsetY, value))
                OnPropertyChanged(nameof(ShadowOffsetVector));
        }
    }

    public Vector ShadowOffsetVector => new(0, _shadowOffsetY);

    // --- Telemetry ---

    public string TelemetryHeadline
    {
        get => _telemetryHeadline;
        set => SetField(ref _telemetryHeadline, value);
    }

    public string TelemetryDetail
    {
        get => _telemetryDetail;
        set => SetField(ref _telemetryDetail, value);
    }

    public void ApplyPreset(LiquidGlassPreset preset)
    {
        SelectedPreset = preset;
        var p = LiquidGlassRenderParams.ForPreset(preset);

        BlurRadius = p.BlurRadius;
        BlurEdge = p.BlurEdge;
        RefractionThickness = p.RefractionThickness;
        RefractionDistance = p.RefractionDistance;
        IndexOfRefraction = p.IndexOfRefraction;
        Dispersion = p.Dispersion;

        _tintBaseColor = Color.FromRgb(p.Tint.R, p.Tint.G, p.Tint.B);
        _tintAlpha = p.Tint.A;
        OnPropertyChanged(nameof(TintAlpha));
        OnPropertyChanged(nameof(TintColor));

        FresnelIntensity = p.FresnelIntensity;
        FresnelRange = p.FresnelRange;
        FresnelHardness = p.FresnelHardness;

        GlareAngle = p.GlareAngleDegrees;
        GlareIntensity = p.GlareIntensity;
        GlareRange = p.GlareRange;
        GlareHardness = p.GlareHardness;
        GlareConvergence = p.GlareConvergence;
        GlareOppositeIntensity = p.GlareOppositeIntensity;

        DarkEdgeIntensity = p.DarkEdgeIntensity;
        DarkEdgeWidth = p.DarkEdgeWidth;
        DarkEdgeRange = p.DarkEdgeRange;
        DarkEdgeFade = p.DarkEdgeFade;
        DarkEdgeSoftness = p.DarkEdgeSoftness;
        DarkEdgeLighting = p.DarkEdgeLighting;

        ShadowIntensity = p.ShadowIntensity;
        ShadowExpand = p.ShadowExpand;
        ShadowOffsetY = p.ShadowOffset.Y;
    }

    public void SetTintSwatch(Color baseColor, double defaultAlpha)
    {
        _tintBaseColor = Color.FromRgb(baseColor.R, baseColor.G, baseColor.B);
        if (_tintAlpha < 1 && defaultAlpha > 0)
            _tintAlpha = defaultAlpha;
        else if (defaultAlpha == 0)
            _tintAlpha = 0;

        OnPropertyChanged(nameof(TintAlpha));
        OnPropertyChanged(nameof(TintColor));
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

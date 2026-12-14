using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using LiquidGlassAvaloniaUI.Demo.ViewModels;

namespace LiquidGlassAvaloniaUI.Demo.Views;

/// <summary>
/// Renders high-resolution wallpapers and calibrated optical calibration scenes
/// (Half Split, Optical Stripes, Typography ribbon) behind the Liquid Glass playground.
/// </summary>
public sealed class StudioBackdropControl : Control
{
    public static readonly StyledProperty<StudioBackdrop> BackdropProperty =
        AvaloniaProperty.Register<StudioBackdropControl, StudioBackdrop>(nameof(Backdrop), StudioBackdrop.Tahoe);

    public static readonly StyledProperty<bool> ShowTypographyProperty =
        AvaloniaProperty.Register<StudioBackdropControl, bool>(nameof(ShowTypography), true);

    private static readonly Dictionary<string, Bitmap?> s_bitmapCache = new();

    static StudioBackdropControl()
    {
        AffectsRender<StudioBackdropControl>(BackdropProperty, ShowTypographyProperty);
    }

    public StudioBackdrop Backdrop
    {
        get => GetValue(BackdropProperty);
        set => SetValue(BackdropProperty, value);
    }

    public bool ShowTypography
    {
        get => GetValue(ShowTypographyProperty);
        set => SetValue(ShowTypographyProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var rect = new Rect(Bounds.Size);
        if (rect.Width <= 0 || rect.Height <= 0)
            return;

        switch (Backdrop)
        {
            case StudioBackdrop.Tahoe:
                DrawCoverImage(context, rect, "avares://LiquidGlassAvaloniaUI.Demo/Assets/iClarified-macOS-Tahoe-Default-Light-4K.jpg");
                if (ShowTypography)
                    DrawEditorialOverlay(context, rect, isDarkScene: false);
                break;

            case StudioBackdrop.Sunburst:
                DrawCoverImage(context, rect, "avares://LiquidGlassAvaloniaUI.Demo/Assets/Wallpaper.png");
                if (ShowTypography)
                    DrawEditorialOverlay(context, rect, isDarkScene: false);
                break;

            case StudioBackdrop.CloudLily:
                DrawCoverImage(context, rect, "avares://LiquidGlassAvaloniaUI.Demo/Assets/background.jpg");
                if (ShowTypography)
                    DrawEditorialOverlay(context, rect, isDarkScene: false);
                break;

            case StudioBackdrop.HalfSplit:
                DrawHalfSplit(context, rect, ShowTypography);
                break;

            case StudioBackdrop.OpticalStripes:
                DrawOpticalStripes(context, rect, ShowTypography);
                break;
        }
    }

    private static void DrawCoverImage(DrawingContext context, Rect dest, string assetUri)
    {
        var bitmap = LoadAsset(assetUri);
        if (bitmap is null)
        {
            context.FillRectangle(
                new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops =
                    {
                        new GradientStop(Color.Parse("#0B5ED7"), 0.0),
                        new GradientStop(Color.Parse("#6F42C1"), 0.5),
                        new GradientStop(Color.Parse("#FD7E14"), 1.0)
                    }
                },
                dest);
            return;
        }

        double srcW = bitmap.PixelSize.Width;
        double srcH = bitmap.PixelSize.Height;
        double scale = Math.Max(dest.Width / srcW, dest.Height / srcH);
        double cropW = dest.Width / scale;
        double cropH = dest.Height / scale;
        var sourceRect = new Rect((srcW - cropW) * 0.5, (srcH - cropH) * 0.5, cropW, cropH);
        context.DrawImage(bitmap, sourceRect, dest);
    }

    private static void DrawEditorialOverlay(DrawingContext context, Rect rect, bool isDarkScene)
    {
        var gridPen = new Pen(new SolidColorBrush(isDarkScene ? Color.FromArgb(24, 255, 255, 255) : Color.FromArgb(30, 15, 23, 42)), 1);
        for (double x = 80; x < rect.Width; x += 120)
            context.DrawLine(gridPen, new Point(x, 0), new Point(x, rect.Height));
        for (double y = 80; y < rect.Height; y += 120)
            context.DrawLine(gridPen, new Point(0, y), new Point(rect.Width, y));

        var headingBrush = new SolidColorBrush(isDarkScene ? Color.FromArgb(230, 255, 255, 255) : Color.FromArgb(235, 255, 255, 255));
        var shadowBrush = new SolidColorBrush(Color.FromArgb(80, 10, 16, 28));
        var subBrush = new SolidColorBrush(Color.FromArgb(215, 240, 246, 255));

        double centerY = rect.Height * 0.30;
        var title = CreateText("Liquid Glass", 96, FontWeight.Bold, headingBrush);
        var titleShadow = CreateText("Liquid Glass", 96, FontWeight.Bold, shadowBrush);
        double titleX = Math.Max(48, rect.Width * 0.37 - title.Width * 0.5);
        context.DrawText(titleShadow, new Point(titleX, centerY - 58 + 3));
        context.DrawText(title, new Point(titleX, centerY - 58));

        var subtitle = CreateText("AVALONIA 12.2  ·  ZERO-COPY GPU  ·  G² CONTINUOUS OPTICS", 15, FontWeight.SemiBold, subBrush);
        context.DrawText(subtitle, new Point(titleX + 6, centerY + 56));

        // Subtle high-contrast optical calibration pills across the lower band
        double ribbonY = centerY + 98;
        Color[] accents =
        [
            Color.Parse("#FF3B30"),
            Color.Parse("#FF9500"),
            Color.Parse("#FFCC00"),
            Color.Parse("#34C759"),
            Color.Parse("#00C7BE"),
            Color.Parse("#007AFF"),
            Color.Parse("#AF52DE")
        ];
        for (int i = 0; i < accents.Length; i++)
        {
            var pill = new Rect(titleX + 6 + i * 74, ribbonY, 56, 12);
            context.DrawRectangle(new SolidColorBrush(accents[i]), null, pill, 6, 6);
        }
    }

    private static void DrawHalfSplit(DrawingContext context, Rect rect, bool showTypography)
    {
        double midX = rect.Width * 0.5;
        context.FillRectangle(new SolidColorBrush(Color.Parse("#F5F6F8")), new Rect(0, 0, midX, rect.Height));
        context.FillRectangle(new SolidColorBrush(Color.Parse("#18191D")), new Rect(midX, 0, rect.Width - midX, rect.Height));

        var lightGrid = new Pen(new SolidColorBrush(Color.FromArgb(22, 15, 23, 42)), 1);
        var darkGrid = new Pen(new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)), 1);
        for (double x = 40; x < rect.Width; x += 64)
            context.DrawLine(x < midX ? lightGrid : darkGrid, new Point(x, 0), new Point(x, rect.Height));
        for (double y = 40; y < rect.Height; y += 64)
        {
            context.DrawLine(lightGrid, new Point(0, y), new Point(midX, y));
            context.DrawLine(darkGrid, new Point(midX, y), new Point(rect.Width, y));
        }

        if (!showTypography)
            return;

        double yCenter = rect.Height * 0.5;
        var leftTitle = CreateText("LIGHT", 84, FontWeight.Bold, new SolidColorBrush(Color.Parse("#1D1F24")));
        context.DrawText(leftTitle, new Point(midX - leftTitle.Width - 28, yCenter - 52));

        var rightTitle = CreateText("DARK", 84, FontWeight.Bold, new SolidColorBrush(Color.Parse("#F4F6FA")));
        context.DrawText(rightTitle, new Point(midX + 28, yCenter - 52));

        var leftSub = CreateText("Dark-edge separation & refracted shadow", 15, FontWeight.Medium, new SolidColorBrush(Color.Parse("#556070")));
        context.DrawText(leftSub, new Point(midX - leftSub.Width - 28, yCenter + 48));

        var rightSub = CreateText("CIE D65 LCH specular glare & Fresnel rim", 15, FontWeight.Medium, new SolidColorBrush(Color.Parse("#9AA5B8")));
        context.DrawText(rightSub, new Point(midX + 28, yCenter + 48));
    }

    private static void DrawOpticalStripes(DrawingContext context, Rect rect, bool showTypography)
    {
        context.FillRectangle(Brushes.White, rect);

        var darkBar = new SolidColorBrush(Color.Parse("#191B20"));
        const double stripeWidth = 14.0;
        for (double x = 0; x < rect.Width; x += stripeWidth * 2.0)
            context.FillRectangle(darkBar, new Rect(x, 0, stripeWidth, rect.Height));

        // Chromatic dispersion test band across horizontal middle-top
        double bandY = rect.Height * 0.28;
        var spectrum = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse("#FF3B30"), 0.0),
                new GradientStop(Color.Parse("#FF9500"), 0.2),
                new GradientStop(Color.Parse("#34C759"), 0.45),
                new GradientStop(Color.Parse("#007AFF"), 0.72),
                new GradientStop(Color.Parse("#AF52DE"), 1.0)
            }
        };
        context.FillRectangle(spectrum, new Rect(0, bandY, rect.Width, 24));

        if (!showTypography)
            return;

        var plate = new Rect(rect.Width * 0.5 - 260, rect.Height * 0.68, 520, 64);
        context.DrawRectangle(new SolidColorBrush(Color.FromArgb(225, 16, 18, 24)), null, plate, 18, 18);
        var label = CreateText("SNELL REFRACTION  ·  3-TAP RGB DISPERSION  ·  SMIN", 15, FontWeight.SemiBold, Brushes.White);
        context.DrawText(label, new Point(plate.Center.X - label.Width * 0.5, plate.Center.Y - label.Height * 0.5));
    }

    private static FormattedText CreateText(string text, double size, FontWeight weight, IBrush brush) =>
        new(
            text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, weight),
            size,
            brush);

    private static Bitmap? LoadAsset(string uri)
    {
        if (s_bitmapCache.TryGetValue(uri, out var cached))
            return cached;

        try
        {
            using var stream = AssetLoader.Open(new Uri(uri));
            var bmp = new Bitmap(stream);
            s_bitmapCache[uri] = bmp;
            return bmp;
        }
        catch
        {
            s_bitmapCache[uri] = null;
            return null;
        }
    }
}

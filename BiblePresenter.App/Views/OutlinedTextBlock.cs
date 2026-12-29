using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using FontFamily = System.Windows.Media.FontFamily;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace BiblePresenter.App.Views;

/// <summary>
/// Draws text as filled + stroked vector geometry (FormattedText.BuildGeometry), giving a crisp
/// bold outline that reads over any busy background photo. This is deliberately not a
/// DropShadowEffect/BlurEffect - those are GPU shader passes that re-run every frame and are
/// costly on old integrated graphics. Geometry is built once per text/font change and then just
/// painted, which is cheap on any GPU.
/// </summary>
public sealed class OutlinedTextBlock : FrameworkElement
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

    // NaN means "auto": an outline in proportion to the text as drawn (see StrokeFor). Set explicitly to override.
    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness), typeof(double), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty HasShadowProperty = DependencyProperty.Register(
        nameof(HasShadow), typeof(bool), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShadowColorProperty = DependencyProperty.Register(
        nameof(ShadowColor), typeof(Brush), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty BorderEnabledProperty = DependencyProperty.Register(
        nameof(BorderEnabled), typeof(bool), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>OpenSong's outline thickness factor - see TextStyle.BorderSize. Outline = round(text height * factor / 40) pixels.</summary>
    public static readonly DependencyProperty BorderSizeProperty = DependencyProperty.Register(
        nameof(BorderSize), typeof(double), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>How far the shadow sits from the letter, as a percentage of the rendered text size - see TextStyle.ShadowDistance.</summary>
    public static readonly DependencyProperty ShadowDistanceProperty = DependencyProperty.Register(
        nameof(ShadowDistance), typeof(double), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(6.5, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Direction the shadow falls in, in degrees (0 = right, 90 = straight down) - see TextStyle.ShadowAngle.</summary>
    public static readonly DependencyProperty ShadowAngleProperty = DependencyProperty.Register(
        nameof(ShadowAngle), typeof(double), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(45.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Extra stroke added beyond the bordered letter shape when drawing the shadow, as a percentage of the rendered text size - see TextStyle.ShadowThickness. 0 matches OpenSong: shadow = outlined shape moved down-right.</summary>
    public static readonly DependencyProperty ShadowThicknessProperty = DependencyProperty.Register(
        nameof(ShadowThickness), typeof(double), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsItalicProperty = DependencyProperty.Register(
        nameof(IsItalic), typeof(bool), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>When set, the text shrinks (never grows) until it fits the height it's given, so a long verse stays on screen.</summary>
    public static readonly DependencyProperty FitToHeightProperty = DependencyProperty.Register(
        nameof(FitToHeight), typeof(bool), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsUnderlineProperty = DependencyProperty.Register(
        nameof(IsUnderline), typeof(bool), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FontFamilyProperty = DependencyProperty.Register(
        nameof(FontFamily), typeof(FontFamily), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(new FontFamily("Arial"), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FontSizeProperty = DependencyProperty.Register(
        nameof(FontSize), typeof(double), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(32.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FontWeightProperty = DependencyProperty.Register(
        nameof(FontWeight), typeof(FontWeight), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(FontWeights.Bold, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TextAlignmentProperty = DependencyProperty.Register(
        nameof(TextAlignment), typeof(TextAlignment), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(TextAlignment.Left, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Appended right after Text, on the same line, rendered at SecondaryFontSize instead of FontSize - e.g. a translation abbreviation after a scripture reference.</summary>
    public static readonly DependencyProperty SecondaryTextProperty = DependencyProperty.Register(
        nameof(SecondaryText), typeof(string), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Font size for SecondaryText. NaN (the default) renders it at the same FontSize as the rest of the line.</summary>
    public static readonly DependencyProperty SecondaryFontSizeProperty = DependencyProperty.Register(
        nameof(SecondaryFontSize), typeof(double), typeof(OutlinedTextBlock),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public double StrokeThickness { get => (double)GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }
    public bool HasShadow { get => (bool)GetValue(HasShadowProperty); set => SetValue(HasShadowProperty, value); }
    public Brush ShadowColor { get => (Brush)GetValue(ShadowColorProperty); set => SetValue(ShadowColorProperty, value); }
    public bool BorderEnabled { get => (bool)GetValue(BorderEnabledProperty); set => SetValue(BorderEnabledProperty, value); }
    public double BorderSize { get => (double)GetValue(BorderSizeProperty); set => SetValue(BorderSizeProperty, value); }
    public double ShadowDistance { get => (double)GetValue(ShadowDistanceProperty); set => SetValue(ShadowDistanceProperty, value); }
    public double ShadowAngle { get => (double)GetValue(ShadowAngleProperty); set => SetValue(ShadowAngleProperty, value); }
    public double ShadowThickness { get => (double)GetValue(ShadowThicknessProperty); set => SetValue(ShadowThicknessProperty, value); }
    public bool IsItalic { get => (bool)GetValue(IsItalicProperty); set => SetValue(IsItalicProperty, value); }
    public bool IsUnderline { get => (bool)GetValue(IsUnderlineProperty); set => SetValue(IsUnderlineProperty, value); }
    public bool FitToHeight { get => (bool)GetValue(FitToHeightProperty); set => SetValue(FitToHeightProperty, value); }

    private double _fitScale = 1;
    public FontFamily FontFamily { get => (FontFamily)GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }
    public double FontSize { get => (double)GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }
    public FontWeight FontWeight { get => (FontWeight)GetValue(FontWeightProperty); set => SetValue(FontWeightProperty, value); }
    public TextAlignment TextAlignment { get => (TextAlignment)GetValue(TextAlignmentProperty); set => SetValue(TextAlignmentProperty, value); }
    public string SecondaryText { get => (string)GetValue(SecondaryTextProperty); set => SetValue(SecondaryTextProperty, value); }
    public double SecondaryFontSize { get => (double)GetValue(SecondaryFontSizeProperty); set => SetValue(SecondaryFontSizeProperty, value); }

    /// <summary>
    /// OpenSong's text height for the font at a given fit scale. FormattedText uses the font's natural line
    /// height (FontFamily.LineSpacing * size), which is what OpenSong measures as g.TextHeight.
    /// </summary>
    private double TextHeightFor(double scale)
        => Math.Max(1, FontFamily.LineSpacing * FontSize * scale);

    /// <summary>
    /// The outline half-width in pixels: the explicit StrokeThickness if set, otherwise OpenSong's formula
    /// max(round(text height * thickness factor / 40), 1). Using text height keeps the outline proportional
    /// to whatever size the text actually draws at, including after FitToHeight shrinks it.
    /// </summary>
    private double StrokeFor(double scale)
    {
        var explicitValue = StrokeThickness;
        if (!double.IsNaN(explicitValue))
            return explicitValue;

        return Math.Max(1, Math.Round(TextHeightFor(scale) * BorderSize / 40.0));
    }

    /// <summary>OpenSong's shadow offset per axis: max(round(text height * thickness / 50), 1) pixels down and right.</summary>
    private double ShadowSizeFor(double scale)
        => Math.Max(1, Math.Round(TextHeightFor(scale) * BorderSize / 50.0));

    protected override Size MeasureOverride(Size availableSize)
    {
        if (string.IsNullOrEmpty(Text))
            return new Size(0, 0);

        _fitScale = FitToHeight ? FitScaleFor(availableSize) : 1;
        var ft = CreateFormattedText(availableSize.Width, _fitScale);
        var pad = StrokeFor(_fitScale) * 2 + 6;
        var width = double.IsInfinity(availableSize.Width) ? ft.Width + pad : availableSize.Width;
        var height = ft.Height + pad;
        return new Size(width, FitToHeight && !double.IsInfinity(availableSize.Height) ? Math.Min(height, availableSize.Height) : height);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (string.IsNullOrEmpty(Text))
            return;

        var strokeThickness = StrokeFor(_fitScale);
        var ft = CreateFormattedText(ActualWidth > 0 ? ActualWidth : double.PositiveInfinity, _fitScale);
        var origin = new Point(strokeThickness + 3, strokeThickness + 3);
        var geometry = ft.BuildGeometry(origin);

        if (HasShadow)
        {
            // OpenSong draws the shadow as the outlined shape (glyph + border silhouette) filled with the
            // shadow color and moved down-right, fully opaque. Keep the distance/angle tunable, and treat
            // ShadowThickness as an optional extra growth beyond that outlined shape (0 = OpenSong's look).
            var distance = Math.Max(0, FontSize * _fitScale * (ShadowDistance / 100.0));
            var radians = ShadowAngle * Math.PI / 180.0;
            var dx = distance * Math.Cos(radians);
            var dy = distance * Math.Sin(radians);
            var extraShadow = Math.Max(0, FontSize * _fitScale * (ShadowThickness / 100.0));
            var shadowHalfWidth = (BorderEnabled ? strokeThickness : 0) + extraShadow;
            var shadowPen = shadowHalfWidth > 0 ? new Pen(ShadowColor, shadowHalfWidth * 2) { LineJoin = PenLineJoin.Round } : null;
            drawingContext.PushTransform(new TranslateTransform(dx, dy));
            drawingContext.DrawGeometry(ShadowColor, shadowPen, geometry);
            drawingContext.Pop();
        }

        // Draw the border first, then the letter fill on top of it - like OpenSong, where the fill is drawn
        // over the bordered letter. Stroking and filling in one DrawGeometry call would paint the inner half
        // of the pen over the letter face and eat into the strokes, making the text look thin and bloated.
        if (BorderEnabled && strokeThickness > 0)
        {
            var pen = new Pen(Stroke, strokeThickness * 2) { LineJoin = PenLineJoin.Round };
            drawingContext.DrawGeometry(Stroke, pen, geometry);
        }

        drawingContext.DrawGeometry(Fill, null, geometry);
    }

    /// <summary>
    /// The largest scale (at most 1) at which all the text fits <paramref name="available"/>: lines wrap to the
    /// width, and the scale shrinks until the wrapped block fits the height. Text height only grows with
    /// scale, so a bisection finds the largest size that still shows everything, with no fixed floor.
    /// </summary>
    private double FitScaleFor(Size available)
    {
        if (string.IsNullOrEmpty(Text) || double.IsInfinity(available.Height) || available.Height <= 0)
            return 1;

        bool Fits(double scale) => CreateFormattedText(available.Width, scale).Height + StrokeFor(scale) * 2 + 6 <= available.Height;

        if (Fits(1))
            return 1;

        var low = 0.02;
        var high = 1.0;
        for (var step = 0; step < 16; step++)
        {
            var mid = (low + high) / 2;
            if (Fits(mid))
                low = mid;
            else
                high = mid;
        }

        return low;
    }

    private FormattedText CreateFormattedText(double maxWidth, double scale = 1)
    {
        var style = IsItalic ? FontStyles.Italic : FontStyles.Normal;
        var typeface = new Typeface(FontFamily, style, FontWeight, FontStretches.Normal);
        var size = FontSize * scale;
        var hasSecondary = !string.IsNullOrEmpty(SecondaryText);
        var combinedText = hasSecondary ? Text + SecondaryText : Text;
        var ft = new FormattedText(
            combinedText,
            CultureInfo.CurrentUICulture,
            System.Windows.FlowDirection.LeftToRight,
            typeface,
            size,
            Fill,
            VisualTreeHelper.GetDpi(this).PixelsPerDip)
        {
            TextAlignment = TextAlignment
            // Keep the font's natural line height (no LineHeight override): it matches OpenSong's g.TextHeight spacing.
        };

        if (IsUnderline)
            ft.SetTextDecorations(TextDecorations.Underline);

        // Renders e.g. a translation abbreviation smaller than the reference it follows, on the same line.
        if (hasSecondary && !double.IsNaN(SecondaryFontSize))
            ft.SetFontSize(SecondaryFontSize * scale, Text.Length, SecondaryText.Length);

        var pad = StrokeFor(scale) * 2 + 6;
        if (!double.IsInfinity(maxWidth) && maxWidth > pad)
            ft.MaxTextWidth = maxWidth - pad;

        return ft;
    }
}

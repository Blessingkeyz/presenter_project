using BiblePresenter.App.Models;

namespace BiblePresenter.App.ViewModels;

/// <summary>
/// What the projector output window currently shows. Purely presentational - MainViewModel
/// decides what belongs in each slot (a verse reference, a song title, a custom slide's title,
/// etc.), so scripture, song, and custom Set items all flow through the same three text slots.
/// </summary>
public sealed class OutputViewModel : ObservableObject
{
    private string _topText = "";
    /// <summary>Title line: verse/passage reference, song title, or custom item title. Shown near the bottom under the body, like OpenSong.</summary>
    public string TopText
    {
        get => _topText;
        set => SetProperty(ref _topText, value);
    }

    private string _topSecondaryText = "";
    /// <summary>Appended after the title line at SubtitleFontSize instead of its own row - e.g. Scripture's " (KJV)" or a song's author " (John Newton)".</summary>
    public string TopSecondaryText
    {
        get => _topSecondaryText;
        set => SetProperty(ref _topSecondaryText, value);
    }

    private string _bodyText = "";
    /// <summary>Main text: verse body, song slide lyrics, or custom slide body.</summary>
    public string BodyText
    {
        get => _bodyText;
        set => SetProperty(ref _bodyText, value);
    }

    private string _bottomText = "";
    /// <summary>Bottom line: custom subtitle (empty for Scripture and songs, which put their extra text on the title line).</summary>
    public string BottomText
    {
        get => _bottomText;
        set => SetProperty(ref _bottomText, value);
    }

    private System.Windows.TextAlignment _bodyAlignment = System.Windows.TextAlignment.Left;
    /// <summary>How the main text sits: left for scripture, centred for songs and custom slides.</summary>
    public System.Windows.TextAlignment BodyAlignment
    {
        get => _bodyAlignment;
        set => SetProperty(ref _bodyAlignment, value);
    }

    private string? _slideImagePath;
    /// <summary>When set, the output shows this picture full screen (an Image item, e.g. an event flyer) instead of text over a background.</summary>
    public string? SlideImagePath
    {
        get => _slideImagePath;
        set
        {
            if (SetProperty(ref _slideImagePath, value))
                RaisePropertyChanged(nameof(HasSlideImage));
        }
    }

    public bool HasSlideImage => !string.IsNullOrEmpty(_slideImagePath);

    private BackgroundMedia? _currentBackground;
    public BackgroundMedia? CurrentBackground
    {
        get => _currentBackground;
        set => SetProperty(ref _currentBackground, value);
    }

    private bool _isBlank = true;
    public bool IsBlank
    {
        get => _isBlank;
        set => SetProperty(ref _isBlank, value);
    }

    private string _fontFamilyName = "Helvetica LT";
    public string FontFamilyName
    {
        get => _fontFamilyName;
        set => SetProperty(ref _fontFamilyName, value);
    }

    private double _titleFontSize = 30;
    /// <summary>Size of the top line.</summary>
    public double TitleFontSize
    {
        get => _titleFontSize;
        set => SetProperty(ref _titleFontSize, value);
    }

    private double _bodyFontSize = 60;
    /// <summary>Size of the main body text.</summary>
    public double BodyFontSize
    {
        get => _bodyFontSize;
        set => SetProperty(ref _bodyFontSize, value);
    }

    private double _subtitleFontSize = 26;
    /// <summary>Size of the bottom line.</summary>
    public double SubtitleFontSize
    {
        get => _subtitleFontSize;
        set => SetProperty(ref _subtitleFontSize, value);
    }

    private bool _isBold = true;
    public bool IsBold
    {
        get => _isBold;
        set => SetProperty(ref _isBold, value);
    }

    private bool _isItalic;
    /// <summary>Italic for the main body text.</summary>
    public bool IsItalic
    {
        get => _isItalic;
        set => SetProperty(ref _isItalic, value);
    }

    private bool _titleIsItalic = true;
    /// <summary>Italic for the title/reference line.</summary>
    public bool TitleIsItalic
    {
        get => _titleIsItalic;
        set => SetProperty(ref _titleIsItalic, value);
    }

    private bool _subtitleIsItalic = true;
    /// <summary>Italic for the subtitle/translation line.</summary>
    public bool SubtitleIsItalic
    {
        get => _subtitleIsItalic;
        set => SetProperty(ref _subtitleIsItalic, value);
    }

    private bool _titleAtBottom;
    /// <summary>True for songs/slides, which show their title at the bottom like OpenSong. False for Scripture, whose reference stays at the top.</summary>
    public bool TitleAtBottom
    {
        get => _titleAtBottom;
        set => SetProperty(ref _titleAtBottom, value);
    }

    private bool _isUnderline;
    public bool IsUnderline
    {
        get => _isUnderline;
        set => SetProperty(ref _isUnderline, value);
    }

    private string _textColor = "#FFFFFF";
    public string TextColor
    {
        get => _textColor;
        set => SetProperty(ref _textColor, value);
    }

    private bool _borderEnabled = true;
    public bool BorderEnabled
    {
        get => _borderEnabled;
        set => SetProperty(ref _borderEnabled, value);
    }

    private string _borderColor = "#000000";
    public string BorderColor
    {
        get => _borderColor;
        set => SetProperty(ref _borderColor, value);
    }

    private double _borderSize = 2;
    /// <summary>OpenSong's outline thickness factor (see TextStyle.BorderSize).</summary>
    public double BorderSize
    {
        get => _borderSize;
        set => SetProperty(ref _borderSize, value);
    }

    private bool _shadowEnabled = true;
    public bool ShadowEnabled
    {
        get => _shadowEnabled;
        set => SetProperty(ref _shadowEnabled, value);
    }

    private string _shadowColor = "#000000";
    public string ShadowColor
    {
        get => _shadowColor;
        set => SetProperty(ref _shadowColor, value);
    }

    private double _shadowDistance = 6.5;
    /// <summary>How far the shadow sits from the letter, as a percentage of the rendered text size.</summary>
    public double ShadowDistance
    {
        get => _shadowDistance;
        set => SetProperty(ref _shadowDistance, value);
    }

    private double _shadowAngle = 45;
    /// <summary>Direction the shadow falls in, in degrees (0 = right, 90 = straight down).</summary>
    public double ShadowAngle
    {
        get => _shadowAngle;
        set => SetProperty(ref _shadowAngle, value);
    }

    private double _shadowThickness;
    /// <summary>Extra stroke added to the shadow silhouette, as a percentage of the rendered text size.</summary>
    public double ShadowThickness
    {
        get => _shadowThickness;
        set => SetProperty(ref _shadowThickness, value);
    }
}

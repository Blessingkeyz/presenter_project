namespace BiblePresenter.App.Models;

/// <summary>One complete presentation style: font, sizes, weight/style, colors, outline, shadow, and background.</summary>
public sealed class TextStyle
{
    public string FontFamily { get; set; } = "Helvetica LT";

    /// <summary>Reference line at the top, e.g. "Genesis 22:2".</summary>
    public double TitleFontSize { get; set; } = 30;

    /// <summary>Main body text.</summary>
    public double BodyFontSize { get; set; } = 180;

    /// <summary>Translation/subtitle line at the bottom.</summary>
    public double SubtitleFontSize { get; set; } = 26;

    public bool Bold { get; set; } = true;
    /// <summary>Italic for the main body text.</summary>
    public bool Italic { get; set; }
    public bool Underline { get; set; }

    /// <summary>Italic for the title/reference line. True by default, matching OpenSong's default title style.</summary>
    public bool TitleItalic { get; set; } = true;

    /// <summary>Italic for the subtitle/translation line. True by default, matching OpenSong's default subtitle style.</summary>
    public bool SubtitleItalic { get; set; } = true;

    public string TextColor { get; set; } = "#FFFFFF";

    public bool BorderEnabled { get; set; } = true;
    public string BorderColor { get; set; } = "#000000";
    /// <summary>
    /// OpenSong's outline thickness factor: the outline grows outward by round(text height * factor / 40)
    /// pixels. 2 is OpenSong's default and gives the thick, bold edge its default style has.
    /// </summary>
    public double BorderSize { get; set; } = 2;

    public bool ShadowEnabled { get; set; } = true;
    public string ShadowColor { get; set; } = "#000000";
    /// <summary>How far the shadow sits from the letter, as a percentage of the text's own rendered size, in the direction of <see cref="ShadowAngle"/>. 6.5 at 45 degrees matches OpenSong's default down-right shadow.</summary>
    public double ShadowDistance { get; set; } = 6.5;
    /// <summary>Direction the shadow falls in, in degrees: 0 = right, 90 = straight down, 45 = the classic down-right 3D look.</summary>
    public double ShadowAngle { get; set; } = 45;
    /// <summary>Extra stroke added beyond the bordered letter shape when drawing the shadow, as a percentage of the text's own rendered size. 0 matches OpenSong: the shadow is the outlined shape moved down-right.</summary>
    public double ShadowThickness { get; set; } = 0;

    /// <summary>File path of the selected background image/GIF, or null for none.</summary>
    public string? BackgroundPath { get; set; }

    /// <summary>A verse (Scripture) or a stanza/slide (Song, Custom) longer than this many characters continues on the next slide.</summary>
    public int MaxSlideChars { get; set; } = 160;
}

public sealed class PresentationSettings
{
    /// <summary>Settings schema version. Version 2 changed the border/shadow finish to OpenSong's model; older files are migrated when loaded.</summary>
    public int Version { get; set; } = 2;

    public TextStyle Scripture { get; set; } = new();

    /// <summary>Also used for Custom Set items (announcements, etc.) - anything that isn't Scripture. Songs run longer than verses, so the default is higher.</summary>
    public TextStyle Song { get; set; } = new() { MaxSlideChars = 300 };

    /// <summary>Free Groq API key for Beacon AI. Stored only on this PC in settings.json.</summary>
    public string GroqApiKey { get; set; } = "";
}

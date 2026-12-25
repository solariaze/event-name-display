namespace EventNameDisplay;

internal enum TitleStyle
{
    /// <summary>Cleaned up, or the hearts or villagers if it's only numbers.</summary>
    Readable,

    /// <summary>The event ID as the mod wrote it.</summary>
    Original,

    /// <summary>Only the mod name shows.</summary>
    Hidden
}

/// <summary>Auto is a heading only when there's no event title.</summary>
internal enum TextStyle { Auto, Heading, Normal }

internal sealed class ModConfig
{
    public TitleStyle EventTitle { get; set; } = TitleStyle.Readable;

    public TextStyle EventTitleStyle { get; set; } = TextStyle.Heading;
    public TextStyle ModNameStyle { get; set; } = TextStyle.Auto;

    public bool FadeIn { get; set; } = true;
    public float FadeInSeconds { get; set; } = 0.5f;

    /// <summary>Off keeps the label up for the whole event.</summary>
    public bool FadeOut { get; set; } = true;
    public float FadeOutSeconds { get; set; } = 1;

    /// <summary>Counted from when the label is fully visible.</summary>
    public float SecondsBeforeFadeOut { get; set; } = 5;

    /// <summary>How visible the label is after this many seconds, from 0 to 1.</summary>
    public float OpacityAt(double seconds)
    {
        double visible = FadeIn ? seconds - FadeInSeconds : seconds;
        if (visible < 0)
            return (float)(seconds / FadeInSeconds);

        double fading = visible - SecondsBeforeFadeOut;
        return !FadeOut || fading <= 0 ? 1 : (float)Math.Clamp(1 - fading / FadeOutSeconds, 0, 1);
    }
}

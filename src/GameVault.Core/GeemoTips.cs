namespace GameVault.Core;

/// <summary>A tip about one setting. <paramref name="Setting"/> is the control's name in <see cref="SettingsCatalog"/>.</summary>
public sealed record GeemoTip(string Id, string Line, string Setting);

public sealed record TipContext(bool SoundsOn, bool ClickSounds, bool PixelTheme);

/// <summary>Which tips were already shown, and whether the player turned them off.</summary>
public sealed record TipsDocument(int SchemaVersion, bool Off, string[] Seen)
{
    public static TipsDocument Empty => new(1, false, []);
    public static bool IsValid(TipsDocument? value) => value is { SchemaVersion: 1, Seen: not null } && value.Seen.Length <= 200 && value.Seen.All(id => !string.IsNullOrWhiteSpace(id));
}

public static class GeemoTips
{
    public const string Clicks = "clicks";

    public static readonly GeemoTip[] All =
    [
        new(Clicks, "Clicks getting on your nerves? You can switch them off.", "ClickSoundsChoice"),
        new("themes", "Fancy a new coat of paint? I have plenty of themes.", "BrowseThemesButton"),
        new("saves", "I can watch for your saves while you play, and keep them safe.", "WatchSavesSwitch"),
        new("volume", "Too loud, or too shy? You can set my volume.", "SoundVolumeChoice"),
        new("capture", "Screenshots and recordings have shortcuts. Pick your own.", "CaptureSettings"),
        new("text-font", "Pixel letters tiring your eyes? Text can use a plain font.", "FontTextChoice"),
        new("movement", "Am I too bouncy? You can calm me down.", "GeemoMovementChoice"),
        new("motion", "Prefer things still? Reduce motion calms me down.", "ReduceMotionChoice"),
    ];

    /// <summary>The next unseen tip that makes sense now. The click tip only ever follows clicking.</summary>
    public static GeemoTip? Next(IReadOnlyCollection<string> seen, TipContext context, bool afterClicks) =>
        All.FirstOrDefault(tip => !seen.Contains(tip.Id) && (tip.Id == Clicks) == afterClicks && tip.Id switch
        {
            Clicks => context.SoundsOn && context.ClickSounds,
            "volume" => context.SoundsOn,
            "text-font" => context.PixelTheme,
            _ => true,
        });
}

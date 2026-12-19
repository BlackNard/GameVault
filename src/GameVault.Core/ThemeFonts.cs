namespace GameVault.Core;

/// <summary>
/// The fonts themes use. "Pixel", "Mono" and "Round" ship with the app; every other name is a font that comes with Windows,
/// so nothing is downloaded or bundled for it.
/// </summary>
public static class ThemeFonts
{
    public const string Pixel = "Pixel", Round = "Round", Mono = "Mono", System = "Segoe UI Variable Text";
}

/// <summary>The parts of the app that can each use the theme's font or the plain round one.</summary>
public enum FontArea { Titles, Controls, Text, Geemo }

using GameVault.Core;

namespace GameVault.Tests;

public sealed class GamePathSuggestionsTests
{
    [Fact]
    public void ExecutableSelectionFillsBlankWorkingDirectory() =>
        Assert.Equal(@"D:\Games\Resident Evil 2", GamePathSuggestions.WorkingDirectory("", "", @"D:\Games\Resident Evil 2\re2.exe"));

    [Fact]
    public void ExecutableSelectionUpdatesPreviousDefault() =>
        Assert.Equal(@"D:\Games\New", GamePathSuggestions.WorkingDirectory(@"C:\Games\Old\old.exe", @"c:\games\old", @"D:\Games\New\new.exe"));

    [Fact]
    public void ExecutableSelectionPreservesCustomWorkingDirectory() =>
        Assert.Equal(@"D:\Custom working folder", GamePathSuggestions.WorkingDirectory(@"C:\Games\old.exe", @"D:\Custom working folder", @"D:\Games\New\new.exe"));
    [Theory]
    [InlineData("", @"D:\Games\Resident Evil 2\re2.exe", "Resident Evil 2")]
    [InlineData("   ", @"D:\Games\Resident Evil 2\re2.exe", "Resident Evil 2")]
    [InlineData("My custom title", @"D:\Games\Resident Evil 2\re2.exe", "My custom title")]
    [InlineData("", "\"D:\\Games\\Resident Evil 2\\re2.exe\"", "Resident Evil 2")]
    [InlineData("", "D:/Games/Resident Evil 2/re2.exe", "Resident Evil 2")]
    [InlineData("", @"D:\re2.exe", "re2")]
    // Many games keep their program in a build folder: the name is the game's folder above it, not "Win32".
    [InlineData("", @"D:\Games\BioShock Infinite\Binaries\Win32\BioShockInfinite.exe", "BioShock Infinite")]
    [InlineData("", @"D:\Games\BioShock Infinite\Binaries\x64\BioShockInfinite.exe", "BioShock Infinite")]
    [InlineData("", @"D:\Steam\steamapps\common\Hades\x64\Hades.exe", "Hades")]
    [InlineData("", @"D:\Games\Cool Game\Bin\Release\CoolGame.exe", "Cool Game")]
    [InlineData("", @"D:\Games\Some Game\Shipping\WindowsNoEditor\Game.exe", "Some Game")]
    // Only build folders are skipped: a game's own folder named like a word is kept.
    [InlineData("", @"D:\Games\Release Day\game.exe", "Release Day")]
    // Nothing above the build folders but the drive: the program's own name, written as words.
    [InlineData("", @"D:\Binaries\Win32\BioShockInfinite.exe", "Bio Shock Infinite")]
    [InlineData("", @"D:\x64\re2.exe", "re2")]
    public void ExecutableSelectionSuggestsContainingFolderWithoutReplacingCustomName(string current, string executable, string expected) =>
        Assert.Equal(expected, GamePathSuggestions.GameName(current, executable));
}

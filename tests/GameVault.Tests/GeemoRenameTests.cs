using GameVault.Infrastructure.Updates;

namespace GameVault.Tests;

/// <summary>Installed copies update in place across the rename (issue #139).</summary>
public sealed class GeemoRenameTests
{
    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "GameVault.slnx"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine(dir!.FullName, relative));
    }

    [Fact]
    public void TheInstallerKeepsItsIdentityAndSetupNameAndRemovesOnlyTheOldProgramFiles()
    {
        var installer = Read("installer/GameVault.iss");
        Assert.Contains("AppId={{11DE0F05-D06D-4594-A970-85DDE91DC106}", installer);
        Assert.Contains("OutputBaseFilename=GameVault-Setup-{#AppVersion}-win-x64", installer);
        Assert.Contains(@"DefaultDirName={localappdata}\Programs\Geemo", installer);
        var start = installer.IndexOf("[InstallDelete]", StringComparison.Ordinal);
        var removed = installer[start..installer.IndexOf("[Files]", start, StringComparison.Ordinal)]
            .Split('\n', StringSplitOptions.TrimEntries).Where(l => l.StartsWith("Type:", StringComparison.Ordinal)).ToArray();
        Assert.Equal(7, removed.Length);
        Assert.All(removed, line => { Assert.StartsWith("Type: files;", line); Assert.DoesNotContain('*', line); Assert.Contains("\\GameVault.", line); });
        Assert.Contains("\"{app}\\Geemo.exe\"; WorkingDir: \"{app}\"; Flags: nowait; Check: RelaunchRequested", installer);
    }

    [Fact]
    public void ASetupFileOfEitherNameIsAccepted()
    {
        foreach (var source in new[] { "PendingUpdateStore.cs", "UpdateChecker.cs", "UpdateDownloader.cs" })
            Assert.Contains("^(?:GameVault|Geemo)-Setup-", Read("src/GameVault.Infrastructure/Updates/" + source));
        Assert.Equal("BlackNard/GameVault", UpdateChecker.DefaultRepository);
    }

    [Fact]
    public void SafetyCopiesMadeBeforeAndAfterTheRenameArePrunedByDate()
    {
        var folder = Directory.CreateTempSubdirectory("geemo-prune").FullName;
        try
        {
            foreach (var name in new[] { "GameVault-data-20261101-100000.zip", "Geemo-data-20261001-100000.zip", "Geemo-data-20261201-100000.zip", "other-data-1.zip" })
                File.WriteAllText(Path.Combine(folder, name), "x");
            UpdateSafety.Prune(folder, 2);
            Assert.Equal(["GameVault-data-20261101-100000.zip", "Geemo-data-20261201-100000.zip", "other-data-1.zip"],
                Directory.GetFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}

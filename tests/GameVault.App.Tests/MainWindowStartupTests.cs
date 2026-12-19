using System.IO;
using System.Xml.Linq;

namespace GameVault.App.Tests;

public sealed class MainWindowStartupTests
{
    private static XElement Root()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "GameVault.App"))) root = root.Parent;
        return XDocument.Load(Path.Combine(root!.FullName, "src", "GameVault.App", "MainWindow.xaml")).Root!;
    }

    [Fact]
    public void Main_window_opens_maximized_and_keeps_its_minimum_size()
    {
        var window = Root();
        Assert.Equal("Maximized", (string?)window.Attribute("WindowState"));
        Assert.Equal("900", (string?)window.Attribute("MinWidth"));
        Assert.Equal("620", (string?)window.Attribute("MinHeight"));
    }

    [Fact]
    public void Found_saves_are_announced_backed_up_and_can_be_rejected()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "GameVault.App"))) root = root.Parent;
        string Source(string name) => File.ReadAllText(Path.Combine(root!.FullName, "src", "GameVault.App", name));
        var finder = Source("MainWindow.SaveFinder.cs");
        Assert.Contains("NoticeKind.SaveFound", finder);
        Assert.Contains("backups.BackUpAsync(", finder);
        Assert.Contains("discovery.RejectAsync(", finder);
        Assert.Contains("discovery.ConfirmAsync(", finder);
        Assert.Contains("discovery.ChooseAsync(", finder);
        var window = Source("MainWindow.xaml.cs");
        Assert.Contains("discovery.SelectionChanged += SaveSelectionChanged", window);
        Assert.Contains("_ = ScanGamesWithoutSavesAsync();", window);
        Assert.DoesNotContain("ScanGamesWithoutSavesAsync", Source("App.xaml.cs"));
        Assert.Contains("discovery.SelectionChanged-=SaveSelectionChanged", Source("MainWindow.Tray.cs"));
        Assert.Contains("SaveMissing.Is(alert.Message)", Source("MainWindow.Notices.cs"));
    }

    [Fact]
    public void A_running_game_can_be_stopped_after_a_confirmation_and_only_by_a_stop_control()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "GameVault.App"))) root = root.Parent;
        string Source(string name) => File.ReadAllText(Path.Combine(root!.FullName, "src", "GameVault.App", name));
        var stop = Source("MainWindow.Stop.cs");
        // Ask first, force only after a second yes; both default to No.
        Assert.True(stop.IndexOf("InlinePrompts.ShowAsync", StringComparison.Ordinal) < stop.IndexOf("force: false", StringComparison.Ordinal));
        Assert.True(stop.IndexOf("StopOutcome.StillRunning", StringComparison.Ordinal) < stop.IndexOf("force: true", StringComparison.Ordinal));
        Assert.Equal(2, stop.Split("MessageBoxResult.No)").Length - 1);
        Assert.Contains("Unsaved progress may be lost", stop);
        Assert.Contains("Task.Run(() => launches.StopAsync(", stop);                  // Windows' permission prompt must not freeze the window
        var window = Source("MainWindow.xaml.cs");
        Assert.Contains("LaunchPhase.Running => \"Stop\"", window);
        Assert.Contains("StopGameAsync(", window);
        // The Play buttons on cards and in the command palette never stop a game.
        Assert.DoesNotContain("PlayGame(sender, e);\n    }", Source("MainWindow.Overhaul.cs").Replace("\r\n", "\n"));
        Assert.DoesNotContain("PlayGame(this, new RoutedEventArgs())", Source("MainWindow.Shell.cs"));
        var button = Root().Descendants().Single(e => e.Attributes().Any(a => a.Name.LocalName == "Name" && a.Value == "NowPlayingStopButton"));
        Assert.Equal("StopNowPlayingClicked", (string?)button.Attribute("Click"));
        Assert.False(string.IsNullOrWhiteSpace((string?)button.Attribute("ToolTip")));
    }

    [Fact]
    public void Restoring_from_minimized_returns_to_the_previous_state_instead_of_forcing_normal()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "GameVault.App"))) root = root.Parent;
        var tray = File.ReadAllText(Path.Combine(root!.FullName, "src", "GameVault.App", "MainWindow.Tray.cs"));
        Assert.Contains("WindowState=restoreState", tray);
        Assert.DoesNotContain("WindowState=WindowState.Normal", tray);
    }

    [Fact]
    public void Title_bar_has_history_buttons_a_breadcrumb_the_palette_and_a_now_playing_chip()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var window = Root();
        XElement Named(string name) => window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == name);
        Assert.Equal("NavBackClicked", (string?)Named("NavBackButton").Attribute("Click"));
        Assert.Equal("NavForwardClicked", (string?)Named("NavForwardButton").Attribute("Click"));
        Assert.Equal("OpenPaletteClicked", (string?)Named("PaletteButton").Attribute("Click"));
        Assert.Equal("NowPlayingClicked", (string?)Named("NowPlayingButton").Attribute("Click"));
        Assert.Equal("Collapsed", (string?)Named("NowPlayingButton").Attribute("Visibility"));
        Assert.NotNull(Named("BreadcrumbText"));
        // Every interactive title bar control must stay clickable inside the custom window chrome.
        foreach (var name in new[] { "NavBackButton", "NavForwardButton", "PaletteButton", "NowPlayingButton" })
            Assert.Equal("True", (string?)Named(name).Attribute(XName.Get("IsHitTestVisibleInChrome", "clr-namespace:System.Windows.Shell;assembly=PresentationFramework")) ??
                (string?)Named(name).Attributes().FirstOrDefault(a => a.Name.LocalName.EndsWith("IsHitTestVisibleInChrome"))?.Value);
    }

    [Fact]
    public void Messages_go_to_toasts_not_to_a_visible_status_line_and_the_palette_overlay_starts_closed()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var window = Root();
        XElement Named(string name) => window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == name);
        Assert.Equal("Collapsed", (string?)Named("OperationNotice").Attribute("Visibility"));
        Assert.Equal("Collapsed", (string?)Named("PaletteOverlay").Attribute("Visibility"));
        Assert.Equal("Polite", (string?)Named("ToastHost").Attribute(XName.Get("LiveSetting", "clr-namespace:System.Windows.Automation;assembly=UIAutomationClient")) ??
            (string?)Named("ToastHost").Attributes().FirstOrDefault(a => a.Name.LocalName.EndsWith("LiveSetting"))?.Value);
        Assert.NotNull(Named("PaletteInput")); Assert.NotNull(Named("PaletteList"));
    }

    [Fact]
    public void Library_has_status_chips_a_layout_switch_and_card_and_row_templates_with_a_context_menu()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        XNamespace ns = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        var window = Root();
        XElement Named(string name) => window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == name);
        var chips = window.Descendants(ns + "RadioButton").Where(e => (string?)e.Attribute("GroupName") == "StatusChips").Select(e => e.Attribute("Tag")!.Value).ToArray();
        Assert.Equal(new[] { "All", "Playing", "Backlog", "Completed", "OnHold", "NotStarted", "Abandoned", "Retired" }, chips);
        // the three newer statuses keep their chips hidden until a game has them (issue #94)
        foreach (var name in new[] { "ChipBacklog", "ChipAbandoned", "ChipRetired" }) Assert.Equal("Collapsed", (string?)Named(name).Attribute("Visibility"));
        // the chips drive the original filter controls, which stay in the tree for the filtering code
        Assert.Equal(new[] { "All", "NotStarted", "Backlog", "Playing", "Completed", "OnHold", "Abandoned", "Retired" }.Order(), Named("StatusFilter").Elements().Select(e => e.Attribute("Tag")!.Value).Order());
        Assert.NotNull(Named("RemovedFilter")); Assert.NotNull(Named("FilterButton"));
        Assert.NotNull(Named("GridModeButton")); Assert.NotNull(Named("ListModeButton"));
        var templates = window.Descendants(ns + "DataTemplate").Select(e => (string?)e.Attribute(x + "Key")).Where(k => k is not null).ToArray();
        Assert.Contains("CardTemplate", templates); Assert.Contains("RowTemplate", templates);
        var menu = window.Descendants(ns + "ContextMenu").Single(e => (string?)e.Attribute(x + "Key") == "GameContextMenu");
        Assert.Equal(new[] { "Play", "Back up now", "Open install folder", "Status", "Favourite", "Add to list", "Edit game…", "Sessions & notes", "Remove from library" }, menu.Elements(ns + "MenuItem").Select(e => e.Attribute("Header")!.Value).ToArray());
    }

    [Fact]
    public void Overhaul_part_two_has_continue_row_views_settings_search_and_global_pages()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var window = Root();
        var names = window.Descendants().Select(e => (string?)e.Attribute(x + "Name")).Where(n => n is not null).ToHashSet();
        foreach (var name in new[] { "ContinueRow", "ContinueList", "ViewsButton", "BackupsNav", "CapturesNav", "StatisticsNav", "StatisticsPanel", "JournalNav", "JournalPanel", "ListsNav", "ListsPanel", "OverviewPanel", "OverviewList", "CaptureFolders", "CaptureGalleryPage", "OverviewEmpty" })
            Assert.Contains(name, names);
        Assert.Equal("Collapsed", (string?)window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == "OverviewPanel").Attribute("Visibility"));
        Assert.Equal("Collapsed", (string?)window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == "ContinueRow").Attribute("Visibility"));
    }

    [Fact]
    public void Tags_sort_saved_view_management_data_backup_and_diagnostics_are_wired_in_the_window()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var window = Root();
        var names = window.Descendants().Select(e => (string?)e.Attribute(x + "Name")).Where(n => n is not null).ToHashSet();
        foreach (var name in new[] { "PlayMenuButton", "AboutDetails", "GameHeroBanner", "WrongGameButton", "DownloadSaveDatabaseButton", "AboutBlock", "FetchAllInfoButton", "StoreImportButton", "FilterButton", "SortButton", "ChipsPanel", "TagsBlock", "TagsInput", "SavedViewsManager", "DataBackupBulky", "DiagnosticsGameNames" })
            Assert.Contains(name, names);
        var clicks = window.Descendants().Select(e => (string?)e.Attribute("Click")).Where(n => n is not null).ToHashSet();
        foreach (var handler in new[] { "BackUpDataClicked", "RestoreDataClicked", "CreateDiagnosticsClicked", "EditTagsClicked", "SaveTagsClicked" })
            Assert.Contains(handler, clicks);
    }

    [Fact]
    public void A_new_or_imported_game_is_queued_for_an_immediate_lookup_and_is_never_skipped_because_another_lookup_runs()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "GameVault.App"))) root = root.Parent;
        string Source(string name) => File.ReadAllText(Path.Combine(root!.FullName, "src", "GameVault.App", name));
        Assert.Contains("QueueAutoInfo([(result.Profile.Id, result.Profile.Name)], urgent: true)", Source("MainWindow.xaml.cs"));      // adding a game
        Assert.Contains("urgent: true", Source("MainWindow.StoreImport.cs"));                                                          // importing from Steam / Epic
        var auto = Source("MainWindow.AutoInfo.cs");
        Assert.DoesNotContain("if (games.Count == 0 || autoInfoRunning", auto);                                                        // the old guard that silently dropped a request
        Assert.Contains("lookupQueue.Enqueue(jobs)", auto);
        Assert.Contains("lookupsInProgress.Add(job.Id)", auto);                                                                         // the page says "looking up" instead of "no description yet"
        Assert.Contains("service.FactsUpdated +=", Source("MainWindow.Metadata.cs"));                                                   // each stage of the lookup appears on the open page
    }

    [Fact]
    public void Settings_has_category_pages_with_a_search_and_editors_open_in_a_side_drawer()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var window = Root();
        var names = window.Descendants().Select(e => (string?)e.Attribute(x + "Name")).Where(n => n is not null).ToHashSet();
        var settings = window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == "SettingsPanel");
        // Every option the search knows is on the page its category says, and every page exists.
        foreach (var category in GameVault.Core.SettingsCatalog.Categories)
        {
            var page = settings.Descendants().Single(e => (string?)e.Attribute(x + "Name") == "Cat" + char.ToUpperInvariant(category.Key[0]) + category.Key[1..]);
            var inside = page.Descendants().Select(e => (string?)e.Attribute(x + "Name")).ToHashSet();
            foreach (var entry in GameVault.Core.SettingsCatalog.Entries.Where(e => e.Category == category.Key)) Assert.Contains(entry.Target, inside);
        }
        // Every option that existed before is still somewhere in Settings.
        foreach (var name in new[] { "BrowseThemesButton", "CloseToTrayChoice", "BackupNotificationsChoice", "MetadataFields", "FetchAllInfoButton", "CancelFetchAllButton",
                     "DownloadSaveDatabaseButton", "SavedViewsManager", "BackupGuide", "DefaultBackupLocation", "DataBackupBulky", "BackUpDataButton", "RestoreDataButton", "ImportOldFolderButton",
                     "CaptureSettings", "CheckForUpdatesButton", "UpdateNowButton", "OpenReleasePageButton", "CheckForUpdatesChoice", "AutoUpdateChoice", "DiagnosticsGameNames", "DiagnosticsButton", "ProfilesPath",
                     "SettingsSearch", "SettingsMenu", "SettingsResults" })
            Assert.Single(settings.Descendants(), e => (string?)e.Attribute(x + "Name") == name);
        var drawer = window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == "DrawerLayer");
        Assert.Equal("Collapsed", (string?)drawer.Attribute("Visibility"));
        Assert.Contains(drawer.Descendants(), e => (string?)e.Attribute(x + "Name") == "EditorHost");
        Assert.NotNull(window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == "ContentRoot"));
        foreach (var name in new[] { "RecentList", "LibraryNav", "SettingsNav", "QuitButton", "HeroBackupButton", "OpenFolderButton" }) Assert.Contains(name, names);
    }

    [Fact]
    public void The_drawer_is_700_wide_and_the_cover_search_can_take_the_whole_window()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var panel = Root().Descendants().Single(e => (string?)e.Attribute(x + "Name") == "DrawerPanel");
        Assert.Equal("700", (string?)panel.Attribute("Width"));
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "GameVault.App"))) root = root.Parent;
        var editor = File.ReadAllText(Path.Combine(root!.FullName, "src", "GameVault.App", "GameEditor.xaml.cs"));
        Assert.Contains("FullWidthChanged?.Invoke(this, true)", editor);   // artwork search opened
        Assert.Contains("FullWidthChanged?.Invoke(this, false)", editor);  // and closed
        var window = File.ReadAllText(Path.Combine(root.FullName, "src", "GameVault.App", "MainWindow.Overhaul.cs"));
        Assert.Contains("double.NaN", window);                              // full width = no fixed width
    }
}
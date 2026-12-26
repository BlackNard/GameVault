using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using GameVault.Core;
namespace GameVault.App;

public partial class MainWindow
{
    private readonly TrayLifetime lifetime;
    private readonly BackupAlertPolicy backupAlerts=new();
    private readonly DispatcherTimer trayTimer=new(){Interval=TimeSpan.FromSeconds(10)};
    private TrayIconHost? tray;
    private bool trayInitialized,libraryLoaded,quitPreparing;
    private void InitializeTray(object sender,RoutedEventArgs e)
    {
        if(trayInitialized)return;trayInitialized=true;
        try
        {
            tray=new(()=>PostTray(()=>lifetime.Reopen()),()=>PostTray(RequestQuit),id=>PostTray(()=>ReviewBackupAlert(id)));
            trayTimer.Tick+=TrayTick;trayTimer.Start();UpdateTray();
        }
        catch(Exception error)when(IsTrayError(error)){DisposeTrayOnApplicationExit();OperationNotice.Text="The tray icon is unavailable. Keep the window open for tracking, or use Quit Geemo. "+error.Message;}

    }
    private void PostTray(Action action){if(!Dispatcher.HasShutdownStarted)_=Dispatcher.InvokeAsync(()=>{if(!observationStopped&&!stoppingObservation)action();});}
    /// <summary>True once the window has been shown (before that, App waits and shows it when it is ready).</summary>
    internal bool HasBeenShown => new System.Windows.Interop.WindowInteropHelper(this).Handle != IntPtr.Zero;

    /// <summary>Geemo was started again: show this window where the player left it, like choosing it in the tray.</summary>
    internal void ShowForAnotherStart()
    {
        RestoreWindow();
        var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (handle != IntPtr.Zero) SetForegroundWindow(handle);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    private void RestoreWindow()
    {
        if(observationStopped||stoppingObservation)return;
        Show();if(WindowState==WindowState.Minimized)WindowState=restoreState;Activate();CheckWhenReopened();
    }
    // Restoring from minimized returns to the state the window had (it starts maximized), not to the small default size.
    private WindowState restoreState=WindowState.Maximized;
    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if(WindowState!=WindowState.Minimized)restoreState=WindowState;
        if(WindowState==WindowState.Normal)FitRestoredWindow();
        KeepInsideScreen();
    }
    // A maximized window spills over the screen edge by an amount that differs between PCs, so it is measured: the content is pulled back by
    // exactly what reaches past the taskbar-free area, plus a little air at the bottom.
    private void KeepInsideScreen()
    {
        if(WindowState!=WindowState.Maximized){WindowRoot.Margin=new Thickness(0);return;}
        var dpi=System.Windows.Media.VisualTreeHelper.GetDpi(this);
        var measured=ScreenFit.TryMeasure(new System.Windows.Interop.WindowInteropHelper(this).Handle,out var window,out var work);
        var margin=measured
            ?ScreenFit.MaximizedMargin(ScreenFit.Overflow(window,work,dpi.DpiScaleX,dpi.DpiScaleY))
            :ScreenFit.MaximizedMargin(WindowChromeBehavior.MaximizedInset(WindowState,SystemParameters.WindowResizeBorderThickness));
        // A taskbar that hides itself covers the bottom when the mouse reaches for it: keep that strip free of buttons.
        var reserve=new Thickness(0);
        if(ScreenFit.TryTaskbar(out var autoHide,out var edge,out var bar)&&ScreenFit.TryWorkArea(new System.Windows.Interop.WindowInteropHelper(this).Handle,out var monitor,out _))
            reserve=ScreenFit.AutoHideReserve(autoHide,edge,bar,monitor,dpi.DpiScaleX,dpi.DpiScaleY);
        margin=new Thickness(margin.Left+reserve.Left,margin.Top+reserve.Top,margin.Right+reserve.Right,margin.Bottom+reserve.Bottom);
        WindowRoot.Margin=margin;
        // One line per change, so a PC where the bottom is still hidden can be read from the log (Settings, Diagnostics).
        GameVault.Infrastructure.Diagnostics.AppLog.Info(measured
            ?$"Window fit: window {window.Left},{window.Top},{window.Right},{window.Bottom}; usable {work.Left},{work.Top},{work.Right},{work.Bottom}; scale {dpi.DpiScaleX:0.##}; margin {margin.Left:0.#},{margin.Top:0.#},{margin.Right:0.#},{margin.Bottom:0.#} (taskbar hides itself: {(reserve==new Thickness(0)?"no":"yes")})"
            :"Window fit: the screen could not be measured; the border size was used");
    }
    // Windows asks every window how large it is when maximized. A window with its own title bar is otherwise sized from the border it
    // lacks, which can reach under the taskbar: answer with the usable area, then the margin above only has to cover what is left.
    private nint LimitMaximizedSize(nint hwnd,int message,nint wParam,nint lParam,ref bool handled)
    {
        if(message==0x0024)ScreenFit.LimitMaximized(hwnd,lParam); // WM_GETMINMAXINFO; WPF still adds its own minimum and maximum sizes
        return 0;
    }
    private void HookMaximizedSize(object? sender,EventArgs e)
    {
        var source=System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle);
        source?.AddHook(LimitMaximizedSize);
        // The window may still be settling when it first measures: look once more when the app is idle.
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(KeepInsideScreen));
    }
    // The restored window (1280 x 850 by default) can be taller than a small screen leaves room for once the taskbar is counted.
    private void FitRestoredWindow()
    {
        var dpi=System.Windows.Media.VisualTreeHelper.GetDpi(this);
        if(!ScreenFit.TryMeasure(new System.Windows.Interop.WindowInteropHelper(this).Handle,out _,out var work))return;
        var area=new Rect(work.Left/dpi.DpiScaleX,work.Top/dpi.DpiScaleY,(work.Right-work.Left)/dpi.DpiScaleX,(work.Bottom-work.Top)/dpi.DpiScaleY);
        // A taskbar that hides itself is not subtracted from the work area, yet it slides over the window: keep its strip free here too.
        if(ScreenFit.TryTaskbar(out var autoHide,out var edge,out var bar)&&ScreenFit.TryWorkArea(new System.Windows.Interop.WindowInteropHelper(this).Handle,out var monitor,out _))
        {
            var reserve=ScreenFit.AutoHideReserve(autoHide,edge,bar,monitor,dpi.DpiScaleX,dpi.DpiScaleY);
            area=new Rect(area.Left+reserve.Left,area.Top+reserve.Top,Math.Max(1,area.Width-reserve.Left-reserve.Right),Math.Max(1,area.Height-reserve.Top-reserve.Bottom));
        }
        var fitted=ScreenFit.FitInside(new Rect(Left,Top,Width,Height),area);
        if(fitted==new Rect(Left,Top,Width,Height))return;
        Left=fitted.Left;Top=fitted.Top;Width=fitted.Width;Height=fitted.Height;
    }
    private async void BeforeClosing(object? sender,CancelEventArgs e)
    {
        if(observationStopped)return;e.Cancel=true;if(InlinePrompts.IsOpen(this))return;
        try
        {
            var result=await lifetime.CloseAsync(settings.CloseToTray,tray?.Available==true);
            if(result==WindowCloseResult.StayedOpen&&settings.CloseToTray&&tray?.Available!=true)OperationNotice.Text="The tray is unavailable, so Geemo stayed open. Use Quit Geemo to exit.";
        }
        catch(Exception error)when(IsTrayError(error)){RestoreWindow();OperationNotice.Text="Could not finish closing Geemo. "+error.Message;}
    }
    private void QuitClicked(object sender,RoutedEventArgs e)=>RequestQuit();
    private async void RequestQuit()
    {
        if(InlinePrompts.IsOpen(this))return;
        try{await lifetime.QuitAsync();}
        catch(Exception error)when(IsTrayError(error)){RestoreWindow();OperationNotice.Text="Geemo could not finish quitting. "+error.Message;}
    }
    private async Task<bool> PrepareToQuitAsync()
    {
        RestoreWindow();if(stoppingObservation)return false;
        if(((busy||editorOpen)&&activeInlineEditor is null)||captureUiBusy){closeAfterSave=true;OperationNotice.Text="Finishing the current operation before quitting…";return false;}
        quitPreparing=true;UpdateButtons();var proceed=false;
        try
        {
            if(!await LeaveNotes(detach:false))return false;
            if(activeInlineEditor is InlineEditorSession editor&&!await editor.TryLeaveAsync())return false;
            var count=launches.GetActiveStates().Length;
            if(count>0&&await InlinePrompts.ShowAsync(this,$"{count} game session(s) are still active or starting.\n\nQuitting finalizes recordings, then stops tracking and automatic backups. Geemo will save a checkpoint and leave the games open. Reopen it to recover supported running sessions.\n\nQuit Geemo?","Quit Geemo?",MessageBoxButton.YesNo,MessageBoxResult.No)!=MessageBoxResult.Yes)return false;
            var warnings=await launches.CheckpointActiveAsync();
            if(warnings.Length>0&&await InlinePrompts.ShowAsync(this,"The latest checkpoint could not be fully saved:\n\n"+string.Join("\n",warnings)+"\n\nThe last successful checkpoint is retained. Quit anyway?","Checkpoint needs attention",MessageBoxButton.YesNo,MessageBoxResult.No)!=MessageBoxResult.Yes)return false;
            proceed=true;return true;
        }
        finally{if(!proceed){quitPreparing=false;UpdateButtons();}}
    }
    private async Task QuitRuntimeAsync()
    {
        stoppingObservation=true;busy=true;trayTimer.Stop();UpdateButtons();OperationNotice.Text="Saving checkpoints and finishing confirmed-exit backups. Running games stay open…";
        try
        {
            await PrepareCaptureShutdownAsync();
            try{await launches.DisposeAsync();}
            finally
            {
                try{try{await saveWatcher.DisposeAsync();}finally{await discoveryCoordinator.DisposeAsync();}}
                finally{try{await backupCoordinator.FlushAsync();}finally{await backupCoordinator.DisposeAsync();}}
            }
        }
        catch(Exception error)when(IsTrayError(error))
        {await InlinePrompts.ShowAsync(this,"Some work could not finish while quitting. Existing checkpoints and recovery copies were preserved.\n\n"+error.Message,"Geemo shutdown needs attention",MessageBoxButton.OK,MessageBoxResult.OK);}
        finally
        {
            backups.Changed-=BackupChanged;discovery.Changed-=SourceDiscoveryChanged;discovery.SelectionChanged-=SaveSelectionChanged;launches.StateChanged-=LaunchStateChanged;launches.SessionUpdated-=SessionUpdated;
            DisposeCaptureFeatures();DisposePerformanceFeatures();DisposeTrayOnApplicationExit();observationStopped=true;_=Dispatcher.BeginInvoke(new Action(Close));
        }
    }
    private void ContinueDeferredQuit()
    {if(closeAfterSave&&!busy&&!editorOpen&&!captureUiBusy&&!stoppingObservation){closeAfterSave=false;_=Dispatcher.BeginInvoke(new Action(RequestQuit));}}
    internal void DisposeTrayOnApplicationExit()
    {
        trayTimer.Stop();trayTimer.Tick-=TrayTick;
        try{tray?.Dispose();}catch(Exception error)when(IsTrayError(error)){System.Diagnostics.Debug.WriteLine(error.Message);}tray=null;
    }
    private void TrayTick(object? sender,EventArgs e)=>UpdateTray();
    private void UpdateTray()
    {
        if(stoppingObservation||observationStopped||quitPreparing)return;
        var pending=backupAlerts.Alerts;TrayAlertsButton.Visibility=pending.Length>0?Visibility.Visible:Visibility.Collapsed;TrayAlertsText.Text=$"Backup alerts ({pending.Length})";
        try
        {
            var active=launches.GetActiveStates().Length;tray?.Update(active,pending);
            if(tray?.Available==true&&backupAlerts.TakeNotification(DateTimeOffset.UtcNow,settings.NotifyBackupFailures,active>0) is BackupAlert alert)tray.Notify(alert);
        }
        catch(Exception error)when(IsTrayError(error))
        {DisposeTrayOnApplicationExit();RestoreWindow();OperationNotice.Text="The tray icon stopped responding. Geemo is still running in this window. "+error.Message;}
    }
    private void RecordBackupAlert(BackupResult result)
    {backupAlerts.Record(result,items.FirstOrDefault(i=>i.Game.Id==result.GameId)?.Name??"Game",DateTimeOffset.UtcNow);UpdateTray();SyncBackupNotices();}
    private void ReviewNextAlert(object sender,RoutedEventArgs e){var alert=backupAlerts.Alerts.FirstOrDefault();if(alert is not null)ReviewBackupAlert(alert.GameId);}
    private async void ReviewBackupAlert(Guid id)
    {
        if(stoppingObservation||quitPreparing||busy||editorOpen)return;lifetime.Reopen();if(!await LeaveNotes())return;
        try
        {
            await RefreshLibrary();var item=items.FirstOrDefault(i=>i.Game.Id==id);
            if(item is null){OperationNotice.Text="That game profile is no longer available. Existing backup diagnostics were preserved.";return;}
            Search.Clear();StatusFilter.SelectedIndex=0; ratingFilter = GameVault.Core.RatingFilters.Any;RemovedFilter.IsChecked=item.Game.Profile?.IsArchived==true;ApplyFilters(id);SetNavigation(true);
            var confirm=backupAlerts.Alerts.Any(a=>a.GameId==id&&SaveConfirmation.IsNeeded(a.Message));
            backupAlerts.Acknowledge(id);OperationNotice.Text="Review the backup result. Check Save sources or use Back up now to retry when the game is closed.";UpdateTray();SyncBackupNotices();
            // Waiting for a confirmation: go straight to the place where it is given.
            if(confirm){ShowGamePage();ShowGameSection("Saves");OpenSaveSources(this,new RoutedEventArgs());}
        }
        catch(Exception error)when(IsTrayError(error)){OperationNotice.Text="Could not open backup diagnostics. "+error.Message;}
    }
    private async void TrayPreferencesChanged(object sender,RoutedEventArgs e)
    {
        if(initializing||busy||settingsReadOnly||stoppingObservation||quitPreparing)return;var close=CloseToTrayChoice.IsChecked==true;var notify=BackupNotificationsChoice.IsChecked==true;
        if(close==settings.CloseToTray&&notify==settings.NotifyBackupFailures)return;busy=true;UpdateButtons();
        try{var updated=settings with{CloseToTray=close,NotifyBackupFailures=notify};await store.SaveSettingsAsync(updated);settings=updated;OperationNotice.Text="Background preferences saved.";UpdateTray();}
        catch(Exception error)when(IsTrayError(error))
        {initializing=true;CloseToTrayChoice.IsChecked=settings.CloseToTray;BackupNotificationsChoice.IsChecked=settings.NotifyBackupFailures;initializing=false;OperationNotice.Text="Preferences could not be saved. "+error.Message;}
        finally{EndOperation();}
    }
    private static bool IsTrayError(Exception error)=>IsExpected(error)||error is Win32Exception or System.Runtime.InteropServices.COMException or NotSupportedException;
}

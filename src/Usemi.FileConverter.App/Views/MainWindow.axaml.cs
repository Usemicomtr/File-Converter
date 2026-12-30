using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using FluentAvalonia.UI.Controls;
using Usemi.FileConverter.App.ViewModels;

namespace Usemi.FileConverter.App.Views;

public sealed partial class MainWindow : Window
{
    private readonly ConvertView _convertView = new();
    private readonly QueueView _queueView = new();
    private readonly HistoryView _historyView = new();
    private readonly PresetsView _presetsView = new();
    private readonly SettingsView _settingsView = new();
    private readonly AboutView _aboutView = new();
    private object? _lastValidNavItem;
    private bool _isSwitchingPage;
    private CancellationTokenSource? _pageAnimCts;
    private CancellationTokenSource? _themeAnimCts;

    public MainWindow()
    {
        InitializeComponent();
        AddHandler(DragDrop.DropEvent, OnDrop);
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainWindowViewModel vm)
            {
                UpdateAnimationsClass(vm.EnableAnimations);
                vm.ThemeTransitionRequested += OnThemeTransitionRequested;
                vm.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MainWindowViewModel.SelectedPage))
                        SwitchPage(vm.SelectedPage);
                    else if (e.PropertyName == nameof(MainWindowViewModel.EnableAnimations))
                        UpdateAnimationsClass(vm.EnableAnimations);
                };
            }
        };
    }

    private void UpdateAnimationsClass(bool enabled)
    {
        Classes.Set("animations-enabled", enabled);
    }

    private void OnNavigationSelectionChanged(object? sender, NavigationViewSelectionChangedEventArgs e)
    {
        if (_isSwitchingPage) return;
        if (e.SelectedItem is not NavigationViewItem item) return;
        var tag = item.Tag?.ToString();

        if (tag == "github")
        {
            if (DataContext is MainWindowViewModel vm)
                vm.OpenGitHub();
            if (_lastValidNavItem is not null)
            {
                _isSwitchingPage = true;
                try { NavView.SelectedItem = _lastValidNavItem; }
                finally { _isSwitchingPage = false; }
            }
            return;
        }

        _lastValidNavItem = item;
        if (tag is not null)
            SwitchPage(tag);
    }

    private void SwitchPage(string tag)
    {
        if (_isSwitchingPage) return;
        _isSwitchingPage = true;
        try
        {
            var nextView = tag switch
            {
                "queue" => (Control)_queueView,
                "history" => _historyView,
                "presets" => _presetsView,
                "settings" => _settingsView,
                "about" => _aboutView,
                _ => _convertView
            };

            var sameView = ReferenceEquals(PageHost.Content, nextView);
            if (!sameView)
            {
                PageHost.Content = nextView;
                if (DataContext is MainWindowViewModel animVm && animVm.EnableAnimations)
                    _ = AnimatePageEntranceAsync();
                else
                {
                    PageHost.Opacity = 1;
                    PageHost.RenderTransform = new TranslateTransform(0, 0);
                }
            }

            if (DataContext is MainWindowViewModel vm && vm.SelectedPage != tag)
                vm.SelectedPage = tag;

            foreach (var obj in NavView.MenuItems)
            {
                if (obj is NavigationViewItem ni && ni.Tag?.ToString() == tag && !Equals(NavView.SelectedItem, ni))
                {
                    NavView.SelectedItem = ni;
                    _lastValidNavItem = ni;
                    break;
                }
            }
        }
        finally
        {
            _isSwitchingPage = false;
        }
    }

    private async Task AnimatePageEntranceAsync()
    {
        _pageAnimCts?.Cancel();
        var cts = new CancellationTokenSource();
        _pageAnimCts = cts;
        var token = cts.Token;

        const int durationMs = 200;
        const int frameMs = 16;
        var easing = new CubicEaseOut();

        try
        {
            PageHost.Opacity = 0.0;
            PageHost.RenderTransform = new TranslateTransform(0, 14);

            var start = Environment.TickCount64;
            while (!token.IsCancellationRequested)
            {
                var elapsed = Environment.TickCount64 - start;
                var t = Math.Clamp(elapsed / (double)durationMs, 0.0, 1.0);
                var eased = easing.Ease(t);

                PageHost.Opacity = eased;
                PageHost.RenderTransform = new TranslateTransform(0, 14.0 * (1.0 - eased));

                if (t >= 1.0) break;
                await Task.Delay(frameMs, token);
            }
        }
        catch (OperationCanceledException)
        {
            // Replaced by newer transition
        }
    }

    private void OnThemeTransitionRequested(string targetTheme)
    {
        _ = AnimateThemeRevealFromTopLeftAsync(targetTheme);
    }

    private async Task AnimateThemeRevealFromTopLeftAsync(string targetTheme)
    {
        _themeAnimCts?.Cancel();
        var cts = new CancellationTokenSource();
        _themeAnimCts = cts;
        var token = cts.Token;

        var isDark = targetTheme.ToLowerInvariant() switch
        {
            "dark" => true,
            "light" => false,
            _ => ActualThemeVariant == ThemeVariant.Dark
        };

        // Sweep color matching the incoming theme starting from the top-left corner (0, 0)
        var targetColor = isDark ? Color.Parse("#FF1C1C1C") : Color.Parse("#FFF6F6F6");
        var w = Math.Max(Bounds.Width, 1200);
        var h = Math.Max(Bounds.Height, 800);
        var maxRadius = Math.Sqrt(w * w + h * h);

        var clip = new EllipseGeometry
        {
            Center = new Point(0, 0),
            RadiusX = 0,
            RadiusY = 0
        };

        ThemeTransitionOverlay.Background = new SolidColorBrush(targetColor);
        ThemeTransitionOverlay.Clip = clip;
        ThemeTransitionOverlay.Opacity = 0.96;
        ThemeTransitionOverlay.IsVisible = true;

        var easeOut = new CubicEaseOut();
        const int expandMs = 460;
        const int fadeMs = 240;
        const int frameMs = 16;
        var themeApplied = false;

        try
        {
            // Phase 1: Expand smoothly from top-left corner (0,0) across the entire window
            var start = Environment.TickCount64;
            while (!token.IsCancellationRequested)
            {
                var elapsed = Environment.TickCount64 - start;
                var t = Math.Clamp(elapsed / (double)expandMs, 0.0, 1.0);
                var eased = easeOut.Ease(t);

                var r = maxRadius * eased;
                clip.RadiusX = r;
                clip.RadiusY = r;

                if (!themeApplied && t >= 0.85)
                {
                    themeApplied = true;
                    App.ApplyTheme(targetTheme);
                }

                if (t >= 1.0) break;
                await Task.Delay(frameMs, token);
            }

            if (!themeApplied)
                App.ApplyTheme(targetTheme);

            // Phase 2: Fade overlay out to reveal crisp new-theme UI underneath
            var fadeStart = Environment.TickCount64;
            while (!token.IsCancellationRequested)
            {
                var elapsed = Environment.TickCount64 - fadeStart;
                var t = Math.Clamp(elapsed / (double)fadeMs, 0.0, 1.0);
                ThemeTransitionOverlay.Opacity = 0.96 * (1.0 - easeOut.Ease(t));
                if (t >= 1.0) break;
                await Task.Delay(frameMs, token);
            }
        }
        catch (OperationCanceledException)
        {
            App.ApplyTheme(targetTheme);
        }
        finally
        {
            if (ReferenceEquals(_themeAnimCts, cts))
            {
                ThemeTransitionOverlay.IsVisible = false;
                ThemeTransitionOverlay.Opacity = 0;
                ThemeTransitionOverlay.Clip = null;
            }
        }
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        var files = e.DataTransfer.TryGetFiles();
        if (files is null) return;

        var paths = new List<string>();
        foreach (var f in files)
        {
            var local = f.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(local)) continue;
            if (Directory.Exists(local))
                await vm.AddFolderAsync(local);
            else
                paths.Add(local);
        }

        if (paths.Count > 0)
            await vm.AddFilesAsync(paths);
    }
}

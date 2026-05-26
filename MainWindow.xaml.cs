using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Numerics;
using System.Runtime.InteropServices;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics;
using WinRT;
using WinRT.Interop;

namespace Daisy;

public sealed partial class MainWindow : Window
{
    // Tune these to taste — lower values mean a more transparent / see-through blur.
    private const float AcrylicTintOpacity = 0.15f;
    private const float AcrylicLuminosityOpacity = 0.45f;

    private AppWindow? _appWindow;
    private DesktopAcrylicController? _acrylicController;
    private SystemBackdropConfiguration? _backdropConfig;
    private WindowsSystemDispatcherQueueHelper? _dispatcherQueueHelper;
    private string _currentSection = string.Empty;
    private bool _isSectionAnimating;
    private string? _pendingSection;

    private List<string> _wallpapers = new();
    private int _wallpaperIndex = 0;
    private bool _wallpaperShowingA = true;
    private DispatcherTimer? _carouselTimer;

    public ShellViewModel ViewModel { get; } = App.Services.GetRequiredService<ShellViewModel>();

    public MainWindow()
    {
        InitializeComponent();
        if (Content is FrameworkElement root)
        {
            root.DataContext = ViewModel;
            root.RequestedTheme = ElementTheme.Default;
            root.Loaded += Root_Loaded;
        }

        App.Compositor = Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(AppRoot).Compositor;

        RootNavigation.DataContext = ViewModel;
        PlaySection.DataContext = ViewModel.Play;
        ServersSection.DataContext = ViewModel.Servers;
        ModsSection.DataContext = ViewModel.Mods;
        SettingsSection.DataContext = ViewModel.Settings;
        ConfigureWindowChrome();
        ViewModel.Initialize();
        RootNavigation.SelectedItem = PlayNavItem;
        ShowSection("play");
    }

    private async void Root_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement root)
        {
            root.Loaded -= Root_Loaded;
        }

        InitCarousel();
        await ViewModel.EnsurePublicServersLoadedAsync();
    }

    private void InitCarousel()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "play_wallpapers");
        if (!Directory.Exists(dir)) return;

        _wallpapers = Directory.GetFiles(dir)
            .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f)
            .ToList();

        if (_wallpapers.Count == 0) return;

        WallpaperA.Source = new BitmapImage(new Uri(_wallpapers[0]));

        if (_wallpapers.Count == 1) return;

        _carouselTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(7) };
        _carouselTimer.Tick += CarouselTimer_Tick;
        _carouselTimer.Start();
    }

    private async void CarouselTimer_Tick(object? sender, object e)
    {
        _carouselTimer?.Stop();

        var nextIndex = (_wallpaperIndex + 1) % _wallpapers.Count;
        var fadeIn  = _wallpaperShowingA ? WallpaperB : WallpaperA;
        var fadeOut = _wallpaperShowingA ? WallpaperA : WallpaperB;

        fadeIn.Source = new BitmapImage(new Uri(_wallpapers[nextIndex]));
        await CrossfadeWallpaperAsync(fadeOut, fadeIn);

        _wallpaperIndex = nextIndex;
        _wallpaperShowingA = !_wallpaperShowingA;

        _carouselTimer?.Start();
    }

    private static Task CrossfadeWallpaperAsync(Image fadeOut, Image fadeIn)
    {
        var sb = new Storyboard();

        var animIn = new DoubleAnimation { From = 0, To = 1, Duration = new Duration(TimeSpan.FromMilliseconds(800)) };
        Storyboard.SetTarget(animIn, fadeIn);
        Storyboard.SetTargetProperty(animIn, "Opacity");

        var animOut = new DoubleAnimation { From = 1, To = 0, Duration = new Duration(TimeSpan.FromMilliseconds(800)) };
        Storyboard.SetTarget(animOut, fadeOut);
        Storyboard.SetTargetProperty(animOut, "Opacity");

        sb.Children.Add(animIn);
        sb.Children.Add(animOut);

        var tcs = new TaskCompletionSource<bool>();
        sb.Completed += (_, _) => tcs.TrySetResult(true);
        sb.Begin();

        return tcs.Task;
    }

    private void ConfigureWindowChrome()
    {
        // The window paints its own frosted-glass background (AppRoot uses
        // FrostedGlassBrush), so no system backdrop — the window no longer blurs
        // whatever is behind it. Closed is still wired for carousel/timer cleanup.
        SystemBackdrop = null;
        Closed += Window_Closed;
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBarDragRegion);

        var hwnd = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        _appWindow = AppWindow.GetFromWindowId(windowId);
        var iconPath = Path.Combine(AppContext.BaseDirectory, "launcher_icon.ico");
        if (File.Exists(iconPath))
        {
            _appWindow.SetIcon(iconPath);
        }
        _appWindow.Resize(new SizeInt32(1320, 900));

        if (!AppWindowTitleBar.IsCustomizationSupported())
        {
            return;
        }

        var titleBar = _appWindow.TitleBar;
        titleBar.IconShowOptions = IconShowOptions.HideIconAndSystemMenu;
        titleBar.BackgroundColor = Colors.Transparent;
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.InactiveBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;

        UpdateTitleBarInsets(titleBar);
    }

    private void UpdateTitleBarInsets(AppWindowTitleBar titleBar)
    {
        LeftInsetColumn.Width = new GridLength(titleBar.LeftInset);
        RightInsetColumn.Width = new GridLength(titleBar.RightInset);
    }

    private bool TrySetAcrylicBackdrop()
    {
        if (!DesktopAcrylicController.IsSupported())
        {
            return false;
        }

        _dispatcherQueueHelper = new WindowsSystemDispatcherQueueHelper();
        _dispatcherQueueHelper.EnsureWindowsSystemDispatcherQueueController();

        _backdropConfig = new SystemBackdropConfiguration { IsInputActive = true };
        SetConfigurationSourceTheme();

        Activated += Window_Activated;
        Closed += Window_Closed;
        if (Content is FrameworkElement fe)
        {
            fe.ActualThemeChanged += Window_ThemeChanged;
        }

        _acrylicController = new DesktopAcrylicController
        {
            Kind = DesktopAcrylicKind.Default,
            TintColor = Colors.Black,
            FallbackColor = Colors.Black,
            TintOpacity = AcrylicTintOpacity,
            LuminosityOpacity = AcrylicLuminosityOpacity,
        };

        _acrylicController.AddSystemBackdropTarget(this.As<ICompositionSupportsSystemBackdrop>());
        _acrylicController.SetSystemBackdropConfiguration(_backdropConfig);
        return true;
    }

    private void Window_Activated(object sender, WindowActivatedEventArgs args)
    {
        if (_backdropConfig is not null)
        {
            _backdropConfig.IsInputActive = args.WindowActivationState != WindowActivationState.Deactivated;
        }
    }

    private void Window_Closed(object sender, WindowEventArgs args)
    {
        _carouselTimer?.Stop();
        _carouselTimer = null;

        if (_acrylicController is not null)
        {
            _acrylicController.Dispose();
            _acrylicController = null;
        }
        if (Content is FrameworkElement fe)
        {
            fe.ActualThemeChanged -= Window_ThemeChanged;
        }
        Activated -= Window_Activated;
        _backdropConfig = null;
    }

    private void Window_ThemeChanged(FrameworkElement sender, object args)
    {
        SetConfigurationSourceTheme();
    }

    private void SetConfigurationSourceTheme()
    {
        if (_backdropConfig is null || Content is not FrameworkElement fe)
        {
            return;
        }
        _backdropConfig.Theme = fe.ActualTheme switch
        {
            ElementTheme.Dark => SystemBackdropTheme.Dark,
            ElementTheme.Light => SystemBackdropTheme.Light,
            _ => SystemBackdropTheme.Default,
        };
    }

    private async void NavigationView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
        {
            await NavigateToSectionAsync(tag);
        }
    }

    private void ShowSection(string tag)
    {
        PlaySection.Visibility = tag == "play" ? Visibility.Visible : Visibility.Collapsed;
        ServersSection.Visibility = tag == "servers" ? Visibility.Visible : Visibility.Collapsed;
        ModsSection.Visibility = tag == "mods" ? Visibility.Visible : Visibility.Collapsed;
        SettingsSection.Visibility = tag == "settings" ? Visibility.Visible : Visibility.Collapsed;
        _currentSection = tag;
    }

    private async Task NavigateToSectionAsync(string tag)
    {
        // Order matters: check the animation FIRST. While a transition runs,
        // _currentSection still holds the OLD section (it is only updated when the
        // animation completes). So a "switch away then back" performed mid-animation
        // would otherwise hit the `tag == _currentSection` guard and be dropped,
        // leaving the content stuck on the in-flight target. Record the latest
        // request unconditionally; the running loop coalesces to it when it finishes.
        if (_isSectionAnimating)
        {
            _pendingSection = tag;
            return;
        }

        if (tag == _currentSection)
        {
            return;
        }

        _isSectionAnimating = true;
        try
        {
            var target = tag;
            while (target != _currentSection)
            {
                var next = SectionFor(target);
                if (next is null)
                {
                    break;
                }
                var prev = SectionFor(_currentSection);

                if (prev is not null && prev != next)
                {
                    await AnimateSectionAsync(prev, fadeIn: false);
                    prev.Visibility = Visibility.Collapsed;
                }

                next.Visibility = Visibility.Visible;
                if (target == "play") ViewModel.Play.RefreshFavorites();
                await AnimateSectionAsync(next, fadeIn: true);
                _currentSection = target;

                // Clicks that arrived during the animations above are coalesced here.
                target = _pendingSection ?? _currentSection;
                _pendingSection = null;
            }
        }
        finally
        {
            _isSectionAnimating = false;
            _pendingSection = null;
        }
    }

    private FrameworkElement? SectionFor(string tag) => tag switch
    {
        "play" => PlaySection,
        "servers" => ServersSection,
        "mods" => ModsSection,
        "settings" => SettingsSection,
        _ => null,
    };

    private static Task AnimateSectionAsync(UIElement element, bool fadeIn)
    {
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var compositor = visual.Compositor;

        var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);

        var opacity = compositor.CreateScalarKeyFrameAnimation();
        opacity.Duration = TimeSpan.FromMilliseconds(fadeIn ? 220 : 120);
        opacity.InsertKeyFrame(0f, fadeIn ? 0f : 1f);
        opacity.InsertKeyFrame(1f, fadeIn ? 1f : 0f);
        visual.StartAnimation("Opacity", opacity);

        var slide = compositor.CreateVector3KeyFrameAnimation();
        slide.Duration = TimeSpan.FromMilliseconds(fadeIn ? 260 : 140);
        slide.InsertKeyFrame(0f, fadeIn ? new Vector3(0f, 14f, 0f) : Vector3.Zero);
        slide.InsertKeyFrame(1f, fadeIn ? Vector3.Zero : new Vector3(0f, -8f, 0f));
        visual.StartAnimation("Translation", slide);

        var tcs = new TaskCompletionSource<bool>();
        batch.Completed += (_, _) => tcs.TrySetResult(true);
        batch.End();
        return tcs.Task;
    }

    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ViewModel.Launch();
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Launch failed", ex.Message);
        }
    }

    private async void Reconnect_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ViewModel.ReconnectLastServer();
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Reconnect failed", ex.Message);
        }
    }

    private void Forget_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ForgetLastServer();
    }

    private void BrowseServers_Click(object sender, RoutedEventArgs e)
    {
        RootNavigation.SelectedItem = ServersNavItem;
    }

    private async void QuickConnect_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ViewModel.Play.QuickConnect();
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Connect failed", ex.Message);
        }
    }

    private async void Favorite_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not SavedServer server) return;
        try
        {
            ViewModel.Play.ConnectFavorite(server);
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Connect failed", ex.Message);
        }
    }

    private async void LaunchWithoutServer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ViewModel.LaunchWithoutServer();
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Launch failed", ex.Message);
        }
    }

    private async void QueryServer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.QueryServerAsync();
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Server query", ex.Message);
        }
    }

    private async void LoadPublicServers_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.LoadPublicServersAsync();
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Load public servers failed", ex.Message);
        }
    }

    private async void AddFavorite_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ViewModel.AddFavorite();
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Favorites", ex.Message);
        }
    }

    private void RemoveServer_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.RemoveSelectedServer();
    }


    private async void UseServerForConnect_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ViewModel.UseSelectedServerForConnect();
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Direct connect", ex.Message);
        }
    }

    private void RefreshMods_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.RefreshMods();
    }

    private void SelectAllMods_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SelectAllMods();
    }

    private void ClearMods_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ClearMods();
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SaveProfile();
    }

    private void AutoDetect_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.AutoDetect();
    }

    private async void OpenOfficialLauncher_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ViewModel.OpenOfficialLauncher();
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Open failed", ex.Message);
        }
    }

    private void OpenWorkshop_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.OpenWorkshop();
    }

    private void OpenGameFolder_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.OpenGameFolder();
    }

    private void RepairBattleEye_Click(object sender, RoutedEventArgs e)
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = "steam://validate/221100",
            UseShellExecute = true
        });
        ViewModel.SetStatus("Steam is verifying DayZ files and reinstalling BattlEye. Relaunch the game once Steam finishes.");
    }

    private async void ServerTile_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not ServerItem server) return;
        await ShowServerLaunchDialogAsync(server);
    }

    private async Task ShowServerLaunchDialogAsync(ServerItem server)
    {
        var installedMods = ViewModel.AllMods;
        var matches = server.Mods
            .Select(sm => (sm, installed: FindInstalledMod(sm, installedMods)))
            .ToList();

        var missingCount = matches.Count(m => m.installed is null);
        var canLaunch = server.Mods.Count == 0 || missingCount == 0;

        var root = new StackPanel { Spacing = 10, MaxWidth = 500 };

        // Stats row
        var statsRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        statsRow.Children.Add(MakeStatBadge("", server.PlayerText));
        statsRow.Children.Add(MakeStatBadge("", server.PingText));
        statsRow.Children.Add(MakeStatBadge("", server.PasswordText));
        if (!string.IsNullOrWhiteSpace(server.Map))
            statsRow.Children.Add(MakeStatBadge("", server.Map));
        root.Children.Add(statsRow);

        // IP row with copy button
        var ipText = $"{server.Address}:{server.GamePort}";
        var ipRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 2, 0, 0) };
        ipRow.Children.Add(new TextBlock
        {
            Text = ipText,
            FontSize = 12,
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(0xFF, 0xAA, 0xAA, 0xAA)),
            VerticalAlignment = VerticalAlignment.Center,
            FontFamily = new FontFamily("Consolas")
        });
        var copyIpBtn = new Button
        {
            Content = "Copy IP",
            Padding = new Thickness(8, 2, 8, 2),
            FontSize = 11
        };
        copyIpBtn.Click += (_, _) =>
        {
            var pkg = new DataPackage();
            pkg.SetText(ipText);
            Clipboard.SetContent(pkg);
        };
        ipRow.Children.Add(copyIpBtn);
        root.Children.Add(ipRow);

        if (server.Mods.Count == 0)
        {
            root.Children.Add(new TextBlock
            {
                Text = "No mods required — vanilla server.",
                FontSize = 13,
                Margin = new Thickness(0, 4, 0, 0),
                Foreground = new SolidColorBrush(Colors.LightGreen)
            });
        }
        else
        {
            root.Children.Add(new TextBlock
            {
                Text = $"Required mods ({server.Mods.Count})",
                FontSize = 15,
                Margin = new Thickness(0, 6, 0, 0)
            });

            var modListPanel = new StackPanel { Spacing = 6 };
            foreach (var (sm, installed) in matches)
                modListPanel.Children.Add(MakeModRow(sm, installed));

            root.Children.Add(new ScrollViewer
            {
                Content = modListPanel,
                MaxHeight = 220,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            });

            root.Children.Add(new TextBlock
            {
                Text = missingCount == 0
                    ? "All required mods are installed."
                    : $"{missingCount} mod{(missingCount == 1 ? "" : "s")} not found — subscribe on Steam Workshop.",
                FontSize = 12,
                Foreground = new SolidColorBrush(missingCount == 0 ? Colors.LightGreen : Colors.OrangeRed),
                TextWrapping = TextWrapping.Wrap
            });
        }

        PasswordBox? passwordBox = null;
        if (server.RequiresPassword)
        {
            root.Children.Add(new TextBlock
            {
                Text = "Server password",
                FontSize = 13,
                Margin = new Thickness(0, 10, 0, 4)
            });
            passwordBox = new PasswordBox { PlaceholderText = "Enter server password" };
            root.Children.Add(passwordBox);
        }

        var dialog = new ContentDialog
        {
            XamlRoot = RootNavigation.XamlRoot,
            Title = server.Name,
            Content = root,
            PrimaryButtonText = "Launch",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            IsPrimaryButtonEnabled = canLaunch
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary) return;

        try
        {
            var password = passwordBox?.Password ?? string.Empty;
            var modsToSelect = matches
                .Where(m => m.installed is not null)
                .Select(m => m.installed!)
                .ToList();
            ViewModel.LaunchServer(server, password, modsToSelect);
        }
        catch (Exception ex)
        {
            await ShowDialogAsync("Launch failed", ex.Message);
        }
    }

    private Border MakeStatBadge(string glyph, string text)
    {
        var bg = Application.Current.Resources.TryGetValue("SurfaceInsetBrush", out var b) ? b as Brush : null;
        var stroke = Application.Current.Resources.TryGetValue("StrokeSubtleBrush", out var s) ? s as Brush : null;
        var muted = Application.Current.Resources.TryGetValue("TextMutedBrush", out var mu) ? mu as Brush : null;
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        panel.Children.Add(new FontIcon { Glyph = glyph, FontSize = 12, Foreground = muted, VerticalAlignment = VerticalAlignment.Center });
        panel.Children.Add(new TextBlock { Text = text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
        return new Border
        {
            Padding = new Thickness(8, 4, 8, 4),
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1),
            Background = bg,
            BorderBrush = stroke,
            Child = panel
        };
    }

    private static UIElement MakeModRow(ServerMod sm, ModItem? installed)
    {
        var isInstalled = installed is not null;
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 2, 0, 2) };
        row.Children.Add(new FontIcon
        {
            Glyph = isInstalled ? "" : "",
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush(isInstalled ? Colors.LightGreen : Colors.OrangeRed)
        });
        row.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(sm.Name) ? sm.Id : sm.Name,
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center,
            MaxWidth = 280,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        row.Children.Add(new Border
        {
            Padding = new Thickness(6, 2, 6, 2),
            CornerRadius = new CornerRadius(3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = isInstalled ? "Installed" : "Missing",
                FontSize = 11,
                Foreground = new SolidColorBrush(isInstalled ? Colors.LightGreen : Colors.OrangeRed)
            }
        });
        return row;
    }

    private static ModItem? FindInstalledMod(ServerMod sm, IEnumerable<ModItem> installed)
    {
        if (!string.IsNullOrEmpty(sm.Id))
        {
            var byId = installed.FirstOrDefault(m =>
                m.Path.EndsWith("\\" + sm.Id, StringComparison.OrdinalIgnoreCase)
                || m.Path.EndsWith("/" + sm.Id, StringComparison.OrdinalIgnoreCase)
                || m.Name.Equals("@" + sm.Id, StringComparison.OrdinalIgnoreCase)
                || m.Name.Equals(sm.Id, StringComparison.OrdinalIgnoreCase));
            if (byId is not null) return byId;
        }
        if (!string.IsNullOrEmpty(sm.Name))
        {
            return installed.FirstOrDefault(m =>
                m.Name.Equals("@" + sm.Name, StringComparison.OrdinalIgnoreCase)
                || m.Name.Equals(sm.Name, StringComparison.OrdinalIgnoreCase)
                || m.Path.EndsWith("\\@" + sm.Name, StringComparison.OrdinalIgnoreCase));
        }
        return null;
    }

    private async Task ShowDialogAsync(string title, string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = RootNavigation.XamlRoot,
            Title = title,
            Content = new TextBlock
            {
                MaxWidth = 520,
                Text = message,
                TextWrapping = TextWrapping.WrapWholeWords
            },
            CloseButtonText = "OK",
            DefaultButton = ContentDialogButton.Close
        };

        await dialog.ShowAsync();
    }

    private sealed class WindowsSystemDispatcherQueueHelper
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct DispatcherQueueOptions
        {
            internal int dwSize;
            internal int threadType;
            internal int apartmentType;
        }

        [DllImport("CoreMessaging.dll")]
        private static extern int CreateDispatcherQueueController(
            [In] DispatcherQueueOptions options,
            [In, Out, MarshalAs(UnmanagedType.IUnknown)] ref object dispatcherQueueController);

        private object? _dispatcherQueueController;

        public void EnsureWindowsSystemDispatcherQueueController()
        {
            if (Windows.System.DispatcherQueue.GetForCurrentThread() is not null)
            {
                return;
            }

            if (_dispatcherQueueController is null)
            {
                DispatcherQueueOptions options = new()
                {
                    dwSize = Marshal.SizeOf<DispatcherQueueOptions>(),
                    threadType = 2,
                    apartmentType = 2,
                };

                object controller = null!;
                CreateDispatcherQueueController(options, ref controller);
                _dispatcherQueueController = controller;
            }
        }
    }
}

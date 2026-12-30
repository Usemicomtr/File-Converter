using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Usemi.FileConverter.App.ViewModels;
using Usemi.FileConverter.App.Views;
using Usemi.FileConverter.Core.Interfaces;
using Usemi.FileConverter.Infrastructure.Configuration;
using Usemi.FileConverter.Infrastructure.Database;
using Usemi.FileConverter.Infrastructure.FFmpeg;
using Usemi.FileConverter.Infrastructure.FFprobe;
using Usemi.FileConverter.Infrastructure.FileSystem;
using Usemi.FileConverter.Infrastructure.Localization;
using Usemi.FileConverter.Platform.Linux.FileManager;
using Usemi.FileConverter.Platform.Windows.Explorer;

namespace Usemi.FileConverter.App;

public sealed class App : Application
{
    public static ServiceProvider? Services { get; private set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Information));
        services.AddSingleton<IConfigurationService, JsonConfigurationService>();
        services.AddSingleton<IDependencyManager, FFmpegDependencyManager>();
        services.AddSingleton<IHardwareDetector, HardwareDetector>();
        services.AddSingleton<IMediaProbeService, FFprobeMediaService>();
        services.AddSingleton<IConversionEngine, FFmpegConversionEngine>();
        services.AddSingleton<IHistoryRepository, SqliteHistoryRepository>();
        services.AddSingleton<IPresetRepository, JsonPresetRepository>();
        services.AddSingleton<IExternalLauncher, ExternalLauncher>();
        services.AddSingleton<ILocalizationService, JsonLocalizationService>();
        services.AddSingleton<IPlatformIntegrationService>(_ =>
            OperatingSystem.IsWindows()
                ? new WindowsExplorerIntegrationService()
                : new LinuxFileManagerIntegrationService());
        services.AddSingleton<MainWindowViewModel>();

        Services = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var vm = Services.GetRequiredService<MainWindowViewModel>();
            var window = new MainWindow { DataContext = vm };
            desktop.MainWindow = window;
            _ = vm.InitializeAsync(Program.StartupArgs);
        }

        base.OnFrameworkInitializationCompleted();
    }

    public static void ApplyTheme(string theme)
    {
        if (Current is null) return;
        Current.RequestedThemeVariant = theme.ToLowerInvariant() switch
        {
            "light" => ThemeVariant.Light,
            "dark" => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }
}

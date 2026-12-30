using Avalonia.Controls;
using Avalonia.Interactivity;
using Usemi.FileConverter.App.ViewModels;
using Usemi.FileConverter.Core.Presets;

namespace Usemi.FileConverter.App.Views;

public sealed partial class PresetsView : UserControl
{
    public PresetsView() => InitializeComponent();

    private void OnApplyPresetClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is Button { Tag: ConversionPreset preset })
            vm.ApplyPresetCommand.Execute(preset);
    }

    private void OnDeletePresetClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is Button { Tag: ConversionPreset preset })
            vm.DeletePresetCommand.Execute(preset);
    }
}

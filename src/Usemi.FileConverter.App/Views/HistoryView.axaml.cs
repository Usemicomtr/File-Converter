using Avalonia.Controls;
using Avalonia.Interactivity;
using Usemi.FileConverter.App.ViewModels;
using Usemi.FileConverter.Core.Dependencies;

namespace Usemi.FileConverter.App.Views;

public sealed partial class HistoryView : UserControl
{
    public HistoryView() => InitializeComponent();

    private void OnOpenFileClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is Button { Tag: HistoryRecord record })
            vm.OpenHistoryFileCommand.Execute(record);
    }

    private void OnOpenFolderClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is Button { Tag: HistoryRecord record })
            vm.OpenHistoryFolderCommand.Execute(record);
    }

    private void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is Button { Tag: HistoryRecord record })
            vm.DeleteHistoryRecordCommand.Execute(record);
    }
}

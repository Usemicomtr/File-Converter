using Avalonia.Controls;
using Avalonia.Interactivity;
using Usemi.FileConverter.App.ViewModels;

namespace Usemi.FileConverter.App.Views;

public sealed partial class QueueView : UserControl
{
    public QueueView() => InitializeComponent();

    private void OnCancelItemClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is Button { Tag: QueueItemViewModel item })
            vm.CancelQueueItemCommand.Execute(item);
    }

    private void OnRetryItemClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is Button { Tag: QueueItemViewModel item })
            vm.RetryQueueItemCommand.Execute(item);
    }

    private void OnRemoveItemClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is Button { Tag: QueueItemViewModel item })
            vm.RemoveQueueItemCommand.Execute(item);
    }
}

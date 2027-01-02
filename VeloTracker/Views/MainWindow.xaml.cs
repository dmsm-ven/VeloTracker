using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Data;
using VeloTracker.ViewModels;
using Wpf.Ui.Controls;

namespace VeloTracker.Views;

public partial class MainWindow : FluentWindow
{
    private bool _rightClickOnRow;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.LoadEventsCommand.ExecuteAsync(null);
    }

    private void RideDurationTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel && sender is System.Windows.Controls.TextBox textBox)
            viewModel.UpdateRideDurationFromText(textBox.Text);
    }

    private void RideDurationClock_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || sender is not System.Windows.Controls.Button button)
            return;

        if (int.TryParse(button.Tag?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var hourIndex))
            viewModel.CycleRideDurationClock(hourIndex);
    }

    // ПКМ по строке выделяет её, чтобы контекстное меню работало именно с ней.
    private void HistoryGrid_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var row = FindAncestor<System.Windows.Controls.DataGridRow>(e.OriginalSource as DependencyObject);
        _rightClickOnRow = row is not null;
        if (row is null) return;

        row.IsSelected = true;
        row.Focus();
    }

    // Меню показывается только над строкой (не над заголовком и не над пустым местом).
    private void HistoryGrid_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        var keyboardInvoked = e.CursorLeft < 0;
        var hasTarget = keyboardInvoked ? (sender as System.Windows.Controls.DataGrid)?.SelectedItem is not null : _rightClickOnRow;
        if (!hasTarget) e.Handled = true;
        _rightClickOnRow = false;
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match) return match;
            current = current is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }
        return null;
    }
}


public sealed class RideClockValueConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var total = value is int minutes ? minutes : 0;
        if (!int.TryParse(parameter?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var hourIndex))
            return "0";

        var baseMinutes = hourIndex * 60;
        var localMinutes = total == 0 ? 0 :
            total >= baseMinutes - 45 && total <= baseMinutes
                ? total - (baseMinutes - 60)
                : 0;
        return localMinutes.ToString(CultureInfo.InvariantCulture);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class RideClockAngleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var display = new RideClockValueConverter().Convert(value, targetType, parameter, culture)?.ToString();
        return display switch
        {
            "15" => 90d,
            "30" => 180d,
            "45" => 270d,
            _ => 0d
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

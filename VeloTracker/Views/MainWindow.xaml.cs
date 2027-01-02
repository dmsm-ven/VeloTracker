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


public sealed class RideClockAngleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var totalMinutes = value is int minutes ? Math.Clamp(minutes, 0, 360) : 0;
        if (!int.TryParse(parameter?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var hourIndex))
            return 0d;

        var clockMinutes = Math.Clamp(totalMinutes - ((hourIndex - 1) * 60), 0, 60);
        return clockMinutes switch
        {
            15 => 90d,
            30 => 180d,
            45 => 270d,
            _ => 0d
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class RideClockFaceFillConverter : IValueConverter
{
    private static readonly Brush CompletedBrush = new SolidColorBrush(Color.FromRgb(105, 105, 105));
    private static readonly Brush NormalBrush = new SolidColorBrush(Color.FromRgb(32, 32, 32));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var total = value is int minutes ? Math.Clamp(minutes, 0, 360) : 0;
        if (!int.TryParse(parameter?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var hourIndex))
            return NormalBrush;

        // Only fully elapsed hours to the left are highlighted; every clock remains clickable.
        return total >= hourIndex * 60 ? CompletedBrush : NormalBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class RideClockPartialFillGeometryConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var totalMinutes = value is int minutes ? Math.Clamp(minutes, 0, 360) : 0;
        if (!int.TryParse(parameter?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var hourIndex))
            return Geometry.Empty;

        var elapsedMinutes = Math.Clamp(totalMinutes - ((hourIndex - 1) * 60), 0, 60);
        if (elapsedMinutes is not (15 or 30 or 45))
            return Geometry.Empty;

        var angle = elapsedMinutes / 60d * 360d;
        var radians = angle * Math.PI / 180d;
        const double center = 27d;
        const double radius = 25d;

        var end = new Point(
            center + radius * Math.Sin(radians),
            center - radius * Math.Cos(radians));

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(center, center), true, true);
            context.LineTo(new Point(center, center - radius), true, false);
            context.ArcTo(end, new Size(radius, radius), 0,
                angle > 180d, SweepDirection.Clockwise, true, false);
        }

        geometry.Freeze();
        return geometry;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class RideDurationLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var total = value is int minutes ? Math.Clamp(minutes, 0, 360) : 0;
        var hours = total / 60;
        var remainingMinutes = total % 60;

        if (total == 0)
            return "Среднее время";

        var hourWord = hours % 10 == 1 && hours % 100 != 11 ? "час" :
            hours % 10 is >= 2 and <= 4 && (hours % 100 < 12 || hours % 100 > 14) ? "часа" : "часов";

        if (hours == 0)
            return $"Среднее время ({remainingMinutes} мин.)";

        return remainingMinutes == 0
            ? $"Среднее время ({hours} {hourWord})"
            : $"Среднее время ({hours} {hourWord} {remainingMinutes} мин.)";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Quorum.UI.Services;

public sealed record NavItemEntry(
    Button Button,
    Border Indicator,
    Path Icon,
    TextBlock Label,
    UIElement Page);

public static class NavRailHelper
{
    public static void ApplyRailState(
        ColumnDefinition navColumn,
        Grid railGrid,
        bool collapsed,
        Button toggleBtn,
        Path toggleIcon,
        TextBlock toggleLabel,
        IReadOnlyList<NavItemEntry> items,
        Button logoutBtn,
        Path logoutIcon,
        TextBlock logoutLabel,
        params FrameworkElement[] expandedOnlyElements)
    {
        navColumn.Width = new GridLength(collapsed ? 64 : 226);
        railGrid.Margin = collapsed ? new Thickness(8, 6, 8, 0) : new Thickness(10, 6, 10, 0);

        Visibility labelVis = collapsed ? Visibility.Collapsed : Visibility.Visible;
        Thickness btnPad = collapsed ? new Thickness(0, 10, 0, 10) : new Thickness(8, 9, 8, 9);
        HorizontalAlignment btnAlign = collapsed ? HorizontalAlignment.Center : HorizontalAlignment.Left;

        toggleBtn.Padding = btnPad;
        toggleBtn.HorizontalContentAlignment = btnAlign;
        toggleIcon.Margin = new Thickness(collapsed ? 0 : 4, 0, 0, 0);
        toggleLabel.Visibility = labelVis;

        logoutBtn.Padding = btnPad;
        logoutBtn.HorizontalContentAlignment = btnAlign;
        logoutIcon.Margin = new Thickness(collapsed ? 0 : 4, 0, 0, 0);
        logoutLabel.Visibility = labelVis;

        foreach (NavItemEntry item in items)
        {
            item.Button.Padding = btnPad;
            item.Button.HorizontalContentAlignment = btnAlign;
            item.Indicator.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            item.Icon.Margin = new Thickness(collapsed ? 0 : 2, 0, 0, 0);
            item.Label.Visibility = labelVis;
        }

        foreach (FrameworkElement element in expandedOnlyElements)
        {
            element.Visibility = labelVis;
        }
    }

    public static void SelectPage(
        FrameworkElement resourceHost,
        int activeIndex,
        IReadOnlyList<NavItemEntry> items,
        ScrollViewer? scrollHost = null)
    {
        Brush surface = resourceHost.TryFindResource("BgSurfaceBrush") as Brush ?? Brushes.Transparent;
        Brush accent = resourceHost.TryFindResource("AccentPrimaryBrush") as Brush ?? Brushes.DodgerBlue;
        Brush secondary = resourceHost.TryFindResource("TextSecondaryBrush") as Brush ?? Brushes.Gray;
        Brush primary = resourceHost.TryFindResource("TextPrimaryBrush") as Brush ?? Brushes.Black;

        for (int i = 0; i < items.Count; i++)
        {
            bool active = i == activeIndex;
            NavItemEntry item = items[i];
            item.Button.Background = active ? surface : Brushes.Transparent;
            item.Indicator.Background = active ? accent : Brushes.Transparent;
            item.Icon.Stroke = active ? accent : secondary;
            item.Label.Foreground = active ? primary : secondary;
            item.Label.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
            item.Page.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        }

        scrollHost?.ScrollToTop();
    }
}

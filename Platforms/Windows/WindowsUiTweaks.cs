using System.Runtime.CompilerServices;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using WinComboBox = Microsoft.UI.Xaml.Controls.ComboBox;
using WinGrid = Microsoft.UI.Xaml.Controls.Grid;
using WinHorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment;
using WinNavigationView = Microsoft.UI.Xaml.Controls.NavigationView;
using WinNavigationViewPaneDisplayMode = Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode;
using WinThickness = Microsoft.UI.Xaml.Thickness;
using WinVerticalAlignment = Microsoft.UI.Xaml.VerticalAlignment;

namespace FocusLog.Platforms.Windows;

/// <summary>
/// Windows-only presentation tweaks for native controls that can't be expressed in shared XAML.
/// </summary>
internal static class WindowsUiTweaks
{
    // Keep the top tab strip in the same centered max-width container as the page content
    // (see the 1000-unit containers in the page XAML) and inset the first tab so its
    // selection pill lines up with the cards' left edge (container padding 24 - pill margin 4).
    private const double ContentMaxWidth = 1000;
    private const double ContentLeadingInset = 20;
    private static readonly ConditionalWeakTable<WinComboBox, object> PlaceholderHooked = new();

    /// <summary>
    /// Renders a Picker's Title as an in-control placeholder instead of a header stacked above the dropdown.
    /// </summary>
    public static void ConfigurePickerPlaceholder()
    {
        PickerHandler.Mapper.AppendToMapping(nameof(IPicker.Title), (handler, picker) =>
        {
            if (handler.PlatformView is WinComboBox comboBox)
            {
                // MAUI maps Picker.Title to ComboBox.Header on Windows; keep the title inside the box instead.
                comboBox.Header = null;
                comboBox.PlaceholderText = picker.Title ?? string.Empty;

                if (PlaceholderHooked.TryAdd(comboBox, new object()))
                {
                    comboBox.RegisterPropertyChangedCallback(WinComboBox.HeaderProperty, static (sender, _) =>
                    {
                        var box = (WinComboBox)sender;
                        if (box.Header is not null)
                        {
                            box.Header = null;
                        }
                    });
                }
            }
        });
    }

    /// <summary>
    /// Constrains the Shell top tab strip to the same centered max width as the page content.
    /// </summary>
    public static void AlignShellTabs(Microsoft.Maui.Controls.Shell shell)
    {
        if (shell.Handler?.PlatformView is not FrameworkElement root)
        {
            return;
        }

        if (TryAlignTabs(root))
        {
            return;
        }

        void OnLayoutUpdated(object? sender, object e)
        {
            if (TryAlignTabs(root))
            {
                root.LayoutUpdated -= OnLayoutUpdated;
            }
        }

        root.LayoutUpdated += OnLayoutUpdated;
    }

    private static bool TryAlignTabs(FrameworkElement root)
    {
        var navigationView = FindDescendant<WinNavigationView>(root, view => view.PaneDisplayMode == WinNavigationViewPaneDisplayMode.Top);
        if (navigationView is null)
        {
            return false;
        }

        var topNavGrid = FindDescendantByName<WinGrid>(navigationView, "TopNavGrid");
        if (topNavGrid is null)
        {
            return false;
        }

        topNavGrid.MaxWidth = double.PositiveInfinity;
        topNavGrid.HorizontalAlignment = WinHorizontalAlignment.Left;
        topNavGrid.VerticalAlignment = WinVerticalAlignment.Stretch;

        void Update()
        {
            var rootWidth = root.ActualWidth > 0 ? root.ActualWidth : navigationView.ActualWidth;
            if (rootWidth <= 0)
            {
                return;
            }

            var containerWidth = Math.Min(ContentMaxWidth, rootWidth);
            var containerLeft = (rootWidth - containerWidth) / 2d;
            var gridLeft = Math.Min(containerLeft + ContentLeadingInset, rootWidth);
            var gridWidth = Math.Max(0, Math.Min(ContentMaxWidth, rootWidth - gridLeft));

            topNavGrid.Width = gridWidth;
            topNavGrid.Margin = new WinThickness(gridLeft, 0, 0, 0);
        }

        Update();
        root.SizeChanged += (_, _) => Update();
        return true;
    }

    private static T? FindDescendant<T>(DependencyObject root, Func<T, bool> predicate)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T typed && predicate(typed))
            {
                return typed;
            }

            var result = FindDescendant(child, predicate);
            if (result is not null)
            {
                return result;
            }
        }

        return null;
    }

    private static T? FindDescendantByName<T>(DependencyObject root, string name)
        where T : FrameworkElement
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T typed && typed.Name == name)
            {
                return typed;
            }

            var result = FindDescendantByName<T>(child, name);
            if (result is not null)
            {
                return result;
            }
        }

        return null;
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using LP.UI.ViewModels.ProtectionAreas;

namespace LP.UI.Views;

public partial class ProtectionAreasPage : UserControl
{
    public ProtectionAreasPage()
    {
        InitializeComponent();

        AreasGrid.PreviewMouseLeftButtonUp += OnGridMouseUp;
    }

    // A click on a row toggles its check; a click on the checkbox itself is left to the checkbox.
    private void OnGridMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source
            || FindAncestor<ToggleButton>(source) is not null
            || FindAncestor<DataGridRow>(source) is not { Item: ProtectionAreaItemViewModel item }
            || DataContext is not ProtectionAreasPageViewModel page)
            return;

        page.ToggleCommand.Execute(item);
    }

    private static T? FindAncestor<T>(DependencyObject element) where T : DependencyObject
    {
        // a run of text is not a visual: its parent is found in the logical tree
        for (DependencyObject? current = element; current is not null;
             current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
        {
            if (current is T match)
                return match;
        }

        return null;
    }
}

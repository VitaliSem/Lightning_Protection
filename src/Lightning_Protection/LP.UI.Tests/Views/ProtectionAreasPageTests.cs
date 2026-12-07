using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.ProtectionAreas;
using LP.UI.Views;
using static LP.UI.Tests.Fakes.FakeProtectionAreaRepository;

namespace LP.UI.Tests.Views;

// Renders the page in a real window: the header checkbox and the row checkboxes are bound through the grid,
// which the view model tests cannot see.
public class ProtectionAreasPageTests
{
    private readonly FakeProtectionAreaRepository _areas = new();

    [Fact]
    public void HeaderCheckbox_ShowsAndSetsTheChecksOfTheRows()
    {
        _areas.SetAreas(Area("a1"), Area("a2"));

        WithWindow((page, window) =>
        {
            var header = FindAll<CheckBox>(window).Single(c => AutomationProperties.GetName(c) == "Select all");
            Assert.False(header.IsChecked);

            RowChecks(window)[0].IsChecked = true;
            Pump();
            Assert.Null(header.IsChecked);

            header.IsChecked = true;
            Pump();
            Assert.All(RowChecks(window), c => Assert.True(c.IsChecked));
            Assert.Equal(2, page.SelectedCount);
        });
    }

    private static List<CheckBox> RowChecks(Window window)
    {
        Pump();
        return FindAll<CheckBox>(window).Where(c => c.DataContext is ProtectionAreaItemViewModel).ToList();
    }

    private void WithWindow(Action<ProtectionAreasPageViewModel, Window> test)
    {
        Exception? error = null;

        var thread = new Thread(() =>
        {
            var window = new Window { Width = 800, Height = 600, ShowInTaskbar = false };

            try
            {
                var page = new ProtectionAreasPageViewModel(_areas, new FakeDialogService());
                page.Refresh();
                window.Content = new ProtectionAreasPage { DataContext = page };
                window.Show();
                Pump();

                test(page, window);
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                window.Close();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error is not null)
            throw error;
    }

    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private static List<T> FindAll<T>(DependencyObject root) where T : DependencyObject
    {
        var found = new List<T>();

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);

            if (child is T match)
                found.Add(match);

            found.AddRange(FindAll<T>(child));
        }

        return found;
    }
}

using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.LightningProtectors;
using LP.UI.Views.Dialogs;

namespace LP.UI.Tests.Views;

// Renders the catalog dialog in a real window: the list and the read-only fields are bound to the view model.
public class LightningProtectorCatalogDialogTests
{
    private readonly FakeLightningProtectorRecordRepository _records = new();

    [Fact]
    public void Fields_ShowTheSelectedRecordAndCannotBeChanged()
    {
        _records.Add("Rod 1");
        _records.Add("Mast 2", "Air mast", 45, "Lattice, sectional");

        WithDialog((catalog, dialog) =>
        {
            Named<ListBox>(dialog, "Catalog records").SelectedIndex = 1;
            Pump();

            var title = Named<TextBox>(dialog, "Title");
            var height = Named<TextBox>(dialog, "Protector height");
            var type = Named<TextBox>(dialog, "Type");
            var description = Named<TextBox>(dialog, "Description");
            Assert.Equal("Mast 2", title.Text);
            Assert.Equal("45.00", height.Text);
            Assert.Equal("Air mast", type.Text);
            Assert.Equal("Lattice, sectional", description.Text);
            Assert.All([title, height, type, description], box => Assert.False(box.IsEnabled));
            Assert.True(Named<Button>(dialog, "Insert on drawing").IsEnabled);
            // The name is asked on the drawing for every placement, not in the dialog.
            Assert.DoesNotContain(FindAll<TextBox>(dialog), box => AutomationProperties.GetName(box) == "Name");
        });
    }

    [Fact]
    public void EmptyCatalog_ShowsTheHintAndCannotInsert() =>
        WithDialog((catalog, dialog) =>
        {
            Assert.True(Named<StackPanel>(dialog, "Empty catalog").IsVisible);
            Assert.False(Named<ListBox>(dialog, "Catalog records").IsVisible);
            Assert.False(Named<Button>(dialog, "Insert on drawing").IsEnabled);
        });

    [Fact]
    public void NoMatches_ShowsTheHintAndCannotInsert()
    {
        _records.Add("Rod 1");

        WithDialog((catalog, dialog) =>
        {
            Named<TextBox>(dialog, "Search").Text = "zzz";
            // Typing in code is no user input, so WPF does not query the commands again on its own.
            CommandManager.InvalidateRequerySuggested();
            Pump();

            Assert.True(Named<TextBlock>(dialog, "No matches").IsVisible);
            Assert.False(Named<StackPanel>(dialog, "Empty catalog").IsVisible);
            Assert.False(Named<Button>(dialog, "Insert on drawing").IsEnabled);
        });
    }

    private void WithDialog(Action<LightningProtectorCatalogViewModel, Window> test)
    {
        Exception? error = null;

        var thread = new Thread(() =>
        {
            Window? dialog = null;

            try
            {
                var catalog = new LightningProtectorCatalogViewModel(_records, new FakeLightningProtectorRepository(),
                    @"D:\Projects\LP\rods_catalog.sqlite");
                dialog = new LightningProtectorCatalogDialog(catalog) { ShowInTaskbar = false };
                dialog.Show();
                Pump();

                test(catalog, dialog);
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                dialog?.Close();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error is not null)
            throw error;
    }

    private static T Named<T>(DependencyObject root, string name) where T : DependencyObject =>
        FindAll<T>(root).Single(c => AutomationProperties.GetName(c) == name);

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

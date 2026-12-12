using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.Settings;
using LP.UI.Views.Dialogs;

namespace LP.UI.Tests.Views;

// Renders the records dialog in a real window: the grid selection and the form fields are bound to the view model.
public class LightningProtectorRecordsDialogTests
{
    private readonly FakeLightningProtectorRecordRepository _repository = new();

    [Fact]
    public void SelectingARow_FillsTheForm() =>
        WithDialog((records, dialog) =>
        {
            var grid = Named<DataGrid>(dialog, "Database records");
            Assert.Equal(2, grid.Items.Count);
            Assert.False(Named<Button>(dialog, "Update").IsEnabled);

            grid.SelectedIndex = 1;
            Pump();

            Assert.Same(records.Records[1], records.SelectedRecord);
            Assert.Equal("Rod 2", Named<TextBox>(dialog, "Name").Text);
            Assert.True(Named<Button>(dialog, "Update").IsEnabled);
        });

    [Fact]
    public void TypedValues_AreAddedToTheGrid() =>
        WithDialog((records, dialog) =>
        {
            Named<TextBox>(dialog, "Name").Text = "Mast 3";
            Named<TextBox>(dialog, "Height").Text = "40";
            Pump();

            records.AddCommand.Execute(null);
            Pump();

            Assert.Equal(3, Named<DataGrid>(dialog, "Database records").Items.Count);
            Assert.True(Named<TextBlock>(dialog, "Records status").IsVisible);
        });

    [Fact]
    public void Operations_KeepTheWindowSize() =>
        WithDialog((records, dialog) =>
        {
            var height = dialog.ActualHeight;
            Assert.True(Named<TextBlock>(dialog, "Records hint").IsVisible);

            Named<DataGrid>(dialog, "Database records").SelectedIndex = 0;
            Pump();
            Assert.Equal(height, dialog.ActualHeight);

            records.ClearSelectionCommand.Execute(null);
            Named<TextBox>(dialog, "Name").Text = "Mast 3";
            Named<TextBox>(dialog, "Height").Text = "40";
            Named<TextBox>(dialog, "Description").Text = string.Join(Environment.NewLine, Enumerable.Repeat("A long description line", 8));
            records.AddCommand.Execute(null);
            Pump();
            Assert.True(Named<TextBlock>(dialog, "Records status").IsVisible);
            Assert.False(Named<TextBlock>(dialog, "Records hint").IsVisible);
            Assert.Equal(height, dialog.ActualHeight);

            records.ClearSelectionCommand.Execute(null);
            records.AddCommand.Execute(null);
            Pump();
            Assert.True(records.HasErrors);
            Assert.Equal(height, dialog.ActualHeight);

            Named<TextBox>(dialog, "Name").Text = "Mast 4";
            Named<TextBox>(dialog, "Height").Text = "40";
            _repository.Failure = string.Join(" ", Enumerable.Repeat("The lightning protectors cannot be created: database is locked.", 4));
            records.AddCommand.Execute(null);
            Pump();
            Assert.True(Named<TextBlock>(dialog, "Records error").IsVisible);
            Assert.Equal(height, dialog.ActualHeight);
        });

    private void WithDialog(Action<LightningProtectorRecordsViewModel, Window> test)
    {
        Exception? error = null;

        var thread = new Thread(() =>
        {
            Window? dialog = null;

            try
            {
                _repository.Add("Rod 1");
                _repository.Add("Rod 2", heightM: 45);
                var records = new LightningProtectorRecordsViewModel(_repository, @"D:\Projects\LP\rods_catalog.sqlite");
                dialog = new LightningProtectorRecordsDialog(records) { ShowInTaskbar = false };
                dialog.Show();
                Pump();

                test(records, dialog);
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

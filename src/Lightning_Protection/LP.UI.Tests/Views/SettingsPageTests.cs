using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using LP.Core.Models.Settings;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.Settings;
using LP.UI.Views;

namespace LP.UI.Tests.Views;

// Renders the page in a real window: each tab is bound to its own view model through the page, which the view model
// tests cannot see.
public class SettingsPageTests
{
    private readonly FakeSettingsStore _store = new();
    private readonly FakeDrawingSettingsRepository _drawing = new();
    private readonly FakeDatabaseConnection _database = new();

    [Fact]
    public void GeneralTab_ShowsTheSavedLanguage() =>
        WithWindow((page, window) =>
        {
            var language = Named<ComboBox>(window, "Interface language");

            Assert.Same(page.General.SelectedLanguage, language.SelectedItem);
            Assert.Equal(LanguageOption.EnglishCode, ((LanguageOption)language.SelectedItem).Code);
        });

    [Fact]
    public void DrawingTab_ShowsThePrecisionOfTheDrawing() =>
        WithWindow((page, window) =>
        {
            page.IsDrawingTabSelected = true;
            Pump();

            Assert.Equal("2", Named<TextBox>(window, "Decimal places").Text);
        });

    [Fact]
    public void DrawingTab_ChosenTextStyle_GoesToTheDrawingSettings() =>
        WithWindow((page, window) =>
        {
            page.IsDrawingTabSelected = true;
            Pump();

            var select = Named<ComboBox>(window, "Text style");
            Assert.Equal("Standard", page.Drawing.SelectedTextStyle?.Name);

            select.SelectedIndex = 1;
            Pump();

            Assert.Equal("GOST 2.304", page.Drawing.SelectedTextStyle?.Name);
            Assert.True(page.IsDirty);
        });

    [Fact]
    public void BuildingTab_TypedLayerName_GoesToItsField() =>
        WithWindow((page, window) =>
        {
            page.IsBuildingTabSelected = true;
            Pump();

            var input = Named<TextBox>(window, "ActiveProtectors");
            Assert.Equal("LP_RODS", input.Text);

            input.Text = "RODS";
            Pump();

            Assert.Equal("RODS", page.Building.ActiveProtectorsLayer.Name);
            Assert.True(page.IsDirty);
        });

    [Fact]
    public void BuildingTab_ShowsTheProtectorBlockCard() =>
        WithWindow((page, window) =>
        {
            page.IsBuildingTabSelected = true;
            Pump();

            var name = Named<TextBox>(window, "Protector block name");
            Assert.Equal("LP_ROD_DEFAULT", name.Text);
            Assert.True(Named<Button>(window, "Browse source drawing").IsEnabled);
            Assert.False(Named<Button>(window, "Back to the built-in block").IsVisible);

            name.Text = "MY_PROTECTOR";
            Pump();

            Assert.Equal("MY_PROTECTOR", page.Building.Block.Name);
            Assert.True(page.IsDirty);
        });

    [Fact]
    public void DatabaseTab_ShowsTheDatabaseFileAndItsConnection() =>
        WithWindow((page, window) =>
        {
            page.IsDatabaseTabSelected = true;
            Pump();

            Assert.Equal(page.Database.Path, Named<TextBox>(window, "Database file").Text);
            Assert.True(Named<TextBlock>(window, "Database connected").IsVisible);
            Assert.True(Named<Button>(window, "Manage database").IsEnabled);
        });

    private void WithWindow(Action<SettingsPageViewModel, Window> test)
    {
        Exception? error = null;

        var thread = new Thread(() =>
        {
            var window = new Window { Width = 800, Height = 600, ShowInTaskbar = false };

            try
            {
                var page = new SettingsPageViewModel(_store, _drawing, new FakeDialogService(), _database,
                    new FakeLightningProtectorRecordRepositoryFactory());
                window.Content = new SettingsPage { DataContext = page };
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

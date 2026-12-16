using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.ProtectionAreas;
using LP.UI.Views;

namespace LP.UI.Tests.Views;

// Renders the page in a real window: the selectors' shown text depends on how the ComboBoxes react to the view model,
// which the view model tests cannot see.
public class CalculationMethodPageTests
{
    private const string Protector1 = "#1 • MP-1 • Rod • h = 20.00 m";
    private const string Protector2 = "#2 • MP-2 • Rod • h = 20.00 m";

    private readonly FakeLightningProtectorRepository _protectors = new();
    private readonly FakeProtectionAreaRepository _areas = new();

    public CalculationMethodPageTests()
    {
        _protectors.SetEntries(
            FakeLightningProtectorRepository.Entry(1),
            FakeLightningProtectorRepository.Entry(2),
            FakeLightningProtectorRepository.Entry(3));
    }

    [Fact]
    public void DoubleRod_Refresh_KeepsShowingTheSelectedPair() =>
        WithDoubleRodPair((page, selectors) =>
        {
            page.Refresh();

            Assert.Equal([Protector1, Protector2], Texts(selectors));
        });

    [Fact]
    public void DoubleRod_FailedBuildThenRefresh_KeepsShowingTheSelectedPair() =>
        WithDoubleRodPair((page, selectors) =>
        {
            _areas.BuildDoubleRodResult = OperationResult<string>.Fail("The rods are farther apart than Lmax.");

            page.DoubleRod.BuildCommand.Execute(null);
            page.Refresh();

            Assert.Equal([Protector1, Protector2], Texts(selectors));
        });

    [Fact]
    public void DoubleRod_Pick_KeepsShowingTheOtherProtector() =>
        WithDoubleRodPair((page, selectors) =>
        {
            _protectors.PickProtectorResult = OperationResult<int>.Ok(3);

            page.DoubleRod.PickSecondProtector();

            Assert.Equal([Protector1, "#3 • MP-3 • Rod • h = 20.00 m"], Texts(selectors));
        });

    [Fact]
    public void DoubleRod_ProtectorRemoved_ShowsNoneOnlyInItsPosition() =>
        WithDoubleRodPair((page, selectors) =>
        {
            _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(3));

            page.Refresh();

            Assert.Equal([Protector1, "None"], Texts(selectors));
        });

    [Fact]
    public void SingleRod_CancelledPickThenRefresh_KeepsShowingNone() =>
        WithPage(isDoubleRod: false, (page, selectors) =>
        {
            page.SingleRod.PickProtector();
            page.Refresh();

            Assert.Equal(["None"], Texts(selectors));
        });

    [Fact]
    public void DoubleRod_CancelledPickThenRefresh_KeepsShowingNone() =>
        WithPage(isDoubleRod: true, (page, selectors) =>
        {
            page.DoubleRod.PickFirstProtector();
            page.Refresh();

            Assert.Equal(["None", "None"], Texts(selectors));
        });

    [Fact]
    public void DoubleRod_OneSelected_RefreshKeepsShowingItAndNone() =>
        WithPage(isDoubleRod: true, (page, selectors) =>
        {
            selectors[1].SelectedItem = page.DoubleRod.Protectors.Single(o => o.Number == 2);
            page.Refresh();

            Assert.Equal(["None", Protector2], Texts(selectors));
        });

    [Fact]
    public void SingleWire_Refresh_KeepsShowingTheSuspensionPointsAndTheSpanLength()
    {
        _areas.SpanLengths[(1, 2)] = 276.5;

        WithPage(page => page.IsSingleWireSelected = true, (page, selectors) =>
        {
            selectors[0].SelectedItem = page.SingleWire.Protectors.Single(o => o.Number == 1);
            selectors[1].SelectedItem = page.SingleWire.Protectors.Single(o => o.Number == 2);
            page.Refresh();

            Assert.Equal([Protector1, Protector2], Texts(selectors));
            Assert.Equal("276.50", FindAll<TextBox>(Window.GetWindow(selectors[0])!)
                .Single(t => System.Windows.Automation.AutomationProperties.GetName(t) == "Span length").Text);
        });
    }

    [Fact]
    public void Combined_ShowsACheckRowPerActiveProtector_LayoutOnesDisabled_ChecksKeptOnRefresh()
    {
        _protectors.SetEntries(
            FakeLightningProtectorRepository.Entry(1),
            FakeLightningProtectorRepository.Entry(2, layoutName: "Sheet 1"),
            FakeLightningProtectorRepository.Entry(3),
            FakeLightningProtectorRepository.Entry(4, isActive: false));

        WithWindow(page => page.IsCombinedSelected = true, (page, window) =>
        {
            List<CheckBox> Rows()
            {
                Pump();
                return FindAll<CheckBox>(window)
                    .Where(c => c.DataContext is CombinedProtectorItemViewModel).ToList();
            }

            var rows = Rows();
            Assert.Equal(["#1", "#2", "#3"], rows.Select(r => System.Windows.Automation.AutomationProperties.GetName(r)));
            Assert.Equal([true, false, true], rows.Select(r => r.IsEnabled));

            rows[0].IsChecked = true;
            rows[2].IsChecked = true;
            page.Refresh();

            Assert.Equal([true, false, true], Rows().Select(r => r.IsChecked == true));
            Assert.Equal("Selected lightning protectors (2)", page.Combined.SelectedCountText);
        });
    }

    [Fact]
    public void Footer_ShowsDownloadDocumentationOnTheLeftOppositeBuildArea() =>
        WithWindow(_ => { }, (_, window) =>
        {
            var buttons = FindAll<Button>(window);
            var download = buttons.Single(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Download documentation");
            var build = buttons.Single(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Build area");

            Assert.True(download.IsEnabled);
            Assert.Equal(Dock.Left, DockPanel.GetDock(download));
            Assert.Equal(Dock.Right, DockPanel.GetDock(build));
            Assert.True(download.TranslatePoint(new Point(), window).X < build.TranslatePoint(new Point(), window).X);
        });

    [Fact]
    public void Reliability_ShowsTheValuesOnOneLine() =>
        WithWindow(_ => { }, (_, window) =>
        {
            Assert.Contains(FindAll<TextBlock>(window), t => t.Text == "Protection reliability Pз");
            Assert.Equal(["0.9", "0.99", "0.999"], ReliabilityTexts(window));
        });

    [Fact]
    public void Reliability_RdMethod_ShowsTheZonesWithTheirReliability() =>
        WithWindow(_ => { }, (_, window) =>
        {
            Assert.Contains(FindAll<TextBlock>(window), t => t.Text == "Protection zone type");
            Assert.Equal(["Zone A", "≥ 0.995", "Zone B", "≥ 0.95"], ReliabilityTexts(window));
        }, CalculationMethodOption.All.First(o => o.Method == CalculationMethod.RD_34_21_122));

    private static IEnumerable<string> ReliabilityTexts(Window window)
    {
        var options = FindAll<ListBox>(window)
            .Single(l => System.Windows.Automation.AutomationProperties.GetName(l) == "Protection reliability");

        return FindAll<TextBlock>(options).Where(t => t.IsVisible).Select(t => t.Text);
    }

    /// <summary>
    /// Shows the page on an STA thread with the double rod selected and protectors 1 and 2 chosen through the selectors,
    /// then runs the test body.
    /// </summary>
    private void WithDoubleRodPair(Action<CalculationMethodPageViewModel, IReadOnlyList<ComboBox>> test) =>
        WithPage(isDoubleRod: true, (page, selectors) =>
        {
            selectors[0].SelectedItem = page.DoubleRod.Protectors.Single(o => o.Number == 1);
            selectors[1].SelectedItem = page.DoubleRod.Protectors.Single(o => o.Number == 2);
            Pump();

            test(page, selectors);
        });

    private void WithPage(bool isDoubleRod, Action<CalculationMethodPageViewModel, IReadOnlyList<ComboBox>> test) =>
        WithPage(page => page.IsDoubleRodSelected = isDoubleRod, test);

    /// <summary>Shows the page on an STA thread, selects a model, then runs the test body with its protector selectors.</summary>
    private void WithPage(Action<CalculationMethodPageViewModel> selectModel, Action<CalculationMethodPageViewModel, IReadOnlyList<ComboBox>> test) =>
        WithWindow(selectModel, (page, window) => test(page, FindAll<ComboBox>(window)));

    /// <summary>Shows the page on an STA thread, selects a model, then runs the test body with the window.</summary>
    private void WithWindow(Action<CalculationMethodPageViewModel> selectModel, Action<CalculationMethodPageViewModel, Window> test,
        CalculationMethodOption? method = null)
    {
        Exception? error = null;

        var thread = new Thread(() =>
        {
            var window = new Window { Width = 800, Height = 600, ShowInTaskbar = false };

            try
            {
                var page = new CalculationMethodPageViewModel(method ?? CalculationMethodOption.All[0], _protectors, _areas, new FakeDialogService());
                window.Content = new CalculationMethodPage { DataContext = page };
                window.Show();

                selectModel(page);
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

    private static IEnumerable<string> Texts(IReadOnlyList<ComboBox> selectors)
    {
        Pump();
        return selectors.Select(s => s.Text);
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

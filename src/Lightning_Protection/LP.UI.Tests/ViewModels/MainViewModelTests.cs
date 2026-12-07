using LP.UI.Tests.Fakes;
using LP.UI.ViewModels;
using LP.UI.ViewModels.LightningProtectors;
using LP.UI.ViewModels.ProtectionAreas;

namespace LP.UI.Tests.ViewModels;

public class MainViewModelTests
{
    private readonly FakeLightningProtectorRepository _protectors = new();
    private readonly FakeProtectionAreaRepository _areas = new();
    private readonly FakeDialogService _dialogService = new();

    private MainViewModel Create() => new(_protectors, _areas, _dialogService);

    private static CalculationMethodPageViewModel MethodPage(MainViewModel main) =>
        main.Pages.OfType<CalculationMethodPageViewModel>().First();

    [Fact]
    public void Pages_AreTheProtectorsThenTheProtectionAreasThenTheCalculationMethods()
    {
        var main = Create();

        Assert.IsType<LightningProtectorsPageViewModel>(main.Pages[0]);
        Assert.IsType<ProtectionAreasPageViewModel>(main.Pages[1]);
        Assert.IsType<CalculationMethodPageViewModel>(main.Pages[2]);
        Assert.Same(main.Pages[0], main.SelectedPage);
    }

    [Fact]
    public void Sections_SeparateTheProtectionAreasWithoutACaption()
    {
        var main = Create();

        Assert.Equal("", main.Pages[0].Section);
        Assert.NotEqual("", main.Pages[1].Section);
        Assert.False(main.Pages[1].HasSectionCaption);
        Assert.NotEqual(main.Pages[1].Section, main.Pages[2].Section);
        Assert.True(main.Pages[2].HasSectionCaption);
    }

    [Fact]
    public void SelectingAPage_ShowsTheChangesMadeOnAnotherPage()
    {
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(2));
        var main = Create();
        var protectorsPage = (LightningProtectorsPageViewModel)main.Pages[0];
        main.Refresh();
        protectorsPage.SelectedItem = protectorsPage.Items.Single(i => i.Number == 2);

        protectorsPage.ToggleActiveCommand.Execute(null);
        main.SelectedPage = MethodPage(main);

        Assert.Equal([null, 1], MethodPage(main).SingleRod.Protectors.Select(o => o.Number));
    }

    [Fact]
    public void SelectingTheSamePage_DoesNotReload()
    {
        var main = Create();
        var methodPage = MethodPage(main);
        main.SelectedPage = methodPage;
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(5));

        main.SelectedPage = methodPage;

        Assert.Equal([null], methodPage.SingleRod.Protectors.Select(o => o.Number));
    }
}

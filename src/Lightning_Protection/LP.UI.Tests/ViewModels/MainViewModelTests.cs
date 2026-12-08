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
    public void WindowTitle_ShowsTheNameWithTheAppVersion()
    {
        var main = Create();

        Assert.Matches(@"^Lightning Protection v\d+\.\d+\.\d+$", main.WindowTitle);
    }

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
    public void BuildingAnArea_UpdatesTheProtectionAreasCountWithoutSelectingItsPage()
    {
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1));
        var main = Create();
        main.Refresh();
        var areasPage = (ProtectionAreasPageViewModel)main.Pages[1];
        var methodPage = MethodPage(main);
        main.SelectedPage = methodPage;
        methodPage.SingleRod.SelectedProtector = methodPage.SingleRod.Protectors.Single(o => o.Number == 1);
        methodPage.SingleRod.HxText = "5";
        _areas.SetAreas(FakeProtectionAreaRepository.Area("a1"));

        methodPage.SingleRod.BuildCommand.Execute(null);

        Assert.Single(_areas.Built);
        Assert.Equal("1 on the drawing", areasPage.Subtitle);
        Assert.Same(methodPage, main.SelectedPage);
        Assert.True(methodPage.SingleRod.HasResultMessage);
    }

    [Fact]
    public void FailedBuild_DoesNotRefreshTheOtherPages()
    {
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1));
        var main = Create();
        main.Refresh();
        var areasPage = (ProtectionAreasPageViewModel)main.Pages[1];
        var methodPage = MethodPage(main);
        methodPage.SingleRod.SelectedProtector = methodPage.SingleRod.Protectors.Single(o => o.Number == 1);
        methodPage.SingleRod.HxText = "5";
        _areas.BuildResult = LP.Core.Models.Base.OperationResult<string>.Fail("Layer is locked.");
        _areas.SetAreas(FakeProtectionAreaRepository.Area("a1"));

        methodPage.SingleRod.BuildCommand.Execute(null);

        Assert.Equal("0 on the drawing", areasPage.Subtitle);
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

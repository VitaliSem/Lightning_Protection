using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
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
    private readonly FakeDrawingSettingsRepository _drawingSettings = new();
    private readonly FakeSettingsStore _settings = new();
    private readonly FakeLanguageSwitcher _language = new();

    private MainViewModel Create() =>
        new(_protectors, _areas, _dialogService, _drawingSettings, _settings, new FakeDatabaseConnection(),
            new FakeLightningProtectorRecordRepositoryFactory(), _language);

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
        Assert.Equal([CalculationMethod.SN_4_04_03, CalculationMethod.SO_153_34_21_122, CalculationMethod.RD_34_21_122],
            main.Pages.Skip(2).Select(p => Assert.IsType<CalculationMethodPageViewModel>(p).Method.Method));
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
    public void Settings_AreApartFromThePages()
    {
        var main = Create();

        Assert.DoesNotContain(main.SettingsPage, main.Pages);
        Assert.False(main.IsSettingsSelected);
        Assert.Same(main.Pages[0], main.SelectedNavPage);
    }

    [Fact]
    public void Create_SetsTheSavedLanguage()
    {
        _settings.LoadResult = OperationResult<ApplicationSettings>.Ok(new ApplicationSettings { Language = LanguageOption.RussianCode });

        Create();

        Assert.Equal([LanguageOption.RussianCode], _language.Set);
    }

    [Fact]
    public void SelectingTheSettings_ClearsTheSidebarListSelection()
    {
        var main = Create();

        main.IsSettingsSelected = true;

        Assert.Same(main.SettingsPage, main.SelectedPage);
        Assert.Null(main.SelectedNavPage);
    }

    [Fact]
    public void SidebarList_NeverClearsTheSelection()
    {
        var main = Create();
        main.IsSettingsSelected = true;

        main.SelectedNavPage = null;
        main.IsSettingsSelected = false;

        Assert.Same(main.SettingsPage, main.SelectedPage);

        main.SelectedNavPage = main.Pages[1];

        Assert.Same(main.Pages[1], main.SelectedPage);
        Assert.False(main.IsSettingsSelected);
    }

    [Fact]
    public void StatusBar_ShowsTheDrawingTheDatabaseAndTheDrawingSettings()
    {
        _drawingSettings.DrawingName = "Plant.dwg";

        var status = Create().StatusBar;

        Assert.Equal("Drawing: Plant.dwg", status.DrawingText);
        Assert.StartsWith("DB: ", status.DatabaseText);
        Assert.True(status.IsDatabaseConnected);
        Assert.Equal("1:100 · mm · 2 decimals", status.DrawingSettingsText);
    }

    [Fact]
    public void Refresh_RefreshesTheStatusBar()
    {
        var main = Create();
        _drawingSettings.DrawingName = "Other.dwg";

        main.Refresh();

        Assert.Equal("Drawing: Other.dwg", main.StatusBar.DrawingText);
    }

    [Fact]
    public void ApplyingDrawingSettings_RefreshesTheStatusBar()
    {
        var main = Create();
        main.IsSettingsSelected = true;
        main.SettingsPage.IsDrawingTabSelected = true;
        main.SettingsPage.Drawing.SelectedScale = "1:500";

        main.SettingsPage.ApplyCommand.Execute(null);

        Assert.Equal("1:500 · mm · 2 decimals", main.StatusBar.DrawingSettingsText);
    }

    [Fact]
    public void ApplyingALanguage_SetsItAndMakesThePagesAgain()
    {
        var main = Create();
        PageViewModel[] before = [.. main.Pages];
        main.IsSettingsSelected = true;
        main.SettingsPage.General.SelectedLanguage = LanguageOption.Find(LanguageOption.RussianCode)!;

        main.SettingsPage.ApplyCommand.Execute(null);

        Assert.Equal([LanguageOption.EnglishCode, LanguageOption.RussianCode], _language.Set);
        Assert.Equal(before.Length, main.Pages.Count);
        Assert.Empty(main.Pages.Intersect(before));
        Assert.Same(main.SettingsPage, main.SelectedPage);
    }

    [Fact]
    public void ApplyingALanguage_LoadsTheNewPages()
    {
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(2));
        var main = Create();
        main.SettingsPage.General.SelectedLanguage = LanguageOption.Find(LanguageOption.RussianCode)!;

        main.SettingsPage.ApplyCommand.Execute(null);

        Assert.Equal("2 total · 2 active", main.Pages[0].Subtitle);
    }

    [Fact]
    public void ApplyingTheSameLanguage_KeepsThePages()
    {
        var main = Create();
        PageViewModel first = main.Pages[0];
        _settings.SaveResult = OperationResult<ApplicationSettings>.Ok(new ApplicationSettings { Language = LanguageOption.EnglishCode });
        main.SettingsPage.General.SelectedLanguage = LanguageOption.Find(LanguageOption.RussianCode)!;

        main.SettingsPage.ApplyCommand.Execute(null);

        Assert.Same(first, main.Pages[0]);
        Assert.Single(_language.Set);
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

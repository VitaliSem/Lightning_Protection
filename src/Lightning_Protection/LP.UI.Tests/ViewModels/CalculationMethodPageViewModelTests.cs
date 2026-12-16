using System.IO;
using LP.Core.Enums;
using LP.Core.Models.Calculation;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.LightningProtectors;
using LP.UI.ViewModels.ProtectionAreas;

namespace LP.UI.Tests.ViewModels;

public class CalculationMethodPageViewModelTests
{
    private readonly FakeLightningProtectorRepository _protectors = new();
    private readonly FakeProtectionAreaRepository _areas = new();
    private readonly FakeDialogService _dialogService = new();

    private CalculationMethodPageViewModel Create() =>
        new(CalculationMethodOption.All[0], _protectors, _areas, _dialogService);

    [Fact]
    public void Sidebar_ShowsTheCodeThenCountryAndYearInTheCalculationMethodsSection()
    {
        var page = Create();

        Assert.Equal("SN 4.04.03", page.Title);
        Assert.Equal("BY · 2020", page.Subtitle);
        Assert.Equal("CALCULATION METHODS", page.SectionCaption);
    }

    [Fact]
    public void Sidebar_SoMethod_ShowsItsCodeThenCountryAndYear()
    {
        var page = new CalculationMethodPageViewModel(
            CalculationMethodOption.All.First(o => o.Method == CalculationMethod.SO_153_34_21_122),
            _protectors, _areas, _dialogService);

        Assert.Equal("SO 153-34.21.122", page.Title);
        Assert.Equal("RU · 2003", page.Subtitle);
        Assert.Equal("CALCULATION METHODS", page.SectionCaption);
    }

    [Fact]
    public void Sidebar_RdMethod_ShowsItsCodeThenCountryAndYear()
    {
        var page = new CalculationMethodPageViewModel(
            CalculationMethodOption.All.First(o => o.Method == CalculationMethod.RD_34_21_122),
            _protectors, _areas, _dialogService);

        Assert.Equal("RD 34.21.122", page.Title);
        Assert.Equal("RU · 1987", page.Subtitle);
        Assert.Equal("CALCULATION METHODS", page.SectionCaption);
    }

    [Fact]
    public void DownloadDocumentation_RdMethod_SuggestsItsArchive()
    {
        var page = new CalculationMethodPageViewModel(
            CalculationMethodOption.All.First(o => o.Method == CalculationMethod.RD_34_21_122),
            _protectors, _areas, _dialogService);

        Assert.True(page.DownloadDocumentationCommand.CanExecute(null));

        page.DownloadDocumentationCommand.Execute(null);

        Assert.Equal(["RD_34.21.122-87.zip"], _dialogService.SuggestedArchiveNames);
    }

    [Fact]
    public void DownloadDocumentation_SavesTheArchiveAndReportsThePath()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");
        _dialogService.OnAskArchiveSavePath = _ => path;
        var page = Create();

        try
        {
            page.DownloadDocumentationCommand.Execute(null);

            Assert.Equal(["SN_4.04.03-2020.zip"], _dialogService.SuggestedArchiveNames);
            Assert.True(File.Exists(path));
            Assert.Equal($"Documentation saved: {path}", page.DocumentationMessage);
            Assert.True(page.HasDocumentationMessage);
            Assert.False(page.HasDocumentationError);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void DownloadDocumentation_Cancelled_ShowsNoMessage()
    {
        var page = Create();

        page.DownloadDocumentationCommand.Execute(null);

        Assert.Single(_dialogService.SuggestedArchiveNames);
        Assert.False(page.HasDocumentationMessage);
        Assert.False(page.HasDocumentationError);
    }

    [Fact]
    public void DownloadDocumentation_SaveFails_ShowsTheErrorAndClearsThePreviousResult()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");
        var missingFolderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "docs.zip");
        var page = Create();

        try
        {
            _dialogService.OnAskArchiveSavePath = _ => path;
            page.DownloadDocumentationCommand.Execute(null);
            _dialogService.OnAskArchiveSavePath = _ => missingFolderPath;
            page.DownloadDocumentationCommand.Execute(null);

            Assert.False(page.HasDocumentationMessage);
            Assert.StartsWith("Could not save the documentation: ", page.DocumentationError);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ProtectorsPage_HasNoSection()
    {
        var page = new LightningProtectorsPageViewModel(_protectors, new FakeDrawingSettingsRepository(), _dialogService,
            new FakeSettingsStore(), new FakeDatabaseConnection(), new FakeLightningProtectorRecordRepositoryFactory());

        Assert.Equal("", page.Section);
    }

    [Fact]
    public void SingleRod_IsTheSelectedModel()
    {
        var page = Create();

        Assert.True(page.IsSingleRodSelected);
        Assert.NotNull(page.SingleRod);
    }

    [Fact]
    public void SelectingDoubleRod_MakesItTheSelectedModelAndRefreshesIt()
    {
        var page = Create();
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(2));

        page.IsDoubleRodSelected = true;

        Assert.Same(page.DoubleRod, page.SelectedModel);
        Assert.False(page.IsSingleRodSelected);
        Assert.Equal([null, 1, 2], page.DoubleRod.Protectors.Select(o => o.Number));
    }

    [Fact]
    public void SelectingSingleWire_MakesItTheSelectedModelAndRefreshesIt()
    {
        var page = Create();
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(2));
        var changed = new List<string?>();
        page.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        page.IsSingleWireSelected = true;

        Assert.Same(page.SingleWire, page.SelectedModel);
        Assert.False(page.IsSingleRodSelected);
        Assert.False(page.IsDoubleRodSelected);
        Assert.Contains(nameof(page.IsSingleWireSelected), changed);
        Assert.Equal([null, 1, 2], page.SingleWire.Protectors.Select(o => o.Number));
    }

    [Fact]
    public void SelectingCombined_MakesItTheSelectedModelAndRefreshesIt()
    {
        var page = Create();
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(2, isActive: false));
        var changed = new List<string?>();
        page.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        page.IsCombinedSelected = true;

        Assert.Same(page.Combined, page.SelectedModel);
        Assert.False(page.IsSingleRodSelected);
        Assert.Contains(nameof(page.IsCombinedSelected), changed);
        Assert.Equal([1], page.Combined.Items.Select(i => i.Number));
    }

    [Fact]
    public void UncheckingAModel_KeepsItSelected()
    {
        var page = Create();

        page.IsSingleRodSelected = false;

        Assert.Same(page.SingleRod, page.SelectedModel);
    }

    [Fact]
    public void Refresh_ReloadsOnlyTheSelectedModel()
    {
        var page = Create();
        page.IsDoubleRodSelected = true;
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(7));

        page.Refresh();

        Assert.Equal([null, 7], page.DoubleRod.Protectors.Select(o => o.Number));
        Assert.Equal([null], page.SingleRod.Protectors.Select(o => o.Number));
    }

    [Fact]
    public void Refresh_ReloadsTheProtectorsOfTheSingleRod()
    {
        var page = Create();
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(2));

        page.Refresh();

        Assert.Equal([null, 1, 2], page.SingleRod.Protectors.Select(o => o.Number));
    }
}

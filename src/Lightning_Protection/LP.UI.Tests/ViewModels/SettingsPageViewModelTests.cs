using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.Settings;

namespace LP.UI.Tests.ViewModels;

public class SettingsPageViewModelTests
{
    private readonly FakeSettingsStore _store = new();
    private readonly FakeDrawingSettingsRepository _drawing = new();

    private SettingsPageViewModel Create() => new(_store, _drawing);

    private SettingsPageViewModel CreateOnDrawingTab()
    {
        var page = Create();
        page.IsDrawingTabSelected = true;

        return page;
    }

    private static LanguageOption Russian => LanguageOption.Find(LanguageOption.RussianCode)!;

    private static LanguageOption English => LanguageOption.Find(LanguageOption.EnglishCode)!;

    [Fact]
    public void Languages_AreExactlyRussianAndEnglish()
    {
        var page = Create();

        Assert.Equal(["Русский", "English"], page.Languages.Select(l => l.DisplayName));
    }

    [Fact]
    public void Load_SelectsTheSavedLanguage()
    {
        var page = Create();

        Assert.Same(English, page.SelectedLanguage);
        Assert.Equal(LanguageOption.EnglishCode, page.Language);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
        Assert.Equal("Saved in the user profile", page.StatusText);
        Assert.False(page.HasWarning);
    }

    [Fact]
    public void Load_Warning_IsShownOnThePage()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(ApplicationSettings.CreateDefault(), "The user settings file is broken.");

        var page = Create();

        Assert.True(page.HasWarning);
        Assert.Contains("The user settings file is broken.", page.WarningMessage);
        Assert.Same(Russian, page.SelectedLanguage);
    }

    [Fact]
    public void Load_Failure_UsesTheClassDefaults()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Fail("Access denied.");

        var page = Create();

        Assert.Same(Russian, page.SelectedLanguage);
        Assert.Contains("Access denied.", page.WarningMessage);
    }

    [Fact]
    public void ChangingTheLanguage_MarksUnsavedChanges()
    {
        var page = Create();

        page.SelectedLanguage = Russian;

        Assert.True(page.IsDirty);
        Assert.True(page.ApplyCommand.CanExecute(null));
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
        Assert.Equal("● There are unsaved changes", page.StatusText);
    }

    [Fact]
    public void ChangingTheLanguageBack_ClearsUnsavedChanges()
    {
        var page = Create();

        page.SelectedLanguage = Russian;
        page.SelectedLanguage = English;

        Assert.False(page.IsDirty);
        Assert.False(page.ApplyCommand.CanExecute(null));
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Fact]
    public void Apply_SavesTheLanguageAndRaisesLanguageApplied()
    {
        var page = Create();
        var applied = 0;
        page.LanguageApplied += (_, _) => applied++;
        page.SelectedLanguage = Russian;

        page.ApplyCommand.Execute(null);

        Assert.Equal(LanguageOption.RussianCode, Assert.Single(_store.Saved).Language);
        Assert.Equal(LanguageOption.RussianCode, page.Language);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Saved, page.Status);
        Assert.Equal("✓ Settings saved", page.StatusText);
        Assert.Equal(1, applied);
    }

    [Fact]
    public void FailedSave_KeepsTheLanguageAndShowsTheMessage()
    {
        var page = Create();
        var applied = 0;
        page.LanguageApplied += (_, _) => applied++;
        _store.SaveResult = OperationResult<ApplicationSettings>.Fail("The folder is read-only.");
        page.SelectedLanguage = Russian;

        page.ApplyCommand.Execute(null);

        Assert.Equal(LanguageOption.EnglishCode, page.Language);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Failed, page.Status);
        Assert.Equal("✕ The settings were not saved. The folder is read-only.", page.StatusText);
        Assert.Equal(0, applied);
    }

    [Fact]
    public void DropToDefault_SelectsTheDefaultsWithoutSaving()
    {
        var page = Create();

        page.DropToDefaultCommand.Execute(null);

        Assert.Same(Russian, page.SelectedLanguage);
        Assert.True(page.IsDirty);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void DropToDefault_UsesTheDefaultsFile()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(ApplicationSettings.CreateDefault());
        _store.DefaultsResult = OperationResult<ApplicationSettings>.Ok(new ApplicationSettings { Language = LanguageOption.EnglishCode });
        var page = Create();

        page.DropToDefaultCommand.Execute(null);

        Assert.Same(English, page.SelectedLanguage);
    }

    [Fact]
    public void ApplyAfterDropToDefault_SavesTheDefaults()
    {
        var page = Create();
        page.DropToDefaultCommand.Execute(null);

        page.ApplyCommand.Execute(null);

        Assert.Equal(ApplicationSettings.CreateDefault(), Assert.Single(_store.Saved));
        Assert.Equal(LanguageOption.RussianCode, page.Language);
    }

    [Fact]
    public void DropToDefault_WhenTheSettingsAreTheDefaults_LeavesNothingToApply()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(ApplicationSettings.CreateDefault());
        var page = Create();

        page.DropToDefaultCommand.Execute(null);

        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Fact]
    public void Load_ListsTheDrawingScalesWithTheCurrentOneSelected()
    {
        var page = Create();

        Assert.Equal(["1:1", "1:50", "1:100", "1:500"], page.Scales);
        Assert.Equal("1:100", page.SelectedScale);
        Assert.True(page.HasDrawing);
        Assert.False(page.HasDrawingWarning);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Load_WithoutADrawing_DisablesTheScaleAndShowsTheMessage()
    {
        _drawing.GetFailure = "No drawing is open.";

        var page = Create();

        Assert.Empty(page.Scales);
        Assert.False(page.HasDrawing);
        Assert.True(page.HasDrawingWarning);
        Assert.Contains("No drawing is open.", page.DrawingWarningMessage);
        Assert.False(page.HasWarning);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void ChangingTheScale_MarksUnsavedChanges_AndChangingItBackClearsThem()
    {
        var page = CreateOnDrawingTab();

        page.SelectedScale = "1:500";

        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);

        page.SelectedScale = "1:100";

        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Fact]
    public void Apply_SetsTheDrawingScaleWithoutSavingTheSettings()
    {
        var page = CreateOnDrawingTab();
        var applied = 0;
        page.LanguageApplied += (_, _) => applied++;
        page.SelectedScale = "1:500";

        page.ApplyCommand.Execute(null);

        Assert.Equal("1:500", Assert.Single(_drawing.SetCalls));
        Assert.Empty(_store.Saved);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Saved, page.Status);
        Assert.Equal(0, applied);
    }

    [Fact]
    public void Apply_OfTheLanguageOnly_LeavesTheDrawingScale()
    {
        var page = Create();
        page.SelectedLanguage = Russian;

        page.ApplyCommand.Execute(null);

        Assert.Single(_store.Saved);
        Assert.Empty(_drawing.SetCalls);
    }

    [Fact]
    public void Apply_OfBothTabs_SavesTheLanguageAndSetsTheScale()
    {
        var page = Create();
        page.SelectedLanguage = Russian;
        page.SelectedScale = "1:50";

        page.ApplyCommand.Execute(null);

        Assert.Equal(LanguageOption.RussianCode, Assert.Single(_store.Saved).Language);
        Assert.Equal("1:50", Assert.Single(_drawing.SetCalls));
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void SwitchingTabs_KeepsApplyAvailableForTheChangesOfTheOtherTab()
    {
        var page = Create();
        page.SelectedLanguage = Russian;

        page.IsDrawingTabSelected = true;

        Assert.True(page.IsDirty);
        Assert.True(page.ApplyCommand.CanExecute(null));
        Assert.Equal(SettingsStatus.Unsaved, page.Status);

        page.ApplyCommand.Execute(null);

        Assert.Equal(LanguageOption.RussianCode, Assert.Single(_store.Saved).Language);
        Assert.Empty(_drawing.SetCalls);
    }

    [Fact]
    public void FailedScaleChange_KeepsTheDraftAndShowsTheMessage()
    {
        var page = CreateOnDrawingTab();
        _drawing.SetResult = OperationResult<string>.Fail("The drawing has no scale \"1:500\".");
        page.SelectedScale = "1:500";

        page.ApplyCommand.Execute(null);

        Assert.Equal("1:500", page.SelectedScale);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Failed, page.Status);
        Assert.Contains("The drawing has no scale \"1:500\".", page.StatusText);
    }

    [Fact]
    public void DropToDefault_OnTheDrawingTab_ResetsTheApplicationSettingsAndLeavesTheScale()
    {
        var page = CreateOnDrawingTab();
        page.SelectedScale = "1:500";

        Assert.Equal(SettingsTab.Drawing, page.SelectedTab);
        Assert.False(page.IsGeneralTabSelected);
        Assert.True(page.DropToDefaultCommand.CanExecute(null));

        page.DropToDefaultCommand.Execute(null);

        Assert.Same(Russian, page.SelectedLanguage);
        Assert.Equal("1:500", page.SelectedScale);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Refresh_PicksUpTheScaleChangedInTheDrawing()
    {
        var page = CreateOnDrawingTab();
        _drawing.Current = "1:50";

        page.Refresh();

        Assert.Equal("1:50", page.SelectedScale);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Refresh_KeepsAnUnsavedScaleTheDrawingStillHas()
    {
        var page = CreateOnDrawingTab();
        page.SelectedScale = "1:500";

        page.Refresh();

        Assert.Equal("1:500", page.SelectedScale);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
    }

    [Fact]
    public void Refresh_DropsAnUnsavedScaleTheDrawingNoLongerHas()
    {
        var page = CreateOnDrawingTab();
        page.SelectedScale = "1:500";
        _drawing.Names = ["1:1", "1:100"];

        page.Refresh();

        Assert.Equal(["1:1", "1:100"], page.Scales);
        Assert.Equal("1:100", page.SelectedScale);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Fact]
    public void Refresh_AfterTheDrawingIsClosed_DisablesTheScale()
    {
        var page = CreateOnDrawingTab();
        page.SelectedScale = "1:500";
        _drawing.GetFailure = "No drawing is open.";

        page.Refresh();

        Assert.False(page.HasDrawing);
        Assert.True(page.HasDrawingWarning);
        Assert.False(page.IsDirty);
    }
}

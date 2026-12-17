using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.Settings;

namespace LP.UI.Tests.ViewModels;

public class SettingsPageViewModelTests
{
    private readonly FakeSettingsStore _store = new();
    private readonly FakeDrawingSettingsRepository _drawing = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeDatabaseConnection _database = new();
    private readonly FakeLightningProtectorRecordRepositoryFactory _records = new();

    private SettingsPageViewModel Create() => new(_store, _drawing, _dialogs, _database, _records);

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

        Assert.Equal(["Русский", "English"], page.General.Languages.Select(l => l.DisplayName));
    }

    [Fact]
    public void Load_SelectsTheSavedLanguage()
    {
        var page = Create();

        Assert.Same(English, page.General.SelectedLanguage);
        Assert.Equal(LanguageOption.EnglishCode, page.Language);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
        Assert.Equal("Saved in the user profile", page.StatusText);
        Assert.False(page.General.HasWarning);
    }

    [Fact]
    public void Load_Warning_IsShownOnThePage()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(ApplicationSettings.CreateDefault(), "The user settings file is broken.");

        var page = Create();

        Assert.True(page.General.HasWarning);
        Assert.Contains("The user settings file is broken.", page.General.WarningMessage);
        Assert.Same(Russian, page.General.SelectedLanguage);
    }

    [Fact]
    public void Load_Failure_UsesTheClassDefaults()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Fail("Access denied.");

        var page = Create();

        Assert.Same(Russian, page.General.SelectedLanguage);
        Assert.Contains("Access denied.", page.General.WarningMessage);
    }

    [Fact]
    public void ChangingTheLanguage_MarksUnsavedChanges()
    {
        var page = Create();

        page.General.SelectedLanguage = Russian;

        Assert.True(page.IsDirty);
        Assert.True(page.ApplyCommand.CanExecute(null));
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
        Assert.Equal("● There are unsaved changes", page.StatusText);
    }

    [Fact]
    public void ChangingTheLanguageBack_ClearsUnsavedChanges()
    {
        var page = Create();

        page.General.SelectedLanguage = Russian;
        page.General.SelectedLanguage = English;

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
        page.General.SelectedLanguage = Russian;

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
        page.General.SelectedLanguage = Russian;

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

        Assert.Same(Russian, page.General.SelectedLanguage);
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

        Assert.Same(English, page.General.SelectedLanguage);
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

        Assert.Equal(["1:1", "1:50", "1:100", "1:500"], page.Drawing.Scales);
        Assert.Equal("1:100", page.Drawing.SelectedScale);
        Assert.True(page.Drawing.HasDrawing);
        Assert.False(page.Drawing.HasDrawingWarning);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Load_WithoutADrawing_DisablesTheScaleAndShowsTheMessage()
    {
        _drawing.GetFailure = "No drawing is open.";

        var page = Create();

        Assert.Empty(page.Drawing.Scales);
        Assert.False(page.Drawing.HasDrawing);
        Assert.True(page.Drawing.HasDrawingWarning);
        Assert.Contains("No drawing is open.", page.Drawing.DrawingWarningMessage);
        Assert.False(page.General.HasWarning);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void ChangingTheScale_MarksUnsavedChanges_AndChangingItBackClearsThem()
    {
        var page = CreateOnDrawingTab();

        page.Drawing.SelectedScale = "1:500";

        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);

        page.Drawing.SelectedScale = "1:100";

        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Fact]
    public void Apply_SetsTheDrawingScaleWithoutSavingTheSettings()
    {
        var page = CreateOnDrawingTab();
        var applied = 0;
        page.LanguageApplied += (_, _) => applied++;
        page.Drawing.SelectedScale = "1:500";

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
        page.General.SelectedLanguage = Russian;

        page.ApplyCommand.Execute(null);

        Assert.Single(_store.Saved);
        Assert.Empty(_drawing.SetCalls);
    }

    [Fact]
    public void Apply_OfChangesOnTwoTabs_AppliesTheSelectedTabOnly()
    {
        var page = Create();
        page.General.SelectedLanguage = Russian;
        page.Drawing.SelectedScale = "1:50";

        page.ApplyCommand.Execute(null);

        Assert.Equal(LanguageOption.RussianCode, Assert.Single(_store.Saved).Language);
        Assert.Empty(_drawing.SetCalls);
        Assert.Equal("1:50", page.Drawing.SelectedScale);

        page.IsDrawingTabSelected = true;

        Assert.True(page.IsDirty);

        page.ApplyCommand.Execute(null);

        Assert.Equal("1:50", Assert.Single(_drawing.SetCalls));
        Assert.Single(_store.Saved);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void SwitchingTabs_ShowsTheChangesOfTheSelectedTabOnly()
    {
        var page = Create();
        page.General.SelectedLanguage = Russian;

        page.IsDrawingTabSelected = true;

        Assert.False(page.IsDirty);
        Assert.False(page.ApplyCommand.CanExecute(null));
        Assert.Equal(SettingsStatus.Idle, page.Status);

        page.ApplyCommand.Execute(null);

        Assert.Empty(_store.Saved);
        Assert.Empty(_drawing.SetCalls);

        page.IsGeneralTabSelected = true;

        Assert.Same(Russian, page.General.SelectedLanguage);
        Assert.True(page.IsDirty);
        Assert.True(page.ApplyCommand.CanExecute(null));
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
    }

    [Fact]
    public void ErrorOnAnotherTab_DoesNotBlockApply()
    {
        var page = Create();
        page.Building.ActiveProtectorsLayer.Name = "";
        page.General.SelectedLanguage = Russian;

        Assert.True(page.ApplyCommand.CanExecute(null));

        page.ApplyCommand.Execute(null);

        var saved = Assert.Single(_store.Saved);
        Assert.Equal(LanguageOption.RussianCode, saved.Language);
        Assert.Equal("LP_RODS", saved.ActiveProtectorsLayer);
    }

    [Fact]
    public void Apply_OnTheGeneralTab_KeepsTheChangesOfTheOtherTabs()
    {
        _dialogs.OnAskDatabaseOpenPath = _ => ChosenDatabase;
        var page = Create();
        page.Building.ActiveProtectorsLayer.Name = "RODS";
        page.Building.Block.Name = "MY_ROD";
        page.Database.BrowseCommand.Execute(null);
        page.General.SelectedLanguage = Russian;

        page.ApplyCommand.Execute(null);

        var saved = Assert.Single(_store.Saved);
        Assert.Equal(LanguageOption.RussianCode, saved.Language);
        Assert.Equal("LP_RODS", saved.ActiveProtectorsLayer);
        Assert.Equal("LP_ROD_DEFAULT", saved.ProtectorBlockName);
        Assert.Null(saved.DatabasePath);
        Assert.Empty(_drawing.RenameCalls);
        Assert.Empty(_drawing.BlockChangeCalls);
        Assert.Equal("RODS", page.Building.ActiveProtectorsLayer.Name);
        Assert.Equal("MY_ROD", page.Building.Block.Name);
        Assert.Equal(ChosenDatabase, page.Database.Path);

        page.IsBuildingTabSelected = true;
        Assert.True(page.IsDirty);

        page.IsDatabaseTabSelected = true;
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Apply_OnTheBuildingTab_SavesTheBuildingSettingsOnly()
    {
        _dialogs.OnAskDatabaseOpenPath = _ => ChosenDatabase;
        var page = CreateOnBuildingTab();
        page.General.SelectedLanguage = Russian;
        page.Database.BrowseCommand.Execute(null);
        page.Building.ActiveProtectorsLayer.Name = "RODS";
        var languageApplied = 0;
        page.LanguageApplied += (_, _) => languageApplied++;

        page.ApplyCommand.Execute(null);

        var saved = Assert.Single(_store.Saved);
        Assert.Equal("RODS", saved.ActiveProtectorsLayer);
        Assert.Equal(LanguageOption.EnglishCode, saved.Language);
        Assert.Null(saved.DatabasePath);
        Assert.Equal(LanguageOption.EnglishCode, page.Language);
        Assert.Equal(0, languageApplied);
        Assert.Same(Russian, page.General.SelectedLanguage);
        Assert.Equal(ChosenDatabase, page.Database.Path);
    }

    [Fact]
    public void Apply_OnTheDatabaseTab_SavesTheDatabasePathOnly()
    {
        _dialogs.OnAskDatabaseOpenPath = _ => ChosenDatabase;
        var page = CreateOnDatabaseTab();
        page.General.SelectedLanguage = Russian;
        page.Building.ActiveProtectorsLayer.Name = "RODS";
        page.Database.BrowseCommand.Execute(null);

        page.ApplyCommand.Execute(null);

        var saved = Assert.Single(_store.Saved);
        Assert.Equal(ChosenDatabase, saved.DatabasePath);
        Assert.Equal(LanguageOption.EnglishCode, saved.Language);
        Assert.Equal("LP_RODS", saved.ActiveProtectorsLayer);
        Assert.Empty(_drawing.RenameCalls);
        Assert.Same(Russian, page.General.SelectedLanguage);
        Assert.Equal("RODS", page.Building.ActiveProtectorsLayer.Name);
    }

    [Fact]
    public void Apply_OnTheDrawingTab_SavesNoApplicationSettings()
    {
        var page = CreateOnDrawingTab();
        page.General.SelectedLanguage = Russian;
        page.Drawing.SelectedScale = "1:500";

        page.ApplyCommand.Execute(null);

        Assert.Equal("1:500", Assert.Single(_drawing.SetCalls));
        Assert.Empty(_store.Saved);
        Assert.Same(Russian, page.General.SelectedLanguage);
    }

    [Fact]
    public void DropToDefault_ResetsTheSelectedTabOnly()
    {
        _dialogs.OnAskDatabaseOpenPath = _ => ChosenDatabase;
        var page = Create();
        page.Building.ActiveProtectorsLayer.Name = "RODS";
        page.Database.BrowseCommand.Execute(null);
        page.Drawing.SelectedScale = "1:500";

        page.DropToDefaultCommand.Execute(null);

        Assert.Same(Russian, page.General.SelectedLanguage);
        Assert.Equal("RODS", page.Building.ActiveProtectorsLayer.Name);
        Assert.Equal(ChosenDatabase, page.Database.Path);
        Assert.Equal("1:500", page.Drawing.SelectedScale);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void DropToDefault_OnTheBuildingTab_LeavesTheLanguage()
    {
        var page = CreateOnBuildingTab();
        page.Building.ActiveProtectorsLayer.Name = "RODS";

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal("LP_RODS", page.Building.ActiveProtectorsLayer.Name);
        Assert.Same(English, page.General.SelectedLanguage);
    }

    [Fact]
    public void FailedScaleChange_KeepsTheDraftAndShowsTheMessage()
    {
        var page = CreateOnDrawingTab();
        _drawing.SetResult = OperationResult<string>.Fail("The drawing has no scale \"1:500\".");
        page.Drawing.SelectedScale = "1:500";

        page.ApplyCommand.Execute(null);

        Assert.Equal("1:500", page.Drawing.SelectedScale);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Failed, page.Status);
        Assert.Contains("The drawing has no scale \"1:500\".", page.StatusText);
    }

    [Fact]
    public void DropToDefault_OnTheDrawingTab_IsDisabledAndChangesNothing()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedScale = "1:500";

        Assert.Equal(SettingsTab.Drawing, page.SelectedTab);
        Assert.False(page.IsGeneralTabSelected);
        Assert.False(page.HasDefaults);
        Assert.False(page.DropToDefaultCommand.CanExecute(null));
        Assert.Equal("The drawing settings are kept in the drawing and have no defaults", page.DropToDefaultToolTip);

        page.DropToDefaultCommand.Execute(null);

        Assert.Same(English, page.General.SelectedLanguage);
        Assert.Equal("1:500", page.Drawing.SelectedScale);
        Assert.True(page.IsDirty);

        page.IsGeneralTabSelected = true;

        Assert.True(page.DropToDefaultCommand.CanExecute(null));
        Assert.Equal("Puts back the default settings of this tab; press Apply to save them", page.DropToDefaultToolTip);
    }

    [Fact]
    public void Refresh_PicksUpTheScaleChangedInTheDrawing()
    {
        var page = CreateOnDrawingTab();
        _drawing.Current = "1:50";

        page.Refresh();

        Assert.Equal("1:50", page.Drawing.SelectedScale);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Refresh_KeepsAnUnsavedScaleTheDrawingStillHas()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedScale = "1:500";

        page.Refresh();

        Assert.Equal("1:500", page.Drawing.SelectedScale);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
    }

    [Fact]
    public void Refresh_DropsAnUnsavedScaleTheDrawingNoLongerHas()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedScale = "1:500";
        _drawing.Names = ["1:1", "1:100"];

        page.Refresh();

        Assert.Equal(["1:1", "1:100"], page.Drawing.Scales);
        Assert.Equal("1:100", page.Drawing.SelectedScale);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Fact]
    public void Refresh_AfterTheDrawingIsClosed_DisablesTheScale()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedScale = "1:500";
        _drawing.GetFailure = "No drawing is open.";

        page.Refresh();

        Assert.False(page.Drawing.HasDrawing);
        Assert.True(page.Drawing.HasDrawingWarning);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Units_AreExactlyMillimetersCentimetersAndMeters()
    {
        var page = Create();

        Assert.Equal(["mm", "cm", "m"], page.Drawing.Units.Select(u => u.Code));
        Assert.Equal(["Millimeters", "Centimeters", "Meters"], page.Drawing.Units.Select(u => u.Name));
        Assert.Equal(["1 unit = 1 mm", "1 unit = 1 cm", "1 unit = 1 m"], page.Drawing.Units.Select(u => u.Description));
    }

    [Fact]
    public void Load_SelectsTheUnitsOfTheDrawing()
    {
        _drawing.CurrentUnits = DrawingUnitOption.CentimetersCode;

        var page = Create();

        Assert.Equal("cm", page.Drawing.SelectedUnits?.Code);
        Assert.False(page.Drawing.HasUnsupportedUnits);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Load_UnsupportedUnits_SelectsNoneAndWarns()
    {
        _drawing.CurrentUnits = null;
        _drawing.UnitsName = "Inches";

        var page = Create();

        Assert.Null(page.Drawing.SelectedUnits);
        Assert.True(page.Drawing.HasUnsupportedUnits);
        Assert.Contains("Inches", page.Drawing.UnsupportedUnitsWarning);
        Assert.Contains("not guaranteed", page.Drawing.UnsupportedUnitsWarning);
        Assert.True(page.Drawing.HasDrawing);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Load_WithoutADrawing_SelectsNoUnits()
    {
        _drawing.GetFailure = "No drawing is open.";

        var page = Create();

        Assert.Null(page.Drawing.SelectedUnits);
        Assert.False(page.Drawing.HasUnsupportedUnits);
        Assert.False(page.Drawing.HasDrawing);
    }

    [Fact]
    public void Load_UnitsFailure_DisablesTheDrawingSettingsAndShowsTheMessage()
    {
        _drawing.GetUnitsFailure = "AutoCAD error while reading the drawing units.";

        var page = Create();

        Assert.Empty(page.Drawing.Scales);
        Assert.Null(page.Drawing.SelectedUnits);
        Assert.False(page.Drawing.HasDrawing);
        Assert.Contains("AutoCAD error while reading the drawing units.", page.Drawing.DrawingWarningMessage);
    }

    [Fact]
    public void ChangingTheUnits_MarksUnsavedChanges_AndChangingThemBackClearsThem()
    {
        var page = CreateOnDrawingTab();

        page.Drawing.SelectedUnits = Units(page, "m");

        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);

        page.Drawing.SelectedUnits = Units(page, "mm");

        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Fact]
    public void Apply_SetsTheDrawingUnitsOnly()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedUnits = Units(page, "m");

        page.ApplyCommand.Execute(null);

        Assert.Equal("m", Assert.Single(_drawing.SetUnitsCalls));
        Assert.Empty(_drawing.SetCalls);
        Assert.Empty(_store.Saved);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Saved, page.Status);
    }

    [Fact]
    public void Apply_OfTheScaleOnly_LeavesTheUnits()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedScale = "1:500";

        page.ApplyCommand.Execute(null);

        Assert.Empty(_drawing.SetUnitsCalls);
    }

    [Fact]
    public void Apply_OfTheScaleAndTheUnits_SetsBoth()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedScale = "1:500";
        page.Drawing.SelectedUnits = Units(page, "cm");

        page.ApplyCommand.Execute(null);

        Assert.Equal("1:500", Assert.Single(_drawing.SetCalls));
        Assert.Equal("cm", Assert.Single(_drawing.SetUnitsCalls));
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Apply_OfSupportedUnits_ClearsTheUnsupportedUnitsWarning()
    {
        _drawing.CurrentUnits = null;
        _drawing.UnitsName = "Inches";
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedUnits = Units(page, "mm");

        Assert.True(page.IsDirty);
        Assert.True(page.Drawing.HasUnsupportedUnits);

        page.ApplyCommand.Execute(null);

        Assert.Equal("mm", Assert.Single(_drawing.SetUnitsCalls));
        Assert.False(page.Drawing.HasUnsupportedUnits);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void FailedUnitsChange_KeepsTheDraftAndTheScaleSetBeforeIt()
    {
        var page = CreateOnDrawingTab();
        _drawing.SetUnitsResult = OperationResult<string>.Fail("The drawing is read-only.");
        page.Drawing.SelectedScale = "1:500";
        page.Drawing.SelectedUnits = Units(page, "m");

        page.ApplyCommand.Execute(null);

        Assert.Equal("1:500", _drawing.Current);
        Assert.Equal("m", page.Drawing.SelectedUnits?.Code);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Failed, page.Status);
        Assert.Contains("The drawing is read-only.", page.StatusText);

        _drawing.SetUnitsResult = null;
        page.ApplyCommand.Execute(null);

        Assert.Single(_drawing.SetCalls);
        Assert.Equal(DrawingUnitOption.MetersCode, _drawing.CurrentUnits);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void DropToDefault_LeavesTheUnits()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedUnits = Units(page, "m");

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal("m", page.Drawing.SelectedUnits?.Code);
    }

    [Fact]
    public void Refresh_PicksUpTheUnitsChangedInTheDrawing()
    {
        var page = CreateOnDrawingTab();
        _drawing.CurrentUnits = DrawingUnitOption.MetersCode;

        page.Refresh();

        Assert.Equal("m", page.Drawing.SelectedUnits?.Code);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Refresh_KeepsUnsavedUnits()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedUnits = Units(page, "cm");

        page.Refresh();

        Assert.Equal("cm", page.Drawing.SelectedUnits?.Code);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
    }

    [Fact]
    public void Refresh_OfADrawingWithUnsupportedUnits_SelectsNoneAndWarns()
    {
        var page = CreateOnDrawingTab();
        _drawing.CurrentUnits = null;
        _drawing.UnitsName = "Feet";

        page.Refresh();

        Assert.Null(page.Drawing.SelectedUnits);
        Assert.True(page.Drawing.HasUnsupportedUnits);
        Assert.Contains("Feet", page.Drawing.UnsupportedUnitsWarning);
    }

    [Fact]
    public void Load_ShowsThePrecisionOfTheDrawing()
    {
        _drawing.Precision = 4;

        var page = Create();

        Assert.Equal("4", page.Drawing.PrecisionText);
        Assert.False(page.Drawing.HasPrecisionError);
        Assert.False(page.Drawing.HasUnsupportedPrecision);
        Assert.Equal("Preview: X = 1250.4000", page.Drawing.PrecisionPreview);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Load_UnsupportedPrecision_LeavesTheFieldEmptyAndWarns()
    {
        _drawing.Precision = 8;

        var page = Create();

        Assert.Equal("", page.Drawing.PrecisionText);
        Assert.False(page.Drawing.HasPrecisionError);
        Assert.True(page.Drawing.HasUnsupportedPrecision);
        Assert.Contains("8 decimal places", page.Drawing.UnsupportedPrecisionWarning);
        Assert.Contains("from 0 to 6", page.Drawing.UnsupportedPrecisionWarning);
        Assert.False(page.IsDirty);
        Assert.False(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void Load_PrecisionFailure_DisablesTheDrawingSettingsAndShowsTheMessage()
    {
        _drawing.GetPrecisionFailure = "AutoCAD error while reading the drawing precision.";

        var page = Create();

        Assert.False(page.Drawing.HasDrawing);
        Assert.Equal("", page.Drawing.PrecisionText);
        Assert.False(page.Drawing.HasPrecisionError);
        Assert.Contains("AutoCAD error while reading the drawing precision.", page.Drawing.DrawingWarningMessage);
    }

    [Fact]
    public void ChangingThePrecision_MarksUnsavedChanges_AndChangingItBackClearsThem()
    {
        var page = CreateOnDrawingTab();

        page.Drawing.PrecisionText = "3";

        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
        Assert.Equal("Preview: X = 1250.400", page.Drawing.PrecisionPreview);

        page.Drawing.PrecisionText = "2";

        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Theory]
    [InlineData("7")]
    [InlineData("-1")]
    [InlineData("2.5")]
    [InlineData("abc")]
    [InlineData("")]
    public void InvalidPrecision_ShowsTheErrorAndBlocksApply(string text)
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedScale = "1:500";

        page.Drawing.PrecisionText = text;

        Assert.True(page.Drawing.HasPrecisionError);
        Assert.Equal("Enter a whole number from 0 to 6.", page.Drawing.PrecisionError);
        Assert.False(page.ApplyCommand.CanExecute(null));
        Assert.Equal("Preview: X = 1250.40", page.Drawing.PrecisionPreview);

        page.ApplyCommand.Execute(null);

        Assert.Empty(_drawing.SetCalls);
        Assert.Empty(_drawing.SetPrecisionCalls);
    }

    [Fact]
    public void StepButtons_KeepThePrecisionFromZeroToSix()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.PrecisionText = "1";

        page.Drawing.DecreasePrecisionCommand.Execute(null);
        page.Drawing.DecreasePrecisionCommand.Execute(null);

        Assert.Equal("0", page.Drawing.PrecisionText);

        page.Drawing.PrecisionText = "5";
        page.Drawing.IncreasePrecisionCommand.Execute(null);
        page.Drawing.IncreasePrecisionCommand.Execute(null);

        Assert.Equal("6", page.Drawing.PrecisionText);
    }

    [Fact]
    public void StepButtons_FromAnUnsupportedPrecision_GoIntoTheSupportedRange()
    {
        _drawing.Precision = 8;
        var page = CreateOnDrawingTab();

        page.Drawing.DecreasePrecisionCommand.Execute(null);

        Assert.Equal("6", page.Drawing.PrecisionText);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Apply_SetsTheDrawingPrecisionOnly()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.PrecisionText = "0";

        page.ApplyCommand.Execute(null);

        Assert.Equal(0, Assert.Single(_drawing.SetPrecisionCalls));
        Assert.Empty(_drawing.SetCalls);
        Assert.Empty(_drawing.SetUnitsCalls);
        Assert.Empty(_store.Saved);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Saved, page.Status);
    }

    [Fact]
    public void Apply_OfASupportedPrecision_ClearsTheUnsupportedPrecisionWarning()
    {
        _drawing.Precision = 8;
        var page = CreateOnDrawingTab();
        page.Drawing.PrecisionText = "3";

        page.ApplyCommand.Execute(null);

        Assert.Equal(3, _drawing.Precision);
        Assert.False(page.Drawing.HasUnsupportedPrecision);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void FailedPrecisionChange_KeepsTheDraftAndShowsTheMessage()
    {
        var page = CreateOnDrawingTab();
        _drawing.SetPrecisionResult = OperationResult<int>.Fail("The drawing is read-only.");
        page.Drawing.PrecisionText = "5";

        page.ApplyCommand.Execute(null);

        Assert.Equal("5", page.Drawing.PrecisionText);
        Assert.Equal(2, _drawing.Precision);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Failed, page.Status);
        Assert.Contains("The drawing is read-only.", page.StatusText);
    }

    [Fact]
    public void DropToDefault_LeavesThePrecision()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.PrecisionText = "5";

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal("5", page.Drawing.PrecisionText);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Refresh_PicksUpThePrecisionChangedInTheDrawing()
    {
        var page = CreateOnDrawingTab();
        _drawing.Precision = 6;

        page.Refresh();

        Assert.Equal("6", page.Drawing.PrecisionText);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Refresh_KeepsAnUnsavedPrecision()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.PrecisionText = "4";

        page.Refresh();

        Assert.Equal("4", page.Drawing.PrecisionText);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
    }

    [Fact]
    public void Load_ListsTheDrawingTextStylesWithTheCurrentOneSelectedAndMarked()
    {
        var page = Create();

        Assert.Equal(["Standard", "GOST 2.304", "LP_TEXT"], page.Drawing.TextStyles.Select(s => s.Name));
        Assert.Equal("Standard", page.Drawing.SelectedTextStyle?.Name);
        Assert.Equal("Standard — txt.shx (current in drawing)", page.Drawing.SelectedTextStyle?.DisplayName);
        Assert.Equal("LP_TEXT — Arial Narrow", TextStyle(page, "LP_TEXT").DisplayName);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Load_TextStylesFailure_DisablesTheDrawingSettingsAndShowsTheMessage()
    {
        _drawing.GetTextStylesFailure = "AutoCAD error while reading the drawing text styles.";

        var page = Create();

        Assert.False(page.Drawing.HasDrawing);
        Assert.Empty(page.Drawing.TextStyles);
        Assert.Null(page.Drawing.SelectedTextStyle);
        Assert.Contains("AutoCAD error while reading the drawing text styles.", page.Drawing.DrawingWarningMessage);
    }

    [Fact]
    public void Load_WithoutADrawing_ListsNoTextStyles()
    {
        _drawing.GetFailure = "No drawing is open.";

        var page = Create();

        Assert.Empty(page.Drawing.TextStyles);
        Assert.Null(page.Drawing.SelectedTextStyle);
    }

    [Fact]
    public void ChangingTheTextStyle_MarksUnsavedChanges_AndChangingItBackClearsThem()
    {
        var page = CreateOnDrawingTab();

        page.Drawing.SelectedTextStyle = TextStyle(page, "GOST 2.304");

        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);

        page.Drawing.SelectedTextStyle = TextStyle(page, "Standard");

        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Fact]
    public void Apply_SetsTheDrawingTextStyleOnlyWithoutSavingTheSettings()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedTextStyle = TextStyle(page, "GOST 2.304");

        page.ApplyCommand.Execute(null);

        Assert.Equal("GOST 2.304", Assert.Single(_drawing.SetTextStyleCalls));
        Assert.Empty(_drawing.SetCalls);
        Assert.Empty(_drawing.SetUnitsCalls);
        Assert.Empty(_drawing.SetPrecisionCalls);
        Assert.Empty(_store.Saved);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Saved, page.Status);
        Assert.True(TextStyle(page, "GOST 2.304").IsCurrent);
        Assert.False(TextStyle(page, "Standard").IsCurrent);
    }

    [Fact]
    public void Apply_OfAnotherDrawingSetting_LeavesTheTextStyle()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedScale = "1:500";

        page.ApplyCommand.Execute(null);

        Assert.Empty(_drawing.SetTextStyleCalls);
    }

    [Fact]
    public void FailedTextStyleChange_KeepsTheDraftAndShowsTheMessage()
    {
        var page = CreateOnDrawingTab();
        _drawing.SetTextStyleResult = OperationResult<string>.Fail("The drawing has no text style \"GOST 2.304\".");
        page.Drawing.SelectedTextStyle = TextStyle(page, "GOST 2.304");

        page.ApplyCommand.Execute(null);

        Assert.Equal("GOST 2.304", page.Drawing.SelectedTextStyle?.Name);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Failed, page.Status);
        Assert.Contains("The drawing has no text style \"GOST 2.304\".", page.StatusText);
    }

    [Fact]
    public void DropToDefault_LeavesTheTextStyle()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedTextStyle = TextStyle(page, "LP_TEXT");

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal("LP_TEXT", page.Drawing.SelectedTextStyle?.Name);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Refresh_PicksUpTheTextStyleChangedInTheDrawing()
    {
        var page = CreateOnDrawingTab();
        _drawing.CurrentTextStyle = "LP_TEXT";

        page.Refresh();

        Assert.Equal("LP_TEXT", page.Drawing.SelectedTextStyle?.Name);
        Assert.True(TextStyle(page, "LP_TEXT").IsCurrent);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Refresh_KeepsAnUnsavedTextStyleTheDrawingStillHas()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedTextStyle = TextStyle(page, "LP_TEXT");

        page.Refresh();

        Assert.Equal("LP_TEXT", page.Drawing.SelectedTextStyle?.Name);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Refresh_DropsAnUnsavedTextStyleTheDrawingNoLongerHas()
    {
        var page = CreateOnDrawingTab();
        page.Drawing.SelectedTextStyle = TextStyle(page, "LP_TEXT");
        _drawing.TextStyles = [new DrawingTextStyle { Name = "Standard", Font = "txt.shx" }];

        page.Refresh();

        Assert.Equal(["Standard"], page.Drawing.TextStyles.Select(s => s.Name));
        Assert.Equal("Standard", page.Drawing.SelectedTextStyle?.Name);
        Assert.False(page.IsDirty);
    }

    private static DrawingTextStyleOptionViewModel TextStyle(SettingsPageViewModel page, string name) =>
        page.Drawing.TextStyles.Single(s => s.Name == name);

    private static DrawingUnitOptionViewModel Units(SettingsPageViewModel page, string code) =>
        page.Drawing.Units.Single(u => u.Code == code);

    // -------------------------------------------------------------------------
    // Building
    // -------------------------------------------------------------------------

    private SettingsPageViewModel CreateOnBuildingTab()
    {
        var page = Create();
        page.IsBuildingTabSelected = true;

        return page;
    }

    [Fact]
    public void Load_ShowsTheSavedLayerNames()
    {
        var settings = new ApplicationSettings { Language = LanguageOption.EnglishCode, ProtectionAreasLayer = "MY_ZONES" };
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(settings);

        var page = CreateOnBuildingTab();

        Assert.Equal("MY_ZONES", page.Building.ProtectionAreasLayer.Name);
        Assert.Equal("LP_RODS", page.Building.ActiveProtectorsLayer.Name);
        Assert.Equal("LP_ZONE_LABELS", page.Building.ProtectionAreaLabelsLayer.Name);
        Assert.Equal("LP_RODS_INACTIVE", page.Building.InactiveProtectorsLayer.Name);
        Assert.False(page.IsDirty);
        Assert.False(page.Building.HasLayerError);
    }

    [Fact]
    public void ChangingALayerName_MarksUnsavedChanges_AndChangingItBackClearsThem()
    {
        var page = CreateOnBuildingTab();

        page.Building.ActiveProtectorsLayer.Name = "RODS";

        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
        Assert.True(page.ApplyCommand.CanExecute(null));

        page.Building.ActiveProtectorsLayer.Name = "LP_RODS";

        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Theory]
    [InlineData("", "Enter a layer name.")]
    [InlineData(" RODS", "The layer name must not start or end with a space.")]
    [InlineData("A*B", "The layer name must not contain any of <>/\\\":;?*|,=`")]
    [InlineData("0", "Layer 0 belongs to AutoCAD; choose another name.")]
    public void InvalidLayerName_ShowsTheErrorAndBlocksApply(string name, string error)
    {
        var page = CreateOnBuildingTab();

        page.Building.InactiveProtectorsLayer.Name = name;

        Assert.True(page.Building.HasLayerError);
        Assert.Equal(error, page.Building.InactiveProtectorsLayer.Error);
        Assert.False(page.Building.ActiveProtectorsLayer.HasError);
        Assert.False(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void RepeatedLayerName_MarksBothFieldsAndBlocksApply()
    {
        var page = CreateOnBuildingTab();

        page.Building.ProtectionAreaLabelsLayer.Name = "lp_zones";

        Assert.Equal("This name is already used for another layer.", page.Building.ProtectionAreasLayer.Error);
        Assert.Equal("This name is already used for another layer.", page.Building.ProtectionAreaLabelsLayer.Error);
        Assert.False(page.ApplyCommand.CanExecute(null));

        page.Building.ProtectionAreaLabelsLayer.Name = "LABELS";

        Assert.False(page.Building.HasLayerError);
        Assert.True(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void Apply_RenamesTheChangedLayersThenSavesTheNames()
    {
        var page = CreateOnBuildingTab();
        page.Building.ActiveProtectorsLayer.Name = "RODS";
        page.Building.ProtectionAreasLayer.Name = "ZONES";

        page.ApplyCommand.Execute(null);

        var renames = Assert.Single(_drawing.RenameCalls);
        Assert.Equal(
            [(BuildingLayer.ActiveProtectors, "LP_RODS", "RODS"), (BuildingLayer.ProtectionAreas, "LP_ZONES", "ZONES")],
            renames.Select(r => (r.Layer, r.OldName, r.NewName)));
        var saved = Assert.Single(_store.Saved);
        Assert.Equal("RODS", saved.ActiveProtectorsLayer);
        Assert.Equal("ZONES", saved.ProtectionAreasLayer);
        Assert.Equal(SettingsStatus.Saved, page.Status);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void ApplyOfTheLanguageOnly_DoesNotRenameLayers()
    {
        var page = Create();
        page.General.SelectedLanguage = Russian;

        page.ApplyCommand.Execute(null);

        Assert.Empty(_drawing.RenameCalls);
        Assert.Single(_store.Saved);
    }

    [Fact]
    public void FailedRename_SavesNothingAndShowsTheMessage()
    {
        var page = CreateOnBuildingTab();
        _drawing.RenameResults.Enqueue(OperationResult<IReadOnlyList<LayerRename>>.Fail("The layer \"RODS\" already exists in the drawing."));
        page.Building.ActiveProtectorsLayer.Name = "RODS";

        page.ApplyCommand.Execute(null);

        Assert.Empty(_store.Saved);
        Assert.True(page.IsDirty);
        Assert.Equal("RODS", page.Building.ActiveProtectorsLayer.Name);
        Assert.Equal(SettingsStatus.Failed, page.Status);
        Assert.Equal("✕ The settings were not saved. The drawing layers were not renamed: The layer \"RODS\" already exists in the drawing.",
            page.StatusText);
    }

    [Fact]
    public void FailedSave_RenamesTheLayersBack()
    {
        var page = CreateOnBuildingTab();
        _store.SaveResult = OperationResult<ApplicationSettings>.Fail("The folder is read-only.");
        page.Building.ActiveProtectorsLayer.Name = "RODS";

        page.ApplyCommand.Execute(null);

        Assert.Equal(2, _drawing.RenameCalls.Count);
        var back = Assert.Single(_drawing.RenameCalls[1]);
        Assert.Equal(("RODS", "LP_RODS"), (back.OldName, back.NewName));
        Assert.Equal("✕ The settings were not saved. The folder is read-only.", page.StatusText);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void FailedSave_WithoutRenamedLayers_DoesNotRenameBack()
    {
        var page = CreateOnBuildingTab();
        _drawing.RenameResults.Enqueue(OperationResult<IReadOnlyList<LayerRename>>.Ok([]));
        _store.SaveResult = OperationResult<ApplicationSettings>.Fail("The folder is read-only.");
        page.Building.ActiveProtectorsLayer.Name = "RODS";

        page.ApplyCommand.Execute(null);

        Assert.Single(_drawing.RenameCalls);
    }

    [Fact]
    public void FailedSaveAndRenameBack_ShowsBothMessages()
    {
        var page = CreateOnBuildingTab();
        _drawing.RenameResults.Enqueue(OperationResult<IReadOnlyList<LayerRename>>.Ok(
            [new LayerRename { Layer = BuildingLayer.ActiveProtectors, OldName = "LP_RODS", NewName = "RODS" }]));
        _drawing.RenameResults.Enqueue(OperationResult<IReadOnlyList<LayerRename>>.Fail("Layer RODS is in use."));
        _store.SaveResult = OperationResult<ApplicationSettings>.Fail("The folder is read-only.");
        page.Building.ActiveProtectorsLayer.Name = "RODS";

        page.ApplyCommand.Execute(null);

        Assert.Equal(
            "✕ The settings were not saved. The folder is read-only. The drawing layers could not be renamed back: Layer RODS is in use.",
            page.StatusText);
    }

    [Fact]
    public void DropToDefault_ResetsTheLayerNamesWithoutSaving()
    {
        var settings = new ApplicationSettings { Language = LanguageOption.EnglishCode, ActiveProtectorsLayer = "MY_RODS" };
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(settings);
        _store.DefaultsResult = OperationResult<ApplicationSettings>.Ok(new ApplicationSettings { Language = LanguageOption.EnglishCode });
        var page = CreateOnBuildingTab();
        page.Building.InactiveProtectorsLayer.Name = "";

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal("LP_RODS", page.Building.ActiveProtectorsLayer.Name);
        Assert.Equal("LP_RODS_INACTIVE", page.Building.InactiveProtectorsLayer.Name);
        Assert.False(page.Building.HasLayerError);
        Assert.True(page.IsDirty);
        Assert.Empty(_store.Saved);
    }

    // -------------------------------------------------------------------------
    // Building: protector block
    // -------------------------------------------------------------------------

    private const string SourceDrawing = @"D:\Projects\LP\blocks\lp_symbols.dwg";

    private const string EmptyDrawing = @"D:\Projects\LP\blocks\empty.dwg";

    private static BlockSource StdSource =>
        new() { DrawingPath = SourceDrawing, BlockName = "LP_ROD_STD", Handle = "1F3A" };

    private SettingsPageViewModel CreateBrowsed(string path = SourceDrawing)
    {
        _drawing.BlockDefinitions[SourceDrawing] =
        [
            new BlockDefinitionInfo { Name = "LP_ROD_STD", Handle = "1F3A" },
            new BlockDefinitionInfo { Name = "LP_ROD_TAGGED", Handle = "1F4B", AttributeTags = ["MARK", "name", "IS_ACTIVE"] },
        ];
        _drawing.BlockDefinitions[EmptyDrawing] = [];
        _dialogs.OnAskDrawingOpenPath = _ => path;

        var page = CreateOnBuildingTab();
        page.Building.Block.BrowseCommand.Execute(null);

        return page;
    }

    [Fact]
    public void Load_ShowsTheSavedBlockNameAndSource()
    {
        var settings = new ApplicationSettings
        {
            Language = LanguageOption.EnglishCode, ProtectorBlockName = "MY_PROTECTOR", BlockSource = StdSource,
        };
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(settings);

        var block = CreateOnBuildingTab().Building.Block;

        Assert.Equal("MY_PROTECTOR", block.Name);
        Assert.True(block.IsExternal);
        Assert.Equal(SourceDrawing, block.SourceDrawingPath);
        Assert.Equal("LP_ROD_STD", block.SourceBlockName);
        Assert.True(block.IsDrawingHintVisible);
    }

    [Fact]
    public void Load_Defaults_ShowTheBuiltInBlock()
    {
        var block = CreateOnBuildingTab().Building.Block;

        Assert.Equal("LP_ROD_DEFAULT", block.Name);
        Assert.True(block.IsBuiltIn);
        Assert.False(block.ResetToBuiltInCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("", "Enter a block name.")]
    [InlineData("LP ", "The block name must not start or end with a space.")]
    [InlineData("A|B", "The block name must not contain any of <>/\\\":;?*|,=`")]
    [InlineData("*U1", "The block name must not start with *: such names belong to anonymous blocks.")]
    public void InvalidBlockName_ShowsTheErrorAndBlocksApply(string name, string error)
    {
        var page = CreateOnBuildingTab();

        page.Building.Block.Name = name;

        Assert.Equal(error, page.Building.Block.NameError);
        Assert.True(page.Building.HasError);
        Assert.False(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void ChangingTheBlockName_MarksUnsavedChanges()
    {
        var page = CreateOnBuildingTab();

        page.Building.Block.Name = "MY_PROTECTOR";

        Assert.True(page.IsDirty);
        Assert.True(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void Browse_ListsTheBlockDefinitionsOfTheDrawing()
    {
        var page = CreateBrowsed();
        var block = page.Building.Block;

        Assert.Equal(SourceDrawing, block.DrawingPath);
        Assert.Equal(["LP_ROD_STD", "LP_ROD_TAGGED"], block.Definitions.Select(d => d.Name));
        Assert.Equal("Block definitions in the drawing (2)", block.DefinitionsText);
        Assert.False(block.HasNotice);
        Assert.False(block.IsDrawingHintVisible);
        Assert.False(block.AssignCommand.CanExecute(null));
        Assert.Equal("Select a block in the list", block.AssignHint);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Browse_DrawingWithoutBlocks_WarnsAndKeepsTheCurrentBlock()
    {
        var page = CreateBrowsed(EmptyDrawing);
        var block = page.Building.Block;

        Assert.False(block.HasDefinitions);
        Assert.True(block.HasNotice);
        Assert.Equal(
            "⚠ The drawing “empty.dwg” has no block definitions. Choose another drawing; the current block (LP_ROD_DEFAULT) is not changed.",
            block.NoticeText);
        Assert.True(block.IsBuiltIn);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Browse_UnreadableDrawing_ShowsTheError()
    {
        _dialogs.OnAskDrawingOpenPath = _ => @"D:\missing.dwg";
        var block = CreateOnBuildingTab().Building.Block;

        block.BrowseCommand.Execute(null);

        Assert.Equal("The blocks of the drawing could not be read: The drawing \"D:\\missing.dwg\" could not be read.", block.NoticeText);
        Assert.False(block.HasDefinitions);
    }

    [Fact]
    public void BrowseCancelled_KeepsTheShownDrawing()
    {
        var page = CreateBrowsed();
        _dialogs.OnAskDrawingOpenPath = _ => null;

        page.Building.Block.BrowseCommand.Execute(null);

        Assert.Equal(SourceDrawing, page.Building.Block.DrawingPath);
        Assert.Equal(2, page.Building.Block.Definitions.Count);
    }

    [Fact]
    public void Assign_MakesTheSelectedBlockTheDraftLook()
    {
        var page = CreateBrowsed();
        var block = page.Building.Block;
        block.SelectedDefinition = block.Definitions[0];

        block.AssignCommand.Execute(null);

        Assert.True(block.IsExternal);
        Assert.Equal(SourceDrawing, block.SourceDrawingPath);
        Assert.True(block.Definitions[0].IsAssigned);
        Assert.False(block.Definitions[1].IsAssigned);
        Assert.Equal("LP_ROD_DEFAULT", block.Name);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Assign_BlockWithApplicationAttributes_IsRefusedWithTheRemedy()
    {
        var page = CreateBrowsed();
        var block = page.Building.Block;
        block.SelectedDefinition = block.Definitions[1];

        block.AssignCommand.Execute(null);

        Assert.True(block.IsBuiltIn);
        Assert.False(page.IsDirty);
        Assert.Equal(
            "The block “LP_ROD_TAGGED” has attributes of the application: name, IS_ACTIVE. "
            + "Remove the duplicate attributes from the source block and save its drawing before using it.",
            block.NoticeText);
    }

    [Fact]
    public void ResetToBuiltIn_ClearsTheSource()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(
            new ApplicationSettings { Language = LanguageOption.EnglishCode, BlockSource = StdSource });
        var page = CreateOnBuildingTab();

        page.Building.Block.ResetToBuiltInCommand.Execute(null);

        Assert.True(page.Building.Block.IsBuiltIn);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Apply_ChangesTheDrawingBlockThenSavesIt()
    {
        var page = CreateBrowsed();
        var block = page.Building.Block;
        block.Name = "MY_PROTECTOR";
        block.SelectedDefinition = block.Definitions[0];
        block.AssignCommand.Execute(null);

        page.ApplyCommand.Execute(null);

        var change = Assert.Single(_drawing.BlockChangeCalls);
        Assert.Equal(("LP_ROD_DEFAULT", "MY_PROTECTOR"), (change.OldName, change.NewName));
        Assert.Null(change.OldSource);
        Assert.Equal(StdSource, change.NewSource);
        var saved = Assert.Single(_store.Saved);
        Assert.Equal("MY_PROTECTOR", saved.ProtectorBlockName);
        Assert.Equal(StdSource, saved.BlockSource);
        Assert.Equal(SettingsStatus.Saved, page.Status);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void ApplyOfALayerName_DoesNotChangeTheBlock()
    {
        var page = CreateOnBuildingTab();
        page.Building.ActiveProtectorsLayer.Name = "RODS";

        page.ApplyCommand.Execute(null);

        Assert.Empty(_drawing.BlockChangeCalls);
        Assert.Single(_store.Saved);
    }

    [Fact]
    public void FailedBlockChange_RenamesTheLayersBackAndSavesNothing()
    {
        var page = CreateOnBuildingTab();
        _drawing.BlockChangeResults.Enqueue(OperationResult<bool>.Fail("The block \"MY_PROTECTOR\" already exists in the drawing."));
        page.Building.ActiveProtectorsLayer.Name = "RODS";
        page.Building.Block.Name = "MY_PROTECTOR";

        page.ApplyCommand.Execute(null);

        Assert.Empty(_store.Saved);
        Assert.Equal(2, _drawing.RenameCalls.Count);
        Assert.Equal(
            "✕ The settings were not saved. The protector block of the drawing was not changed: The block \"MY_PROTECTOR\" already exists in the drawing.",
            page.StatusText);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void FailedSave_ChangesTheBlockBack()
    {
        var page = CreateOnBuildingTab();
        _store.SaveResult = OperationResult<ApplicationSettings>.Fail("The folder is read-only.");
        page.Building.Block.Name = "MY_PROTECTOR";

        page.ApplyCommand.Execute(null);

        Assert.Equal(2, _drawing.BlockChangeCalls.Count);
        var back = _drawing.BlockChangeCalls[1];
        Assert.Equal(("MY_PROTECTOR", "LP_ROD_DEFAULT"), (back.OldName, back.NewName));
        Assert.Equal("✕ The settings were not saved. The folder is read-only.", page.StatusText);
    }

    [Fact]
    public void FailedSaveAndBlockChangeBack_ShowsBothMessages()
    {
        var page = CreateOnBuildingTab();
        _drawing.BlockChangeResults.Enqueue(OperationResult<bool>.Ok(true));
        _drawing.BlockChangeResults.Enqueue(OperationResult<bool>.Fail("The drawing is locked."));
        _store.SaveResult = OperationResult<ApplicationSettings>.Fail("The folder is read-only.");
        page.Building.Block.Name = "MY_PROTECTOR";

        page.ApplyCommand.Execute(null);

        Assert.Equal(
            "✕ The settings were not saved. The folder is read-only. The protector block of the drawing could not be changed back: The drawing is locked.",
            page.StatusText);
    }

    [Fact]
    public void DropToDefault_ResetsTheBlockWithoutSaving()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(new ApplicationSettings
        {
            Language = LanguageOption.EnglishCode, ProtectorBlockName = "MY_PROTECTOR", BlockSource = StdSource,
        });
        _store.DefaultsResult = OperationResult<ApplicationSettings>.Ok(new ApplicationSettings { Language = LanguageOption.EnglishCode });
        var page = CreateOnBuildingTab();

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal("LP_ROD_DEFAULT", page.Building.Block.Name);
        Assert.True(page.Building.Block.IsBuiltIn);
        Assert.True(page.IsDirty);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void DropToDefault_ClearsTheBrowsedDrawing()
    {
        var page = CreateBrowsed(EmptyDrawing);

        page.DropToDefaultCommand.Execute(null);

        var block = page.Building.Block;
        Assert.Equal("", block.DrawingPath);
        Assert.Empty(block.Definitions);
        Assert.False(block.HasNotice);
        Assert.True(block.IsDrawingHintVisible);
    }

    [Fact]
    public void Apply_KeepsTheBrowsedDrawing()
    {
        var page = CreateBrowsed();
        page.Building.Block.Name = "MY_PROTECTOR";

        page.ApplyCommand.Execute(null);

        Assert.Equal(SourceDrawing, page.Building.Block.DrawingPath);
        Assert.Equal(2, page.Building.Block.Definitions.Count);
    }

    private const string ChosenDatabase = @"D:\Projects\LP\rods_catalog.sqlite";

    private static string DefaultDatabase => DatabasePathHelper.GetUserDatabasePath();

    private SettingsPageViewModel CreateOnDatabaseTab()
    {
        var page = Create();
        page.IsDatabaseTabSelected = true;

        return page;
    }

    private static OperationResult<DatabaseConnectionState> NotFound =>
        OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.FileNotFound, "The database file was not found.");

    [Fact]
    public void DatabaseTab_WithoutSavedPath_ShowsTheDefaultDatabaseConnected()
    {
        var page = CreateOnDatabaseTab();

        Assert.Equal(DefaultDatabase, page.Database.Path);
        Assert.True(page.Database.IsConnected);
        Assert.False(page.Database.HasError);
        Assert.Equal([DefaultDatabase], _database.Checks);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void DatabaseTab_ShowsTheSavedPath()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(
            new ApplicationSettings { Language = LanguageOption.EnglishCode, DatabasePath = ChosenDatabase });

        var page = CreateOnDatabaseTab();

        Assert.Equal(ChosenDatabase, page.Database.Path);
        Assert.Equal([ChosenDatabase], _database.Checks);
    }

    [Fact]
    public void Browse_SetsThePathChecksItAndMarksDirty()
    {
        _dialogs.OnAskDatabaseOpenPath = _ => ChosenDatabase;
        var page = CreateOnDatabaseTab();

        page.Database.BrowseCommand.Execute(null);

        Assert.Equal([DefaultDatabase], _dialogs.DatabaseOpenPaths);
        Assert.Equal(ChosenDatabase, page.Database.Path);
        Assert.Equal(ChosenDatabase, _database.Checks[^1]);
        Assert.True(page.Database.IsConnected);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
        Assert.True(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void BrowseCancelled_KeepsThePath()
    {
        var page = CreateOnDatabaseTab();

        page.Database.BrowseCommand.Execute(null);

        Assert.Equal(DefaultDatabase, page.Database.Path);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Apply_SavesTheChosenDatabasePath()
    {
        _dialogs.OnAskDatabaseOpenPath = _ => ChosenDatabase;
        var page = CreateOnDatabaseTab();
        page.Database.BrowseCommand.Execute(null);

        page.ApplyCommand.Execute(null);

        Assert.Equal(ChosenDatabase, Assert.Single(_store.Saved).DatabasePath);
        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Saved, page.Status);
    }

    [Fact]
    public void Apply_DefaultDatabase_SavesNoPath()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(
            new ApplicationSettings { Language = LanguageOption.EnglishCode, DatabasePath = ChosenDatabase });
        _dialogs.OnAskDatabaseOpenPath = _ => DefaultDatabase;
        var page = CreateOnDatabaseTab();
        page.Database.BrowseCommand.Execute(null);

        page.ApplyCommand.Execute(null);

        Assert.Null(Assert.Single(_store.Saved).DatabasePath);
    }

    [Fact]
    public void ChosenFileFailing_ShowsTheErrorAndBlocksApply()
    {
        _database.Results[ChosenDatabase] = OperationResult<DatabaseConnectionState>.Ok(
            DatabaseConnectionState.Failed, "file is not a database");
        _dialogs.OnAskDatabaseOpenPath = _ => ChosenDatabase;
        var page = CreateOnDatabaseTab();

        page.Database.BrowseCommand.Execute(null);

        Assert.True(page.Database.HasError);
        Assert.True(page.Database.HasDatabaseError);
        Assert.Contains("file is not a database", page.Database.ErrorText);
        Assert.Equal(ChosenDatabase, page.Database.Path);
        Assert.False(page.ApplyCommand.CanExecute(null));

        page.ApplyCommand.Execute(null);

        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void ChosenFileWithIncompatibleTables_ShowsTheErrorDisablesManageAndBlocksApply()
    {
        _database.Results[ChosenDatabase] = OperationResult<DatabaseConnectionState>.Ok(
            DatabaseConnectionState.IncompatibleSchema, "The database has other tables but no table lightning_protectors.");
        _dialogs.OnAskDatabaseOpenPath = _ => ChosenDatabase;
        var page = CreateOnDatabaseTab();

        page.Database.BrowseCommand.Execute(null);

        Assert.True(page.Database.HasError);
        Assert.True(page.Database.HasDatabaseError);
        Assert.Equal("✕ The database does not fit the application: The database has other tables but no table lightning_protectors.",
            page.Database.ErrorText);
        Assert.False(page.Database.ManageRecordsCommand.CanExecute(null));
        Assert.False(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void SavedFileNotFound_ShowsTheErrorKeepsThePathAndOtherTabsApply()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(
            new ApplicationSettings { Language = LanguageOption.EnglishCode, DatabasePath = ChosenDatabase });
        _database.Results[ChosenDatabase] = NotFound;

        var page = CreateOnDatabaseTab();

        Assert.True(page.Database.HasError);
        Assert.False(page.Database.HasDatabaseError);
        Assert.Equal("✕ File not found. The lightning protector database is unavailable.", page.Database.ErrorText);
        Assert.Equal(ChosenDatabase, page.Database.Path);
        Assert.DoesNotContain(DefaultDatabase, _database.Checks);

        page.IsGeneralTabSelected = true;
        page.General.SelectedLanguage = Russian;
        page.ApplyCommand.Execute(null);

        Assert.Equal(ChosenDatabase, Assert.Single(_store.Saved).DatabasePath);
    }

    [Fact]
    public void Refresh_ChecksTheDatabaseAgain()
    {
        var page = CreateOnDatabaseTab();
        _database.Results[DefaultDatabase] = NotFound;

        page.Refresh();

        Assert.Equal(DatabaseConnectionState.FileNotFound, page.Database.State);
    }

    [Fact]
    public void DropToDefault_ResetsToTheDefaultDatabaseWithoutSaving()
    {
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(
            new ApplicationSettings { Language = LanguageOption.EnglishCode, DatabasePath = ChosenDatabase });
        _store.DefaultsResult = OperationResult<ApplicationSettings>.Ok(new ApplicationSettings { Language = LanguageOption.EnglishCode });
        var page = CreateOnDatabaseTab();

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal(DefaultDatabase, page.Database.Path);
        Assert.True(page.IsDirty);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void ManageRecords_Connected_OpensTheRecordsOfTheShownFile()
    {
        _records.Repository.Add("Rod 1");
        _dialogs.OnAskDatabaseOpenPath = _ => ChosenDatabase;
        var page = CreateOnDatabaseTab();
        page.Database.BrowseCommand.Execute(null);

        Assert.True(page.Database.ManageRecordsCommand.CanExecute(null));
        page.Database.ManageRecordsCommand.Execute(null);

        Assert.Equal([ChosenDatabase], _records.Opened);
        var dialog = Assert.Single(_dialogs.RecordDialogs);
        Assert.Equal(ChosenDatabase, dialog.Path);
        Assert.Equal("Rod 1", Assert.Single(dialog.Records).Name);
    }

    [Fact]
    public void ManageRecords_NotConnected_IsDisabled()
    {
        _database.Results[DefaultDatabase] = NotFound;
        var page = CreateOnDatabaseTab();

        Assert.False(page.Database.ManageRecordsCommand.CanExecute(null));
    }

    [Fact]
    public void ManageRecords_FileCannotBeOpened_ShowsTheErrorWithoutTheDialog()
    {
        _records.Failure = "The database file was not found.";
        var page = CreateOnDatabaseTab();

        page.Database.ManageRecordsCommand.Execute(null);

        Assert.Empty(_dialogs.RecordDialogs);
        Assert.True(page.Database.HasError);
        Assert.Contains("The database file was not found.", page.Database.ErrorText);
    }

    [Fact]
    public void ManageRecords_ChecksTheFileAgainAfterTheDialogCloses()
    {
        var page = CreateOnDatabaseTab();
        _dialogs.OnShowRecords = _ => _database.Results[DefaultDatabase] = NotFound;

        page.Database.ManageRecordsCommand.Execute(null);

        Assert.Equal(DatabaseConnectionState.FileNotFound, page.Database.State);
        Assert.False(page.IsDirty);
    }
}

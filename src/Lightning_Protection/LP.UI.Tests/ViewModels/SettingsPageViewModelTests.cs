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

    [Fact]
    public void Units_AreExactlyMillimetersCentimetersAndMeters()
    {
        var page = Create();

        Assert.Equal(["mm", "cm", "m"], page.Units.Select(u => u.Code));
        Assert.Equal(["Millimeters", "Centimeters", "Meters"], page.Units.Select(u => u.Name));
        Assert.Equal(["1 unit = 1 mm", "1 unit = 1 cm", "1 unit = 1 m"], page.Units.Select(u => u.Description));
    }

    [Fact]
    public void Load_SelectsTheUnitsOfTheDrawing()
    {
        _drawing.CurrentUnits = DrawingUnitOption.CentimetersCode;

        var page = Create();

        Assert.Equal("cm", page.SelectedUnits?.Code);
        Assert.False(page.HasUnsupportedUnits);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Load_UnsupportedUnits_SelectsNoneAndWarns()
    {
        _drawing.CurrentUnits = null;
        _drawing.UnitsName = "Inches";

        var page = Create();

        Assert.Null(page.SelectedUnits);
        Assert.True(page.HasUnsupportedUnits);
        Assert.Contains("Inches", page.UnsupportedUnitsWarning);
        Assert.Contains("not guaranteed", page.UnsupportedUnitsWarning);
        Assert.True(page.HasDrawing);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Load_WithoutADrawing_SelectsNoUnits()
    {
        _drawing.GetFailure = "No drawing is open.";

        var page = Create();

        Assert.Null(page.SelectedUnits);
        Assert.False(page.HasUnsupportedUnits);
        Assert.False(page.HasDrawing);
    }

    [Fact]
    public void Load_UnitsFailure_DisablesTheDrawingSettingsAndShowsTheMessage()
    {
        _drawing.GetUnitsFailure = "AutoCAD error while reading the drawing units.";

        var page = Create();

        Assert.Empty(page.Scales);
        Assert.Null(page.SelectedUnits);
        Assert.False(page.HasDrawing);
        Assert.Contains("AutoCAD error while reading the drawing units.", page.DrawingWarningMessage);
    }

    [Fact]
    public void ChangingTheUnits_MarksUnsavedChanges_AndChangingThemBackClearsThem()
    {
        var page = CreateOnDrawingTab();

        page.SelectedUnits = Units(page, "m");

        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);

        page.SelectedUnits = Units(page, "mm");

        Assert.False(page.IsDirty);
        Assert.Equal(SettingsStatus.Idle, page.Status);
    }

    [Fact]
    public void Apply_SetsTheDrawingUnitsOnly()
    {
        var page = CreateOnDrawingTab();
        page.SelectedUnits = Units(page, "m");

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
        page.SelectedScale = "1:500";

        page.ApplyCommand.Execute(null);

        Assert.Empty(_drawing.SetUnitsCalls);
    }

    [Fact]
    public void Apply_OfTheScaleAndTheUnits_SetsBoth()
    {
        var page = CreateOnDrawingTab();
        page.SelectedScale = "1:500";
        page.SelectedUnits = Units(page, "cm");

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
        page.SelectedUnits = Units(page, "mm");

        Assert.True(page.IsDirty);
        Assert.True(page.HasUnsupportedUnits);

        page.ApplyCommand.Execute(null);

        Assert.Equal("mm", Assert.Single(_drawing.SetUnitsCalls));
        Assert.False(page.HasUnsupportedUnits);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void FailedUnitsChange_KeepsTheDraftAndTheScaleSetBeforeIt()
    {
        var page = CreateOnDrawingTab();
        _drawing.SetUnitsResult = OperationResult<string>.Fail("The drawing is read-only.");
        page.SelectedScale = "1:500";
        page.SelectedUnits = Units(page, "m");

        page.ApplyCommand.Execute(null);

        Assert.Equal("1:500", _drawing.Current);
        Assert.Equal("m", page.SelectedUnits?.Code);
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
        page.SelectedUnits = Units(page, "m");

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal("m", page.SelectedUnits?.Code);
    }

    [Fact]
    public void Refresh_PicksUpTheUnitsChangedInTheDrawing()
    {
        var page = CreateOnDrawingTab();
        _drawing.CurrentUnits = DrawingUnitOption.MetersCode;

        page.Refresh();

        Assert.Equal("m", page.SelectedUnits?.Code);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Refresh_KeepsUnsavedUnits()
    {
        var page = CreateOnDrawingTab();
        page.SelectedUnits = Units(page, "cm");

        page.Refresh();

        Assert.Equal("cm", page.SelectedUnits?.Code);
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

        Assert.Null(page.SelectedUnits);
        Assert.True(page.HasUnsupportedUnits);
        Assert.Contains("Feet", page.UnsupportedUnitsWarning);
    }

    [Fact]
    public void Load_ShowsThePrecisionOfTheDrawing()
    {
        _drawing.Precision = 4;

        var page = Create();

        Assert.Equal("4", page.PrecisionText);
        Assert.False(page.HasPrecisionError);
        Assert.False(page.HasUnsupportedPrecision);
        Assert.Equal("Preview: X = 1250.4000", page.PrecisionPreview);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Load_UnsupportedPrecision_LeavesTheFieldEmptyAndWarns()
    {
        _drawing.Precision = 8;

        var page = Create();

        Assert.Equal("", page.PrecisionText);
        Assert.False(page.HasPrecisionError);
        Assert.True(page.HasUnsupportedPrecision);
        Assert.Contains("8 decimal places", page.UnsupportedPrecisionWarning);
        Assert.Contains("from 0 to 6", page.UnsupportedPrecisionWarning);
        Assert.False(page.IsDirty);
        Assert.False(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void Load_PrecisionFailure_DisablesTheDrawingSettingsAndShowsTheMessage()
    {
        _drawing.GetPrecisionFailure = "AutoCAD error while reading the drawing precision.";

        var page = Create();

        Assert.False(page.HasDrawing);
        Assert.Equal("", page.PrecisionText);
        Assert.False(page.HasPrecisionError);
        Assert.Contains("AutoCAD error while reading the drawing precision.", page.DrawingWarningMessage);
    }

    [Fact]
    public void ChangingThePrecision_MarksUnsavedChanges_AndChangingItBackClearsThem()
    {
        var page = CreateOnDrawingTab();

        page.PrecisionText = "3";

        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
        Assert.Equal("Preview: X = 1250.400", page.PrecisionPreview);

        page.PrecisionText = "2";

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
        page.SelectedScale = "1:500";

        page.PrecisionText = text;

        Assert.True(page.HasPrecisionError);
        Assert.Equal("Enter a whole number from 0 to 6.", page.PrecisionError);
        Assert.False(page.ApplyCommand.CanExecute(null));
        Assert.Equal("Preview: X = 1250.40", page.PrecisionPreview);

        page.ApplyCommand.Execute(null);

        Assert.Empty(_drawing.SetCalls);
        Assert.Empty(_drawing.SetPrecisionCalls);
    }

    [Fact]
    public void StepButtons_KeepThePrecisionFromZeroToSix()
    {
        var page = CreateOnDrawingTab();
        page.PrecisionText = "1";

        page.DecreasePrecisionCommand.Execute(null);
        page.DecreasePrecisionCommand.Execute(null);

        Assert.Equal("0", page.PrecisionText);

        page.PrecisionText = "5";
        page.IncreasePrecisionCommand.Execute(null);
        page.IncreasePrecisionCommand.Execute(null);

        Assert.Equal("6", page.PrecisionText);
    }

    [Fact]
    public void StepButtons_FromAnUnsupportedPrecision_GoIntoTheSupportedRange()
    {
        _drawing.Precision = 8;
        var page = CreateOnDrawingTab();

        page.DecreasePrecisionCommand.Execute(null);

        Assert.Equal("6", page.PrecisionText);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Apply_SetsTheDrawingPrecisionOnly()
    {
        var page = CreateOnDrawingTab();
        page.PrecisionText = "0";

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
        page.PrecisionText = "3";

        page.ApplyCommand.Execute(null);

        Assert.Equal(3, _drawing.Precision);
        Assert.False(page.HasUnsupportedPrecision);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void FailedPrecisionChange_KeepsTheDraftAndShowsTheMessage()
    {
        var page = CreateOnDrawingTab();
        _drawing.SetPrecisionResult = OperationResult<int>.Fail("The drawing is read-only.");
        page.PrecisionText = "5";

        page.ApplyCommand.Execute(null);

        Assert.Equal("5", page.PrecisionText);
        Assert.Equal(2, _drawing.Precision);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Failed, page.Status);
        Assert.Contains("The drawing is read-only.", page.StatusText);
    }

    [Fact]
    public void DropToDefault_LeavesThePrecision()
    {
        var page = CreateOnDrawingTab();
        page.PrecisionText = "5";

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal("5", page.PrecisionText);
        Assert.True(page.IsDirty);
    }

    [Fact]
    public void Refresh_PicksUpThePrecisionChangedInTheDrawing()
    {
        var page = CreateOnDrawingTab();
        _drawing.Precision = 6;

        page.Refresh();

        Assert.Equal("6", page.PrecisionText);
        Assert.False(page.IsDirty);
    }

    [Fact]
    public void Refresh_KeepsAnUnsavedPrecision()
    {
        var page = CreateOnDrawingTab();
        page.PrecisionText = "4";

        page.Refresh();

        Assert.Equal("4", page.PrecisionText);
        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
    }

    private static DrawingUnitOptionViewModel Units(SettingsPageViewModel page, string code) =>
        page.Units.Single(u => u.Code == code);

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

        Assert.Equal("MY_ZONES", page.ProtectionAreasLayer.Name);
        Assert.Equal("LP_RODS", page.ActiveProtectorsLayer.Name);
        Assert.Equal("LP_ZONE_LABELS", page.ProtectionAreaLabelsLayer.Name);
        Assert.Equal("LP_RODS_INACTIVE", page.InactiveProtectorsLayer.Name);
        Assert.False(page.IsDirty);
        Assert.False(page.HasLayerError);
    }

    [Fact]
    public void ChangingALayerName_MarksUnsavedChanges_AndChangingItBackClearsThem()
    {
        var page = CreateOnBuildingTab();

        page.ActiveProtectorsLayer.Name = "RODS";

        Assert.True(page.IsDirty);
        Assert.Equal(SettingsStatus.Unsaved, page.Status);
        Assert.True(page.ApplyCommand.CanExecute(null));

        page.ActiveProtectorsLayer.Name = "LP_RODS";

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

        page.InactiveProtectorsLayer.Name = name;

        Assert.True(page.HasLayerError);
        Assert.Equal(error, page.InactiveProtectorsLayer.Error);
        Assert.False(page.ActiveProtectorsLayer.HasError);
        Assert.False(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void RepeatedLayerName_MarksBothFieldsAndBlocksApply()
    {
        var page = CreateOnBuildingTab();

        page.ProtectionAreaLabelsLayer.Name = "lp_zones";

        Assert.Equal("This name is already used for another layer.", page.ProtectionAreasLayer.Error);
        Assert.Equal("This name is already used for another layer.", page.ProtectionAreaLabelsLayer.Error);
        Assert.False(page.ApplyCommand.CanExecute(null));

        page.ProtectionAreaLabelsLayer.Name = "LABELS";

        Assert.False(page.HasLayerError);
        Assert.True(page.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public void Apply_RenamesTheChangedLayersThenSavesTheNames()
    {
        var page = CreateOnBuildingTab();
        page.ActiveProtectorsLayer.Name = "RODS";
        page.ProtectionAreasLayer.Name = "ZONES";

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
        page.SelectedLanguage = Russian;

        page.ApplyCommand.Execute(null);

        Assert.Empty(_drawing.RenameCalls);
        Assert.Single(_store.Saved);
    }

    [Fact]
    public void FailedRename_SavesNothingAndShowsTheMessage()
    {
        var page = CreateOnBuildingTab();
        _drawing.RenameResults.Enqueue(OperationResult<IReadOnlyList<LayerRename>>.Fail("The layer \"RODS\" already exists in the drawing."));
        page.ActiveProtectorsLayer.Name = "RODS";

        page.ApplyCommand.Execute(null);

        Assert.Empty(_store.Saved);
        Assert.True(page.IsDirty);
        Assert.Equal("RODS", page.ActiveProtectorsLayer.Name);
        Assert.Equal(SettingsStatus.Failed, page.Status);
        Assert.Equal("✕ The settings were not saved. The drawing layers were not renamed: The layer \"RODS\" already exists in the drawing.",
            page.StatusText);
    }

    [Fact]
    public void FailedSave_RenamesTheLayersBack()
    {
        var page = CreateOnBuildingTab();
        _store.SaveResult = OperationResult<ApplicationSettings>.Fail("The folder is read-only.");
        page.ActiveProtectorsLayer.Name = "RODS";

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
        page.ActiveProtectorsLayer.Name = "RODS";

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
        page.ActiveProtectorsLayer.Name = "RODS";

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
        page.InactiveProtectorsLayer.Name = "";

        page.DropToDefaultCommand.Execute(null);

        Assert.Equal("LP_RODS", page.ActiveProtectorsLayer.Name);
        Assert.Equal("LP_RODS_INACTIVE", page.InactiveProtectorsLayer.Name);
        Assert.False(page.HasLayerError);
        Assert.True(page.IsDirty);
        Assert.Empty(_store.Saved);
    }
}

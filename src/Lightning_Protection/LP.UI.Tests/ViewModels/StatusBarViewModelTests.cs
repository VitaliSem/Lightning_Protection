using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels;

namespace LP.UI.Tests.ViewModels;

public class StatusBarViewModelTests
{
    private readonly FakeDrawingSettingsRepository _drawing = new();
    private readonly FakeSettingsStore _store = new();
    private readonly FakeDatabaseConnection _database = new();

    private StatusBarViewModel Create() => new(_drawing, _store, _database);

    private static string DefaultFileName => System.IO.Path.GetFileName(DatabasePathHelper.GetUserDatabasePath());

    [Fact]
    public void DrawingText_ShowsTheDrawingName()
    {
        _drawing.DrawingName = "Plant.dwg";

        Assert.Equal("Drawing: Plant.dwg", Create().DrawingText);
    }

    [Fact]
    public void NoDrawing_ShowsNoDrawingAndHidesTheDrawingSettings()
    {
        _drawing.GetFailure = "No drawing is open.";

        var status = Create();

        Assert.Equal("No drawing is open", status.DrawingText);
        Assert.False(status.HasDrawingSettings);
        Assert.Equal("", status.DrawingSettingsText);
    }

    [Fact]
    public void WithoutSavedPath_ShowsTheDefaultDatabaseConnected()
    {
        var status = Create();

        Assert.Equal("DB: " + DefaultFileName, status.DatabaseText);
        Assert.True(status.IsDatabaseConnected);
    }

    [Fact]
    public void SavedPath_IsTheCheckedAndShownDatabase()
    {
        var path = @"D:\Projects\rods.sqlite";
        _store.LoadResult = OperationResult<ApplicationSettings>.Ok(
            new ApplicationSettings { Language = LanguageOption.EnglishCode, DatabasePath = path });

        var status = Create();

        Assert.Equal("DB: rods.sqlite", status.DatabaseText);
        Assert.Equal(path, Assert.Single(_database.Checks));
    }

    [Fact]
    public void DatabaseNotFound_ShowsTheNameDisconnected()
    {
        _database.Results[DatabasePathHelper.GetUserDatabasePath()] =
            OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.FileNotFound);

        var status = Create();

        Assert.Equal("DB: " + DefaultFileName, status.DatabaseText);
        Assert.False(status.IsDatabaseConnected);
    }

    [Fact]
    public void FailedCheck_ShowsDisconnected()
    {
        _database.Results[DatabasePathHelper.GetUserDatabasePath()] = OperationResult<DatabaseConnectionState>.Fail("locked");

        Assert.False(Create().IsDatabaseConnected);
    }

    [Fact]
    public void DrawingSettingsText_ShowsTheScaleTheShortUnitsAndThePrecision()
    {
        _drawing.Current = "1:500";
        _drawing.CurrentUnits = DrawingUnitOption.CentimetersCode;
        _drawing.Precision = 3;

        var status = Create();

        Assert.True(status.HasDrawingSettings);
        Assert.Equal("1:500 · cm · 3 decimals", status.DrawingSettingsText);
    }

    [Fact]
    public void UnsupportedUnits_ShowTheirDrawingName()
    {
        _drawing.CurrentUnits = null;
        _drawing.UnitsName = "Inches";

        Assert.Equal("1:100 · Inches · 2 decimals", Create().DrawingSettingsText);
    }

    [Fact]
    public void Refresh_PicksUpTheChangedValues()
    {
        var status = Create();
        _drawing.DrawingName = "Other.dwg";
        _drawing.Precision = 0;
        _database.Results[DatabasePathHelper.GetUserDatabasePath()] =
            OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.IncompatibleSchema);

        status.Refresh();

        Assert.Equal("Drawing: Other.dwg", status.DrawingText);
        Assert.Equal("1:100 · mm · 0 decimals", status.DrawingSettingsText);
        Assert.False(status.IsDatabaseConnected);
    }
}

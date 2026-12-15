using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.Settings;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.LightningProtectors;
using static LP.UI.Tests.Fakes.FakeLightningProtectorRepository;

namespace LP.UI.Tests.ViewModels;

public class LightningProtectorsPageViewModelTests
{
    private readonly FakeLightningProtectorRepository _repository = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeDrawingSettingsRepository _drawingSettings = new();
    private readonly FakeSettingsStore _settings = new();
    private readonly FakeDatabaseConnection _database = new();
    private readonly FakeLightningProtectorRecordRepositoryFactory _records = new();

    private LightningProtectorsPageViewModel CreateLoaded()
    {
        var page = new LightningProtectorsPageViewModel(_repository, _drawingSettings, _dialogs, _settings, _database, _records);
        page.Refresh();
        return page;
    }

    // -------------------------------------------------------------------------
    // Loading
    // -------------------------------------------------------------------------

    [Fact]
    public void Refresh_FillsItemsInRepositoryOrder()
    {
        _repository.SetEntries(Entry(1), Entry(2), Entry(5));

        var page = CreateLoaded();

        Assert.Equal([1, 2, 5], page.Items.Select(i => i.Number));
    }

    [Theory]
    [InlineData(0, "1013; 2492")]
    [InlineData(3, "1012.750; 2491.600")]
    [InlineData(8, "1012.750000; 2491.600000")]
    public void Refresh_ShowsTheCoordinatesWithTheDrawingPrecision(int precision, string expected)
    {
        _drawingSettings.Precision = precision;
        _repository.SetEntries(Entry(1, x: 1012.75, y: 2491.6));

        var page = CreateLoaded();

        Assert.Equal(expected, page.Items[0].PositionText);
        Assert.Equal("20.00", page.Items[0].HeightText);
    }

    [Fact]
    public void Refresh_PrecisionFailure_ShowsTheCoordinatesWithSixDecimals()
    {
        _drawingSettings.GetPrecisionFailure = "No drawing is open.";
        _repository.SetEntries(Entry(1, x: 1.5, y: 2));

        var page = CreateLoaded();

        Assert.Equal("1.500000; 2.000000", page.Items[0].PositionText);
    }

    [Fact]
    public void Refresh_PicksUpThePrecisionChangedInTheDrawing()
    {
        _repository.SetEntries(Entry(1, x: 1.5, y: 2));
        var page = CreateLoaded();
        _drawingSettings.Precision = 0;

        page.Refresh();

        Assert.Equal("2; 2", page.Items[0].PositionText);
    }

    [Fact]
    public void Refresh_SummaryCountsTotalAndActive()
    {
        _repository.SetEntries(Entry(1), Entry(2, isActive: false), Entry(3));

        var page = CreateLoaded();

        Assert.Equal("3 total · 2 active", page.Summary);
        Assert.Equal(page.Summary, page.Subtitle);
    }

    [Fact]
    public void Refresh_EmptyDrawing_ShowsNoItems()
    {
        var page = CreateLoaded();

        Assert.Empty(page.Items);
        Assert.True(page.IsEmpty);
        Assert.Equal("0 total · 0 active", page.Summary);
        Assert.False(page.HasStatus);
    }

    [Fact]
    public void Refresh_RaisesSummaryChanged()
    {
        var page = CreateLoaded();
        var changed = new List<string?>();
        page.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _repository.SetEntries(Entry(1));
        page.Refresh();

        Assert.Contains(nameof(page.Summary), changed);
        Assert.Contains(nameof(page.Subtitle), changed);
        Assert.Contains(nameof(page.IsEmpty), changed);
        Assert.False(page.IsEmpty);
    }

    [Fact]
    public void Refresh_ReplacesItemsOnReload()
    {
        _repository.SetEntries(Entry(1), Entry(2));
        var page = CreateLoaded();

        _repository.SetEntries(Entry(3));
        page.Refresh();

        Assert.Equal([3], page.Items.Select(i => i.Number));
    }

    [Fact]
    public void Refresh_Failure_ClearsItemsAndShowsMessage()
    {
        _repository.SetEntries(Entry(1));
        var page = CreateLoaded();

        _repository.GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Fail("Read failed.");
        page.Refresh();

        Assert.Empty(page.Items);
        Assert.Equal("Read failed.", page.StatusMessage);
        Assert.True(page.HasStatus);
    }

    [Fact]
    public void Refresh_SuccessAfterFailure_ClearsLoadError()
    {
        _repository.GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Fail("Read failed.");
        var page = CreateLoaded();

        _repository.SetEntries(Entry(1));
        page.Refresh();

        Assert.False(page.HasStatus);
    }

    [Fact]
    public void Refresh_KeepsActionMessage()
    {
        _repository.SetEntries(Entry(1));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];
        page.ToggleActiveCommand.Execute(null);

        page.Refresh();

        Assert.Equal("Lightning protector #1 is now inactive.", page.StatusMessage);
    }

    // -------------------------------------------------------------------------
    // Selection
    // -------------------------------------------------------------------------

    [Fact]
    public void Refresh_KeepsSelectionByNumber()
    {
        _repository.SetEntries(Entry(1), Entry(2), Entry(3));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[1];

        _repository.SetEntries(Entry(2), Entry(3));
        page.Refresh();

        Assert.NotNull(page.SelectedItem);
        Assert.Equal(2, page.SelectedItem!.Number);
        Assert.Same(page.Items[0], page.SelectedItem);
    }

    [Fact]
    public void Refresh_SelectedProtectorGone_ClearsSelection()
    {
        _repository.SetEntries(Entry(1), Entry(2));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[1];

        _repository.SetEntries(Entry(1));
        page.Refresh();

        Assert.Null(page.SelectedItem);
        Assert.Equal("none", page.SelectedText);
    }

    // -------------------------------------------------------------------------
    // Focus
    // -------------------------------------------------------------------------

    [Fact]
    public void FocusCommand_FocusesRowNumberAndSelectsRow()
    {
        _repository.SetEntries(Entry(1), Entry(7));
        var page = CreateLoaded();
        var row = page.Items[1];

        page.FocusCommand.Execute(row);

        Assert.Equal([7], _repository.FocusedNumbers);
        Assert.Same(row, page.SelectedItem);
    }

    [Fact]
    public void FocusCommand_Success_ShowsMessage()
    {
        _repository.SetEntries(Entry(1));
        _repository.FocusResult = OperationResult<string>.Ok("", "Lightning protector #1 in focus.");
        var page = CreateLoaded();

        page.FocusCommand.Execute(page.Items[0]);

        Assert.Equal("Lightning protector #1 in focus.", page.StatusMessage);
    }

    [Fact]
    public void FocusCommand_Failure_ShowsMessage()
    {
        _repository.SetEntries(Entry(1));
        _repository.FocusResult = OperationResult<string>.Fail("Lightning protector #1 not found.");
        var page = CreateLoaded();

        page.FocusCommand.Execute(page.Items[0]);

        Assert.Equal("Lightning protector #1 not found.", page.StatusMessage);
    }

    [Fact]
    public void FocusCommand_CannotExecuteWithoutRow()
    {
        var page = CreateLoaded();

        Assert.False(page.FocusCommand.CanExecute(null));
    }

    // -------------------------------------------------------------------------
    // Add
    // -------------------------------------------------------------------------

    [Fact]
    public void AddCommand_OpensDialogWithNextNumber()
    {
        _repository.SetEntries(Entry(1), Entry(4));
        var page = CreateLoaded();

        page.AddCommand.Execute(null);

        var dialog = Assert.Single(_dialogs.Dialogs);
        Assert.Contains("#5", dialog.NumberHintText);
    }

    [Fact]
    public void AddCommand_Cancelled_InsertsNothingAndKeepsStatus()
    {
        _repository.SetEntries(Entry(1));
        var page = CreateLoaded();

        page.AddCommand.Execute(null);

        Assert.Empty(_repository.Inserted);
        Assert.Equal([1], page.Items.Select(i => i.Number));
        Assert.False(page.HasStatus);
    }

    [Fact]
    public void AddCommand_Confirmed_ReloadsSelectsAndReportsNewProtector()
    {
        _repository.SetEntries(Entry(1), Entry(2));
        _dialogs.OnShow = FakeDialogService.FillAndConfirm;
        var page = CreateLoaded();

        page.AddCommand.Execute(null);

        Assert.Single(_repository.Inserted);
        Assert.Equal([1, 2, 3], page.Items.Select(i => i.Number));
        Assert.Equal(3, page.SelectedItem?.Number);
        Assert.Equal("Lightning protector #3 added to the drawing.", page.StatusMessage);
    }

    [Fact]
    public void AddCommand_ConfirmedButReloadFails_ShowsLoadError()
    {
        _dialogs.OnShow = dialog =>
        {
            bool confirmed = FakeDialogService.FillAndConfirm(dialog);
            _repository.GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Fail("Read failed.");
            return confirmed;
        };
        var page = CreateLoaded();

        page.AddCommand.Execute(null);

        Assert.Equal("Read failed.", page.StatusMessage);
    }

    [Fact]
    public void AddCommand_DatabaseConnects_OffersSavingAsTemplate()
    {
        UseCatalog();
        var page = CreateLoaded();

        page.AddCommand.Execute(null);

        var dialog = Assert.Single(_dialogs.Dialogs);
        dialog.SelectedType = dialog.Types[1];
        Assert.True(dialog.CanSaveAsTemplate);
        Assert.Equal([CatalogPath], _records.Opened);
    }

    [Fact]
    public void AddCommand_DatabaseDoesNotConnect_DoesNotOfferSavingAsTemplate()
    {
        UseCatalog();
        _database.Results[CatalogPath] = OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.FileNotFound);
        var page = CreateLoaded();

        page.AddCommand.Execute(null);

        var dialog = Assert.Single(_dialogs.Dialogs);
        dialog.SelectedType = dialog.Types[1];
        Assert.False(dialog.CanSaveAsTemplate);
        Assert.Empty(_records.Opened);
    }

    [Fact]
    public void AddCommand_DatabaseFailsToOpen_DoesNotOfferSavingAsTemplate()
    {
        UseCatalog();
        _records.Failure = "Cannot open.";
        var page = CreateLoaded();

        page.AddCommand.Execute(null);

        var dialog = Assert.Single(_dialogs.Dialogs);
        dialog.SelectedType = dialog.Types[1];
        Assert.False(dialog.CanSaveAsTemplate);
    }

    private static bool FillAndConfirmAsTemplate(LightningProtectorDialogViewModel dialog)
    {
        dialog.Title = "Mast MM-30";
        dialog.SelectedType = dialog.Types[2];
        dialog.SaveAsTemplate = true;
        return FakeDialogService.FillAndConfirm(dialog);
    }

    [Fact]
    public void AddCommand_SavedAsTemplate_ReportsTheRecord()
    {
        UseCatalog();
        _dialogs.OnShow = FillAndConfirmAsTemplate;
        var page = CreateLoaded();

        page.AddCommand.Execute(null);

        Assert.Single(_records.Repository.Records);
        Assert.Equal("Lightning protector #1 added to the drawing and saved to the database as “Mast MM-30”.", page.StatusMessage);
    }

    [Fact]
    public void AddCommand_TemplateNotSaved_ReportsTheInsertAndTheError()
    {
        UseCatalog();
        _records.Repository.Failure = "Disk is full.";
        _dialogs.OnShow = FillAndConfirmAsTemplate;
        var page = CreateLoaded();

        page.AddCommand.Execute(null);

        Assert.Single(_repository.Inserted);
        Assert.Equal("Lightning protector #1 added to the drawing, but not saved to the database: Disk is full.", page.StatusMessage);
    }

    // -------------------------------------------------------------------------
    // From catalog
    // -------------------------------------------------------------------------

    private const string CatalogPath = @"C:\data\catalog.sqlite";

    private void UseCatalog(string path = CatalogPath) =>
        _settings.LoadResult = OperationResult<ApplicationSettings>.Ok(new ApplicationSettings { DatabasePath = path });

    [Fact]
    public void FromCatalogCommand_CanExecuteWhileTheDatabaseOfTheSettingsConnects()
    {
        UseCatalog();

        var page = CreateLoaded();

        Assert.True(page.FromCatalogCommand.CanExecute(null));
        Assert.Contains(CatalogPath, _database.Checks);
    }

    [Fact]
    public void FromCatalogCommand_CannotExecuteWhenTheDatabaseDoesNotConnect()
    {
        UseCatalog();
        _database.Results[CatalogPath] = OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.FileNotFound);

        var page = CreateLoaded();

        Assert.False(page.FromCatalogCommand.CanExecute(null));
        Assert.Equal("Connect the database file in the settings", page.FromCatalogToolTip);
    }

    [Fact]
    public void FromCatalogCommand_OpensTheCatalogOfTheSavedDatabaseFile()
    {
        UseCatalog();
        _records.Repository.Add("Rod 20", heightM: 20);
        var page = CreateLoaded();

        page.FromCatalogCommand.Execute(null);

        Assert.Equal([CatalogPath], _records.Opened);
        var catalog = Assert.Single(_dialogs.CatalogDialogs);
        Assert.Equal("Rod 20", Assert.Single(catalog.Records).Name);
    }

    [Fact]
    public void FromCatalogCommand_OpenFails_ReportsTheErrorWithoutTheCatalog()
    {
        UseCatalog();
        _records.Failure = "Cannot open the file.";
        var page = CreateLoaded();

        page.FromCatalogCommand.Execute(null);

        Assert.Empty(_dialogs.CatalogDialogs);
        Assert.Equal("Cannot open the file.", page.StatusMessage);
    }

    [Fact]
    public void FromCatalogCommand_Cancelled_InsertsNothing()
    {
        UseCatalog();
        _records.Repository.Add("Rod 20");
        var page = CreateLoaded();

        page.FromCatalogCommand.Execute(null);

        Assert.Empty(_repository.CatalogInserted);
        Assert.Equal(0, _dialogs.PickOnDrawingCount);
        Assert.False(page.HasStatus);
    }

    [Fact]
    public void FromCatalogCommand_Inserted_ReloadsSelectsTheLastAndReportsTheCount()
    {
        UseCatalog();
        _repository.SetEntries(Entry(1));
        _records.Repository.Add("Rod 20", heightM: 20, description: "Roof");
        _dialogs.OnShowCatalog = _ => true;
        var page = CreateLoaded();

        page.FromCatalogCommand.Execute(null);

        var dto = Assert.Single(_repository.CatalogInserted);
        Assert.Equal("Rod 20", dto.Title);
        Assert.Equal(20, dto.HeightM);
        Assert.Equal("Roof", dto.Description);
        Assert.Equal(1, _dialogs.PickOnDrawingCount);
        Assert.Equal([1, 2, 3], page.Items.Select(i => i.Number));
        Assert.Equal(3, page.SelectedItem?.Number);
        Assert.Equal("Lightning protectors inserted from the catalog: 2.", page.StatusMessage);
    }

    [Fact]
    public void FromCatalogCommand_NothingPlaced_ReportsNothing()
    {
        UseCatalog();
        _records.Repository.Add("Rod 20");
        _repository.CatalogPlacements = 0;
        _dialogs.OnShowCatalog = _ => true;
        var page = CreateLoaded();

        page.FromCatalogCommand.Execute(null);

        Assert.False(page.HasStatus);
    }

    [Fact]
    public void FromCatalogCommand_PlacementFails_ReportsTheError()
    {
        UseCatalog();
        _records.Repository.Add("Rod 20");
        _repository.InsertRepeatedlyResult = OperationResult<IReadOnlyList<int>>.Fail("No drawing is open.");
        _dialogs.OnShowCatalog = _ => true;
        var page = CreateLoaded();

        page.FromCatalogCommand.Execute(null);

        Assert.Equal("No drawing is open.", page.StatusMessage);
    }

    // -------------------------------------------------------------------------
    // Edit
    // -------------------------------------------------------------------------

    [Fact]
    public void EditCommand_CannotExecuteWithoutSelection()
    {
        _repository.SetEntries(Entry(1));
        var page = CreateLoaded();

        Assert.False(page.EditCommand.CanExecute(null));

        page.SelectedItem = page.Items[0];

        Assert.True(page.EditCommand.CanExecute(null));
    }

    [Fact]
    public void EditCommand_OpensDialogInEditModeForSelectedProtector()
    {
        _repository.SetEntries(Entry(1), Entry(2, x: 15, y: 25));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[1];

        page.EditCommand.Execute(null);

        var dialog = Assert.Single(_dialogs.Dialogs);
        Assert.True(dialog.IsEditMode);
        Assert.Equal("MP-2", dialog.Name);
        Assert.Equal("15.00", dialog.XText);
        Assert.Equal("25.00", dialog.YText);
    }

    [Fact]
    public void EditCommand_Cancelled_UpdatesNothingAndKeepsStatus()
    {
        _repository.SetEntries(Entry(1));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];

        page.EditCommand.Execute(null);

        Assert.Empty(_repository.Updated);
        Assert.True(page.Items[0].IsActive);
        Assert.False(page.HasStatus);
    }

    [Fact]
    public void EditCommand_Confirmed_ReloadsKeepsSelectionAndReports()
    {
        _repository.SetEntries(Entry(1), Entry(2));
        _dialogs.OnShow = dialog =>
        {
            var closed = false;
            dialog.CloseRequested += (_, result) => closed = result;
            dialog.Name = "MP-20";
            dialog.IsActive = false;
            dialog.ConfirmCommand.Execute(null);
            return closed;
        };
        var page = CreateLoaded();
        page.SelectedItem = page.Items[1];

        page.EditCommand.Execute(null);

        Assert.Equal(2, Assert.Single(_repository.Updated).Number);
        Assert.Equal(2, page.SelectedItem?.Number);
        Assert.Equal("MP-20", page.SelectedItem?.Name);
        Assert.False(page.SelectedItem?.IsActive);
        Assert.Equal("2 total · 1 active", page.Summary);
        Assert.Equal("Lightning protector #2 updated.", page.StatusMessage);
    }

    [Fact]
    public void EditCommand_ConfirmedWithRemovedAreas_ReportsTheirCount()
    {
        _repository.SetEntries(Entry(1));
        _repository.AreaCount = 2;
        _dialogs.OnShow = dialog =>
        {
            var closed = false;
            dialog.CloseRequested += (_, result) => closed = result;
            dialog.RemoveProtectionAreas = true;
            dialog.ConfirmCommand.Execute(null);
            return closed;
        };
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];

        page.EditCommand.Execute(null);

        Assert.True(Assert.Single(_repository.Updated).RemoveProtectionAreas);
        Assert.Equal("Lightning protector #1 updated. Protection areas deleted: 2.", page.StatusMessage);
    }

    private static LightningProtectorListEntry LinkedEntry(int number, Guid recordId) =>
        new(new LightningProtectorBlockData(number, "MP-" + number, "Air rod", 20, true, dbIdentifier: recordId.ToString()),
            new Point3D(0, 0));

    private static bool ConfirmWithRecordUpdate(LightningProtectorDialogViewModel dialog)
    {
        var closed = false;
        dialog.CloseRequested += (_, result) => closed = result;
        dialog.Title = "Rod 25";
        dialog.UpdateRecord = true;
        dialog.ConfirmCommand.Execute(null);
        return closed;
    }

    [Fact]
    public void EditCommand_DatabaseConnects_OffersUpdatingTheRecordOfALinkedProtector()
    {
        UseCatalog();
        _repository.SetEntries(LinkedEntry(1, Guid.NewGuid()));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];

        page.EditCommand.Execute(null);

        Assert.True(Assert.Single(_dialogs.Dialogs).CanUpdateRecord);
        Assert.Equal([CatalogPath], _records.Opened);
    }

    [Fact]
    public void EditCommand_RecordUpdated_ReportsTheRecordAndTheOtherProtectors()
    {
        UseCatalog();
        var record = _records.Repository.Add("Rod 20", heightM: 20);
        _repository.SetEntries(LinkedEntry(1, record.Id));
        _repository.UpdateFromRecordResult = OperationResult<LightningProtectorRecordSyncResult>.Ok(
            new LightningProtectorRecordSyncResult { UpdatedCount = 3 });
        _dialogs.OnShow = ConfirmWithRecordUpdate;
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];

        page.EditCommand.Execute(null);

        Assert.Equal("Rod 25", Assert.Single(_records.Repository.Records).Title);
        Assert.Equal("Lightning protector #1 updated. Database record “Rod 25” updated; other lightning protectors of the record updated: 3.",
            page.StatusMessage);
    }

    [Fact]
    public void EditCommand_RecordNotUpdated_ReportsTheEditAndTheError()
    {
        UseCatalog();
        _records.Repository.Add("Rod 20", heightM: 20);
        _records.Repository.Failure = "Disk is full.";
        _repository.SetEntries(LinkedEntry(1, Guid.NewGuid()));
        _dialogs.OnShow = ConfirmWithRecordUpdate;
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];

        page.EditCommand.Execute(null);

        Assert.Single(_repository.Updated);
        Assert.Equal("Lightning protector #1 updated. The database record was not updated: Disk is full.", page.StatusMessage);
    }

    // -------------------------------------------------------------------------
    // Delete
    // -------------------------------------------------------------------------

    [Fact]
    public void DeleteCommand_CannotExecuteWithoutSelection()
    {
        _repository.SetEntries(Entry(1));
        var page = CreateLoaded();

        Assert.False(page.DeleteCommand.CanExecute(null));

        page.SelectedItem = page.Items[0];

        Assert.True(page.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteCommand_AsksToConfirmForSelectedProtector()
    {
        _repository.SetEntries(Entry(1), Entry(2));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[1];

        page.DeleteCommand.Execute(null);

        var confirmation = Assert.Single(_dialogs.DeleteConfirmations);
        Assert.Equal(2, confirmation.Number);
        Assert.Equal("Delete lightning protector #2 MP-2?", confirmation.Message);
    }

    [Fact]
    public void DeleteCommand_Cancelled_DeletesNothingAndKeepsStatus()
    {
        _repository.SetEntries(Entry(1), Entry(2));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[1];

        page.DeleteCommand.Execute(null);

        Assert.Empty(_repository.Deleted);
        Assert.Equal([1, 2], page.Items.Select(i => i.Number));
        Assert.Equal(2, page.SelectedItem?.Number);
        Assert.False(page.HasStatus);
    }

    [Fact]
    public void DeleteCommand_Confirmed_DeletesOnlySelectedProtectorAndReports()
    {
        _repository.SetEntries(Entry(1), Entry(2), Entry(3));
        _dialogs.OnConfirmDelete = _ => true;
        var page = CreateLoaded();
        page.SelectedItem = page.Items[1];

        page.DeleteCommand.Execute(null);

        Assert.Equal(2, Assert.Single(_repository.Deleted));
        Assert.Equal([1, 3], page.Items.Select(i => i.Number));
        Assert.Null(page.SelectedItem);
        Assert.Equal("2 total · 2 active", page.Summary);
        Assert.Equal("Lightning protector #2 deleted.", page.StatusMessage);
    }

    [Fact]
    public void DeleteCommand_ConfirmedWithAreas_ReportsTheDeletedAreas()
    {
        _repository.SetEntries(Entry(1), Entry(2));
        _repository.AreaCount = 3;
        _dialogs.OnConfirmDelete = _ => true;
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];

        page.DeleteCommand.Execute(null);

        Assert.Equal("Lightning protector #1 deleted. Protection areas deleted: 3.", page.StatusMessage);
    }

    [Fact]
    public void DeleteCommand_Failure_ShowsMessageAndReloads()
    {
        _repository.SetEntries(Entry(1), Entry(2));
        _dialogs.OnConfirmDelete = _ =>
        {
            // The protector was removed in the drawing while the window was open
            _repository.SetEntries(Entry(1));
            return true;
        };
        _repository.DeleteResult = OperationResult<int>.Fail("Lightning protector #2 not found.");
        var page = CreateLoaded();
        page.SelectedItem = page.Items[1];

        page.DeleteCommand.Execute(null);

        Assert.Equal([1], page.Items.Select(i => i.Number));
        Assert.Equal("Lightning protector #2 not found.", page.StatusMessage);
    }

    [Fact]
    public void DeleteCommand_ConfirmedButReloadFails_ShowsLoadError()
    {
        _repository.SetEntries(Entry(1));
        _dialogs.OnConfirmDelete = _ => true;
        _repository.DeleteResult = OperationResult<int>.Ok(1);
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];
        _repository.GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Fail("Read failed.");

        page.DeleteCommand.Execute(null);

        Assert.Empty(page.Items);
        Assert.Equal("Read failed.", page.StatusMessage);
    }

    // -------------------------------------------------------------------------
    // Toggle active
    // -------------------------------------------------------------------------

    [Fact]
    public void ToggleActiveCommand_CannotExecuteWithoutSelection()
    {
        _repository.SetEntries(Entry(1));
        var page = CreateLoaded();

        Assert.False(page.ToggleActiveCommand.CanExecute(null));

        page.SelectedItem = page.Items[0];

        Assert.True(page.ToggleActiveCommand.CanExecute(null));
    }

    [Fact]
    public void ToggleActiveCommand_ActiveProtector_DeactivatesKeepsSelectionAndReports()
    {
        _repository.SetEntries(Entry(1), Entry(2));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[1];

        page.ToggleActiveCommand.Execute(null);

        Assert.Equal(2, Assert.Single(_repository.Toggled));
        Assert.Equal(2, page.SelectedItem?.Number);
        Assert.False(page.SelectedItem!.IsActive);
        Assert.False(page.IsSelectedActive);
        Assert.True(page.Items[0].IsActive);
        Assert.Equal("2 total · 1 active", page.Summary);
        Assert.Equal("Lightning protector #2 is now inactive.", page.StatusMessage);
    }

    [Fact]
    public void ToggleActiveCommand_InactiveProtector_Activates()
    {
        _repository.SetEntries(Entry(1, isActive: false));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];

        page.ToggleActiveCommand.Execute(null);

        Assert.True(page.IsSelectedActive);
        Assert.Equal("Lightning protector #1 is now active.", page.StatusMessage);
    }

    [Fact]
    public void ToggleActiveCommand_DoesNotOpenAnyDialog()
    {
        _repository.SetEntries(Entry(1));
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];

        page.ToggleActiveCommand.Execute(null);

        Assert.Empty(_dialogs.Dialogs);
        Assert.Empty(_dialogs.DeleteConfirmations);
    }

    [Fact]
    public void ToggleActiveCommand_Failure_ShowsMessageAndKeepsStoredStatus()
    {
        _repository.SetEntries(Entry(1));
        _repository.ToggleActiveResult = OperationResult<bool>.Fail("The active status of protector #1 ('maybe') cannot be interpreted.");
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];

        page.ToggleActiveCommand.Execute(null);

        Assert.True(page.IsSelectedActive);
        Assert.Equal("The active status of protector #1 ('maybe') cannot be interpreted.", page.StatusMessage);
    }

    [Fact]
    public void ToggleActiveCommand_ToggledButReloadFails_ShowsLoadError()
    {
        _repository.SetEntries(Entry(1));
        _repository.ToggleActiveResult = OperationResult<bool>.Ok(false);
        var page = CreateLoaded();
        page.SelectedItem = page.Items[0];
        _repository.GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Fail("Read failed.");

        page.ToggleActiveCommand.Execute(null);

        Assert.Empty(page.Items);
        Assert.Equal("Read failed.", page.StatusMessage);
    }
}

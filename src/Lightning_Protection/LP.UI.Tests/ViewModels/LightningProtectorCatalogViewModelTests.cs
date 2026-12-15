using LP.Core.Models.Base;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.Tests.ViewModels;

public class LightningProtectorCatalogViewModelTests
{
    private const string DatabasePath = @"C:\data\rods_catalog.sqlite";

    private readonly FakeLightningProtectorRecordRepository _records = new();
    private readonly FakeLightningProtectorRepository _protectors = new();

    private LightningProtectorCatalogViewModel Create() => new(_records, _protectors, DatabasePath);

    // -------------------------------------------------------------------------
    // Loading
    // -------------------------------------------------------------------------

    [Fact]
    public void Constructor_ListsTheRecordsAndSelectsTheFirst()
    {
        _records.Add("Rod 20", heightM: 20);
        _records.Add("Mast 35", "Air mast", 35);

        var catalog = Create();

        Assert.Equal(["Rod 20", "Mast 35"], catalog.Records.Select(r => r.Name));
        Assert.Equal("Rod 20", catalog.SelectedRecord?.Name);
        Assert.True(catalog.HasRecords);
        Assert.False(catalog.IsEmpty);
        Assert.Equal("Source: rods_catalog.sqlite · records: 2", catalog.SourceText);
    }

    [Fact]
    public void Constructor_NoRecords_IsEmptyAndCannotInsert()
    {
        var catalog = Create();

        Assert.True(catalog.IsEmpty);
        Assert.False(catalog.HasRecords);
        Assert.False(catalog.HasNoMatches);
        Assert.False(catalog.InsertCommand.CanExecute(null));
    }

    [Fact]
    public void Constructor_LoadFails_ShowsTheErrorInsteadOfTheEmptyHint()
    {
        _records.Failure = "The file cannot be read.";

        var catalog = Create();

        Assert.True(catalog.HasLoadError);
        Assert.Equal("The file cannot be read.", catalog.LoadError);
        Assert.False(catalog.IsEmpty);
    }

    // -------------------------------------------------------------------------
    // Filter
    // -------------------------------------------------------------------------

    [Fact]
    public void SearchText_KeepsTheRecordsWhoseNameContainsIt()
    {
        _records.Add("Rod 20");
        _records.Add("Mast 35", "Air mast");

        var catalog = Create();
        catalog.SearchText = "mast";

        Assert.Equal(["Mast 35"], catalog.Records.Select(r => r.Name));
        Assert.Equal("Mast 35", catalog.SelectedRecord?.Name);
    }

    [Fact]
    public void SelectedTypeFilter_KeepsTheRecordsOfThatType()
    {
        _records.Add("Rod 20");
        _records.Add("Mast 35", "Air mast");

        var catalog = Create();
        catalog.SelectedTypeFilter = "Air mast";

        Assert.Equal(["Mast 35"], catalog.Records.Select(r => r.Name));
    }

    [Fact]
    public void TypeFilters_StartWithAllTypesAndAddUnknownStoredTypes()
    {
        _records.Add("Custom", "Tower");

        var catalog = Create();

        Assert.Equal("All types", catalog.TypeFilters[0]);
        Assert.Contains("Air rod", catalog.TypeFilters);
        Assert.Contains("Tower", catalog.TypeFilters);
    }

    [Fact]
    public void Filter_NoMatches_IsNotTheEmptyCatalog()
    {
        _records.Add("Rod 20");

        var catalog = Create();
        catalog.SearchText = "zzz";

        Assert.True(catalog.HasNoMatches);
        Assert.False(catalog.IsEmpty);
        Assert.Null(catalog.SelectedRecord);
        Assert.False(catalog.InsertCommand.CanExecute(null));
    }

    // -------------------------------------------------------------------------
    // Selection and insertion
    // -------------------------------------------------------------------------

    [Fact]
    public void SelectedRecord_ShowsItsValues()
    {
        _records.Add("Rod 20");
        var mast = _records.Add("Mast 35", "Air mast", 35.5, "Lattice, with guys");

        var catalog = Create();
        catalog.SelectedRecord = catalog.Records.Single(r => r.Id == mast.Id);

        Assert.Equal("Mast 35", catalog.Title);
        Assert.Equal("35.50", catalog.HeightText);
        Assert.Equal("Air mast", catalog.TypeText);
        Assert.Equal("Lattice, with guys", catalog.Description);
    }

    [Fact]
    public void NoSelection_ShowsEmptyValues()
    {
        _records.Add("Rod 20", description: "Roof");

        var catalog = Create();
        catalog.SearchText = "zzz";

        Assert.Equal("", catalog.Title);
        Assert.Equal("", catalog.HeightText);
        Assert.Equal("", catalog.TypeText);
        Assert.Equal("", catalog.Description);
    }

    [Fact]
    public void InsertCommand_RequestsToClose()
    {
        _records.Add("Rod 20");
        var catalog = Create();
        bool? closed = null;
        catalog.CloseRequested += (_, result) => closed = result;

        catalog.InsertCommand.Execute(null);

        Assert.True(closed);
        Assert.Empty(_protectors.CatalogInserted);
    }

    [Fact]
    public void Insert_PlacesTheSelectedRecordWithItsNameAsTheTitleAndKeepsTheNumbers()
    {
        var record = _records.Add("Rod 20", heightM: 20, description: "Roof");
        var catalog = Create();

        catalog.Insert();

        var dto = Assert.Single(_protectors.CatalogInserted);
        Assert.Equal(record.Id.ToString(), dto.DbIdentifier);
        Assert.Equal("Rod 20", dto.Title);
        Assert.Equal("Air rod", dto.Type);
        Assert.Equal(20, dto.HeightM);
        Assert.Equal("Roof", dto.Description);
        Assert.Equal([1, 2], catalog.Inserted);
        Assert.Equal("", catalog.ErrorMessage);
    }

    [Fact]
    public void Insert_Fails_KeepsTheError()
    {
        _records.Add("Rod 20");
        _protectors.InsertRepeatedlyResult = OperationResult<IReadOnlyList<int>>.Fail("No drawing is open.");
        var catalog = Create();

        catalog.Insert();

        Assert.Empty(catalog.Inserted);
        Assert.Equal("No drawing is open.", catalog.ErrorMessage);
    }
}

using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.Settings;

namespace LP.UI.Tests.ViewModels;

public class LightningProtectorRecordsViewModelTests
{
    private const string DatabasePath = @"D:\Projects\LP\rods_catalog.sqlite";

    private readonly FakeLightningProtectorRecordRepository _repository = new();

    private LightningProtectorRecordsViewModel Create() => new(_repository, DatabasePath);

    private static void Fill(LightningProtectorRecordsViewModel records, string name, string height = "25", string description = "")
    {
        records.Name = name;
        records.HeightText = height;
        records.Description = description;
    }

    [Fact]
    public void Constructor_ListsTheRecordsAsANewRecordForm()
    {
        _repository.Add("Rod 1", "Air mast", 42.5, "On the roof");
        _repository.Add("Rod 2");

        var records = Create();

        Assert.Equal(["Rod 1", "Rod 2"], records.Records.Select(r => r.Name));
        Assert.Equal("Air mast", records.Records[0].TypeText);
        Assert.Equal("42.50", records.Records[0].HeightText);
        Assert.Equal($@"{DatabasePath} · records: 2", records.HeaderText);
        Assert.Null(records.SelectedRecord);
        Assert.Equal("New record", records.FormTitle);
        Assert.Equal("", records.Name);
        Assert.Equal("Air rod", records.SelectedType.Name);
        Assert.False(records.UpdateCommand.CanExecute(null));
        Assert.False(records.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void Constructor_ReadFails_ShowsTheError()
    {
        _repository.Failure = "The lightning protectors cannot be read: disk error";

        var records = Create();

        Assert.Empty(records.Records);
        Assert.True(records.IsStatusError);
        Assert.Equal("The lightning protectors cannot be read: disk error", records.StatusMessage);
    }

    [Fact]
    public void SelectingARecord_FillsTheFormAndClearingSelectionEmptiesIt()
    {
        _repository.Add("Rod 1", "Air mast", 42.5, "On the roof");
        var records = Create();

        records.SelectedRecord = records.Records[0];

        Assert.Equal("Selected record: Rod 1", records.FormTitle);
        Assert.Equal("Rod 1", records.Name);
        Assert.Equal("Air mast", records.SelectedType.Name);
        Assert.Equal("42.50", records.HeightText);
        Assert.Equal("On the roof", records.Description);
        Assert.True(records.UpdateCommand.CanExecute(null));
        Assert.True(records.DeleteCommand.CanExecute(null));

        records.ClearSelectionCommand.Execute(null);

        Assert.Null(records.SelectedRecord);
        Assert.Equal("", records.Name);
        Assert.Equal("", records.HeightText);
        Assert.Equal("Air rod", records.SelectedType.Name);
    }

    [Fact]
    public void SelectingARecordOfUnknownType_AddsTheTypeToTheList()
    {
        _repository.Add("Rod 1", "Tower");
        var records = Create();

        records.SelectedRecord = records.Records[0];

        Assert.Equal("Tower", records.SelectedType.Name);
        Assert.Equal("Tower", records.Types[0].Name);

        records.SelectedRecord = null;

        Assert.DoesNotContain(records.Types, t => t.Name == "Tower");
    }

    [Fact]
    public void Add_ValidValues_StoresTheRecordSelectsItAndReports()
    {
        var records = Create();
        Fill(records, " Mast 30 ", "30,5", "New mast");
        records.SelectedType = records.Types[1];

        records.AddCommand.Execute(null);

        var stored = Assert.Single(_repository.Records);
        Assert.Equal("Mast 30", stored.Title);
        Assert.Equal(records.Types[1].Name, stored.Type);
        Assert.Equal(30.5, stored.HeightM);
        Assert.Equal("New mast", stored.Description);
        Assert.Equal("Mast 30", records.SelectedRecord?.Name);
        Assert.Equal($@"{DatabasePath} · records: 1", records.HeaderText);
        Assert.False(records.IsStatusError);
        Assert.Equal("✓ Record “Mast 30” added to the database.", records.StatusMessage);
    }

    [Theory]
    [InlineData("", "25", "Name", "Enter the name.")]
    [InlineData("Rod 1", "", "HeightText", "Enter the height.")]
    [InlineData("Rod 1", "-5", "HeightText", "The height must be greater than 0 m.")]
    [InlineData("Rod 1", "151", "HeightText", "The height must not exceed 150 m.")]
    public void Add_InvalidValues_MarksTheFieldWithoutStoring(string name, string height, string field, string error)
    {
        var records = Create();
        Fill(records, name, height);

        records.AddCommand.Execute(null);

        Assert.Empty(_repository.Records);
        Assert.Equal(error, records.GetError(field));
        Assert.Equal(name, records.Name);
        Assert.Equal(height, records.HeightText);
    }

    [Fact]
    public void Add_NameOfAnotherRecord_IsStored()
    {
        _repository.Add("Rod 1");
        var records = Create();
        Fill(records, "Rod 1");

        records.AddCommand.Execute(null);

        Assert.False(records.HasErrors);
        Assert.Equal(2, _repository.Records.Count(r => r.Title == "Rod 1"));
        Assert.Equal(2, records.Records.Count);
    }

    [Fact]
    public void Add_ErrorsFollowTheInputAfterTheFirstAttempt()
    {
        var records = Create();
        records.AddCommand.Execute(null);
        Assert.True(records.HasErrors);

        Fill(records, "Rod 1", "25");

        Assert.False(records.HasErrors);
    }

    [Fact]
    public void Add_RepositoryFails_KeepsTheInputAndShowsWhy()
    {
        var records = Create();
        _repository.Failure = "The lightning protectors cannot be created: database is locked";
        Fill(records, "Rod 1", "25", "Kept");

        records.AddCommand.Execute(null);

        Assert.True(records.IsStatusError);
        Assert.Equal("The lightning protectors cannot be created: database is locked", records.StatusMessage);
        Assert.Equal("Rod 1", records.Name);
        Assert.Equal("25", records.HeightText);
        Assert.Equal("Kept", records.Description);
    }

    [Fact]
    public void Update_SelectedRecord_SavesTheValuesAndKeepsItSelected()
    {
        var record = _repository.Add("Rod 1", heightM: 20);
        var records = Create();
        records.SelectedRecord = records.Records[0];

        Fill(records, "rod 1", "35");
        records.UpdateCommand.Execute(null);

        var stored = Assert.Single(_repository.Records);
        Assert.Equal(record.Id, stored.Id);
        Assert.Equal("rod 1", stored.Title);
        Assert.Equal(35, stored.HeightM);
        Assert.Equal(record.Id, records.SelectedRecord?.Id);
        Assert.Equal("35.00", records.Records[0].HeightText);
        Assert.Equal("✓ Changes of “rod 1” saved to the database.", records.StatusMessage);
    }

    [Fact]
    public void Update_NameOfAnotherRecord_IsSaved()
    {
        _repository.Add("Rod 1");
        _repository.Add("Rod 2");
        var records = Create();
        records.SelectedRecord = records.Records[1];

        records.Name = "Rod 1";
        records.UpdateCommand.Execute(null);

        Assert.False(records.HasErrors);
        Assert.Equal("Rod 1", _repository.Records[1].Title);
    }

    [Fact]
    public void Hint_FollowsTheSelectionAndGivesWayToTheStatus()
    {
        _repository.Add("Rod 1");
        var records = Create();

        Assert.True(records.ShowsHint);
        Assert.Equal("Select a row to change or delete it", records.HintText);

        records.SelectedRecord = records.Records[0];
        Assert.Equal("Change the values and press Update, or Delete to remove the record", records.HintText);

        records.UpdateCommand.Execute(null);
        Assert.False(records.ShowsHint);

        records.SelectedRecord = null;
        Assert.True(records.ShowsHint);
    }

    [Fact]
    public void Delete_RemovesTheRecordAtOnceAndClearsTheForm()
    {
        var record = _repository.Add("Rod 1");
        _repository.Add("Rod 2");
        var records = Create();
        records.SelectedRecord = records.Records[0];

        records.DeleteCommand.Execute(null);

        Assert.Equal([record.Id], _repository.Deleted);
        Assert.Equal(["Rod 2"], records.Records.Select(r => r.Name));
        Assert.Null(records.SelectedRecord);
        Assert.Equal("", records.Name);
        Assert.Equal("✓ Record “Rod 1” deleted from the database.", records.StatusMessage);
    }

    [Fact]
    public void Delete_RepositoryFails_KeepsTheRecordAndShowsWhy()
    {
        _repository.Add("Rod 1");
        var records = Create();
        records.SelectedRecord = records.Records[0];
        _repository.Failure = "The lightning protectors cannot be deleted: database is locked";

        records.DeleteCommand.Execute(null);

        Assert.True(records.IsStatusError);
        Assert.NotNull(records.SelectedRecord);
        Assert.Single(records.Records);
    }
}

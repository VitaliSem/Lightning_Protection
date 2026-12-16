using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.Tests.ViewModels;

public class LightningProtectorDialogViewModelTests
{
    private readonly FakeLightningProtectorRepository _repository = new();
    private readonly List<bool> _closeResults = [];

    private LightningProtectorDialogViewModel Create(int nextNumber = 1, int coordinateDecimals = 3)
    {
        var dialog = new LightningProtectorDialogViewModel(_repository, nextNumber, coordinateDecimals);
        dialog.CloseRequested += (_, result) => _closeResults.Add(result);
        return dialog;
    }

    private LightningProtectorDialogViewModel CreateValid()
    {
        var dialog = Create();
        dialog.HeightText = "25";
        dialog.XText = "100";
        dialog.YText = "200";
        return dialog;
    }

    // -------------------------------------------------------------------------
    // Defaults
    // -------------------------------------------------------------------------

    [Fact]
    public void Types_AreNoneThenTheFiveTypesWithDescriptions()
    {
        var dialog = Create();

        Assert.Equal(["None", "Air rod", "Air mast", "Isolated terminal", "Combined mast", "Suspension point"],
            dialog.Types.Select(t => t.Name));
        Assert.Same(LightningProtectorDialogViewModel.NoType, dialog.Types[0]);
        Assert.Equal(LightningProtectorTypeOption.All.Select(t => t.Name), dialog.Types.Skip(1).Select(t => t.Name));
        Assert.Equal(LightningProtectorTypeOption.All.Select(t => t.Name), dialog.Types.Skip(1).Select(t => t.DisplayName));
        Assert.Equal(
            "A vertical spike-type element mounted directly onto a roof, facade, pipe stand, tripod, or substation gantry.",
            dialog.Types[1].Description);
        Assert.Equal(
            "A free-standing supporting structure (tubular or lattice) installed on its own foundation or base.",
            dialog.Types[2].Description);
        Assert.Equal(
            "A rod or mast fitted with an insulating spacer to maintain the required separation distance from conductive parts of the structure.",
            dialog.Types[3].Description);
        Assert.Equal(
            "A dual-purpose structure (such as a floodlight mast, lighting pole, or tower) equipped with an air-termination rod at the top.",
            dialog.Types[4].Description);
        Assert.Equal(
            "An attachment node used to anchor a catenary air-termination wire to a mast, pole, or building structure.",
            dialog.Types[5].Description);
    }

    [Fact]
    public void Defaults_NoTypeActiveNoTemplateNoErrors()
    {
        var dialog = Create(7);

        Assert.Same(LightningProtectorDialogViewModel.NoType, dialog.SelectedType);
        Assert.True(dialog.IsActive);
        Assert.False(dialog.SaveAsTemplate);
        Assert.False(dialog.CanSaveAsTemplate);
        Assert.Equal("Number #7 is assigned automatically.", dialog.NumberHintText);
        Assert.Equal("", dialog.GetError(nameof(dialog.HeightText)));
        Assert.False(dialog.HasErrors);
        Assert.False(dialog.HasErrorMessage);
    }

    [Fact]
    public void SelectedType_IgnoresNull()
    {
        var dialog = Create();
        dialog.SelectedType = dialog.Types[3];

        dialog.SelectedType = null!;

        Assert.Same(dialog.Types[3], dialog.SelectedType);
    }

    // -------------------------------------------------------------------------
    // Validation
    // -------------------------------------------------------------------------

    [Fact]
    public void Add_EmptyForm_ShowsRequiredErrorsAndDoesNotInsert()
    {
        var dialog = Create();

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("Enter the height.", dialog.GetError(nameof(dialog.HeightText)));
        Assert.Equal("Enter X and Y or pick the position on the drawing.", dialog.ErrorMessage);
        Assert.Empty(_repository.Inserted);
        Assert.Empty(_closeResults);
        Assert.Null(dialog.Saved);
    }

    [Theory]
    [InlineData("abc", "The height must be a number.")]
    [InlineData("0", "The height must be greater than 0 m.")]
    [InlineData("-5", "The height must be greater than 0 m.")]
    [InlineData("600.5", "The height must not exceed 600 m.")]
    public void Add_InvalidHeight_ShowsErrorAndDoesNotInsert(string height, string expected)
    {
        var dialog = CreateValid();
        dialog.HeightText = height;

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal(expected, dialog.GetError(nameof(dialog.HeightText)));
        Assert.Empty(_repository.Inserted);
    }

    [Fact]
    public void Add_InvalidBaseHeight_ShowsErrorAndDoesNotInsert()
    {
        var dialog = CreateValid();
        dialog.BaseHeightText = "1..5";

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("The base height must be a number.", dialog.GetError(nameof(dialog.BaseHeightText)));
        Assert.Empty(_repository.Inserted);
    }

    [Fact]
    public void Add_InvalidCoordinate_ShowsErrorAndDoesNotInsert()
    {
        var dialog = CreateValid();
        dialog.YText = "north";

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("X and Y must be numbers.", dialog.ErrorMessage);
        Assert.Empty(_repository.Inserted);
    }

    [Fact]
    public void Add_MissingCoordinate_MarksBothBoxesAndShowsMessageAtTheBottom()
    {
        var dialog = CreateValid();
        dialog.XText = "";

        dialog.ConfirmCommand.Execute(null);

        const string expected = "Enter X and Y or pick the position on the drawing.";
        Assert.Equal(expected, dialog.GetError(nameof(dialog.XText)));
        Assert.Equal(expected, dialog.GetError(nameof(dialog.YText)));
        Assert.Equal(expected, dialog.ErrorMessage);
        Assert.True(dialog.HasErrorMessage);
    }

    [Fact]
    public void FieldErrors_AreReportedPerProperty()
    {
        var dialog = Create();
        var changed = new List<string?>();
        dialog.ErrorsChanged += (_, e) => changed.Add(e.PropertyName);

        dialog.ConfirmCommand.Execute(null);

        Assert.True(dialog.HasErrors);
        Assert.Equal(["Enter the height."], dialog.GetErrors(nameof(dialog.HeightText)).Cast<string>());
        Assert.Empty(dialog.GetErrors(nameof(dialog.BaseHeightText)).Cast<string>());
        Assert.Contains(nameof(dialog.HeightText), changed);
        Assert.DoesNotContain(nameof(dialog.BaseHeightText), changed);
    }

    [Fact]
    public void CoordinatesFixed_ClearsBottomMessage()
    {
        var dialog = CreateValid();
        dialog.XText = "";
        dialog.ConfirmCommand.Execute(null);

        dialog.XText = "100";

        Assert.Equal("", dialog.GetError(nameof(dialog.XText)));
        Assert.Equal("", dialog.GetError(nameof(dialog.YText)));
        Assert.False(dialog.HasErrorMessage);
        Assert.False(dialog.HasErrors);
    }

    [Fact]
    public void PickFailure_WithCoordinateError_ShowsBothMessages()
    {
        _repository.PickResult = OperationResult<Point3D>.Fail("No position was picked on the drawing.");
        var dialog = Create();
        dialog.HeightText = "25";
        dialog.ConfirmCommand.Execute(null);

        dialog.PickPosition();

        Assert.Equal("Enter X and Y or pick the position on the drawing.\nNo position was picked on the drawing.",
            dialog.ErrorMessage);
    }

    [Fact]
    public void Add_TooLongName_ShowsErrorAndDoesNotInsert()
    {
        var dialog = CreateValid();
        dialog.Name = new string('N', 101);

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("Name must not exceed 100 characters (entered 101).", dialog.GetError(nameof(dialog.Name)));
        Assert.Empty(_repository.Inserted);
    }

    [Fact]
    public void Errors_AreNotShownBeforeTheFirstConfirmation()
    {
        var dialog = Create();

        dialog.HeightText = "abc";

        Assert.Equal("", dialog.GetError(nameof(dialog.HeightText)));
    }

    [Fact]
    public void Errors_FollowChangesAfterTheFirstConfirmation()
    {
        var dialog = Create();
        dialog.ConfirmCommand.Execute(null);

        dialog.HeightText = "12";

        Assert.Equal("", dialog.GetError(nameof(dialog.HeightText)));
        Assert.NotEqual("", dialog.ErrorMessage);
    }

    [Theory]
    [InlineData("12.5", 12.5)]
    [InlineData("12,5", 12.5)]
    [InlineData(" 7 ", 7)]
    [InlineData("-3.25", -3.25)]
    public void TryParseNumber_AcceptsDotOrCommaSeparator(string text, double expected)
    {
        Assert.True(LightningProtectorDialogViewModel.TryParseNumber(text, out double value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1e400")]
    [InlineData("NaN")]
    [InlineData("12 m")]
    public void TryParseNumber_RejectsNonFiniteOrText(string text)
    {
        Assert.False(LightningProtectorDialogViewModel.TryParseNumber(text, out _));
    }

    // -------------------------------------------------------------------------
    // Insertion
    // -------------------------------------------------------------------------

    [Fact]
    public void Add_Valid_InsertsEnteredValuesAndCloses()
    {
        var dialog = CreateValid();
        dialog.Name = "MP-7";
        dialog.Title = "Mast MM-30";
        dialog.SelectedType = dialog.Types[2];
        dialog.HeightText = "30,5";
        dialog.BaseHeightText = "-1.2";
        dialog.Description = "East facade";

        dialog.ConfirmCommand.Execute(null);

        LightningProtectorInsertDto dto = Assert.Single(_repository.Inserted);
        Assert.Equal("MP-7", dto.Name);
        Assert.Equal("Mast MM-30", dto.Title);
        Assert.Equal("Air mast", dto.Type);
        Assert.Equal(30.5, dto.HeightM);
        Assert.Equal(-1.2, dto.BaseHeightM);
        Assert.Equal("East facade", dto.Description);
        Assert.Equal(100, dto.Position.X);
        Assert.Equal(200, dto.Position.Y);
        Assert.Equal([true], _closeResults);
        Assert.Equal(1, dialog.Saved?.Number);
    }

    [Fact]
    public void Add_NoType_InsertsWithEmptyType()
    {
        var dialog = CreateValid();

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("", Assert.Single(_repository.Inserted).Type);
        Assert.Equal([true], _closeResults);
    }

    [Fact]
    public void Add_TypeChangedBackToNone_InsertsWithEmptyType()
    {
        var dialog = CreateValid();
        dialog.SelectedType = dialog.Types[1];
        dialog.SelectedType = LightningProtectorDialogViewModel.NoType;

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("", Assert.Single(_repository.Inserted).Type);
    }

    [Fact]
    public void Add_EmptyBaseHeight_InsertsWithoutBaseHeight()
    {
        var dialog = CreateValid();

        dialog.ConfirmCommand.Execute(null);

        Assert.Null(Assert.Single(_repository.Inserted).BaseHeightM);
    }

    [Fact]
    public void Add_InsertFails_ShowsMessageAndStaysOpen()
    {
        _repository.InsertResult = OperationResult<LightningProtectorBlockData>.Fail("No drawing is open.");
        var dialog = CreateValid();

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("No drawing is open.", dialog.ErrorMessage);
        Assert.True(dialog.HasErrorMessage);
        Assert.Empty(_closeResults);
        Assert.Null(dialog.Saved);
    }

    [Fact]
    public void Add_SucceedsAfterFailedAttempt_ClearsMessage()
    {
        _repository.InsertResult = OperationResult<LightningProtectorBlockData>.Fail("No drawing is open.");
        var dialog = CreateValid();
        dialog.ConfirmCommand.Execute(null);

        _repository.InsertResult = null;
        dialog.ConfirmCommand.Execute(null);

        Assert.False(dialog.HasErrorMessage);
        Assert.Equal([true], _closeResults);
    }

    // -------------------------------------------------------------------------
    // Picking the position
    // -------------------------------------------------------------------------

    [Fact]
    public void PickCommand_RequestsPickAndClosesWithoutInserting()
    {
        var dialog = CreateValid();

        dialog.PickCommand.Execute(null);

        Assert.True(dialog.IsPickRequested);
        Assert.Equal([false], _closeResults);
        Assert.Empty(_repository.Inserted);
        Assert.Equal(0, _repository.PickCount);
    }

    [Fact]
    public void PickPosition_Success_FillsCoordinates()
    {
        _repository.PickResult = OperationResult<Point3D>.Ok(new Point3D(1234.56789, -20.5, 3));
        var dialog = Create();
        dialog.PickCommand.Execute(null);

        dialog.PickPosition();

        Assert.False(dialog.IsPickRequested);
        Assert.Equal("1234.568", dialog.XText);
        Assert.Equal("-20.500", dialog.YText);
        Assert.False(dialog.HasErrorMessage);
    }

    [Fact]
    public void PickPosition_ShowsTheCoordinatesWithTheDrawingPrecision()
    {
        _repository.PickResult = OperationResult<Point3D>.Ok(new Point3D(1234.56789, -20.4, 3));
        var dialog = Create(coordinateDecimals: 0);

        dialog.PickPosition();

        Assert.Equal("1235", dialog.XText);
        Assert.Equal("-20", dialog.YText);
    }

    [Fact]
    public void Add_PickedAndNotEdited_InsertsThePickedPointUnrounded()
    {
        _repository.PickResult = OperationResult<Point3D>.Ok(new Point3D(1234.56789, -20.4, 3));
        var dialog = Create(coordinateDecimals: 0);
        dialog.HeightText = "25";
        dialog.PickPosition();

        dialog.ConfirmCommand.Execute(null);

        LightningProtectorInsertDto dto = Assert.Single(_repository.Inserted);
        Assert.Equal(1234.56789, dto.Position.X);
        Assert.Equal(-20.4, dto.Position.Y);
    }

    [Fact]
    public void Add_PickedThenEdited_InsertsTheEnteredCoordinates()
    {
        _repository.PickResult = OperationResult<Point3D>.Ok(new Point3D(1234.56789, -20.4, 3));
        var dialog = Create(coordinateDecimals: 0);
        dialog.HeightText = "25";
        dialog.PickPosition();
        dialog.XText = "1300";

        dialog.ConfirmCommand.Execute(null);

        LightningProtectorInsertDto dto = Assert.Single(_repository.Inserted);
        Assert.Equal(1300, dto.Position.X);
        Assert.Equal(-20, dto.Position.Y);
    }

    [Fact]
    public void PickPosition_Failure_KeepsCoordinatesAndShowsMessage()
    {
        _repository.PickResult = OperationResult<Point3D>.Fail("No position was picked on the drawing.");
        var dialog = CreateValid();

        dialog.PickPosition();

        Assert.Equal("100", dialog.XText);
        Assert.Equal("200", dialog.YText);
        Assert.Equal("No position was picked on the drawing.", dialog.ErrorMessage);
    }

    // -------------------------------------------------------------------------
    // Save as a template
    // -------------------------------------------------------------------------

    private readonly FakeLightningProtectorRecordRepository _records = new();

    private LightningProtectorDialogViewModel CreateWithDatabase()
    {
        var dialog = new LightningProtectorDialogViewModel(_repository, 1, 3, _records);
        dialog.CloseRequested += (_, result) => _closeResults.Add(result);
        dialog.HeightText = "25";
        dialog.XText = "100";
        dialog.YText = "200";
        return dialog;
    }

    [Fact]
    public void SaveAsTemplate_WithoutDatabase_CannotBeChecked()
    {
        var dialog = Create();
        dialog.SelectedType = dialog.Types[1];

        dialog.SaveAsTemplate = true;

        Assert.False(dialog.CanSaveAsTemplate);
        Assert.False(dialog.SaveAsTemplate);
        Assert.Equal("Connect the database file in the settings", dialog.SaveAsTemplateToolTip);
    }

    [Fact]
    public void SaveAsTemplate_NoType_CannotBeChecked()
    {
        var dialog = CreateWithDatabase();

        dialog.SaveAsTemplate = true;

        Assert.False(dialog.CanSaveAsTemplate);
        Assert.False(dialog.SaveAsTemplate);
        Assert.Equal("Choose a type to save to the database", dialog.SaveAsTemplateToolTip);
    }

    [Fact]
    public void SaveAsTemplate_TypeChosen_CanBeChecked()
    {
        var dialog = CreateWithDatabase();
        dialog.SelectedType = dialog.Types[2];

        dialog.SaveAsTemplate = true;

        Assert.True(dialog.CanSaveAsTemplate);
        Assert.True(dialog.SaveAsTemplate);
        Assert.True(dialog.IsTitleRequired);
    }

    [Fact]
    public void IsTitleRequired_FollowsTheTemplateCheckbox()
    {
        var dialog = CreateWithDatabase();
        dialog.SelectedType = dialog.Types[2];
        var changed = new List<string?>();
        dialog.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Assert.False(dialog.IsTitleRequired);

        dialog.SaveAsTemplate = true;
        Assert.True(dialog.IsTitleRequired);

        dialog.SelectedType = LightningProtectorDialogViewModel.NoType;
        Assert.False(dialog.IsTitleRequired);
        Assert.Equal(2, changed.Count(p => p == nameof(dialog.IsTitleRequired)));
    }

    [Fact]
    public void SaveAsTemplate_TypeChangedBackToNone_IsUnchecked()
    {
        var dialog = CreateWithDatabase();
        dialog.SelectedType = dialog.Types[2];
        dialog.SaveAsTemplate = true;

        dialog.SelectedType = LightningProtectorDialogViewModel.NoType;

        Assert.False(dialog.SaveAsTemplate);
        Assert.False(dialog.CanSaveAsTemplate);
    }

    [Fact]
    public void SaveAsTemplate_Checked_InsertsAndCreatesRecordWithTitleTypeHeightAndDescription()
    {
        var dialog = CreateWithDatabase();
        dialog.Name = "MP-1";
        dialog.Title = "Mast MM-30";
        dialog.SelectedType = dialog.Types[2];
        dialog.Description = "On the roof";
        dialog.SaveAsTemplate = true;

        dialog.ConfirmCommand.Execute(null);

        Assert.Single(_repository.Inserted);
        var record = Assert.Single(_records.Records);
        Assert.Equal("Mast MM-30", record.Title);
        Assert.Equal("Air mast", record.Type);
        Assert.Equal(25, record.HeightM);
        Assert.Equal("On the roof", record.Description);
        Assert.Same(record, dialog.SavedTemplate);
        Assert.Equal("", dialog.TemplateSaveError);
        Assert.Equal([true], _closeResults);
        Assert.Equal((dialog.Saved!.Number, record.Id), Assert.Single(_repository.Linked));
        Assert.Equal("", dialog.TemplateLinkError);
    }

    [Fact]
    public void SaveAsTemplate_LinkFails_KeepsTheRecordAndReportsTheLinkError()
    {
        _repository.LinkResult = OperationResult<bool>.Fail("Drawing is read-only.");
        var dialog = CreateWithDatabase();
        dialog.Title = "Mast MM-30";
        dialog.SelectedType = dialog.Types[2];
        dialog.SaveAsTemplate = true;

        dialog.ConfirmCommand.Execute(null);

        Assert.NotNull(dialog.SavedTemplate);
        Assert.Equal("Drawing is read-only.", dialog.TemplateLinkError);
        Assert.Equal([true], _closeResults);
    }

    [Fact]
    public void SaveAsTemplate_Unchecked_InsertsWithoutRecord()
    {
        var dialog = CreateWithDatabase();
        dialog.Title = "Mast MM-30";
        dialog.SelectedType = dialog.Types[2];

        dialog.ConfirmCommand.Execute(null);

        Assert.Single(_repository.Inserted);
        Assert.Empty(_records.Records);
        Assert.Null(dialog.SavedTemplate);
    }

    [Fact]
    public void SaveAsTemplate_CheckedWithoutTitle_ShowsErrorAndInsertsNothing()
    {
        var dialog = CreateWithDatabase();
        dialog.SelectedType = dialog.Types[2];
        dialog.SaveAsTemplate = true;

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("Required to save to the database", dialog.GetError(nameof(dialog.Title)));
        Assert.Empty(_repository.Inserted);
        Assert.Empty(_records.Records);
        Assert.Empty(_closeResults);
    }

    [Fact]
    public void SaveAsTemplate_UncheckedAfterTitleError_ClearsTheError()
    {
        var dialog = CreateWithDatabase();
        dialog.SelectedType = dialog.Types[2];
        dialog.SaveAsTemplate = true;
        dialog.ConfirmCommand.Execute(null);

        dialog.SaveAsTemplate = false;

        Assert.Equal("", dialog.GetError(nameof(dialog.Title)));
    }

    [Fact]
    public void SaveAsTemplate_RecordFails_InsertsClosesAndReportsTheError()
    {
        _records.Failure = "Disk is full.";
        var dialog = CreateWithDatabase();
        dialog.Title = "Mast MM-30";
        dialog.SelectedType = dialog.Types[2];
        dialog.SaveAsTemplate = true;

        dialog.ConfirmCommand.Execute(null);

        Assert.Single(_repository.Inserted);
        Assert.NotNull(dialog.Saved);
        Assert.Null(dialog.SavedTemplate);
        Assert.Equal("Disk is full.", dialog.TemplateSaveError);
        Assert.Equal([true], _closeResults);
    }

    [Fact]
    public void SaveAsTemplate_EditMode_IsNotOffered()
    {
        var dialog = CreateEdit();

        dialog.SaveAsTemplate = true;

        Assert.False(dialog.CanSaveAsTemplate);
        Assert.False(dialog.SaveAsTemplate);
    }

    // -------------------------------------------------------------------------
    // Edit mode
    // -------------------------------------------------------------------------

    private static LightningProtectorListEntry EditedEntry(string type = "Air mast", string? layoutName = null) =>
        new(new LightningProtectorBlockData(4, "MP-4", type, 32.5, true, 1.25, "On the roof", "Mast MM-30"),
            new Point3D(1234.56789, -20.5), layoutName);

    private LightningProtectorDialogViewModel CreateEdit(LightningProtectorListEntry? entry = null, int coordinateDecimals = 3)
    {
        entry ??= EditedEntry();
        _repository.SetEntries(entry);

        var dialog = new LightningProtectorDialogViewModel(_repository, entry, coordinateDecimals);
        dialog.CloseRequested += (_, result) => _closeResults.Add(result);
        return dialog;
    }

    [Fact]
    public void Edit_FillsCurrentValues()
    {
        var dialog = CreateEdit();

        Assert.True(dialog.IsEditMode);
        Assert.False(dialog.IsAddMode);
        Assert.Equal("Edit lightning protector — #4 MP-4", dialog.WindowTitle);
        Assert.Equal("Save", dialog.ConfirmText);
        Assert.Equal("Number #4 cannot be changed.", dialog.NumberHintText);
        Assert.Equal("MP-4", dialog.Name);
        Assert.Equal("Mast MM-30", dialog.Title);
        Assert.Same(dialog.Types[2], dialog.SelectedType);
        Assert.Equal(LightningProtectorTypeOption.All[1].Name, dialog.SelectedType.Name);
        Assert.Equal("32.50", dialog.HeightText);
        Assert.Equal("1.25", dialog.BaseHeightText);
        Assert.Equal("1234.568", dialog.XText);
        Assert.Equal("-20.500", dialog.YText);
        Assert.Equal("On the roof", dialog.Description);
        Assert.True(dialog.IsActive);
        Assert.False(dialog.HasErrors);
        Assert.False(dialog.HasErrorMessage);
    }

    [Fact]
    public void Add_IsNotEditMode()
    {
        var dialog = Create();

        Assert.False(dialog.IsEditMode);
        Assert.True(dialog.IsAddMode);
        Assert.Equal("Add lightning protector", dialog.WindowTitle);
        Assert.Equal("Add", dialog.ConfirmText);
    }

    [Fact]
    public void Edit_WithoutName_TitleShowsNumber()
    {
        var entry = new LightningProtectorListEntry(new LightningProtectorBlockData(9, "", "", 20, true), new Point3D(0, 0));

        var dialog = CreateEdit(entry);

        Assert.Equal("Edit lightning protector — #9", dialog.WindowTitle);
        Assert.Same(LightningProtectorDialogViewModel.NoType, dialog.SelectedType);
        Assert.Equal("", dialog.BaseHeightText);
    }

    [Fact]
    public void Edit_TypeMatchesIgnoringCase()
    {
        var dialog = CreateEdit(EditedEntry(type: "air ROD"));

        Assert.Same(dialog.Types[1], dialog.SelectedType);
        Assert.Equal(LightningProtectorTypeOption.All[0].Name, dialog.SelectedType.Name);
        Assert.Equal(6, dialog.Types.Count);
    }

    [Fact]
    public void Edit_UnknownType_IsKeptAsOwnOption()
    {
        var dialog = CreateEdit(EditedEntry(type: "Rod"));

        Assert.Equal(["None", "Rod", "Air rod", "Air mast", "Isolated terminal", "Combined mast", "Suspension point"],
            dialog.Types.Select(t => t.Name));
        Assert.Same(dialog.Types[1], dialog.SelectedType);

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("Rod", Assert.Single(_repository.Updated).Dto.Type);
    }

    [Fact]
    public void Edit_PositionCannotBePicked()
    {
        Assert.False(CreateEdit().PickCommand.CanExecute(null));
        Assert.True(Create().PickCommand.CanExecute(null));
    }

    [Fact]
    public void Edit_PositionHint_SaysPositionIsLocked()
    {
        Assert.Contains("cannot be changed", CreateEdit().PositionHintText);
        Assert.StartsWith("World coordinates", Create().PositionHintText);
    }

    [Fact]
    public void Edit_PaperSpace_PositionHintNamesLayout()
    {
        var dialog = CreateEdit(EditedEntry(layoutName: "Layout1"));

        Assert.StartsWith("Paper-space coordinates (layout \"Layout1\").", dialog.PositionHintText);
    }

    [Fact]
    public void Edit_ActiveCanBeSwitched_ButNotOnAdd()
    {
        var edit = CreateEdit();
        var add = Create();

        edit.IsActive = false;
        add.IsActive = false;

        Assert.False(edit.IsActive);
        Assert.True(add.IsActive);
    }

    [Fact]
    public void Edit_Confirm_UpdatesProtectorByNumberWithChangedValues()
    {
        var dialog = CreateEdit();
        dialog.Name = "MP-40";
        dialog.Title = "";
        dialog.SelectedType = LightningProtectorDialogViewModel.NoType;
        dialog.HeightText = "40,5";
        dialog.BaseHeightText = "";
        dialog.Description = "Moved to the yard";
        dialog.IsActive = false;

        dialog.ConfirmCommand.Execute(null);

        var (number, dto, removeAreas) = Assert.Single(_repository.Updated);
        Assert.Equal(4, number);
        Assert.Equal("MP-40", dto.Name);
        Assert.Equal("", dto.Title);
        Assert.Equal("", dto.Type);
        Assert.Equal(40.5, dto.HeightM);
        Assert.Null(dto.BaseHeightM);
        Assert.Equal("Moved to the yard", dto.Description);
        Assert.False(dto.IsActive);
        Assert.Empty(_repository.Inserted);
        Assert.Equal([true], _closeResults);
        Assert.Equal(4, dialog.Saved?.Number);
        Assert.False(dialog.Saved?.IsActive);
        Assert.False(removeAreas);
    }

    [Fact]
    public void Edit_Confirm_Unchanged_KeepsValues()
    {
        var dialog = CreateEdit();

        dialog.ConfirmCommand.Execute(null);

        var (_, dto, removeAreas) = Assert.Single(_repository.Updated);
        Assert.Equal("MP-4", dto.Name);
        Assert.Equal("Mast MM-30", dto.Title);
        Assert.Equal("Air mast", dto.Type);
        Assert.Equal(32.5, dto.HeightM);
        Assert.Equal(1.25, dto.BaseHeightM);
        Assert.Equal("On the roof", dto.Description);
        Assert.True(dto.IsActive);
        Assert.False(removeAreas);
    }

    [Fact]
    public void RemoveProtectionAreas_IsOffByDefault_AndCanBeSwitchedOnlyOnEdit()
    {
        var edit = CreateEdit();
        var add = Create();

        Assert.False(edit.RemoveProtectionAreas);

        edit.RemoveProtectionAreas = true;
        add.RemoveProtectionAreas = true;

        Assert.True(edit.RemoveProtectionAreas);
        Assert.False(add.RemoveProtectionAreas);
    }

    [Fact]
    public void Edit_Confirm_WithRemoveProtectionAreas_AsksToRemoveThemAndKeepsTheCount()
    {
        _repository.AreaCount = 3;
        var dialog = CreateEdit();
        dialog.RemoveProtectionAreas = true;

        dialog.ConfirmCommand.Execute(null);

        Assert.True(Assert.Single(_repository.Updated).RemoveProtectionAreas);
        Assert.Equal(3, dialog.DeletedAreaCount);
        Assert.Equal([true], _closeResults);
    }

    [Fact]
    public void Edit_InvalidHeight_DoesNotUpdate()
    {
        var dialog = CreateEdit();
        dialog.HeightText = "601";

        dialog.ConfirmCommand.Execute(null);

        Assert.Empty(_repository.Updated);
        Assert.Empty(_closeResults);
        Assert.Equal("The height must not exceed 600 m.", dialog.GetError(nameof(dialog.HeightText)));
    }

    [Fact]
    public void Edit_PositionIsNotValidated()
    {
        var dialog = CreateEdit();
        dialog.XText = "";

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("", dialog.GetError(nameof(dialog.XText)));
        Assert.Single(_repository.Updated);
    }

    [Fact]
    public void Edit_Failure_KeepsDialogOpenWithMessage()
    {
        _repository.UpdateResult = OperationResult<LightningProtectorUpdateResult>.Fail("Lightning protector #4 not found.");
        var dialog = CreateEdit();

        dialog.ConfirmCommand.Execute(null);

        Assert.Empty(_closeResults);
        Assert.Null(dialog.Saved);
        Assert.Equal("Lightning protector #4 not found.", dialog.ErrorMessage);
    }

    [Fact]
    public void Edit_FailureWithoutMessage_ShowsDefaultMessage()
    {
        _repository.UpdateResult = OperationResult<LightningProtectorUpdateResult>.Fail("");
        var dialog = CreateEdit();

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal("The lightning protector was not updated.", dialog.ErrorMessage);
    }

    // -------------------------------------------------------------------------
    // Update the database record
    // -------------------------------------------------------------------------

    private LightningProtectorDialogViewModel CreateLinkedEdit(string? dbIdentifier, bool withDatabase = true)
    {
        var entry = new LightningProtectorListEntry(
            new LightningProtectorBlockData(4, "MP-4", "Air mast", 32.5, true, 1.25, "On the roof", "Mast MM-30", dbIdentifier),
            new Point3D(0, 0));
        _repository.SetEntries(entry);

        var dialog = new LightningProtectorDialogViewModel(_repository, entry, 3, withDatabase ? _records : null);
        dialog.CloseRequested += (_, result) => _closeResults.Add(result);
        return dialog;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public void UpdateRecord_NotLinked_CannotBeChecked(string? dbIdentifier)
    {
        var dialog = CreateLinkedEdit(dbIdentifier);

        dialog.UpdateRecord = true;

        Assert.False(dialog.CanUpdateRecord);
        Assert.False(dialog.UpdateRecord);
        Assert.Equal("The lightning protector was not inserted from the database catalog", dialog.UpdateRecordToolTip);
    }

    [Fact]
    public void UpdateRecord_WithoutDatabase_CannotBeChecked()
    {
        var dialog = CreateLinkedEdit(Guid.NewGuid().ToString(), withDatabase: false);

        dialog.UpdateRecord = true;

        Assert.False(dialog.UpdateRecord);
        Assert.Equal("Connect the database file in the settings", dialog.UpdateRecordToolTip);
    }

    [Fact]
    public void UpdateRecord_TypeChangedToNone_IsUncheckedAndCannotBeChecked()
    {
        var dialog = CreateLinkedEdit(Guid.NewGuid().ToString());
        dialog.UpdateRecord = true;

        dialog.SelectedType = LightningProtectorDialogViewModel.NoType;

        Assert.False(dialog.UpdateRecord);
        Assert.False(dialog.CanUpdateRecord);
        Assert.Equal("Choose a type to update the database record", dialog.UpdateRecordToolTip);
    }

    [Fact]
    public void UpdateRecord_AddMode_IsNotOffered()
    {
        var dialog = CreateWithDatabase();
        dialog.SelectedType = dialog.Types[2];

        dialog.UpdateRecord = true;

        Assert.False(dialog.CanUpdateRecord);
        Assert.False(dialog.UpdateRecord);
    }

    [Fact]
    public void UpdateRecord_Linked_CanBeCheckedAndRequiresTheTitle()
    {
        var dialog = CreateLinkedEdit(Guid.NewGuid().ToString());

        dialog.UpdateRecord = true;
        dialog.Title = " ";
        dialog.ConfirmCommand.Execute(null);

        Assert.True(dialog.UpdateRecord);
        Assert.Null(dialog.UpdateRecordToolTip);
        Assert.True(dialog.IsTitleRequired);
        Assert.Equal("Required to save to the database", dialog.GetError(nameof(dialog.Title)));
        Assert.Empty(_repository.Updated);
        Assert.Empty(_closeResults);
    }

    [Fact]
    public void UpdateRecord_Checked_UpdatesTheProtectorTheRecordAndTheOtherLinkedProtectors()
    {
        var record = _records.Add("Mast MM-30", "Air mast", 32.5, "On the roof");
        _repository.AreaCount = 1;
        _repository.UpdateFromRecordResult = OperationResult<LightningProtectorRecordSyncResult>.Ok(
            new LightningProtectorRecordSyncResult { UpdatedCount = 2, DeletedAreaCount = 3 });
        var dialog = CreateLinkedEdit(record.Id.ToString().ToUpperInvariant());
        dialog.Name = "MP-40";
        dialog.Title = "Mast MM-40";
        dialog.HeightText = "40";
        dialog.Description = "";
        dialog.RemoveProtectionAreas = true;
        dialog.UpdateRecord = true;

        dialog.ConfirmCommand.Execute(null);

        Assert.Equal(4, Assert.Single(_repository.Updated).Number);
        var updated = Assert.Single(_records.Records);
        Assert.Equal(record.Id, updated.Id);
        Assert.Equal("Mast MM-40", updated.Title);
        Assert.Equal("Air mast", updated.Type);
        Assert.Equal(40, updated.HeightM);
        Assert.Null(updated.Description);
        var (synced, exceptNumber, removeAreas) = Assert.Single(_repository.UpdatedFromRecord);
        Assert.Same(updated, synced);
        Assert.Equal(4, exceptNumber);
        Assert.True(removeAreas);
        Assert.Same(updated, dialog.UpdatedRecord);
        Assert.Equal(2, dialog.LinkedUpdatedCount);
        Assert.Equal(4, dialog.DeletedAreaCount);
        Assert.Equal("", dialog.RecordUpdateError);
        Assert.Equal([true], _closeResults);
    }

    [Fact]
    public void UpdateRecord_Unchecked_UpdatesOnlyTheProtector()
    {
        var record = _records.Add("Mast MM-30", "Air mast", 32.5, "On the roof");
        var dialog = CreateLinkedEdit(record.Id.ToString());
        dialog.Title = "Mast MM-40";

        dialog.ConfirmCommand.Execute(null);

        Assert.Single(_repository.Updated);
        Assert.Equal("Mast MM-30", Assert.Single(_records.Records).Title);
        Assert.Empty(_repository.UpdatedFromRecord);
        Assert.Null(dialog.UpdatedRecord);
    }

    [Fact]
    public void UpdateRecord_RecordFails_KeepsTheProtectorEditAndReportsTheError()
    {
        var dialog = CreateLinkedEdit(Guid.NewGuid().ToString());
        dialog.UpdateRecord = true;

        dialog.ConfirmCommand.Execute(null);

        Assert.Single(_repository.Updated);
        Assert.NotNull(dialog.Saved);
        Assert.Equal("Not found.", dialog.RecordUpdateError);
        Assert.Null(dialog.UpdatedRecord);
        Assert.Empty(_repository.UpdatedFromRecord);
        Assert.Equal([true], _closeResults);
    }

    [Fact]
    public void UpdateRecord_LinkedProtectorsFail_KeepsTheRecordAndReportsTheError()
    {
        var record = _records.Add("Mast MM-30", "Air mast", 32.5, "On the roof");
        _repository.UpdateFromRecordResult = OperationResult<LightningProtectorRecordSyncResult>.Fail("Layer LP_ZONES is locked.");
        var dialog = CreateLinkedEdit(record.Id.ToString());
        dialog.UpdateRecord = true;

        dialog.ConfirmCommand.Execute(null);

        Assert.NotNull(dialog.UpdatedRecord);
        Assert.Equal("Layer LP_ZONES is locked.", dialog.LinkedUpdateError);
        Assert.Equal([true], _closeResults);
    }
}

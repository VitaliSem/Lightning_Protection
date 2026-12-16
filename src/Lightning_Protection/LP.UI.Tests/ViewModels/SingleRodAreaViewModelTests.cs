using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.ProtectionAreas;
using LP.UI.ViewModels.ProtectionAreas.Tabs;

namespace LP.UI.Tests.ViewModels;

public class SingleRodAreaViewModelTests
{
    private readonly FakeLightningProtectorRepository _protectors = new();
    private readonly FakeProtectionAreaRepository _areas = new();
    private readonly FakeDialogService _dialogService = new();

    public SingleRodAreaViewModelTests()
    {
        _protectors.SetEntries(
            FakeLightningProtectorRepository.Entry(1),
            FakeLightningProtectorRepository.Entry(2, isActive: false),
            FakeLightningProtectorRepository.Entry(3, layoutName: "Sheet 1"),
            FakeLightningProtectorRepository.Entry(4));
    }

    private SingleRodAreaViewModel Create() => new(CalculationMethodOption.All[0], _protectors, _areas, _dialogService);

    private SingleRodAreaViewModel CreateRd() =>
        new(CalculationMethodOption.All.First(o => o.Method == CalculationMethod.RD_34_21_122), _protectors, _areas, _dialogService);

    private static ProtectorOptionViewModel Option(SingleRodAreaViewModel panel, int number) =>
        panel.Protectors.Single(o => o.Number == number);

    // -------------------------------------------------------------------------
    // Defaults
    // -------------------------------------------------------------------------

    [Fact]
    public void Defaults_NoneSelectedHxZeroFirstReliabilityReplaceUncheckedAndDisabled()
    {
        var panel = Create();

        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedProtector);
        Assert.Equal("0.00", panel.HxText);
        Assert.Equal(LightningProtectionReliability.P0_900, panel.SelectedReliability.Reliability);
        Assert.False(panel.ReplaceExisting);
        Assert.False(panel.CanReplaceExisting);
        Assert.False(panel.HasErrors);
        Assert.False(panel.HasErrorMessage);
        Assert.False(panel.HasResultMessage);
    }

    [Fact]
    public void BuildCommand_CanExecuteOnlyWithProtectorsToSelect()
    {
        Assert.True(Create().BuildCommand.CanExecute(null));

        // only an inactive protector and one on a layout: nothing can be selected
        _protectors.SetEntries(
            FakeLightningProtectorRepository.Entry(2, isActive: false),
            FakeLightningProtectorRepository.Entry(3, layoutName: "Sheet 1"));

        Assert.False(Create().BuildCommand.CanExecute(null));

        _protectors.SetEntries();

        Assert.False(Create().BuildCommand.CanExecute(null));
    }

    [Fact]
    public void Protectors_AreNoneThenTheActiveProtectors_LayoutOnesUnavailable()
    {
        var panel = Create();

        Assert.Equal([null, 1, 3, 4], panel.Protectors.Select(o => o.Number));
        Assert.True(Option(panel, 1).IsAvailable);
        Assert.False(Option(panel, 3).IsAvailable);
        Assert.Equal("#1 • MP-1 • Rod • h = 20.00 m", Option(panel, 1).Text);
        Assert.Equal("#3 • MP-3 • Rod • h = 20.00 m • on a layout", Option(panel, 3).Text);
    }

    [Fact]
    public void Protectors_HeightIncludesTheBaseHeight()
    {
        _protectors.SetEntries(new LightningProtectorListEntry(
            new LightningProtectorBlockData(5, "MP-5", "", 20, true, baseHeightM: 5), new Point3D(0, 0)));

        var panel = Create();

        Assert.Equal(25, Option(panel, 5).ProtectorHeightM);
        Assert.Equal("#5 • MP-5 • h = 25.00 m", Option(panel, 5).Text);
    }

    [Fact]
    public void Reliabilities_AreThoseOfTheMethod()
    {
        var panel = Create();

        Assert.Equal(["0.9", "0.99", "0.999"], panel.Reliabilities.Select(r => r.Text));
        Assert.Equal(["0.9", "0.99", "0.999"], panel.Reliabilities.Select(r => r.Name));
        Assert.All(panel.Reliabilities, r => Assert.False(r.IsZone));
        Assert.Equal("Protection reliability Pз", panel.ReliabilityLabel);
    }

    [Fact]
    public void Reliabilities_RdMethod_AreZonesAThenBWithZoneASelected()
    {
        var panel = CreateRd();

        Assert.Equal("Protection zone type", panel.ReliabilityLabel);
        Assert.Equal(["Zone A", "Zone B"], panel.Reliabilities.Select(r => r.Name));
        Assert.Equal(["≥ 0.995", "≥ 0.95"], panel.Reliabilities.Select(r => r.Description));
        Assert.Equal(LightningProtectionReliability.P0_995, panel.SelectedReliability.Reliability);
    }

    [Fact]
    public void FailedLoad_ShowsItsMessage()
    {
        _protectors.GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Fail("Drawing is busy.");

        var panel = Create();

        Assert.Equal([ProtectorOptionViewModel.None], panel.Protectors);
        Assert.Equal("Drawing is busy.", panel.ErrorMessage);
    }

    // -------------------------------------------------------------------------
    // Selection and the replace checkbox
    // -------------------------------------------------------------------------

    [Fact]
    public void SelectedProtector_UnavailableOrNull_IsIgnored()
    {
        var panel = Create();
        panel.SelectedProtector = Option(panel, 1);

        panel.SelectedProtector = Option(panel, 3);
        panel.SelectedProtector = null!;

        Assert.Equal(1, panel.SelectedProtector.Number);
    }

    [Fact]
    public void SelectingProtectorWithoutAreas_KeepsReplaceDisabled()
    {
        var panel = Create();

        panel.SelectedProtector = Option(panel, 1);

        Assert.Equal([1], _areas.Counted);
        Assert.False(panel.CanReplaceExisting);
    }

    [Fact]
    public void SelectingProtectorWithAreas_EnablesReplaceUnchecked()
    {
        _areas.AreaCounts[4] = 2;
        var panel = Create();

        panel.SelectedProtector = Option(panel, 4);

        Assert.True(panel.CanReplaceExisting);
        Assert.False(panel.ReplaceExisting);
    }

    [Fact]
    public void SelectingProtectorWithoutAreas_UnchecksReplace()
    {
        _areas.AreaCounts[4] = 1;
        var panel = Create();
        panel.SelectedProtector = Option(panel, 4);
        panel.ReplaceExisting = true;

        panel.SelectedProtector = Option(panel, 1);

        Assert.False(panel.CanReplaceExisting);
        Assert.False(panel.ReplaceExisting);
    }

    [Fact]
    public void ReplaceExisting_CannotBeCheckedWhileDisabled()
    {
        var panel = Create();
        panel.SelectedProtector = Option(panel, 1);

        panel.ReplaceExisting = true;

        Assert.False(panel.ReplaceExisting);
    }

    [Fact]
    public void FailedCount_DisablesReplaceAndShowsItsMessage()
    {
        _areas.CountResult = OperationResult<int>.Fail("Lightning protector #1 not found.");
        var panel = Create();

        panel.SelectedProtector = Option(panel, 1);

        Assert.False(panel.CanReplaceExisting);
        Assert.Equal("Lightning protector #1 not found.", panel.ErrorMessage);
    }

    // -------------------------------------------------------------------------
    // Validation
    // -------------------------------------------------------------------------

    [Fact]
    public void Build_WithNone_RequiresAProtectorAndDoesNotBuild()
    {
        var panel = Create();

        panel.BuildCommand.Execute(null);

        Assert.Equal("Select a lightning protector.", panel.GetError(nameof(panel.SelectedProtector)));
        Assert.Empty(_areas.Built);
    }

    [Theory]
    [InlineData("", "Enter the protected height hx.")]
    [InlineData("abc", "hx must be a number.")]
    [InlineData("-1", "hx must not be negative.")]
    [InlineData("20", "hx must be less than the protector height (20.00 m).")]
    [InlineData("25", "hx must be less than the protector height (20.00 m).")]
    public void Build_WithInvalidHx_ShowsErrorAndDoesNotBuild(string hx, string error)
    {
        var panel = Create();
        panel.SelectedProtector = Option(panel, 1);
        panel.HxText = hx;

        panel.BuildCommand.Execute(null);

        Assert.Equal(error, panel.GetError(nameof(panel.HxText)));
        Assert.Empty(_areas.Built);
    }

    [Fact]
    public void Errors_AreShownFromTheFirstBuildOnAndFollowChanges()
    {
        var panel = Create();
        panel.HxText = "x";

        Assert.False(panel.HasErrors);

        panel.BuildCommand.Execute(null);
        panel.SelectedProtector = Option(panel, 1);
        panel.HxText = "5,5";

        Assert.False(panel.HasErrors);
    }

    // -------------------------------------------------------------------------
    // Build
    // -------------------------------------------------------------------------

    [Fact]
    public void Build_PassesTheInputsAndShowsTheResult()
    {
        var panel = Create();
        panel.SelectedProtector = Option(panel, 4);
        panel.HxText = "7.5";
        panel.SelectedReliability = panel.Reliabilities[2];

        panel.BuildCommand.Execute(null);

        var dto = Assert.Single(_areas.Built);
        Assert.Equal(4, dto.Number);
        Assert.Equal(7.5, dto.HxM);
        Assert.Equal(LightningProtectionReliability.P0_999, dto.Reliability);
        Assert.Equal(CalculationMethod.SN_4_04_03, dto.Method);
        Assert.False(dto.RemoveExisting);
        Assert.Equal("Protection area of lightning protector #4 built.", panel.ResultMessage);
        Assert.False(panel.HasErrorMessage);
    }

    [Fact]
    public void Build_SoMethod_PassesItsMethod()
    {
        var panel = new SingleRodAreaViewModel(
            CalculationMethodOption.All.First(o => o.Method == CalculationMethod.SO_153_34_21_122),
            _protectors, _areas, _dialogService);
        panel.SelectedProtector = Option(panel, 4);

        panel.BuildCommand.Execute(null);

        Assert.Equal(CalculationMethod.SO_153_34_21_122, Assert.Single(_areas.Built).Method);
    }

    [Fact]
    public void Build_RdMethod_PassesItsMethodAndTheReliabilityOfTheZone()
    {
        var panel = CreateRd();
        panel.SelectedProtector = Option(panel, 4);
        panel.SelectedReliability = panel.Reliabilities[1];

        panel.BuildCommand.Execute(null);

        var built = Assert.Single(_areas.Built);
        Assert.Equal(CalculationMethod.RD_34_21_122, built.Method);
        Assert.Equal(LightningProtectionReliability.P0_950, built.Reliability);
    }

    [Fact]
    public void Build_RdMethodFailed_ShowsTheMessageOfTheMethod()
    {
        var panel = CreateRd();
        panel.SelectedProtector = Option(panel, 4);
        _areas.BuildResult = OperationResult<string>.Fail("Protector height must be less than 600 m.");

        panel.BuildCommand.Execute(null);

        Assert.Equal("Protector height must be less than 600 m.", panel.ErrorMessage);
        Assert.False(panel.HasResultMessage);
    }

    [Fact]
    public void Build_Succeeded_EnablesReplace()
    {
        var panel = Create();
        panel.SelectedProtector = Option(panel, 1);

        panel.BuildCommand.Execute(null);

        Assert.True(panel.CanReplaceExisting);
        Assert.False(panel.ReplaceExisting);
    }

    [Fact]
    public void Build_WithReplaceChecked_PassesRemoveExisting()
    {
        _areas.AreaCounts[1] = 1;
        var panel = Create();
        panel.SelectedProtector = Option(panel, 1);
        panel.ReplaceExisting = true;

        panel.BuildCommand.Execute(null);

        Assert.True(Assert.Single(_areas.Built).RemoveExisting);
        Assert.True(panel.ReplaceExisting);
    }

    [Fact]
    public void Build_Failed_ShowsTheMessageAndClearsThePreviousResult()
    {
        var panel = Create();
        panel.SelectedProtector = Option(panel, 1);
        panel.BuildCommand.Execute(null);
        _areas.BuildResult = OperationResult<string>.Fail("At hx = 18 m the protection cone gives no protection area.");

        panel.BuildCommand.Execute(null);

        Assert.Equal("At hx = 18 m the protection cone gives no protection area.", panel.ErrorMessage);
        Assert.False(panel.HasResultMessage);
    }

    // -------------------------------------------------------------------------
    // Pick
    // -------------------------------------------------------------------------

    [Fact]
    public void Pick_PicksOnTheDrawingWithTheWindowHiddenAndSelectsThePickedProtector()
    {
        var panel = Create();
        _protectors.PickProtectorResult = OperationResult<int>.Ok(4);

        panel.PickCommand.Execute(null);

        Assert.Equal(1, _dialogService.PickOnDrawingCount);
        Assert.Equal(1, _protectors.PickProtectorCount);
        Assert.Equal(4, panel.SelectedProtector.Number);
        Assert.False(panel.HasErrorMessage);
    }

    [Fact]
    public void PickProtector_ReloadsTheList()
    {
        var panel = Create();
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(9));
        _protectors.PickProtectorResult = OperationResult<int>.Ok(9);

        panel.PickProtector();

        Assert.Equal([null, 1, 9], panel.Protectors.Select(o => o.Number));
        Assert.Equal(9, panel.SelectedProtector.Number);
    }

    [Fact]
    public void PickProtector_Failed_KeepsTheSelectionAndShowsTheMessage()
    {
        var panel = Create();
        panel.SelectedProtector = Option(panel, 1);

        panel.PickProtector();

        Assert.Equal(1, panel.SelectedProtector.Number);
        Assert.Equal("No lightning protector was picked.", panel.ErrorMessage);
    }

    [Fact]
    public void PickProtector_Inactive_KeepsTheSelectionAndSaysWhy()
    {
        var panel = Create();
        _protectors.PickProtectorResult = OperationResult<int>.Ok(2);

        panel.PickProtector();

        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedProtector);
        Assert.Equal("Lightning protector #2 is inactive. Select another lightning protector.", panel.ErrorMessage);
    }

    // -------------------------------------------------------------------------
    // Refresh
    // -------------------------------------------------------------------------

    [Fact]
    public void Refresh_KeepsTheSelectionAndTheResult()
    {
        var panel = Create();
        panel.SelectedProtector = Option(panel, 4);
        panel.BuildCommand.Execute(null);

        panel.Refresh();

        Assert.Equal(4, panel.SelectedProtector.Number);
        Assert.True(panel.CanReplaceExisting);
        Assert.True(panel.HasResultMessage);
    }

    [Fact]
    public void Refresh_ProtectorNoLongerAvailable_SelectsNone()
    {
        var panel = Create();
        panel.SelectedProtector = Option(panel, 4);
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(4, isActive: false));

        panel.Refresh();

        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedProtector);
        Assert.False(panel.CanReplaceExisting);
    }

    [Fact]
    public void Refresh_AfterAFailedLoad_ClearsItsMessage()
    {
        _protectors.GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Fail("Drawing is busy.");
        var panel = Create();
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1));

        panel.Refresh();

        Assert.False(panel.HasErrorMessage);
        Assert.Equal([null, 1], panel.Protectors.Select(o => o.Number));
    }
}

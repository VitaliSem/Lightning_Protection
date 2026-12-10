using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.ProtectionAreas;
using LP.UI.ViewModels.ProtectionAreas.Tabs;

namespace LP.UI.Tests.ViewModels;

public class DoubleRodAreaViewModelTests
{
    private readonly FakeLightningProtectorRepository _protectors = new();
    private readonly FakeProtectionAreaRepository _areas = new();
    private readonly FakeDialogService _dialogService = new();

    public DoubleRodAreaViewModelTests()
    {
        _protectors.SetEntries(
            FakeLightningProtectorRepository.Entry(1),
            FakeLightningProtectorRepository.Entry(2, isActive: false),
            FakeLightningProtectorRepository.Entry(3, layoutName: "Sheet 1"),
            FakeLightningProtectorRepository.Entry(4),
            FakeLightningProtectorRepository.Entry(5));
    }

    private DoubleRodAreaViewModel Create() => new(CalculationMethodOption.All[0], _protectors, _areas, _dialogService);

    private static ProtectorOptionViewModel Option(DoubleRodAreaViewModel panel, int number) =>
        panel.Protectors.Single(o => o.Number == number);

    private static IEnumerable<int?> Numbers(System.ComponentModel.ICollectionView view) =>
        view.Cast<ProtectorOptionViewModel>().Select(o => o.Number);

    private static DoubleRodAreaViewModel SelectPair(DoubleRodAreaViewModel panel, int first, int second)
    {
        panel.SelectedFirst = Option(panel, first);
        panel.SelectedSecond = Option(panel, second);
        return panel;
    }

    // -------------------------------------------------------------------------
    // Defaults and lists
    // -------------------------------------------------------------------------

    [Fact]
    public void Defaults_NoneSelectedHxZeroFirstReliabilityReplaceDisabled()
    {
        var panel = Create();

        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedFirst);
        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedSecond);
        Assert.Equal("0.00", panel.HxText);
        Assert.Equal(LightningProtectionReliability.P0_900, panel.SelectedReliability.Reliability);
        Assert.False(panel.CanReplaceExisting);
        Assert.False(panel.HasErrors);
        Assert.False(panel.HasErrorMessage);
    }

    [Fact]
    public void BothSelectors_ListNoneThenTheActiveProtectors_LayoutOnesUnavailable()
    {
        var panel = Create();

        Assert.Equal([null, 1, 3, 4, 5], Numbers(panel.FirstProtectors));
        Assert.Equal([null, 1, 3, 4, 5], Numbers(panel.SecondProtectors));
        Assert.False(Option(panel, 3).IsAvailable);
    }

    [Fact]
    public void SelectingFirst_HidesItFromTheSecondSelectorOnly()
    {
        var panel = Create();

        panel.SelectedFirst = Option(panel, 1);

        Assert.Equal([null, 3, 4, 5], Numbers(panel.SecondProtectors));
        Assert.Equal([null, 1, 3, 4, 5], Numbers(panel.FirstProtectors));
    }

    [Fact]
    public void SelectingSecond_HidesItFromTheFirstSelector()
    {
        var panel = Create();

        panel.SelectedSecond = Option(panel, 4);

        Assert.Equal([null, 1, 3, 5], Numbers(panel.FirstProtectors));
    }

    [Fact]
    public void ChangingFirst_ShowsThePreviousOneInTheSecondSelectorAgain()
    {
        var panel = Create();
        panel.SelectedFirst = Option(panel, 1);

        panel.SelectedFirst = Option(panel, 4);

        Assert.Equal([null, 1, 3, 5], Numbers(panel.SecondProtectors));
    }

    // -------------------------------------------------------------------------
    // Selection guards
    // -------------------------------------------------------------------------

    [Fact]
    public void SelectingTheOtherPositionsProtector_IsIgnored()
    {
        var panel = SelectPair(Create(), 1, 4);

        panel.SelectedSecond = Option(panel, 1);
        panel.SelectedFirst = Option(panel, 4);

        Assert.Equal(1, panel.SelectedFirst.Number);
        Assert.Equal(4, panel.SelectedSecond.Number);
    }

    [Fact]
    public void SelectingUnavailableOrNull_IsIgnored()
    {
        var panel = SelectPair(Create(), 1, 4);

        panel.SelectedFirst = Option(panel, 3);
        panel.SelectedSecond = null!;

        Assert.Equal(1, panel.SelectedFirst.Number);
        Assert.Equal(4, panel.SelectedSecond.Number);
    }

    [Fact]
    public void NoneCanBeSelectedInBothPositions()
    {
        var panel = SelectPair(Create(), 1, 4);

        panel.SelectedFirst = ProtectorOptionViewModel.None;
        panel.SelectedSecond = ProtectorOptionViewModel.None;

        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedFirst);
        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedSecond);
    }

    // -------------------------------------------------------------------------
    // Replace checkbox
    // -------------------------------------------------------------------------

    [Fact]
    public void ReplaceAvailability_IsCountedOnlyOnceBothAreSelected()
    {
        _areas.DoubleRodAreaCounts[(1, 4)] = 1;
        var panel = Create();

        panel.SelectedFirst = Option(panel, 4);

        Assert.Empty(_areas.CountedDoubleRod);
        Assert.False(panel.CanReplaceExisting);

        panel.SelectedSecond = Option(panel, 1);

        Assert.Equal([(4, 1)], _areas.CountedDoubleRod);
        Assert.True(panel.CanReplaceExisting);
        Assert.False(panel.ReplaceExisting);
    }

    [Fact]
    public void FailedCount_DisablesReplaceAndShowsItsMessage()
    {
        _areas.CountDoubleRodResult = OperationResult<int>.Fail("Lightning protector #4 not found.");

        var panel = SelectPair(Create(), 1, 4);

        Assert.False(panel.CanReplaceExisting);
        Assert.Equal("Lightning protector #4 not found.", panel.ErrorMessage);
    }

    // -------------------------------------------------------------------------
    // Validation
    // -------------------------------------------------------------------------

    [Fact]
    public void Build_WithNone_RequiresBothProtectorsAndDoesNotBuild()
    {
        var panel = Create();

        panel.BuildCommand.Execute(null);

        Assert.Equal("Select the first lightning protector.", panel.GetError(nameof(panel.SelectedFirst)));
        Assert.Equal("Select the second lightning protector.", panel.GetError(nameof(panel.SelectedSecond)));
        Assert.Empty(_areas.BuiltDoubleRod);
    }

    [Theory]
    [InlineData("", "Enter the protected height hx.")]
    [InlineData("abc", "hx must be a number.")]
    [InlineData("-1", "hx must not be negative.")]
    [InlineData("30", "hx must be less than the protector height (30.00 m).")]
    public void Build_WithInvalidHx_ShowsErrorAndDoesNotBuild(string hx, string error)
    {
        _protectors.SetEntries(Entry(1, 20), Entry(2, 30));
        var panel = SelectPair(Create(), 1, 2);
        panel.HxText = hx;

        panel.BuildCommand.Execute(null);

        Assert.Equal(error, panel.GetError(nameof(panel.HxText)));
        Assert.Empty(_areas.BuiltDoubleRod);
    }

    [Fact]
    public void Build_HxAboveTheLowerProtectorButBelowTheTallerOne_IsValid()
    {
        _protectors.SetEntries(Entry(1, 20), Entry(2, 30));
        var panel = SelectPair(Create(), 1, 2);
        panel.HxText = "25";

        panel.BuildCommand.Execute(null);

        Assert.False(panel.HasErrors);
        Assert.Single(_areas.BuiltDoubleRod);
    }

    [Fact]
    public void Errors_AreShownFromTheFirstBuildOnAndFollowChanges()
    {
        var panel = Create();

        panel.BuildCommand.Execute(null);
        SelectPair(panel, 1, 4);

        Assert.False(panel.HasErrors);
    }

    // -------------------------------------------------------------------------
    // Build
    // -------------------------------------------------------------------------

    [Fact]
    public void Build_PassesTheInputsAndShowsTheResult()
    {
        var panel = SelectPair(Create(), 4, 1);
        panel.HxText = "7,5";
        panel.SelectedReliability = panel.Reliabilities[1];

        panel.BuildCommand.Execute(null);

        var dto = Assert.Single(_areas.BuiltDoubleRod);
        Assert.Equal(4, dto.Number1);
        Assert.Equal(1, dto.Number2);
        Assert.Equal(7.5, dto.HxM);
        Assert.Equal(LightningProtectionReliability.P0_990, dto.Reliability);
        Assert.Equal(CalculationMethod.SN_4_04_03, dto.Method);
        Assert.False(dto.RemoveExisting);
        Assert.Equal("Protection area of the double rod #4 – #1 built.", panel.ResultMessage);
        Assert.Empty(_areas.Built);
    }

    [Fact]
    public void Build_Succeeded_EnablesReplace()
    {
        var panel = SelectPair(Create(), 1, 4);

        panel.BuildCommand.Execute(null);

        Assert.True(panel.CanReplaceExisting);
    }

    [Fact]
    public void Build_WithReplaceChecked_PassesRemoveExisting()
    {
        _areas.DoubleRodAreaCounts[(1, 4)] = 2;
        var panel = SelectPair(Create(), 1, 4);
        panel.ReplaceExisting = true;

        panel.BuildCommand.Execute(null);

        Assert.True(Assert.Single(_areas.BuiltDoubleRod).RemoveExisting);
    }

    [Fact]
    public void Build_Failed_ShowsTheMessage()
    {
        _areas.BuildDoubleRodResult = OperationResult<string>.Fail("The rods are farther apart than Lmax.");
        var panel = SelectPair(Create(), 1, 4);

        panel.BuildCommand.Execute(null);

        Assert.Equal("The rods are farther apart than Lmax.", panel.ErrorMessage);
        Assert.False(panel.HasResultMessage);
    }

    // -------------------------------------------------------------------------
    // Pick
    // -------------------------------------------------------------------------

    [Fact]
    public void PickFirst_PicksOnTheDrawingAndSelectsTheFirstProtector()
    {
        var panel = Create();
        _protectors.PickProtectorResult = OperationResult<int>.Ok(4);

        panel.PickFirstCommand.Execute(null);

        Assert.Equal(1, _dialogService.PickOnDrawingCount);
        Assert.Equal(4, panel.SelectedFirst.Number);
        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedSecond);
    }

    [Fact]
    public void PickSecond_PicksOnTheDrawingAndSelectsTheSecondProtector()
    {
        var panel = Create();
        _protectors.PickProtectorResult = OperationResult<int>.Ok(5);

        panel.PickSecondCommand.Execute(null);

        Assert.Equal(5, panel.SelectedSecond.Number);
        Assert.Equal([null, 1, 3, 4], Numbers(panel.FirstProtectors));
    }

    [Fact]
    public void PickSecond_TheFirstProtector_IsRefusedAndKeepsTheSelection()
    {
        var panel = SelectPair(Create(), 1, 4);
        _protectors.PickProtectorResult = OperationResult<int>.Ok(1);

        panel.PickSecondProtector();

        Assert.Equal(1, panel.SelectedFirst.Number);
        Assert.Equal(4, panel.SelectedSecond.Number);
        Assert.Equal("Lightning protector #1 is already selected as the first protector. Select another lightning protector.",
            panel.ErrorMessage);
    }

    [Fact]
    public void PickFirst_TheSecondProtector_IsRefusedAndKeepsTheSelection()
    {
        var panel = SelectPair(Create(), 1, 4);
        _protectors.PickProtectorResult = OperationResult<int>.Ok(4);

        panel.PickFirstProtector();

        Assert.Equal(1, panel.SelectedFirst.Number);
        Assert.Equal("Lightning protector #4 is already selected as the second protector. Select another lightning protector.",
            panel.ErrorMessage);
    }

    [Fact]
    public void PickFirst_Inactive_SaysWhy()
    {
        var panel = Create();
        _protectors.PickProtectorResult = OperationResult<int>.Ok(2);

        panel.PickFirstProtector();

        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedFirst);
        Assert.Equal("Lightning protector #2 is inactive. Select another lightning protector.", panel.ErrorMessage);
    }

    [Fact]
    public void PickFirst_Failed_KeepsTheSelectionAndShowsTheMessage()
    {
        var panel = SelectPair(Create(), 1, 4);

        panel.PickFirstProtector();

        Assert.Equal(1, panel.SelectedFirst.Number);
        Assert.Equal("No lightning protector was picked.", panel.ErrorMessage);
    }

    // -------------------------------------------------------------------------
    // Refresh
    // -------------------------------------------------------------------------

    [Fact]
    public void Refresh_KeepsBothSelectionsAndTheFilters()
    {
        var panel = SelectPair(Create(), 1, 4);

        panel.Refresh();

        Assert.Equal(1, panel.SelectedFirst.Number);
        Assert.Equal(4, panel.SelectedSecond.Number);
        Assert.Equal([null, 3, 4, 5], Numbers(panel.SecondProtectors));
        Assert.Equal([null, 1, 3, 5], Numbers(panel.FirstProtectors));
    }

    [Fact]
    public void Refresh_ProtectorNoLongerAvailable_SelectsNoneInItsPosition()
    {
        var panel = SelectPair(Create(), 1, 4);
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(4, isActive: false));

        panel.Refresh();

        Assert.Equal(1, panel.SelectedFirst.Number);
        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedSecond);
        Assert.False(panel.CanReplaceExisting);
    }

    private static LightningProtectorListEntry Entry(int number, double heightM) =>
        new(new LightningProtectorBlockData(number, "MP-" + number, "Rod", heightM, true), new Point3D(0, 0));
}

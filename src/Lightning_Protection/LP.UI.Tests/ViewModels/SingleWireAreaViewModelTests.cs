using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.ProtectionAreas;
using LP.UI.ViewModels.ProtectionAreas.Tabs;

namespace LP.UI.Tests.ViewModels;

// The pair selection is shared with the double rod (ProtectorPairAreaViewModel) and covered in depth by its tests;
// these tests cover what the single wire adds: its repository calls, its messages and the span length.
public class SingleWireAreaViewModelTests
{
    private readonly FakeLightningProtectorRepository _protectors = new();
    private readonly FakeProtectionAreaRepository _areas = new();
    private readonly FakeDialogService _dialogService = new();

    public SingleWireAreaViewModelTests()
    {
        _protectors.SetEntries(
            FakeLightningProtectorRepository.Entry(1),
            FakeLightningProtectorRepository.Entry(2, isActive: false),
            FakeLightningProtectorRepository.Entry(4),
            FakeLightningProtectorRepository.Entry(5));
    }

    private SingleWireAreaViewModel Create() => new(CalculationMethodOption.All[0], _protectors, _areas, _dialogService);

    private static ProtectorOptionViewModel Option(SingleWireAreaViewModel panel, int number) =>
        panel.Protectors.Single(o => o.Number == number);

    private static IEnumerable<int?> Numbers(System.ComponentModel.ICollectionView view) =>
        view.Cast<ProtectorOptionViewModel>().Select(o => o.Number);

    private static SingleWireAreaViewModel SelectPair(SingleWireAreaViewModel panel, int first, int second)
    {
        panel.SelectedFirst = Option(panel, first);
        panel.SelectedSecond = Option(panel, second);
        return panel;
    }

    // -------------------------------------------------------------------------
    // Defaults and selection
    // -------------------------------------------------------------------------

    [Fact]
    public void Defaults_NoneSelectedNoSpanLengthReplaceDisabled()
    {
        var panel = Create();

        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedFirst);
        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedSecond);
        Assert.Equal("—", panel.SpanLengthText);
        Assert.False(panel.CanReplaceExisting);
        Assert.False(panel.HasErrorMessage);
    }

    [Fact]
    public void SelectingA_HidesItFromTheBSelector()
    {
        var panel = Create();

        panel.SelectedFirst = Option(panel, 1);

        Assert.Equal([null, 4, 5], Numbers(panel.SecondProtectors));
        Assert.Equal([null, 1, 4, 5], Numbers(panel.FirstProtectors));
    }

    [Fact]
    public void SelectingB_HidesItFromTheASelector()
    {
        var panel = Create();

        panel.SelectedSecond = Option(panel, 5);

        Assert.Equal([null, 1, 4], Numbers(panel.FirstProtectors));
    }

    // -------------------------------------------------------------------------
    // Span length
    // -------------------------------------------------------------------------

    [Fact]
    public void SpanLength_IsShownOnceBothSuspensionPointsAreSelected()
    {
        _areas.SpanLengths[(1, 4)] = 276.456;
        var panel = Create();

        panel.SelectedFirst = Option(panel, 4);
        Assert.Equal("—", panel.SpanLengthText);

        panel.SelectedSecond = Option(panel, 1);
        Assert.Equal("276.46", panel.SpanLengthText);
    }

    [Fact]
    public void SpanLength_FollowsTheSelection()
    {
        _areas.SpanLengths[(1, 4)] = 10;
        _areas.SpanLengths[(1, 5)] = 25.5;
        var panel = SelectPair(Create(), 1, 4);

        panel.SelectedSecond = Option(panel, 5);

        Assert.Equal("25.50", panel.SpanLengthText);
    }

    [Fact]
    public void SpanLength_Failed_ShowsNoLength()
    {
        _areas.SpanLengthResult = OperationResult<double>.Fail("No drawing is open.");
        var panel = SelectPair(Create(), 1, 4);

        Assert.Equal("—", panel.SpanLengthText);
    }

    [Fact]
    public void Refresh_KeepsThePairAndTheSpanLength()
    {
        _areas.SpanLengths[(1, 4)] = 12;
        var panel = SelectPair(Create(), 1, 4);

        panel.Refresh();

        Assert.Equal(1, panel.SelectedFirst.Number);
        Assert.Equal(4, panel.SelectedSecond.Number);
        Assert.Equal("12.00", panel.SpanLengthText);
    }

    [Fact]
    public void Refresh_SuspensionPointNoLongerAvailable_ShowsNoLength()
    {
        _areas.SpanLengths[(1, 4)] = 12;
        var panel = SelectPair(Create(), 1, 4);
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(4, isActive: false));

        panel.Refresh();

        Assert.Same(ProtectorOptionViewModel.None, panel.SelectedSecond);
        Assert.Equal("—", panel.SpanLengthText);
    }

    // -------------------------------------------------------------------------
    // Replace availability
    // -------------------------------------------------------------------------

    [Fact]
    public void ReplaceAvailability_CountsTheSingleWireAreasOfThePair()
    {
        _areas.SingleWireAreaCounts[(1, 4)] = 1;
        var panel = Create();

        panel.SelectedFirst = Option(panel, 4);
        Assert.Empty(_areas.CountedSingleWire);

        panel.SelectedSecond = Option(panel, 1);

        Assert.Equal((4, 1), Assert.Single(_areas.CountedSingleWire));
        Assert.True(panel.CanReplaceExisting);
        Assert.Empty(_areas.CountedDoubleRod);
    }

    // -------------------------------------------------------------------------
    // Validation and build
    // -------------------------------------------------------------------------

    [Fact]
    public void Build_WithNone_RequiresBothSuspensionPointsAndDoesNotBuild()
    {
        var panel = Create();

        panel.BuildCommand.Execute(null);

        Assert.Equal(["Select the lightning protector of suspension point A."], panel.GetErrors(nameof(panel.SelectedFirst)).Cast<string>());
        Assert.Equal(["Select the lightning protector of suspension point B."], panel.GetErrors(nameof(panel.SelectedSecond)).Cast<string>());
        Assert.Empty(_areas.BuiltSingleWire);
    }

    [Fact]
    public void Build_PassesTheInputsAndShowsTheResult()
    {
        var panel = SelectPair(Create(), 4, 1);
        panel.HxText = "7,5";
        panel.SelectedReliability = panel.Reliabilities[1];

        panel.BuildCommand.Execute(null);

        var dto = Assert.Single(_areas.BuiltSingleWire);
        Assert.Equal(4, dto.Number1);
        Assert.Equal(1, dto.Number2);
        Assert.Equal(7.5, dto.HxM);
        Assert.Equal(LightningProtectionReliability.P0_990, dto.Reliability);
        Assert.Equal(CalculationMethod.SN_4_04_03, dto.Method);
        Assert.False(dto.RemoveExisting);
        Assert.Equal("Protection area of the wire #4 – #1 built.", panel.ResultMessage);
        Assert.Empty(_areas.BuiltDoubleRod);
    }

    [Fact]
    public void Build_SucceededThenWithReplaceChecked_PassesRemoveExisting()
    {
        var panel = SelectPair(Create(), 1, 4);
        panel.BuildCommand.Execute(null);

        Assert.True(panel.CanReplaceExisting);
        panel.ReplaceExisting = true;
        panel.BuildCommand.Execute(null);

        Assert.True(_areas.BuiltSingleWire[1].RemoveExisting);
    }

    [Fact]
    public void Build_Failed_ShowsTheMessage()
    {
        _areas.BuildSingleWireResult = OperationResult<string>.Fail("hx must be below the wire.");
        var panel = SelectPair(Create(), 1, 4);

        panel.BuildCommand.Execute(null);

        Assert.Equal("hx must be below the wire.", panel.ErrorMessage);
        Assert.False(panel.HasResultMessage);
    }

    // -------------------------------------------------------------------------
    // Pick
    // -------------------------------------------------------------------------

    [Fact]
    public void PickA_PicksOnTheDrawingAndSelectsSuspensionPointA()
    {
        var panel = Create();
        _protectors.PickProtectorResult = OperationResult<int>.Ok(4);

        panel.PickFirstCommand.Execute(null);

        Assert.Equal(1, _dialogService.PickOnDrawingCount);
        Assert.Equal(4, panel.SelectedFirst.Number);
    }

    [Fact]
    public void PickB_SuspensionPointA_IsRefusedAndKeepsTheSelection()
    {
        var panel = SelectPair(Create(), 1, 4);
        _protectors.PickProtectorResult = OperationResult<int>.Ok(1);

        panel.PickSecondProtector();

        Assert.Equal(4, panel.SelectedSecond.Number);
        Assert.Equal("Lightning protector #1 is already selected as the suspension point A. Select another lightning protector.",
            panel.ErrorMessage);
    }

    [Fact]
    public void PickA_SuspensionPointB_IsRefusedAndKeepsTheSelection()
    {
        var panel = SelectPair(Create(), 1, 4);
        _protectors.PickProtectorResult = OperationResult<int>.Ok(4);

        panel.PickFirstProtector();

        Assert.Equal(1, panel.SelectedFirst.Number);
        Assert.Equal("Lightning protector #4 is already selected as the suspension point B. Select another lightning protector.",
            panel.ErrorMessage);
    }
}

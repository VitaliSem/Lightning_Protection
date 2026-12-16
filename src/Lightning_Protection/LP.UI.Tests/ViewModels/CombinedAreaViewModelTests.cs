using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.ProtectionAreas;
using LP.UI.ViewModels.ProtectionAreas.Tabs;

namespace LP.UI.Tests.ViewModels;

public class CombinedAreaViewModelTests
{
    private readonly FakeLightningProtectorRepository _protectors = new();
    private readonly FakeProtectionAreaRepository _areas = new();
    private readonly FakeDialogService _dialogService = new();

    public CombinedAreaViewModelTests()
    {
        _protectors.SetEntries(
            FakeLightningProtectorRepository.Entry(1),
            FakeLightningProtectorRepository.Entry(2, isActive: false),
            FakeLightningProtectorRepository.Entry(3, layoutName: "Sheet 1"),
            FakeLightningProtectorRepository.Entry(4),
            FakeLightningProtectorRepository.Entry(5));
    }

    private CombinedAreaViewModel Create() => new(CalculationMethodOption.All[0], _protectors, _areas, _dialogService);

    private static CombinedProtectorItemViewModel Item(CombinedAreaViewModel panel, int number) =>
        panel.Items.Single(i => i.Number == number);

    private static void Check(CombinedAreaViewModel panel, params int[] numbers)
    {
        foreach (var number in numbers)
            Item(panel, number).IsChecked = true;
    }

    private static int[] Checked(CombinedAreaViewModel panel) => panel.Items.Where(i => i.IsChecked).Select(i => i.Number).ToArray();

    // -------------------------------------------------------------------------
    // The check list
    // -------------------------------------------------------------------------

    [Fact]
    public void Defaults_NothingCheckedHxZeroReplaceDisabled()
    {
        var panel = Create();

        Assert.Empty(Checked(panel));
        Assert.Equal("Selected lightning protectors (0)", panel.SelectedCountText);
        Assert.Equal("0.00", panel.HxText);
        Assert.Equal(LightningProtectionReliability.P0_900, panel.SelectedReliability.Reliability);
        Assert.False(panel.CanReplaceExisting);
        Assert.False(panel.HasErrors);
    }

    [Fact]
    public void Items_ListTheActiveProtectors_LayoutOnesUnavailable()
    {
        var panel = Create();

        Assert.Equal([1, 3, 4, 5], panel.Items.Select(i => i.Number));
        Assert.True(Item(panel, 1).IsAvailable);
        Assert.False(Item(panel, 3).IsAvailable);
        Assert.Equal("#1", Item(panel, 1).NumberText);
        Assert.Equal("MP-1 • Rod", Item(panel, 1).Text);
        Assert.Equal("MP-3 • Rod — on a layout", Item(panel, 3).Text);
        Assert.Equal("h = 20.00 m", Item(panel, 1).HeightText);
        Assert.False(panel.IsEmpty);
    }

    [Fact]
    public void Items_NoActiveProtectors_IsEmpty()
    {
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(2, isActive: false));

        var panel = Create();

        Assert.Empty(panel.Items);
        Assert.True(panel.IsEmpty);
        Assert.False(panel.PickCommand.CanExecute(null));
        Assert.False(panel.SelectAllCommand.CanExecute(null));
        Assert.False(panel.ClearCommand.CanExecute(null));
    }

    [Fact]
    public void Commands_WithProtectors_CanExecute()
    {
        var panel = Create();

        Assert.True(panel.PickCommand.CanExecute(null));
        Assert.True(panel.SelectAllCommand.CanExecute(null));
        Assert.True(panel.ClearCommand.CanExecute(null));
    }

    [Fact]
    public void UnavailableItem_CannotBeChecked()
    {
        var panel = Create();

        Item(panel, 3).IsChecked = true;

        Assert.Empty(Checked(panel));
    }

    [Fact]
    public void Checking_UpdatesTheCount()
    {
        var panel = Create();
        var changed = new List<string?>();
        panel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Check(panel, 1, 4);

        Assert.Equal("Selected lightning protectors (2)", panel.SelectedCountText);
        Assert.Contains(nameof(panel.SelectedCountText), changed);
    }

    [Fact]
    public void SelectAll_ChecksEveryAvailableProtector()
    {
        var panel = Create();
        Check(panel, 4);

        panel.SelectAllCommand.Execute(null);

        Assert.Equal([1, 4, 5], Checked(panel));
        Assert.Equal("Selected lightning protectors (3)", panel.SelectedCountText);
    }

    [Fact]
    public void SelectAll_EnablesReplaceWhenTheSetHasAnArea()
    {
        _areas.CombinedAreas.Add([1, 4, 5]);
        var panel = Create();

        panel.SelectAllCommand.Execute(null);

        Assert.True(panel.CanReplaceExisting);
    }

    [Fact]
    public void Clear_UnchecksEveryProtector()
    {
        var panel = Create();
        Check(panel, 1, 4, 5);

        panel.ClearCommand.Execute(null);

        Assert.Empty(Checked(panel));
        Assert.Equal("Selected lightning protectors (0)", panel.SelectedCountText);
    }

    [Fact]
    public void Refresh_KeepsTheChecksOfProtectorsStillListed()
    {
        var panel = Create();
        Check(panel, 1, 4, 5);
        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(4, isActive: false),
            FakeLightningProtectorRepository.Entry(6));

        panel.Refresh();

        Assert.Equal([1], Checked(panel));
        Assert.Equal("Selected lightning protectors (1)", panel.SelectedCountText);
    }

    // -------------------------------------------------------------------------
    // Selecting on the drawing
    // -------------------------------------------------------------------------

    [Fact]
    public void Pick_ChecksTheSelectedProtectorsInAdditionToTheChecked()
    {
        var panel = Create();
        Check(panel, 1);
        _protectors.PickProtectorsResult = OperationResult<List<int>>.Ok([4, 5]);

        panel.PickCommand.Execute(null);

        Assert.Equal(1, _dialogService.PickOnDrawingCount);
        Assert.Equal(1, _protectors.PickProtectorsCount);
        Assert.Equal([1, 4, 5], Checked(panel));
        Assert.False(panel.HasErrorMessage);
    }

    [Fact]
    public void Pick_UnavailableProtectors_AreLeftUncheckedAndReported()
    {
        var panel = Create();
        _protectors.PickProtectorsResult = OperationResult<List<int>>.Ok([2, 3, 4, 9]);

        panel.PickProtectors();

        Assert.Equal([4], Checked(panel));
        Assert.Equal(
            "Lightning protector #2 is inactive. It is left unchecked.\n" +
            "Lightning protector #3 is on layout \"Sheet 1\"; protection areas are built in model space only. It is left unchecked.\n" +
            "Lightning protector #9 is not in the list. It is left unchecked.",
            panel.ErrorMessage);
    }

    [Fact]
    public void Pick_Failed_ShowsItsMessageAndKeepsTheChecks()
    {
        var panel = Create();
        Check(panel, 1);
        _protectors.PickProtectorsResult = OperationResult<List<int>>.Fail("Nothing selected.");

        panel.PickProtectors();

        Assert.Equal([1], Checked(panel));
        Assert.Equal("Nothing selected.", panel.ErrorMessage);
    }

    // -------------------------------------------------------------------------
    // The replace checkbox
    // -------------------------------------------------------------------------

    [Fact]
    public void OneChecked_DoesNotCountAreasAndKeepsReplaceDisabled()
    {
        _areas.CombinedAreas.Add([1, 4]);
        var panel = Create();

        Check(panel, 1);

        Assert.Empty(_areas.CountedCombined);
        Assert.False(panel.CanReplaceExisting);
    }

    [Fact]
    public void CheckedSetWithAnArea_EnablesReplace()
    {
        _areas.CombinedAreas.Add([4, 1]);
        var panel = Create();

        Check(panel, 1, 4);

        Assert.Equal([1, 4], _areas.CountedCombined.Last());
        Assert.True(panel.CanReplaceExisting);
        Assert.False(panel.ReplaceExisting);
    }

    [Fact]
    public void AfterBuild_CheckingOrUncheckingAProtector_DisablesReplace()
    {
        var panel = Create();
        Check(panel, 1, 4, 5);
        panel.BuildCommand.Execute(null);
        Assert.True(panel.CanReplaceExisting);

        Item(panel, 5).IsChecked = false;
        Assert.False(panel.CanReplaceExisting);

        Check(panel, 5);
        Assert.True(panel.CanReplaceExisting);

        _protectors.SetEntries(FakeLightningProtectorRepository.Entry(1), FakeLightningProtectorRepository.Entry(4),
            FakeLightningProtectorRepository.Entry(5), FakeLightningProtectorRepository.Entry(6));
        panel.Refresh();
        Check(panel, 6);
        Assert.False(panel.CanReplaceExisting);
    }

    [Fact]
    public void FailedCount_ShowsItsMessageAndDisablesReplace()
    {
        var panel = Create();
        _areas.CountCombinedResult = OperationResult<int>.Fail("Drawing is busy.");

        Check(panel, 1, 4);

        Assert.False(panel.CanReplaceExisting);
        Assert.Equal("Drawing is busy.", panel.ErrorMessage);
    }

    // -------------------------------------------------------------------------
    // Build
    // -------------------------------------------------------------------------

    [Fact]
    public void Build_WithOneChecked_RequiresTwoAndDoesNotBuild()
    {
        var panel = Create();
        Check(panel, 1);

        panel.BuildCommand.Execute(null);

        Assert.Equal("Check at least two lightning protectors.", panel.GetError(nameof(panel.Items)));
        Assert.Empty(_areas.BuiltCombined);
    }

    [Fact]
    public void Build_ErrorClearsOnceTwoAreChecked()
    {
        var panel = Create();
        panel.BuildCommand.Execute(null);

        Check(panel, 1, 4);

        Assert.Equal("", panel.GetError(nameof(panel.Items)));
    }

    [Fact]
    public void Build_HxNotBelowTheLowestCheckedProtector_IsRefused()
    {
        _protectors.SetEntries(
            FakeLightningProtectorRepository.Entry(1),
            new LightningProtectorListEntry(new LightningProtectorBlockData(7, "MP-7", "Rod", 12, true), new Point3D(0, 0)));
        var panel = Create();
        Check(panel, 1, 7);
        panel.HxText = "12";

        panel.BuildCommand.Execute(null);

        Assert.Equal("hx must be less than the protector height (12.00 m).", panel.GetError(nameof(panel.HxText)));
        Assert.Empty(_areas.BuiltCombined);
    }

    [Fact]
    public void Build_PassesTheInputsAndShowsTheResult()
    {
        _areas.CombinedAreas.Add([1, 4, 5]);
        var panel = Create();
        Check(panel, 1, 4, 5);
        panel.HxText = "7.5";
        panel.SelectedReliability = panel.Reliabilities.Single(r => r.Reliability == LightningProtectionReliability.P0_990);
        panel.ReplaceExisting = true;

        panel.BuildCommand.Execute(null);

        var dto = Assert.Single(_areas.BuiltCombined);
        Assert.Equal([1, 4, 5], dto.Numbers);
        Assert.Equal(7.5, dto.HxM);
        Assert.Equal(LightningProtectionReliability.P0_990, dto.Reliability);
        Assert.Equal(CalculationMethod.SN_4_04_03, dto.Method);
        Assert.True(dto.RemoveExisting);
        Assert.Equal("Combined protection area built.", panel.ResultMessage);
        Assert.False(panel.HasErrorMessage);
    }

    [Fact]
    public void Build_RdMethod_PassesItsMethodAndTheReliabilityOfTheZone()
    {
        var panel = new CombinedAreaViewModel(
            CalculationMethodOption.All.First(o => o.Method == CalculationMethod.RD_34_21_122),
            _protectors, _areas, _dialogService);
        Check(panel, 1, 4);
        panel.SelectedReliability = panel.Reliabilities.Single(r => r.Reliability == LightningProtectionReliability.P0_950);

        panel.BuildCommand.Execute(null);

        var dto = Assert.Single(_areas.BuiltCombined);
        Assert.Equal(CalculationMethod.RD_34_21_122, dto.Method);
        Assert.Equal(LightningProtectionReliability.P0_950, dto.Reliability);
    }

    [Fact]
    public void Build_Failed_ShowsItsMessage()
    {
        var panel = Create();
        Check(panel, 1, 4);
        _areas.BuildCombinedResult = OperationResult<string>.Fail("None of the 1 pairs works as a double rod.");

        panel.BuildCommand.Execute(null);

        Assert.Equal("None of the 1 pairs works as a double rod.", panel.ErrorMessage);
        Assert.False(panel.HasResultMessage);
    }
}

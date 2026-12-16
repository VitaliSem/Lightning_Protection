using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.ProtectionAreas;
using LP.UI.Tests.Fakes;
using LP.UI.ViewModels.ProtectionAreas;
using static LP.UI.Tests.Fakes.FakeProtectionAreaRepository;

namespace LP.UI.Tests.ViewModels;

public class ProtectionAreasPageViewModelTests
{
    private readonly FakeProtectionAreaRepository _repository = new();
    private readonly FakeDialogService _dialogService = new();

    private ProtectionAreasPageViewModel CreateLoaded(params ProtectionAreaListEntry[] areas)
    {
        _repository.SetAreas(areas);
        var page = new ProtectionAreasPageViewModel(_repository, _dialogService);
        page.Refresh();

        return page;
    }

    [Fact]
    public void Refresh_ListsTheAreasAndCountsThemInTheSubtitle()
    {
        var page = CreateLoaded(Area("a1"), Area("a2"));

        Assert.Equal(["a1", "a2"], page.Items.Select(i => i.Id));
        Assert.Equal("2 on the drawing", page.Subtitle);
        Assert.Equal("2 areas", page.CountText);
        Assert.False(page.IsEmpty);
    }

    [Fact]
    public void Refresh_NoAreas_IsEmpty()
    {
        var page = CreateLoaded();

        Assert.True(page.IsEmpty);
        Assert.Equal("0 on the drawing", page.Subtitle);
    }

    [Fact]
    public void Item_FormatsTheColumns()
    {
        var area = Area("a1", ProtectionAreaKind.Combined, 3, 1);
        area.Protectors[1].Name = null;
        area.HxM = 2.25;

        var item = CreateLoaded(area).Items.Single();

        Assert.Equal("A1", item.Handle);
        Assert.Equal("SN 4.04.03-2020", item.MethodText);
        Assert.Equal("Combined rods", item.KindText);
        Assert.Equal("0.99", item.ReliabilityText);
        Assert.Equal("2.25", item.HxText);
        Assert.Equal("#3 (MP-3), #1", item.ProtectorsText);
    }

    [Fact]
    public void Item_RdArea_ShowsTheMethodAndTheReliabilityOfTheZone()
    {
        var area = Area("a1");
        area.Method = CalculationMethod.RD_34_21_122;
        area.Reliability = LightningProtectionReliability.P0_995;

        var item = CreateLoaded(area).Items.Single();

        Assert.Equal("RD 34.21.122-87", item.MethodText);
        Assert.Equal("Zone A (≥ 0.995)", item.ReliabilityText);
    }

    [Fact]
    public void Refresh_KeepsTheChecksOfTheAreasStillThere()
    {
        var page = CreateLoaded(Area("a1"), Area("a2"), Area("a3"));
        page.Items[0].IsChecked = true;
        page.Items[2].IsChecked = true;
        _repository.Areas.RemoveAt(0);

        page.Refresh();

        Assert.Equal([false, true], page.Items.Select(i => i.IsChecked));
        Assert.Equal(1, page.SelectedCount);
    }

    [Fact]
    public void Refresh_LoadFails_EmptiesTheListAndReportsTheMessage()
    {
        var page = CreateLoaded(Area("a1"));
        _repository.GetAllResult = OperationResult<IReadOnlyList<ProtectionAreaListEntry>>.Fail("Read failed.");

        page.Refresh();

        Assert.Empty(page.Items);
        Assert.Equal("Read failed.", page.StatusMessage);

        _repository.GetAllResult = null;
        page.Refresh();

        Assert.False(page.HasStatus);
    }

    [Fact]
    public void AllChecked_FollowsTheChecks()
    {
        var page = CreateLoaded(Area("a1"), Area("a2"));

        Assert.False(page.AllChecked);

        page.Items[0].IsChecked = true;
        Assert.Null(page.AllChecked);

        page.Items[1].IsChecked = true;
        Assert.True(page.AllChecked);
    }

    [Fact]
    public void AllChecked_Set_ChecksOrClearsEveryArea()
    {
        var page = CreateLoaded(Area("a1"), Area("a2"));

        page.AllChecked = true;
        Assert.All(page.Items, i => Assert.True(i.IsChecked));
        Assert.Equal("Delete selected (2)", page.DeleteText);
        Assert.Equal("2 of 2", page.SelectedOfTotalText);

        page.AllChecked = false;
        Assert.All(page.Items, i => Assert.False(i.IsChecked));
        Assert.Equal("Delete selected", page.DeleteText);
    }

    [Fact]
    public void AllChecked_ClickOnPartlyChecked_ChecksEveryArea()
    {
        var page = CreateLoaded(Area("a1"), Area("a2"));
        page.Items[0].IsChecked = true;

        // the header checkbox sets false when it is clicked in the partly checked state
        page.AllChecked = false;

        Assert.True(page.AllChecked);
    }

    [Fact]
    public void ToggleCommand_TogglesTheRow()
    {
        var page = CreateLoaded(Area("a1"));

        page.ToggleCommand.Execute(page.Items[0]);
        Assert.True(page.Items[0].IsChecked);

        page.ToggleCommand.Execute(page.Items[0]);
        Assert.False(page.Items[0].IsChecked);
    }

    [Fact]
    public void ClearSelectionCommand_ClearsTheChecks()
    {
        var page = CreateLoaded(Area("a1"), Area("a2"));
        Assert.False(page.ClearSelectionCommand.CanExecute(null));
        page.AllChecked = true;
        Assert.True(page.ClearSelectionCommand.CanExecute(null));

        page.ClearSelectionCommand.Execute(null);

        Assert.Equal(0, page.SelectedCount);
        Assert.False(page.HasSelection);
    }

    [Fact]
    public void DeleteCommand_CanExecuteOnlyWithChecks()
    {
        var page = CreateLoaded(Area("a1"));

        Assert.False(page.DeleteCommand.CanExecute(null));

        page.Items[0].IsChecked = true;

        Assert.True(page.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void Delete_Cancelled_DeletesNothing()
    {
        var page = CreateLoaded(Area("a1"));
        page.Items[0].IsChecked = true;

        page.DeleteCommand.Execute(null);

        Assert.Single(_dialogService.AreaDeleteConfirmations);
        Assert.Empty(_repository.Deleted);
        Assert.Single(page.Items);
        Assert.False(page.HasStatus);
    }

    [Fact]
    public void Delete_Confirmed_DeletesOnlyTheCheckedAreas()
    {
        _dialogService.OnConfirmDeleteAreas = _ => true;
        var page = CreateLoaded(Area("a1"), Area("a2"), Area("a3"));
        page.Items[0].IsChecked = true;
        page.Items[2].IsChecked = true;

        page.DeleteCommand.Execute(null);

        Assert.Equal(["a1", "a3"], _dialogService.AreaDeleteConfirmations.Single().AreaIds);
        Assert.Equal(["a1", "a3"], _repository.Deleted.Single());
        Assert.Equal(["a2"], page.Items.Select(i => i.Id));
        Assert.Equal("1 on the drawing", page.Subtitle);
        Assert.Equal("Protection areas deleted: 2.", page.StatusMessage);
    }

    [Fact]
    public void Delete_Fails_ReportsTheMessage()
    {
        _dialogService.OnConfirmDeleteAreas = _ => true;
        _repository.DeleteResult = OperationResult<int>.Fail("Layer is locked.");
        var page = CreateLoaded(Area("a1"));
        page.Items[0].IsChecked = true;

        page.DeleteCommand.Execute(null);

        Assert.Equal("Layer is locked.", page.StatusMessage);
        Assert.True(page.Items[0].IsChecked);
    }
}

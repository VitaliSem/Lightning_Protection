using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.UI.ViewModels.LightningProtectors;
using static LP.UI.Tests.Fakes.FakeLightningProtectorRepository;

namespace LP.UI.Tests.ViewModels;

public class DeleteConfirmationViewModelTests
{
    [Fact]
    public void Message_NamesProtector()
    {
        var confirmation = new DeleteConfirmationViewModel(new LightningProtectorItemViewModel(Entry(4)));

        Assert.Equal(4, confirmation.Number);
        Assert.Equal("Delete lightning protector", confirmation.WindowTitle);
        Assert.Equal("Delete lightning protector #4 MP-4?", confirmation.Message);
    }

    [Fact]
    public void Warning_SaysTheProtectionAreasAreDeletedToo()
    {
        var confirmation = new DeleteConfirmationViewModel(new LightningProtectorItemViewModel(Entry(4)));

        Assert.Equal("The protection areas built with this lightning protector will also be deleted from the drawing.",
            confirmation.Warning);
    }

    [Fact]
    public void Message_WithoutName_ShowsNumberOnly()
    {
        var entry = new LightningProtectorListEntry(new LightningProtectorBlockData(7, "", "", 20, true), new Point3D(0, 0));

        var confirmation = new DeleteConfirmationViewModel(new LightningProtectorItemViewModel(entry));

        Assert.Equal("Delete lightning protector #7?", confirmation.Message);
    }

    [Fact]
    public void ConfirmCommand_RequestsCloseWithTrue()
    {
        var confirmation = new DeleteConfirmationViewModel(new LightningProtectorItemViewModel(Entry(1)));
        bool? closed = null;
        confirmation.CloseRequested += (_, result) => closed = result;

        confirmation.ConfirmCommand.Execute(null);

        Assert.True(closed);
    }
}

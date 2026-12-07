using LP.UI.ViewModels.ProtectionAreas;

namespace LP.UI.Tests.ViewModels;

public class DeleteAreasConfirmationViewModelTests
{
    [Fact]
    public void Texts_AskToDeleteTheSelectedAreas()
    {
        var confirmation = new DeleteAreasConfirmationViewModel(["a1", "a2"]);

        Assert.Equal("Delete protection areas", confirmation.WindowTitle);
        Assert.Equal("Delete the selected protection areas from the drawing?", confirmation.Message);
        Assert.Equal("Lightning protectors are not deleted. The deletion cannot be undone from this window.", confirmation.Hint);
        Assert.Equal(["a1", "a2"], confirmation.AreaIds);
    }

    [Fact]
    public void ConfirmCommand_RequestsCloseWithTrue()
    {
        var confirmation = new DeleteAreasConfirmationViewModel(["a1"]);
        bool? closed = null;
        confirmation.CloseRequested += (_, result) => closed = result;

        confirmation.ConfirmCommand.Execute(null);

        Assert.True(closed);
    }
}

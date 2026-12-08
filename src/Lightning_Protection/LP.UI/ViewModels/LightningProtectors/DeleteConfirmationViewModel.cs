using System.Windows.Input;
using LP.UI.Infrastructure;

namespace LP.UI.ViewModels.LightningProtectors;

public class DeleteConfirmationViewModel : ObservableObject
{
    public DeleteConfirmationViewModel(LightningProtectorItemViewModel item)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
        ConfirmCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true));
    }

    public LightningProtectorItemViewModel Item { get; }

    public int Number => Item.Number;

    public string WindowTitle => "Delete lightning protector";

    public string Message => $"Delete lightning protector {Item.DisplayName}?";

    public string Warning => "The protection areas built with this lightning protector will also be deleted from the drawing.";

    public string Hint => "The deletion cannot be undone from this window.";

    public ICommand ConfirmCommand { get; }

    public event EventHandler<bool>? CloseRequested;
}

using System.Windows.Input;
using LP.UI.Infrastructure;

namespace LP.UI.ViewModels.ProtectionAreas;

public class DeleteAreasConfirmationViewModel : ObservableObject
{
    public DeleteAreasConfirmationViewModel(IReadOnlyList<string> areaIds)
    {
        AreaIds = areaIds ?? throw new ArgumentNullException(nameof(areaIds));
        ConfirmCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true));
    }

    public IReadOnlyList<string> AreaIds { get; }

    public string WindowTitle => "Delete protection areas";

    public string Message => "Delete the selected protection areas from the drawing?";

    public string Hint => "Lightning protectors are not deleted. The deletion cannot be undone from this window.";

    public ICommand ConfirmCommand { get; }

    public event EventHandler<bool>? CloseRequested;
}

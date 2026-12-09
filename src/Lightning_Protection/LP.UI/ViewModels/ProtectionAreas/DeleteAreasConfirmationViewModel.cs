using System.Windows.Input;
using LP.UI.Infrastructure;
using LP.UI.Resources;

namespace LP.UI.ViewModels.ProtectionAreas;

public class DeleteAreasConfirmationViewModel : ObservableObject
{
    public DeleteAreasConfirmationViewModel(IReadOnlyList<string> areaIds)
    {
        AreaIds = areaIds ?? throw new ArgumentNullException(nameof(areaIds));
        ConfirmCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true));
    }

    public IReadOnlyList<string> AreaIds { get; }

    public string WindowTitle => Strings.DeleteAreas_WindowTitle;

    public string Message => Strings.DeleteAreas_Message;

    public string Hint => Strings.DeleteAreas_Hint;

    public ICommand ConfirmCommand { get; }

    public event EventHandler<bool>? CloseRequested;
}

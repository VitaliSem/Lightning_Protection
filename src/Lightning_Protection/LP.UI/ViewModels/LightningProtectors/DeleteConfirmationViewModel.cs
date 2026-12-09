using System.Globalization;
using System.Windows.Input;
using LP.UI.Infrastructure;
using LP.UI.Resources;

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

    public string WindowTitle => Strings.DeleteProtector_WindowTitle;

    public string Message => string.Format(CultureInfo.InvariantCulture, Strings.DeleteProtector_Message, Item.DisplayName);

    public string Warning => Strings.DeleteProtector_Warning;

    public string Hint => Strings.Delete_Hint;

    public ICommand ConfirmCommand { get; }

    public event EventHandler<bool>? CloseRequested;
}

using LP.Core.Enums;
using LP.UI.Infrastructure;

namespace LP.UI.ViewModels.Settings;

// One layer name of the Building tab; the settings page checks it against the other names and sets its error.
public class LayerNameFieldViewModel(BuildingLayer layer, Action changed) : ObservableObject
{
    private string _name = "";
    private string _error = "";

    public BuildingLayer Layer { get; } = layer;

    public string Name
    {
        get => _name;
        set
        {
            if (SetProperty(ref _name, value ?? ""))
                changed();
        }
    }

    public string Error
    {
        get => _error;
        set
        {
            if (SetProperty(ref _error, value ?? ""))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => Error.Length > 0;

    // Shows a saved or default name without marking a change.
    public void Reset(string? name)
    {
        _name = name ?? "";
        OnPropertyChanged(nameof(Name));
    }
}

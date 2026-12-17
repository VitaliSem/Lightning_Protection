using LP.Core.Models.Settings;
using LP.UI.Infrastructure;

namespace LP.UI.ViewModels.Settings;

// One block definition of the chosen source drawing; marked when it is the protector block of the draft.
public class BlockDefinitionItemViewModel(BlockDefinitionInfo definition) : ObservableObject
{
    private bool _isAssigned;

    public BlockDefinitionInfo Definition { get; } = definition;

    public string Name => Definition.Name;

    public string Handle => Definition.Handle;

    public bool IsAssigned
    {
        get => _isAssigned;
        set => SetProperty(ref _isAssigned, value);
    }
}

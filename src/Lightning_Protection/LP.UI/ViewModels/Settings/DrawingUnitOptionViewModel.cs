using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Localization;

namespace LP.UI.ViewModels.Settings;

// A drawing unit offered on the Drawing tab; the settings page outlives a language change, so its texts are read again.
public class DrawingUnitOptionViewModel(DrawingUnitOption option) : ObservableObject
{
    public DrawingUnitOption Option { get; } = option;

    public string Code => Option.Code;

    public string Name => DisplayTexts.DrawingUnitName(Option);

    public string Description => DisplayTexts.DrawingUnitDescription(Option);

    public void OnLanguageChanged() => OnPropertyChanged(string.Empty);

    public override string ToString() => Name;
}

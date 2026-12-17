using System.Globalization;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Resources;

namespace LP.UI.ViewModels.Settings;

// A text style of the active drawing offered on the Drawing tab, shown with its font; the drawing's current one is marked.
public class DrawingTextStyleOptionViewModel(DrawingTextStyle style) : ObservableObject
{
    private bool _isCurrent;

    public string Name { get; } = style.Name ?? "";

    public string Font { get; } = style.Font ?? "";

    public bool IsCurrent
    {
        get => _isCurrent;
        set
        {
            if (SetProperty(ref _isCurrent, value))
                OnPropertyChanged(nameof(DisplayName));
        }
    }

    public string DisplayName
    {
        get
        {
            var name = Font.Length == 0 ? Name : Name + " — " + Font;

            return IsCurrent ? string.Format(CultureInfo.InvariantCulture, "{0} {1}", name, Strings.Settings_TextStyleCurrent) : name;
        }
    }

    public void OnLanguageChanged() => OnPropertyChanged(nameof(DisplayName));

    public override string ToString() => DisplayName;
}

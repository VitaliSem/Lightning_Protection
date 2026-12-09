using System.Windows.Data;
using System.Windows.Markup;

namespace LP.UI.Localization;

// {loc:Loc Key}: the text of Key in Strings, in the current language, updated when the language changes.
[MarkupExtensionReturnType(typeof(string))]
public class LocExtension : MarkupExtension
{
    public LocExtension()
    {
    }

    public LocExtension(string key)
    {
        Key = key;
    }

    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var binding = new Binding($"[{Key}]") { Source = Localizer.Instance, Mode = BindingMode.OneWay };

        return binding.ProvideValue(serviceProvider);
    }
}

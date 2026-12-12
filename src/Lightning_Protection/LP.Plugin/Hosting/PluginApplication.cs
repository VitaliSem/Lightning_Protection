using Autodesk.AutoCAD.Runtime;

[assembly: ExtensionApplication(typeof(LP.Plugin.Hosting.PluginApplication))]

namespace LP.Plugin.Hosting;

// Called by AutoCAD when it loads the plugin, before any command runs.
public class PluginApplication : IExtensionApplication
{
    public void Initialize()
    {
#if !NET8_0_OR_GREATER
        PluginAssemblyResolver.Register();
#endif
    }

    public void Terminate()
    {
    }
}

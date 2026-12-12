using System.IO;
using System.Reflection;

namespace LP.Plugin.Hosting;

/// <summary>
/// Resolves the dependencies shipped next to the plugin when another version of them is asked for. AutoCAD 2024 runs the
/// plugin on .NET Framework with its own acad.exe.config, so the binding redirects the NuGet packages (Microsoft.Data.Sqlite and
/// its System.* polyfills) rely on never apply, while AutoCAD or other plugins may bring other versions of the same assemblies.
/// </summary>
internal static class PluginAssemblyResolver
{
    private static readonly string Folder = Path.GetDirectoryName(typeof(PluginAssemblyResolver).Assembly.Location) ?? "";

    private static int _registered;

    public static void Register()
    {
        if (Interlocked.Exchange(ref _registered, 1) == 0)
            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
    }

    /// <summary>
    /// Gives an assembly of the asked name and public key with the same or a higher version: one already loaded,
    /// otherwise the one in the plugin folder. A lower version is never given, so a real mismatch still fails.
    /// </summary>
    private static Assembly? Resolve(object? sender, ResolveEventArgs args)
    {
        var requested = new AssemblyName(args.Name);

        if (string.IsNullOrEmpty(requested.Name) || requested.Name.EndsWith(".resources", StringComparison.OrdinalIgnoreCase))
            return null;

        var loaded = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && Fits(a.GetName(), requested))
            .OrderByDescending(a => a.GetName().Version)
            .FirstOrDefault();

        if (loaded is not null)
            return loaded;

        var path = Path.Combine(Folder, requested.Name + ".dll");

        return File.Exists(path) && Fits(AssemblyName.GetAssemblyName(path), requested) ? Assembly.LoadFrom(path) : null;
    }

    private static bool Fits(AssemblyName candidate, AssemblyName requested) =>
        string.Equals(candidate.Name, requested.Name, StringComparison.OrdinalIgnoreCase)
        && (requested.Version is null || (candidate.Version is not null && candidate.Version >= requested.Version))
        && SameKey(candidate.GetPublicKeyToken(), requested.GetPublicKeyToken());

    // An unsigned request accepts any key; a signed one only the same token.
    private static bool SameKey(byte[]? candidate, byte[]? requested) =>
        requested is null || requested.Length == 0 || (candidate is not null && candidate.SequenceEqual(requested));
}

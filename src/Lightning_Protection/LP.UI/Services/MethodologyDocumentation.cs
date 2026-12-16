using System.IO;
using System.IO.Compression;
using LP.Core.Enums;
using LP.Core.Models.Base;

namespace LP.UI.Services;

/// <summary>The documents of the calculation methods, embedded from docs/methodologies/&lt;id&gt;/ and saved as a zip archive.</summary>
public static class MethodologyDocumentation
{
    private const string ResourceRoot = @"Methodologies\";

    public static bool IsAvailable(CalculationMethod method) => GetResourceNames(method).Count > 0;

    public static string ArchiveFileName(CalculationMethod method) => (GetFolder(method) ?? method.ToString()) + ".zip";

    /// <summary>
    /// Writes the documents of the method into a zip archive at the path, keeping their folder structure; returns the path,
    /// or the reason the archive could not be written.
    /// </summary>
    public static OperationResult<string> Save(CalculationMethod method, string path)
    {
        var resourceNames = GetResourceNames(method);

        if (resourceNames.Count == 0)
            return OperationResult<string>.Fail($"No documentation for the calculation method {method}.");

        var prefix = GetPrefix(method);
        var assembly = typeof(MethodologyDocumentation).Assembly;

        try
        {
            using var file = File.Create(path);
            using var archive = new ZipArchive(file, ZipArchiveMode.Create);

            foreach (var resourceName in resourceNames)
            {
                var entry = archive.CreateEntry(resourceName.Substring(prefix.Length).Replace('\\', '/'));

                using var source = assembly.GetManifestResourceStream(resourceName)!;
                using var target = entry.Open();
                source.CopyTo(target);
            }
        }
        catch (Exception ex) when
        (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return OperationResult<string>.Fail(ex.Message, ex);
        }

        return OperationResult<string>.Ok(path);
    }

    private static string? GetFolder(CalculationMethod method)
    {
        switch (method)
        {
            case CalculationMethod.SN_4_04_03:
                return "SN_4.04.03-2020";
            case CalculationMethod.SO_153_34_21_122:
                return "SO_153-34.21.122-2003";
            case CalculationMethod.RD_34_21_122:
                return "RD_34.21.122-87";
            default:
                return null;
        }
    }

    private static string GetPrefix(CalculationMethod method) => ResourceRoot + GetFolder(method) + @"\";

    private static List<string> GetResourceNames(CalculationMethod method)
    {
        if (GetFolder(method) == null)
            return [];

        var prefix = GetPrefix(method);

        return typeof(MethodologyDocumentation).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
    }
}

using System;
using System.IO;
using System.Linq;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.Core.Helpers
{
    public static class DatabasePathHelper
    {
        public static string GetUserDatabasePath()
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, DatabaseConstants.Paths.UserFolder, DatabaseConstants.FileNames.Sqlite);
        }

        public static string Resolve(ApplicationSettings settings) =>
            string.IsNullOrWhiteSpace(settings?.DatabasePath) ? GetUserDatabasePath() : settings.DatabasePath;

        public static bool IsUserDatabasePath(string path) =>
            string.Equals(Normalize(path), Normalize(GetUserDatabasePath()), StringComparison.OrdinalIgnoreCase);

        /// <summary>Checks that a path can name a SQLite database file chosen by the user, without touching the file.</summary>
        public static OperationResult<bool> Validate(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return OperationResult<bool>.Fail("The database file path is empty.");

            if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(path))
                return OperationResult<bool>.Fail($"The database file path '{path}' is not a full path.");

            var extension = Path.GetExtension(path);

            if (!DatabaseConstants.FileExtensions.All.Contains(extension, StringComparer.OrdinalIgnoreCase))
                return OperationResult<bool>.Fail(
                    $"The database file '{path}' is not a SQLite file ({string.Join(", ", DatabaseConstants.FileExtensions.All)}).");

            return OperationResult<bool>.Ok(true);
        }

        private static string Normalize(string path)
        {
            try
            {
                return string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path);
            }
            catch (Exception)
            {
                return path;
            }
        }
    }
}

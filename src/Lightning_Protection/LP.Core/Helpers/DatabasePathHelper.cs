using System;
using System.IO;
using LP.Core.Constants;

namespace LP.Core.Helpers
{
    public static class DatabasePathHelper
    {
        public static string GetUserDatabasePath()
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, DatabaseConstants.Paths.UserFolder, DatabaseConstants.FileNames.Sqlite);
        }
    }
}

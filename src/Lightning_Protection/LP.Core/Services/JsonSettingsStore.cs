using System;
using System.Collections.Generic;
using System.IO;
using LP.Core.Constants;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.Core.Services
{
    /// <summary>Settings kept in JSON files: the defaults file of the installation and the user's settings file.</summary>
    public class JsonSettingsStore : ISettingsStore
    {
        private readonly string _defaultsPath;
        private readonly string _userPath;

        public JsonSettingsStore(string defaultsPath, string userPath)
        {
            _defaultsPath = defaultsPath;
            _userPath = userPath;
        }

        public static string GetUserSettingsPath()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, SettingsConstants.Paths.UserFolder, SettingsConstants.FileNames.UserSettings);
        }

        public static string GetDefaultsPath(string assemblyDirectory) =>
            Path.GetFullPath(Path.Combine(assemblyDirectory, SettingsConstants.Paths.DefaultsRelativeToAssembly));

        public OperationResult<ApplicationSettings> LoadDefaults()
        {
            var settings = ApplicationSettings.CreateDefault();
            var warnings = new List<string>();

            Overlay(settings, _defaultsPath, "default settings", warnings);

            return OperationResult<ApplicationSettings>.Ok(settings, JoinWarnings(warnings));
        }

        public OperationResult<ApplicationSettings> Load()
        {
            var settings = ApplicationSettings.CreateDefault();
            var warnings = new List<string>();

            Overlay(settings, _defaultsPath, "default settings", warnings);
            Overlay(settings, _userPath, "user settings", warnings);

            return OperationResult<ApplicationSettings>.Ok(settings, JoinWarnings(warnings));
        }

        public OperationResult<ApplicationSettings> Save(ApplicationSettings settings)
        {
            if (settings == null)
                return OperationResult<ApplicationSettings>.Fail("There are no settings to save.");

            var language = LanguageOption.Find(settings.Language);

            if (language == null)
                return OperationResult<ApplicationSettings>.Fail($"The language '{settings.Language}' is not supported.");

            if (string.IsNullOrWhiteSpace(_userPath))
                return OperationResult<ApplicationSettings>.Fail("The user settings file is not set.");

            try
            {
                var saved = settings.Clone();

                saved.Language = language.Code;

                var dto = new SettingsFileDto
                {
                    SchemaVersion = SettingsConstants.SchemaVersion,
                    General = new GeneralSettingsDto { Language = saved.Language },
                };

                FileHelper.WriteJson(_userPath, dto);

                return OperationResult<ApplicationSettings>.Ok(saved);
            }
            catch (Exception ex)
            {
                return OperationResult<ApplicationSettings>.Fail($"The settings could not be saved to {_userPath}: {ex.Message}", ex);
            }
        }

        private static void Overlay(ApplicationSettings settings, string path, string fileTitle, List<string> warnings)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return;

            if (!FileHelper.TryReadJson<SettingsFileDto>(path, out var dto, out var error))
            {
                warnings.Add($"The {fileTitle} file {path} could not be read ({error}); it is ignored.");
                return;
            }

            var language = dto.General?.Language;

            if (language == null)
                return;

            var option = LanguageOption.Find(language);

            if (option == null)
            {
                warnings.Add($"The {fileTitle} file {path} has an unsupported language '{language}'; it is ignored.");
                return;
            }

            settings.Language = option.Code;
        }

        private static string JoinWarnings(List<string> warnings) => warnings.Count == 0 ? null : string.Join("\n", warnings);
    }
}

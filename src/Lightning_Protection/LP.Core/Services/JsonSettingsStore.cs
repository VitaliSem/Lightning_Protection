using System;
using System.Collections.Generic;
using System.IO;
using LP.Core.Constants;
using LP.Core.Enums;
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

            var layers = LayerNameHelper.Validate(settings);

            if (!layers.IsSuccess)
                return OperationResult<ApplicationSettings>.Fail(layers.Message);

            var blockNameError = BlockNameHelper.Check(settings.ProtectorBlockName);

            if (blockNameError != BlockNameError.None)
                return OperationResult<ApplicationSettings>.Fail(
                    $"The protector block name '{settings.ProtectorBlockName}' is not valid: {BlockNameHelper.Describe(blockNameError)}.");

            if (settings.BlockSource != null)
            {
                var source = BlockSourceHelper.Validate(settings.BlockSource);

                if (!source.IsSuccess)
                    return OperationResult<ApplicationSettings>.Fail(source.Message);
            }

            var databasePath = string.IsNullOrWhiteSpace(settings.DatabasePath) ? null : settings.DatabasePath;

            if (databasePath != null)
            {
                var database = DatabasePathHelper.Validate(databasePath);

                if (!database.IsSuccess)
                    return OperationResult<ApplicationSettings>.Fail(database.Message);
            }

            if (string.IsNullOrWhiteSpace(_userPath))
                return OperationResult<ApplicationSettings>.Fail("The user settings file is not set.");

            try
            {
                var saved = settings.Clone();

                saved.Language = language.Code;
                saved.DatabasePath = databasePath;

                var dto = new SettingsFileDto
                {
                    SchemaVersion = SettingsConstants.SchemaVersion,
                    General = new GeneralSettingsDto { Language = saved.Language },
                    Building = new BuildingSettingsDto
                    {
                        ActiveProtectorsLayer = saved.ActiveProtectorsLayer,
                        InactiveProtectorsLayer = saved.InactiveProtectorsLayer,
                        ProtectionAreasLayer = saved.ProtectionAreasLayer,
                        ProtectionAreaLabelsLayer = saved.ProtectionAreaLabelsLayer,
                        ProtectorBlockName = saved.ProtectorBlockName,
                        BlockSource = saved.BlockSource == null ? null : new BlockSourceDto
                        {
                            DrawingPath = saved.BlockSource.DrawingPath,
                            BlockName = saved.BlockSource.BlockName,
                            Handle = saved.BlockSource.Handle,
                        },
                    },
                    Database = databasePath == null ? null : new DatabaseSettingsDto { Path = databasePath },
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

            OverlayLanguage(settings, dto.General?.Language, path, fileTitle, warnings);
            OverlayLayers(settings, dto.Building, path, fileTitle, warnings);
            OverlayProtectorBlock(settings, dto.Building, path, fileTitle, warnings);
            OverlayDatabase(settings, dto.Database?.Path, path, fileTitle, warnings);
        }

        private static void OverlayDatabase(ApplicationSettings settings, string databasePath, string path, string fileTitle, List<string> warnings)
        {
            if (databasePath == null)
                return;

            var check = DatabasePathHelper.Validate(databasePath);

            if (!check.IsSuccess)
            {
                warnings.Add($"The {fileTitle} file {path} has an invalid database path ({check.Message}); it is ignored.");
                return;
            }

            settings.DatabasePath = databasePath;
        }

        private static void OverlayLanguage(ApplicationSettings settings, string language, string path, string fileTitle, List<string> warnings)
        {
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

        private static void OverlayLayers(ApplicationSettings settings, BuildingSettingsDto building, string path, string fileTitle, List<string> warnings)
        {
            if (building == null)
                return;

            var names = new Dictionary<BuildingLayer, string>
            {
                [BuildingLayer.ActiveProtectors] = building.ActiveProtectorsLayer,
                [BuildingLayer.InactiveProtectors] = building.InactiveProtectorsLayer,
                [BuildingLayer.ProtectionAreas] = building.ProtectionAreasLayer,
                [BuildingLayer.ProtectionAreaLabels] = building.ProtectionAreaLabelsLayer,
            };

            var previous = settings.GetLayers();

            foreach (var name in names)
            {
                if (name.Value == null)
                    continue;

                var error = LayerNameHelper.Check(name.Value);

                if (error != LayerNameError.None)
                {
                    warnings.Add($"The {fileTitle} file {path} has an invalid layer name '{name.Value}' ({LayerNameHelper.Describe(error)}); it is ignored.");
                    continue;
                }

                settings.SetLayer(name.Key, name.Value);
            }

            if (LayerNameHelper.FindDuplicates(settings.GetLayers()).Count == 0)
                return;

            warnings.Add($"The {fileTitle} file {path} gives one layer name to several layers; its layer names are ignored.");

            foreach (var layer in previous)
                settings.SetLayer(layer.Key, layer.Value);
        }

        private static void OverlayProtectorBlock(ApplicationSettings settings, BuildingSettingsDto building, string path, string fileTitle, List<string> warnings)
        {
            if (building == null)
                return;

            if (building.ProtectorBlockName != null)
            {
                var error = BlockNameHelper.Check(building.ProtectorBlockName);

                if (error == BlockNameError.None)
                    settings.ProtectorBlockName = building.ProtectorBlockName;
                else
                    warnings.Add($"The {fileTitle} file {path} has an invalid protector block name '{building.ProtectorBlockName}' ({BlockNameHelper.Describe(error)}); it is ignored.");
            }

            if (building.BlockSource == null)
                return;

            var source = new BlockSource
            {
                DrawingPath = building.BlockSource.DrawingPath,
                BlockName = building.BlockSource.BlockName,
                Handle = building.BlockSource.Handle,
            };

            var check = BlockSourceHelper.Validate(source);

            if (!check.IsSuccess)
            {
                warnings.Add($"The {fileTitle} file {path} has an invalid protector block source ({check.Message}); it is ignored.");
                return;
            }

            settings.BlockSource = source;
        }

        private static string JoinWarnings(List<string> warnings) => warnings.Count == 0 ? null : string.Join("\n", warnings);
    }
}

using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.UI.Tests.Fakes;

internal class FakeSettingsStore : ISettingsStore
{
    public OperationResult<ApplicationSettings> LoadResult { get; set; } =
        OperationResult<ApplicationSettings>.Ok(new ApplicationSettings { Language = LanguageOption.EnglishCode });

    public OperationResult<ApplicationSettings> DefaultsResult { get; set; } =
        OperationResult<ApplicationSettings>.Ok(ApplicationSettings.CreateDefault());

    // Null saves the settings as given.
    public OperationResult<ApplicationSettings>? SaveResult { get; set; }

    public List<ApplicationSettings> Saved { get; } = [];

    public OperationResult<ApplicationSettings> LoadDefaults() => DefaultsResult;

    public OperationResult<ApplicationSettings> Load() => LoadResult;

    public OperationResult<ApplicationSettings> Save(ApplicationSettings settings)
    {
        if (SaveResult is not null)
            return SaveResult;

        Saved.Add(settings.Clone());
        return OperationResult<ApplicationSettings>.Ok(settings.Clone());
    }
}

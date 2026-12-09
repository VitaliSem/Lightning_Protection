using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.Core.Interfaces
{
    /// <summary>Application settings: machine defaults overridden by the user's own values.</summary>
    public interface ISettingsStore
    {
        /// <summary>Returns the default settings; the message, when set, warns about values that could not be read.</summary>
        OperationResult<ApplicationSettings> LoadDefaults();

        /// <summary>Returns the user's settings over the defaults; the message, when set, warns about values that could not be read.</summary>
        OperationResult<ApplicationSettings> Load();

        /// <summary>Validates the settings and saves them as the user's settings.</summary>
        OperationResult<ApplicationSettings> Save(ApplicationSettings settings);
    }
}

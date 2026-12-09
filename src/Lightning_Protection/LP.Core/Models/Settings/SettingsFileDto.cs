using System.Runtime.Serialization;

namespace LP.Core.Models.Settings
{
    [DataContract]
    public class SettingsFileDto
    {
        [DataMember(Name = "schemaVersion", Order = 0, EmitDefaultValue = false)]
        public int? SchemaVersion { get; set; }

        [DataMember(Name = "general", Order = 1, EmitDefaultValue = false)]
        public GeneralSettingsDto General { get; set; }
    }

    [DataContract]
    public class GeneralSettingsDto
    {
        [DataMember(Name = "language", Order = 0, EmitDefaultValue = false)]
        public string Language { get; set; }
    }
}

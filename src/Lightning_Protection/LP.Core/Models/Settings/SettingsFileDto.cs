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

        [DataMember(Name = "building", Order = 2, EmitDefaultValue = false)]
        public BuildingSettingsDto Building { get; set; }

        [DataMember(Name = "database", Order = 3, EmitDefaultValue = false)]
        public DatabaseSettingsDto Database { get; set; }
    }

    [DataContract]
    public class GeneralSettingsDto
    {
        [DataMember(Name = "language", Order = 0, EmitDefaultValue = false)]
        public string Language { get; set; }
    }

    [DataContract]
    public class BuildingSettingsDto
    {
        [DataMember(Name = "activeProtectorsLayer", Order = 0, EmitDefaultValue = false)]
        public string ActiveProtectorsLayer { get; set; }

        [DataMember(Name = "inactiveProtectorsLayer", Order = 1, EmitDefaultValue = false)]
        public string InactiveProtectorsLayer { get; set; }

        [DataMember(Name = "protectionAreasLayer", Order = 2, EmitDefaultValue = false)]
        public string ProtectionAreasLayer { get; set; }

        [DataMember(Name = "protectionAreaLabelsLayer", Order = 3, EmitDefaultValue = false)]
        public string ProtectionAreaLabelsLayer { get; set; }
    }

    [DataContract]
    public class DatabaseSettingsDto
    {
        [DataMember(Name = "path", Order = 0, EmitDefaultValue = false)]
        public string Path { get; set; }
    }
}

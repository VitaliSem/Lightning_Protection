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

        [DataMember(Name = "protectorBlockName", Order = 4, EmitDefaultValue = false)]
        public string ProtectorBlockName { get; set; }

        [DataMember(Name = "blockSource", Order = 5, EmitDefaultValue = false)]
        public BlockSourceDto BlockSource { get; set; }
    }

    [DataContract]
    public class BlockSourceDto
    {
        [DataMember(Name = "drawingPath", Order = 0, EmitDefaultValue = false)]
        public string DrawingPath { get; set; }

        [DataMember(Name = "blockName", Order = 1, EmitDefaultValue = false)]
        public string BlockName { get; set; }

        [DataMember(Name = "handle", Order = 2, EmitDefaultValue = false)]
        public string Handle { get; set; }
    }

    [DataContract]
    public class DatabaseSettingsDto
    {
        [DataMember(Name = "path", Order = 0, EmitDefaultValue = false)]
        public string Path { get; set; }
    }
}

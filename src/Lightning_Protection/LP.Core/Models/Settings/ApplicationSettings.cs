using System;
using System.Collections.Generic;
using LP.Core.Constants;
using LP.Core.Enums;

namespace LP.Core.Models.Settings
{
    public class ApplicationSettings
    {
        public string Language { get; set; }
        public string ActiveProtectorsLayer { get; set; } = LayerConstants.ActiveProtectors;
        public string InactiveProtectorsLayer { get; set; } = LayerConstants.InactiveProtectors;
        public string ProtectionAreasLayer { get; set; } = LayerConstants.ProtectionAreas;
        public string ProtectionAreaLabelsLayer { get; set; } = LayerConstants.ProtectionAreaLabels;
        public string DatabasePath { get; set; }

        public static ApplicationSettings CreateDefault()
        {
            return new ApplicationSettings
            {
                Language = LanguageOption.RussianCode,
            };
        }

        public ApplicationSettings Clone()
        {
            return (ApplicationSettings)MemberwiseClone();
        }

        public string GetLayer(BuildingLayer layer)
        {
            switch (layer)
            {
                case BuildingLayer.ActiveProtectors: return ActiveProtectorsLayer;
                case BuildingLayer.InactiveProtectors: return InactiveProtectorsLayer;
                case BuildingLayer.ProtectionAreas: return ProtectionAreasLayer;
                case BuildingLayer.ProtectionAreaLabels: return ProtectionAreaLabelsLayer;
                default: return null;
            }
        }

        public void SetLayer(BuildingLayer layer, string name)
        {
            switch (layer)
            {
                case BuildingLayer.ActiveProtectors: ActiveProtectorsLayer = name; break;
                case BuildingLayer.InactiveProtectors: InactiveProtectorsLayer = name; break;
                case BuildingLayer.ProtectionAreas: ProtectionAreasLayer = name; break;
                case BuildingLayer.ProtectionAreaLabels: ProtectionAreaLabelsLayer = name; break;
            }
        }

        public IReadOnlyDictionary<BuildingLayer, string> GetLayers()
        {
            return new Dictionary<BuildingLayer, string>
            {
                [BuildingLayer.ActiveProtectors] = ActiveProtectorsLayer,
                [BuildingLayer.InactiveProtectors] = InactiveProtectorsLayer,
                [BuildingLayer.ProtectionAreas] = ProtectionAreasLayer,
                [BuildingLayer.ProtectionAreaLabels] = ProtectionAreaLabelsLayer,
            };
        }

        public override bool Equals(object obj)
        {
            return obj is ApplicationSettings other
                && string.Equals(Language, other.Language)
                && string.Equals(ActiveProtectorsLayer, other.ActiveProtectorsLayer)
                && string.Equals(InactiveProtectorsLayer, other.InactiveProtectorsLayer)
                && string.Equals(ProtectionAreasLayer, other.ProtectionAreasLayer)
                && string.Equals(ProtectionAreaLabelsLayer, other.ProtectionAreaLabelsLayer)
                && string.Equals(DatabasePath, other.DatabasePath, StringComparison.OrdinalIgnoreCase);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;

                foreach (var value in new[]
                {
                    Language,
                    ActiveProtectorsLayer,
                    InactiveProtectorsLayer,
                    ProtectionAreasLayer,
                    ProtectionAreaLabelsLayer
                })
                    hash = hash * 31 + (value == null ? 0 : value.GetHashCode());

                hash = hash * 31 + (DatabasePath == null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(DatabasePath));

                return hash;
            }
        }
    }
}

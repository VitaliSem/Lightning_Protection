namespace LP.Core.Constants
{
    public static class LayerConstants
    {
        // Default layer names; the names in use come from the Building section of the application settings.
        public const string ActiveProtectors = "LP_RODS";
        public const string InactiveProtectors = "LP_RODS_INACTIVE";
        public const string ProtectionAreas = "LP_ZONES";
        public const string ProtectionAreaLabels = "LP_ZONE_LABELS";

        // Layer name rules of AutoCAD.
        public const int MaxNameLength = 255;
        public const string InvalidNameCharacters = "<>/\\\":;?*|,=`";

        public const string DefaultLayerName = "0";

        // Layers of AutoCAD itself, which cannot be renamed.
        public static readonly string[] ReservedNames = { DefaultLayerName, "Defpoints" };
    }
}

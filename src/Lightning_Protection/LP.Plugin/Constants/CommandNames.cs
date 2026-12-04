namespace LP.Plugin.Constants;

public static class CommandNames
{
    public static class LightningProtector
    {
        public const string Insert = "lightning_protector_insert";
        public const string Edit = "lightning_protector_edit";
        public const string ToggleActive = "lightning_protector_toggle_active";
        public const string Delete = "lightning_protector_delete";
        public const string Focus = "lightning_protector_focus";
    }

    public static class ProtectionArea
    {
        public const string SingleRod = "lightning_protection_area_single_rod";
        public const string SingleWire = "lightning_protection_area_single_wire";
        public const string DoubleRod = "lightning_protection_area_double_rod";
        public const string Combined = "lightning_protection_area_combined";
    }

    public static class UserInterface
    {
        public const string Show = "lightning_protection_ui";
    }
}

namespace LP.Plugin.Constants;

public static class PromptConstants
{
    public static class LightningProtectors
    {
        public const string InsertionPoint = "\nInsertion point: ";

        public const string CatalogInsertionPoint = "\nInsertion point <Esc to finish>: ";

        public const string BaseHeight = "\nBase height, m <none>: ";

        public const string Number = "\nLightning protector number: ";

        public const string Select = "\nSelect a lightning protector: ";

        public const string SelectRejected = "\nThe object is not a block; select a lightning protector.";

        public const string SelectSeveral = "\nSelect lightning protectors (inactive ones are left out): ";

        public const string Inserted = "\nLightning protector #{0} inserted.";

        public const string Updated = "\nLightning protector #{0} updated.";

        public const string Activated = "\nLightning protector #{0} is now active.";

        public const string Deactivated = "\nLightning protector #{0} is now inactive.";

        public const string Deleted = "\nLightning protector #{0} deleted.";

        public const string DeleteCancelled = "\nLightning protector #{0} was not deleted.";

        public const string AreasDeleted = "\nProtection areas deleted: {0}.";
    }

    public static class ProtectionAreas
    {
        public const string Number = "\nLightning protector number: ";

        public const string Built = "\nProtection area of lightning protector #{0} at hx = {1:0.##} m: rx = {2:0.##} m (Pз = {3:0.000}, {4}).";

        public const string Removed = "\nRemoved {0} previous protection area(s) of lightning protector #{1}.";

        public const string BuiltInWindow = "Protection area of lightning protector #{0} built at hx = {1:0.##} m (Pз = {2:0.000}, {3}).";

        public const string FirstSuspensionPoint = "\nFirst suspension point (lightning protector) number: ";

        public const string SecondSuspensionPoint = "\nSecond suspension point (lightning protector) number: ";

        public const string SameSuspensionPoints = "\nThe wire needs two different suspension points; #{0} was given twice.";

        public const string RemovedWire = "\nRemoved {0} previous protection area(s) of the wire #{1} – #{2}.";

        public const string FirstRod = "\nFirst rod (lightning protector) number: ";

        public const string SecondRod = "\nSecond rod (lightning protector) number: ";

        public const string SameRods = "\nThe double rod needs two different lightning protectors; #{0} was given twice.";

        public const string RemovedDoubleRod = "\nRemoved {0} previous protection area(s) of the double rod #{1} – #{2}.";

        public const string BuiltSpan = "\nProtection area of {0} #{1} – #{2} at hx = {3:0.##} m: rx1 = {4:0.##} m, rx2 = {5:0.##} m (Pз = {6:0.000}, {7}).";

        public const string BuiltSpanInWindow = "Protection area of {0} #{1} – #{2} built at hx = {3:0.##} m (Pз = {4:0.000}, {5}).";

        public const string WireSubject = "the wire";

        public const string DoubleRodSubject = "the double rod";

        public const string BuiltCombined = "\nCombined protection area of lightning protectors {0} at hx = {1:0.##} m: {2} double rod(s), {3} boundary outline(s) (Pз = {4:0.000}, {5}).";

        public const string RemovedCombined = "\nRemoved {0} previous combined protection area(s) of these lightning protectors.";

        public const string Unpaired = "\nLightning protector(s) {0} work as a double rod with none of the listed protectors and are left out of the combined area.";

        public const string BeyondLmax = "\n{0} pair(s) of the listed protectors are farther apart than Lmax and do not work as a double rod.";

        public const string SkippedPair = "\nLeft out pair {0}";
    }
}

namespace LP.Core.Models.Settings
{
    // The decimal places of the drawing's linear units (LUPREC) the application supports.
    public static class DrawingPrecision
    {
        public const int Min = 0;
        public const int Max = 6;

        public static bool IsSupported(int precision) => precision >= Min && precision <= Max;
    }
}

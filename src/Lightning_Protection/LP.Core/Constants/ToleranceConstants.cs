namespace LP.Core.Constants
{
    public static class ToleranceConstants
    {
        // geometric comparisons in metres: coincident points, parallel directions, a radius against half its chord
        public const double Geometry = 1e-9;

        // lengths shown to the centimetre: closer than half a centimetre they read the same
        public const double DisplayedLength = 0.005;
    }
}

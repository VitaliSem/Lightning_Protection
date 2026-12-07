using LP.Core.Models.Base;
using LP.Core.Models.ProtectionAreas;

namespace LP.Core.Interfaces
{
    /// <summary>Protection areas of the source, built from the UI.</summary>
    public interface IProtectionAreaRepository
    {
        /// <summary>Returns how many single-rod protection areas the lightning protector with the given number has.</summary>
        OperationResult<int> CountSingleRodAreas(int number);

        /// <summary>Builds the single-rod protection area of a lightning protector; returns the text describing the outcome.</summary>
        OperationResult<string> BuildSingleRod(SingleRodProtectionAreaBuildDto dto);

        /// <summary>Returns how many double-rod protection areas the two lightning protectors with the given numbers have.</summary>
        OperationResult<int> CountDoubleRodAreas(int number1, int number2);

        /// <summary>Builds the double-rod protection area of two lightning protectors; returns the text describing the outcome.</summary>
        OperationResult<string> BuildDoubleRod(DoubleRodProtectionAreaBuildDto dto);
    }
}

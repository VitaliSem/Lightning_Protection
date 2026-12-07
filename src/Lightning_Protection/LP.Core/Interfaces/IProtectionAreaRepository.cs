using System.Collections.Generic;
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

        /// <summary>Returns how many single-wire protection areas the wire between the two lightning protectors with the given numbers has.</summary>
        OperationResult<int> CountSingleWireAreas(int number1, int number2);

        /// <summary>Builds the single-wire protection area of the wire between two lightning protectors; returns the text describing the outcome.</summary>
        OperationResult<string> BuildSingleWire(SingleWireProtectionAreaBuildDto dto);

        /// <summary>Returns the horizontal distance in metres between the two lightning protectors with the given numbers.</summary>
        OperationResult<double> GetSpanLength(int number1, int number2);

        /// <summary>Returns how many combined protection areas are linked to exactly the lightning protectors with the given numbers.</summary>
        OperationResult<int> CountCombinedAreas(IReadOnlyList<int> numbers);

        /// <summary>Builds one combined protection area of several lightning protectors; returns the text describing the outcome.</summary>
        OperationResult<string> BuildCombined(CombinedProtectionAreaBuildDto dto);

        /// <summary>Returns every protection area built in the source, one entry per build.</summary>
        OperationResult<IReadOnlyList<ProtectionAreaListEntry>> GetAll();

        /// <summary>Deletes the protection areas with the given identifiers; returns how many areas were deleted.</summary>
        OperationResult<int> Delete(IReadOnlyList<string> areaIds);
    }
}

using System;
using System.Collections.Generic;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Models.LightningProtectors.Block;

namespace LP.Core.Interfaces
{
    /// <summary>Source of the lightning protectors shown in the UI.</summary>
    public interface ILightningProtectorRepository
    {
        string SourceName { get; }

        /// <summary>Returns the lightning protectors of the source, ordered by number.</summary>
        OperationResult<IReadOnlyList<LightningProtectorListEntry>> GetAll();

        /// <summary>Shows the lightning protector with the given number; the message describes the outcome.</summary>
        OperationResult<string> Focus(int number);

        /// <summary>Adds a new lightning protector; returns the data of the added protector.</summary>
        OperationResult<LightningProtectorBlockData> Insert(LightningProtectorInsertDto dto);

        /// <summary>
        /// Lets the user place copies of a catalog lightning protector one after another, each at a picked position
        /// with its own base height, until the user cancels; returns the numbers of the inserted protectors.
        /// </summary>
        OperationResult<IReadOnlyList<int>> InsertRepeatedly(LightningProtectorCatalogInsertDto dto);

        /// <summary>
        /// Changes the values of the lightning protector with the given number and, on request, deletes the protection areas
        /// it takes part in; returns its new data and how many areas were deleted.
        /// </summary>
        OperationResult<LightningProtectorUpdateResult> Update(int number, LightningProtectorBlockUpdateDto dto, bool removeProtectionAreas);

        /// <summary>Links the lightning protector with the given number to the database record with the given id.</summary>
        OperationResult<bool> Link(int number, Guid recordId);

        /// <summary>
        /// Gives every lightning protector linked to the database record, except the one with the given number, the values
        /// of that record and, on request, deletes the protection areas they take part in; returns how many protectors
        /// were updated and how many areas were deleted.
        /// </summary>
        OperationResult<LightningProtectorRecordSyncResult> UpdateFromRecord(LightningProtectorRecord record, int exceptNumber, bool removeProtectionAreas);

        /// <summary>Deletes the lightning protector with the given number and the protection areas it takes part in; returns how many areas were deleted.</summary>
        OperationResult<int> Delete(int number);

        /// <summary>Switches the lightning protector with the given number between active and inactive; returns its new status.</summary>
        OperationResult<bool> ToggleActive(int number);

        /// <summary>Lets the user pick a position on the source; fails when no position is picked.</summary>
        OperationResult<Point3D> PickPosition();

        /// <summary>Lets the user pick a lightning protector on the source; returns its number, fails when none is picked.</summary>
        OperationResult<int> PickProtector();

        /// <summary>Lets the user select several lightning protectors on the source; returns their numbers, fails when none is selected.</summary>
        OperationResult<List<int>> PickProtectors();
    }
}

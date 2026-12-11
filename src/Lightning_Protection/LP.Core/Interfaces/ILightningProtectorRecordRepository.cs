using System;
using System.Collections.Generic;
using LP.Core.Models.Base;
using LP.Core.Models.Database;

namespace LP.Core.Interfaces
{
    /// <summary>Lightning protector records of the application database.</summary>
    public interface ILightningProtectorRecordRepository
    {
        /// <summary>Validates the values and stores them as a new record with a new id and creation time.</summary>
        OperationResult<LightningProtectorRecord> Create(LightningProtectorRecordDto dto);

        /// <summary>Validates the values and replaces those of an existing record, keeping its id and creation time.</summary>
        OperationResult<LightningProtectorRecord> Update(Guid id, LightningProtectorRecordDto dto);

        OperationResult<bool> Delete(Guid id);

        OperationResult<IReadOnlyList<LightningProtectorRecord>> GetAll();

        OperationResult<int> Count();
    }
}

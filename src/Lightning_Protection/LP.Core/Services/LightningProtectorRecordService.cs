using System;
using System.Globalization;
using LP.Core.Models.Base;
using LP.Core.Models.Database;

namespace LP.Core.Services
{
    /// <summary>
    /// Data rules of the lightning protector records of the database; the text limits are those of the protector block.
    /// </summary>
    public static class LightningProtectorRecordService
    {
        public const int MaxTitleLength = LightningProtectorBlockService.MaxTitleLength;
        public const int MaxTypeLength = LightningProtectorBlockService.MaxTypeLength;
        public const int MaxDescriptionLength = LightningProtectorBlockService.MaxDescriptionLength;
        public const double MaxHeightM = LightningProtectorBlockService.MaxProtectorHeight;

        /// <summary>
        /// Validates the values of a record and returns them trimmed, a blank description as none.
        /// </summary>
        public static OperationResult<LightningProtectorRecordDto> Validate(LightningProtectorRecordDto dto)
        {
            try
            {
                if (dto == null)
                    return OperationResult<LightningProtectorRecordDto>.Fail("No lightning protector values are given.");

                var normalized = new LightningProtectorRecordDto
                {
                    Title = (dto.Title ?? string.Empty).Trim(),
                    Type = (dto.Type ?? string.Empty).Trim(),
                    HeightM = dto.HeightM,
                    Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim()
                };

                if (normalized.Title.Length == 0)
                    return OperationResult<LightningProtectorRecordDto>.Fail("Title must not be empty.");

                if (normalized.Type.Length == 0)
                    return OperationResult<LightningProtectorRecordDto>.Fail("Type must not be empty.");

                if (double.IsNaN(normalized.HeightM) || double.IsInfinity(normalized.HeightM))
                    return OperationResult<LightningProtectorRecordDto>.Fail("Protector height must be a finite number.");

                if (normalized.HeightM <= 0)
                    return OperationResult<LightningProtectorRecordDto>.Fail("Protector height must be greater than zero.");

                if (normalized.HeightM > MaxHeightM)
                    return OperationResult<LightningProtectorRecordDto>.Fail(string.Format(CultureInfo.InvariantCulture,
                        "Protector height exceeds maximum supported value of {0} m.", MaxHeightM));

                var error = LightningProtectorBlockService.ValidateTextLength(normalized.Title, MaxTitleLength, "Title")
                    ?? LightningProtectorBlockService.ValidateTextLength(normalized.Type, MaxTypeLength, "Type")
                    ?? LightningProtectorBlockService.ValidateTextLength(normalized.Description, MaxDescriptionLength, "Description");

                return error != null
                    ? OperationResult<LightningProtectorRecordDto>.Fail(error)
                    : OperationResult<LightningProtectorRecordDto>.Ok(normalized);
            }
            catch (Exception ex)
            {
                return OperationResult<LightningProtectorRecordDto>.Fail($"Error validating lightning protector: {ex.Message}", ex);
            }
        }
    }
}

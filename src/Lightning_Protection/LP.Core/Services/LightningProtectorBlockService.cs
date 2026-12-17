using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LP.Core.Constants;
using LP.Core.Helpers;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Models.LightningProtectors.Block;

namespace LP.Core.Services
{
    /// <summary>
    /// Data rules of the lightning protector block: numbering, height validation and attribute values.
    /// </summary>
    public static class LightningProtectorBlockService
    {
        public const double MaxProtectorHeight = 600;

        public const int MaxNameLength = 100;
        public const int MaxTitleLength = 100;
        public const int MaxTypeLength = 100;
        public const int MaxDescriptionLength = 500;

        /// <summary>
        /// Returns an error message when the trimmed text is longer than maxLength characters, otherwise null.
        /// </summary>
        public static string ValidateTextLength(string value, int maxLength, string fieldName)
        {
            int length = (value ?? string.Empty).Trim().Length;

            return length > maxLength
                ? string.Format(CultureInfo.InvariantCulture, "{0} must not exceed {1} characters (entered {2}).", fieldName, maxLength, length)
                : null;
        }

        /// <summary>Validates the input and builds the data of a new lightning protector block.</summary>
        public static OperationResult<LightningProtectorBlockData> Create(LightningProtectorBlockCreateDto dto)
        {
            try
            {
                if (dto == null)
                    return OperationResult<LightningProtectorBlockData>.Fail("Protector data cannot be null.");

                var data = new LightningProtectorBlockData(
                    ProtectorNumberHelper.GetNextNumber(dto.ExistingNumbers),
                    AttributeValueHelper.Clean(dto.Name),
                    AttributeValueHelper.Clean(dto.Type),
                    dto.HeightM,
                    true,
                    dto.BaseHeightM,
                    AttributeValueHelper.Clean(dto.Description),
                    AttributeValueHelper.Clean(dto.Title),
                    AttributeValueHelper.Clean(dto.DbIdentifier));

                string error = Validate(data);

                return error == null
                    ? OperationResult<LightningProtectorBlockData>.Ok(data)
                    : OperationResult<LightningProtectorBlockData>.Fail(error);
            }
            catch (Exception ex)
            {
                return OperationResult<LightningProtectorBlockData>.Fail("An unexpected error occurred while creating the protector data.", ex);
            }
        }

        /// <summary>Validates the new values and builds the data of an existing lightning protector block, keeping its number.</summary>
        public static OperationResult<LightningProtectorBlockData> Update(LightningProtectorBlockData current, LightningProtectorBlockUpdateDto dto)
        {
            try
            {
                if (current == null)
                    return OperationResult<LightningProtectorBlockData>.Fail("Current protector data cannot be null.");

                if (dto == null)
                    return OperationResult<LightningProtectorBlockData>.Fail("Protector data cannot be null.");

                var data = new LightningProtectorBlockData(
                    current.Number,
                    AttributeValueHelper.Clean(dto.Name),
                    AttributeValueHelper.Clean(dto.Type),
                    dto.HeightM,
                    dto.IsActive,
                    dto.BaseHeightM,
                    AttributeValueHelper.Clean(dto.Description),
                    AttributeValueHelper.Clean(dto.Title),
                    current.DbIdentifier);

                string error = Validate(data);

                return error == null
                    ? OperationResult<LightningProtectorBlockData>.Ok(data)
                    : OperationResult<LightningProtectorBlockData>.Fail(error);
            }
            catch (Exception ex)
            {
                return OperationResult<LightningProtectorBlockData>.Fail("An unexpected error occurred while updating the protector data.", ex);
            }
        }

        /// <summary>
        /// Builds the data of a lightning protector linked to a database record with the values of that record,
        /// keeping the values that belong to the protector itself.
        /// </summary>
        public static OperationResult<LightningProtectorBlockData> ApplyRecord(LightningProtectorBlockData current, LightningProtectorRecord record)
        {
            if (current == null)
                return OperationResult<LightningProtectorBlockData>.Fail("Current protector data cannot be null.");

            if (record == null)
                return OperationResult<LightningProtectorBlockData>.Fail("The database record cannot be null.");

            return Update(current, new LightningProtectorBlockUpdateDto
            {
                Name = current.Name,
                Title = record.Title,
                Type = record.Type,
                HeightM = record.HeightM,
                BaseHeightM = current.BaseHeightM,
                Description = record.Description,
                IsActive = current.IsActive,
            });
        }

        /// <summary>Tells whether the protector is linked to the database record with the given id.</summary>
        public static bool IsLinkedTo(LightningProtectorBlockData data, Guid recordId) =>
            data != null && Guid.TryParse(data.DbIdentifier, out var id) && id == recordId;

        /// <summary>Restores the protector data from the attribute values of a block reference.</summary>
        public static OperationResult<LightningProtectorBlockData> FromAttributeValues(IDictionary<string, string> values)
        {
            try
            {
                if (values == null)
                    return OperationResult<LightningProtectorBlockData>.Fail("Attribute values cannot be null.");

                var lookup = new Dictionary<string, string>(values, StringComparer.OrdinalIgnoreCase);

                if (!AttributeValueHelper.TryParseNumber(AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.Number), out int number))
                    return OperationResult<LightningProtectorBlockData>.Fail("The protector number attribute is missing or invalid.");

                if (!TryParseMeters(AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.HeightM), LightningProtectorAttributes.HeightPrefix, out double? heightM) || !heightM.HasValue)
                    return OperationResult<LightningProtectorBlockData>.Fail(
                        string.Format(CultureInfo.InvariantCulture, "The height attribute of protector #{0} is missing or invalid.", number));

                if (!TryParseMeters(AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.BaseHeightM), LightningProtectorAttributes.BaseHeightPrefix, out double? baseHeightM))
                    return OperationResult<LightningProtectorBlockData>.Fail(
                        string.Format(CultureInfo.InvariantCulture, "The base height attribute of protector #{0} is invalid.", number));

                bool isActive = !string.Equals(AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.IsActive).Trim(), "false", StringComparison.OrdinalIgnoreCase);

                var data = new LightningProtectorBlockData(
                    number,
                    AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.Name),
                    AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.Type),
                    heightM.Value,
                    isActive,
                    baseHeightM,
                    AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.Description),
                    AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.Title),
                    AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.DbIdentifier));

                return OperationResult<LightningProtectorBlockData>.Ok(data);
            }
            catch (Exception ex)
            {
                return OperationResult<LightningProtectorBlockData>.Fail("An unexpected error occurred while reading the protector data.", ex);
            }
        }

        /// <summary>
        /// Returns the opposite of the active status stored in the attribute values of a block reference;
        /// a blank status counts as inactive. Fails when the status attribute is missing or cannot be interpreted.
        /// </summary>
        public static OperationResult<bool> ToggleActive(IDictionary<string, string> values)
        {
            try
            {
                if (values == null)
                    return OperationResult<bool>.Fail("Attribute values cannot be null.");

                var lookup = new Dictionary<string, string>(values, StringComparer.OrdinalIgnoreCase);

                var protector = AttributeValueHelper.TryParseNumber(AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.Number), out var number)
                    ? string.Format(CultureInfo.InvariantCulture, "protector #{0}", number)
                    : "the protector";

                if (!lookup.ContainsKey(LightningProtectorAttributes.IsActive))
                    return OperationResult<bool>.Fail(
                        string.Format(CultureInfo.InvariantCulture, "The {0} attribute of {1} is missing.", LightningProtectorAttributes.IsActive, protector));

                var text = AttributeValueHelper.Clean(AttributeValueHelper.GetValue(lookup, LightningProtectorAttributes.IsActive));

                if (text.Length == 0)
                    return OperationResult<bool>.Ok(true);

                if (!bool.TryParse(text, out var isActive))
                    return OperationResult<bool>.Fail(
                        string.Format(CultureInfo.InvariantCulture, "The active status of {0} ('{1}') cannot be interpreted.", protector, text));

                return OperationResult<bool>.Ok(!isActive);
            }
            catch (Exception ex)
            {
                return OperationResult<bool>.Fail("An unexpected error occurred while toggling the protector status.", ex);
            }
        }

        public static string FormatIsActive(bool isActive) => isActive ? "true" : "false";

        public static double GetProtectorHeight(LightningProtectorBlockData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            return data.HeightM + (data.BaseHeightM ?? 0);
        }

        private static string Validate(LightningProtectorBlockData data)
        {
            if (data.HeightM <= 0)
                return "Protector height must be greater than zero.";

            if (data.HeightM > MaxProtectorHeight)
                return string.Format(CultureInfo.InvariantCulture, "Protector height exceeds maximum supported value of {0} m.", MaxProtectorHeight);

            if (data.BaseHeightM.HasValue && (double.IsNaN(data.BaseHeightM.Value) || double.IsInfinity(data.BaseHeightM.Value)))
                return "Base height must be a finite number.";

            return ValidateTextLength(data.Name, MaxNameLength, "Name")
                ?? ValidateTextLength(data.Title, MaxTitleLength, "Title")
                ?? ValidateTextLength(data.Type, MaxTypeLength, "Type")
                ?? ValidateTextLength(data.Description, MaxDescriptionLength, "Description");
        }

        /// <summary>
        /// Parses a meter value written with an optional prefix; a blank text yields no value.
        /// Returns false when the text is not a finite number.
        /// </summary>
        private static bool TryParseMeters(string text, string prefix, out double? value)
        {
            value = null;

            string trimmed = (text ?? string.Empty).Trim();

            if (trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                trimmed = trimmed.Substring(prefix.Length).Trim();

            if (trimmed.Length == 0)
                return true;

            if (!double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
                || double.IsNaN(parsed) || double.IsInfinity(parsed))
                return false;

            value = parsed;

            return true;
        }

        /// <summary>Returns the attribute tags of a source block that repeat the application's protector attributes.</summary>
        public static IReadOnlyList<string> FindConflictingTags(IEnumerable<string> sourceTags)
        {
            var own = new HashSet<string>(LightningProtectorAttributes.AllTags, StringComparer.OrdinalIgnoreCase);
            var conflicts = new List<string>();

            foreach (var tag in sourceTags ?? new string[0])
            {
                if (tag != null && own.Contains(tag) && !conflicts.Contains(tag, StringComparer.OrdinalIgnoreCase))
                    conflicts.Add(tag);
            }

            return conflicts;
        }

        /// <summary>Attribute values of the block reference, keyed by attribute tag.</summary>
        public static IDictionary<string, string> ToAttributeValues(LightningProtectorBlockData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { LightningProtectorAttributes.Number, data.Number.ToString(CultureInfo.InvariantCulture) },
                { LightningProtectorAttributes.Name, data.Name ?? string.Empty },
                { LightningProtectorAttributes.Title, data.Title ?? string.Empty },
                { LightningProtectorAttributes.Type, data.Type ?? string.Empty },
                { LightningProtectorAttributes.HeightM, LightningProtectorAttributes.HeightPrefix + data.HeightM.ToString("0.##", CultureInfo.InvariantCulture) },
                { LightningProtectorAttributes.BaseHeightM, data.BaseHeightM.HasValue
                    ? LightningProtectorAttributes.BaseHeightPrefix + data.BaseHeightM.Value.ToString("0.##", CultureInfo.InvariantCulture)
                    : string.Empty },
                { LightningProtectorAttributes.Description, data.Description ?? string.Empty },
                { LightningProtectorAttributes.IsActive, FormatIsActive(data.IsActive) },
                { LightningProtectorAttributes.DbIdentifier, data.DbIdentifier ?? string.Empty }
            };
        }
    }
}

using System;
using System.IO;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.Core.Helpers
{
    public static class BlockSourceHelper
    {
        /// <summary>Checks that a source can name a block definition of a drawing chosen by the user, without touching the file.</summary>
        public static OperationResult<bool> Validate(BlockSource source)
        {
            if (source == null)
                return OperationResult<bool>.Fail("The protector block source is not set.");

            var path = source.DrawingPath;

            if (string.IsNullOrWhiteSpace(path))
                return OperationResult<bool>.Fail("The source drawing path of the protector block is empty.");

            if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(path))
                return OperationResult<bool>.Fail($"The source drawing path '{path}' is not a full path.");

            if (!string.Equals(Path.GetExtension(path), LightningProtectorBlockConstants.DrawingFileExtension, StringComparison.OrdinalIgnoreCase))
                return OperationResult<bool>.Fail(
                    $"The source drawing '{path}' is not a {LightningProtectorBlockConstants.DrawingFileExtension} file.");

            var nameError = BlockNameHelper.Check(source.BlockName);

            if (nameError != BlockNameError.None)
                return OperationResult<bool>.Fail(
                    $"The source block name '{source.BlockName}' is not valid: {BlockNameHelper.Describe(nameError)}.");

            return !HandleHelper.TryParse(source.Handle, out _)
                ? OperationResult<bool>.Fail($"The source block handle '{source.Handle}' is not a hexadecimal handle.")
                : OperationResult<bool>.Ok(true);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.Core.Helpers
{
    public static class LayerNameHelper
    {
        public static LayerNameError Check(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return LayerNameError.Empty;

            if (name.Trim().Length != name.Length)
                return LayerNameError.EdgeSpaces;

            if (name.Length > LayerConstants.MaxNameLength)
                return LayerNameError.TooLong;

            if (name.IndexOfAny(LayerConstants.InvalidNameCharacters.ToCharArray()) >= 0)
                return LayerNameError.InvalidCharacters;

            if (LayerConstants.ReservedNames.Any(reserved => AreSame(reserved, name)))
                return LayerNameError.Reserved;

            return LayerNameError.None;
        }

        public static bool IsValid(string name) => Check(name) == LayerNameError.None;

        public static IReadOnlyList<BuildingLayer> FindDuplicates(IReadOnlyDictionary<BuildingLayer, string> layers)
        {
            return layers
                .Where(l => !string.IsNullOrWhiteSpace(l.Value))
                .GroupBy(l => l.Value, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .SelectMany(g => g.Select(l => l.Key))
                .ToList();
        }

        public static OperationResult<bool> Validate(ApplicationSettings settings)
        {
            var layers = settings.GetLayers();

            foreach (var layer in layers)
            {
                var error = Check(layer.Value);

                if (error != LayerNameError.None)
                    return OperationResult<bool>.Fail($"The layer name '{layer.Value}' is not valid: {Describe(error)}.");
            }

            var duplicates = FindDuplicates(layers);

            if (duplicates.Count > 0)
                return OperationResult<bool>.Fail($"The layer name '{layers[duplicates[0]]}' is used for more than one layer.");

            return OperationResult<bool>.Ok(true);
        }

        public static string Describe(LayerNameError error)
        {
            switch (error)
            {
                case LayerNameError.Empty: return "the name is empty";
                case LayerNameError.EdgeSpaces: return "the name starts or ends with a space";
                case LayerNameError.TooLong: return $"the name is longer than {LayerConstants.MaxNameLength} characters";
                case LayerNameError.InvalidCharacters: return $"the name contains one of {LayerConstants.InvalidNameCharacters}";
                case LayerNameError.Reserved: return "the layer belongs to AutoCAD";
                default: return "the name is valid";
            }
        }

        private static bool AreSame(string first, string second) =>
            string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }
}

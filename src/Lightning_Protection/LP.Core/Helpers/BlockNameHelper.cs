using LP.Core.Constants;
using LP.Core.Enums;

namespace LP.Core.Helpers
{
    public static class BlockNameHelper
    {
        public static BlockNameError Check(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return BlockNameError.Empty;

            if (name.Trim().Length != name.Length)
                return BlockNameError.EdgeSpaces;

            if (name.Length > LayerConstants.MaxNameLength)
                return BlockNameError.TooLong;

            if (name.StartsWith(LightningProtectorBlockConstants.AnonymousPrefix))
                return BlockNameError.Anonymous;

            if (name.IndexOfAny(LayerConstants.InvalidNameCharacters.ToCharArray()) >= 0)
                return BlockNameError.InvalidCharacters;

            return BlockNameError.None;
        }

        public static bool IsValid(string name) => Check(name) == BlockNameError.None;

        public static string Describe(BlockNameError error)
        {
            switch (error)
            {
                case BlockNameError.Empty: return "the name is empty";
                case BlockNameError.EdgeSpaces: return "the name starts or ends with a space";
                case BlockNameError.TooLong: return $"the name is longer than {LayerConstants.MaxNameLength} characters";
                case BlockNameError.InvalidCharacters: return $"the name contains one of {LayerConstants.InvalidNameCharacters}";
                case BlockNameError.Anonymous: return $"the name starts with {LightningProtectorBlockConstants.AnonymousPrefix}, as anonymous blocks do";
                default: return "the name is valid";
            }
        }
    }
}

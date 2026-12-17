using System;

namespace LP.Core.Models.Settings
{
    public class BlockSource
    {
        public string DrawingPath { get; set; }
        public string BlockName { get; set; }
        public string Handle { get; set; }

        public BlockSource Clone() => (BlockSource)MemberwiseClone();

        public override bool Equals(object obj)
        {
            return obj is BlockSource other
                && string.Equals(DrawingPath, other.DrawingPath, StringComparison.OrdinalIgnoreCase)
                && string.Equals(BlockName, other.BlockName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Handle, other.Handle, StringComparison.OrdinalIgnoreCase);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;

                foreach (var value in new[] { DrawingPath, BlockName, Handle })
                    hash = hash * 31 + (value == null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(value));

                return hash;
            }
        }
    }
}

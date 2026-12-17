namespace LP.Core.Models.Settings
{
    public class ProtectorBlockChange
    {
        public string OldName { get; set; }
        public string NewName { get; set; }
        public BlockSource OldSource { get; set; }
        public BlockSource NewSource { get; set; }

        public bool ChangesName => !string.Equals(OldName, NewName);

        public bool ChangesAppearance => !Equals(OldSource, NewSource);

        public bool IsEmpty => !ChangesName && !ChangesAppearance;

        public ProtectorBlockChange Reverse() =>
            new ProtectorBlockChange { OldName = NewName, NewName = OldName, OldSource = NewSource, NewSource = OldSource };
    }
}

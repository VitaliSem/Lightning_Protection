using LP.Core.Enums;

namespace LP.Core.Models.Settings
{
    public class LayerRename
    {
        public BuildingLayer Layer { get; set; }
        public string OldName { get; set; }
        public string NewName { get; set; }

        public LayerRename Reverse() => new LayerRename { Layer = Layer, OldName = NewName, NewName = OldName };
    }
}

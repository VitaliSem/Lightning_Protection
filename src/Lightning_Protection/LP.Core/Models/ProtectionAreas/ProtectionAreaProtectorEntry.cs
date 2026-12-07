namespace LP.Core.Models.ProtectionAreas
{
    public class ProtectionAreaProtectorEntry
    {
        public int Number { get; set; }
        public string Name { get; set; }

        public ProtectionAreaProtectorEntry(int number, string name = null)
        {
            Number = number;
            Name = name;
        }
    }
}

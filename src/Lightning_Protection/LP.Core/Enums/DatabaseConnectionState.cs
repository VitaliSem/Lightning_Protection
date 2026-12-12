namespace LP.Core.Enums
{
    public enum DatabaseConnectionState
    {
        None = 0,
        Connected = 1,
        FileNotFound = 2,
        Failed = 3,
        IncompatibleSchema = 4
    }
}

namespace LP.Core.Models.Database
{
    public class DatabaseOptions
    {
        public string Provider { get; set; }
        public string ConnectionString { get; set; }

        public DatabaseOptions(string provider, string connectionString)
        {
            Provider = provider;
            ConnectionString = connectionString;
        }
    }
}

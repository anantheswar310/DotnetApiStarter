namespace AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings
{
    public class DatabaseSettings
    {
        public string PostgresConnectionString { get; set; } = string.Empty;
        public int CommandTimeout { get; set; } = 30;
        public bool EnableRetryOnFailure { get; set; } = true;
        public int MaxRetryCount { get; set; } = 3;
    }
}

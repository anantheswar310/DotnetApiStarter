namespace AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings
{
    public class CacheSettings
    {
        public string RedisConnectionString { get; set; } = string.Empty;
        public int DefaultExpirationMinutes { get; set; } = 60;
        public string InstanceName { get; set; } = string.Empty;
    }
}

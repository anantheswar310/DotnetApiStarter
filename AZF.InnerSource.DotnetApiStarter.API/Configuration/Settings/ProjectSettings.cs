namespace AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings
{
    public class ProjectSettings
    {
        public const string SectionName = "ProjectSettings";

        public DatabaseSettings Database { get; set; } = new();
        public ExternalApiSettings ExternalApi { get; set; } = new();
        public AuthenticationSettings Authentication { get; set; } = new();
        public EmailSettings Email { get; set; } = new();
        public CacheSettings Cache { get; set; } = new();
        public LoggingSettings Logging { get; set; } = new();
        public CorsSettings Cors { get; set; } = new();
    }
}
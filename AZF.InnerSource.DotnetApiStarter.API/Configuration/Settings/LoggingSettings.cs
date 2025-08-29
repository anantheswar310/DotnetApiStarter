namespace AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings
{
    public class LoggingSettings
    {
        public string ApplicationInsightsKey { get; set; } = string.Empty;
        public string LogLevel { get; set; } = "Information";
        public bool EnableStructuredLogging { get; set; } = true;
    }
}

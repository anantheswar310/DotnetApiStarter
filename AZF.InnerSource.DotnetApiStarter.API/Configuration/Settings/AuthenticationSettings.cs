namespace AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings
{
    public class AuthenticationSettings
    {
        public string JwtSecret { get; set; } = string.Empty;
        public string JwtIssuer { get; set; } = string.Empty;
        public string JwtAudience { get; set; } = string.Empty;
        public int JwtExpirationMinutes { get; set; } = 60;
        public string AzureAdTenantId { get; set; } = string.Empty;
        public string AzureAdClientId { get; set; } = string.Empty;
        public string AzureAdClientSecret { get; set; } = string.Empty;
        public string AzureAdInstance { get; set; } = "https://login.microsoftonline.com/";
        public string AzureAdAudience { get; set; } = string.Empty;
        public string AzureAdScope { get; set; } = string.Empty;
    }
}

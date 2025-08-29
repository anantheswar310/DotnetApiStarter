using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

namespace AZF.InnerSource.DotnetApiStarter.API.Configuration
{
    public static class KeyVaultConfigurationExtensions
    {
        /// <summary>
        /// Adds Azure Key Vault as a configuration source
        /// </summary>
        public static IConfigurationBuilder AddAzureKeyVault(this IConfigurationBuilder builder,
            IConfiguration configuration)
        {
            var keyVaultUrl = configuration["KeyVault:VaultUrl"];

            if (string.IsNullOrEmpty(keyVaultUrl))
            {
                throw new InvalidOperationException("KeyVault:VaultUrl is not configured");
            }

            // Choose authentication method based on environment
            var credential = GetAzureCredential(configuration);

            var secretClient = new SecretClient(new Uri(keyVaultUrl), credential);

            builder.AddAzureKeyVault(secretClient, new CustomKeyVaultSecretManager());

            return builder;
        }

        private static Azure.Core.TokenCredential GetAzureCredential(IConfiguration configuration)
        {
            var environment = configuration["ASPNETCORE_ENVIRONMENT"];
            var identityType = configuration["KeyVault:IdentityType"];

            // For local development, use DefaultAzureCredential (works with Azure CLI, Visual Studio, etc.)
            // if (environment == "Development")
            // {
            //     return new DefaultAzureCredential();
            // }

            switch (identityType?.ToLower())
            {
                case "managedidentity":
                    return new DefaultAzureCredential();
                case "appregistration":
                    var clientId = configuration["KeyVault:ClientId"];
                    var clientSecret = configuration["KeyVault:ClientSecret"];
                    var tenantId = configuration["KeyVault:TenantId"];

                    if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret) || string.IsNullOrEmpty(tenantId))
                    {
                        throw new InvalidOperationException("ClientId, ClientSecret, and TenantId must be configured for ClientSecret authentication");
                    }
                    return new ClientSecretCredential(tenantId, clientId, clientSecret);
                default:
                    throw new InvalidOperationException($"Unsupported KeyVault IdentityType: {identityType}");
            }
        }
    }
}
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Configuration;
namespace AZF.InnerSource.DotnetApiStarter.API.Configuration
{
    // <summary>
    /// Custom Key Vault secret manager to handle secret naming conventions
    /// </summary>
    public class CustomKeyVaultSecretManager : KeyVaultSecretManager
    {
        public override bool Load(SecretProperties secret)
        {
            // Only load secrets that start with your application prefix
            return secret.Name.StartsWith("DotnetApiStarter-") ||
                   secret.Name.StartsWith("ProjectSettings-");
        }

        public override string GetKey(KeyVaultSecret secret)
        {
            // Transform secret names to configuration keys
            // Example: "DotnetApiStarter-Database-ConnectionString" becomes "ProjectSettings:Database:ConnectionString"
            return secret.Name
                .Replace("DotnetApiStarter-", "ProjectSettings:")
                .Replace("ProjectSettings-", "ProjectSettings:")
                .Replace("-", ":");
        }
    }
}
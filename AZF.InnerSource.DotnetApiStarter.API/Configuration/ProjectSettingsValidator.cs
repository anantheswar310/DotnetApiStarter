using AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings;
using Microsoft.Extensions.Options;

namespace AZF.InnerSource.DotnetApiStarter.API.Configuration
{
    /// <summary>
    /// Validates project settings on application startup
    /// </summary>
    public class ProjectSettingsValidator : IValidateOptions<ProjectSettings>
    {
        public ValidateOptionsResult Validate(string? name, ProjectSettings options)
        {
            var errors = new List<string>();

            // Validate required settings
            if (string.IsNullOrEmpty(options.Database.PostgresConnectionString))
                errors.Add("Database connection string is required");

            if (string.IsNullOrEmpty(options.Authentication.JwtSecret))
                errors.Add("JWT secret is required");

            if (string.IsNullOrEmpty(options.ExternalApi.ApiKey))
                errors.Add("External API key is required");

            if (options.Database.CommandTimeout <= 0)
                errors.Add("Database command timeout must be greater than 0");

            if (errors.Any())
            {
                return ValidateOptionsResult.Fail(errors);
            }

            return ValidateOptionsResult.Success;
        }
    }
}
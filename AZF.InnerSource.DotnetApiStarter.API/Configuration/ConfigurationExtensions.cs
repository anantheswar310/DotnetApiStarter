using AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings;

namespace AZF.InnerSource.DotnetApiStarter.API.Configuration
{
    /// <summary>
    /// Extension to build ProjectSettings before builder.Build()
    /// </summary>
    public static class ConfigurationExtensions
    {
        /// <summary>
        /// Builds ProjectSettings from configuration early in the pipeline
        /// </summary>
        public static ProjectSettings BuildProjectSettings(this IConfiguration configuration)
        {
            var settings = new ProjectSettings();
            configuration.GetSection(ProjectSettings.SectionName).Bind(settings);

            // Validate critical settings
            if (string.IsNullOrEmpty(settings.Database.PostgresConnectionString))
            {
                throw new InvalidOperationException("Database connection string is required");
            }

            return settings;
        }

        /// <summary>
        /// Get a specific setting value with fallback
        /// </summary>
        public static T GetSettingValue<T>(this IConfiguration configuration, string key, T defaultValue)
        {
            var value = configuration[$"ProjectSettings:{key}"];
            if (string.IsNullOrEmpty(value))
                return defaultValue;

            try
            {
                var converted = Convert.ChangeType(value, typeof(T));
                if (converted == null)
                    return defaultValue;
                // Ensure converted is not null before casting
                return (T?)converted ?? defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }
    }

}
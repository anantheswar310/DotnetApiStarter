namespace AZF.InnerSource.DotnetApiStarter;

using System.Reflection;
using AZF.InnerSource.DotnetApiStarter.API.Configuration;
using AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings;
using AZF.InnerSource.DotnetApiStarter.API.DependencyRegistration;
using AZF.InnerSource.DotnetApiStarter.Core.Mappings;
using AZF.InnerSource.DotnetApiStarter.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        GenericServiceRegistrations.Configuration = builder.Configuration;
        GenericServiceRegistrations.BuildDate = GenericServiceRegistrations.GetBuildDate(Assembly.GetExecutingAssembly()).ToString("yyyy-MM-dd HH:mm:ss");

        try
        {
            // Determine environment from multiple sources
            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                           ?? Environment.GetEnvironmentVariable("Environment_Name")
                           ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                           ?? "Production";

            var isDocker = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
                          File.Exists("/.dockerenv");

            Console.WriteLine($"Starting application in environment: {environment}, IsDocker: {isDocker}");

            // Add configuration sources in order of precedence
            builder.Configuration
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true);

            // Add Docker-specific configuration if running in container
            if (isDocker)
            {
                builder.Configuration.AddJsonFile("appsettings.Docker.json", optional: true, reloadOnChange: true);
            }

            // Environment variables override all file-based configuration
            builder.Configuration.AddEnvironmentVariables();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading configuration: {ex.Message}, {ex.StackTrace}");
            // Handle configuration errors
            var logger = LoggerFactory.Create(builder => builder.AddConsole())
                .CreateLogger<Program>();

            logger.LogCritical(ex, "Configuration failed to load");
            throw;
        }

        try
        {            // // Add Azure Key Vault (only if not in development or if explicitly enabled)

            // Register project settings
            // This will automatically load settings from Azure Key Vault if configured
            // For example, you can load settings like DatabaseSettings, CorsSettings, etc.
            builder.Services.AddProjectSettings(builder.Configuration);

            // AutoMapper configuration
            // This will automatically scan for mapping profiles in the specified assembly
            builder.Services.AddAutoMapper(cfg =>
                {
                    cfg.AddProfile<TourCompanyMappingProfile>();
                });
            //builder.Services.AddAutoMapper(typeof(TourCompanyMappingProfile).Assembly);

            // Add API controllers with custom JSON options
            // This will automatically use the JSON options from the services.
            // For example, you can configure JSON serialization options like camel case naming and ignoring null values
            builder.Services.ConfigureControllers();

            // Add Swagger for API documentation
            // This will automatically use the Swagger configuration from the services.            
            builder.Services.AddSwagger();

            // Add Business Validators
            // This is where you can register your FluentValidation validators
            // For example, you can register a TourCompanyValidator for the TourCompany entity.
            builder.Services.AddBusinessValidators();

            // Configure Azure AD authentication and authorization
            builder.Services.AddAzureAdAuthentication(builder.Configuration);

            // Add and Configure CORS        
            // This is where you can configure CORS policies
            // For example, you can define a policy named "AllowAll" that allows all origins
            builder.Services.AddConfiguredCors();

            // Add Application and Request Logging
            // This is where you can configure request logging options
            // For example, you can set the log level to "Information" and enable request body
            builder.Services.AddGlobalLogging();

            // Add Infrastructure Services
            // This is where you can register your data access layer, repositories, and other infrastructure services
            builder.Services.AddInfrastructureServices();

            // Add Domain Services
            // This is where you can register your domain services that contain business logic
            builder.Services.AddDomainServices();

            // Health Checks
            // This will automatically add health checks for the registered services
            // You can customize the health checks by adding specific checks for your services or databases.
            builder.Services.AddHealthChecks();

            // Add Rate Limiting
            // This is where you can configure rate limiting policies
            // For example, you can define a policy named "ApiPolicy" with a limit of 100 requests per minute
            // and a burst of 10 requests.
            builder.Services.AddRateLimiter();

            var app = builder.Build();

            // Configure the Swagger UI.
            // This will automatically use the Swagger configuration from the services.
            app.AddSwaggerUI(app.Environment);

            app.AddMiddlewares();
            app.UseHttpsRedirection();
            app.MapControllers();
            app.MapHealthChecks("/health");

            // Ensure database is created
            // RepositoryType: "EFCore" or "Dapper" (default to EFCore if not set)
            var repositoryType = builder.Configuration["RepositoryType"] ?? "EFCore";
            if (repositoryType.Equals("EFCore", StringComparison.OrdinalIgnoreCase))
            {
                using (var scope = app.Services.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    context.Database.EnsureCreated();
                }
            }

            // // Validate settings on startup
            var settings = app.Services.GetRequiredService<ProjectSettings>();
            var logger = app.Services.GetRequiredService<ILogger<Program>>();

            logger.LogInformation($"Application started with settings loaded from Key Vault: {settings}");
            Console.WriteLine($"Application started with settings loaded from Key Vault: {settings}");

            app.Run();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during application startup: {ex.Message}, {ex.StackTrace}");
            // Log the exception and rethrow
            // Handle startup errors
            var logger = LoggerFactory.Create(builder => builder.AddConsole())
                .CreateLogger<Program>();

            logger.LogCritical(ex, "Application failed to start");
            throw;
        }
    }
}

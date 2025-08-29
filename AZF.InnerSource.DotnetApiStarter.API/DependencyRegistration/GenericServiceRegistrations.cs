

using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using AZF.InnerSource.DotnetApiStarter.API.Configuration;
using AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings;
using AZF.InnerSource.DotnetApiStarter.Shared.Middleware;
using AZF.InnerSource.DotnetApiStarter.Shared.Middleware.RequestLogging;
using AZF.InnerSource.Logging;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace AZF.InnerSource.DotnetApiStarter.API.DependencyRegistration
{
    public static class GenericServiceRegistrations
    {
        public static string? BuildDate { get; set; }

        private static IConfiguration? _configuration;
        public static IConfiguration? Configuration
        {
            get => _configuration;
            set
            {
                _configuration = value;
                if (value != null)
                {
                    InfrastructureServiceRegistrations.Configuration = value;
                }
            }
        }

        private static ProjectSettings? _projectSettings;
        public static ProjectSettings? ProjectSettings
        {
            get => _projectSettings;
            set
            {
                _projectSettings = value;
                if (value != null)
                {
                    InfrastructureServiceRegistrations.DatabaseSettings = value.Database;
                }
            }
        }

        public static DateTime GetBuildDate(Assembly assembly)
        {
            const string BuildVersionMetadataPrefix = "+build";

            var attribute = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            if (attribute?.InformationalVersion != null)
            {
                var value = attribute.InformationalVersion;
                var index = value.IndexOf(BuildVersionMetadataPrefix);
                if (index > 0)
                {
                    value = value.Substring(index + BuildVersionMetadataPrefix.Length);
                    if (DateTime.TryParseExact(value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
                    {
                        return result;
                    }
                }
            }

            return default;
        }

        public static void AddAzureAdAuthentication(this IServiceCollection services, IConfiguration configuration)
        {

            //var azureAdConfig = configuration.GetSection("AzureAd");
            var instance = ProjectSettings?.Authentication.AzureAdInstance;
            var tenantId = ProjectSettings?.Authentication.AzureAdTenantId;
            var clientId = ProjectSettings?.Authentication.AzureAdClientId;
            var audience = ProjectSettings?.Authentication.AzureAdAudience;

            services.AddAuthentication(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = $"{instance}{tenantId}/v2.0";
                    options.Audience = audience;
                    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidAudiences = new[] { audience, clientId },
                        ValidateIssuerSigningKey = true,
                        LogValidationExceptions = true,
                        ValidIssuer = $"{instance}{tenantId}/v2.0",
                        ValidAudience = audience
                    };
                });
            services.AddAuthorization();
        }

        public static void AddConfiguredCors(this IServiceCollection services)
        {
            var allowedOrigins = ProjectSettings?.Cors?.AllowedOrigins ?? Array.Empty<string>();
            services.AddCors(options =>
            {
                options.AddPolicy("ConfiguredCorsPolicy", builder =>
                {
                    builder.WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });
        }

        public static void AddSwagger(this IServiceCollection services)
        {
            services.AddSwaggerGen(c =>
            {
                c.CustomSchemaIds(type => type.ToString());

                c.SwaggerDoc("v1", new OpenApiInfo { Title = "DotnetApiStarter", Version = "v1" });

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description =
                        "JWT Authorization header using the Bearer scheme. \r\n\r\n Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\nExample: \"Bearer 12345abcdef\"",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement()
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            },
                            Scheme = "oauth2",
                            Name = "Bearer",
                            In = ParameterLocation.Header,
                        },
                        new List<string>()
                    }
                });
            });
            services.AddEndpointsApiExplorer();
        }

        public static void AddSwaggerUI(this WebApplication app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment() || env.IsProduction())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Redirect root URL to Swagger
            app.MapGet("/", context =>
            {
                context.Response.Redirect("/swagger");
                return Task.CompletedTask;
            });
        }

        public static void AddMiddlewares(this IApplicationBuilder app)
        {
            app.UseMiddleware<ExceptionMiddleware>();
            //app.UseMiddleware<CultureLanguageMiddleware>();
        }

        public static void ConfigureControllers(this IServiceCollection services)
        {
            services.AddControllers();
            services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
            {
                options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            });

        }

        public static void AddGlobalLogging(this IServiceCollection services)
        {
            services.AddScoped<ILoggingService, FileSystemLogger>();

            services.AddRequestResponseLogging();

            services.AddLogging(loggingBuilder =>
            {
                loggingBuilder.ClearProviders();
                loggingBuilder.AddConsole();
                loggingBuilder.AddDebug();
            });
        }

        public static IServiceCollection AddProjectSettings(this IServiceCollection services, IConfiguration configuration)
        {
            // Check if KeyVault is enabled
            var keyVaultEnabled = configuration.GetValue<bool>("KeyVault:Enabled");

            IConfiguration configToBind = configuration;
            if (keyVaultEnabled)
            {
                var keyVaultUrl = configuration["KeyVault:VaultUrl"];
                if (!string.IsNullOrEmpty(keyVaultUrl))
                {
                    var builder = new ConfigurationBuilder()
                        .AddConfiguration(configuration)
                        .AddAzureKeyVault(configuration);
                    configToBind = builder.Build();
                }
            }

            services.Configure<ProjectSettings>(configToBind.GetSection(ProjectSettings.SectionName));
            var projectSettings = new ProjectSettings();
            configToBind.GetSection(ProjectSettings.SectionName).Bind(projectSettings);
            ProjectSettings = projectSettings;

            services.AddSingleton<ProjectSettings>(provider =>
                provider.GetRequiredService<IOptions<ProjectSettings>>().Value);
            services.AddSingleton<IValidateOptions<ProjectSettings>, ProjectSettingsValidator>();

            return services;
        }

        public static void AddRateLimiter(this IServiceCollection services)
        {
            services.AddRateLimiter(options =>
            {
                var rateLimitSettings = Configuration?.GetSection("RateLimiting");

                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: GetPartitionKey(httpContext),
                        factory: partition => new FixedWindowRateLimiterOptions
                        {
                            AutoReplenishment = true,
                            PermitLimit = rateLimitSettings?.GetValue<int>("Global:PermitLimit", 100) ?? 100,
                            Window = TimeSpan.FromMinutes(rateLimitSettings?.GetValue<int>("Global:WindowMinutes", 1) ?? 1)
                        }));

                // Add dynamic policies based on configuration
                foreach (var policy in rateLimitSettings?.GetSection("Policies").GetChildren() ?? Enumerable.Empty<IConfigurationSection>())
                {
                    var policyName = policy.Key;
                    var permitLimit = policy.GetValue<int>("PermitLimit", 10);
                    var windowMinutes = policy.GetValue<int>("WindowMinutes", 1);
                    var limiterType = policy.GetValue<string>("Type", "FixedWindow");

                    options.AddPolicy(policyName, httpContext =>
                    {
                        return limiterType?.ToLower() switch
                        {
                            "fixedwindow" => RateLimitPartition.GetFixedWindowLimiter(
                                partitionKey: GetPartitionKey(httpContext),
                                factory: _ => new FixedWindowRateLimiterOptions
                                {
                                    AutoReplenishment = true,
                                    PermitLimit = permitLimit,
                                    Window = TimeSpan.FromMinutes(windowMinutes)
                                }),
                            "tokenbucket" => RateLimitPartition.GetTokenBucketLimiter(
                                partitionKey: GetPartitionKey(httpContext),
                                factory: _ => new TokenBucketRateLimiterOptions
                                {
                                    TokenLimit = permitLimit,
                                    ReplenishmentPeriod = TimeSpan.FromMinutes(windowMinutes),
                                    TokensPerPeriod = permitLimit / 2,
                                    AutoReplenishment = true
                                }),
                            "slidingwindow" => RateLimitPartition.GetSlidingWindowLimiter(
                                partitionKey: GetPartitionKey(httpContext),
                                factory: _ => new SlidingWindowRateLimiterOptions
                                {
                                    AutoReplenishment = true,
                                    PermitLimit = permitLimit,
                                    Window = TimeSpan.FromMinutes(windowMinutes),
                                    SegmentsPerWindow = 6
                                }),
                            _ => RateLimitPartition.GetFixedWindowLimiter(
                                partitionKey: GetPartitionKey(httpContext),
                                factory: _ => new FixedWindowRateLimiterOptions
                                {
                                    AutoReplenishment = true,
                                    PermitLimit = permitLimit,
                                    Window = TimeSpan.FromMinutes(windowMinutes)
                                })
                        };
                    });
                }

                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.StatusCode = 429;

                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
                    }

                    var response = new
                    {
                        error = "Rate limit exceeded",
                        message = "Too many requests. Please try again later.",
                        retryAfter = retryAfter.TotalSeconds,
                        timestamp = DateTime.UtcNow
                    };

                    await context.HttpContext.Response.WriteAsJsonAsync(response, cancellationToken: token);
                };
            });
        }
        // Helper method for consistent partition key generation
        private static string GetPartitionKey(HttpContext httpContext)
        {
            // Priority: User identity > API Key > Client ID > IP Address > Anonymous

            // Check if user is authenticated and has a valid identity
            if (httpContext.User?.Identity?.IsAuthenticated == true &&
                !string.IsNullOrEmpty(httpContext.User.Identity.Name))
            {
                return $"user:{httpContext.User.Identity.Name}";
            }

            // Check for API key in headers
            if (httpContext.Request.Headers.TryGetValue("X-API-Key", out var apiKey) &&
                !string.IsNullOrEmpty(apiKey.FirstOrDefault()))
            {
                return $"apikey:{apiKey.First()}";
            }

            // Check for custom client identifier
            if (httpContext.Request.Headers.TryGetValue("X-Client-Id", out var clientId) &&
                !string.IsNullOrEmpty(clientId.FirstOrDefault()))
            {
                return $"client:{clientId.First()}";
            }

            // Fall back to IP address
            var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
            if (!string.IsNullOrEmpty(ipAddress))
            {
                return $"ip:{ipAddress}";
            }

            // Ultimate fallback for edge cases
            return "anonymous";
        }
        // public static void AddLocalizationCultureLanguageFiles(this IServiceCollection services)
        // {
        //     Dictionary<string, string> _englishResultCodes = new Dictionary<string, string>();
        //     Dictionary<string, string> _arabicResultCodes = new Dictionary<string, string>();
        //     Dictionary<string, string> _frenchResultCodes = new Dictionary<string, string>();
        //     Dictionary<string, string> _spanishResultCodes = new Dictionary<string, string>();
        //     Dictionary<string, string> _germanResultCodes = new Dictionary<string, string>();

        //     var enBuilder = new ConfigurationBuilder().SetBasePath(Directory.GetParent(typeof(StartupExtensions).Assembly.Location).FullName + "/Localization").AddJsonFile("resultcodes-en.json");

        //     var enConfiguration = enBuilder.Build();

        //     foreach (var item in enConfiguration.AsEnumerable())
        //     {
        //         _englishResultCodes.Add(item.Key, item.Value);
        //     }

        //     var arBuilder = new ConfigurationBuilder().SetBasePath(Directory.GetParent(typeof(StartupExtensions).Assembly.Location).FullName + "/Localization").AddJsonFile("resultcodes-ar.json");

        //     var arConfiguration = arBuilder.Build();

        //     foreach (var item in arConfiguration.AsEnumerable())
        //     {
        //         _arabicResultCodes.Add(item.Key, item.Value);
        //     }
        //     var frBuilder = new ConfigurationBuilder().SetBasePath(Directory.GetParent(typeof(StartupExtensions).Assembly.Location).FullName + "/Localization").AddJsonFile("resultcodes-fr.json");

        //     var frConfiguration = frBuilder.Build();

        //     foreach (var item in frConfiguration.AsEnumerable())
        //     {
        //         _frenchResultCodes.Add(item.Key, item.Value);
        //     }
        //     var deBuilder = new ConfigurationBuilder().SetBasePath(Directory.GetParent(typeof(StartupExtensions).Assembly.Location).FullName + "/Localization").AddJsonFile("resultcodes-de.json");

        //     var deConfiguration = deBuilder.Build();

        //     foreach (var item in deConfiguration.AsEnumerable())
        //     {
        //         _germanResultCodes.Add(item.Key, item.Value);
        //     }
        //     var esBuilder = new ConfigurationBuilder().SetBasePath(Directory.GetParent(typeof(StartupExtensions).Assembly.Location).FullName + "/Localization").AddJsonFile("resultcodes-es.json");

        //     var esConfiguration = esBuilder.Build();

        //     foreach (var item in esConfiguration.AsEnumerable())
        //     {
        //         _spanishResultCodes.Add(item.Key, item.Value);
        //     }

        //     services.AddScoped<ILocalization>(s => new Localization(_englishResultCodes, _arabicResultCodes, _frenchResultCodes, _germanResultCodes, _spanishResultCodes, s.GetRequiredService<IEnumRepository>().GetEnumLocalizationValue));
        // }

    }
}

using AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Repository;
using AZF.InnerSource.DotnetApiStarter.Infrastructure.Data;
using AZF.InnerSource.DotnetApiStarter.Infrastructure.Repositories;
using AZF.InnerSource.DotnetApiStarter.Infrastructure.Repositories.Dapper;
using Microsoft.EntityFrameworkCore;

namespace AZF.InnerSource.DotnetApiStarter.API.DependencyRegistration
{
    public static class InfrastructureServiceRegistrations
    {
        public static IConfiguration? Configuration { get; set; }
        public static DatabaseSettings? DatabaseSettings { get; set; }
        public static void AddInfrastructureServices(this IServiceCollection services)
        {
            //var repositoryType = Configuration["RepositoryType"] ?? "EFCore";
            var repositoryType = Configuration != null ? Configuration["RepositoryType"] ?? "EFCore" : "EFCore";
            if (repositoryType.Equals("Dapper", StringComparison.OrdinalIgnoreCase))
            {
                // Register IConnectionFactory for Dapper/SqlKata usage
                var sqlConnectionString = DatabaseSettings?.PostgresConnectionString;
                //var sqlConnectionString = Configuration.GetConnectionString("DefaultConnection");

                if (string.IsNullOrWhiteSpace(sqlConnectionString))
                {
                    throw new InvalidOperationException("PostgresConnectionString is not configured.");
                }

                services.AddSingleton<IConnectionFactory>(sp => new PostgresConnectionFactory(sqlConnectionString));

                services.AddScoped(typeof(IBaseRepository<>), typeof(BaseSqlKataDapperRepository<>));
                services.AddScoped<ITourCompanyRepository, TourCompanySQLKataDapperRepository>();
            }
            else
            {
                var homePath = Environment.GetEnvironmentVariable("HOME") ?? string.Empty;
                var dbPath = Path.Combine(homePath, "site", "wwwroot", "app_data", "local.db");

                // Database
                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseSqlite($"Data Source={dbPath};Cache=Shared;Mode=ReadWriteCreate;Pooling=true;Foreign Keys=True;")
                );
                services.AddScoped(typeof(IBaseRepository<>), typeof(BaseEFCoreRepository<>));
                services.AddScoped<ITourCompanyRepository, TourCompanyEFCoreRepository>();
            }
        }
    }
}
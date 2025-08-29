using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using AZF.InnerSource.Logging;
using Microsoft.Extensions.Logging;
using AZF.InnerSource.DotnetApiStarter.Shared.Middleware.RequestResponse;

namespace AZF.InnerSource.DotnetApiStarter.Shared.Middleware.RequestLogging
{
    public static class RequestResponseLogFilterExtensions
    {
        public static IServiceCollection AddRequestResponseLogging(this IServiceCollection services)
        {
            services.AddScoped<RequestResponseLogFilter>(provider =>
            {
                var logger = provider.GetRequiredService<ILogger<RequestResponseLogFilter>>();
                var loggingService = provider.GetRequiredService<ILoggingService>();
                return new RequestResponseLogFilter(logger, loggingService);
            });

            services.Configure<MvcOptions>(options =>
            {
                options.Filters.Add<RequestResponseLogFilter>();
            });

            return services;
        }
    }
}
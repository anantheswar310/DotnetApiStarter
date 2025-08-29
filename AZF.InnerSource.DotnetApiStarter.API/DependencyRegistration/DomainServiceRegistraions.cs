using AZF.InnerSource.DotnetApiStarter.Application;
using AZF.InnerSource.DotnetApiStarter.Application.Validators;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Domain;
using FluentValidation;

namespace AZF.InnerSource.DotnetApiStarter.API.DependencyRegistration
{
    public static class DomainServiceRegistraions
    {
        public static void AddDomainServices(this IServiceCollection services)
        {
            services.AddScoped(typeof(IBaseDomainService<>), typeof(BaseDomainService<>));
            services.AddScoped<ITourCompanyDomainService, TourCompanyDomainService>();
        }

        public static void AddBusinessValidators(this IServiceCollection services)
        {
            services.AddScoped<IValidator<TourCompany>, TourCompanyValidator>();
        }
    }
}
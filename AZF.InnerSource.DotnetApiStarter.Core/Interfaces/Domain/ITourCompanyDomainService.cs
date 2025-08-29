using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Shared.Models;

namespace AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Domain
{
    public interface ITourCompanyDomainService : IBaseDomainService<TourCompany>
    {
        Task<Result<IEnumerable<TourCompany>>> GetByCountryAsync(string country);
        Task<Result<IEnumerable<TourCompany>>> GetActiveCompaniesAsync();
        Task<Result<IEnumerable<TourCompany>>> GetByRatingAsync(int minRating);
    }
}
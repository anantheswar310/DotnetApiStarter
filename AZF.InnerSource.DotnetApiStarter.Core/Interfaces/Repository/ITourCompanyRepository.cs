using AZF.InnerSource.DotnetApiStarter.Core.Entities;

namespace AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Repository
{
    public interface ITourCompanyRepository : IBaseRepository<TourCompany>
    {
        Task<IEnumerable<TourCompany>> GetByCountryAsync(string country);
        Task<IEnumerable<TourCompany>> GetActiveCompaniesAsync();
        Task<IEnumerable<TourCompany>> GetByRatingAsync(int minRating);
    }
}
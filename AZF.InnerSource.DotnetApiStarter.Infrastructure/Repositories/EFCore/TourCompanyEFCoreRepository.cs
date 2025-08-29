using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Repository;
using AZF.InnerSource.DotnetApiStarter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AZF.InnerSource.DotnetApiStarter.Infrastructure.Repositories
{
    public class TourCompanyEFCoreRepository : BaseEFCoreRepository<TourCompany>, ITourCompanyRepository
    {
        public TourCompanyEFCoreRepository(ApplicationDbContext context, ILogger<TourCompanyEFCoreRepository> logger)
            : base(context, logger)
        {
        }

        public async Task<IEnumerable<TourCompany>> GetByCountryAsync(string country)
        {
            try
            {
                return await _dbSet
                    .Where(tc => tc.Country == country && tc.IsActive)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tour companies by country {Country}", country);
                throw;
            }
        }

        public async Task<IEnumerable<TourCompany>> GetActiveCompaniesAsync()
        {
            try
            {
                return await _dbSet
                    .Where(tc => tc.IsActive)
                    .OrderBy(tc => tc.Name)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting active tour companies");
                throw;
            }
        }

        public async Task<IEnumerable<TourCompany>> GetByRatingAsync(int minRating)
        {
            try
            {
                return await _dbSet
                    .Where(tc => tc.Rating >= minRating && tc.IsActive)
                    .OrderByDescending(tc => tc.Rating)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tour companies by rating {Rating}", minRating);
                throw;
            }
        }
    }
}
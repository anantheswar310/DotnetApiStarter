using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Domain;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Repository;
using AZF.InnerSource.DotnetApiStarter.Shared.Models;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace AZF.InnerSource.DotnetApiStarter.Application
{
    public class TourCompanyDomainService : BaseDomainService<TourCompany>, ITourCompanyDomainService
    {
        private readonly ITourCompanyRepository _tourCompanyRepository;

        public TourCompanyDomainService(
            ITourCompanyRepository repository,
            ILogger<TourCompanyDomainService> logger,
            IValidator<TourCompany>? validator = null)
            : base(repository, logger, validator)
        {
            _tourCompanyRepository = repository;
        }

        public async Task<Result<IEnumerable<TourCompany>>> GetByCountryAsync(string country)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(country))
                {
                    return Result<IEnumerable<TourCompany>>.ValidationFailure(
                        new List<string> { "Country cannot be empty" });
                }

                var companies = await _tourCompanyRepository.GetByCountryAsync(country);
                return Result<IEnumerable<TourCompany>>.Success(companies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tour companies by country {Country}", country);
                return Result<IEnumerable<TourCompany>>.Failure("An error occurred while retrieving tour companies");
            }
        }

        public async Task<Result<IEnumerable<TourCompany>>> GetActiveCompaniesAsync()
        {
            try
            {
                var companies = await _tourCompanyRepository.GetActiveCompaniesAsync();
                return Result<IEnumerable<TourCompany>>.Success(companies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting active tour companies");
                return Result<IEnumerable<TourCompany>>.Failure("An error occurred while retrieving active tour companies");
            }
        }

        public async Task<Result<IEnumerable<TourCompany>>> GetByRatingAsync(int minRating)
        {
            try
            {
                if (minRating < 0 || minRating > 5)
                {
                    return Result<IEnumerable<TourCompany>>.ValidationFailure(
                        new List<string> { "Rating must be between 0 and 5" });
                }

                var companies = await _tourCompanyRepository.GetByRatingAsync(minRating);
                return Result<IEnumerable<TourCompany>>.Success(companies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tour companies by rating {MinRating}", minRating);
                return Result<IEnumerable<TourCompany>>.Failure("An error occurred while retrieving tour companies");
            }
        }

        protected override async Task<Result<TourCompany>> ValidateBusinessRulesForCreateAsync(TourCompany entity)
        {
            // Check for duplicate email
            var existingCompany = await _tourCompanyRepository.FirstOrDefaultAsync(tc => tc.Email == entity.Email);
            if (existingCompany != null)
            {
                return Result<TourCompany>.ValidationFailure(
                    new List<string> { "A tour company with this email already exists" });
            }

            return Result<TourCompany>.Success(entity);
        }

        protected override async Task<Result<TourCompany>> ValidateBusinessRulesForUpdateAsync(TourCompany entity, TourCompany existingEntity)
        {
            // Check for duplicate email (excluding current entity)
            var duplicateCompany = await _tourCompanyRepository.FirstOrDefaultAsync(
                tc => tc.Email == entity.Email && tc.Id != entity.Id);

            if (duplicateCompany != null)
            {
                return Result<TourCompany>.ValidationFailure(
                    new List<string> { "A tour company with this email already exists" });
            }

            return Result<TourCompany>.Success(entity);
        }
    }
}
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Domain;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Repository;
using AZF.InnerSource.DotnetApiStarter.Shared.Models;
using FluentValidation;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;

namespace AZF.InnerSource.DotnetApiStarter.Application
{
    public class BaseDomainService<T> : IBaseDomainService<T> where T : BaseEntity
    {
        protected readonly IBaseRepository<T> _repository;
        protected readonly ILogger<BaseDomainService<T>> _logger;
        protected readonly IValidator<T>? _validator;

        public BaseDomainService(
            IBaseRepository<T> repository,
            ILogger<BaseDomainService<T>> logger,
            IValidator<T>? validator = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _validator = validator;
        }

        public virtual async Task<Result<T>> GetByIdAsync(Guid id)
        {
            try
            {
                if (id == Guid.Empty)
                {
                    return Result<T>.ValidationFailure(new List<string> { "Id must be a valid GUID" });
                }

                var entity = await _repository.GetByIdAsync(id);

                if (entity == null)
                {
                    return Result<T>.Failure($"Entity with id {id} not found");
                }

                return Result<T>.Success(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting entity by id {Id}", id);
                return Result<T>.Failure("An error occurred while retrieving the entity");
            }
        }

        public virtual async Task<Result<IEnumerable<T>>> GetAllAsync()
        {
            try
            {
                var entities = await _repository.GetAllAsync();
                return Result<IEnumerable<T>>.Success(entities);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all entities");
                return Result<IEnumerable<T>>.Failure("An error occurred while retrieving entities");
            }
        }

        // Updated method to support QueryParameters with filtering
        public virtual async Task<Result<PagedResult<T>>> GetAllAsync(QueryParameters queryParams, Expression<Func<T, bool>>? filter = null)
        {
            try
            {
                if (queryParams.Page <= 0 || queryParams.PageSize <= 0)
                {
                    return Result<PagedResult<T>>.ValidationFailure(
                        new List<string> { "Page and PageSize must be greater than 0" });
                }

                // Apply search filter if provided
                Expression<Func<T, bool>>? searchFilter = filter;

                // Build orderBy expression if SortBy is provided
                Expression<Func<T, object>>? orderBy = null;
                if (!string.IsNullOrWhiteSpace(queryParams.SortBy))
                {
                    var param = Expression.Parameter(typeof(T), "x");
                    var property = Expression.PropertyOrField(param, queryParams.SortBy);
                    var convert = Expression.Convert(property, typeof(object));
                    orderBy = Expression.Lambda<Func<T, object>>(convert, param);
                }

                var pagedResult = await _repository.GetPagedAsync(
                    queryParams.Page,
                    queryParams.PageSize,
                    searchFilter,
                    orderBy,
                    !queryParams.SortDescending // ascending if not descending
                );
                return Result<PagedResult<T>>.Success(pagedResult);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting paged entities with query parameters");
                return Result<PagedResult<T>>.Failure("An error occurred while retrieving entities");
            }
        }

        public virtual async Task<Result<PagedResult<T>>> GetPagedAsync(int page, int pageSize,
            Expression<Func<T, bool>>? filter = null)
        {
            try
            {
                if (page <= 0 || pageSize <= 0)
                {
                    return Result<PagedResult<T>>.ValidationFailure(
                        new List<string> { "Page and PageSize must be greater than 0" });
                }

                var pagedResult = await _repository.GetPagedAsync(page, pageSize, filter);
                return Result<PagedResult<T>>.Success(pagedResult);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting paged entities");
                return Result<PagedResult<T>>.Failure("An error occurred while retrieving entities");
            }
        }

        public virtual async Task<Result<T>> CreateAsync(T entity)
        {
            try
            {
                var validationResult = await ValidateEntityAsync(entity);
                if (!validationResult.IsValid)
                {
                    return Result<T>.ValidationFailure(validationResult.Errors);
                }

                var businessValidationResult = await ValidateBusinessRulesForCreateAsync(entity);
                if (!businessValidationResult.IsSuccess)
                {
                    return businessValidationResult;
                }

                // Set audit fields
                entity.CreatedAt = DateTime.UtcNow;
                entity.UpdatedAt = DateTime.UtcNow;

                var createdEntity = await _repository.CreateAsync(entity);
                return Result<T>.Success(createdEntity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating entity");
                return Result<T>.Failure("An error occurred while creating the entity");
            }
        }

        public virtual async Task<Result<T>> UpdateAsync(Guid id, T entity)
        {
            try
            {
                if (id == Guid.Empty)
                {
                    return Result<T>.ValidationFailure(new List<string> { "Id must be a valid GUID" });
                }

                var existingEntity = await _repository.GetByIdAsync(id);
                if (existingEntity == null)
                {
                    return Result<T>.Failure($"Entity with id {id} not found");
                }

                var validationResult = await ValidateEntityAsync(entity);
                if (!validationResult.IsValid)
                {
                    return Result<T>.ValidationFailure(validationResult.Errors);
                }

                // Preserve audit fields and set update timestamp
                entity.Id = id;
                entity.CreatedAt = existingEntity.CreatedAt;
                entity.CreatedBy = existingEntity.CreatedBy;
                entity.UpdatedAt = DateTime.UtcNow;

                var businessValidationResult = await ValidateBusinessRulesForUpdateAsync(entity, existingEntity);
                if (!businessValidationResult.IsSuccess)
                {
                    return businessValidationResult;
                }

                var updatedEntity = await _repository.UpdateAsync(entity);
                return Result<T>.Success(updatedEntity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating entity with id {Id}", id);
                return Result<T>.Failure("An error occurred while updating the entity");
            }
        }

        public virtual async Task<Result<bool>> DeleteAsync(Guid id)
        {
            try
            {
                if (id == Guid.Empty)
                {
                    return Result<bool>.ValidationFailure(new List<string> { "Id must be a valid GUID" });
                }

                var entity = await _repository.GetByIdAsync(id);
                if (entity == null)
                {
                    return Result<bool>.Failure($"Entity with id {id} not found");
                }

                var businessValidationResult = await ValidateBusinessRulesForDeleteAsync(entity);
                if (!businessValidationResult.IsSuccess)
                {
                    return businessValidationResult;
                }

                await _repository.DeleteAsync(id);
                return Result<bool>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting entity with id {Id}", id);
                return Result<bool>.Failure("An error occurred while deleting the entity");
            }
        }

        public virtual async Task<Result<bool>> ExistsAsync(Guid id)
        {
            try
            {
                if (id == Guid.Empty)
                {
                    return Result<bool>.ValidationFailure(new List<string> { "Id must be a valid GUID" });
                }

                var exists = await _repository.ExistsAsync(e => e.Id == id);
                return Result<bool>.Success(exists);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if entity exists with id {Id}", id);
                return Result<bool>.Failure("An error occurred while checking entity existence");
            }
        }

        public virtual async Task<Result<int>> CountAsync()
        {
            try
            {
                var count = await _repository.CountAsync();
                return Result<int>.Success(count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error counting entities");
                return Result<int>.Failure("An error occurred while counting entities");
            }
        }

        protected virtual async Task<ValidationResult> ValidateEntityAsync(T entity)
        {
            if (_validator == null)
            {
                // If no validator is provided, consider the entity valid
                return new ValidationResult { IsValid = true, Errors = new List<string>() };
            }

            var validationResult = await _validator.ValidateAsync(entity);

            return new ValidationResult
            {
                IsValid = validationResult.IsValid,
                Errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList()
            };
        }

        protected virtual async Task<Result<T>> ValidateBusinessRulesForCreateAsync(T entity)
        {
            // Override in derived classes for specific business rules
            await Task.CompletedTask; // Simulate async operation
            return Result<T>.Success(entity);
        }

        protected virtual async Task<Result<T>> ValidateBusinessRulesForUpdateAsync(T entity, T existingEntity)
        {
            // Override in derived classes for specific business rules
            await Task.CompletedTask; // Simulate async operation
            return Result<T>.Success(entity);
        }

        protected virtual async Task<Result<bool>> ValidateBusinessRulesForDeleteAsync(T entity)
        {
            // Override in derived classes for specific business rules
            await Task.CompletedTask; // Simulate async operation
            return Result<bool>.Success(true);
        }

        protected class ValidationResult
        {
            public bool IsValid { get; set; }
            public List<string> Errors { get; set; } = new();
        }
    }
}
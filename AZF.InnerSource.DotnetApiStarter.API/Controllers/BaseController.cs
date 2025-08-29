using Microsoft.AspNetCore.Mvc;
using System.Linq.Expressions;
using AutoMapper;
using AZF.InnerSource.DotnetApiStarter.Shared.Models;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Domain;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using Microsoft.AspNetCore.RateLimiting;

namespace AZF.InnerSource.DotnetApiStarter.API.Controllers
{
    [EnableRateLimiting("ApiPolicy")]
    public abstract class BaseController<TEntity, TCreateDto, TUpdateDto, TResponseDto> : ControllerBase
        where TEntity : BaseEntity
        where TCreateDto : class
        where TUpdateDto : class
        where TResponseDto : class
    {
        protected readonly IBaseDomainService<TEntity> _domainService;
        protected readonly IMapper _mapper;
        protected readonly ILogger _logger;

        protected BaseController(
            IBaseDomainService<TEntity> domainService,
            IMapper mapper,
            ILogger logger)
        {
            _domainService = domainService;
            _mapper = mapper;
            _logger = logger;
        }

        [HttpGet]
        public virtual async Task<ActionResult<ApiResponse<PagedResult<TResponseDto>>>> GetAll([FromQuery] QueryParameters queryParams)
        {
            try
            {
                var filterExpression = BuildFilterExpression(queryParams);
                var result = await _domainService.GetAllAsync(queryParams, filterExpression);

                if (!result.IsSuccess)
                {
                    return BadRequest(ApiResponse<PagedResult<TResponseDto>>.ErrorResponse(result.Error!));
                }

                var dtos = _mapper.Map<IEnumerable<TResponseDto>>(result.Data?.Data);

                var pagedResult = new PagedResult<TResponseDto>
                {
                    Data = dtos,
                    TotalCount = result.Data?.TotalCount ?? 0,
                    Page = result.Data?.Page ?? 1,
                    PageSize = result.Data?.PageSize ?? 10
                };

                return Ok(ApiResponse<PagedResult<TResponseDto>>.SuccessResponse(pagedResult));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while getting all {EntityType}", typeof(TEntity).Name);
                return StatusCode(500, ApiResponse<PagedResult<TResponseDto>>.ErrorResponse("An error occurred while processing your request."));
            }
        }

        [HttpGet("{id}")]
        public virtual async Task<ActionResult<ApiResponse<TResponseDto>>> GetById(Guid id)
        {
            try
            {
                var result = await _domainService.GetByIdAsync(id);

                if (!result.IsSuccess)
                {
                    return NotFound(ApiResponse<TResponseDto>.ErrorResponse(result.Error!));
                }

                var dto = _mapper.Map<TResponseDto>(result.Data);
                return Ok(ApiResponse<TResponseDto>.SuccessResponse(dto));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while getting {EntityType} with id {Id}", typeof(TEntity).Name, id);
                return StatusCode(500, ApiResponse<TResponseDto>.ErrorResponse("An error occurred while processing your request."));
            }
        }

        [HttpPost]
        public virtual async Task<ActionResult<ApiResponse<TResponseDto>>> Create([FromBody] TCreateDto createDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.SelectMany(x => x.Value!.Errors.Select(e => e.ErrorMessage)).ToList();
                    return BadRequest(ApiResponse<TResponseDto>.ErrorResponse("Validation failed", errors));
                }

                var entity = _mapper.Map<TEntity>(createDto);
                var result = await _domainService.CreateAsync(entity);

                if (!result.IsSuccess)
                {
                    return result.ValidationErrors.Any()
                        ? BadRequest(ApiResponse<TResponseDto>.ErrorResponse(result.Error!, result.ValidationErrors))
                        : BadRequest(ApiResponse<TResponseDto>.ErrorResponse(result.Error!));
                }

                var dto = _mapper.Map<TResponseDto>(result.Data);
                return CreatedAtAction(nameof(GetById), new { id = GetEntityId(result.Data!) }, ApiResponse<TResponseDto>.SuccessResponse(dto));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating {EntityType}", typeof(TEntity).Name);
                return StatusCode(500, ApiResponse<TResponseDto>.ErrorResponse("An error occurred while processing your request."));
            }
        }

        [HttpPut("{id}")]
        public virtual async Task<ActionResult<ApiResponse<TResponseDto>>> Update(Guid id, [FromBody] TUpdateDto updateDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.SelectMany(x => x.Value!.Errors.Select(e => e.ErrorMessage)).ToList();
                    return BadRequest(ApiResponse<TResponseDto>.ErrorResponse("Validation failed", errors));
                }

                var entity = _mapper.Map<TEntity>(updateDto);
                var result = await _domainService.UpdateAsync(id, entity);

                if (!result.IsSuccess)
                {
                    return result.ValidationErrors.Any()
                        ? BadRequest(ApiResponse<TResponseDto>.ErrorResponse(result.Error!, result.ValidationErrors))
                        : BadRequest(ApiResponse<TResponseDto>.ErrorResponse(result.Error!));
                }

                var dto = _mapper.Map<TResponseDto>(result.Data);
                return Ok(ApiResponse<TResponseDto>.SuccessResponse(dto));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating {EntityType} with id {Id}", typeof(TEntity).Name, id);
                return StatusCode(500, ApiResponse<TResponseDto>.ErrorResponse("An error occurred while processing your request."));
            }
        }

        [HttpDelete("{id}")]
        public virtual async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
        {
            try
            {
                var result = await _domainService.DeleteAsync(id);

                if (!result.IsSuccess)
                {
                    return NotFound(ApiResponse<bool>.ErrorResponse(result.Error!));
                }

                return Ok(ApiResponse<bool>.SuccessResponse(true));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting {EntityType} with id {Id}", typeof(TEntity).Name, id);
                return StatusCode(500, ApiResponse<bool>.ErrorResponse("An error occurred while processing your request."));
            }
        }

        [HttpGet("exists/{id}")]
        public async Task<ActionResult<ApiResponse<bool>>> Exists(Guid id)
        {
            var result = await _domainService.ExistsAsync(id);

            if (!result.IsSuccess)
            {
                return result.ValidationErrors.Any()
                    ? BadRequest(ApiResponse<bool>.ErrorResponse(result.Error!, result.ValidationErrors))
                    : BadRequest(ApiResponse<bool>.ErrorResponse(result.Error!));
            }

            return Ok(ApiResponse<bool>.SuccessResponse(result.Data));
        }

        [HttpGet("count")]
        public async Task<ActionResult<ApiResponse<int>>> Count()
        {
            var result = await _domainService.CountAsync();

            if (!result.IsSuccess)
            {
                return BadRequest(ApiResponse<int>.ErrorResponse(result.Error!));
            }

            return Ok(ApiResponse<int>.SuccessResponse(result.Data));
        }

        // Abstract method to build filter expressions for search functionality
        protected abstract Expression<Func<TEntity, bool>>? BuildFilterExpression(QueryParameters queryParams);

        // Helper method to get entity ID - assumes all entities have an Id property
        protected virtual Guid GetEntityId(TEntity entity)
        {
            var idProperty = typeof(TEntity).GetProperty("Id");
            if (idProperty != null && idProperty.PropertyType == typeof(Guid))
            {
                return (Guid)idProperty.GetValue(entity)!;
            }
            throw new InvalidOperationException($"Entity {typeof(TEntity).Name} does not have a Guid Id property");
        }
    }
}
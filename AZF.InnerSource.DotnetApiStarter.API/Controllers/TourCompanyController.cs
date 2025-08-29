using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using System.Linq.Expressions;
using AutoMapper;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Shared.Models;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Domain;
using AZF.InnerSource.DotnetApiStarter.Core.DTOs;
using AZF.InnerSource.DotnetApiStarter.Core.DTOs.TourCompany;

namespace AZF.InnerSource.DotnetApiStarter.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TourCompanyController : BaseController<TourCompany, CreateTourCompanyDto, UpdateTourCompanyDto, TourCompanyResponseDto>
    {
        private readonly ITourCompanyDomainService _tourCompanyService;
        private new readonly IMapper _mapper;

        public TourCompanyController(
            ITourCompanyDomainService tourCompanyService,
            IMapper mapper,
            ILogger<TourCompanyController> logger)
            : base(tourCompanyService, mapper, logger)
        {
            _tourCompanyService = tourCompanyService;
            _mapper = mapper;
        }

        [HttpGet("country/{country}")]
        public async Task<ActionResult<ApiResponse<IEnumerable<TourCompanyResponseDto>>>> GetByCountry(string country)
        {
            var result = await _tourCompanyService.GetByCountryAsync(country);

            if (!result.IsSuccess)
            {
                return result.ValidationErrors.Any()
                    ? BadRequest(ApiResponse<IEnumerable<TourCompanyResponseDto>>.ErrorResponse(result.Error!, result.ValidationErrors))
                    : BadRequest(ApiResponse<IEnumerable<TourCompanyResponseDto>>.ErrorResponse(result.Error!));
            }

            var dtos = _mapper.Map<IEnumerable<TourCompanyResponseDto>>(result.Data);
            return Ok(ApiResponse<IEnumerable<TourCompanyResponseDto>>.SuccessResponse(dtos));
        }

        [HttpGet("active")]
        public async Task<ActionResult<ApiResponse<IEnumerable<TourCompanyResponseDto>>>> GetActiveCompanies()
        {
            var result = await _tourCompanyService.GetActiveCompaniesAsync();

            if (!result.IsSuccess)
            {
                return BadRequest(ApiResponse<IEnumerable<TourCompanyResponseDto>>.ErrorResponse(result.Error!));
            }

            var dtos = _mapper.Map<IEnumerable<TourCompanyResponseDto>>(result.Data);
            return Ok(ApiResponse<IEnumerable<TourCompanyResponseDto>>.SuccessResponse(dtos));
        }

        [HttpGet("rating/{minRating}")]
        public async Task<ActionResult<ApiResponse<IEnumerable<TourCompanyResponseDto>>>> GetByRating(int minRating)
        {
            var result = await _tourCompanyService.GetByRatingAsync(minRating);

            if (!result.IsSuccess)
            {
                return result.ValidationErrors.Any()
                    ? BadRequest(ApiResponse<IEnumerable<TourCompanyResponseDto>>.ErrorResponse(result.Error!, result.ValidationErrors))
                    : BadRequest(ApiResponse<IEnumerable<TourCompanyResponseDto>>.ErrorResponse(result.Error!));
            }

            var dtos = _mapper.Map<IEnumerable<TourCompanyResponseDto>>(result.Data);
            return Ok(ApiResponse<IEnumerable<TourCompanyResponseDto>>.SuccessResponse(dtos));
        }

        protected override Expression<Func<TourCompany, bool>>? BuildFilterExpression(QueryParameters queryParams)
        {
            if (string.IsNullOrWhiteSpace(queryParams.Search))
                return null;

            // var search = queryParams.Search.ToLower();
            // return tc => tc.Name.ToLower().Contains(search) ||
            //             (tc.Description != null && tc.Description.ToLower().Contains(search)) ||
            //             (tc.Country != null && tc.Country.ToLower().Contains(search)) ||
            //             (tc.City != null && tc.City.ToLower().Contains(search));

            var search = queryParams.Search;
            return tc => (tc.Name != null && tc.Name.Contains(search)) ||
                        (tc.Description != null && tc.Description.Contains(search)) ||
                        (tc.Country != null && tc.Country.Contains(search)) ||
                        (tc.City != null && tc.City.Contains(search));
        }
    }
}
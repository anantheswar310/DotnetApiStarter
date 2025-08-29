using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc;
using AZF.InnerSource.DotnetApiStarter.API.Controllers;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Core.DTOs.TourCompany;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Domain;
using AZF.InnerSource.DotnetApiStarter.Shared.Models;

namespace AZF.InnerSource.DotnetApiStarter.Tests
{
    public class TourCompanyControllerTests
    {
        private readonly Mock<ITourCompanyDomainService> _serviceMock;
        private readonly Mock<ILogger<TourCompanyController>> _loggerMock;
        private readonly TourCompanyController _controller;
        private readonly Mock<AutoMapper.IMapper> _mapperMock;

        public TourCompanyControllerTests()
        {
            _serviceMock = new Mock<ITourCompanyDomainService>();
            _mapperMock = new Mock<AutoMapper.IMapper>();
            _loggerMock = new Mock<ILogger<TourCompanyController>>();
            _controller = new TourCompanyController(_serviceMock.Object, _mapperMock.Object, _loggerMock.Object);
        }

        [Fact]
        public async Task GetByCountry_ReturnsOk_WhenSuccess()
        {
            var country = "USA";
            var companies = new List<TourCompany> { new TourCompany { Name = "A", Country = country } };
            var response = Result<IEnumerable<TourCompany>>.Success(companies);
            _serviceMock.Setup(s => s.GetByCountryAsync(country)).ReturnsAsync(response);

            var result = await _controller.GetByCountry(country);
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var apiResponse = Assert.IsType<ApiResponse<IEnumerable<TourCompanyResponseDto>>>(okResult.Value);
            Assert.True(apiResponse.Success);
        }

        [Fact]
        public async Task GetByCountry_ReturnsBadRequest_WhenErrorWithValidation()
        {
            var country = "USA";
            var response = Result<IEnumerable<TourCompany>>.Failure("Validation error");
            _serviceMock.Setup(s => s.GetByCountryAsync(country)).ReturnsAsync(response);

            var result = await _controller.GetByCountry(country);
            var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
            var apiResponse = Assert.IsType<ApiResponse<IEnumerable<TourCompanyResponseDto>>>(badRequest.Value);
            Assert.False(apiResponse.Success);
            //Assert.Contains("Validation error", apiResponse.Errors);
        }

        [Fact]
        public async Task GetByCountry_ReturnsBadRequest_WhenErrorWithoutValidation()
        {
            var country = "USA";
            var response = Result<IEnumerable<TourCompany>>.Failure("Error");
            _serviceMock.Setup(s => s.GetByCountryAsync(country)).ReturnsAsync(response);

            var result = await _controller.GetByCountry(country);
            var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
            var apiResponse = Assert.IsType<ApiResponse<IEnumerable<TourCompanyResponseDto>>>(badRequest.Value);
            Assert.False(apiResponse.Success);
        }

        [Fact]
        public async Task GetActiveCompanies_ReturnsOk_WhenSuccess()
        {
            var companies = new List<TourCompany> { new TourCompany { Name = "A", IsActive = true } };
            var response = Result<IEnumerable<TourCompany>>.Success(companies);
            _serviceMock.Setup(s => s.GetActiveCompaniesAsync()).ReturnsAsync(response);

            var result = await _controller.GetActiveCompanies();
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var apiResponse = Assert.IsType<ApiResponse<IEnumerable<TourCompanyResponseDto>>>(okResult.Value);
            Assert.True(apiResponse.Success);
        }

        [Fact]
        public async Task GetActiveCompanies_ReturnsBadRequest_WhenError()
        {
            var response = Result<IEnumerable<TourCompany>>.Failure("Error");
            _serviceMock.Setup(s => s.GetActiveCompaniesAsync()).ReturnsAsync(response);

            var result = await _controller.GetActiveCompanies();
            var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
            var apiResponse = Assert.IsType<ApiResponse<IEnumerable<TourCompanyResponseDto>>>(badRequest.Value);
            Assert.False(apiResponse.Success);
        }

        [Fact]
        public async Task GetByRating_ReturnsOk_WhenSuccess()
        {
            var minRating = 4;
            var companies = new List<TourCompany> { new TourCompany { Name = "A", Rating = minRating } };
            var response = Result<IEnumerable<TourCompany>>.Success(companies);
            _serviceMock.Setup(s => s.GetByRatingAsync(minRating)).ReturnsAsync(response);

            var result = await _controller.GetByRating(minRating);
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var apiResponse = Assert.IsType<ApiResponse<IEnumerable<TourCompanyResponseDto>>>(okResult.Value);
            Assert.True(apiResponse.Success);
        }

        [Fact]
        public async Task GetByRating_ReturnsBadRequest_WhenErrorWithValidation()
        {
            var minRating = 4;
            var response = Result<IEnumerable<TourCompany>>.Failure("Validation error");
            _serviceMock.Setup(s => s.GetByRatingAsync(minRating)).ReturnsAsync(response);

            var result = await _controller.GetByRating(minRating);
            var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
            var apiResponse = Assert.IsType<ApiResponse<IEnumerable<TourCompanyResponseDto>>>(badRequest.Value);
            Assert.False(apiResponse.Success);
            //Assert.Contains("Validation error", apiResponse.Errors);
        }

        [Fact]
        public async Task GetByRating_ReturnsBadRequest_WhenErrorWithoutValidation()
        {
            var minRating = 4;
            var response = Result<IEnumerable<TourCompany>>.Failure("Error");
            _serviceMock.Setup(s => s.GetByRatingAsync(minRating)).ReturnsAsync(response);

            var result = await _controller.GetByRating(minRating);
            var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
            var apiResponse = Assert.IsType<ApiResponse<IEnumerable<TourCompanyResponseDto>>>(badRequest.Value);
            Assert.False(apiResponse.Success);
        }
    }
}
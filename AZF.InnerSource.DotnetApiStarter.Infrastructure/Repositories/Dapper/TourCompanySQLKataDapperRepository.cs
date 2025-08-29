using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Repository;
using Dapper;
using Microsoft.Extensions.Logging;
using SqlKata;
using SqlKata.Compilers;

namespace AZF.InnerSource.DotnetApiStarter.Infrastructure.Repositories.Dapper
{
    public class TourCompanySQLKataDapperRepository : BaseSqlKataDapperRepository<TourCompany>, ITourCompanyRepository
    {
        private readonly IConnectionFactory _connectionFactory;
        private readonly PostgresCompiler _compiler;
        private readonly ILogger<TourCompanySQLKataDapperRepository> _logger;
        private const string TableName = "tour_company";

        public TourCompanySQLKataDapperRepository(
            IConnectionFactory connectionFactory,
            ILogger<TourCompanySQLKataDapperRepository> logger)
            : base(connectionFactory)
        {
            _connectionFactory = connectionFactory;
            _compiler = new PostgresCompiler();
            _logger = logger;
        }

        public async Task<IEnumerable<TourCompany>> GetByCountryAsync(string country)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .Where("country", country)
                    .Where("is_active", true)
                    .Where("is_deleted", false);

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                return await connection.QueryAsync<TourCompany>(sql.Sql, sql.NamedBindings);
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
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .Where("is_active", true)
                    .Where("is_deleted", false)
                    .OrderBy("name");

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                return await connection.QueryAsync<TourCompany>(sql.Sql, sql.NamedBindings);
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
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .Where("rating", ">=", minRating)
                    .Where("is_active", true)
                    .Where("is_deleted", false)
                    .OrderByDesc("rating");

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                return await connection.QueryAsync<TourCompany>(sql.Sql, sql.NamedBindings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tour companies by rating {Rating}", minRating);
                throw;
            }
        }

        // Additional useful methods that extend the base functionality

        public async Task<IEnumerable<TourCompany>> GetByCityAsync(string city)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .Where("city", city)
                    .Where("is_active", true)
                    .Where("is_deleted", false)
                    .OrderBy("name");

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                return await connection.QueryAsync<TourCompany>(sql.Sql, sql.NamedBindings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tour companies by city {City}", city);
                throw;
            }
        }

        public async Task<IEnumerable<TourCompany>> SearchByNameAsync(string searchTerm)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .WhereContains("name", searchTerm)
                    .Where("is_active", true)
                    .Where("is_deleted", false)
                    .OrderBy("name");

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                return await connection.QueryAsync<TourCompany>(sql.Sql, sql.NamedBindings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching tour companies by name {SearchTerm}", searchTerm);
                throw;
            }
        }

        public async Task<TourCompany?> GetByEmailAsync(string email)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .Where("email", email)
                    .Where("is_deleted", false);

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                return await connection.QueryFirstOrDefaultAsync<TourCompany>(sql.Sql, sql.NamedBindings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tour company by email {Email}", email);
                throw;
            }
        }

        public async Task<IEnumerable<TourCompany>> GetTopRatedCompaniesAsync(int count = 10)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .Where("is_active", true)
                    .Where("is_deleted", false)
                    .WhereNotNull("rating")
                    .OrderByDesc("rating")
                    .OrderBy("name")
                    .Limit(count);

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                return await connection.QueryAsync<TourCompany>(sql.Sql, sql.NamedBindings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting top rated tour companies");
                throw;
            }
        }

        public async Task<int> GetCompanyCountByCountryAsync(string country)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .Where("country", country)
                    .Where("is_active", true)
                    .Where("is_deleted", false)
                    .AsCount();

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                return await connection.QueryFirstAsync<int>(sql.Sql, sql.NamedBindings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting company count by country {Country}", country);
                throw;
            }
        }

        public async Task<bool> ExistsByEmailAsync(string email)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .Where("email", email)
                    .Where("is_deleted", false)
                    .AsCount();

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                var count = await connection.QueryFirstAsync<int>(sql.Sql, sql.NamedBindings);
                return count > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if tour company exists by email {Email}", email);
                throw;
            }
        }

        public async Task<IEnumerable<TourCompany>> GetCompaniesByRatingRangeAsync(int minRating, int maxRating)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();

                var query = new Query(TableName)
                    .Where("rating", ">=", minRating)
                    .Where("rating", "<=", maxRating)
                    .Where("is_active", true)
                    .Where("is_deleted", false)
                    .OrderByDesc("rating")
                    .OrderBy("name");

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                return await connection.QueryAsync<TourCompany>(sql.Sql, sql.NamedBindings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tour companies by rating range {MinRating}-{MaxRating}", minRating, maxRating);
                throw;
            }
        }

        public async Task<bool> UpdateCompanyStatusAsync(Guid id, bool isActive)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();

                var updateData = new Dictionary<string, object>
                {
                    ["is_active"] = isActive,
                    ["updated_at"] = DateTime.UtcNow
                    // ["updated_by"] = currentUserId // Set this based on your auth context
                };

                var query = new Query(TableName)
                    .Where("id", id)
                    .Where("is_deleted", false)
                    .AsUpdate(updateData);

                var sql = _compiler.Compile(query);

                _logger.LogDebug("Executing query: {Sql} with parameters: {@Parameters}",
                    sql.Sql, sql.NamedBindings);

                var rowsAffected = await connection.ExecuteAsync(sql.Sql, sql.NamedBindings);
                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating company status for ID {Id}", id);
                throw;
            }
        }
    }
}
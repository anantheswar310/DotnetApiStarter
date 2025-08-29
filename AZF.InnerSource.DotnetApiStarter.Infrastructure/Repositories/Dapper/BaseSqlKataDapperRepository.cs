using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Repository;
using AZF.InnerSource.DotnetApiStarter.Shared.Models;
using Dapper;
using Npgsql;
using SqlKata;
using SqlKata.Compilers;


namespace AZF.InnerSource.DotnetApiStarter.Infrastructure.Repositories.Dapper
{

    public class BaseSqlKataDapperRepository<T> : IBaseRepository<T> where T : BaseEntity
    {
        private readonly IConnectionFactory _connectionFactory;
        private readonly PostgresCompiler _compiler;
        private readonly string _tableName;

        public BaseSqlKataDapperRepository(IConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
            _compiler = new PostgresCompiler();
            _tableName = GetTableName();
        }

        private string GetTableName()
        {
            var tableName = typeof(T).Name;
            // Convert to snake_case for PostgreSQL convention
            return ExpressionToSqlKataConverter.ToSnakeCase(tableName);
        }

        private IDbConnection GetConnection()
        {
            var connection = _connectionFactory.CreateConnection();
            if (connection.State != ConnectionState.Open)
            {
                connection.Open();
            }
            return connection;
        }

        // Apply soft delete filter to exclude deleted records by default
        private Query ApplySoftDeleteFilter(Query query)
        {
            return query.Where("is_deleted", false);
        }

        public void Dispose()
        {
            // No-op: connections are managed per operation
        }

        public async Task<T?> GetByIdAsync(Guid id)
        {
            var connection = GetConnection();
            var query = new Query(_tableName).Where("id", id);
            query = ApplySoftDeleteFilter(query);
            var sql = _compiler.Compile(query);

            return await connection.QueryFirstOrDefaultAsync<T>(sql.Sql, sql.NamedBindings);
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            var connection = GetConnection();
            var query = new Query(_tableName);
            query = ApplySoftDeleteFilter(query);
            var sql = _compiler.Compile(query);

            return await connection.QueryAsync<T>(sql.Sql, sql.NamedBindings);
        }

        public async Task<PagedResult<T>> GetPagedAsync(int page, int pageSize,
            Expression<Func<T, bool>>? filter = null,
            Expression<Func<T, object>>? orderBy = null,
            bool ascending = true)
        {
            var connection = GetConnection();

            var query = new Query(_tableName);
            //query = ApplySoftDeleteFilter(query);

            if (filter != null)
            {
                // Case-insensitive filtering: wrap column and value in LOWER()
                query = ExpressionToSqlKataConverter.ApplyWhere(query, filter, ignoreCase: true);
            }

            if (orderBy != null)
            {
                // Case-insensitive ordering: wrap column in LOWER()
                query = ExpressionToSqlKataConverter.ApplyOrderBy(query, orderBy, ascending, ignoreCase: true);
            }

            // Get total count
            var countQuery = query.Clone().AsCount();
            var countSql = _compiler.Compile(countQuery);
            var totalCount = await connection.QueryFirstAsync<int>(countSql.Sql, countSql.NamedBindings);

            // Get paged data
            var pagedQuery = query.Skip((page - 1) * pageSize).Take(pageSize);
            var pagedSql = _compiler.Compile(pagedQuery);
            var items = await connection.QueryAsync<T>(pagedSql.Sql, pagedSql.NamedBindings);

            return new PagedResult<T>
            {
                Data = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
        {
            var connection = GetConnection();
            var query = new Query(_tableName);
            query = ApplySoftDeleteFilter(query);
            query = ExpressionToSqlKataConverter.ApplyWhere(query, predicate);
            var sql = _compiler.Compile(query);

            return await connection.QueryAsync<T>(sql.Sql, sql.NamedBindings);
        }

        public async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
        {
            var connection = GetConnection();
            var query = new Query(_tableName);
            query = ApplySoftDeleteFilter(query);
            query = ExpressionToSqlKataConverter.ApplyWhere(query, predicate);
            var sql = _compiler.Compile(query);

            return await connection.QueryFirstOrDefaultAsync<T>(sql.Sql, sql.NamedBindings);
        }

        public async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate)
        {
            var connection = GetConnection();
            var query = new Query(_tableName);
            query = ApplySoftDeleteFilter(query);
            query = ExpressionToSqlKataConverter.ApplyWhere(query, predicate);
            query = query.AsCount();
            var sql = _compiler.Compile(query);

            var count = await connection.QueryFirstAsync<int>(sql.Sql, sql.NamedBindings);
            return count > 0;
        }

        public async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
        {
            var connection = GetConnection();
            var query = new Query(_tableName);
            query = ApplySoftDeleteFilter(query);

            if (predicate != null)
            {
                query = ExpressionToSqlKataConverter.ApplyWhere(query, predicate);
            }

            query = query.AsCount();
            var sql = _compiler.Compile(query);

            return await connection.QueryFirstAsync<int>(sql.Sql, sql.NamedBindings);
        }

        public async Task<T> CreateAsync(T entity)
        {
            var connection = GetConnection();

            entity.Id = entity.Id == Guid.Empty ? Guid.NewGuid() : entity.Id;
            entity.CreatedAt = DateTime.UtcNow;
            entity.UpdatedAt = null; // UpdatedAt should be null on creation
                                     // CreatedBy should be set by calling code or via dependency injection
                                     // entity.CreatedBy = currentUserId; // Set this based on your auth context

            var properties = GetEntityProperties(entity, excludeId: false);
            var columns = properties.Keys.ToArray();
            var values = properties.Values.ToArray();

            var query = new Query(_tableName).AsInsert(columns, values);
            var sql = _compiler.Compile(query);

            await connection.ExecuteAsync(sql.Sql, sql.NamedBindings);
            return entity;
        }

        public async Task<T> UpdateAsync(T entity)
        {
            var connection = GetConnection();

            entity.UpdatedAt = DateTime.UtcNow;
            // entity.UpdatedBy = currentUserId; // Set this based on your auth context

            var properties = GetEntityProperties(entity, excludeId: true);
            var query = new Query(_tableName).Where("id", entity.Id).AsUpdate(properties);
            var sql = _compiler.Compile(query);

            await connection.ExecuteAsync(sql.Sql, sql.NamedBindings);
            return entity;
        }

        public async Task DeleteAsync(Guid id)
        {
            var connection = GetConnection();

            // Soft delete implementation
            var updateData = new Dictionary<string, object>
            {
                ["is_deleted"] = true,
                ["deleted_at"] = DateTime.UtcNow
                // ["deleted_by"] = currentUserId // Set this based on your auth context
            };

            var query = new Query(_tableName).Where("id", id).AsUpdate(updateData);
            var sql = _compiler.Compile(query);

            await connection.ExecuteAsync(sql.Sql, sql.NamedBindings);
        }

        public async Task DeleteAsync(T entity)
        {
            await DeleteAsync(entity.Id);
        }

        // Method for hard delete (if needed)
        public async Task HardDeleteAsync(Guid id)
        {
            var connection = GetConnection();
            var query = new Query(_tableName).Where("id", id).AsDelete();
            var sql = _compiler.Compile(query);

            await connection.ExecuteAsync(sql.Sql, sql.NamedBindings);
        }

        public async Task<IEnumerable<T>> CreateRangeAsync(IEnumerable<T> entities)
        {
            var connection = GetConnection();
            var entitiesList = entities.ToList();

            foreach (var entity in entitiesList)
            {
                entity.Id = entity.Id == Guid.Empty ? Guid.NewGuid() : entity.Id;
                entity.CreatedAt = DateTime.UtcNow;
                entity.UpdatedAt = null;
                // entity.CreatedBy = currentUserId; // Set this based on your auth context
            }

            if (entitiesList.Any())
            {
                var firstEntity = entitiesList.First();
                var properties = GetEntityProperties(firstEntity, excludeId: false);
                var columns = properties.Keys.ToArray();

                var values = entitiesList.Select(e => GetEntityProperties(e, excludeId: false).Values.ToArray()).ToArray();

                var query = new Query(_tableName).AsInsert(columns, values);
                var sql = _compiler.Compile(query);

                await connection.ExecuteAsync(sql.Sql, sql.NamedBindings);
            }

            return entitiesList;
        }

        public async Task UpdateRangeAsync(IEnumerable<T> entities)
        {
            var connection = GetConnection();

            foreach (var entity in entities)
            {
                entity.UpdatedAt = DateTime.UtcNow;
                // entity.UpdatedBy = currentUserId; // Set this based on your auth context
                await UpdateAsync(entity);
            }
        }

        public async Task DeleteRangeAsync(IEnumerable<T> entities)
        {
            var connection = GetConnection();
            var ids = entities.Select(e => e.Id).ToArray();

            // Soft delete implementation
            var updateData = new Dictionary<string, object>
            {
                ["is_deleted"] = true,
                ["deleted_at"] = DateTime.UtcNow
                // ["deleted_by"] = currentUserId // Set this based on your auth context
            };

            var query = new Query(_tableName).WhereIn("id", ids).AsUpdate(updateData);
            var sql = _compiler.Compile(query);

            await connection.ExecuteAsync(sql.Sql, sql.NamedBindings);
        }

        // Method for hard delete range (if needed)
        public async Task HardDeleteRangeAsync(IEnumerable<T> entities)
        {
            var connection = GetConnection();
            var ids = entities.Select(e => e.Id).ToArray();

            var query = new Query(_tableName).WhereIn("id", ids).AsDelete();
            var sql = _compiler.Compile(query);

            await connection.ExecuteAsync(sql.Sql, sql.NamedBindings);
        }

        private Dictionary<string, object?> GetEntityProperties(T entity, bool excludeId = false)
        {
            var properties = new Dictionary<string, object?>();
            var type = typeof(T);

            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (excludeId && prop.Name == "Id") continue;

                var columnName = ExpressionToSqlKataConverter.ToSnakeCase(prop.Name);
                var value = prop.GetValue(entity);
                properties[columnName] = value ?? GetDefaultValue(prop.PropertyType);
            }

            return properties;
        }

        private object? GetDefaultValue(Type type)
        {
            if (type.IsValueType)
            {
                return Activator.CreateInstance(type);
            }
            return null;
        }
    }
}
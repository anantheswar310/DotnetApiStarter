using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Repository;
using AZF.InnerSource.DotnetApiStarter.Infrastructure.Data;
using AZF.InnerSource.DotnetApiStarter.Shared.Models;

namespace AZF.InnerSource.DotnetApiStarter.Infrastructure.Repositories
{
    public class BaseEFCoreRepository<T> : IBaseRepository<T> where T : BaseEntity
    {
        protected readonly ApplicationDbContext _context;
        protected readonly DbSet<T> _dbSet;
        protected readonly ILogger<BaseEFCoreRepository<T>> _logger;

        public BaseEFCoreRepository(ApplicationDbContext context, ILogger<BaseEFCoreRepository<T>> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _dbSet = _context.Set<T>();
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public virtual async Task<T?> GetByIdAsync(Guid id)
        {
            try
            {
                return await _dbSet.FindAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting entity by id {Id}", id);
                throw;
            }
        }

        public virtual async Task<IEnumerable<T>> GetAllAsync()
        {
            try
            {
                return await _dbSet.ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all entities");
                throw;
            }
        }

        public virtual async Task<PagedResult<T>> GetPagedAsync(int page, int pageSize,
            Expression<Func<T, bool>>? filter = null,
            Expression<Func<T, object>>? orderBy = null,
            bool ascending = true)
        {
            try
            {
                var query = _dbSet.AsQueryable();

                if (filter != null)
                {
                    // Apply case-insensitive filter using EF.Functions
                    var caseInsensitiveFilter = MakeCaseInsensitive(filter);
                    query = query.Where(caseInsensitiveFilter);
                }

                var totalCount = await query.CountAsync();

                if (orderBy != null)
                {
                    query = ascending ? query.OrderBy(orderBy) : query.OrderByDescending(orderBy);
                }

                var data = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return new PagedResult<T>
                {
                    Data = data,
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize,
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting paged entities");
                throw;
            }
        }

        private Expression<Func<T, bool>> MakeCaseInsensitive(Expression<Func<T, bool>> filter)
        {
            var visitor = new CaseInsensitiveExpressionVisitor();
            var modifiedExpression = visitor.Visit(filter);
            return (Expression<Func<T, bool>>)modifiedExpression;
        }

        private class CaseInsensitiveExpressionVisitor : ExpressionVisitor
        {
            protected override Expression VisitMethodCall(MethodCallExpression node)
            {
                // Handle string methods that should be case-insensitive
                if (node.Method.DeclaringType == typeof(string) && node.Object != null)
                {
                    switch (node.Method.Name)
                    {
                        case "Contains":
                            if (node.Arguments.Count == 1)
                            {
                                // Use EF.Functions.Like with wildcards for case-insensitive contains
                                var efFunctionsLike = typeof(Microsoft.EntityFrameworkCore.EF)
                                    .GetMethod("Property", new[] { typeof(object), typeof(string) });

                                // Simple approach: convert both to lower case, but handle nulls
                                return CreateCaseInsensitiveStringComparison(node.Object, node.Arguments[0], "Contains");
                            }
                            break;

                        case "StartsWith":
                            if (node.Arguments.Count == 1)
                            {
                                return CreateCaseInsensitiveStringComparison(node.Object, node.Arguments[0], "StartsWith");
                            }
                            break;

                        case "EndsWith":
                            if (node.Arguments.Count == 1)
                            {
                                return CreateCaseInsensitiveStringComparison(node.Object, node.Arguments[0], "EndsWith");
                            }
                            break;

                        case "Equals":
                            if (node.Arguments.Count == 1)
                            {
                                return CreateCaseInsensitiveStringComparison(node.Object, node.Arguments[0], "Equals");
                            }
                            break;
                    }
                }

                return base.VisitMethodCall(node);
            }

            protected override Expression VisitBinary(BinaryExpression node)
            {
                // Handle string equality comparisons
                if ((node.NodeType == ExpressionType.Equal || node.NodeType == ExpressionType.NotEqual) &&
                    node.Left.Type == typeof(string) && node.Right.Type == typeof(string))
                {
                    return CreateCaseInsensitiveBinaryComparison(node.Left, node.Right, node.NodeType);
                }

                return base.VisitBinary(node);
            }

            private Expression CreateCaseInsensitiveStringComparison(Expression left, Expression right, string methodName)
            {
                // Create a more robust approach using conditional expressions
                var stringType = typeof(string);
                var toLowerMethod = stringType.GetMethod("ToLower", Type.EmptyTypes)!;
                var stringMethod = stringType.GetMethod(methodName, new[] { stringType })!;

                // Create: left != null ? left.ToLower().Method(right?.ToLower() ?? "") : false
                var leftNotNull = Expression.NotEqual(left, Expression.Constant(null, stringType));

                var leftToLower = Expression.Call(left, toLowerMethod);

                // Handle right side - if it's a constant, convert it directly, otherwise use conditional
                Expression rightProcessed;
                if (right is ConstantExpression constantExpr && constantExpr.Value is string strValue)
                {
                    // If right is a constant string, just convert it to lowercase directly
                    rightProcessed = Expression.Constant(strValue?.ToLower() ?? "", stringType);
                }
                else
                {
                    // If right is a variable, use conditional: right != null ? right.ToLower() : ""
                    var rightNotNull = Expression.NotEqual(right, Expression.Constant(null, stringType));
                    var rightToLower = Expression.Call(right, toLowerMethod);
                    var emptyString = Expression.Constant("", stringType);
                    rightProcessed = Expression.Condition(rightNotNull, rightToLower, emptyString);
                }

                var methodCall = Expression.Call(leftToLower, stringMethod, rightProcessed);

                // Return: left != null && methodCall
                return Expression.AndAlso(leftNotNull, methodCall);
            }

            private Expression CreateCaseInsensitiveBinaryComparison(Expression left, Expression right, ExpressionType nodeType)
            {
                var stringType = typeof(string);
                var toLowerMethod = stringType.GetMethod("ToLower", Type.EmptyTypes)!;

                // Handle constants more carefully
                Expression leftProcessed = left;
                Expression rightProcessed = right;

                // Process left side
                if (left is ConstantExpression leftConstant && leftConstant.Value is string leftStr)
                {
                    leftProcessed = Expression.Constant(leftStr?.ToLower(), stringType);
                }
                else
                {
                    var leftNotNull = Expression.NotEqual(left, Expression.Constant(null, stringType));
                    var leftToLower = Expression.Call(left, toLowerMethod);
                    var leftEmpty = Expression.Constant("", stringType);
                    leftProcessed = Expression.Condition(leftNotNull, leftToLower, leftEmpty);
                }

                // Process right side
                if (right is ConstantExpression rightConstant && rightConstant.Value is string rightStr)
                {
                    rightProcessed = Expression.Constant(rightStr?.ToLower(), stringType);
                }
                else
                {
                    var rightNotNull = Expression.NotEqual(right, Expression.Constant(null, stringType));
                    var rightToLower = Expression.Call(right, toLowerMethod);
                    var rightEmpty = Expression.Constant("", stringType);
                    rightProcessed = Expression.Condition(rightNotNull, rightToLower, rightEmpty);
                }

                return Expression.MakeBinary(nodeType, leftProcessed, rightProcessed);
            }
        }
        public virtual async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
        {
            try
            {
                return await _dbSet.Where(predicate).ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error finding entities");
                throw;
            }
        }

        public virtual async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
        {
            try
            {
                return await _dbSet.FirstOrDefaultAsync(predicate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting first or default entity");
                throw;
            }
        }

        public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate)
        {
            try
            {
                return await _dbSet.AnyAsync(predicate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if entity exists");
                throw;
            }
        }

        public virtual async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
        {
            try
            {
                return predicate == null
                    ? await _dbSet.CountAsync()
                    : await _dbSet.CountAsync(predicate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error counting entities");
                throw;
            }
        }

        public virtual async Task<T> CreateAsync(T entity)
        {
            try
            {
                ArgumentNullException.ThrowIfNull(entity);

                await _dbSet.AddAsync(entity);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Created entity with id {Id}", entity.Id);
                return entity;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating entity");
                throw;
            }
        }

        public virtual async Task<T> UpdateAsync(T entity)
        {
            try
            {
                ArgumentNullException.ThrowIfNull(entity);

                var existing = await GetByIdAsync(entity.Id);
                if (existing == null)
                {
                    throw new InvalidOperationException("Entity not found");
                }

                _dbSet.Entry(existing).CurrentValues.SetValues(entity);
                _dbSet.Update(existing);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Updated entity with id {Id}", entity.Id);
                return entity;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating entity with id {Id}", entity.Id);
                throw;
            }
        }

        public virtual async Task DeleteAsync(Guid id)
        {
            try
            {
                var entity = await GetByIdAsync(id);
                if (entity != null)
                {
                    await DeleteAsync(entity);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting entity with id {Id}", id);
                throw;
            }
        }

        public virtual async Task DeleteAsync(T entity)
        {
            try
            {
                ArgumentNullException.ThrowIfNull(entity);

                // Soft delete
                entity.IsDeleted = true;
                entity.DeletedAt = DateTime.UtcNow;
                entity.DeletedBy = "system"; // In real app, get from current user context

                await UpdateAsync(entity);

                _logger.LogInformation("Deleted entity with id {Id}", entity.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting entity with id {Id}", entity.Id);
                throw;
            }
        }

        public virtual async Task<IEnumerable<T>> CreateRangeAsync(IEnumerable<T> entities)
        {
            try
            {
                ArgumentNullException.ThrowIfNull(entities);

                await _dbSet.AddRangeAsync(entities);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Created {Count} entities", entities.Count());
                return entities;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating entities range");
                throw;
            }
        }

        public virtual async Task UpdateRangeAsync(IEnumerable<T> entities)
        {
            try
            {
                ArgumentNullException.ThrowIfNull(entities);

                _dbSet.UpdateRange(entities);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Updated {Count} entities", entities.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating entities range");
                throw;
            }
        }

        public virtual async Task DeleteRangeAsync(IEnumerable<T> entities)
        {
            try
            {
                ArgumentNullException.ThrowIfNull(entities);

                foreach (var entity in entities)
                {
                    entity.IsDeleted = true;
                    entity.DeletedAt = DateTime.UtcNow;
                    entity.DeletedBy = "system";
                }

                await UpdateRangeAsync(entities);

                _logger.LogInformation("Deleted {Count} entities", entities.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting entities range");
                throw;
            }
        }
    }
}
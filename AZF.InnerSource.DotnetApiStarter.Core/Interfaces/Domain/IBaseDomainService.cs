using System.Linq.Expressions;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;
using AZF.InnerSource.DotnetApiStarter.Shared.Models;

namespace AZF.InnerSource.DotnetApiStarter.Core.Interfaces.Domain
{
    public interface IBaseDomainService<T> where T : BaseEntity
    {
        Task<Result<T>> GetByIdAsync(Guid id);
        Task<Result<IEnumerable<T>>> GetAllAsync();
        Task<Result<PagedResult<T>>> GetAllAsync(QueryParameters queryParams, Expression<Func<T, bool>>? filter = null);
        Task<Result<PagedResult<T>>> GetPagedAsync(int page, int pageSize, Expression<Func<T, bool>>? filter = null);
        Task<Result<T>> CreateAsync(T entity);
        Task<Result<T>> UpdateAsync(Guid id, T entity);
        Task<Result<bool>> DeleteAsync(Guid id);
        Task<Result<bool>> ExistsAsync(Guid id);
        Task<Result<int>> CountAsync();
    }
}
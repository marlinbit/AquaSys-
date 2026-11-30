using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AquaSys.Aplication.Contracts.Persistence;

/// <summary>
/// Contrato genérico de repositorio para desacoplar el acceso a datos de Entity Framework Core.
/// </summary>
public interface IRepositorio<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    Task<T> AddAsync(T entity, CancellationToken ct = default);
    Task<T> UpdateAsync(T entity, CancellationToken ct = default);
    Task DeleteAsync(T entity, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
}

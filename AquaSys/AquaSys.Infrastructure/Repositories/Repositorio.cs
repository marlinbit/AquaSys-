using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AquaSys.Aplication.Contracts.Persistence;
using AquaSys.Domain.Entities;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AquaSys.Infrastructure.Repositories;

/// <summary>
/// Implementación genérica del patrón Repositorio usando Entity Framework Core
/// con AsNoTracking() en operaciones de lectura para optimizar el rendimiento.
/// </summary>
public class Repositorio<T> : IRepositorio<T> where T : BaseEntity
{
    protected readonly AquaSysDbContext _db;

    public Repositorio(AquaSysDbContext db)
    {
        _db = db;
    }

    public async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _db.Set<T>().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default)
        => await _db.Set<T>().AsNoTracking().ToListAsync(ct);

    public async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        await _db.Set<T>().AddAsync(entity, ct);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<T> UpdateAsync(T entity, CancellationToken ct = default)
    {
        _db.Set<T>().Attach(entity);
        _db.Entry(entity).State = EntityState.Modified;
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task DeleteAsync(T entity, CancellationToken ct = default)
    {
        _db.Set<T>().Remove(entity);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken ct = default)
        => await _db.Set<T>().AsNoTracking().AnyAsync(e => e.Id == id, ct);

    public async Task<int> CountAsync(CancellationToken ct = default)
        => await _db.Set<T>().AsNoTracking().CountAsync(ct);
}

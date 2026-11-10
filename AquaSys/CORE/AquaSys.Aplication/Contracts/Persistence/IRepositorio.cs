using System;
using System.Collections.Generic;
using System.Text;

namespace AquaSys.Aplication.Contracts.Persistence
{
    public interface IRepositorio<T> where T : class
    {
        Task<T> GetByIdAsync(int id);
        Task<IReadOnlyList<T>> GetAllAsync();
        Task<T> AddAsync(T entity);
        Task UpdateAsync(T entity);
        Task DeleteAsync(T entity);
    }
}

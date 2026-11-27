using HealthNexus.ApplicationLayer.Abstractions;
using HealthNexus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Repositories
{
    public class GenericRepository<T> : HealthNexus.ApplicationLayer.Abstractions.IRepository<T> where T : class
    {
        protected readonly HealthNexusDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public GenericRepository(HealthNexusDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public virtual async Task<IEnumerable<T>> GetAllAsync()
        {
            return await _dbSet
                .AsNoTracking()
                .ToListAsync();
        }

        public virtual async Task<T?> GetByIdAsync(int id)
        {
            return await _dbSet.FindAsync(id);
        }

        public virtual async Task<T> AddAsync(T entity)
        {
            _dbSet.Add(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public virtual async Task<T> UpdateAsync(T entity)
        {
            _dbSet.Update(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public virtual async Task DeleteAsync(int id)
        {
            var entity = await GetByIdAsync(id);
            if (entity != null)
            {
                _dbSet.Remove(entity);
                await _context.SaveChangesAsync();
            }
        }
    }
}

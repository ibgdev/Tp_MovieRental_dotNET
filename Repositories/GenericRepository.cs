using System.Linq.Expressions;
using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Repositories;

public class GenericRepository<TEntity> : IGenericRepository<TEntity>
    where TEntity : class
{
    private readonly DbSet<TEntity> _entities;

    public GenericRepository(ApplicationDbContext context)
    {
        _entities = context.Set<TEntity>();
    }

    public IQueryable<TEntity> Query() => _entities;

    public Task<List<TEntity>> GetAllAsync() => _entities.ToListAsync();

    public async Task<TEntity?> GetByIdAsync(params object[] keyValues)
    {
        return await _entities.FindAsync(keyValues);
    }

    public Task<List<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate) =>
        _entities.Where(predicate).ToListAsync();

    public async Task AddAsync(TEntity entity)
    {
        await _entities.AddAsync(entity);
    }

    public void Update(TEntity entity) => _entities.Update(entity);

    public void Remove(TEntity entity) => _entities.Remove(entity);
}

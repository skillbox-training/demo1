using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ECom.Application.Abstractions;
using ECom.Domain.Entities;
using ECom.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECom.Infrastructure.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _db;

    public CategoryRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Category?> GetByIdAsync(Guid id, bool includeChildren, CancellationToken cancellationToken)
    {
        IQueryable<Category> query = _db.Categories.AsQueryable();
        if (includeChildren)
        {
            query = query.Include(x => x.Children);
        }
        return await query.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<List<Category>> ListAsync(CancellationToken cancellationToken)
    {
        return await _db.Categories
            .AsNoTracking()
            .Where(x => x.ParentId == null)
            .Include(x => x.Children)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _db.Categories.AnyAsync(x => x.Id == id, cancellationToken);
    }

    public async Task AddAsync(Category category, CancellationToken cancellationToken)
    {
        await _db.Categories.AddAsync(category, cancellationToken);
    }

    public Task UpdateAsync(Category category, CancellationToken cancellationToken)
    {
        _db.Categories.Update(category);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Category category, CancellationToken cancellationToken)
    {
        _db.Categories.Remove(category);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _db.SaveChangesAsync(cancellationToken);
    }
}

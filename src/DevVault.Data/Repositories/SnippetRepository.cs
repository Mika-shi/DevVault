using DevVault.Core.Entities;
using DevVault.Core.Interfaces;
using DevVault.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace DevVault.Data.Repositories;

public class SnippetRepository(DevVaultDbContext db) : ISnippetRepository
{
    public async Task<IReadOnlyList<Snippet>> GetAllAsync(SnippetFilter? filter = null, CancellationToken ct = default)
    {
        IQueryable<Snippet> query = db.Snippets.AsNoTracking();

        if (filter is not null)
        {
            if (filter.Language.HasValue)
            {
                query = query.Where(s => s.Language == filter.Language.Value);
            }

            if (filter.PinnedOnly)
            {
                query = query.Where(s => s.IsPinned);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var term = filter.Search.Trim().ToLower();
                query = query.Where(s =>
                    s.Title.ToLower().Contains(term) ||
                    s.Description.ToLower().Contains(term) ||
                    (s.DescriptionRu != null && s.DescriptionRu.ToLower().Contains(term)) ||
                    s.Code.ToLower().Contains(term) ||
                    s.TagsCsv.ToLower().Contains(term));
            }
        }

        var items = await query
            .OrderByDescending(s => s.IsPinned)
            .ThenByDescending(s => s.UpdatedAtUtc)
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(filter?.Tag))
        {
            var tag = filter.Tag.Trim();
            items = items
                .Where(s => s.GetTags().Contains(tag, StringComparer.OrdinalIgnoreCase))
                .ToList();
        }

        return items;
    }

    public Task<Snippet?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Snippets.FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<Snippet> AddAsync(Snippet snippet, CancellationToken ct = default)
    {
        db.Snippets.Add(snippet);
        await db.SaveChangesAsync(ct);
        return snippet;
    }

    public async Task UpdateAsync(Snippet snippet, CancellationToken ct = default)
    {
        db.Snippets.Update(snippet);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Snippet snippet, CancellationToken ct = default)
    {
        db.Snippets.Remove(snippet);
        await db.SaveChangesAsync(ct);
    }
}

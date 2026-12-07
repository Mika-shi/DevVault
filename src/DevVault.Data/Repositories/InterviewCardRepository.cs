using DevVault.Core.Entities;
using DevVault.Core.Interfaces;
using DevVault.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace DevVault.Data.Repositories;

public class InterviewCardRepository(DevVaultDbContext db) : IInterviewCardRepository
{
    public async Task<IReadOnlyList<InterviewCard>> GetAllAsync(InterviewFilter? filter = null, CancellationToken ct = default)
    {
        IQueryable<InterviewCard> query = db.InterviewCards.AsNoTracking();

        if (filter is not null)
        {
            if (filter.Difficulty.HasValue)
            {
                query = query.Where(c => c.Difficulty == filter.Difficulty.Value);
            }

            if (filter.Status.HasValue)
            {
                query = query.Where(c => c.Status == filter.Status.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Topic))
            {
                var topic = filter.Topic.Trim().ToLower();
                query = query.Where(c =>
                    c.Topic.ToLower() == topic ||
                    (c.TopicRu != null && c.TopicRu.ToLower() == topic));
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var term = filter.Search.Trim().ToLower();
                query = query.Where(c =>
                    c.Question.ToLower().Contains(term) ||
                    (c.QuestionRu != null && c.QuestionRu.ToLower().Contains(term)) ||
                    c.Answer.ToLower().Contains(term) ||
                    (c.AnswerRu != null && c.AnswerRu.ToLower().Contains(term)) ||
                    c.Topic.ToLower().Contains(term));
            }
        }

        return await query
            .OrderBy(c => c.Status)
            .ThenByDescending(c => c.UpdatedAtUtc)
            .ToListAsync(ct);
    }

    public Task<InterviewCard?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.InterviewCards.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<InterviewCard> AddAsync(InterviewCard card, CancellationToken ct = default)
    {
        db.InterviewCards.Add(card);
        await db.SaveChangesAsync(ct);
        return card;
    }

    public async Task UpdateAsync(InterviewCard card, CancellationToken ct = default)
    {
        db.InterviewCards.Update(card);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(InterviewCard card, CancellationToken ct = default)
    {
        db.InterviewCards.Remove(card);
        await db.SaveChangesAsync(ct);
    }
}

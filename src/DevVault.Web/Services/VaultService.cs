using DevVault.Core.Entities;
using DevVault.Core.Enums;
using DevVault.Core.Interfaces;
using DevVault.Core.Models;

namespace DevVault.Web.Services;

/// <summary>
/// Application service orchestrating snippet management, interview prep cards, and JSON backup import/export.
/// </summary>
public class VaultService(
    ISnippetRepository snippetRepo,
    IInterviewCardRepository cardRepo) : IVaultService
{
    public Task<IReadOnlyList<Snippet>> GetSnippetsAsync(SnippetFilter? filter = null, CancellationToken ct = default) =>
        snippetRepo.GetAllAsync(filter, ct);

    public Task<Snippet?> GetSnippetByIdAsync(int id, CancellationToken ct = default) =>
        snippetRepo.GetByIdAsync(id, ct);

    public async Task<Snippet> SaveSnippetAsync(Snippet snippet, CancellationToken ct = default)
    {
        snippet.Title = snippet.Title.Trim();
        snippet.Description = snippet.Description.Trim();
        snippet.DescriptionRu = string.IsNullOrWhiteSpace(snippet.DescriptionRu) ? null : snippet.DescriptionRu.Trim();
        snippet.TagsCsv = NormalizeTags(snippet.TagsCsv);
        snippet.UpdatedAtUtc = DateTime.UtcNow;

        if (snippet.Id == 0)
        {
            snippet.CreatedAtUtc = snippet.UpdatedAtUtc;
            return await snippetRepo.AddAsync(snippet, ct);
        }

        var existing = await snippetRepo.GetByIdAsync(snippet.Id, ct)
            ?? throw new KeyNotFoundException($"Snippet {snippet.Id} was not found.");

        existing.Title = snippet.Title;
        existing.Language = snippet.Language;
        existing.Description = snippet.Description;
        existing.DescriptionRu = snippet.DescriptionRu;
        existing.Code = snippet.Code;
        existing.TagsCsv = snippet.TagsCsv;
        existing.IsPinned = snippet.IsPinned;
        existing.UpdatedAtUtc = DateTime.UtcNow;

        await snippetRepo.UpdateAsync(existing, ct);
        return existing;
    }

    public async Task<bool> DeleteSnippetAsync(int id, CancellationToken ct = default)
    {
        var existing = await snippetRepo.GetByIdAsync(id, ct);
        if (existing is null) return false;

        await snippetRepo.DeleteAsync(existing, ct);
        return true;
    }

    public async Task<bool?> TogglePinAsync(int id, CancellationToken ct = default)
    {
        var existing = await snippetRepo.GetByIdAsync(id, ct);
        if (existing is null) return null;

        existing.IsPinned = !existing.IsPinned;
        existing.UpdatedAtUtc = DateTime.UtcNow;
        await snippetRepo.UpdateAsync(existing, ct);
        return existing.IsPinned;
    }

    public async Task<int?> IncrementCopyCountAsync(int id, CancellationToken ct = default)
    {
        var existing = await snippetRepo.GetByIdAsync(id, ct);
        if (existing is null) return null;

        existing.CopyCount++;
        await snippetRepo.UpdateAsync(existing, ct);
        return existing.CopyCount;
    }

    public Task<IReadOnlyList<InterviewCard>> GetInterviewCardsAsync(InterviewFilter? filter = null, CancellationToken ct = default) =>
        cardRepo.GetAllAsync(filter, ct);

    public Task<InterviewCard?> GetInterviewCardByIdAsync(int id, CancellationToken ct = default) =>
        cardRepo.GetByIdAsync(id, ct);

    public async Task<InterviewCard> SaveInterviewCardAsync(InterviewCard card, CancellationToken ct = default)
    {
        card.Question = card.Question.Trim();
        card.QuestionRu = string.IsNullOrWhiteSpace(card.QuestionRu) ? null : card.QuestionRu.Trim();
        card.Answer = card.Answer.Trim();
        card.AnswerRu = string.IsNullOrWhiteSpace(card.AnswerRu) ? null : card.AnswerRu.Trim();
        card.Topic = card.Topic.Trim();
        card.TopicRu = string.IsNullOrWhiteSpace(card.TopicRu) ? null : card.TopicRu.Trim();
        card.UpdatedAtUtc = DateTime.UtcNow;

        if (card.Id == 0)
        {
            card.CreatedAtUtc = card.UpdatedAtUtc;
            return await cardRepo.AddAsync(card, ct);
        }

        var existing = await cardRepo.GetByIdAsync(card.Id, ct)
            ?? throw new KeyNotFoundException($"Interview card {card.Id} was not found.");

        existing.Question = card.Question;
        existing.QuestionRu = card.QuestionRu;
        existing.Answer = card.Answer;
        existing.AnswerRu = card.AnswerRu;
        existing.Topic = card.Topic;
        existing.TopicRu = card.TopicRu;
        existing.Difficulty = card.Difficulty;
        existing.Status = card.Status;
        existing.UpdatedAtUtc = DateTime.UtcNow;

        await cardRepo.UpdateAsync(existing, ct);
        return existing;
    }

    public async Task<bool> DeleteInterviewCardAsync(int id, CancellationToken ct = default)
    {
        var existing = await cardRepo.GetByIdAsync(id, ct);
        if (existing is null) return false;

        await cardRepo.DeleteAsync(existing, ct);
        return true;
    }

    public async Task<InterviewCard?> CycleMasteryAsync(int id, CancellationToken ct = default)
    {
        var existing = await cardRepo.GetByIdAsync(id, ct);
        if (existing is null) return null;

        existing.Status = existing.Status switch
        {
            MasteryStatus.ToReview => MasteryStatus.Learning,
            MasteryStatus.Learning => MasteryStatus.Mastered,
            _ => MasteryStatus.ToReview
        };
        existing.UpdatedAtUtc = DateTime.UtcNow;
        await cardRepo.UpdateAsync(existing, ct);
        return existing;
    }

    public async Task<VaultExportBundle> ExportVaultAsync(CancellationToken ct = default)
    {
        var snippets = await snippetRepo.GetAllAsync(ct: ct);
        var cards = await cardRepo.GetAllAsync(ct: ct);

        return new VaultExportBundle
        {
            ExportedAtUtc = DateTime.UtcNow,
            Snippets = snippets.Select(s => new Snippet
            {
                Title = s.Title,
                Language = s.Language,
                Description = s.Description,
                DescriptionRu = s.DescriptionRu,
                Code = s.Code,
                TagsCsv = s.TagsCsv,
                IsPinned = s.IsPinned,
                CopyCount = s.CopyCount,
                CreatedAtUtc = s.CreatedAtUtc,
                UpdatedAtUtc = s.UpdatedAtUtc
            }).ToList(),
            InterviewCards = cards.Select(c => new InterviewCard
            {
                Question = c.Question,
                QuestionRu = c.QuestionRu,
                Answer = c.Answer,
                AnswerRu = c.AnswerRu,
                Topic = c.Topic,
                TopicRu = c.TopicRu,
                Difficulty = c.Difficulty,
                Status = c.Status,
                CreatedAtUtc = c.CreatedAtUtc,
                UpdatedAtUtc = c.UpdatedAtUtc
            }).ToList()
        };
    }

    public async Task<(int AddedSnippets, int AddedCards)> ImportVaultAsync(VaultExportBundle bundle, CancellationToken ct = default)
    {
        var existingSnippets = (await snippetRepo.GetAllAsync(ct: ct))
            .Select(s => s.Title)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var existingCards = (await cardRepo.GetAllAsync(ct: ct))
            .Select(c => c.Question)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        int addedSnippets = 0;
        foreach (var s in bundle.Snippets)
        {
            if (string.IsNullOrWhiteSpace(s.Title) || string.IsNullOrWhiteSpace(s.Code)) continue;
            var title = s.Title.Trim();
            if (!existingSnippets.Add(title)) continue;

            await snippetRepo.AddAsync(new Snippet
            {
                Title = title,
                Language = s.Language,
                Description = s.Description?.Trim() ?? string.Empty,
                DescriptionRu = string.IsNullOrWhiteSpace(s.DescriptionRu) ? null : s.DescriptionRu.Trim(),
                Code = s.Code,
                TagsCsv = NormalizeTags(s.TagsCsv ?? string.Empty),
                IsPinned = s.IsPinned,
                CopyCount = Math.Max(0, s.CopyCount),
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            }, ct);
            addedSnippets++;
        }

        int addedCards = 0;
        foreach (var c in bundle.InterviewCards)
        {
            if (string.IsNullOrWhiteSpace(c.Question) || string.IsNullOrWhiteSpace(c.Answer)) continue;
            var question = c.Question.Trim();
            if (!existingCards.Add(question)) continue;

            await cardRepo.AddAsync(new InterviewCard
            {
                Question = question,
                QuestionRu = string.IsNullOrWhiteSpace(c.QuestionRu) ? null : c.QuestionRu.Trim(),
                Answer = c.Answer.Trim(),
                AnswerRu = string.IsNullOrWhiteSpace(c.AnswerRu) ? null : c.AnswerRu.Trim(),
                Topic = string.IsNullOrWhiteSpace(c.Topic) ? "General" : c.Topic.Trim(),
                TopicRu = string.IsNullOrWhiteSpace(c.TopicRu) ? null : c.TopicRu.Trim(),
                Difficulty = c.Difficulty,
                Status = c.Status,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            }, ct);
            addedCards++;
        }

        return (addedSnippets, addedCards);
    }

    private static string NormalizeTags(string rawTags)
    {
        var tokens = rawTags
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => t.ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase);
        return string.Join(", ", tokens);
    }
}

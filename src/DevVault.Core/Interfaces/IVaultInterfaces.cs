using DevVault.Core.Entities;
using DevVault.Core.Models;

namespace DevVault.Core.Interfaces;

public interface ISnippetRepository
{
    Task<IReadOnlyList<Snippet>> GetAllAsync(SnippetFilter? filter = null, CancellationToken ct = default);
    Task<Snippet?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Snippet> AddAsync(Snippet snippet, CancellationToken ct = default);
    Task UpdateAsync(Snippet snippet, CancellationToken ct = default);
    Task DeleteAsync(Snippet snippet, CancellationToken ct = default);
}

public interface IInterviewCardRepository
{
    Task<IReadOnlyList<InterviewCard>> GetAllAsync(InterviewFilter? filter = null, CancellationToken ct = default);
    Task<InterviewCard?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<InterviewCard> AddAsync(InterviewCard card, CancellationToken ct = default);
    Task UpdateAsync(InterviewCard card, CancellationToken ct = default);
    Task DeleteAsync(InterviewCard card, CancellationToken ct = default);
}

public interface IVaultService
{
    Task<IReadOnlyList<Snippet>> GetSnippetsAsync(SnippetFilter? filter = null, CancellationToken ct = default);
    Task<Snippet?> GetSnippetByIdAsync(int id, CancellationToken ct = default);
    Task<Snippet> SaveSnippetAsync(Snippet snippet, CancellationToken ct = default);
    Task<bool> DeleteSnippetAsync(int id, CancellationToken ct = default);
    Task<bool?> TogglePinAsync(int id, CancellationToken ct = default);
    Task<int?> IncrementCopyCountAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<InterviewCard>> GetInterviewCardsAsync(InterviewFilter? filter = null, CancellationToken ct = default);
    Task<InterviewCard?> GetInterviewCardByIdAsync(int id, CancellationToken ct = default);
    Task<InterviewCard> SaveInterviewCardAsync(InterviewCard card, CancellationToken ct = default);
    Task<bool> DeleteInterviewCardAsync(int id, CancellationToken ct = default);
    Task<InterviewCard?> CycleMasteryAsync(int id, CancellationToken ct = default);

    Task<VaultExportBundle> ExportVaultAsync(CancellationToken ct = default);
    Task<(int AddedSnippets, int AddedCards)> ImportVaultAsync(VaultExportBundle bundle, CancellationToken ct = default);
}

using DevVault.Core.Entities;
using DevVault.Core.Enums;

namespace DevVault.Core.Models;

/// <summary>
/// Filter parameters for querying snippets.
/// </summary>
public record SnippetFilter(
    string? Search = null,
    SnippetLanguage? Language = null,
    string? Tag = null,
    bool PinnedOnly = false);

/// <summary>
/// Filter parameters for querying interview flashcards.
/// </summary>
public record InterviewFilter(
    string? Search = null,
    string? Topic = null,
    DifficultyLevel? Difficulty = null,
    MasteryStatus? Status = null);

/// <summary>
/// Portable JSON backup bundle for snippets and interview cards.
/// </summary>
public class VaultExportBundle
{
    public DateTime ExportedAtUtc { get; set; } = DateTime.UtcNow;
    public List<Snippet> Snippets { get; set; } = [];
    public List<InterviewCard> InterviewCards { get; set; } = [];
}

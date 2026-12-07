using DevVault.Core.Enums;

namespace DevVault.Core.Entities;

/// <summary>
/// Reusable developer code snippet stored in the vault.
/// </summary>
public class Snippet
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public SnippetLanguage Language { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? DescriptionRu { get; set; }
    public string Code { get; set; } = string.Empty;
    public string TagsCsv { get; set; } = string.Empty;
    public bool IsPinned { get; set; }
    public int CopyCount { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Returns localized description when available, falling back to the primary description.
    /// </summary>
    public string GetDescription(bool isRussian) =>
        isRussian && !string.IsNullOrWhiteSpace(DescriptionRu) ? DescriptionRu : Description;

    /// <summary>
    /// Splits comma-separated tags into normalized display tokens.
    /// </summary>
    public IReadOnlyList<string> GetTags() =>
        TagsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
               .Distinct(StringComparer.OrdinalIgnoreCase)
               .ToArray();
}

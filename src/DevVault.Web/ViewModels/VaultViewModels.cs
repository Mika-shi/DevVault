using System.ComponentModel.DataAnnotations;
using DevVault.Core.Entities;
using DevVault.Core.Enums;
using DevVault.Core.Models;

namespace DevVault.Web.ViewModels;

public class VaultIndexViewModel
{
    public IReadOnlyList<Snippet> Snippets { get; init; } = [];
    public SnippetFilter Filter { get; init; } = new();
    public IReadOnlyList<string> AllTags { get; init; } = [];
    public Dictionary<SnippetLanguage, int> LanguageCounts { get; init; } = [];
    public int TotalSnippets { get; init; }
    public int PinnedSnippets { get; init; }
    public int TotalCopies { get; init; }
}

public class SnippetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(160)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public SnippetLanguage Language { get; set; } = SnippetLanguage.CSharp;

    [StringLength(500)]
    [Display(Name = "Description (EN)")]
    public string? Description { get; set; }

    [StringLength(500)]
    [Display(Name = "Description (RU, optional)")]
    public string? DescriptionRu { get; set; }

    [Required(ErrorMessage = "Code snippet cannot be empty.")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Tags (comma-separated)")]
    [StringLength(250)]
    public string? TagsCsv { get; set; }

    [Display(Name = "Pin to top")]
    public bool IsPinned { get; set; }
}

public class InterviewIndexViewModel
{
    public IReadOnlyList<InterviewCard> Cards { get; init; } = [];
    public InterviewFilter Filter { get; init; } = new();
    public IReadOnlyList<string> Topics { get; init; } = [];
    public int TotalCards { get; init; }
    public int MasteredCount { get; init; }
    public int ToReviewCount { get; init; }
}

public class InterviewFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Topic is required.")]
    [StringLength(80)]
    [Display(Name = "Topic (EN)")]
    public string Topic { get; set; } = "C# & .NET";

    [StringLength(80)]
    [Display(Name = "Topic (RU, optional)")]
    public string? TopicRu { get; set; }

    [Required(ErrorMessage = "Question is required.")]
    [StringLength(400)]
    [Display(Name = "Question (EN)")]
    public string Question { get; set; } = string.Empty;

    [StringLength(400)]
    [Display(Name = "Question (RU, optional)")]
    public string? QuestionRu { get; set; }

    [Required(ErrorMessage = "Answer is required.")]
    [Display(Name = "Answer (EN)")]
    public string Answer { get; set; } = string.Empty;

    [Display(Name = "Answer (RU, optional)")]
    public string? AnswerRu { get; set; }

    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Junior;
    public MasteryStatus Status { get; set; } = MasteryStatus.ToReview;
}

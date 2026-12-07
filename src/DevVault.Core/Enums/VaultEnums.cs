namespace DevVault.Core.Enums;

/// <summary>
/// Supported code snippet languages and tool categories.
/// </summary>
public enum SnippetLanguage
{
    CSharp = 0,
    Sql = 1,
    JavaScript = 2,
    HtmlCss = 3,
    Docker = 4,
    Git = 5
}

/// <summary>
/// Target interview question difficulty level.
/// </summary>
public enum DifficultyLevel
{
    Junior = 0,
    Middle = 1,
    Senior = 2
}

/// <summary>
/// Learning progress state for interview flashcards.
/// </summary>
public enum MasteryStatus
{
    ToReview = 0,
    Learning = 1,
    Mastered = 2
}

using DevVault.Core.Enums;

namespace DevVault.Core.Entities;

/// <summary>
/// Technical interview Q&amp;A flashcard with mastery tracking and optional Russian translation.
/// </summary>
public class InterviewCard
{
    public int Id { get; set; }
    public string Question { get; set; } = string.Empty;
    public string? QuestionRu { get; set; }
    public string Answer { get; set; } = string.Empty;
    public string? AnswerRu { get; set; }
    public string Topic { get; set; } = string.Empty;
    public string? TopicRu { get; set; }
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Junior;
    public MasteryStatus Status { get; set; } = MasteryStatus.ToReview;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public string GetQuestion(bool isRussian) =>
        isRussian && !string.IsNullOrWhiteSpace(QuestionRu) ? QuestionRu : Question;

    public string GetAnswer(bool isRussian) =>
        isRussian && !string.IsNullOrWhiteSpace(AnswerRu) ? AnswerRu : Answer;

    public string GetTopic(bool isRussian) =>
        isRussian && !string.IsNullOrWhiteSpace(TopicRu) ? TopicRu : Topic;
}

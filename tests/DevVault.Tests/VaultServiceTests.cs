using DevVault.Core.Entities;
using DevVault.Core.Enums;
using DevVault.Core.Models;
using DevVault.Data;
using DevVault.Data.Repositories;
using DevVault.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DevVault.Tests;

public class VaultServiceTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private DevVaultDbContext _db = null!;
    private VaultService _service = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<DevVaultDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new DevVaultDbContext(options);
        await DbSeeder.InitializeAsync(_db);

        _service = new VaultService(
            new SnippetRepository(_db),
            new InterviewCardRepository(_db));
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Seeder_PopulatesInitialSnippetsAndInterviewCards()
    {
        var snippets = await _service.GetSnippetsAsync();
        var cards = await _service.GetInterviewCardsAsync();

        Assert.True(snippets.Count >= 12);
        Assert.True(cards.Count >= 26);
        Assert.Contains(cards, c => c.Topic == "Architecture & Project Structure");
    }

    [Fact]
    public async Task SaveSnippet_NormalizesTagsAndSupportsTagAndLanguageFiltering()
    {
        var created = await _service.SaveSnippetAsync(new Snippet
        {
            Title = "  Async Retry Helper  ",
            Language = SnippetLanguage.CSharp,
            Description = "Retries transient HTTP errors.",
            Code = "await Task.Delay(100);",
            TagsCsv = "CSharp, Resilience, csharp, retry",
            IsPinned = true
        });

        Assert.True(created.Id > 0);
        Assert.Equal("Async Retry Helper", created.Title);
        Assert.Equal("csharp, resilience, retry", created.TagsCsv);

        var filtered = await _service.GetSnippetsAsync(
            new SnippetFilter(Search: "Retry", Language: SnippetLanguage.CSharp, Tag: "resilience", PinnedOnly: true));

        Assert.Single(filtered);
        Assert.Equal(created.Id, filtered[0].Id);
    }

    [Fact]
    public async Task TogglePin_And_IncrementCopyCount_PersistChanges()
    {
        var first = (await _service.GetSnippetsAsync())[0];
        var originalPin = first.IsPinned;
        var originalCopies = first.CopyCount;

        var newPin = await _service.TogglePinAsync(first.Id);
        var newCopies = await _service.IncrementCopyCountAsync(first.Id);

        Assert.Equal(!originalPin, newPin);
        Assert.Equal(originalCopies + 1, newCopies);
    }

    [Fact]
    public async Task CycleMastery_CyclesToReviewLearningMastered()
    {
        var card = await _service.SaveInterviewCardAsync(new InterviewCard
        {
            Topic = "Testing",
            Question = "What is Arrange-Act-Assert?",
            Answer = "A standard 3-phase structure for unit tests.",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview
        });

        var step1 = await _service.CycleMasteryAsync(card.Id);
        Assert.Equal(MasteryStatus.Learning, step1?.Status);

        var step2 = await _service.CycleMasteryAsync(card.Id);
        Assert.Equal(MasteryStatus.Mastered, step2?.Status);

        var step3 = await _service.CycleMasteryAsync(card.Id);
        Assert.Equal(MasteryStatus.ToReview, step3?.Status);
    }

    [Fact]
    public async Task ExportAndImport_SkipsDuplicatesAndImportsNewItems()
    {
        var export = await _service.ExportVaultAsync();
        Assert.NotEmpty(export.Snippets);

        export.Snippets.Add(new Snippet
        {
            Title = "Unique Imported Snippet",
            Language = SnippetLanguage.Sql,
            Code = "SELECT 1;",
            TagsCsv = "sql"
        });
        export.InterviewCards.Add(new InterviewCard
        {
            Topic = "SQL",
            Question = "Unique Imported Question?",
            Answer = "Unique answer."
        });

        var (addedSnippets, addedCards) = await _service.ImportVaultAsync(export);

        Assert.Equal(1, addedSnippets);
        Assert.Equal(1, addedCards);
    }

    [Fact]
    public async Task BilingualCards_SupportRussianFallbackAndSearch()
    {
        var cards = await _service.GetInterviewCardsAsync();
        Assert.Contains(cards, c => !string.IsNullOrWhiteSpace(c.AnswerRu));

        var russianHits = await _service.GetInterviewCardsAsync(new InterviewFilter(Search: "дерево выражений"));
        Assert.Single(russianHits);
        Assert.Equal(russianHits[0].QuestionRu, russianHits[0].GetQuestion(isRussian: true));
        Assert.Equal(russianHits[0].Question, russianHits[0].GetQuestion(isRussian: false));
    }
}

using DevVault.Core.Entities;
using DevVault.Core.Enums;
using DevVault.Core.Interfaces;
using DevVault.Core.Models;
using DevVault.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DevVault.Web.Controllers;

public class InterviewController(IVaultService vaultService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        string? topic,
        DifficultyLevel? difficulty,
        MasteryStatus? status,
        CancellationToken ct = default)
    {
        var filter = new InterviewFilter(search, topic, difficulty, status);
        var allCards = await vaultService.GetInterviewCardsAsync(ct: ct);
        var filtered = await vaultService.GetInterviewCardsAsync(filter, ct);

        var vm = new InterviewIndexViewModel
        {
            Cards = filtered,
            Filter = filter,
            Topics = allCards.Select(c => c.Topic).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(t => t).ToArray(),
            TotalCards = allCards.Count,
            MasteredCount = allCards.Count(c => c.Status == MasteryStatus.Mastered),
            ToReviewCount = allCards.Count(c => c.Status == MasteryStatus.ToReview)
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> FilterPartial(
        string? search,
        string? topic,
        DifficultyLevel? difficulty,
        MasteryStatus? status,
        CancellationToken ct = default)
    {
        var cards = await vaultService.GetInterviewCardsAsync(new InterviewFilter(search, topic, difficulty, status), ct);
        return PartialView("_CardListPartial", cards);
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new InterviewFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InterviewFormViewModel model, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return View("Form", model);

        await vaultService.SaveInterviewCardAsync(MapToEntity(model), ct);
        TempData["Toast"] = "Interview card added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct = default)
    {
        var card = await vaultService.GetInterviewCardByIdAsync(id, ct);
        if (card is null) return NotFound();

        return View("Form", new InterviewFormViewModel
        {
            Id = card.Id,
            Topic = card.Topic,
            TopicRu = card.TopicRu,
            Question = card.Question,
            QuestionRu = card.QuestionRu,
            Answer = card.Answer,
            AnswerRu = card.AnswerRu,
            Difficulty = card.Difficulty,
            Status = card.Status
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(InterviewFormViewModel model, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return View("Form", model);

        await vaultService.SaveInterviewCardAsync(MapToEntity(model), ct);
        TempData["Toast"] = "Interview card updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        await vaultService.DeleteInterviewCardAsync(id, ct);
        TempData["Toast"] = "Interview card removed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> CycleStatus(int id, CancellationToken ct = default)
    {
        var updated = await vaultService.CycleMasteryAsync(id, ct);
        if (updated is null) return NotFound();

        var allCards = await vaultService.GetInterviewCardsAsync(ct: ct);
        return Json(new
        {
            status = updated.Status.ToString(),
            masteredCount = allCards.Count(c => c.Status == MasteryStatus.Mastered),
            toReviewCount = allCards.Count(c => c.Status == MasteryStatus.ToReview)
        });
    }

    private static InterviewCard MapToEntity(InterviewFormViewModel model) => new()
    {
        Id = model.Id,
        Topic = model.Topic,
        TopicRu = model.TopicRu,
        Question = model.Question,
        QuestionRu = model.QuestionRu,
        Answer = model.Answer,
        AnswerRu = model.AnswerRu,
        Difficulty = model.Difficulty,
        Status = model.Status
    };
}

using System.Text;
using System.Text.Json;
using DevVault.Core.Entities;
using DevVault.Core.Enums;
using DevVault.Core.Interfaces;
using DevVault.Core.Models;
using DevVault.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DevVault.Web.Controllers;

public class SnippetsController(IVaultService vaultService) : Controller
{
    private static readonly JsonSerializerOptions ExportJsonOptions = new() { WriteIndented = true };

    [HttpGet]
    public async Task<IActionResult> Index(string? search, SnippetLanguage? language, string? tag, bool pinnedOnly = false, CancellationToken ct = default)
    {
        var vm = await BuildIndexViewModelAsync(new SnippetFilter(search, language, tag, pinnedOnly), ct);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> FilterPartial(string? search, SnippetLanguage? language, string? tag, bool pinnedOnly = false, CancellationToken ct = default)
    {
        var snippets = await vaultService.GetSnippetsAsync(new SnippetFilter(search, language, tag, pinnedOnly), ct);
        return PartialView("_SnippetGridPartial", snippets);
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new SnippetFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SnippetFormViewModel model, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return View("Form", model);

        await vaultService.SaveSnippetAsync(MapToEntity(model), ct);
        TempData["Toast"] = "Snippet added to vault.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct = default)
    {
        var snippet = await vaultService.GetSnippetByIdAsync(id, ct);
        if (snippet is null) return NotFound();

        return View("Form", new SnippetFormViewModel
        {
            Id = snippet.Id,
            Title = snippet.Title,
            Language = snippet.Language,
            Description = snippet.Description,
            DescriptionRu = snippet.DescriptionRu,
            Code = snippet.Code,
            TagsCsv = snippet.TagsCsv,
            IsPinned = snippet.IsPinned
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SnippetFormViewModel model, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return View("Form", model);

        await vaultService.SaveSnippetAsync(MapToEntity(model), ct);
        TempData["Toast"] = "Snippet updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        await vaultService.DeleteSnippetAsync(id, ct);
        TempData["Toast"] = "Snippet removed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> TogglePin(int id, CancellationToken ct = default)
    {
        var pinned = await vaultService.TogglePinAsync(id, ct);
        if (!pinned.HasValue) return NotFound();

        var allSnippets = await vaultService.GetSnippetsAsync(ct: ct);
        var pinnedCount = allSnippets.Count(s => s.IsPinned);
        return Json(new { isPinned = pinned.Value, pinnedCount });
    }

    [HttpPost]
    public async Task<IActionResult> TrackCopy(int id, CancellationToken ct = default)
    {
        var count = await vaultService.IncrementCopyCountAsync(id, ct);
        return count.HasValue ? Json(new { copyCount = count.Value }) : NotFound();
    }

    [HttpGet]
    public async Task<IActionResult> ExportJson(CancellationToken ct = default)
    {
        var bundle = await vaultService.ExportVaultAsync(ct);
        var json = JsonSerializer.Serialize(bundle, ExportJsonOptions);
        var bytes = Encoding.UTF8.GetBytes(json);
        return File(bytes, "application/json", $"devvault-backup-{DateTime.UtcNow:yyyyMMdd}.json");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportJson(IFormFile? file, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
        {
            TempData["Toast"] = "Please select a valid JSON backup file.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var bundle = await JsonSerializer.DeserializeAsync<VaultExportBundle>(
                stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                ct);

            if (bundle is null)
            {
                TempData["Toast"] = "Could not parse backup file.";
                return RedirectToAction(nameof(Index));
            }

            var (addedSnippets, addedCards) = await vaultService.ImportVaultAsync(bundle, ct);
            TempData["Toast"] = $"Imported {addedSnippets} snippet(s) and {addedCards} interview card(s).";
        }
        catch (JsonException)
        {
            TempData["Toast"] = "Invalid JSON format in backup file.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<VaultIndexViewModel> BuildIndexViewModelAsync(SnippetFilter filter, CancellationToken ct)
    {
        var allSnippets = await vaultService.GetSnippetsAsync(ct: ct);
        var filtered = await vaultService.GetSnippetsAsync(filter, ct);

        return new VaultIndexViewModel
        {
            Snippets = filtered,
            Filter = filter,
            AllTags = allSnippets
                .SelectMany(s => s.GetTags())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t)
                .ToArray(),
            LanguageCounts = allSnippets
                .GroupBy(s => s.Language)
                .ToDictionary(g => g.Key, g => g.Count()),
            TotalSnippets = allSnippets.Count,
            PinnedSnippets = allSnippets.Count(s => s.IsPinned),
            TotalCopies = allSnippets.Sum(s => s.CopyCount)
        };
    }

    private static Snippet MapToEntity(SnippetFormViewModel model) => new()
    {
        Id = model.Id,
        Title = model.Title,
        Language = model.Language,
        Description = model.Description ?? string.Empty,
        DescriptionRu = model.DescriptionRu,
        Code = model.Code,
        TagsCsv = model.TagsCsv ?? string.Empty,
        IsPinned = model.IsPinned
    };
}

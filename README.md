<div align="center">

# `{ }` DevVault

**Bilingual C# / .NET Interview Prep & Reusable Code Snippets Hub**

<p>
  <img src="https://img.shields.io/badge/.NET-10.0-263224?style=for-the-badge&logo=dotnet&logoColor=a7c957" alt=".NET 10" />
  <img src="https://img.shields.io/badge/ASP.NET%20Core-MVC-263224?style=for-the-badge&logo=dotnet&logoColor=a7c957" alt="ASP.NET Core MVC" />
  <img src="https://img.shields.io/badge/EF%20Core-SQLite-263224?style=for-the-badge&logo=sqlite&logoColor=a7c957" alt="EF Core SQLite" />
  <img src="https://img.shields.io/badge/i18n-EN%20%7C%20RU-2f251b?style=for-the-badge&logoColor=e9c46a" alt="EN / RU Localization" />
  <img src="https://img.shields.io/badge/xUnit-Tested-263224?style=for-the-badge&logo=dotnet&logoColor=84a98c" alt="xUnit" />
  <img src="https://img.shields.io/badge/Docker-Ready-263224?style=for-the-badge&logo=docker&logoColor=84a98c" alt="Docker" />
</p>

</div>

---

## Overview

**DevVault** is a fullstack **.NET 10** web application designed as a personal developer workspace for two everyday workflows:
1. **Interview Prep Flashcards (Home):** Practice 26+ curated fullstack C#, .NET, Architecture, EF Core, SQL, HTTP, and Testing Q&A cards with instant answer reveal, per-card **EN / RU** switching, difficulty tags, and in-place mastery tracking (`To Review` → `Learning` → `Mastered`).
2. **Code Snippets Vault:** Store, search, pin, and one-click copy reusable C#, SQL, JavaScript, Docker, and Git building blocks with client-side syntax highlighting and copy counters.

---

## Key Features

- **Bilingual UI & Content (`EN | RU`):** Standard ASP.NET Core `.resx` localization (`IStringLocalizer` + cookie culture persistence) paired with dual-language interview questions/answers and an instant in-card `EN ↔ RU` toggle.
- **Zero-Reload Filtering & Actions:** Debounced live search, language/topic/tag/status filters via MVC `PartialView` (`fetch`), in-place status cycling, pin highlighting, and clipboard copy tracking.
- **Portable JSON Backup:** Export the entire vault (snippets + flashcards) to JSON and re-import with automatic duplicate detection.
- **Dark & Light Themes:** Persisted theme preference in `localStorage`.
- **Zero-Setup Starter Data:** `DbSeeder` automatically initializes SQLite (`devvault.db`) and seeds bilingual flashcards and code snippets on first run.

---

## Architecture

```mermaid
flowchart LR
    Web["DevVault.Web\n(Controllers, Views, Services, .resx)"] --> Core["DevVault.Core\n(Entities, Enums, Interfaces)"]
    Web --> Data["DevVault.Data\n(DbContext, Repositories, Seeder)"]
    Data --> Core
    Tests["DevVault.Tests\n(xUnit + In-Memory SQLite)"] --> Web
```

| Project | Responsibility |
| :--- | :--- |
| **`DevVault.Core`** | Domain entities (`Snippet`, `InterviewCard`), enums, query filters, and repository/service contracts |
| **`DevVault.Data`** | `DevVaultDbContext` (EF Core + SQLite), repository implementations, and additive bilingual `DbSeeder` |
| **`DevVault.Web`** | ASP.NET Core MVC controllers, `VaultService`, `.resx` localization, view models, Razor views, CSS & vanilla JS |
| **`DevVault.Tests`** | Automated **xUnit** tests running against an in-memory SQLite database |

---

## Tech Stack

- **Backend:** C#, .NET 10, ASP.NET Core MVC, Entity Framework Core, SQLite, ASP.NET Core Request Localization (`.resx`)
- **Frontend:** Razor Views, Semantic HTML5, CSS3 (Dark/Light themes), Vanilla JavaScript (`fetch`, single-pass code highlighter)
- **Testing & DevOps:** xUnit, Multi-stage Dockerfile

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Run Locally

```bash
git clone https://github.com/Mika-shi/DevVault.git
cd DevVault
dotnet restore
dotnet run --project src/DevVault.Web/DevVault.Web.csproj
```

Open `http://localhost:5155` in your browser. The SQLite database is created and seeded automatically on first launch.

### Run Automated Tests

```bash
dotnet test
```

### Run with Docker

```bash
docker build -t devvault .
docker run -p 8080:8080 devvault
```

---

<p align="center">
  <sub>Built by <a href="https://github.com/Mika-shi">Aiperi (@Mika-shi)</a></sub>
</p>

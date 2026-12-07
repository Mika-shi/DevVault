using DevVault.Core.Entities;
using DevVault.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace DevVault.Data;

/// <summary>
/// Initializes the SQLite schema, applies safe additive column upgrades,
/// and seeds a comprehensive bilingual (EN/RU) interview prep &amp; snippet catalog.
/// </summary>
public static class DbSeeder
{
    public static async Task InitializeAsync(DevVaultDbContext db, CancellationToken ct = default)
    {
        await db.Database.EnsureCreatedAsync(ct);
        await EnsureBilingualColumnsAsync(db, ct);

        var now = DateTime.UtcNow;

        // Additive, duplicate-safe snippet seeding
        var existingTitles = (await db.Snippets.Select(s => s.Title).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var starterSnippets = GetStarterSnippets(now);
        foreach (var snippet in starterSnippets)
        {
            if (existingTitles.Add(snippet.Title))
            {
                db.Snippets.Add(snippet);
            }
        }

        // Additive, duplicate-safe interview card seeding
        var existingQuestions = (await db.InterviewCards.Select(c => c.Question).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var starterCards = GetStarterInterviewCards(now);
        foreach (var card in starterCards)
        {
            if (existingQuestions.Add(card.Question))
            {
                db.InterviewCards.Add(card);
            }
        }

        await db.SaveChangesAsync(ct);
        await BackfillStarterTranslationsAsync(db, starterSnippets, starterCards, ct);
    }

    private static async Task EnsureBilingualColumnsAsync(DevVaultDbContext db, CancellationToken ct)
    {
        var conn = db.Database.GetDbConnection();
        var shouldClose = conn.State != System.Data.ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await EnsureColumnAsync(conn, "Snippets", "DescriptionRu", "TEXT NULL", ct);
            await EnsureColumnAsync(conn, "InterviewCards", "QuestionRu", "TEXT NULL", ct);
            await EnsureColumnAsync(conn, "InterviewCards", "AnswerRu", "TEXT NULL", ct);
            await EnsureColumnAsync(conn, "InterviewCards", "TopicRu", "TEXT NULL", ct);
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }
    }

    private static async Task EnsureColumnAsync(
        System.Data.Common.DbConnection conn,
        string table,
        string column,
        string sqlType,
        CancellationToken ct)
    {
        await using var checkCmd = conn.CreateCommand();
        checkCmd.CommandText = $"PRAGMA table_info('{table}');";
        await using var reader = await checkCmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }
        await reader.CloseAsync();

        await using var alterCmd = conn.CreateCommand();
        alterCmd.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {sqlType};";
        await alterCmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task BackfillStarterTranslationsAsync(
        DevVaultDbContext db,
        IReadOnlyList<Snippet> starterSnippets,
        IReadOnlyList<InterviewCard> starterCards,
        CancellationToken ct)
    {
        var snippetByTitle = starterSnippets.ToDictionary(s => s.Title, StringComparer.OrdinalIgnoreCase);
        var snippetsToUpdate = await db.Snippets.Where(s => s.DescriptionRu == null).ToListAsync(ct);
        foreach (var s in snippetsToUpdate)
        {
            if (snippetByTitle.TryGetValue(s.Title, out var src))
            {
                s.DescriptionRu = src.DescriptionRu;
            }
        }

        var cardsByQuestion = starterCards.ToDictionary(c => c.Question, StringComparer.OrdinalIgnoreCase);
        var cardsToUpdate = await db.InterviewCards.Where(c => c.AnswerRu == null || c.QuestionRu == null).ToListAsync(ct);
        foreach (var c in cardsToUpdate)
        {
            if (cardsByQuestion.TryGetValue(c.Question, out var src))
            {
                c.QuestionRu ??= src.QuestionRu;
                c.AnswerRu ??= src.AnswerRu;
                c.TopicRu ??= src.TopicRu;
            }
        }

        if (snippetsToUpdate.Count > 0 || cardsToUpdate.Count > 0)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private static List<Snippet> GetStarterSnippets(DateTime now) =>
    [
        new Snippet
        {
            Title = "Result<T> Pattern for Service Operations",
            Language = SnippetLanguage.CSharp,
            Description = "Clean wrapper for returning success/error states from service methods without throwing exceptions for expected validation errors.",
            DescriptionRu = "Аккуратная обёртка для возврата результата операции или ошибки валидации из сервиса без выброса исключений.",
            TagsCsv = "csharp, architecture, clean-code",
            IsPinned = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Code = """
                public record OperationResult<T>(bool IsSuccess, T? Data = default, string? Error = null)
                {
                    public static OperationResult<T> Ok(T data) => new(true, data);
                    public static OperationResult<T> Fail(string error) => new(false, default, error);
                }
                """
        },
        new Snippet
        {
            Title = "EF Core Pagination Helper (IQueryable)",
            Language = SnippetLanguage.CSharp,
            Description = "Reusable async extension for paging EF Core queries with AsNoTracking and total count.",
            DescriptionRu = "Переиспользуемый асинхронный метод расширения для постраничной выборки в EF Core с подсчётом общего числа записей.",
            TagsCsv = "ef-core, linq, pagination",
            IsPinned = true,
            CreatedAtUtc = now.AddMinutes(-5),
            UpdatedAtUtc = now.AddMinutes(-5),
            Code = """
                public static async Task<(IReadOnlyList<T> Items, int Total)> ToPagedAsync<T>(
                    this IQueryable<T> query, int page, int pageSize, CancellationToken ct = default)
                {
                    var total = await query.CountAsync(ct);
                    var items = await query
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .ToListAsync(ct);
                    return (items, total);
                }
                """
        },
        new Snippet
        {
            Title = "ASP.NET Core Identity & Cookie Auth Setup",
            Language = SnippetLanguage.CSharp,
            Description = "Configuring Identity with custom password rules and login/access-denied paths in Program.cs.",
            DescriptionRu = "Настройка ASP.NET Core Identity с требованиями к паролю и путями редиректа при авторизации.",
            TagsCsv = "aspnet-core, identity, auth",
            CreatedAtUtc = now.AddMinutes(-8),
            UpdatedAtUtc = now.AddMinutes(-8),
            Code = """
                builder.Services.AddIdentity<AppUser, IdentityRole<int>>(options =>
                {
                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = true;
                    options.User.RequireUniqueEmail = true;
                })
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

                builder.Services.ConfigureApplicationCookie(options =>
                {
                    options.LoginPath = "/Account/Login";
                    options.AccessDeniedPath = "/Account/Denied";
                });
                """
        },
        new Snippet
        {
            Title = "IMemoryCache GetOrCreateAsync Pattern",
            Language = SnippetLanguage.CSharp,
            Description = "Cache-aside helper with sliding/absolute expiration for frequently read lookup data.",
            DescriptionRu = "Паттерн Cache-Aside с использованием IMemoryCache и временем жизни кэша для часто читаемых справочников.",
            TagsCsv = "csharp, caching, performance",
            CreatedAtUtc = now.AddMinutes(-10),
            UpdatedAtUtc = now.AddMinutes(-10),
            Code = """
                public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync()
                {
                    return await _cache.GetOrCreateAsync("categories_all", async entry =>
                    {
                        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
                        entry.SlidingExpiration = TimeSpan.FromMinutes(2);
                        return await _repo.GetAllCategoriesAsync();
                    }) ?? [];
                }
                """
        },
        new Snippet
        {
            Title = "ASP.NET Core Global Exception Middleware",
            Language = SnippetLanguage.CSharp,
            Description = "Minimal ProblemDetails-friendly exception handler for ASP.NET Core APIs.",
            DescriptionRu = "Компактный глобальный перехватчик исключений для ASP.NET Core с единым JSON-ответом.",
            TagsCsv = "aspnet-core, middleware, error-handling",
            CreatedAtUtc = now.AddMinutes(-12),
            UpdatedAtUtc = now.AddMinutes(-12),
            Code = """
                app.UseExceptionHandler(errApp =>
                {
                    errApp.Run(async context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                        context.Response.ContentType = "application/problem+json";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            title = "Unexpected server error",
                            status = 500
                        });
                    });
                });
                """
        },
        new Snippet
        {
            Title = "Async Multi-Client TcpListener Loop",
            Language = SnippetLanguage.CSharp,
            Description = "Accepts socket clients asynchronously and tracks connected peers safely with a lock.",
            DescriptionRu = "Асинхронный цикл приёма TCP-подключений с потокобезопасным хранением списка клиентов.",
            TagsCsv = "csharp, sockets, async",
            CreatedAtUtc = now.AddMinutes(-14),
            UpdatedAtUtc = now.AddMinutes(-14),
            Code = """
                var listener = new TcpListener(IPAddress.Any, 11000);
                listener.Start();

                while (!ct.IsCancellationRequested)
                {
                    var client = await listener.AcceptTcpClientAsync(ct);
                    _ = Task.Run(() => HandleClientAsync(client, ct), ct);
                }
                """
        },
        new Snippet
        {
            Title = "xUnit Arrange-Act-Assert Service Test",
            Language = SnippetLanguage.CSharp,
            Description = "Clean unit test template verifying service output and persistence.",
            DescriptionRu = "Чистый шаблон модульного теста xUnit по паттерну Arrange-Act-Assert.",
            TagsCsv = "xunit, testing, clean-code",
            CreatedAtUtc = now.AddMinutes(-16),
            UpdatedAtUtc = now.AddMinutes(-16),
            Code = """
                [Fact]
                public async Task CreateAsync_TrimsTitleAndSavesEntity()
                {
                    // Arrange
                    var input = new Snippet { Title = "  Test  ", Code = "var x = 1;" };

                    // Act
                    var saved = await _service.SaveSnippetAsync(input);

                    // Assert
                    Assert.True(saved.Id > 0);
                    Assert.Equal("Test", saved.Title);
                }
                """
        },
        new Snippet
        {
            Title = "PostgreSQL Top Active Users by Orders",
            Language = SnippetLanguage.Sql,
            Description = "Aggregate query with COALESCE, LEFT JOIN, and HAVING filter.",
            DescriptionRu = "Агрегатный SQL-запрос с COALESCE, LEFT JOIN и фильтрацией групп через HAVING.",
            TagsCsv = "postgresql, sql, reporting",
            CreatedAtUtc = now.AddMinutes(-18),
            UpdatedAtUtc = now.AddMinutes(-18),
            Code = """
                SELECT u.id,
                       u.email,
                       COUNT(o.id) AS order_count,
                       COALESCE(SUM(o.total_amount), 0) AS total_spent
                FROM users u
                LEFT JOIN orders o ON o.user_id = u.id
                GROUP BY u.id, u.email
                HAVING COUNT(o.id) > 0
                ORDER BY total_spent DESC
                LIMIT 20;
                """
        },
        new Snippet
        {
            Title = "Debounced Search Input with Fetch API",
            Language = SnippetLanguage.JavaScript,
            Description = "Prevents excessive AJAX requests while typing in search inputs.",
            DescriptionRu = "Задержка отправки AJAX-запросов при быстром вводе текста в строку поиска.",
            TagsCsv = "javascript, fetch, debounce, ui",
            IsPinned = true,
            CreatedAtUtc = now.AddMinutes(-20),
            UpdatedAtUtc = now.AddMinutes(-20),
            Code = """
                function debounce(fn, delay = 250) {
                  let timer;
                  return (...args) => {
                    clearTimeout(timer);
                    timer = setTimeout(() => fn(...args), delay);
                  };
                }

                input.addEventListener("input", debounce(async (e) => {
                  const res = await fetch(`/Snippets/FilterPartial?search=${encodeURIComponent(e.target.value)}`);
                  container.innerHTML = await res.text();
                }));
                """
        },
        new Snippet
        {
            Title = "Fetch External JSON API with Error Guard",
            Language = SnippetLanguage.JavaScript,
            Description = "Safe async fetch wrapper checking response.ok before parsing JSON.",
            DescriptionRu = "Безопасная обёртка над fetch с проверкой response.ok перед разбором JSON.",
            TagsCsv = "javascript, fetch, rest-api",
            CreatedAtUtc = now.AddMinutes(-22),
            UpdatedAtUtc = now.AddMinutes(-22),
            Code = """
                async function fetchJson(url) {
                  const response = await fetch(url);
                  if (!response.ok) {
                    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
                  }
                  return response.json();
                }
                """
        },
        new Snippet
        {
            Title = "Multi-Stage Dockerfile for .NET Web App",
            Language = SnippetLanguage.Docker,
            Description = "Small production container image using SDK build stage and ASP.NET runtime.",
            DescriptionRu = "Оптимизированный многоступенчатый Dockerfile для сборки и запуска веб-приложения на .NET.",
            TagsCsv = "docker, dotnet, deployment",
            CreatedAtUtc = now.AddMinutes(-25),
            UpdatedAtUtc = now.AddMinutes(-25),
            Code = """
                FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
                WORKDIR /src
                COPY . .
                RUN dotnet publish src/DevVault.Web/DevVault.Web.csproj -c Release -o /app/publish

                FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
                WORKDIR /app
                COPY --from=build /app/publish .
                EXPOSE 8080
                ENTRYPOINT ["dotnet", "DevVault.Web.dll"]
                """
        },
        new Snippet
        {
            Title = "Git Feature Branch & Clean Sync Workflow",
            Language = SnippetLanguage.Git,
            Description = "Everyday Git commands for working cleanly on feature branches.",
            DescriptionRu = "Базовый набор команд Git для аккуратной работы в отдельных ветках.",
            TagsCsv = "git, workflow",
            CreatedAtUtc = now.AddMinutes(-30),
            UpdatedAtUtc = now.AddMinutes(-30),
            Code = """
                git checkout main
                git pull origin main
                git checkout -b feat/add-search-filter
                git add .
                git commit -m "feat: add debounced snippet search"
                git push -u origin feat/add-search-filter
                """
        }
    ];

    private static List<InterviewCard> GetStarterInterviewCards(DateTime now) =>
    [
        // === 1. Project Structure & Architecture ===
        new InterviewCard
        {
            Topic = "Architecture & Project Structure",
            TopicRu = "Архитектура и структура проектов",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "Why split a web application into multiple layers (Core/Domain, Data/DAL, Web/Presentation)?",
            QuestionRu = "Зачем разделять веб-приложение на слои (Core/Domain, Data/DAL, Web/Presentation)?",
            Answer = "Layering separates responsibilities: controllers stay thin and handle HTTP/UI only, business rules live in services without depending on database details, and data access sits behind interfaces. This makes code easier to test, maintain, and swap (e.g. SQLite to PostgreSQL).",
            AnswerRu = "Разделение ответственности (Separation of Concerns): контроллеры отвечают только за HTTP и UI, бизнес-логика находится в сервисах, а работа с БД — в репозиториях за интерфейсами. Код проще тестировать, поддерживать и менять (например, заменить SQLite на PostgreSQL без переписывания логики).",
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        },
        new InterviewCard
        {
            Topic = "Architecture & Project Structure",
            TopicRu = "Архитектура и структура проектов",
            Difficulty = DifficultyLevel.Middle,
            Status = MasteryStatus.ToReview,
            Question = "Explain Clean Architecture vs traditional 3-tier architecture and how dependencies flow.",
            QuestionRu = "В чём отличие Clean Architecture от классической 3-слойной архитектуры и куда направлены зависимости?",
            Answer = "In classic 3-tier, UI depends on Business Logic which depends on Data Access (DAL). In Clean Architecture, dependencies point inward toward Domain/Core via interfaces (Dependency Inversion Principle): Infrastructure implements repository interfaces defined in Core so business logic never depends on EF Core or a specific DB.",
            AnswerRu = "В классической 3-слойной архитектуре UI зависит от BLL, а BLL — от DAL. В Clean Architecture все зависимости направлены внутрь к ядру (Domain/Core) через инверсию зависимостей (DIP): слой Data/Infrastructure реализует интерфейсы, объявленные в Core, поэтому бизнес-логика не привязана к EF Core или конкретной БД.",
            CreatedAtUtc = now.AddMinutes(-1),
            UpdatedAtUtc = now.AddMinutes(-1)
        },
        new InterviewCard
        {
            Topic = "Architecture & Project Structure",
            TopicRu = "Архитектура и структура проектов",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What is the difference between an Entity, a DTO, and a ViewModel?",
            QuestionRu = "В чём разница между Entity, DTO и ViewModel?",
            Answer = "An Entity maps directly to a database table. A DTO (Data Transfer Object) carries only the fields needed across service/API boundaries without exposing sensitive DB columns. A ViewModel shapes data specifically for a UI view (often adding validation attributes, dropdown lists, or display formatting).",
            AnswerRu = "Entity отражает таблицу в базе данных. DTO (Data Transfer Object) переносит только нужные поля между слоями или по API, не раскрывая лишние поля БД. ViewModel формирует данные под конкретное UI-представление (часто с атрибутами валидации и списками для выпадающих меню).",
            CreatedAtUtc = now.AddMinutes(-2),
            UpdatedAtUtc = now.AddMinutes(-2)
        },
        new InterviewCard
        {
            Topic = "Architecture & Project Structure",
            TopicRu = "Архитектура и структура проектов",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "Explain the SOLID principles briefly with focus on SRP and DIP.",
            QuestionRu = "Объясни принципы SOLID, особенно SRP и DIP на примере C#.",
            Answer = "S (Single Responsibility): one class has one reason to change (e.g., separate controller from business service). O (Open/Closed): extend behavior via interfaces/polymorphism without editing existing code. L (Liskov Substitution): subtypes must honor base contracts. I (Interface Segregation): prefer small focused interfaces. D (Dependency Inversion): depend on abstractions (ISnippetRepository), not concrete classes.",
            AnswerRu = "S — единственная ответственность (контроллер не должен содержать SQL и бизнес-правила). O — открытость расширению, закрытость изменению. L — подстановка Лисков (наследник не ломает контракт базы). I — разделение интерфейсов на небольшие и целевые. D — зависимость от абстракций (ISnippetRepository), а не от конкретных реализаций.",
            CreatedAtUtc = now.AddMinutes(-3),
            UpdatedAtUtc = now.AddMinutes(-3)
        },
        new InterviewCard
        {
            Topic = "Architecture & Project Structure",
            TopicRu = "Архитектура и структура проектов",
            Difficulty = DifficultyLevel.Middle,
            Status = MasteryStatus.ToReview,
            Question = "What is the Repository Pattern and when can it be overkill with EF Core?",
            QuestionRu = "Зачем нужен паттерн Repository и когда он бывает избыточен с EF Core?",
            Answer = "Repository centralizes data queries and hides persistence details behind an interface, making unit testing and query reuse cleaner. However, EF Core's DbContext/DbSet already acts as Unit of Work + Repository, so thin 1-to-1 wrappers with no extra query logic can add boilerplate—unless you want strict testability or multiple data sources.",
            AnswerRu = "Repository инкапсулирует запросы к данным за интерфейсом, упрощая тестирование и переиспользование фильтров. Но сам DbContext/DbSet в EF Core уже реализует Unit of Work и Repository, поэтому пустые обёртки 1-в-1 без собственной логики могут быть избыточны — паттерн оправдан для сложных запросов, изоляции тестов или смены хранилищ.",
            CreatedAtUtc = now.AddMinutes(-4),
            UpdatedAtUtc = now.AddMinutes(-4)
        },

        // === 2. C# & OOP Fundamentals ===
        new InterviewCard
        {
            Topic = "C# & OOP",
            TopicRu = "C# и ООП",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What are the 4 pillars of OOP and how are they implemented in C#?",
            QuestionRu = "Назови 4 принципа ООП и как они реализуются в C#.",
            Answer = "Encapsulation (private fields, properties, access modifiers), Inheritance (class Derived : Base), Polymorphism (virtual/override methods and interface implementations), and Abstraction (abstract classes and interfaces hiding implementation details).",
            AnswerRu = "Инкапсуляция (модификаторы доступа private/protected, свойства), Наследование (class Derived : Base), Полиморфизм (virtual/override и реализация интерфейсов) и Абстракция (абстрактные классы и интерфейсы, скрывающие детали реализации).",
            CreatedAtUtc = now.AddMinutes(-5),
            UpdatedAtUtc = now.AddMinutes(-5)
        },
        new InterviewCard
        {
            Topic = "C# & OOP",
            TopicRu = "C# и ООП",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What is the difference between an Abstract Class and an Interface in C#?",
            QuestionRu = "В чём разница между абстрактным классом и интерфейсом в C#?",
            Answer = "An abstract class can hold fields, constructors, state, and shared implementation, and a class can inherit only one base class. An interface defines a capability contract (a class can implement multiple interfaces), cannot hold instance fields, and supports default method implementations since C# 8.",
            AnswerRu = "Абстрактный класс может содержать поля состояния, конструкторы и общую логику, но наследовать можно только один класс. Интерфейс описывает контракт поведения (класс может реализовать много интерфейсов), не хранит поля экземпляра и с C# 8 допускает методы по умолчанию.",
            CreatedAtUtc = now.AddMinutes(-6),
            UpdatedAtUtc = now.AddMinutes(-6)
        },
        new InterviewCard
        {
            Topic = "C# & OOP",
            TopicRu = "C# и ООП",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "Value Types vs Reference Types in C#: what is stored on Stack vs Heap and what is Boxing?",
            QuestionRu = "Значимые (Value) и ссылочные (Reference) типы в C#: Stack, Heap и Boxing/Unboxing.",
            Answer = "Value types (int, bool, struct, enum) store their data directly (on the stack for locals, or inline inside objects) and copy by value. Reference types (class, string, array) allocate on the managed heap and pass references. Boxing wraps a value type inside an object on the heap, causing extra allocation; generics (List<T>) avoid boxing.",
            AnswerRu = "Значимые типы (int, bool, struct, enum) хранят само значение (в стеке для локальных переменных или внутри объекта) и копируются по значению. Ссылочные (class, string, массивы) живут в управляемой куче (Heap), а передаётся ссылка. Boxing упаковывает значимый тип в object в куче (лишняя аллокация); дженерики вроде List<T> позволяют этого избежать.",
            CreatedAtUtc = now.AddMinutes(-7),
            UpdatedAtUtc = now.AddMinutes(-7)
        },
        new InterviewCard
        {
            Topic = "C# & OOP",
            TopicRu = "C# и ООП",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What is the difference between class, struct, and record in C#?",
            QuestionRu = "В чём разница между class, struct и record в C#?",
            Answer = "class is a reference type with reference equality; struct is a lightweight value type without heap allocation for locals; record (record class by default) is designed for immutable data models/DTOs with built-in value-based equality (Equals/==) and non-destructive mutation via 'with' expressions.",
            AnswerRu = "class — ссылочный тип со сравнением по ссылке; struct — лёгкий значимый тип без аллокации в куче; record (по умолчанию ссылочный) создан для неизменяемых моделей/DTO: автоматически генерирует сравнение по значениям полей и копирование с изменением через оператор 'with'.",
            CreatedAtUtc = now.AddMinutes(-8),
            UpdatedAtUtc = now.AddMinutes(-8)
        },
        new InterviewCard
        {
            Topic = "C# & OOP",
            TopicRu = "C# и ООП",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.Learning,
            Question = "What is the difference between IEnumerable<T>, ICollection<T>, and IQueryable<T>?",
            QuestionRu = "В чём разница между IEnumerable<T>, ICollection<T> и IQueryable<T>?",
            Answer = "IEnumerable<T> supports forward-only iteration and executes LINQ filters in memory (client-side). ICollection<T> extends it with Count, Add, and Remove for in-memory collections. IQueryable<T> builds an expression tree that EF Core translates into SQL so filtering and paging execute on the database server.",
            AnswerRu = "IEnumerable<T> подходит для перебора и выполняет LINQ-фильтры в памяти приложения. ICollection<T> добавляет Count, Add и Remove. IQueryable<T> строит дерево выражений (Expression Tree), которое EF Core переводит в SQL — фильтрация, сортировка и пагинация выполняются на стороне БД.",
            CreatedAtUtc = now.AddMinutes(-9),
            UpdatedAtUtc = now.AddMinutes(-9)
        },
        new InterviewCard
        {
            Topic = "C# & OOP",
            TopicRu = "C# и ООП",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "Why is string immutable in C# and when should you use StringBuilder?",
            QuestionRu = "Почему string в C# неизменяемый (immutable) и зачем нужен StringBuilder?",
            Answer = "Every modification to a string creates a new string object in memory, which makes strings thread-safe and safe as dictionary keys, but slow in loops. StringBuilder uses a mutable internal char buffer, avoiding repeated heap allocations when concatenating many strings dynamically.",
            AnswerRu = "Любое изменение string создаёт новый объект в памяти — это делает строки потокобезопасными и удобными для ключей Dictionary, но дорогими при склейке в цикле. StringBuilder использует изменяемый буфер символов, избегая лишних аллокаций при множественной конкатенации.",
            CreatedAtUtc = now.AddMinutes(-10),
            UpdatedAtUtc = now.AddMinutes(-10)
        },
        new InterviewCard
        {
            Topic = "C# & OOP",
            TopicRu = "C# и ООП",
            Difficulty = DifficultyLevel.Middle,
            Status = MasteryStatus.ToReview,
            Question = "How does async/await work in C# and why avoid 'async void'?",
            QuestionRu = "Как работает async/await в C# и почему нельзя использовать 'async void' (кроме обработчиков событий)?",
            Answer = "async/await compiles into a state machine that suspends execution at await without blocking the thread (freeing thread-pool threads for other HTTP requests during I/O). 'async void' cannot be awaited, callers cannot catch its exceptions cleanly, and unhandled exceptions can crash the process—always return Task or Task<T>.",
            AnswerRu = "async/await разворачивается компилятором в машину состояний: во время ожидания I/O поток не блокируется и возвращается в пул для других запросов. 'async void' нельзя ожидать через await, его исключения невозможно перехватить в вызывающем коде, и они могут уронить процесс — всегда возвращайте Task или Task<T>.",
            CreatedAtUtc = now.AddMinutes(-11),
            UpdatedAtUtc = now.AddMinutes(-11)
        },
        new InterviewCard
        {
            Topic = "C# & OOP",
            TopicRu = "C# и ООП",
            Difficulty = DifficultyLevel.Middle,
            Status = MasteryStatus.ToReview,
            Question = "What is IDisposable, the 'using' statement, and how does the Garbage Collector work?",
            QuestionRu = "Зачем нужны IDisposable и блок 'using', и как устроен Garbage Collector в .NET?",
            Answer = "The .NET GC automatically frees managed heap memory across three generations (Gen 0, Gen 1, Gen 2) using mark-and-sweep/compaction. Unmanaged resources (file handles, DB connections, sockets) are NOT freed immediately by GC, so classes holding them implement IDisposable and are wrapped in 'using' to deterministically release resources even if an exception occurs.",
            AnswerRu = "Garbage Collector в .NET автоматически очищает управляемую память по 3 поколениям (Gen 0, Gen 1, Gen 2). Неуправляемые ресурсы (файлы, сокеты, соединения с БД) GC сразу не освобождает, поэтому их оборачивают в IDisposable и конструкцию 'using', гарантирующую вызов Dispose() даже при исключении.",
            CreatedAtUtc = now.AddMinutes(-12),
            UpdatedAtUtc = now.AddMinutes(-12)
        },

        // === 3. ASP.NET Core & Web Security ===
        new InterviewCard
        {
            Topic = "ASP.NET Core",
            TopicRu = "ASP.NET Core",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "Explain the three Dependency Injection lifetimes in ASP.NET Core and the Captive Dependency bug.",
            QuestionRu = "Объясни три времени жизни DI в ASP.NET Core и проблему Captive Dependency.",
            Answer = "Transient creates a new instance per resolution; Scoped creates one per HTTP request (ideal for DbContext & repositories); Singleton creates one for the app's lifetime. A Captive Dependency occurs when a Singleton injects a Scoped/Transient service, trapping that short-lived service (like DbContext) forever and causing concurrency or stale-data bugs.",
            AnswerRu = "Transient создаётся при каждом запросе зависимости; Scoped — один раз на HTTP-запрос (идеально для DbContext и репозиториев); Singleton — один на всё приложение. Captive Dependency возникает, когда Singleton принимает Scoped-сервис: тот «застревает» на всё время жизни приложения, ломая потокобезопасность и актуальность данных.",
            CreatedAtUtc = now.AddMinutes(-13),
            UpdatedAtUtc = now.AddMinutes(-13)
        },
        new InterviewCard
        {
            Topic = "ASP.NET Core",
            TopicRu = "ASP.NET Core",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "How does the ASP.NET Core Middleware Pipeline work and why does order matter?",
            QuestionRu = "Как работает конвейер Middleware в ASP.NET Core и почему важен порядок регистрации?",
            Answer = "Middleware components form a chain (Russian-doll / onion model) where each component runs code before and after calling await next(context), or short-circuits early. Order is critical: exception handling goes first, then static files, routing, authentication, authorization, and finally endpoints—otherwise unauthorized requests could bypass auth.",
            AnswerRu = "Middleware выстраиваются в цепочку («матрёшку»): каждый компонент может выполнить код до и после вызова await next(context) или сразу прервать обработку. Порядок критичен: сначала обработчик исключений, затем статика, UseRouting, UseAuthentication, UseAuthorization и в конце эндпоинты — иначе проверка прав не сработает вовремя.",
            CreatedAtUtc = now.AddMinutes(-14),
            UpdatedAtUtc = now.AddMinutes(-14)
        },
        new InterviewCard
        {
            Topic = "ASP.NET Core",
            TopicRu = "ASP.NET Core",
            Difficulty = DifficultyLevel.Middle,
            Status = MasteryStatus.ToReview,
            Question = "What is the difference between Controllers (MVC/API) and Minimal APIs?",
            QuestionRu = "В чём разница между классическими контроллерами (MVC/Web API) и Minimal APIs?",
            Answer = "Controllers use Controller/ControllerBase classes, attribute routing, filters, and conventions—great for large structured apps and Razor Views. Minimal APIs map routes directly to lambda handlers in Program.cs with less ceremony and slightly lower overhead, making them ideal for lightweight microservices and fast JSON endpoints.",
            AnswerRu = "Контроллеры опираются на классы Controller/ControllerBase, фильтры и соглашения MVC — это удобно для крупных приложений и Razor Views. Minimal APIs привязывают маршруты напрямую к лямбдам в Program.cs с минимумом шаблонного кода и меньшими накладными расходами, что отлично подходит для лёгких микросервисов.",
            CreatedAtUtc = now.AddMinutes(-15),
            UpdatedAtUtc = now.AddMinutes(-15)
        },
        new InterviewCard
        {
            Topic = "ASP.NET Core",
            TopicRu = "ASP.NET Core",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "How does ASP.NET Core protect MVC forms against CSRF attacks?",
            QuestionRu = "Как ASP.NET Core защищает MVC-формы от CSRF-атак?",
            Answer = "Using Anti-Forgery tokens: Razor form Tag Helpers automatically embed a hidden __RequestVerificationToken input, and [ValidateAntiForgeryToken] verifies that token against the anti-forgery cookie on POST requests.",
            AnswerRu = "Через Anti-Forgery токены: Tag Helper форм автоматически добавляет скрытое поле __RequestVerificationToken, а атрибут [ValidateAntiForgeryToken] сверяет его с anti-forgery cookie при POST-запросе.",
            CreatedAtUtc = now.AddMinutes(-16),
            UpdatedAtUtc = now.AddMinutes(-16)
        },
        new InterviewCard
        {
            Topic = "ASP.NET Core",
            TopicRu = "ASP.NET Core",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What is the difference between Authentication and Authorization, and Cookie vs JWT auth?",
            QuestionRu = "В чём разница между аутентификацией и авторизацией, а также Cookie и JWT?",
            Answer = "Authentication verifies WHO the user is (401 Unauthorized if missing/invalid). Authorization checks WHAT they are allowed to do via roles/policies (403 Forbidden if denied). Cookies store an encrypted session ticket sent automatically by browsers (great for MVC/same-origin web apps), while JWT is a stateless signed token sent in the Authorization: Bearer header (great for SPAs/mobile/APIs).",
            AnswerRu = "Аутентификация проверяет, КТО пользователь (ошибка 401), а авторизация — ЧТО ему разрешено по ролям/политикам (ошибка 403). Cookie-аутентификация автоматически передаётся браузером (удобно для MVC), а JWT — самодостаточный подписанный токен в заголовке Authorization: Bearer (удобно для SPA, мобильных приложений и API).",
            CreatedAtUtc = now.AddMinutes(-17),
            UpdatedAtUtc = now.AddMinutes(-17)
        },

        // === 4. EF Core & SQL ===
        new InterviewCard
        {
            Topic = "EF Core & SQL",
            TopicRu = "EF Core и SQL",
            Difficulty = DifficultyLevel.Middle,
            Status = MasteryStatus.ToReview,
            Question = "What is the N+1 query problem and how do you fix it in EF Core?",
            QuestionRu = "Что такое проблема N+1 запросов и как её решить в EF Core?",
            Answer = "N+1 occurs when loading N parent rows triggers N separate SQL queries for related child entities (e.g., inside a loop or lazy loading). Fix it with eager loading (.Include / .ThenInclude), split queries (.AsSplitQuery), or projecting only needed columns via .Select(...).",
            AnswerRu = "Проблема N+1 возникает, когда после загрузки N родительских записей выполняется N дополнительных SQL-запросов для дочерних связей. Решается жадной загрузкой (.Include / .ThenInclude), .AsSplitQuery() или проекцией нужных полей через .Select(...).",
            CreatedAtUtc = now.AddMinutes(-18),
            UpdatedAtUtc = now.AddMinutes(-18)
        },
        new InterviewCard
        {
            Topic = "EF Core & SQL",
            TopicRu = "EF Core и SQL",
            Difficulty = DifficultyLevel.Middle,
            Status = MasteryStatus.Mastered,
            Question = "Why use AsNoTracking() on read-only EF Core queries?",
            QuestionRu = "Зачем использовать AsNoTracking() в запросах только на чтение?",
            Answer = "AsNoTracking() skips creating ChangeTracker snapshots in memory, reducing allocations and speeding up read-only queries where entities are displayed and not modified back into the database.",
            AnswerRu = "AsNoTracking() отключает создание снимков в Change Tracker, уменьшая потребление памяти и ускоряя запросы, когда сущности загружаются только для отображения без последующего SaveChanges().",
            CreatedAtUtc = now.AddMinutes(-19),
            UpdatedAtUtc = now.AddMinutes(-19)
        },
        new InterviewCard
        {
            Topic = "EF Core & SQL",
            TopicRu = "EF Core и SQL",
            Difficulty = DifficultyLevel.Middle,
            Status = MasteryStatus.ToReview,
            Question = "Why is DbContext NOT thread-safe and how should you manage migrations in production?",
            QuestionRu = "Почему DbContext не потокобезопасен и как безопасно применять миграции в продакшене?",
            Answer = "DbContext tracks entity state internally, so running concurrent queries on one instance throws InvalidOperationException or corrupts state—always give each request/task its own scoped DbContext. In multi-instance production CI/CD, avoid calling Database.Migrate() on startup; generate idempotent SQL scripts (dotnet ef migrations script) or run a dedicated migration job.",
            AnswerRu = "DbContext хранит внутреннее состояние отслеживания, поэтому параллельные запросы к одному экземпляру вызывают ошибки и повреждение состояния — у каждого запроса/задачи должен быть свой Scoped DbContext. В продакшене с несколькими инстансами лучше не вызывать Database.Migrate() при старте, а накатывать миграции отдельным шагом CI/CD.",
            CreatedAtUtc = now.AddMinutes(-20),
            UpdatedAtUtc = now.AddMinutes(-20)
        },
        new InterviewCard
        {
            Topic = "EF Core & SQL",
            TopicRu = "EF Core и SQL",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What is the difference between INNER JOIN, LEFT JOIN, and SQL Indexes?",
            QuestionRu = "В чём разница между INNER JOIN и LEFT JOIN, и как работают индексы в SQL?",
            Answer = "INNER JOIN returns only rows with matching keys in both tables; LEFT JOIN returns all rows from the left table plus matching right rows (or NULL if no match). An index (usually B-Tree) speeds up WHERE/JOIN/ORDER BY lookups from full table scan O(N) to O(log N), at the cost of extra disk space and slightly slower INSERT/UPDATE writes.",
            AnswerRu = "INNER JOIN возвращает только совпавшие строки из обеих таблиц; LEFT JOIN возвращает все строки левой таблицы и совпадения из правой (либо NULL, если пары нет). Индекс (обычно B-Tree) ускоряет поиск/сортировку с полного сканирования O(N) до O(log N), но занимает место и чуть замедляет запись INSERT/UPDATE.",
            CreatedAtUtc = now.AddMinutes(-21),
            UpdatedAtUtc = now.AddMinutes(-21)
        },
        new InterviewCard
        {
            Topic = "EF Core & SQL",
            TopicRu = "EF Core и SQL",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What do the ACID properties of database transactions stand for?",
            QuestionRu = "Что означают свойства ACID у транзакций в базах данных?",
            Answer = "Atomicity (all operations succeed or all roll back), Consistency (constraints and invariants remain valid), Isolation (concurrent transactions don't corrupt each other), and Durability (once committed, data survives crashes).",
            AnswerRu = "Atomicity (атомарность — либо всё выполнилось, либо всё откатилось), Consistency (согласованность ограничений и связей БД), Isolation (изоляция параллельных транзакций друг от друга) и Durability (долговечность — зафиксированные данные сохраняются даже при сбое).",
            CreatedAtUtc = now.AddMinutes(-22),
            UpdatedAtUtc = now.AddMinutes(-22)
        },

        // === 5. Web, Frontend & HTTP ===
        new InterviewCard
        {
            Topic = "Web & HTTP",
            TopicRu = "Web и HTTP",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.Learning,
            Question = "What is the difference between PUT and PATCH, and which HTTP methods are idempotent?",
            QuestionRu = "В чём разница между PUT и PATCH, и какие HTTP-методы идемпотентны?",
            Answer = "PUT replaces the entire resource, whereas PATCH applies a partial update with only changed fields. Idempotent methods (GET, PUT, DELETE, HEAD) produce the same server state whether called once or multiple times; POST is not idempotent because repeating it can create duplicate resources.",
            AnswerRu = "PUT полностью заменяет ресурс, а PATCH обновляет только переданные поля. Идемпотентные методы (GET, PUT, DELETE, HEAD) при повторном вызове оставляют то же состояние сервера, что и при первом; POST не идемпотентен, так как повтор может создать дубликат.",
            CreatedAtUtc = now.AddMinutes(-23),
            UpdatedAtUtc = now.AddMinutes(-23)
        },
        new InterviewCard
        {
            Topic = "Web & HTTP",
            TopicRu = "Web и HTTP",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What is CORS and why does it happen in browsers but not in Postman/curl?",
            QuestionRu = "Что такое CORS и почему эта ошибка возникает в браузере, но не в Postman или curl?",
            Answer = "CORS (Cross-Origin Resource Sharing) is a browser security enforcement of the Same-Origin Policy: a script on origin A cannot read responses from origin B (different scheme, domain, or port) unless server B explicitly allows origin A via Access-Control-Allow-Origin headers. Postman and curl are not browsers, so they do not enforce browser CORS checks.",
            AnswerRu = "CORS — это политика безопасности браузера (Same-Origin Policy): JS с домена A не может читать ответы от сервера B (другой протокол, домен или порт), если сервер B явно не разрешил это заголовками Access-Control-Allow-Origin. Postman и curl не являются браузерами, поэтому не применяют CORS-ограничения.",
            CreatedAtUtc = now.AddMinutes(-24),
            UpdatedAtUtc = now.AddMinutes(-24)
        },

        // === 6. Testing, Git & Docker ===
        new InterviewCard
        {
            Topic = "Testing & DevOps",
            TopicRu = "Тестирование и DevOps",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What is the difference between Unit Tests and Integration Tests, and why use Moq / in-memory SQLite?",
            QuestionRu = "В чём разница между Unit- и Integration-тестами, и зачем используют Moq или in-memory SQLite?",
            Answer = "Unit tests verify a single class/method in isolation using mocks (Moq) for fast feedback. Integration tests verify multiple components working together (e.g., Service + EF Core + real SQLite :memory: or WebApplicationFactory HTTP tests) to catch real SQL/mapping/routing bugs.",
            AnswerRu = "Unit-тесты проверяют один класс или метод изолированно с моками (Moq) для мгновенной обратной связи. Integration-тесты проверяют связку слоёв целиком (например, Service + EF Core + SQLite :memory: или WebApplicationFactory), выявляя реальные ошибки SQL-запросов, маппинга и маршрутизации.",
            CreatedAtUtc = now.AddMinutes(-25),
            UpdatedAtUtc = now.AddMinutes(-25)
        },
        new InterviewCard
        {
            Topic = "Testing & DevOps",
            TopicRu = "Тестирование и DevOps",
            Difficulty = DifficultyLevel.Junior,
            Status = MasteryStatus.ToReview,
            Question = "What is the difference between 'git merge' and 'git rebase', and Docker Image vs Container?",
            QuestionRu = "В чём разница между 'git merge' и 'git rebase', а также Docker Image и Container?",
            Answer = "git merge combines two branches with a merge commit preserving exact history; git rebase replays commits onto a target branch for a clean linear history (never rebase shared public branches). A Docker Image is a read-only template/snapshot of app + runtime; a Container is a live running instance of that image.",
            AnswerRu = "git merge объединяет ветки через merge-коммит, сохраняя всю историю ветвлений; git rebase переносит коммиты поверх целевой ветки, делая историю линейной (нельзя делать rebase общих веток). Docker Image — неизменяемый шаблон со средой и приложением, а Container — запущенный экземпляр этого образа.",
            CreatedAtUtc = now.AddMinutes(-26),
            UpdatedAtUtc = now.AddMinutes(-26)
        }
    ];
}

using System.Globalization;
using DevVault.Core.Interfaces;
using DevVault.Data;
using DevVault.Data.Repositories;
using DevVault.Web.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLocalization();
builder.Services.AddControllersWithViews()
    .AddViewLocalization();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=devvault.db";

builder.Services.AddDbContext<DevVaultDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddScoped<ISnippetRepository, SnippetRepository>();
builder.Services.AddScoped<IInterviewCardRepository, InterviewCardRepository>();
builder.Services.AddScoped<IVaultService, VaultService>();

var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("ru") };
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.RequestCultureProviders = [new CookieRequestCultureProvider()];
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DevVaultDbContext>();
    await DbSeeder.InitializeAsync(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Snippets/Index");
    app.UseHsts();
}

app.UseRequestLocalization();
app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Interview}/{action=Index}/{id?}");

app.Run();

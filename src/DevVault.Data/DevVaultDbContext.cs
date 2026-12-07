using DevVault.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace DevVault.Data;

/// <summary>
/// EF Core database context for DevVault snippets and interview flashcards.
/// </summary>
public class DevVaultDbContext(DbContextOptions<DevVaultDbContext> options) : DbContext(options)
{
    public DbSet<Snippet> Snippets => Set<Snippet>();
    public DbSet<InterviewCard> InterviewCards => Set<InterviewCard>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Snippet>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Title).HasMaxLength(160).IsRequired();
            entity.Property(s => s.Description).HasMaxLength(500);
            entity.Property(s => s.Code).IsRequired();
            entity.Property(s => s.TagsCsv).HasMaxLength(250);
            entity.HasIndex(s => s.Language);
            entity.HasIndex(s => s.IsPinned);
        });

        modelBuilder.Entity<InterviewCard>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Question).HasMaxLength(400).IsRequired();
            entity.Property(c => c.Answer).IsRequired();
            entity.Property(c => c.Topic).HasMaxLength(80).IsRequired();
            entity.HasIndex(c => c.Topic);
            entity.HasIndex(c => c.Status);
        });
    }
}

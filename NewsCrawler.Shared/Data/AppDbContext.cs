using Microsoft.EntityFrameworkCore;
using NewsCrawler.Shared.Models;

namespace NewsCrawler.Shared.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Article> Articles => Set<Article>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Article>(entity =>
        {
            entity.HasIndex(a => a.Url).IsUnique();

            entity.Property(a => a.Title)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(a => a.Description)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(a => a.Content)
                .HasColumnType("longtext")
                .IsRequired();

            entity.Property(a => a.Url)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(a => a.CrawledAt)
                .IsRequired();
        });
    }
}

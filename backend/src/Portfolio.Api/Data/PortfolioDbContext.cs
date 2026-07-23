using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Portfolio.Domain.Entities;

namespace Portfolio.Api.Data;

public class PortfolioDbContext(DbContextOptions<PortfolioDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<ExperienceEntry> ExperienceEntries => Set<ExperienceEntry>();
    public DbSet<EducationEntry> EducationEntries => Set<EducationEntry>();
    public DbSet<SkillGroup> SkillGroups => Set<SkillGroup>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Unit separator (0x1F) joins list-of-strings columns; it never appears in seeded content.
        var stringListConverter = new ValueConverter<List<string>, string>(
            v => string.Join('', v),
            v => v.Length == 0 ? new List<string>() : v.Split('', StringSplitOptions.None).ToList());

        modelBuilder.Entity<Project>()
            .HasIndex(p => p.Slug)
            .IsUnique();

        modelBuilder.Entity<Post>()
            .HasIndex(p => p.Slug)
            .IsUnique();

        modelBuilder.Entity<Post>()
            .HasMany(p => p.Comments)
            .WithOne(c => c.Post)
            .HasForeignKey(c => c.PostId);

        modelBuilder.Entity<ExperienceEntry>()
            .Property(e => e.Bullets)
            .HasConversion(stringListConverter);

        modelBuilder.Entity<SkillGroup>()
            .Property(s => s.Skills)
            .HasConversion(stringListConverter);
    }
}

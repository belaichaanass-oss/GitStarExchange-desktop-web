using GitStarExchange.Contracts.Entities;
using Microsoft.EntityFrameworkCore;

namespace GitStarExchange.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Developer> Developers => Set<Developer>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<RepositoryItem> Repositories => Set<RepositoryItem>();
    public DbSet<ExchangeCampaign> Campaigns => Set<ExchangeCampaign>();
    public DbSet<ExchangeAction> Actions => Set<ExchangeAction>();
    public DbSet<CreditTransaction> CreditTransactions => Set<CreditTransaction>();
    public DbSet<RepoMetricSnapshot> RepoMetricSnapshots => Set<RepoMetricSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Developer>(entity =>
        {
            entity.ToTable("Developers");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Username).HasMaxLength(60).IsRequired();
            entity.Property(d => d.DisplayName).HasMaxLength(100).IsRequired();
            entity.Property(d => d.Email).HasMaxLength(160).IsRequired();
            entity.Property(d => d.PasswordHash).HasMaxLength(256).IsRequired();
            entity.Property(d => d.GitHubUsername).HasMaxLength(80);
            entity.Property(d => d.AvatarUrl).HasMaxLength(300);
            entity.Property(d => d.Bio).HasMaxLength(400);
            entity.HasIndex(d => d.Username).IsUnique();
            entity.HasIndex(d => d.Email).IsUnique();
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.ToTable("UserSessions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.TokenHash).HasMaxLength(128).IsRequired();
            entity.HasIndex(s => s.TokenHash).IsUnique();
            entity.HasOne(s => s.Developer)
                  .WithMany(d => d.Sessions)
                  .HasForeignKey(s => s.DeveloperId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RepositoryItem>(entity =>
        {
            entity.ToTable("Repositories");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.GitHubOwner).HasMaxLength(100).IsRequired();
            entity.Property(r => r.RepoName).HasMaxLength(120).IsRequired();
            entity.Property(r => r.FullName).HasMaxLength(230).IsRequired();
            entity.Property(r => r.Url).HasMaxLength(300).IsRequired();
            entity.Property(r => r.Description).HasMaxLength(500);
            entity.Property(r => r.PrimaryLanguage).HasMaxLength(60);
            entity.Property(r => r.Tags).HasMaxLength(250);
            entity.HasIndex(r => r.FullName).IsUnique();
            entity.HasOne(r => r.Owner)
                  .WithMany(d => d.Repositories)
                  .HasForeignKey(r => r.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExchangeCampaign>(entity =>
        {
            entity.ToTable("Campaigns");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Title).HasMaxLength(140).IsRequired();
            entity.Property(c => c.Instructions).HasMaxLength(600);
            entity.HasIndex(c => new { c.Status, c.ActionType });
            entity.HasOne(c => c.Repository)
                  .WithMany(r => r.Campaigns)
                  .HasForeignKey(c => c.RepositoryId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(c => c.Owner)
                  .WithMany(d => d.Campaigns)
                  .HasForeignKey(c => c.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExchangeAction>(entity =>
        {
            entity.ToTable("ExchangeActions");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.FeedbackComment).HasMaxLength(1000);
            entity.Property(a => a.VerificationNote).HasMaxLength(300);
            entity.HasIndex(a => new { a.CampaignId, a.ActorId }).IsUnique();
            entity.HasIndex(a => new { a.ActorId, a.CreatedAt });
            entity.HasOne(a => a.Campaign)
                  .WithMany(c => c.Actions)
                  .HasForeignKey(a => a.CampaignId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Repository)
                  .WithMany(r => r.Actions)
                  .HasForeignKey(a => a.RepositoryId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Actor)
                  .WithMany(d => d.ActionsPerformed)
                  .HasForeignKey(a => a.ActorId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CreditTransaction>(entity =>
        {
            entity.ToTable("CreditTransactions");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Description).HasMaxLength(300).IsRequired();
            entity.Property(t => t.ReferenceId).HasMaxLength(80);
            entity.HasIndex(t => new { t.DeveloperId, t.CreatedAt });
            entity.HasOne(t => t.Developer)
                  .WithMany(d => d.Transactions)
                  .HasForeignKey(t => t.DeveloperId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RepoMetricSnapshot>(entity =>
        {
            entity.ToTable("RepoMetricSnapshots");
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => new { s.RepositoryId, s.RecordedAt });
            entity.HasOne(s => s.Repository)
                  .WithMany(r => r.Snapshots)
                  .HasForeignKey(s => s.RepositoryId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

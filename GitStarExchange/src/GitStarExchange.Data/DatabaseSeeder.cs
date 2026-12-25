using GitStarExchange.BusinessEngine;
using GitStarExchange.Contracts;
using GitStarExchange.Contracts.Entities;
using Microsoft.EntityFrameworkCore;

namespace GitStarExchange.Data;

public static class DatabaseSeeder
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        if (await db.Developers.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;

        var anas = new Developer
        {
            Username = "anas",
            DisplayName = "Anas (Admin)",
            Email = "anas@gitstar.local",
            PasswordHash = PasswordSecurityHelper.HashPassword("Admin123!"),
            GitHubUsername = "anas-dotnet",
            Bio = "Architecte .NET 10, passionné de C#, VB.NET et d'outillage open source.",
            Credits = 165,
            ReputationScore = 225,
            DailyStreak = 5,
            Role = UserRole.Admin,
            CreatedAt = now.AddDays(-28),
            LastDailyBonusAt = now.AddDays(-1) // Peut réclamer le bonus du jour immédiatement !
        };

        var sara = new Developer
        {
            Username = "sara",
            DisplayName = "Sara Benali",
            Email = "sara@gitstar.local",
            PasswordHash = PasswordSecurityHelper.HashPassword("Demo123!"),
            GitHubUsername = "sarabenali-dev",
            Bio = "Développeuse Full-Stack ASP.NET Core & Blazor, fan de UI minimalistes.",
            Credits = 120,
            ReputationScore = 152,
            DailyStreak = 3,
            Role = UserRole.Member,
            CreatedAt = now.AddDays(-21),
            LastDailyBonusAt = now.AddDays(-1)
        };

        var karim = new Developer
        {
            Username = "karim",
            DisplayName = "Karim Idrissi",
            Email = "karim@gitstar.local",
            PasswordHash = PasswordSecurityHelper.HashPassword("Demo123!"),
            GitHubUsername = "karim-tools",
            Bio = "Créateur d'outils CLI et de bibliothèques haute performance en .NET.",
            Credits = 95,
            ReputationScore = 118,
            DailyStreak = 2,
            Role = UserRole.Member,
            CreatedAt = now.AddDays(-18),
            LastDailyBonusAt = now
        };

        var nadia = new Developer
        {
            Username = "nadia",
            DisplayName = "Nadia Mansouri",
            Email = "nadia@gitstar.local",
            PasswordHash = PasswordSecurityHelper.HashPassword("Demo123!"),
            GitHubUsername = "nadia-ai",
            Bio = "Ingénieure IA & Data Science, projets ML.NET et Python.",
            Credits = 140,
            ReputationScore = 88,
            DailyStreak = 1,
            Role = UserRole.Member,
            CreatedAt = now.AddDays(-12),
            LastDailyBonusAt = now.AddDays(-2)
        };

        db.Developers.AddRange(anas, sara, karim, nadia);
        await db.SaveChangesAsync();

        var repos = new List<RepositoryItem>
        {
            new()
            {
                OwnerId = anas.Id,
                GitHubOwner = "anas-dotnet",
                RepoName = "WinFormsDarkKit",
                FullName = "anas-dotnet/WinFormsDarkKit",
                Url = "https://github.com/anas-dotnet/WinFormsDarkKit",
                Description = "Composants modernes en thème sombre pour Windows Forms .NET 10 (graphiques GDI+, cartes KPI et boutons plats).",
                PrimaryLanguage = "C#",
                Category = RepoCategory.Desktop,
                Tags = "winforms,dotnet10,ui,dark-theme",
                GitHubStars = 48,
                GitHubForks = 11,
                GitHubWatchers = 9,
                GitHubOpenIssues = 3,
                InternalStars = 8,
                InternalWatches = 2,
                InternalForks = 1,
                InternalFeedbackCount = 3,
                IsVerified = true,
                CreatedAt = now.AddDays(-24),
                LastSyncedAt = now.AddHours(-3)
            },
            new()
            {
                OwnerId = anas.Id,
                GitHubOwner = "anas-dotnet",
                RepoName = "VbCreditEngine",
                FullName = "anas-dotnet/VbCreditEngine",
                Url = "https://github.com/anas-dotnet/VbCreditEngine",
                Description = "Moteur léger de règles métier, portefeuille de crédits et calcul de réputation écrit en VB.NET strict.",
                PrimaryLanguage = "Visual Basic .NET",
                Category = RepoCategory.Library,
                Tags = "vbnet,business-rules,fintech,nuget",
                GitHubStars = 29,
                GitHubForks = 6,
                GitHubWatchers = 5,
                GitHubOpenIssues = 1,
                InternalStars = 5,
                InternalWatches = 1,
                InternalForks = 1,
                InternalFeedbackCount = 2,
                IsVerified = true,
                CreatedAt = now.AddDays(-17),
                LastSyncedAt = now.AddHours(-5)
            },
            new()
            {
                OwnerId = sara.Id,
                GitHubOwner = "sarabenali-dev",
                RepoName = "AspNetPulse",
                FullName = "sarabenali-dev/AspNetPulse",
                Url = "https://github.com/sarabenali-dev/AspNetPulse",
                Description = "Tableau de bord temps réel de monitoring pour APIs ASP.NET Core avec SQL Server LocalDB.",
                PrimaryLanguage = "C#",
                Category = RepoCategory.Web,
                Tags = "aspnetcore,monitoring,dashboard,sqlserver",
                GitHubStars = 84,
                GitHubForks = 19,
                GitHubWatchers = 14,
                GitHubOpenIssues = 4,
                InternalStars = 11,
                InternalWatches = 3,
                InternalForks = 2,
                InternalFeedbackCount = 4,
                IsVerified = true,
                CreatedAt = now.AddDays(-20),
                LastSyncedAt = now.AddHours(-2)
            },
            new()
            {
                OwnerId = sara.Id,
                GitHubOwner = "sarabenali-dev",
                RepoName = "CleanDocsStudio",
                FullName = "sarabenali-dev/CleanDocsStudio",
                Url = "https://github.com/sarabenali-dev/CleanDocsStudio",
                Description = "Générateur de documentation Markdown et OpenAPI pour équipes francophones.",
                PrimaryLanguage = "TypeScript",
                Category = RepoCategory.DevTools,
                Tags = "openapi,markdown,docs,cli",
                GitHubStars = 52,
                GitHubForks = 8,
                GitHubWatchers = 7,
                GitHubOpenIssues = 2,
                InternalStars = 4,
                InternalWatches = 1,
                InternalForks = 0,
                InternalFeedbackCount = 1,
                IsVerified = true,
                CreatedAt = now.AddDays(-13),
                LastSyncedAt = now.AddHours(-6)
            },
            new()
            {
                OwnerId = karim.Id,
                GitHubOwner = "karim-tools",
                RepoName = "DotNetBenchCLI",
                FullName = "karim-tools/DotNetBenchCLI",
                Url = "https://github.com/karim-tools/DotNetBenchCLI",
                Description = "Utilitaire en ligne de commande pour comparer rapidement vos algorithmes C# et VB.NET.",
                PrimaryLanguage = "C#",
                Category = RepoCategory.DevTools,
                Tags = "cli,benchmark,performance,dotnet",
                GitHubStars = 67,
                GitHubForks = 15,
                GitHubWatchers = 12,
                GitHubOpenIssues = 5,
                InternalStars = 9,
                InternalWatches = 2,
                InternalForks = 1,
                InternalFeedbackCount = 2,
                IsVerified = true,
                CreatedAt = now.AddDays(-16),
                LastSyncedAt = now.AddHours(-4)
            },
            new()
            {
                OwnerId = nadia.Id,
                GitHubOwner = "nadia-ai",
                RepoName = "StarAnomalyML",
                FullName = "nadia-ai/StarAnomalyML",
                Url = "https://github.com/nadia-ai/StarAnomalyML",
                Description = "Notebook et pipeline ML.NET pour détecter les pics inhabituels d'étoiles sur les dépôts open source.",
                PrimaryLanguage = "Python",
                Category = RepoCategory.AI,
                Tags = "mlnet,python,anomaly-detection,github",
                GitHubStars = 36,
                GitHubForks = 9,
                GitHubWatchers = 11,
                GitHubOpenIssues = 2,
                InternalStars = 6,
                InternalWatches = 2,
                InternalForks = 1,
                InternalFeedbackCount = 2,
                IsVerified = true,
                CreatedAt = now.AddDays(-11),
                LastSyncedAt = now.AddHours(-1)
            },
            new()
            {
                OwnerId = nadia.Id,
                GitHubOwner = "nadia-ai",
                RepoName = "FlashPromoSample",
                FullName = "nadia-ai/FlashPromoSample",
                Url = "https://github.com/nadia-ai/FlashPromoSample",
                Description = "Dépôt de démonstration illustrant le détecteur d'anomalies (pic rapide sans review).",
                PrimaryLanguage = "C#",
                Category = RepoCategory.Other,
                Tags = "demo,analytics,anomaly",
                GitHubStars = 4,
                GitHubForks = 1,
                GitHubWatchers = 1,
                GitHubOpenIssues = 0,
                InternalStars = 12,
                InternalWatches = 0,
                InternalForks = 0,
                InternalFeedbackCount = 0,
                IsVerified = false,
                CreatedAt = now.AddDays(-8),
                LastSyncedAt = now.AddHours(-8)
            }
        };

        db.Repositories.AddRange(repos);
        await db.SaveChangesAsync();

        // Historique des 14 derniers jours pour alimenter les graphiques de croissance
        var snapshots = new List<RepoMetricSnapshot>();
        for (int i = 0; i < repos.Count; i++)
        {
            var r = repos[i];
            for (int day = 13; day >= 0; day--)
            {
                var date = now.Date.AddDays(-day).AddHours(18);
                int ghBase = Math.Max(0, r.GitHubStars - (day * (i % 3 + 1)));
                int internalBase;

                if (r.RepoName == "FlashPromoSample")
                {
                    // Pic concentré volontaire pour démonstration du détecteur d'anomalies VB.NET !
                    internalBase = day switch
                    {
                        > 2 => 0,
                        2 => 1,
                        1 => 11,
                        _ => r.InternalStars
                    };
                }
                else
                {
                    internalBase = Math.Max(0, r.InternalStars - (int)Math.Round(day * (r.InternalStars / 14.0)));
                }

                snapshots.Add(new RepoMetricSnapshot
                {
                    RepositoryId = r.Id,
                    RecordedAt = date,
                    GitHubStars = ghBase,
                    InternalStars = internalBase,
                    Forks = Math.Max(0, r.GitHubForks - day / 3),
                    Watchers = Math.Max(0, r.GitHubWatchers - day / 4)
                });
            }
        }
        db.RepoMetricSnapshots.AddRange(snapshots);

        // Campagnes d'échange réalistes
        var campaigns = new List<ExchangeCampaign>
        {
            new()
            {
                RepositoryId = repos[2].Id,
                OwnerId = sara.Id,
                Title = "Découvrir AspNetPulse & donner une étoile",
                Instructions = "Parcourez le README et la configuration SQL LocalDB, puis soutenez le projet si le concept vous plaît.",
                ActionType = ExchangeActionType.Star,
                RewardCredits = 6,
                TargetActions = 10,
                CompletedActions = 3,
                BudgetCredits = 60,
                SpentCredits = 18,
                Status = CampaignStatus.Active,
                CreatedAt = now.AddDays(-5),
                UpdatedAt = now.AddHours(-6)
            },
            new()
            {
                RepositoryId = repos[4].Id,
                OwnerId = karim.Id,
                Title = "Review technique de DotNetBenchCLI",
                Instructions = "Testez ou lisez BenchmarkRunner.cs et laissez un retour constructif sur la CLI ou les rapports JSON.",
                ActionType = ExchangeActionType.Feedback,
                RewardCredits = 18,
                TargetActions = 6,
                CompletedActions = 2,
                BudgetCredits = 108,
                SpentCredits = 36,
                Status = CampaignStatus.Active,
                CreatedAt = now.AddDays(-4),
                UpdatedAt = now.AddHours(-10)
            },
            new()
            {
                RepositoryId = repos[5].Id,
                OwnerId = nadia.Id,
                Title = "Suivre les releases de StarAnomalyML",
                Instructions = "Ajoutez le dépôt en Watch pour recevoir les prochaines versions du pipeline ML.NET.",
                ActionType = ExchangeActionType.Watch,
                RewardCredits = 7,
                TargetActions = 8,
                CompletedActions = 2,
                BudgetCredits = 56,
                SpentCredits = 14,
                Status = CampaignStatus.Active,
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddHours(-4)
            },
            new()
            {
                RepositoryId = repos[3].Id,
                OwnerId = sara.Id,
                Title = "Fork & essai de CleanDocsStudio",
                Instructions = "Forkez le modèle pour tester la génération OpenAPI en français sur votre propre API.",
                ActionType = ExchangeActionType.Fork,
                RewardCredits = 12,
                TargetActions = 5,
                CompletedActions = 1,
                BudgetCredits = 60,
                SpentCredits = 12,
                Status = CampaignStatus.Active,
                CreatedAt = now.AddDays(-2),
                UpdatedAt = now.AddHours(-12)
            },
            new()
            {
                RepositoryId = repos[0].Id,
                OwnerId = anas.Id,
                Title = "Feedback UX sur WinFormsDarkKit",
                Instructions = "Donnez votre avis sur le contraste sombre et l'ergonomie des DataGridView sous Windows 11.",
                ActionType = ExchangeActionType.Feedback,
                RewardCredits = 16,
                TargetActions = 6,
                CompletedActions = 4,
                BudgetCredits = 96,
                SpentCredits = 64,
                Status = CampaignStatus.Active,
                CreatedAt = now.AddDays(-6),
                UpdatedAt = now.AddHours(-3)
            },
            new()
            {
                RepositoryId = repos[1].Id,
                OwnerId = anas.Id,
                Title = "Visibilité initiale pour VbCreditEngine",
                Instructions = "Explorez les classes VB.NET (Option Strict On) et ajoutez une étoile si la structure vous inspire.",
                ActionType = ExchangeActionType.Star,
                RewardCredits = 5,
                TargetActions = 5,
                CompletedActions = 5,
                BudgetCredits = 25,
                SpentCredits = 25,
                Status = CampaignStatus.Completed,
                CreatedAt = now.AddDays(-12),
                UpdatedAt = now.AddDays(-7),
                CompletedAt = now.AddDays(-7)
            }
        };

        db.Campaigns.AddRange(campaigns);
        await db.SaveChangesAsync();

        // Actions historiques pour démontrer la diversité & éviter l'état vide
        var actions = new List<ExchangeAction>
        {
            new()
            {
                CampaignId = campaigns[4].Id,
                RepositoryId = repos[0].Id,
                ActorId = sara.Id,
                ActionType = ExchangeActionType.Feedback,
                CreditsAwarded = 19,
                FeedbackComment = "Superbe palette sombre ! Un guide rapide pour activer PerMonitorV2 dans le README serait un vrai plus.",
                GitHubVerified = true,
                VerificationNote = "Commentaire constructif vérifié (+3 bonus qualité).",
                CreatedAt = now.AddDays(-4)
            },
            new()
            {
                CampaignId = campaigns[4].Id,
                RepositoryId = repos[0].Id,
                ActorId = karim.Id,
                ActionType = ExchangeActionType.Feedback,
                CreditsAwarded = 19,
                FeedbackComment = "Les graphiques GDI+ sont très fluides sans dépendance NuGet. Je recommande d'ajouter des tooltips au survol.",
                GitHubVerified = false,
                VerificationNote = "Validé en mode communautaire (+3 bonus qualité).",
                CreatedAt = now.AddDays(-2)
            },
            new()
            {
                CampaignId = campaigns[0].Id,
                RepositoryId = repos[2].Id,
                ActorId = karim.Id,
                ActionType = ExchangeActionType.Star,
                CreditsAwarded = 6,
                FeedbackComment = "Le démarrage automatique avec LocalDB est super propre.",
                GitHubVerified = true,
                VerificationNote = "Étoile vérifiée (seed démo).",
                CreatedAt = now.AddDays(-3)
            },
            new()
            {
                CampaignId = campaigns[1].Id,
                RepositoryId = repos[4].Id,
                ActorId = nadia.Id,
                ActionType = ExchangeActionType.Feedback,
                CreditsAwarded = 21,
                FeedbackComment = "Très pratique pour comparer C# vs VB.NET ! L'export CSV des métriques faciliterait l'analyse dans Python.",
                GitHubVerified = true,
                VerificationNote = "Review détaillée (+3 bonus qualité).",
                CreatedAt = now.AddDays(-1)
            },
            new()
            {
                CampaignId = campaigns[5].Id,
                RepositoryId = repos[1].Id,
                ActorId = sara.Id,
                ActionType = ExchangeActionType.Star,
                CreditsAwarded = 5,
                FeedbackComment = "Architecture VB.NET propre et bien documentée.",
                GitHubVerified = true,
                VerificationNote = "Campagne clôturée.",
                CreatedAt = now.AddDays(-8)
            }
        };
        db.Actions.AddRange(actions);

        // Grand livre des transactions
        var txs = new List<CreditTransaction>
        {
            new() { DeveloperId = anas.Id, Amount = 50, BalanceAfter = 50, Type = CreditTransactionType.SignupBonus, Description = "Bonus de bienvenue GitStarExchange", ReferenceId = "SEED-A1", CreatedAt = now.AddDays(-28) },
            new() { DeveloperId = anas.Id, Amount = 12, BalanceAfter = 62, Type = CreditTransactionType.DailyBonus, Description = "Bonus quotidien (série 2j)", ReferenceId = "SEED-A2", CreatedAt = now.AddDays(-15) },
            new() { DeveloperId = anas.Id, Amount = 180, BalanceAfter = 242, Type = CreditTransactionType.EarnedAction, Description = "Reviews & contributions communautaires", ReferenceId = "SEED-A3", CreatedAt = now.AddDays(-9) },
            new() { DeveloperId = anas.Id, Amount = -25, BalanceAfter = 217, Type = CreditTransactionType.CampaignSpend, Description = "Campagne : Visibilité initiale pour VbCreditEngine", ReferenceId = $"CMP-{campaigns[5].Id}", CreatedAt = now.AddDays(-12) },
            new() { DeveloperId = anas.Id, Amount = -96, BalanceAfter = 121, Type = CreditTransactionType.CampaignSpend, Description = "Campagne : Feedback UX sur WinFormsDarkKit", ReferenceId = $"CMP-{campaigns[4].Id}", CreatedAt = now.AddDays(-6) },
            new() { DeveloperId = anas.Id, Amount = 44, BalanceAfter = 165, Type = CreditTransactionType.EarnedAction, Description = "Actions d'échange complétées cette semaine", ReferenceId = "SEED-A4", CreatedAt = now.AddDays(-2) },

            new() { DeveloperId = sara.Id, Amount = 50, BalanceAfter = 50, Type = CreditTransactionType.SignupBonus, Description = "Bonus de bienvenue GitStarExchange", ReferenceId = "SEED-S1", CreatedAt = now.AddDays(-21) },
            new() { DeveloperId = sara.Id, Amount = 19, BalanceAfter = 69, Type = CreditTransactionType.EarnedAction, Description = "Feedback sur WinFormsDarkKit (+3 qualité)", ReferenceId = "SEED-S2", CreatedAt = now.AddDays(-4) },
            new() { DeveloperId = sara.Id, Amount = 51, BalanceAfter = 120, Type = CreditTransactionType.EarnedAction, Description = "Contributions diverses et bonus", ReferenceId = "SEED-S3", CreatedAt = now.AddDays(-1) },

            new() { DeveloperId = karim.Id, Amount = 50, BalanceAfter = 50, Type = CreditTransactionType.SignupBonus, Description = "Bonus de bienvenue GitStarExchange", ReferenceId = "SEED-K1", CreatedAt = now.AddDays(-18) },
            new() { DeveloperId = karim.Id, Amount = 19, BalanceAfter = 69, Type = CreditTransactionType.EarnedAction, Description = "Feedback sur WinFormsDarkKit (+3 qualité)", ReferenceId = "SEED-K2", CreatedAt = now.AddDays(-2) },
            new() { DeveloperId = karim.Id, Amount = 26, BalanceAfter = 95, Type = CreditTransactionType.EarnedAction, Description = "Stars et watches validés", ReferenceId = "SEED-K3", CreatedAt = now.AddDays(-1) },

            new() { DeveloperId = nadia.Id, Amount = 50, BalanceAfter = 50, Type = CreditTransactionType.SignupBonus, Description = "Bonus de bienvenue GitStarExchange", ReferenceId = "SEED-N1", CreatedAt = now.AddDays(-12) },
            new() { DeveloperId = nadia.Id, Amount = 21, BalanceAfter = 71, Type = CreditTransactionType.EarnedAction, Description = "Review sur DotNetBenchCLI (+3 qualité)", ReferenceId = "SEED-N2", CreatedAt = now.AddDays(-1) },
            new() { DeveloperId = nadia.Id, Amount = 69, BalanceAfter = 140, Type = CreditTransactionType.EarnedAction, Description = "Actions communautaires validées", ReferenceId = "SEED-N3", CreatedAt = now.AddHours(-16) }
        };
        db.CreditTransactions.AddRange(txs);

        await db.SaveChangesAsync();
    }
}

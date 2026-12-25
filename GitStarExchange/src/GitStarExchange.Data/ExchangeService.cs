using System.Security.Cryptography;
using GitStarExchange.BusinessEngine;
using GitStarExchange.Contracts;
using GitStarExchange.Contracts.Dtos;
using GitStarExchange.Contracts.Entities;
using Microsoft.EntityFrameworkCore;

namespace GitStarExchange.Data;

public class ExchangeService
{
    private readonly AppDbContext _db;
    private readonly GitHubApiClient _gitHub;

    public ExchangeService(AppDbContext db, GitHubApiClient gitHub)
    {
        _db = db;
        _gitHub = gitHub;
    }

    // ==================== AUTHENTIFICATION & PROFIL ====================

    public async Task<ApiResult<AuthResponseDto>> RegisterAsync(RegisterRequest req)
    {
        var validation = ExchangeValidator.ValidateRegistration(req);
        if (!validation.IsValid)
        {
            return ApiResult<AuthResponseDto>.Fail(validation.ErrorMessage);
        }

        var normalizedUsername = req.Username.Trim().ToLowerInvariant();
        var normalizedEmail = req.Email.Trim().ToLowerInvariant();

        if (await _db.Developers.AnyAsync(d => d.Email.ToLower() == normalizedEmail))
        {
            return ApiResult<AuthResponseDto>.Fail("Cette adresse e-mail est déjà utilisée.");
        }
        if (await _db.Developers.AnyAsync(d => d.Username.ToLower() == normalizedUsername))
        {
            return ApiResult<AuthResponseDto>.Fail("Ce nom d'utilisateur est déjà pris.");
        }

        var now = DateTime.UtcNow;
        var developer = new Developer
        {
            Username = req.Username.Trim(),
            DisplayName = string.IsNullOrWhiteSpace(req.DisplayName) ? req.Username.Trim() : req.DisplayName.Trim(),
            Email = normalizedEmail,
            PasswordHash = PasswordSecurityHelper.HashPassword(req.Password),
            GitHubUsername = (req.GitHubUsername ?? string.Empty).Trim().TrimStart('@'),
            Bio = (req.Bio ?? string.Empty).Trim(),
            Credits = 0,
            ReputationScore = 10,
            DailyStreak = 0,
            Role = UserRole.Member,
            CreatedAt = now,
            LastLoginAt = now
        };

        await using var tx = await _db.Database.BeginTransactionAsync();
        _db.Developers.Add(developer);
        await _db.SaveChangesAsync();

        var signupTx = CreditEngine.ApplyCreditChange(
            developer,
            CreditRules.SignupBonusCredits,
            CreditTransactionType.SignupBonus,
            "Bonus d'inscription GitStarExchange (moteur VB.NET)",
            $"SIGNUP-{developer.Id}",
            now);

        _db.CreditTransactions.Add(signupTx);
        var (rawToken, session) = CreateSession(developer.Id, now);
        _db.UserSessions.Add(session);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var profile = await BuildProfileDtoAsync(developer);
        return ApiResult<AuthResponseDto>.Ok(new AuthResponseDto
        {
            Token = rawToken,
            ExpiresAt = session.ExpiresAt,
            User = profile
        }, $"Compte créé ! +{CreditRules.SignupBonusCredits} crédits offerts.");
    }

    public async Task<ApiResult<AuthResponseDto>> LoginAsync(LoginRequest req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.EmailOrUsername) || string.IsNullOrWhiteSpace(req.Password))
        {
            return ApiResult<AuthResponseDto>.Fail("Identifiant et mot de passe requis.");
        }

        var identifier = req.EmailOrUsername.Trim().ToLowerInvariant();
        var developer = await _db.Developers.FirstOrDefaultAsync(d =>
            d.Email.ToLower() == identifier || d.Username.ToLower() == identifier);

        if (developer == null || !PasswordSecurityHelper.VerifyPassword(req.Password, developer.PasswordHash))
        {
            return ApiResult<AuthResponseDto>.Fail("Identifiants incorrects.");
        }

        var now = DateTime.UtcNow;
        developer.LastLoginAt = now;

        var (rawToken, session) = CreateSession(developer.Id, now);
        _db.UserSessions.Add(session);
        await _db.SaveChangesAsync();

        var profile = await BuildProfileDtoAsync(developer);
        return ApiResult<AuthResponseDto>.Ok(new AuthResponseDto
        {
            Token = rawToken,
            ExpiresAt = session.ExpiresAt,
            User = profile
        }, "Connexion réussie.");
    }

    public async Task<Developer> GetDeveloperByTokenAsync(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return null;
        }

        var tokenHash = PasswordSecurityHelper.ComputeTokenHash(rawToken.Trim());
        var now = DateTime.UtcNow;

        var session = await _db.UserSessions
            .Include(s => s.Developer)
            .FirstOrDefaultAsync(s => s.TokenHash == tokenHash && s.ExpiresAt > now);

        return session?.Developer;
    }

    public async Task LogoutAsync(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return;
        var tokenHash = PasswordSecurityHelper.ComputeTokenHash(rawToken.Trim());
        var session = await _db.UserSessions.FirstOrDefaultAsync(s => s.TokenHash == tokenHash);
        if (session != null)
        {
            _db.UserSessions.Remove(session);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<DeveloperProfileDto> GetProfileAsync(int developerId)
    {
        var dev = await _db.Developers.FindAsync(developerId);
        return dev == null ? null : await BuildProfileDtoAsync(dev);
    }

    public async Task<ApiResult<DailyBonusResultDto>> ClaimDailyBonusAsync(int developerId)
    {
        var dev = await _db.Developers.FindAsync(developerId);
        if (dev == null)
        {
            return ApiResult<DailyBonusResultDto>.Fail("Utilisateur introuvable.");
        }

        var now = DateTime.UtcNow;
        if (!CreditEngine.CanClaimDailyBonus(dev.LastDailyBonusAt, now))
        {
            return ApiResult<DailyBonusResultDto>.Fail("Vous avez déjà réclamé votre bonus quotidien aujourd'hui.");
        }

        var nextStreak = CreditEngine.ComputeNextDailyStreak(dev.DailyStreak, dev.LastDailyBonusAt, now);
        var bonusAmount = CreditEngine.CalculateDailyBonusAmount(nextStreak);

        await using var tx = await _db.Database.BeginTransactionAsync();
        dev.DailyStreak = nextStreak;
        dev.LastDailyBonusAt = now;
        dev.ReputationScore += 2;

        var creditTx = CreditEngine.ApplyCreditChange(
            dev,
            bonusAmount,
            CreditTransactionType.DailyBonus,
            $"Bonus quotidien (série de {nextStreak} jour(s))",
            $"DAILY-{now:yyyyMMdd}-{dev.Id}",
            now);

        _db.CreditTransactions.Add(creditTx);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return ApiResult<DailyBonusResultDto>.Ok(new DailyBonusResultDto
        {
            Claimed = true,
            AmountAwarded = bonusAmount,
            NewBalance = dev.Credits,
            NewStreak = nextStreak,
            Message = $"+{bonusAmount} crédits ajoutés ! Série actuelle : {nextStreak} jour(s)."
        }, $"+{bonusAmount} crédits réclamés !");
    }

    // ==================== TABLEAU DE BORD ====================

    public async Task<DashboardSummaryDto> GetDashboardAsync(int developerId)
    {
        var dev = await _db.Developers.FindAsync(developerId);
        if (dev == null) return null;

        var now = DateTime.UtcNow;
        var profile = await BuildProfileDtoAsync(dev);

        var myRepoIds = await _db.Repositories
            .Where(r => r.OwnerId == developerId)
            .Select(r => r.Id)
            .ToListAsync();

        var activeCampaignsInPool = await _db.Campaigns.CountAsync(c => c.Status == CampaignStatus.Active);
        var myActiveCampaigns = await _db.Campaigns.CountAsync(c => c.OwnerId == developerId && c.Status == CampaignStatus.Active);
        var actionsToday = await _db.Actions.CountAsync(a => a.ActorId == developerId && a.CreatedAt >= now.Date);
        var totalDevs = await _db.Developers.CountAsync();
        var totalExchanges = await _db.Actions.CountAsync();

        var recentTx = await _db.CreditTransactions
            .Where(t => t.DeveloperId == developerId)
            .OrderByDescending(t => t.CreatedAt)
            .Take(8)
            .Select(t => MapTransactionDto(t))
            .ToListAsync();

        var recentFeedbacks = await _db.Actions
            .Include(a => a.Campaign)
            .Include(a => a.Repository)
            .Include(a => a.Actor)
            .Where(a => !string.IsNullOrWhiteSpace(a.FeedbackComment))
            .OrderByDescending(a => a.CreatedAt)
            .Take(6)
            .ToListAsync();

        // Courbe de croissance agrégée du portefeuille (ou de la communauté si l'utilisateur n'a pas encore de dépôt)
        var chartQuery = _db.RepoMetricSnapshots.AsQueryable();
        if (myRepoIds.Count > 0)
        {
            chartQuery = chartQuery.Where(s => myRepoIds.Contains(s.RepositoryId));
        }

        var rawSnapshots = await chartQuery
            .Where(s => s.RecordedAt >= now.Date.AddDays(-13))
            .ToListAsync();

        var chartPoints = rawSnapshots
            .GroupBy(s => s.RecordedAt.Date)
            .OrderBy(g => g.Key)
            .Select(g => new MetricPointDto
            {
                RecordedAt = g.Key,
                GitHubStars = g.Sum(x => x.GitHubStars),
                InternalStars = g.Sum(x => x.InternalStars),
                TotalStars = g.Sum(x => x.GitHubStars + x.InternalStars),
                Forks = g.Sum(x => x.Forks),
                Watchers = g.Sum(x => x.Watchers)
            })
            .ToList();

        var recommended = await GetCampaignFeedAsync(developerId, null, null, null, true);

        return new DashboardSummaryDto
        {
            Profile = profile,
            ActiveCampaignsInPool = activeCampaignsInPool,
            MyActiveCampaigns = myActiveCampaigns,
            MyRepositoriesCount = myRepoIds.Count,
            ActionsTodayCount = actionsToday,
            DailyActionLimit = CreditRules.DailyActionLimit,
            CommunityDevelopersCount = totalDevs,
            CommunityTotalExchanges = totalExchanges,
            RecentTransactions = recentTx,
            RecentFeedbacks = recentFeedbacks.Select(MapActionDto).ToList(),
            PortfolioGrowthChart = chartPoints,
            TopRecommendedCampaigns = recommended.Take(4).ToList()
        };
    }

    // ==================== DÉPÔTS GITHUB ====================

    public async Task<List<RepositoryDto>> GetRepositoriesAsync(int? ownerId = null)
    {
        var query = _db.Repositories
            .Include(r => r.Owner)
            .Include(r => r.Campaigns)
            .Include(r => r.Snapshots)
            .AsQueryable();

        if (ownerId.HasValue)
        {
            query = query.Where(r => r.OwnerId == ownerId.Value);
        }

        var repos = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        return repos.Select(MapRepositoryDto).ToList();
    }

    public async Task<ApiResult<RepositoryDto>> AddRepositoryAsync(int ownerId, CreateRepositoryRequest req)
    {
        var validation = ExchangeValidator.ValidateRepositorySubmission(req);
        if (!validation.IsValid)
        {
            return ApiResult<RepositoryDto>.Fail(validation.ErrorMessage);
        }

        var parsed = GitHubUrlParser.Parse(req.Url);
        if (await _db.Repositories.AnyAsync(r => r.FullName.ToLower() == parsed.FullName.ToLower()))
        {
            return ApiResult<RepositoryDto>.Fail($"Le dépôt {parsed.FullName} est déjà référencé sur la plateforme.");
        }

        string description = (req.Description ?? string.Empty).Trim();
        string language = string.IsNullOrWhiteSpace(req.PrimaryLanguage) ? "C#" : req.PrimaryLanguage.Trim();
        int stars = 0, forks = 0, watchers = 0, issues = 0;
        bool verified = false;
        string syncNote = string.Empty;

        if (req.SyncFromGitHub)
        {
            var meta = await _gitHub.FetchRepositoryMetadataAsync(parsed.Owner, parsed.RepoName);
            if (meta.Found)
            {
                if (string.IsNullOrWhiteSpace(description)) description = meta.Description;
                if (!string.IsNullOrWhiteSpace(meta.PrimaryLanguage)) language = meta.PrimaryLanguage;
                stars = meta.Stars;
                forks = meta.Forks;
                watchers = meta.Watchers;
                issues = meta.OpenIssues;
                verified = true;
                syncNote = " (synchronisé avec GitHub)";
            }
            else
            {
                syncNote = $" ({meta.Message})";
            }
        }

        var now = DateTime.UtcNow;
        var repo = new RepositoryItem
        {
            OwnerId = ownerId,
            GitHubOwner = parsed.Owner,
            RepoName = parsed.RepoName,
            FullName = parsed.FullName,
            Url = parsed.NormalizedUrl,
            Description = description,
            PrimaryLanguage = language,
            Category = req.Category,
            Tags = (req.Tags ?? string.Empty).Trim(),
            GitHubStars = stars,
            GitHubForks = forks,
            GitHubWatchers = watchers,
            GitHubOpenIssues = issues,
            IsVerified = verified,
            CreatedAt = now,
            LastSyncedAt = verified ? now : null
        };

        _db.Repositories.Add(repo);
        await _db.SaveChangesAsync();

        _db.RepoMetricSnapshots.Add(new RepoMetricSnapshot
        {
            RepositoryId = repo.Id,
            RecordedAt = now,
            GitHubStars = stars,
            InternalStars = 0,
            Forks = forks,
            Watchers = watchers
        });

        var owner = await _db.Developers.FindAsync(ownerId);
        if (owner != null)
        {
            owner.ReputationScore += 8;
        }
        await _db.SaveChangesAsync();

        var reloaded = await _db.Repositories
            .Include(r => r.Owner)
            .Include(r => r.Campaigns)
            .Include(r => r.Snapshots)
            .FirstAsync(r => r.Id == repo.Id);

        return ApiResult<RepositoryDto>.Ok(MapRepositoryDto(reloaded), $"Dépôt {parsed.FullName} ajouté{syncNote}.");
    }

    public async Task<ApiResult<RepositoryDto>> SyncRepositoryAsync(int requesterId, int repositoryId, bool isAdmin)
    {
        var repo = await _db.Repositories
            .Include(r => r.Owner)
            .Include(r => r.Campaigns)
            .Include(r => r.Snapshots)
            .FirstOrDefaultAsync(r => r.Id == repositoryId);

        if (repo == null)
        {
            return ApiResult<RepositoryDto>.Fail("Dépôt introuvable.");
        }
        if (repo.OwnerId != requesterId && !isAdmin)
        {
            return ApiResult<RepositoryDto>.Fail("Vous ne pouvez synchroniser que vos propres dépôts.");
        }

        var meta = await _gitHub.FetchRepositoryMetadataAsync(repo.GitHubOwner, repo.RepoName);
        if (!meta.Found)
        {
            return ApiResult<RepositoryDto>.Fail(meta.Message);
        }

        var now = DateTime.UtcNow;
        repo.GitHubStars = meta.Stars;
        repo.GitHubForks = meta.Forks;
        repo.GitHubWatchers = meta.Watchers;
        repo.GitHubOpenIssues = meta.OpenIssues;
        if (!string.IsNullOrWhiteSpace(meta.PrimaryLanguage)) repo.PrimaryLanguage = meta.PrimaryLanguage;
        if (string.IsNullOrWhiteSpace(repo.Description) && !string.IsNullOrWhiteSpace(meta.Description))
        {
            repo.Description = meta.Description;
        }
        repo.IsVerified = true;
        repo.LastSyncedAt = now;

        _db.RepoMetricSnapshots.Add(new RepoMetricSnapshot
        {
            RepositoryId = repo.Id,
            RecordedAt = now,
            GitHubStars = repo.GitHubStars,
            InternalStars = repo.InternalStars,
            Forks = repo.GitHubForks,
            Watchers = repo.GitHubWatchers
        });

        await _db.SaveChangesAsync();
        return ApiResult<RepositoryDto>.Ok(MapRepositoryDto(repo), "Métriques GitHub synchronisées avec succès.");
    }

    public async Task<ApiResult<bool>> DeleteRepositoryAsync(int requesterId, int repositoryId, bool isAdmin)
    {
        var repo = await _db.Repositories
            .Include(r => r.Campaigns)
            .FirstOrDefaultAsync(r => r.Id == repositoryId);

        if (repo == null)
        {
            return ApiResult<bool>.Fail("Dépôt introuvable.");
        }
        if (repo.OwnerId != requesterId && !isAdmin)
        {
            return ApiResult<bool>.Fail("Action non autorisée.");
        }
        if (repo.Campaigns.Any(c => c.Status == CampaignStatus.Active))
        {
            return ApiResult<bool>.Fail("Veuillez d'abord annuler ou terminer les campagnes actives liées à ce dépôt.");
        }

        var relatedCampaigns = await _db.Campaigns.Where(c => c.RepositoryId == repositoryId).ToListAsync();
        if (relatedCampaigns.Count > 0)
        {
            _db.Campaigns.RemoveRange(relatedCampaigns);
        }

        _db.Repositories.Remove(repo);
        await _db.SaveChangesAsync();
        return ApiResult<bool>.Ok(true, "Dépôt supprimé.");
    }

    // ==================== CAMPAGNES D'ÉCHANGE ====================

    public async Task<List<CampaignDto>> GetCampaignFeedAsync(
        int currentUserId,
        RepoCategory? category = null,
        ExchangeActionType? actionType = null,
        string search = null,
        bool onlyAvailableForMe = false)
    {
        var query = _db.Campaigns
            .Include(c => c.Repository)
            .Include(c => c.Owner)
            .Include(c => c.Actions)
            .Where(c => c.Status == CampaignStatus.Active);

        if (category.HasValue)
        {
            query = query.Where(c => c.Repository.Category == category.Value);
        }
        if (actionType.HasValue)
        {
            query = query.Where(c => c.ActionType == actionType.Value);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(c =>
                c.Title.ToLower().Contains(term) ||
                c.Repository.FullName.ToLower().Contains(term) ||
                c.Repository.Description.ToLower().Contains(term) ||
                c.Repository.PrimaryLanguage.ToLower().Contains(term) ||
                c.Repository.Tags.ToLower().Contains(term));
        }

        var list = await query.ToListAsync();
        var now = DateTime.UtcNow;

        var mapped = list
            .Select(c => MapCampaignDto(c, currentUserId, now))
            .Where(dto => !onlyAvailableForMe || (!dto.IsOwnedByMe && !dto.AlreadyCompletedByMe))
            .OrderByDescending(dto => dto.PriorityScore)
            .ToList();

        return mapped;
    }

    public async Task<List<CampaignDto>> GetMyCampaignsAsync(int ownerId)
    {
        var list = await _db.Campaigns
            .Include(c => c.Repository)
            .Include(c => c.Owner)
            .Include(c => c.Actions)
            .Where(c => c.OwnerId == ownerId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var now = DateTime.UtcNow;
        return list.Select(c => MapCampaignDto(c, ownerId, now)).ToList();
    }

    public async Task<ApiResult<CampaignDto>> CreateCampaignAsync(int ownerId, CreateCampaignRequest req)
    {
        var owner = await _db.Developers.FindAsync(ownerId);
        if (owner == null)
        {
            return ApiResult<CampaignDto>.Fail("Utilisateur introuvable.");
        }

        var validation = ExchangeValidator.ValidateCampaignCreation(req, owner.Credits);
        if (!validation.IsValid)
        {
            return ApiResult<CampaignDto>.Fail(validation.ErrorMessage);
        }

        var repo = await _db.Repositories.FirstOrDefaultAsync(r => r.Id == req.RepositoryId);
        if (repo == null || repo.OwnerId != ownerId)
        {
            return ApiResult<CampaignDto>.Fail("Dépôt introuvable ou ne vous appartenant pas.");
        }

        var quote = CreditEngine.CalculateCampaignQuote(req.ActionType, req.RewardCredits, req.TargetActions, owner.Credits);
        var now = DateTime.UtcNow;

        var campaign = new ExchangeCampaign
        {
            RepositoryId = repo.Id,
            OwnerId = ownerId,
            Title = req.Title.Trim(),
            Instructions = (req.Instructions ?? string.Empty).Trim(),
            ActionType = req.ActionType,
            RewardCredits = req.RewardCredits,
            TargetActions = req.TargetActions,
            CompletedActions = 0,
            BudgetCredits = quote.GrandTotal,
            SpentCredits = 0,
            Status = CampaignStatus.Active,
            CreatedAt = now,
            UpdatedAt = now
        };

        await using var tx = await _db.Database.BeginTransactionAsync();
        _db.Campaigns.Add(campaign);
        await _db.SaveChangesAsync();

        var spendTx = CreditEngine.ApplyCreditChange(
            owner,
            -quote.GrandTotal,
            CreditTransactionType.CampaignSpend,
            $"Budget réservé pour la campagne « {campaign.Title} » ({repo.FullName})",
            $"CMP-{campaign.Id}",
            now);

        _db.CreditTransactions.Add(spendTx);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var reloaded = await _db.Campaigns
            .Include(c => c.Repository)
            .Include(c => c.Owner)
            .Include(c => c.Actions)
            .FirstAsync(c => c.Id == campaign.Id);

        return ApiResult<CampaignDto>.Ok(
            MapCampaignDto(reloaded, ownerId, now),
            $"Campagne lancée ! {quote.GrandTotal} crédits réservés.");
    }

    public async Task<ApiResult<CampaignDto>> UpdateCampaignStatusAsync(int requesterId, int campaignId, CampaignStatus newStatus, bool isAdmin)
    {
        var campaign = await _db.Campaigns
            .Include(c => c.Repository)
            .Include(c => c.Owner)
            .Include(c => c.Actions)
            .FirstOrDefaultAsync(c => c.Id == campaignId);

        if (campaign == null)
        {
            return ApiResult<CampaignDto>.Fail("Campagne introuvable.");
        }
        if (campaign.OwnerId != requesterId && !isAdmin)
        {
            return ApiResult<CampaignDto>.Fail("Action non autorisée.");
        }
        if (!CampaignPlanner.CanTransitionStatus(campaign.Status, newStatus))
        {
            return ApiResult<CampaignDto>.Fail($"Transition impossible de « {CreditRules.GetCampaignStatusLabel(campaign.Status)} » vers « {CreditRules.GetCampaignStatusLabel(newStatus)} ».");
        }

        var now = DateTime.UtcNow;
        int refunded = 0;

        await using var tx = await _db.Database.BeginTransactionAsync();

        if (newStatus == CampaignStatus.Cancelled)
        {
            refunded = CampaignPlanner.CalculateRefundableCredits(campaign);
            if (refunded > 0)
            {
                var refundTx = CreditEngine.ApplyCreditChange(
                    campaign.Owner,
                    refunded,
                    CreditTransactionType.Refund,
                    $"Remboursement du budget restant de « {campaign.Title} »",
                    $"REF-{campaign.Id}",
                    now);
                _db.CreditTransactions.Add(refundTx);
            }
            campaign.CompletedAt = now;
        }
        else if (newStatus == CampaignStatus.Completed)
        {
            campaign.CompletedAt = now;
        }

        campaign.Status = newStatus;
        campaign.UpdatedAt = now;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var msg = refunded > 0
            ? $"Campagne annulée. {refunded} crédit(s) remboursé(s)."
            : $"Statut mis à jour : {CreditRules.GetCampaignStatusLabel(newStatus)}.";

        return ApiResult<CampaignDto>.Ok(MapCampaignDto(campaign, requesterId, now), msg);
    }

    // ==================== EXÉCUTION D'UNE ACTION D'ÉCHANGE ====================

    public async Task<ApiResult<CompleteActionResultDto>> CompleteActionAsync(int actorId, int campaignId, CompleteActionRequest req)
    {
        var actor = await _db.Developers.FindAsync(actorId);
        if (actor == null)
        {
            return ApiResult<CompleteActionResultDto>.Fail("Utilisateur introuvable.");
        }

        var campaign = await _db.Campaigns
            .Include(c => c.Repository)
            .Include(c => c.Owner)
            .FirstOrDefaultAsync(c => c.Id == campaignId);

        if (campaign == null)
        {
            return ApiResult<CompleteActionResultDto>.Fail("Campagne introuvable.");
        }

        var now = DateTime.UtcNow;
        var alreadyCompleted = await _db.Actions.AnyAsync(a => a.CampaignId == campaignId && a.ActorId == actorId);
        var actionsToday = await _db.Actions.CountAsync(a => a.ActorId == actorId && a.CreatedAt >= now.Date);
        var cleanComment = (req?.FeedbackComment ?? string.Empty).Trim();

        var validation = ExchangeValidator.ValidateActionCompletion(campaign, actorId, alreadyCompleted, actionsToday, cleanComment);
        if (!validation.IsValid)
        {
            return ApiResult<CompleteActionResultDto>.Fail(validation.ErrorMessage);
        }

        bool gitHubVerified = false;
        string verificationNote = "Action validée en mode déclaratif communautaire.";

        if (req != null && req.AttemptGitHubVerification && campaign.ActionType == ExchangeActionType.Star)
        {
            var check = await _gitHub.VerifyUserStarredRepoAsync(actor.GitHubUsername, campaign.Repository.GitHubOwner, campaign.Repository.RepoName);
            gitHubVerified = check.IsStarred;
            verificationNote = check.Note;
        }

        int qualityBonus = CreditEngine.CalculateQualityFeedbackBonus(cleanComment);
        int totalEarned = campaign.RewardCredits + qualityBonus;
        int repGain = CreditRules.GetReputationGain(campaign.ActionType) + (qualityBonus > 0 ? 5 : 0);

        await using var tx = await _db.Database.BeginTransactionAsync();

        var action = new ExchangeAction
        {
            CampaignId = campaign.Id,
            RepositoryId = campaign.RepositoryId,
            ActorId = actor.Id,
            ActionType = campaign.ActionType,
            CreditsAwarded = totalEarned,
            FeedbackComment = cleanComment,
            GitHubVerified = gitHubVerified,
            VerificationNote = qualityBonus > 0 ? $"{verificationNote} (+{qualityBonus} bonus qualité)" : verificationNote,
            CreatedAt = now
        };
        _db.Actions.Add(action);

        campaign.CompletedActions += 1;
        campaign.SpentCredits += campaign.RewardCredits;
        campaign.UpdatedAt = now;
        if (campaign.CompletedActions >= campaign.TargetActions)
        {
            campaign.Status = CampaignStatus.Completed;
            campaign.CompletedAt = now;
        }

        // Mise à jour des compteurs internes du dépôt
        switch (campaign.ActionType)
        {
            case ExchangeActionType.Star:
                campaign.Repository.InternalStars += 1;
                break;
            case ExchangeActionType.Watch:
                campaign.Repository.InternalWatches += 1;
                break;
            case ExchangeActionType.Fork:
                campaign.Repository.InternalForks += 1;
                break;
            case ExchangeActionType.Feedback:
                campaign.Repository.InternalFeedbackCount += 1;
                break;
        }
        if (campaign.ActionType != ExchangeActionType.Feedback && !string.IsNullOrWhiteSpace(cleanComment))
        {
            campaign.Repository.InternalFeedbackCount += 1;
        }

        // Snapshot journalier mis à jour
        var todaySnapshot = await _db.RepoMetricSnapshots
            .FirstOrDefaultAsync(s => s.RepositoryId == campaign.RepositoryId && s.RecordedAt >= now.Date);
        if (todaySnapshot == null)
        {
            _db.RepoMetricSnapshots.Add(new RepoMetricSnapshot
            {
                RepositoryId = campaign.RepositoryId,
                RecordedAt = now,
                GitHubStars = campaign.Repository.GitHubStars,
                InternalStars = campaign.Repository.InternalStars,
                Forks = campaign.Repository.GitHubForks + campaign.Repository.InternalForks,
                Watchers = campaign.Repository.GitHubWatchers + campaign.Repository.InternalWatches
            });
        }
        else
        {
            todaySnapshot.InternalStars = campaign.Repository.InternalStars;
            todaySnapshot.Forks = campaign.Repository.GitHubForks + campaign.Repository.InternalForks;
            todaySnapshot.Watchers = campaign.Repository.GitHubWatchers + campaign.Repository.InternalWatches;
        }

        actor.ReputationScore += repGain;
        var rewardTx = CreditEngine.ApplyCreditChange(
            actor,
            totalEarned,
            CreditTransactionType.EarnedAction,
            $"{CreditRules.GetActionLabel(campaign.ActionType)} sur {campaign.Repository.FullName}" +
            (qualityBonus > 0 ? $" (dont +{qualityBonus} bonus qualité)" : string.Empty),
            $"ACT-{campaign.Id}-{actor.Id}",
            now);

        _db.CreditTransactions.Add(rewardTx);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        action.Campaign = campaign;
        action.Repository = campaign.Repository;
        action.Actor = actor;

        var successMsg = qualityBonus > 0
            ? $"Action validée ! +{totalEarned} crédits (dont +{qualityBonus} bonus qualité) et +{repGain} réputation."
            : $"Action validée ! +{totalEarned} crédits et +{repGain} réputation.";

        if (!string.IsNullOrWhiteSpace(validation.WarningMessage))
        {
            successMsg += " " + validation.WarningMessage;
        }

        return ApiResult<CompleteActionResultDto>.Ok(new CompleteActionResultDto
        {
            Action = MapActionDto(action),
            CreditsEarned = totalEarned,
            QualityBonus = qualityBonus,
            NewBalance = actor.Credits,
            NewReputationScore = actor.ReputationScore,
            Message = successMsg
        }, successMsg);
    }

    // ==================== PORTEFEUILLE, CLASSEMENT & ADMIN ====================

    public async Task<List<CreditTransactionDto>> GetWalletTransactionsAsync(int developerId, CreditTransactionType? filterType = null)
    {
        var query = _db.CreditTransactions.Where(t => t.DeveloperId == developerId);
        if (filterType.HasValue)
        {
            query = query.Where(t => t.Type == filterType.Value);
        }

        var items = await query.OrderByDescending(t => t.CreatedAt).Take(100).ToListAsync();
        return items.Select(MapTransactionDto).ToList();
    }

    public async Task<List<LeaderboardEntryDto>> GetLeaderboardAsync()
    {
        var developers = await _db.Developers
            .Include(d => d.Repositories)
            .Include(d => d.ActionsPerformed)
            .Include(d => d.Transactions)
            .OrderByDescending(d => d.ReputationScore)
            .ThenByDescending(d => d.ActionsPerformed.Count)
            .ToListAsync();

        var entries = new List<LeaderboardEntryDto>();
        int rank = 1;
        foreach (var d in developers)
        {
            var feedbacks = d.ActionsPerformed.Count(a => !string.IsNullOrWhiteSpace(a.FeedbackComment));
            var earned = d.Transactions.Where(t => t.Amount > 0).Sum(t => t.Amount);
            entries.Add(new LeaderboardEntryDto
            {
                Rank = rank++,
                DeveloperId = d.Id,
                Username = d.Username,
                DisplayName = d.DisplayName,
                GitHubUsername = d.GitHubUsername,
                ReputationScore = d.ReputationScore,
                RankTitle = ReputationCalculator.GetRankTitle(d.ReputationScore),
                ActionsCompleted = d.ActionsPerformed.Count,
                FeedbacksGiven = feedbacks,
                RepositoriesCount = d.Repositories.Count,
                CreditsEarned = earned,
                Badges = ReputationCalculator.ComputeBadges(
                    d.ReputationScore, d.Repositories.Count, d.ActionsPerformed.Count, feedbacks, d.DailyStreak)
            });
        }

        return entries;
    }

    public async Task<AdminOverviewDto> GetAdminOverviewAsync()
    {
        var devs = await _db.Developers.OrderByDescending(d => d.ReputationScore).ToListAsync();
        var profiles = new List<DeveloperProfileDto>();
        foreach (var d in devs)
        {
            profiles.Add(await BuildProfileDtoAsync(d));
        }

        var repos = await GetRepositoriesAsync();
        var flagged = repos
            .Where(r => r.GrowthAnalysis != null && r.GrowthAnalysis.AnomalyScore >= 30)
            .OrderByDescending(r => r.GrowthAnalysis.AnomalyScore)
            .ToList();

        return new AdminOverviewDto
        {
            TotalDevelopers = devs.Count,
            TotalRepositories = repos.Count,
            TotalCampaigns = await _db.Campaigns.CountAsync(),
            TotalActions = await _db.Actions.CountAsync(),
            TotalCreditsInCirculation = devs.Sum(d => d.Credits),
            Developers = profiles,
            FlaggedRepositories = flagged
        };
    }

    public async Task<ApiResult<DeveloperProfileDto>> AdjustCreditsAsync(int adminId, ManualCreditAdjustmentRequest req)
    {
        if (req == null || req.Amount == 0)
        {
            return ApiResult<DeveloperProfileDto>.Fail("Le montant doit être différent de zéro.");
        }
        if (string.IsNullOrWhiteSpace(req.Reason))
        {
            return ApiResult<DeveloperProfileDto>.Fail("Un motif d'ajustement est requis.");
        }

        var target = await _db.Developers.FindAsync(req.DeveloperId);
        if (target == null)
        {
            return ApiResult<DeveloperProfileDto>.Fail("Développeur introuvable.");
        }
        if (target.Credits + req.Amount < 0)
        {
            return ApiResult<DeveloperProfileDto>.Fail("Impossible de rendre le solde négatif.");
        }

        var now = DateTime.UtcNow;
        var tx = CreditEngine.ApplyCreditChange(
            target,
            req.Amount,
            CreditTransactionType.ManualAdjustment,
            $"Ajustement admin : {req.Reason.Trim()}",
            $"ADM-{adminId}-{now:yyyyMMddHHmm}",
            now);

        _db.CreditTransactions.Add(tx);
        await _db.SaveChangesAsync();

        var profile = await BuildProfileDtoAsync(target);
        return ApiResult<DeveloperProfileDto>.Ok(profile, $"Solde mis à jour ({(req.Amount > 0 ? "+" : "")}{req.Amount} crédits).");
    }

    // ==================== MAPPERS ====================

    private static (string RawToken, UserSession Session) CreateSession(int developerId, DateTime now)
    {
        var rawBytes = RandomNumberGenerator.GetBytes(32);
        var rawToken = Convert.ToBase64String(rawBytes);
        var session = new UserSession
        {
            DeveloperId = developerId,
            TokenHash = PasswordSecurityHelper.ComputeTokenHash(rawToken),
            CreatedAt = now,
            ExpiresAt = now.AddDays(7)
        };
        return (rawToken, session);
    }

    private async Task<DeveloperProfileDto> BuildProfileDtoAsync(Developer d)
    {
        var now = DateTime.UtcNow;
        var reposCount = await _db.Repositories.CountAsync(r => r.OwnerId == d.Id);
        var actionsCount = await _db.Actions.CountAsync(a => a.ActorId == d.Id);
        var feedbacksCount = await _db.Actions.CountAsync(a => a.ActorId == d.Id && a.FeedbackComment != "");
        var earned = await _db.CreditTransactions.Where(t => t.DeveloperId == d.Id && t.Amount > 0).SumAsync(t => t.Amount);
        var spent = await _db.CreditTransactions.Where(t => t.DeveloperId == d.Id && t.Amount < 0).SumAsync(t => -t.Amount);

        var canClaim = CreditEngine.CanClaimDailyBonus(d.LastDailyBonusAt, now);
        var nextStreak = CreditEngine.ComputeNextDailyStreak(d.DailyStreak, d.LastDailyBonusAt, now);
        var nextBonus = CreditEngine.CalculateDailyBonusAmount(nextStreak);

        return new DeveloperProfileDto
        {
            Id = d.Id,
            Username = d.Username,
            DisplayName = d.DisplayName,
            Email = d.Email,
            GitHubUsername = d.GitHubUsername,
            AvatarUrl = d.AvatarUrl,
            Bio = d.Bio,
            Credits = d.Credits,
            ReputationScore = d.ReputationScore,
            DailyStreak = d.DailyStreak,
            RankTitle = ReputationCalculator.GetRankTitle(d.ReputationScore),
            Role = d.Role.ToString(),
            CanClaimDailyBonus = canClaim,
            NextDailyBonusAmount = nextBonus,
            RepositoriesCount = reposCount,
            ActionsCompletedCount = actionsCount,
            FeedbacksGivenCount = feedbacksCount,
            TotalCreditsEarned = earned,
            TotalCreditsSpent = spent,
            Badges = ReputationCalculator.ComputeBadges(d.ReputationScore, reposCount, actionsCount, feedbacksCount, d.DailyStreak),
            CreatedAt = d.CreatedAt,
            LastDailyBonusAt = d.LastDailyBonusAt
        };
    }

    private static RepositoryDto MapRepositoryDto(RepositoryItem r)
    {
        var orderedSnapshots = r.Snapshots
            .OrderBy(s => s.RecordedAt)
            .ToList();

        return new RepositoryDto
        {
            Id = r.Id,
            OwnerId = r.OwnerId,
            OwnerUsername = r.Owner?.Username ?? string.Empty,
            GitHubOwner = r.GitHubOwner,
            RepoName = r.RepoName,
            FullName = r.FullName,
            Url = r.Url,
            Description = r.Description,
            PrimaryLanguage = r.PrimaryLanguage,
            Category = r.Category,
            CategoryLabel = CreditRules.GetCategoryLabel(r.Category),
            Tags = r.Tags,
            GitHubStars = r.GitHubStars,
            GitHubForks = r.GitHubForks,
            GitHubWatchers = r.GitHubWatchers,
            GitHubOpenIssues = r.GitHubOpenIssues,
            InternalStars = r.InternalStars,
            InternalWatches = r.InternalWatches,
            InternalForks = r.InternalForks,
            InternalFeedbackCount = r.InternalFeedbackCount,
            ActiveCampaignsCount = r.Campaigns.Count(c => c.Status == CampaignStatus.Active),
            IsVerified = r.IsVerified,
            CreatedAt = r.CreatedAt,
            LastSyncedAt = r.LastSyncedAt,
            GrowthAnalysis = GrowthAnalyticsService.AnalyzeRepositoryGrowth(r, orderedSnapshots),
            History = orderedSnapshots.Select(s => new MetricPointDto
            {
                RecordedAt = s.RecordedAt,
                GitHubStars = s.GitHubStars,
                InternalStars = s.InternalStars,
                TotalStars = s.GitHubStars + s.InternalStars,
                Forks = s.Forks,
                Watchers = s.Watchers
            }).ToList()
        };
    }

    private static CampaignDto MapCampaignDto(ExchangeCampaign c, int currentUserId, DateTime now)
    {
        return new CampaignDto
        {
            Id = c.Id,
            RepositoryId = c.RepositoryId,
            RepositoryFullName = c.Repository?.FullName ?? string.Empty,
            RepositoryUrl = c.Repository?.Url ?? string.Empty,
            RepositoryDescription = c.Repository?.Description ?? string.Empty,
            PrimaryLanguage = c.Repository?.PrimaryLanguage ?? string.Empty,
            Category = c.Repository?.Category ?? RepoCategory.Other,
            CategoryLabel = CreditRules.GetCategoryLabel(c.Repository?.Category ?? RepoCategory.Other),
            Tags = c.Repository?.Tags ?? string.Empty,
            RepositoryGitHubStars = c.Repository?.GitHubStars ?? 0,
            RepositoryInternalStars = c.Repository?.InternalStars ?? 0,
            OwnerId = c.OwnerId,
            OwnerUsername = c.Owner?.Username ?? string.Empty,
            OwnerDisplayName = c.Owner?.DisplayName ?? string.Empty,
            Title = c.Title,
            Instructions = c.Instructions,
            ActionType = c.ActionType,
            ActionTypeLabel = CreditRules.GetActionLabel(c.ActionType),
            RewardCredits = c.RewardCredits,
            TargetActions = c.TargetActions,
            CompletedActions = c.CompletedActions,
            ProgressPercent = CampaignPlanner.CalculateProgressPercent(c.CompletedActions, c.TargetActions),
            BudgetCredits = c.BudgetCredits,
            SpentCredits = c.SpentCredits,
            RefundableCredits = CampaignPlanner.CalculateRefundableCredits(c),
            Status = c.Status,
            StatusLabel = CreditRules.GetCampaignStatusLabel(c.Status),
            PriorityScore = CampaignPlanner.CalculatePriorityScore(c, c.Owner?.ReputationScore ?? 0, now),
            AlreadyCompletedByMe = c.Actions.Any(a => a.ActorId == currentUserId),
            IsOwnedByMe = c.OwnerId == currentUserId,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        };
    }

    private static ExchangeActionDto MapActionDto(ExchangeAction a) => new()
    {
        Id = a.Id,
        CampaignId = a.CampaignId,
        CampaignTitle = a.Campaign?.Title ?? string.Empty,
        RepositoryId = a.RepositoryId,
        RepositoryFullName = a.Repository?.FullName ?? string.Empty,
        ActorUsername = a.Actor?.Username ?? string.Empty,
        ActionType = a.ActionType,
        ActionTypeLabel = CreditRules.GetActionLabel(a.ActionType),
        CreditsAwarded = a.CreditsAwarded,
        FeedbackComment = a.FeedbackComment,
        GitHubVerified = a.GitHubVerified,
        VerificationNote = a.VerificationNote,
        CreatedAt = a.CreatedAt
    };

    private static CreditTransactionDto MapTransactionDto(CreditTransaction t) => new()
    {
        Id = t.Id,
        Amount = t.Amount,
        BalanceAfter = t.BalanceAfter,
        Type = t.Type,
        TypeLabel = CreditRules.GetTransactionTypeLabel(t.Type),
        Description = t.Description,
        ReferenceId = t.ReferenceId,
        CreatedAt = t.CreatedAt
    };
}

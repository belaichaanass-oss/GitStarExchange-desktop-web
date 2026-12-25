namespace GitStarExchange.Contracts.Entities;

public class Developer
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string GitHubUsername { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int ReputationScore { get; set; }
    public int DailyStreak { get; set; }
    public UserRole Role { get; set; } = UserRole.Member;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
    public DateTime? LastDailyBonusAt { get; set; }

    public ICollection<RepositoryItem> Repositories { get; set; } = new List<RepositoryItem>();
    public ICollection<ExchangeCampaign> Campaigns { get; set; } = new List<ExchangeCampaign>();
    public ICollection<ExchangeAction> ActionsPerformed { get; set; } = new List<ExchangeAction>();
    public ICollection<CreditTransaction> Transactions { get; set; } = new List<CreditTransaction>();
    public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();
}

public class UserSession
{
    public int Id { get; set; }
    public int DeveloperId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }

    public Developer Developer { get; set; }
}

public class RepositoryItem
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string GitHubOwner { get; set; } = string.Empty;
    public string RepoName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PrimaryLanguage { get; set; } = "C#";
    public RepoCategory Category { get; set; } = RepoCategory.Web;
    public string Tags { get; set; } = string.Empty;
    public int GitHubStars { get; set; }
    public int GitHubForks { get; set; }
    public int GitHubWatchers { get; set; }
    public int GitHubOpenIssues { get; set; }
    public int InternalStars { get; set; }
    public int InternalWatches { get; set; }
    public int InternalForks { get; set; }
    public int InternalFeedbackCount { get; set; }
    public bool IsVerified { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSyncedAt { get; set; }

    public Developer Owner { get; set; }
    public ICollection<ExchangeCampaign> Campaigns { get; set; } = new List<ExchangeCampaign>();
    public ICollection<ExchangeAction> Actions { get; set; } = new List<ExchangeAction>();
    public ICollection<RepoMetricSnapshot> Snapshots { get; set; } = new List<RepoMetricSnapshot>();
}

public class ExchangeCampaign
{
    public int Id { get; set; }
    public int RepositoryId { get; set; }
    public int OwnerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public ExchangeActionType ActionType { get; set; } = ExchangeActionType.Star;
    public int RewardCredits { get; set; }
    public int TargetActions { get; set; }
    public int CompletedActions { get; set; }
    public int BudgetCredits { get; set; }
    public int SpentCredits { get; set; }
    public CampaignStatus Status { get; set; } = CampaignStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    public RepositoryItem Repository { get; set; }
    public Developer Owner { get; set; }
    public ICollection<ExchangeAction> Actions { get; set; } = new List<ExchangeAction>();
}

public class ExchangeAction
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public int RepositoryId { get; set; }
    public int ActorId { get; set; }
    public ExchangeActionType ActionType { get; set; }
    public int CreditsAwarded { get; set; }
    public string FeedbackComment { get; set; } = string.Empty;
    public bool GitHubVerified { get; set; }
    public string VerificationNote { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ExchangeCampaign Campaign { get; set; }
    public RepositoryItem Repository { get; set; }
    public Developer Actor { get; set; }
}

public class CreditTransaction
{
    public int Id { get; set; }
    public int DeveloperId { get; set; }
    public int Amount { get; set; }
    public int BalanceAfter { get; set; }
    public CreditTransactionType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Developer Developer { get; set; }
}

public class RepoMetricSnapshot
{
    public int Id { get; set; }
    public int RepositoryId { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public int GitHubStars { get; set; }
    public int InternalStars { get; set; }
    public int Forks { get; set; }
    public int Watchers { get; set; }

    public RepositoryItem Repository { get; set; }
}

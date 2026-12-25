namespace GitStarExchange.Contracts.Dtos;

public class ApiResult<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T Data { get; set; }

    public static ApiResult<T> Ok(T data, string message = "OK") =>
        new() { Success = true, Message = message, Data = data };

    public static ApiResult<T> Fail(string message) =>
        new() { Success = false, Message = message };
}

public class BusinessValidationResult
{
    public bool IsValid { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string WarningMessage { get; set; } = string.Empty;

    public static BusinessValidationResult Valid(string warning = "") =>
        new() { IsValid = true, WarningMessage = warning };

    public static BusinessValidationResult Invalid(string error) =>
        new() { IsValid = false, ErrorMessage = error };
}

public class ParsedGitHubRepo
{
    public bool IsValid { get; set; }
    public string Owner { get; set; } = string.Empty;
    public string RepoName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string NormalizedUrl { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

public class CampaignQuoteDto
{
    public ExchangeActionType ActionType { get; set; }
    public int MinReward { get; set; }
    public int MaxReward { get; set; }
    public int RecommendedReward { get; set; }
    public int RewardCredits { get; set; }
    public int TargetActions { get; set; }
    public int TotalCost { get; set; }
    public int PlatformFee { get; set; }
    public int GrandTotal { get; set; }
    public bool HasSufficientBalance { get; set; }
    public int ProjectedRemainingBalance { get; set; }
    public string Summary { get; set; } = string.Empty;
}

public class RegisterRequest
{
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string GitHubUsername { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
}

public class LoginRequest
{
    public string EmailOrUsername { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DeveloperProfileDto User { get; set; }
}

public class DeveloperProfileDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string GitHubUsername { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int ReputationScore { get; set; }
    public int DailyStreak { get; set; }
    public string RankTitle { get; set; } = string.Empty;
    public string Role { get; set; } = "Member";
    public bool CanClaimDailyBonus { get; set; }
    public int NextDailyBonusAmount { get; set; }
    public int RepositoriesCount { get; set; }
    public int ActionsCompletedCount { get; set; }
    public int FeedbacksGivenCount { get; set; }
    public int TotalCreditsEarned { get; set; }
    public int TotalCreditsSpent { get; set; }
    public List<string> Badges { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? LastDailyBonusAt { get; set; }
}

public class DailyBonusResultDto
{
    public bool Claimed { get; set; }
    public int AmountAwarded { get; set; }
    public int NewBalance { get; set; }
    public int NewStreak { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class CreateRepositoryRequest
{
    public string Url { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PrimaryLanguage { get; set; } = "C#";
    public RepoCategory Category { get; set; } = RepoCategory.Web;
    public string Tags { get; set; } = string.Empty;
    public bool SyncFromGitHub { get; set; } = true;
}

public class RepositoryDto
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string OwnerUsername { get; set; } = string.Empty;
    public string GitHubOwner { get; set; } = string.Empty;
    public string RepoName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PrimaryLanguage { get; set; } = string.Empty;
    public RepoCategory Category { get; set; }
    public string CategoryLabel { get; set; } = string.Empty;
    public string Tags { get; set; } = string.Empty;
    public int GitHubStars { get; set; }
    public int GitHubForks { get; set; }
    public int GitHubWatchers { get; set; }
    public int GitHubOpenIssues { get; set; }
    public int InternalStars { get; set; }
    public int InternalWatches { get; set; }
    public int InternalForks { get; set; }
    public int InternalFeedbackCount { get; set; }
    public int ActiveCampaignsCount { get; set; }
    public bool IsVerified { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public RepoGrowthAnalysisDto GrowthAnalysis { get; set; }
    public List<MetricPointDto> History { get; set; } = new();
}

public class MetricPointDto
{
    public DateTime RecordedAt { get; set; }
    public int GitHubStars { get; set; }
    public int InternalStars { get; set; }
    public int TotalStars { get; set; }
    public int Forks { get; set; }
    public int Watchers { get; set; }
}

public class RepoGrowthAnalysisDto
{
    public int TotalGrowthLastPeriod { get; set; }
    public double DailyVelocity { get; set; }
    public double InternalRatioPercent { get; set; }
    public double SpikeFactor { get; set; }
    public int AnomalyScore { get; set; }
    public AnomalyRiskLevel RiskLevel { get; set; } = AnomalyRiskLevel.Low;
    public string RiskLabel { get; set; } = "Sain";
    public string DiagnosticMessage { get; set; } = string.Empty;
}

public class CreateCampaignRequest
{
    public int RepositoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public ExchangeActionType ActionType { get; set; } = ExchangeActionType.Star;
    public int RewardCredits { get; set; }
    public int TargetActions { get; set; }
}

public class CampaignDto
{
    public int Id { get; set; }
    public int RepositoryId { get; set; }
    public string RepositoryFullName { get; set; } = string.Empty;
    public string RepositoryUrl { get; set; } = string.Empty;
    public string RepositoryDescription { get; set; } = string.Empty;
    public string PrimaryLanguage { get; set; } = string.Empty;
    public RepoCategory Category { get; set; }
    public string CategoryLabel { get; set; } = string.Empty;
    public string Tags { get; set; } = string.Empty;
    public int RepositoryGitHubStars { get; set; }
    public int RepositoryInternalStars { get; set; }
    public int OwnerId { get; set; }
    public string OwnerUsername { get; set; } = string.Empty;
    public string OwnerDisplayName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public ExchangeActionType ActionType { get; set; }
    public string ActionTypeLabel { get; set; } = string.Empty;
    public int RewardCredits { get; set; }
    public int TargetActions { get; set; }
    public int CompletedActions { get; set; }
    public double ProgressPercent { get; set; }
    public int BudgetCredits { get; set; }
    public int SpentCredits { get; set; }
    public int RefundableCredits { get; set; }
    public CampaignStatus Status { get; set; }
    public string StatusLabel { get; set; } = string.Empty;
    public double PriorityScore { get; set; }
    public bool AlreadyCompletedByMe { get; set; }
    public bool IsOwnedByMe { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CompleteActionRequest
{
    public string FeedbackComment { get; set; } = string.Empty;
    public bool AttemptGitHubVerification { get; set; }
}

public class ExchangeActionDto
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public string CampaignTitle { get; set; } = string.Empty;
    public int RepositoryId { get; set; }
    public string RepositoryFullName { get; set; } = string.Empty;
    public string ActorUsername { get; set; } = string.Empty;
    public ExchangeActionType ActionType { get; set; }
    public string ActionTypeLabel { get; set; } = string.Empty;
    public int CreditsAwarded { get; set; }
    public string FeedbackComment { get; set; } = string.Empty;
    public bool GitHubVerified { get; set; }
    public string VerificationNote { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CompleteActionResultDto
{
    public ExchangeActionDto Action { get; set; }
    public int CreditsEarned { get; set; }
    public int QualityBonus { get; set; }
    public int NewBalance { get; set; }
    public int NewReputationScore { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class CreditTransactionDto
{
    public int Id { get; set; }
    public int Amount { get; set; }
    public int BalanceAfter { get; set; }
    public CreditTransactionType Type { get; set; }
    public string TypeLabel { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class LeaderboardEntryDto
{
    public int Rank { get; set; }
    public int DeveloperId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string GitHubUsername { get; set; } = string.Empty;
    public int ReputationScore { get; set; }
    public string RankTitle { get; set; } = string.Empty;
    public int ActionsCompleted { get; set; }
    public int FeedbacksGiven { get; set; }
    public int RepositoriesCount { get; set; }
    public int CreditsEarned { get; set; }
    public List<string> Badges { get; set; } = new();
}

public class DashboardSummaryDto
{
    public DeveloperProfileDto Profile { get; set; }
    public int ActiveCampaignsInPool { get; set; }
    public int MyActiveCampaigns { get; set; }
    public int MyRepositoriesCount { get; set; }
    public int ActionsTodayCount { get; set; }
    public int DailyActionLimit { get; set; }
    public int CommunityDevelopersCount { get; set; }
    public int CommunityTotalExchanges { get; set; }
    public List<CreditTransactionDto> RecentTransactions { get; set; } = new();
    public List<ExchangeActionDto> RecentFeedbacks { get; set; } = new();
    public List<MetricPointDto> PortfolioGrowthChart { get; set; } = new();
    public List<CampaignDto> TopRecommendedCampaigns { get; set; } = new();
}

public class ManualCreditAdjustmentRequest
{
    public int DeveloperId { get; set; }
    public int Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class AdminOverviewDto
{
    public string DatabaseProvider { get; set; } = "SQL Server LocalDB";
    public string EngineLanguage { get; set; } = "VB.NET (.NET 10)";
    public string ApiLanguage { get; set; } = "C# ASP.NET Core (.NET 10)";
    public int TotalDevelopers { get; set; }
    public int TotalRepositories { get; set; }
    public int TotalCampaigns { get; set; }
    public int TotalActions { get; set; }
    public int TotalCreditsInCirculation { get; set; }
    public List<DeveloperProfileDto> Developers { get; set; } = new();
    public List<RepositoryDto> FlaggedRepositories { get; set; } = new();
}

public class GitHubRepoMetadataDto
{
    public bool Found { get; set; }
    public string Description { get; set; } = string.Empty;
    public string PrimaryLanguage { get; set; } = string.Empty;
    public int Stars { get; set; }
    public int Forks { get; set; }
    public int Watchers { get; set; }
    public int OpenIssues { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class GitHubStarCheckDto
{
    public bool CheckedRemotely { get; set; }
    public bool IsStarred { get; set; }
    public string Note { get; set; } = string.Empty;
}

public class CreditRuleSetDto
{
    public int SignupBonus { get; set; }
    public int DailyBonusBase { get; set; }
    public int DailyBonusStreakStep { get; set; }
    public int DailyBonusCap { get; set; }
    public int DailyActionLimit { get; set; }
    public int MinFeedbackLength { get; set; }
    public int QualityFeedbackThreshold { get; set; }
    public int QualityFeedbackBonus { get; set; }
    public List<ActionRuleDto> ActionRules { get; set; } = new();
}

public class ActionRuleDto
{
    public ExchangeActionType ActionType { get; set; }
    public string Label { get; set; } = string.Empty;
    public int MinReward { get; set; }
    public int MaxReward { get; set; }
    public int RecommendedReward { get; set; }
    public int ReputationGain { get; set; }
}

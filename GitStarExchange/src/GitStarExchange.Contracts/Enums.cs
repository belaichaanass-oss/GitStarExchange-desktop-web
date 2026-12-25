namespace GitStarExchange.Contracts;

public enum ExchangeActionType
{
    Star = 1,
    Watch = 2,
    Fork = 3,
    Feedback = 4
}

public enum CampaignStatus
{
    Active = 1,
    Paused = 2,
    Completed = 3,
    Cancelled = 4
}

public enum CreditTransactionType
{
    SignupBonus = 1,
    EarnedAction = 2,
    CampaignSpend = 3,
    DailyBonus = 4,
    Refund = 5,
    ManualAdjustment = 6
}

public enum RepoCategory
{
    Web = 1,
    Desktop = 2,
    AI = 3,
    DevTools = 4,
    Mobile = 5,
    Library = 6,
    Other = 7
}

public enum UserRole
{
    Member = 1,
    Admin = 2
}

public enum AnomalyRiskLevel
{
    Low = 1,
    Moderate = 2,
    High = 3
}

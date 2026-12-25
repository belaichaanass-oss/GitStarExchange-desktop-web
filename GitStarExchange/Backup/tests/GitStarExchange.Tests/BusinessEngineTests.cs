using GitStarExchange.BusinessEngine;
using GitStarExchange.Contracts;
using GitStarExchange.Contracts.Dtos;
using GitStarExchange.Contracts.Entities;
using Xunit;

namespace GitStarExchange.Tests;

public class BusinessEngineTests
{
    [Theory]
    [InlineData("https://github.com/dotnet/aspnetcore", "dotnet", "aspnetcore")]
    [InlineData("https://github.com/anas-dotnet/WinFormsDarkKit.git", "anas-dotnet", "WinFormsDarkKit")]
    [InlineData("github.com/microsoft/TypeScript", "microsoft", "TypeScript")]
    [InlineData("octocat/Hello-World", "octocat", "Hello-World")]
    public void GitHubUrlParser_ValidInputs_ReturnNormalizedRepo(string input, string expectedOwner, string expectedRepo)
    {
        var result = GitHubUrlParser.Parse(input);

        Assert.True(result.IsValid);
        Assert.Equal(expectedOwner, result.Owner);
        Assert.Equal(expectedRepo, result.RepoName);
        Assert.Equal($"https://github.com/{expectedOwner}/{expectedRepo}", result.NormalizedUrl);
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://gitlab.com/user/repo")]
    [InlineData("https://github.com/only-owner")]
    public void GitHubUrlParser_InvalidInputs_FailGracefully(string input)
    {
        var result = GitHubUrlParser.Parse(input);
        Assert.False(result.IsValid);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Fact]
    public void CreditEngine_DailyBonus_IncreasesWithStreakAndCaps()
    {
        Assert.Equal(10, CreditEngine.CalculateDailyBonusAmount(1));
        Assert.Equal(12, CreditEngine.CalculateDailyBonusAmount(2));
        Assert.Equal(CreditRules.DailyBonusMaxCredits, CreditEngine.CalculateDailyBonusAmount(50));

        var yesterday = DateTime.UtcNow.AddDays(-1);
        Assert.True(CreditEngine.CanClaimDailyBonus(yesterday, DateTime.UtcNow));
        Assert.Equal(4, CreditEngine.ComputeNextDailyStreak(3, yesterday, DateTime.UtcNow));
        Assert.False(CreditEngine.CanClaimDailyBonus(DateTime.UtcNow, DateTime.UtcNow));
    }

    [Fact]
    public void CreditEngine_CampaignQuote_AndApplyCreditChange_WorkCorrectly()
    {
        var quote = CreditEngine.CalculateCampaignQuote(ExchangeActionType.Feedback, 15, 4, 100);
        Assert.Equal(60, quote.GrandTotal);
        Assert.True(quote.HasSufficientBalance);
        Assert.Equal(40, quote.ProjectedRemainingBalance);

        var dev = new Developer { Id = 1, Credits = 100 };
        var tx = CreditEngine.ApplyCreditChange(dev, -60, CreditTransactionType.CampaignSpend, "Test", "REF-1", DateTime.UtcNow);
        Assert.Equal(40, dev.Credits);
        Assert.Equal(40, tx.BalanceAfter);
        Assert.Throws<InvalidOperationException>(() =>
            CreditEngine.ApplyCreditChange(dev, -50, CreditTransactionType.CampaignSpend, "Too much", "REF-2", DateTime.UtcNow));
    }

    [Fact]
    public void ExchangeValidator_PreventsSelfActionDuplicateAndShortFeedback()
    {
        var campaign = new ExchangeCampaign
        {
            Id = 10,
            OwnerId = 1,
            ActionType = ExchangeActionType.Feedback,
            RewardCredits = 15,
            TargetActions = 5,
            CompletedActions = 1,
            Status = CampaignStatus.Active
        };

        // Auto-action interdite
        var selfResult = ExchangeValidator.ValidateActionCompletion(campaign, 1, false, 0, "Super projet très bien architecturé.");
        Assert.False(selfResult.IsValid);

        // Doublon interdit
        var dupResult = ExchangeValidator.ValidateActionCompletion(campaign, 2, true, 0, "Super projet très bien architecturé.");
        Assert.False(dupResult.IsValid);

        // Feedback trop court interdit
        var shortResult = ExchangeValidator.ValidateActionCompletion(campaign, 2, false, 0, "Cool");
        Assert.False(shortResult.IsValid);

        // Limite quotidienne atteinte
        var limitResult = ExchangeValidator.ValidateActionCompletion(campaign, 2, false, CreditRules.DailyActionLimit, "Super projet très bien architecturé.");
        Assert.False(limitResult.IsValid);

        // Cas valide + bonus qualité
        var comment = "Excellente architecture C# et VB.NET, le README mérite un schéma de flux des crédits.";
        var okResult = ExchangeValidator.ValidateActionCompletion(campaign, 2, false, 2, comment);
        Assert.True(okResult.IsValid);
        Assert.Equal(CreditRules.QualityFeedbackBonusCredits, CreditEngine.CalculateQualityFeedbackBonus(comment));
    }

    [Fact]
    public void CampaignPlanner_ProgressRefundAndTransitions_AreConsistent()
    {
        var campaign = new ExchangeCampaign
        {
            ActionType = ExchangeActionType.Star,
            RewardCredits = 5,
            TargetActions = 10,
            CompletedActions = 4,
            BudgetCredits = 50,
            SpentCredits = 20,
            Status = CampaignStatus.Active,
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };

        Assert.Equal(40.0, CampaignPlanner.CalculateProgressPercent(4, 10));
        Assert.Equal(30, CampaignPlanner.CalculateRefundableCredits(campaign));
        Assert.True(CampaignPlanner.CanTransitionStatus(CampaignStatus.Active, CampaignStatus.Paused));
        Assert.True(CampaignPlanner.CanTransitionStatus(CampaignStatus.Paused, CampaignStatus.Cancelled));
        Assert.False(CampaignPlanner.CanTransitionStatus(CampaignStatus.Completed, CampaignStatus.Active));
        Assert.True(CampaignPlanner.CalculatePriorityScore(campaign, 150, DateTime.UtcNow) > 0);
    }

    [Fact]
    public void GrowthAnalyticsService_DetectsSuspiciousSpike()
    {
        var now = DateTime.UtcNow.Date;
        var repo = new RepositoryItem
        {
            GitHubStars = 2,
            InternalStars = 14,
            InternalFeedbackCount = 0
        };
        var snapshots = new List<RepoMetricSnapshot>
        {
            new() { RecordedAt = now.AddDays(-4), GitHubStars = 2, InternalStars = 0 },
            new() { RecordedAt = now.AddDays(-3), GitHubStars = 2, InternalStars = 0 },
            new() { RecordedAt = now.AddDays(-2), GitHubStars = 2, InternalStars = 1 },
            new() { RecordedAt = now.AddDays(-1), GitHubStars = 2, InternalStars = 14 }
        };

        var analysis = GrowthAnalyticsService.AnalyzeRepositoryGrowth(repo, snapshots);
        Assert.Equal(AnomalyRiskLevel.High, analysis.RiskLevel);
        Assert.True(analysis.AnomalyScore >= 60);
    }

    [Fact]
    public void PasswordSecurityHelper_HashesAndVerifiesCorrectly()
    {
        var hash = PasswordSecurityHelper.HashPassword("MonMotDePasse#2026");
        Assert.True(PasswordSecurityHelper.VerifyPassword("MonMotDePasse#2026", hash));
        Assert.False(PasswordSecurityHelper.VerifyPassword("MauvaisMotDePasse", hash));
    }

    [Fact]
    public void ReputationCalculator_ComputesRankAndBadges()
    {
        Assert.Equal("Maintainer Émérite", ReputationCalculator.GetRankTitle(200));
        var badges = ReputationCalculator.ComputeBadges(200, 3, 10, 4, 5);
        Assert.Contains("Architecte Multi-Projets", badges);
        Assert.Contains("Reviewer Constructif", badges);
        Assert.Contains("Top Maintainer", badges);
    }
}

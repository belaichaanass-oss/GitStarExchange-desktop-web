-- Script SQL Server / LocalDB de référence pour GitStarExchange
-- Remarque : l'application crée automatiquement ce schéma via EF Core (EnsureCreated) au premier lancement.

IF DB_ID(N'GitStarExchangeDb') IS NULL
BEGIN
    CREATE DATABASE [GitStarExchangeDb];
END
GO

USE [GitStarExchangeDb];
GO

IF OBJECT_ID(N'dbo.Developers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Developers (
        Id               INT IDENTITY(1,1) PRIMARY KEY,
        Username         NVARCHAR(60)  NOT NULL UNIQUE,
        DisplayName      NVARCHAR(100) NOT NULL,
        Email            NVARCHAR(160) NOT NULL UNIQUE,
        PasswordHash     NVARCHAR(256) NOT NULL,
        GitHubUsername   NVARCHAR(80)  NULL,
        AvatarUrl        NVARCHAR(300) NULL,
        Bio              NVARCHAR(400) NULL,
        Credits          INT           NOT NULL DEFAULT 0,
        ReputationScore  INT           NOT NULL DEFAULT 0,
        DailyStreak      INT           NOT NULL DEFAULT 0,
        Role             INT           NOT NULL DEFAULT 1,
        CreatedAt        DATETIME2     NOT NULL,
        LastLoginAt      DATETIME2     NULL,
        LastDailyBonusAt DATETIME2     NULL
    );
END
GO

IF OBJECT_ID(N'dbo.UserSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserSessions (
        Id          INT IDENTITY(1,1) PRIMARY KEY,
        DeveloperId INT           NOT NULL,
        TokenHash   NVARCHAR(128) NOT NULL UNIQUE,
        CreatedAt   DATETIME2     NOT NULL,
        ExpiresAt   DATETIME2     NOT NULL,
        CONSTRAINT FK_UserSessions_Developers FOREIGN KEY (DeveloperId)
            REFERENCES dbo.Developers(Id) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID(N'dbo.Repositories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Repositories (
        Id                    INT IDENTITY(1,1) PRIMARY KEY,
        OwnerId               INT           NOT NULL,
        GitHubOwner           NVARCHAR(100) NOT NULL,
        RepoName              NVARCHAR(120) NOT NULL,
        FullName              NVARCHAR(230) NOT NULL UNIQUE,
        Url                   NVARCHAR(300) NOT NULL,
        Description           NVARCHAR(500) NULL,
        PrimaryLanguage       NVARCHAR(60)  NULL,
        Category              INT           NOT NULL,
        Tags                  NVARCHAR(250) NULL,
        GitHubStars           INT           NOT NULL DEFAULT 0,
        GitHubForks           INT           NOT NULL DEFAULT 0,
        GitHubWatchers        INT           NOT NULL DEFAULT 0,
        GitHubOpenIssues      INT           NOT NULL DEFAULT 0,
        InternalStars         INT           NOT NULL DEFAULT 0,
        InternalWatches       INT           NOT NULL DEFAULT 0,
        InternalForks         INT           NOT NULL DEFAULT 0,
        InternalFeedbackCount INT           NOT NULL DEFAULT 0,
        IsVerified            BIT           NOT NULL DEFAULT 0,
        CreatedAt             DATETIME2     NOT NULL,
        LastSyncedAt          DATETIME2     NULL,
        CONSTRAINT FK_Repositories_Developers FOREIGN KEY (OwnerId)
            REFERENCES dbo.Developers(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.Campaigns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Campaigns (
        Id               INT IDENTITY(1,1) PRIMARY KEY,
        RepositoryId     INT           NOT NULL,
        OwnerId          INT           NOT NULL,
        Title            NVARCHAR(140) NOT NULL,
        Instructions     NVARCHAR(600) NULL,
        ActionType       INT           NOT NULL,
        RewardCredits    INT           NOT NULL,
        TargetActions    INT           NOT NULL,
        CompletedActions INT           NOT NULL DEFAULT 0,
        BudgetCredits    INT           NOT NULL,
        SpentCredits     INT           NOT NULL DEFAULT 0,
        Status           INT           NOT NULL DEFAULT 1,
        CreatedAt        DATETIME2     NOT NULL,
        UpdatedAt        DATETIME2     NOT NULL,
        CompletedAt      DATETIME2     NULL,
        CONSTRAINT FK_Campaigns_Repositories FOREIGN KEY (RepositoryId) REFERENCES dbo.Repositories(Id),
        CONSTRAINT FK_Campaigns_Developers   FOREIGN KEY (OwnerId)      REFERENCES dbo.Developers(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.ExchangeActions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ExchangeActions (
        Id               INT IDENTITY(1,1) PRIMARY KEY,
        CampaignId       INT            NOT NULL,
        RepositoryId     INT            NOT NULL,
        ActorId          INT            NOT NULL,
        ActionType       INT            NOT NULL,
        CreditsAwarded   INT            NOT NULL,
        FeedbackComment  NVARCHAR(1000) NULL,
        GitHubVerified   BIT            NOT NULL DEFAULT 0,
        VerificationNote NVARCHAR(300)  NULL,
        CreatedAt        DATETIME2      NOT NULL,
        CONSTRAINT UQ_ExchangeActions_CampaignActor UNIQUE (CampaignId, ActorId),
        CONSTRAINT FK_ExchangeActions_Campaigns    FOREIGN KEY (CampaignId)   REFERENCES dbo.Campaigns(Id) ON DELETE CASCADE,
        CONSTRAINT FK_ExchangeActions_Repositories FOREIGN KEY (RepositoryId) REFERENCES dbo.Repositories(Id),
        CONSTRAINT FK_ExchangeActions_Developers   FOREIGN KEY (ActorId)      REFERENCES dbo.Developers(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.CreditTransactions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CreditTransactions (
        Id           INT IDENTITY(1,1) PRIMARY KEY,
        DeveloperId  INT           NOT NULL,
        Amount       INT           NOT NULL,
        BalanceAfter INT           NOT NULL,
        Type         INT           NOT NULL,
        Description  NVARCHAR(300) NOT NULL,
        ReferenceId  NVARCHAR(80)  NULL,
        CreatedAt    DATETIME2     NOT NULL,
        CONSTRAINT FK_CreditTransactions_Developers FOREIGN KEY (DeveloperId)
            REFERENCES dbo.Developers(Id) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID(N'dbo.RepoMetricSnapshots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RepoMetricSnapshots (
        Id            INT IDENTITY(1,1) PRIMARY KEY,
        RepositoryId  INT       NOT NULL,
        RecordedAt    DATETIME2 NOT NULL,
        GitHubStars   INT       NOT NULL,
        InternalStars INT       NOT NULL,
        Forks         INT       NOT NULL,
        Watchers      INT       NOT NULL,
        CONSTRAINT FK_RepoMetricSnapshots_Repositories FOREIGN KEY (RepositoryId)
            REFERENCES dbo.Repositories(Id) ON DELETE CASCADE
    );
END
GO

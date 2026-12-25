Imports System
Imports System.Collections.Generic
Imports GitStarExchange.Contracts
Imports GitStarExchange.Contracts.Dtos

''' <summary>
''' Barème officiel et constantes métier de la plateforme GitStarExchange (moteur VB.NET).
''' </summary>
Public NotInheritable Class CreditRules
    Private Sub New()
    End Sub

    Public Const SignupBonusCredits As Integer = 50
    Public Const DailyBonusBaseCredits As Integer = 10
    Public Const DailyBonusStreakStep As Integer = 2
    Public Const DailyBonusMaxCredits As Integer = 24
    Public Const DailyActionLimit As Integer = 20
    Public Const MinCampaignTargetActions As Integer = 1
    Public Const MaxCampaignTargetActions As Integer = 200
    Public Const MinFeedbackLength As Integer = 15
    Public Const QualityFeedbackThreshold As Integer = 60
    Public Const QualityFeedbackBonusCredits As Integer = 3
    Public Const PlatformFeePercent As Integer = 0

    Public Shared Function GetMinReward(actionType As ExchangeActionType) As Integer
        Select Case actionType
            Case ExchangeActionType.Star
                Return 3
            Case ExchangeActionType.Watch
                Return 4
            Case ExchangeActionType.Fork
                Return 6
            Case ExchangeActionType.Feedback
                Return 8
            Case Else
                Return 3
        End Select
    End Function

    Public Shared Function GetMaxReward(actionType As ExchangeActionType) As Integer
        Select Case actionType
            Case ExchangeActionType.Star
                Return 15
            Case ExchangeActionType.Watch
                Return 18
            Case ExchangeActionType.Fork
                Return 25
            Case ExchangeActionType.Feedback
                Return 40
            Case Else
                Return 15
        End Select
    End Function

    Public Shared Function GetRecommendedReward(actionType As ExchangeActionType) As Integer
        Select Case actionType
            Case ExchangeActionType.Star
                Return 5
            Case ExchangeActionType.Watch
                Return 6
            Case ExchangeActionType.Fork
                Return 10
            Case ExchangeActionType.Feedback
                Return 15
            Case Else
                Return 5
        End Select
    End Function

    Public Shared Function GetReputationGain(actionType As ExchangeActionType) As Integer
        Select Case actionType
            Case ExchangeActionType.Star
                Return 5
            Case ExchangeActionType.Watch
                Return 6
            Case ExchangeActionType.Fork
                Return 10
            Case ExchangeActionType.Feedback
                Return 18
            Case Else
                Return 5
        End Select
    End Function

    Public Shared Function GetActionLabel(actionType As ExchangeActionType) As String
        Select Case actionType
            Case ExchangeActionType.Star
                Return "Star GitHub"
            Case ExchangeActionType.Watch
                Return "Watch / Suivi"
            Case ExchangeActionType.Fork
                Return "Fork"
            Case ExchangeActionType.Feedback
                Return "Feedback & Review"
            Case Else
                Return "Action"
        End Select
    End Function

    Public Shared Function GetCategoryLabel(category As RepoCategory) As String
        Select Case category
            Case RepoCategory.Web
                Return "Web & API"
            Case RepoCategory.Desktop
                Return "Desktop (.NET)"
            Case RepoCategory.AI
                Return "IA & Data"
            Case RepoCategory.DevTools
                Return "Outils Dev & CLI"
            Case RepoCategory.Mobile
                Return "Mobile"
            Case RepoCategory.Library
                Return "Bibliothèque"
            Case Else
                Return "Autre"
        End Select
    End Function

    Public Shared Function GetCampaignStatusLabel(status As CampaignStatus) As String
        Select Case status
            Case CampaignStatus.Active
                Return "Active"
            Case CampaignStatus.Paused
                Return "En pause"
            Case CampaignStatus.Completed
                Return "Terminée"
            Case CampaignStatus.Cancelled
                Return "Annulée"
            Case Else
                Return "Inconnu"
        End Select
    End Function

    Public Shared Function GetTransactionTypeLabel(txType As CreditTransactionType) As String
        Select Case txType
            Case CreditTransactionType.SignupBonus
                Return "Bonus d'inscription"
            Case CreditTransactionType.EarnedAction
                Return "Action d'échange"
            Case CreditTransactionType.CampaignSpend
                Return "Budget campagne"
            Case CreditTransactionType.DailyBonus
                Return "Bonus quotidien"
            Case CreditTransactionType.Refund
                Return "Remboursement"
            Case CreditTransactionType.ManualAdjustment
                Return "Ajustement admin"
            Case Else
                Return "Mouvement"
        End Select
    End Function

    Public Shared Function ExportRuleSet() As CreditRuleSetDto
        Dim rules As New List(Of ActionRuleDto) From {
            New ActionRuleDto With {
                .ActionType = ExchangeActionType.Star,
                .Label = GetActionLabel(ExchangeActionType.Star),
                .MinReward = GetMinReward(ExchangeActionType.Star),
                .MaxReward = GetMaxReward(ExchangeActionType.Star),
                .RecommendedReward = GetRecommendedReward(ExchangeActionType.Star),
                .ReputationGain = GetReputationGain(ExchangeActionType.Star)
            },
            New ActionRuleDto With {
                .ActionType = ExchangeActionType.Watch,
                .Label = GetActionLabel(ExchangeActionType.Watch),
                .MinReward = GetMinReward(ExchangeActionType.Watch),
                .MaxReward = GetMaxReward(ExchangeActionType.Watch),
                .RecommendedReward = GetRecommendedReward(ExchangeActionType.Watch),
                .ReputationGain = GetReputationGain(ExchangeActionType.Watch)
            },
            New ActionRuleDto With {
                .ActionType = ExchangeActionType.Fork,
                .Label = GetActionLabel(ExchangeActionType.Fork),
                .MinReward = GetMinReward(ExchangeActionType.Fork),
                .MaxReward = GetMaxReward(ExchangeActionType.Fork),
                .RecommendedReward = GetRecommendedReward(ExchangeActionType.Fork),
                .ReputationGain = GetReputationGain(ExchangeActionType.Fork)
            },
            New ActionRuleDto With {
                .ActionType = ExchangeActionType.Feedback,
                .Label = GetActionLabel(ExchangeActionType.Feedback),
                .MinReward = GetMinReward(ExchangeActionType.Feedback),
                .MaxReward = GetMaxReward(ExchangeActionType.Feedback),
                .RecommendedReward = GetRecommendedReward(ExchangeActionType.Feedback),
                .ReputationGain = GetReputationGain(ExchangeActionType.Feedback)
            }
        }

        Return New CreditRuleSetDto With {
            .SignupBonus = SignupBonusCredits,
            .DailyBonusBase = DailyBonusBaseCredits,
            .DailyBonusStreakStep = DailyBonusStreakStep,
            .DailyBonusCap = DailyBonusMaxCredits,
            .DailyActionLimit = DailyActionLimit,
            .MinFeedbackLength = MinFeedbackLength,
            .QualityFeedbackThreshold = QualityFeedbackThreshold,
            .QualityFeedbackBonus = QualityFeedbackBonusCredits,
            .ActionRules = rules
        }
    End Function
End Class

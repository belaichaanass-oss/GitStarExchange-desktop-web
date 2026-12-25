Imports System
Imports GitStarExchange.Contracts
Imports GitStarExchange.Contracts.Dtos
Imports GitStarExchange.Contracts.Entities

''' <summary>
''' Moteur de calcul des crédits, devis de campagne, bonus quotidien et grand livre (VB.NET).
''' </summary>
Public NotInheritable Class CreditEngine
    Private Sub New()
    End Sub

    Public Shared Function CanClaimDailyBonus(lastBonusUtc As DateTime?, nowUtc As DateTime) As Boolean
        If Not lastBonusUtc.HasValue Then
            Return True
        End If
        Return lastBonusUtc.Value.Date < nowUtc.Date
    End Function

    Public Shared Function ComputeNextDailyStreak(currentStreak As Integer, lastBonusUtc As DateTime?, nowUtc As DateTime) As Integer
        If Not lastBonusUtc.HasValue Then
            Return 1
        End If

        Dim daysDiff As Integer = CInt((nowUtc.Date - lastBonusUtc.Value.Date).TotalDays)
        If daysDiff = 1 Then
            Return Math.Max(1, currentStreak + 1)
        End If
        If daysDiff <= 0 Then
            Return Math.Max(1, currentStreak)
        End If
        Return 1
    End Function

    Public Shared Function CalculateDailyBonusAmount(streak As Integer) As Integer
        Dim normalizedStreak As Integer = Math.Max(1, streak)
        Dim rawAmount As Integer = CreditRules.DailyBonusBaseCredits + ((normalizedStreak - 1) * CreditRules.DailyBonusStreakStep)
        Return Math.Min(CreditRules.DailyBonusMaxCredits, rawAmount)
    End Function

    Public Shared Function CalculateQualityFeedbackBonus(feedbackComment As String) As Integer
        If String.IsNullOrWhiteSpace(feedbackComment) Then
            Return 0
        End If

        Dim trimmed As String = feedbackComment.Trim()
        If trimmed.Length >= CreditRules.QualityFeedbackThreshold Then
            Return CreditRules.QualityFeedbackBonusCredits
        End If
        Return 0
    End Function

    Public Shared Function CalculateCampaignQuote(actionType As ExchangeActionType,
                                                  rewardCredits As Integer,
                                                  targetActions As Integer,
                                                  currentUserCredits As Integer) As CampaignQuoteDto
        Dim minReward As Integer = CreditRules.GetMinReward(actionType)
        Dim maxReward As Integer = CreditRules.GetMaxReward(actionType)
        Dim recommended As Integer = CreditRules.GetRecommendedReward(actionType)

        Dim safeReward As Integer = Math.Max(0, rewardCredits)
        Dim safeTarget As Integer = Math.Max(0, targetActions)
        Dim totalCost As Integer = safeReward * safeTarget
        Dim fee As Integer = CInt(Math.Floor((totalCost * CreditRules.PlatformFeePercent) / 100.0R))
        Dim grandTotal As Integer = totalCost + fee
        Dim remaining As Integer = currentUserCredits - grandTotal
        Dim sufficient As Boolean = (remaining >= 0) AndAlso (grandTotal > 0)

        Dim summaryText As String = String.Format(
            "{0} × {1} crédit(s) = {2} crédit(s) ({3})",
            safeTarget,
            safeReward,
            grandTotal,
            If(sufficient, "solde suffisant", "solde insuffisant"))

        Return New CampaignQuoteDto With {
            .ActionType = actionType,
            .MinReward = minReward,
            .MaxReward = maxReward,
            .RecommendedReward = recommended,
            .RewardCredits = safeReward,
            .TargetActions = safeTarget,
            .TotalCost = totalCost,
            .PlatformFee = fee,
            .GrandTotal = grandTotal,
            .HasSufficientBalance = sufficient,
            .ProjectedRemainingBalance = remaining,
            .Summary = summaryText
        }
    End Function

    Public Shared Function ApplyCreditChange(developer As Developer,
                                             delta As Integer,
                                             txType As CreditTransactionType,
                                             description As String,
                                             referenceId As String,
                                             timestampUtc As DateTime) As CreditTransaction
        If developer Is Nothing Then
            Throw New ArgumentNullException(NameOf(developer))
        End If

        Dim newBalance As Integer = developer.Credits + delta
        If newBalance < 0 Then
            Throw New InvalidOperationException("Solde de crédits insuffisant pour effectuer cette opération.")
        End If

        developer.Credits = newBalance

        Return New CreditTransaction With {
            .DeveloperId = developer.Id,
            .Amount = delta,
            .BalanceAfter = newBalance,
            .Type = txType,
            .Description = If(description, String.Empty),
            .ReferenceId = If(referenceId, String.Empty),
            .CreatedAt = timestampUtc
        }
    End Function
End Class

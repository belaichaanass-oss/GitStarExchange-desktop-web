Imports System
Imports GitStarExchange.Contracts
Imports GitStarExchange.Contracts.Entities

''' <summary>
''' Planification, priorisation et cycle de vie des campagnes d'échange (VB.NET).
''' </summary>
Public NotInheritable Class CampaignPlanner
    Private Sub New()
    End Sub

    Public Shared Function CalculateProgressPercent(completedActions As Integer, targetActions As Integer) As Double
        If targetActions <= 0 Then
            Return 0.0R
        End If
        Dim pct As Double = (CDbl(completedActions) / CDbl(targetActions)) * 100.0R
        Return Math.Round(Math.Min(100.0R, Math.Max(0.0R, pct)), 1)
    End Function

    Public Shared Function CalculateRefundableCredits(campaign As ExchangeCampaign) As Integer
        If campaign Is Nothing Then
            Return 0
        End If
        If campaign.Status = CampaignStatus.Completed OrElse campaign.Status = CampaignStatus.Cancelled Then
            Return 0
        End If
        Return Math.Max(0, campaign.BudgetCredits - campaign.SpentCredits)
    End Function

    ''' <summary>
    ''' Calcule le score de priorité pour le fil de découverte :
    ''' favorise les campagnes généreuses, les reviews constructives, et les projets récents proches d'être complétés.
    ''' </summary>
    Public Shared Function CalculatePriorityScore(campaign As ExchangeCampaign, ownerReputation As Integer, nowUtc As DateTime) As Double
        If campaign Is Nothing OrElse campaign.Status <> CampaignStatus.Active Then
            Return 0.0R
        End If

        Dim rewardWeight As Double = campaign.RewardCredits * 4.0R
        Dim actionBonus As Double = If(campaign.ActionType = ExchangeActionType.Feedback, 15.0R,
                                    If(campaign.ActionType = ExchangeActionType.Fork, 8.0R, 3.0R))

        Dim ageDays As Double = Math.Max(0.0R, (nowUtc - campaign.CreatedAt).TotalDays)
        Dim freshnessBonus As Double = Math.Max(0.0R, 20.0R - (ageDays * 1.5R))

        Dim remaining As Integer = Math.Max(0, campaign.TargetActions - campaign.CompletedActions)
        Dim momentumBonus As Double = If(remaining > 0 AndAlso remaining <= 3, 10.0R, 0.0R)

        Dim reputationBonus As Double = Math.Min(15.0R, ownerReputation / 25.0R)

        Return Math.Round(rewardWeight + actionBonus + freshnessBonus + momentumBonus + reputationBonus, 2)
    End Function

    Public Shared Function CanTransitionStatus(currentStatus As CampaignStatus, targetStatus As CampaignStatus) As Boolean
        If currentStatus = targetStatus Then
            Return False
        End If

        Select Case currentStatus
            Case CampaignStatus.Active
                Return targetStatus = CampaignStatus.Paused OrElse
                       targetStatus = CampaignStatus.Completed OrElse
                       targetStatus = CampaignStatus.Cancelled
            Case CampaignStatus.Paused
                Return targetStatus = CampaignStatus.Active OrElse
                       targetStatus = CampaignStatus.Cancelled
            Case Else
                Return False
        End Select
    End Function
End Class

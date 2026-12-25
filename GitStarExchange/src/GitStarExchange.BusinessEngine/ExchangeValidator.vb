Imports System
Imports GitStarExchange.Contracts
Imports GitStarExchange.Contracts.Dtos
Imports GitStarExchange.Contracts.Entities

''' <summary>
''' Règles de validation métier et protections anti-abus (VB.NET).
''' </summary>
Public NotInheritable Class ExchangeValidator
    Private Sub New()
    End Sub

    Public Shared Function ValidateRegistration(req As RegisterRequest) As BusinessValidationResult
        If req Is Nothing Then
            Return BusinessValidationResult.Invalid("Requête d'inscription invalide.")
        End If
        If String.IsNullOrWhiteSpace(req.Username) OrElse req.Username.Trim().Length < 3 Then
            Return BusinessValidationResult.Invalid("Le nom d'utilisateur doit contenir au moins 3 caractères.")
        End If
        If String.IsNullOrWhiteSpace(req.Email) OrElse Not req.Email.Contains("@") OrElse Not req.Email.Contains(".") Then
            Return BusinessValidationResult.Invalid("Veuillez saisir une adresse e-mail valide.")
        End If
        If String.IsNullOrWhiteSpace(req.Password) OrElse req.Password.Length < 6 Then
            Return BusinessValidationResult.Invalid("Le mot de passe doit contenir au moins 6 caractères.")
        End If
        If req.Username.Trim().Contains(" ") Then
            Return BusinessValidationResult.Invalid("Le nom d'utilisateur ne doit pas contenir d'espaces.")
        End If
        Return BusinessValidationResult.Valid()
    End Function

    Public Shared Function ValidateRepositorySubmission(req As CreateRepositoryRequest) As BusinessValidationResult
        If req Is Nothing Then
            Return BusinessValidationResult.Invalid("Données du dépôt manquantes.")
        End If

        Dim parsed As ParsedGitHubRepo = GitHubUrlParser.Parse(req.Url)
        If Not parsed.IsValid Then
            Return BusinessValidationResult.Invalid(parsed.ErrorMessage)
        End If

        If req.Description IsNot Nothing AndAlso req.Description.Length > 500 Then
            Return BusinessValidationResult.Invalid("La description ne doit pas dépasser 500 caractères.")
        End If

        Return BusinessValidationResult.Valid()
    End Function

    Public Shared Function ValidateCampaignCreation(req As CreateCampaignRequest, ownerCredits As Integer) As BusinessValidationResult
        If req Is Nothing Then
            Return BusinessValidationResult.Invalid("Données de campagne manquantes.")
        End If
        If req.RepositoryId <= 0 Then
            Return BusinessValidationResult.Invalid("Veuillez sélectionner un dépôt GitHub.")
        End If
        If String.IsNullOrWhiteSpace(req.Title) OrElse req.Title.Trim().Length < 5 Then
            Return BusinessValidationResult.Invalid("Le titre de la campagne doit contenir au moins 5 caractères.")
        End If
        If req.TargetActions < CreditRules.MinCampaignTargetActions OrElse req.TargetActions > CreditRules.MaxCampaignTargetActions Then
            Return BusinessValidationResult.Invalid(
                String.Format("L'objectif doit être compris entre {0} et {1} actions.",
                              CreditRules.MinCampaignTargetActions,
                              CreditRules.MaxCampaignTargetActions))
        End If

        Dim minReward As Integer = CreditRules.GetMinReward(req.ActionType)
        Dim maxReward As Integer = CreditRules.GetMaxReward(req.ActionType)
        If req.RewardCredits < minReward OrElse req.RewardCredits > maxReward Then
            Return BusinessValidationResult.Invalid(
                String.Format("Pour l'action « {0} », la récompense doit être comprise entre {1} et {2} crédits.",
                              CreditRules.GetActionLabel(req.ActionType),
                              minReward,
                              maxReward))
        End If

        Dim quote As CampaignQuoteDto = CreditEngine.CalculateCampaignQuote(req.ActionType, req.RewardCredits, req.TargetActions, ownerCredits)
        If Not quote.HasSufficientBalance Then
            Return BusinessValidationResult.Invalid(
                String.Format("Solde insuffisant : cette campagne coûte {0} crédit(s), mais votre solde est de {1} crédit(s).",
                              quote.GrandTotal,
                              ownerCredits))
        End If

        Return BusinessValidationResult.Valid()
    End Function

    Public Shared Function ValidateActionCompletion(campaign As ExchangeCampaign,
                                                    actorId As Integer,
                                                    alreadyCompleted As Boolean,
                                                    actionsDoneToday As Integer,
                                                    feedbackComment As String) As BusinessValidationResult
        If campaign Is Nothing Then
            Return BusinessValidationResult.Invalid("Campagne introuvable.")
        End If
        If campaign.Status <> CampaignStatus.Active Then
            Return BusinessValidationResult.Invalid("Cette campagne n'est plus active.")
        End If
        If campaign.CompletedActions >= campaign.TargetActions Then
            Return BusinessValidationResult.Invalid("Cette campagne a déjà atteint son objectif.")
        End If
        If campaign.OwnerId = actorId Then
            Return BusinessValidationResult.Invalid("Règle anti-abus : vous ne pouvez pas effectuer d'action sur votre propre dépôt.")
        End If
        If alreadyCompleted Then
            Return BusinessValidationResult.Invalid("Vous avez déjà validé une action pour cette campagne.")
        End If
        If actionsDoneToday >= CreditRules.DailyActionLimit Then
            Return BusinessValidationResult.Invalid(
                String.Format("Limite quotidienne atteinte ({0} actions/jour) afin de respecter les bonnes pratiques GitHub.",
                              CreditRules.DailyActionLimit))
        End If

        Dim cleanComment As String = If(feedbackComment, String.Empty).Trim()
        If campaign.ActionType = ExchangeActionType.Feedback Then
            If cleanComment.Length < CreditRules.MinFeedbackLength Then
                Return BusinessValidationResult.Invalid(
                    String.Format("Un feedback constructif est requis (minimum {0} caractères).",
                                  CreditRules.MinFeedbackLength))
            End If
        End If

        If cleanComment.Length > 1000 Then
            Return BusinessValidationResult.Invalid("Le commentaire ne doit pas dépasser 1000 caractères.")
        End If

        Dim warning As String = String.Empty
        If actionsDoneToday >= CInt(CreditRules.DailyActionLimit * 0.8) Then
            warning = "Attention : vous approchez de la limite quotidienne recommandée."
        End If

        Return BusinessValidationResult.Valid(warning)
    End Function
End Class

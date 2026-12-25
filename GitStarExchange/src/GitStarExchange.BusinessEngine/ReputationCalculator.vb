Imports System
Imports System.Collections.Generic

''' <summary>
''' Calcul de la réputation, des titres de rang et des badges développeur (VB.NET).
''' </summary>
Public NotInheritable Class ReputationCalculator
    Private Sub New()
    End Sub

    Public Shared Function GetRankTitle(reputationScore As Integer) As String
        If reputationScore >= 300 Then
            Return "Ambassadeur Open Source"
        ElseIf reputationScore >= 180 Then
            Return "Maintainer Émérite"
        ElseIf reputationScore >= 100 Then
            Return "Contributeur Confirmé"
        ElseIf reputationScore >= 40 Then
            Return "Explorateur Actif"
        Else
            Return "Nouveau Membre"
        End If
    End Function

    Public Shared Function ComputeBadges(reputationScore As Integer,
                                         repositoriesCount As Integer,
                                         actionsCompleted As Integer,
                                         feedbacksGiven As Integer,
                                         dailyStreak As Integer) As List(Of String)
        Dim badges As New List(Of String)()

        If repositoriesCount >= 1 Then
            badges.Add("Premier Dépôt")
        End If
        If repositoriesCount >= 3 Then
            badges.Add("Architecte Multi-Projets")
        End If
        If actionsCompleted >= 5 Then
            badges.Add("Contributeur Actif")
        End If
        If actionsCompleted >= 15 Then
            badges.Add("Pilier Communautaire")
        End If
        If feedbacksGiven >= 2 Then
            badges.Add("Reviewer Constructif")
        End If
        If dailyStreak >= 3 Then
            badges.Add("Assidu (3j+)")
        End If
        If reputationScore >= 180 Then
            badges.Add("Top Maintainer")
        End If
        If badges.Count = 0 Then
            badges.Add("Nouvel Explorateur")
        End If

        Return badges
    End Function
End Class

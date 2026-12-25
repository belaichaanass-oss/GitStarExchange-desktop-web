Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports GitStarExchange.Contracts
Imports GitStarExchange.Contracts.Dtos
Imports GitStarExchange.Contracts.Entities

''' <summary>
''' Analyse statistique de croissance et détecteur d'anomalies de stars (inspiré de GitStarBoost / StarScout, en VB.NET).
''' </summary>
Public NotInheritable Class GrowthAnalyticsService
    Private Sub New()
    End Sub

    Public Shared Function AnalyzeRepositoryGrowth(repo As RepositoryItem,
                                                   snapshots As IEnumerable(Of RepoMetricSnapshot)) As RepoGrowthAnalysisDto
        If repo Is Nothing Then
            Return New RepoGrowthAnalysisDto()
        End If

        Dim ordered As List(Of RepoMetricSnapshot) = If(snapshots, Enumerable.Empty(Of RepoMetricSnapshot)()) _
            .OrderBy(Function(s) s.RecordedAt) _
            .ToList()

        Dim totalCurrentStars As Integer = Math.Max(0, repo.GitHubStars + repo.InternalStars)
        Dim internalRatio As Double = If(totalCurrentStars > 0, (CDbl(repo.InternalStars) / CDbl(totalCurrentStars)) * 100.0R, 0.0R)

        Dim totalGrowth As Integer = 0
        Dim velocity As Double = 0.0R
        Dim spikeFactor As Double = 1.0R

        If ordered.Count >= 2 Then
            Dim firstTotal As Integer = ordered(0).GitHubStars + ordered(0).InternalStars
            Dim lastTotal As Integer = ordered(ordered.Count - 1).GitHubStars + ordered(ordered.Count - 1).InternalStars
            totalGrowth = Math.Max(0, lastTotal - firstTotal)

            Dim totalDays As Double = Math.Max(1.0R, (ordered(ordered.Count - 1).RecordedAt - ordered(0).RecordedAt).TotalDays)
            velocity = Math.Round(CDbl(totalGrowth) / totalDays, 2)

            Dim deltas As New List(Of Double)()
            For i As Integer = 1 To ordered.Count - 1
                Dim prevTotal As Integer = ordered(i - 1).GitHubStars + ordered(i - 1).InternalStars
                Dim currTotal As Integer = ordered(i).GitHubStars + ordered(i).InternalStars
                Dim delta As Double = Math.Max(0.0R, CDbl(currTotal - prevTotal))
                deltas.Add(delta)
            Next

            Dim avgDelta As Double = If(deltas.Count > 0, deltas.Average(), 0.0R)
            Dim maxDelta As Double = If(deltas.Count > 0, deltas.Max(), 0.0R)
            If avgDelta > 0.0R Then
                spikeFactor = Math.Round(maxDelta / avgDelta, 2)
            ElseIf maxDelta > 0.0R Then
                spikeFactor = Math.Round(maxDelta, 2)
            End If
        End If

        ' Score d'anomalie entre 0 (croissance organique saine) et 100 (pic très concentré)
        Dim score As Integer = 0
        If internalRatio > 50.0R Then
            score += 35
        ElseIf internalRatio > 25.0R Then
            score += 18
        End If

        If spikeFactor >= 4.0R Then
            score += 40
        ElseIf spikeFactor >= 2.5R Then
            score += 22
        End If

        If repo.InternalStars >= 5 AndAlso repo.InternalFeedbackCount = 0 Then
            score += 15
        End If

        score = Math.Min(100, Math.Max(0, score))

        Dim riskLevel As AnomalyRiskLevel
        Dim riskLabel As String
        Dim diagnostic As String

        If score >= 60 Then
            riskLevel = AnomalyRiskLevel.High
            riskLabel = "Alerte pic"
            diagnostic = "Concentration élevée d'interactions internes sans assez de feedback organique. Privilégiez les campagnes de review."
        ElseIf score >= 30 Then
            riskLevel = AnomalyRiskLevel.Moderate
            riskLabel = "À surveiller"
            diagnostic = "Légère accélération détectée. Pensez à diversifier les échanges et encourager des commentaires détaillés."
        Else
            riskLevel = AnomalyRiskLevel.Low
            riskLabel = "Organique / Sain"
            diagnostic = "Trajectoire de croissance équilibrée et cohérente avec l'activité communautaire."
        End If

        Return New RepoGrowthAnalysisDto With {
            .TotalGrowthLastPeriod = totalGrowth,
            .DailyVelocity = velocity,
            .InternalRatioPercent = Math.Round(internalRatio, 1),
            .SpikeFactor = spikeFactor,
            .AnomalyScore = score,
            .RiskLevel = riskLevel,
            .RiskLabel = riskLabel,
            .DiagnosticMessage = diagnostic
        }
    End Function
End Class

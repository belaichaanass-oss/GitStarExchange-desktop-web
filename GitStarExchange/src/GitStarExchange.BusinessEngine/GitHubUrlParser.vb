Imports System
Imports System.Text.RegularExpressions
Imports GitStarExchange.Contracts.Dtos

''' <summary>
''' Analyse et normalisation des URLs de dépôts GitHub publiques (VB.NET).
''' </summary>
Public NotInheritable Class GitHubUrlParser
    Private Shared ReadOnly SegmentRegex As New Regex("^[A-Za-z0-9](?:[A-Za-z0-9._-]{0,98}[A-Za-z0-9])?$", RegexOptions.Compiled)

    Private Sub New()
    End Sub

    Public Shared Function Parse(rawInput As String) As ParsedGitHubRepo
        If String.IsNullOrWhiteSpace(rawInput) Then
            Return New ParsedGitHubRepo With {
                .IsValid = False,
                .ErrorMessage = "Veuillez saisir l'URL d'un dépôt GitHub (ex: https://github.com/owner/repo)."
            }
        End If

        Dim cleaned As String = rawInput.Trim()
        Dim candidate As String = cleaned

        If Not candidate.Contains("://") Then
            If candidate.StartsWith("github.com/", StringComparison.OrdinalIgnoreCase) Then
                candidate = "https://" & candidate
            Else
                candidate = "https://github.com/" & candidate.TrimStart("/"c)
            End If
        End If

        Dim parsedUri As Uri = Nothing
        If Not Uri.TryCreate(candidate, UriKind.Absolute, parsedUri) Then
            Return New ParsedGitHubRepo With {
                .IsValid = False,
                .ErrorMessage = "L'URL fournie n'est pas valide."
            }
        End If

        If Not parsedUri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) AndAlso
           Not parsedUri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) Then
            Return New ParsedGitHubRepo With {
                .IsValid = False,
                .ErrorMessage = "Seules les URLs HTTP/HTTPS GitHub sont acceptées."
            }
        End If

        If Not parsedUri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) AndAlso
           Not parsedUri.Host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase) Then
            Return New ParsedGitHubRepo With {
                .IsValid = False,
                .ErrorMessage = "Le domaine doit être github.com."
            }
        End If

        Dim parts As String() = parsedUri.AbsolutePath.Trim("/"c).Split("/"c, StringSplitOptions.RemoveEmptyEntries)
        If parts.Length < 2 Then
            Return New ParsedGitHubRepo With {
                .IsValid = False,
                .ErrorMessage = "Format attendu : https://github.com/proprietaire/nom-du-depot."
            }
        End If

        Dim owner As String = parts(0).Trim()
        Dim repo As String = parts(1).Trim()
        If repo.EndsWith(".git", StringComparison.OrdinalIgnoreCase) Then
            repo = repo.Substring(0, repo.Length - 4)
        End If

        If Not SegmentRegex.IsMatch(owner) OrElse Not SegmentRegex.IsMatch(repo) Then
            Return New ParsedGitHubRepo With {
                .IsValid = False,
                .ErrorMessage = "Le nom du propriétaire ou du dépôt contient des caractères invalides."
            }
        End If

        Dim fullName As String = owner & "/" & repo
        Return New ParsedGitHubRepo With {
            .IsValid = True,
            .Owner = owner,
            .RepoName = repo,
            .FullName = fullName,
            .NormalizedUrl = "https://github.com/" & fullName
        }
    End Function
End Class

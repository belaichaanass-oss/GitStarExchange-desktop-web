using System.Net.Http.Headers;
using System.Text.Json;
using GitStarExchange.Contracts.Dtos;

namespace GitStarExchange.Data;

public class GitHubApiClient
{
    private readonly HttpClient _httpClient;

    public GitHubApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(8);
        if (!_httpClient.DefaultRequestHeaders.UserAgent.Any())
        {
            _httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("GitStarExchange-NET", "1.0"));
        }
        if (!_httpClient.DefaultRequestHeaders.Accept.Any())
        {
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        }
    }

    public async Task<GitHubRepoMetadataDto> FetchRepositoryMetadataAsync(string owner, string repoName, CancellationToken ct = default)
    {
        try
        {
            var url = $"https://api.github.com/repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repoName)}";
            using var response = await _httpClient.GetAsync(url, ct);

            if (!response.IsSuccessStatusCode)
            {
                return new GitHubRepoMetadataDto
                {
                    Found = false,
                    Message = $"API GitHub a répondu {(int)response.StatusCode} ({response.ReasonPhrase}). Mode local utilisé."
                };
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            var description = root.TryGetProperty("description", out var descProp) && descProp.ValueKind == JsonValueKind.String
                ? descProp.GetString() ?? string.Empty
                : string.Empty;

            var language = root.TryGetProperty("language", out var langProp) && langProp.ValueKind == JsonValueKind.String
                ? langProp.GetString() ?? "Autre"
                : "Autre";

            var stars = root.TryGetProperty("stargazers_count", out var stProp) ? stProp.GetInt32() : 0;
            var forks = root.TryGetProperty("forks_count", out var fkProp) ? fkProp.GetInt32() : 0;
            var watchers = root.TryGetProperty("subscribers_count", out var wtProp)
                ? wtProp.GetInt32()
                : (root.TryGetProperty("watchers_count", out var wcProp) ? wcProp.GetInt32() : 0);
            var issues = root.TryGetProperty("open_issues_count", out var isProp) ? isProp.GetInt32() : 0;

            return new GitHubRepoMetadataDto
            {
                Found = true,
                Description = description.Length > 500 ? description[..500] : description,
                PrimaryLanguage = language,
                Stars = stars,
                Forks = forks,
                Watchers = watchers,
                OpenIssues = issues,
                Message = "Métadonnées synchronisées depuis GitHub."
            };
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException)
        {
            return new GitHubRepoMetadataDto
            {
                Found = false,
                Message = "API GitHub indisponible (hors ligne ou limite atteinte). Valeurs locales conservées."
            };
        }
    }

    public async Task<GitHubStarCheckDto> VerifyUserStarredRepoAsync(string gitHubUsername, string owner, string repoName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(gitHubUsername))
        {
            return new GitHubStarCheckDto
            {
                CheckedRemotely = false,
                IsStarred = false,
                Note = "Aucun compte GitHub renseigné (mode déclaration communautaire)."
            };
        }

        try
        {
            var targetFullName = $"{owner}/{repoName}";
            var url = $"https://api.github.com/users/{Uri.EscapeDataString(gitHubUsername.Trim())}/starred?per_page=100";
            using var response = await _httpClient.GetAsync(url, ct);

            if (!response.IsSuccessStatusCode)
            {
                return new GitHubStarCheckDto
                {
                    CheckedRemotely = false,
                    IsStarred = false,
                    Note = $"Vérification GitHub non disponible (HTTP {(int)response.StatusCode}). Enregistré en mode déclaratif."
                };
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in doc.RootElement.EnumerateArray())
                {
                    if (item.TryGetProperty("full_name", out var fnProp) &&
                        string.Equals(fnProp.GetString(), targetFullName, StringComparison.OrdinalIgnoreCase))
                    {
                        return new GitHubStarCheckDto
                        {
                            CheckedRemotely = true,
                            IsStarred = true,
                            Note = $"Vérifié sur GitHub : @{gitHubUsername} a bien étoilé {targetFullName}."
                        };
                    }
                }
            }

            return new GitHubStarCheckDto
            {
                CheckedRemotely = true,
                IsStarred = false,
                Note = $"Non trouvé parmi les 100 dernières étoiles publiques de @{gitHubUsername} (validé en mode déclaratif)."
            };
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException)
        {
            return new GitHubStarCheckDto
            {
                CheckedRemotely = false,
                IsStarred = false,
                Note = "Vérification distante hors ligne — action enregistrée en mode déclaratif."
            };
        }
    }
}

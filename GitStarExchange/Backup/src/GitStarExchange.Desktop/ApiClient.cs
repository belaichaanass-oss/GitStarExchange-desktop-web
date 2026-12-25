using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GitStarExchange.Contracts;
using GitStarExchange.Contracts.Dtos;

namespace GitStarExchange.Desktop;

internal sealed class DesktopApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _jsonOptions;

    public string BaseUrl { get; set; } = "http://localhost:5080";
    public string Token { get; set; } = string.Empty;

    public DesktopApiClient()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        _jsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    private HttpRequestMessage BuildRequest(HttpMethod method, string relativeUrl, object body = null)
    {
        var baseClean = BaseUrl.TrimEnd('/');
        var req = new HttpRequestMessage(method, $"{baseClean}{relativeUrl}");
        if (!string.IsNullOrWhiteSpace(Token))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        }
        if (body != null)
        {
            var json = JsonSerializer.Serialize(body, _jsonOptions);
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        return req;
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string relativeUrl, object body = null)
    {
        try
        {
            using var req = BuildRequest(method, relativeUrl, body);
            using var resp = await _http.SendAsync(req);
            var raw = await resp.Content.ReadAsStringAsync();

            var parsed = string.IsNullOrWhiteSpace(raw)
                ? null
                : JsonSerializer.Deserialize<ApiResult<T>>(raw, _jsonOptions);

            if (parsed != null)
            {
                return parsed;
            }

            return resp.IsSuccessStatusCode
                ? ApiResult<T>.Ok(default)
                : ApiResult<T>.Fail($"Erreur serveur HTTP {(int)resp.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return ApiResult<T>.Fail($"Impossible de joindre l'API {BaseUrl}. Vérifiez que GitStarExchange.Web est démarré.");
        }
        catch (TaskCanceledException)
        {
            return ApiResult<T>.Fail("Délai d'attente dépassé lors de la communication avec le serveur.");
        }
        catch (Exception ex)
        {
            return ApiResult<T>.Fail($"Erreur réseau : {ex.Message}");
        }
    }

    public Task<ApiResult<AuthResponseDto>> LoginAsync(string identifier, string password) =>
        SendAsync<AuthResponseDto>(HttpMethod.Post, "/api/auth/login", new LoginRequest
        {
            EmailOrUsername = identifier,
            Password = password
        });

    public Task<ApiResult<AuthResponseDto>> RegisterAsync(RegisterRequest req) =>
        SendAsync<AuthResponseDto>(HttpMethod.Post, "/api/auth/register", req);

    public Task<ApiResult<bool>> LogoutAsync() =>
        SendAsync<bool>(HttpMethod.Post, "/api/auth/logout");

    public Task<ApiResult<DeveloperProfileDto>> GetMeAsync() =>
        SendAsync<DeveloperProfileDto>(HttpMethod.Get, "/api/auth/me");

    public Task<ApiResult<DailyBonusResultDto>> ClaimDailyBonusAsync() =>
        SendAsync<DailyBonusResultDto>(HttpMethod.Post, "/api/auth/daily-bonus");

    public Task<ApiResult<DashboardSummaryDto>> GetDashboardAsync() =>
        SendAsync<DashboardSummaryDto>(HttpMethod.Get, "/api/dashboard");

    public Task<ApiResult<List<CampaignDto>>> GetCampaignsAsync(string category = "", string actionType = "", string search = "", bool availableOnly = true)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(category)) parts.Add($"category={Uri.EscapeDataString(category)}");
        if (!string.IsNullOrWhiteSpace(actionType)) parts.Add($"actionType={Uri.EscapeDataString(actionType)}");
        if (!string.IsNullOrWhiteSpace(search)) parts.Add($"search={Uri.EscapeDataString(search)}");
        if (availableOnly) parts.Add("availableOnly=true");
        var qs = parts.Count > 0 ? "?" + string.Join("&", parts) : string.Empty;
        return SendAsync<List<CampaignDto>>(HttpMethod.Get, $"/api/campaigns{qs}");
    }

    public Task<ApiResult<List<CampaignDto>>> GetMyCampaignsAsync() =>
        SendAsync<List<CampaignDto>>(HttpMethod.Get, "/api/campaigns/mine");

    public Task<ApiResult<CampaignDto>> CreateCampaignAsync(CreateCampaignRequest req) =>
        SendAsync<CampaignDto>(HttpMethod.Post, "/api/campaigns", req);

    public Task<ApiResult<CampaignDto>> UpdateCampaignStatusAsync(int id, CampaignStatus status) =>
        SendAsync<CampaignDto>(HttpMethod.Post, $"/api/campaigns/{id}/status?status={status}");

    public Task<ApiResult<CompleteActionResultDto>> CompleteActionAsync(int campaignId, string comment, bool verifyGitHub) =>
        SendAsync<CompleteActionResultDto>(HttpMethod.Post, $"/api/campaigns/{campaignId}/complete", new CompleteActionRequest
        {
            FeedbackComment = comment,
            AttemptGitHubVerification = verifyGitHub
        });

    public Task<ApiResult<List<RepositoryDto>>> GetMyRepositoriesAsync() =>
        SendAsync<List<RepositoryDto>>(HttpMethod.Get, "/api/repositories?mine=true");

    public Task<ApiResult<RepositoryDto>> AddRepositoryAsync(CreateRepositoryRequest req) =>
        SendAsync<RepositoryDto>(HttpMethod.Post, "/api/repositories", req);

    public Task<ApiResult<RepositoryDto>> SyncRepositoryAsync(int id) =>
        SendAsync<RepositoryDto>(HttpMethod.Post, $"/api/repositories/{id}/sync");

    public Task<ApiResult<bool>> DeleteRepositoryAsync(int id) =>
        SendAsync<bool>(HttpMethod.Delete, $"/api/repositories/{id}");

    public Task<ApiResult<List<CreditTransactionDto>>> GetTransactionsAsync() =>
        SendAsync<List<CreditTransactionDto>>(HttpMethod.Get, "/api/wallet/transactions");

    public Task<ApiResult<List<LeaderboardEntryDto>>> GetLeaderboardAsync() =>
        SendAsync<List<LeaderboardEntryDto>>(HttpMethod.Get, "/api/leaderboard");
}

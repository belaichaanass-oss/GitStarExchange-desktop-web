using System.Text.Json.Serialization;
using GitStarExchange.BusinessEngine;
using GitStarExchange.Contracts;
using GitStarExchange.Contracts.Dtos;
using GitStarExchange.Contracts.Entities;
using GitStarExchange.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? @"Server=(localdb)\MSSQLLocalDB;Database=GitStarExchangeDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
        sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

builder.Services.AddHttpClient<GitHubApiClient>();
builder.Services.AddScoped<ExchangeService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// Initialisation & seed automatique de la base SQL Server LocalDB
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await DatabaseSeeder.InitializeAsync(db);
        logger.LogInformation("Base SQL Server LocalDB initialisée et prête.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Impossible d'initialiser SQL Server LocalDB. Vérifiez que l'instance MSSQLLocalDB est démarrée.");
    }
}

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

const string SessionCookieName = "gse_token";

static string ExtractToken(HttpContext ctx)
{
    var authHeader = ctx.Request.Headers.Authorization.FirstOrDefault();
    if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
    {
        return authHeader["Bearer ".Length..].Trim();
    }
    if (ctx.Request.Cookies.TryGetValue(SessionCookieName, out var cookieToken) && !string.IsNullOrWhiteSpace(cookieToken))
    {
        return cookieToken;
    }
    return string.Empty;
}

static async Task<Developer> ResolveUserAsync(HttpContext ctx, ExchangeService svc)
{
    var token = ExtractToken(ctx);
    return string.IsNullOrWhiteSpace(token) ? null : await svc.GetDeveloperByTokenAsync(token);
}

static void SetAuthCookie(HttpContext ctx, string token, DateTime expiresAt)
{
    ctx.Response.Cookies.Append(SessionCookieName, token, new CookieOptions
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Expires = new DateTimeOffset(expiresAt),
        Path = "/"
    });
}

// ==================== SANTÉ & RÈGLES VB.NET ====================

app.MapGet("/api/health", async (AppDbContext db) =>
{
    bool dbOk;
    try
    {
        dbOk = await db.Database.CanConnectAsync();
    }
    catch
    {
        dbOk = false;
    }

    return Results.Ok(ApiResult<object>.Ok(new
    {
        status = dbOk ? "Healthy" : "DatabaseOffline",
        databaseConnected = dbOk,
        databaseProvider = "SQL Server LocalDB (EF Core 10)",
        webApi = "C# ASP.NET Core (.NET 10)",
        businessEngine = "VB.NET Class Library (Option Strict On)",
        serverTimeUtc = DateTime.UtcNow
    }));
});

app.MapGet("/api/rules", () =>
    Results.Ok(ApiResult<CreditRuleSetDto>.Ok(CreditRules.ExportRuleSet())));

app.MapGet("/api/rules/quote", async (
    ExchangeActionType actionType,
    int rewardCredits,
    int targetActions,
    HttpContext ctx,
    ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    var balance = user?.Credits ?? 0;
    var quote = CreditEngine.CalculateCampaignQuote(actionType, rewardCredits, targetActions, balance);
    return Results.Ok(ApiResult<CampaignQuoteDto>.Ok(quote));
});

// ==================== AUTHENTIFICATION ====================

app.MapPost("/api/auth/register", async (RegisterRequest req, HttpContext ctx, ExchangeService svc) =>
{
    var result = await svc.RegisterAsync(req);
    if (!result.Success) return Results.BadRequest(result);
    SetAuthCookie(ctx, result.Data.Token, result.Data.ExpiresAt);
    return Results.Ok(result);
});

app.MapPost("/api/auth/login", async (LoginRequest req, HttpContext ctx, ExchangeService svc) =>
{
    var result = await svc.LoginAsync(req);
    if (!result.Success) return Results.Json(result, statusCode: StatusCodes.Status401Unauthorized);
    SetAuthCookie(ctx, result.Data.Token, result.Data.ExpiresAt);
    return Results.Ok(result);
});

app.MapPost("/api/auth/logout", async (HttpContext ctx, ExchangeService svc) =>
{
    var token = ExtractToken(ctx);
    await svc.LogoutAsync(token);
    ctx.Response.Cookies.Delete(SessionCookieName, new CookieOptions { Path = "/" });
    return Results.Ok(ApiResult<bool>.Ok(true, "Déconnexion effectuée."));
});

app.MapGet("/api/auth/me", async (HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Json(ApiResult<DeveloperProfileDto>.Fail("Non authentifié."), statusCode: StatusCodes.Status401Unauthorized);
    var profile = await svc.GetProfileAsync(user.Id);
    return Results.Ok(ApiResult<DeveloperProfileDto>.Ok(profile));
});

app.MapPost("/api/auth/daily-bonus", async (HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var result = await svc.ClaimDailyBonusAsync(user.Id);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
});

// ==================== TABLEAU DE BORD ====================

app.MapGet("/api/dashboard", async (HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var dashboard = await svc.GetDashboardAsync(user.Id);
    return Results.Ok(ApiResult<DashboardSummaryDto>.Ok(dashboard));
});

// ==================== DÉPÔTS GITHUB ====================

app.MapGet("/api/repositories", async (bool? mine, HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var repos = await svc.GetRepositoriesAsync(mine == true ? user.Id : null);
    return Results.Ok(ApiResult<List<RepositoryDto>>.Ok(repos));
});

app.MapPost("/api/repositories", async (CreateRepositoryRequest req, HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var result = await svc.AddRepositoryAsync(user.Id, req);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
});

app.MapPost("/api/repositories/{id:int}/sync", async (int id, HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var result = await svc.SyncRepositoryAsync(user.Id, id, user.Role == UserRole.Admin);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
});

app.MapDelete("/api/repositories/{id:int}", async (int id, HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var result = await svc.DeleteRepositoryAsync(user.Id, id, user.Role == UserRole.Admin);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
});

// ==================== CAMPAGNES D'ÉCHANGE ====================

app.MapGet("/api/campaigns", async (
    RepoCategory? category,
    ExchangeActionType? actionType,
    string search,
    bool? availableOnly,
    HttpContext ctx,
    ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var list = await svc.GetCampaignFeedAsync(user.Id, category, actionType, search, availableOnly == true);
    return Results.Ok(ApiResult<List<CampaignDto>>.Ok(list));
});

app.MapGet("/api/campaigns/mine", async (HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var list = await svc.GetMyCampaignsAsync(user.Id);
    return Results.Ok(ApiResult<List<CampaignDto>>.Ok(list));
});

app.MapPost("/api/campaigns", async (CreateCampaignRequest req, HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var result = await svc.CreateCampaignAsync(user.Id, req);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
});

app.MapPost("/api/campaigns/{id:int}/status", async (int id, CampaignStatus status, HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var result = await svc.UpdateCampaignStatusAsync(user.Id, id, status, user.Role == UserRole.Admin);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
});

app.MapPost("/api/campaigns/{id:int}/complete", async (int id, CompleteActionRequest req, HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var result = await svc.CompleteActionAsync(user.Id, id, req);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
});

// ==================== PORTEFEUILLE & CLASSEMENT ====================

app.MapGet("/api/wallet/transactions", async (CreditTransactionType? type, HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var list = await svc.GetWalletTransactionsAsync(user.Id, type);
    return Results.Ok(ApiResult<List<CreditTransactionDto>>.Ok(list));
});

app.MapGet("/api/leaderboard", async (HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    var board = await svc.GetLeaderboardAsync();
    return Results.Ok(ApiResult<List<LeaderboardEntryDto>>.Ok(board));
});

// ==================== ADMINISTRATION ====================

app.MapGet("/api/admin/overview", async (HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    if (user.Role != UserRole.Admin) return Results.Forbid();
    var overview = await svc.GetAdminOverviewAsync();
    return Results.Ok(ApiResult<AdminOverviewDto>.Ok(overview));
});

app.MapPost("/api/admin/adjust-credits", async (ManualCreditAdjustmentRequest req, HttpContext ctx, ExchangeService svc) =>
{
    var user = await ResolveUserAsync(ctx, svc);
    if (user == null) return Results.Unauthorized();
    if (user.Role != UserRole.Admin) return Results.Forbid();
    var result = await svc.AdjustCreditsAsync(user.Id, req);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
});

// Fallback SPA
app.MapFallbackToFile("index.html");

app.Run();

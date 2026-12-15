using System.Text.Json;
using MarvelChampions.Local.Compatibility;

namespace MarvelChampions.Local.Host;

// Who owns a request's games and decks: the signed-in profile, otherwise the browser (G1).
public sealed class LocalOwners(LocalProfileStore? profiles)
{
    public const string BrowserCookie = "mc-local-demo", ProfileCookie = "mc-local-profile";
    public LocalProfileStore? Profiles => profiles;
    public LocalProfile? Profile(HttpContext? context) => profiles?.Resolve(context?.Request.Cookies[ProfileCookie]);
    public static string? Browser(HttpContext? context) => context?.Request.Cookies[BrowserCookie] ?? context?.Items["demoOwner"] as string;
    public string? Resolve(HttpContext? context) => Profile(context)?.OwnerKey ?? Browser(context);
}

// The client's account requests, answered from local profiles: no email, optional passwords,
// sign-in by profile name (docs/progress/g1.md).
public static class ProfileEndpoints
{
    private sealed record RegisterRequest(string? Username, string? Email, string? Password);
    private sealed record LoginRequest(string? Email, string? Password, bool RememberMe);
    private sealed record PasswordRequest(string? CurrentPassword, string? NewPassword);
    private sealed record ProfileRequest(string? Slug, string? DisplayName, string? Bio, bool IsPublic);
    private sealed record DifficultyRequest(string? StandardDifficulty, string? ExpertDifficulty);
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    // The client's difficulty tiers (it also names IV for some content).
    private static readonly string[] Standard = ["Standard I", "Standard II", "Standard III", "Standard IV"], Expert = ["Expert I", "Expert II", "Expert IV"];

    public static void MapProfiles(this WebApplication app, LocalProfileStore profiles, EngineAdapter adapter)
    {
        object User(LocalProfile p) => new { id = p.Id, email = "", displayName = p.Name, isAdmin = false };
        object Auth(LocalProfile? p, string message) => new { success = p is not null, message, user = p is null ? null : User(p) };
        object MyProfile(LocalProfile p) => new { slug = (string?)null, displayName = p.Name, bio = p.Bio, isPublic = false };
        async Task<T?> Body<T>(HttpContext context) where T : class
        {
            try { return await JsonSerializer.DeserializeAsync<T>(context.Request.Body, Web, context.RequestAborted); }
            catch (JsonException) { return null; }
        }
        // Signing in brings the browser's games and decks along; the first profile on this host
        // also takes the decks imported before profiles existed.
        async Task SignInAsync(HttpContext context, LocalProfile profile, bool persistent, bool created)
        {
            var legacy = created && await profiles.ClaimLegacyAsync(context.RequestAborted);
            if (LocalOwners.Browser(context) is { } browser) await adapter.AdoptAsync(browser, profile.OwnerKey, legacy, context.RequestAborted);
            else if (legacy) await adapter.AdoptAsync("", profile.OwnerKey, legacy, context.RequestAborted);
            await profiles.EndSessionAsync(context.Request.Cookies[LocalOwners.ProfileCookie], context.RequestAborted);
            var token = await profiles.StartSessionAsync(profile.Id, context.RequestAborted);
            context.Response.Cookies.Append(LocalOwners.ProfileCookie, token, new CookieOptions
            { HttpOnly = true, SameSite = SameSiteMode.Strict, IsEssential = true, Path = "/", MaxAge = persistent ? TimeSpan.FromDays(1825) : null });
        }
        LocalProfile? Current(HttpContext context) => profiles.Resolve(context.Request.Cookies[LocalOwners.ProfileCookie]);

        app.MapGet("/api/auth/me", (HttpContext context) =>
            Current(context) is { } p ? Results.Ok(Auth(p, "")) : Results.Ok(new { success = false, message = "Not authenticated", user = (object?)null }));
        app.MapGet("/api/auth/external-providers", () => Results.Ok(Array.Empty<string>()));
        app.MapPost("/api/auth/register", async (HttpContext context) =>
        {
            var request = await Body<RegisterRequest>(context);
            var (profile, error) = await profiles.CreateAsync(request?.Username, request?.Password, context.RequestAborted);
            if (profile is null) return Results.Json(Auth(null, error!), statusCode: 400);
            await SignInAsync(context, profile, persistent: true, created: true);
            return Results.Ok(Auth(profile, "Profile created."));
        });
        app.MapPost("/api/auth/login", async (HttpContext context) =>
        {
            var request = await Body<LoginRequest>(context);
            var profile = profiles.Verify(request?.Email, request?.Password);
            if (profile is null)
                return Results.Json(Auth(null, profiles.FindByName(request?.Email) is null ? "There is no profile with that name on this computer." : "That password is not correct."), statusCode: 400);
            await SignInAsync(context, profile, request!.RememberMe, created: false);
            return Results.Ok(Auth(profile, "Signed in."));
        });
        app.MapPost("/api/auth/logout", async (HttpContext context) =>
        {
            await profiles.EndSessionAsync(context.Request.Cookies[LocalOwners.ProfileCookie], context.RequestAborted);
            context.Response.Cookies.Delete(LocalOwners.ProfileCookie, new CookieOptions { Path = "/" });
            return Results.Ok(new { success = true });
        });
        app.MapGet("/api/auth/password-status", (HttpContext context) =>
            Current(context) is { } p ? Results.Ok(new { hasPassword = p.HasPassword }) : Results.Unauthorized());
        app.MapPost("/api/auth/change-password", async (HttpContext context) =>
        {
            if (Current(context) is not { } p) return Results.Unauthorized();
            var request = await Body<PasswordRequest>(context);
            var error = await profiles.ChangePasswordAsync(p.Id, request?.CurrentPassword, request?.NewPassword, context.RequestAborted);
            return error is null ? Results.Ok(new { success = true, message = "Password saved." }) : Results.Json(new { success = false, message = error }, statusCode: 400);
        });
        app.MapGet("/api/profile/me", (HttpContext context) => Current(context) is { } p ? Results.Ok(MyProfile(p)) : Results.Unauthorized());
        app.MapPut("/api/profile/me", async (HttpContext context) =>
        {
            if (Current(context) is not { } p) return Results.Unauthorized();
            var request = await Body<ProfileRequest>(context);
            var (updated, error) = await profiles.UpdateAsync(p.Id, request?.DisplayName, request?.Bio, context.RequestAborted);
            return updated is null ? Results.Json(new { error }, statusCode: 400) : Results.Ok(MyProfile(updated));
        });
        app.MapGet("/api/user-preferences/difficulty", (HttpContext context) =>
            Current(context) is { } p ? Results.Ok(new { standardDifficulty = p.StandardDifficulty, expertDifficulty = p.ExpertDifficulty }) : Results.Unauthorized());
        app.MapPost("/api/user-preferences/difficulty", async (HttpContext context) =>
        {
            if (Current(context) is not { } p) return Results.Unauthorized();
            var request = await Body<DifficultyRequest>(context);
            if (request?.StandardDifficulty is not { } standard || !Standard.Contains(standard) || request.ExpertDifficulty is { } expert && !Expert.Contains(expert))
                return Results.Json(new { error = "Unknown difficulty." }, statusCode: 400);
            var updated = await profiles.SetDifficultyAsync(p.Id, standard, request.ExpertDifficulty, context.RequestAborted);
            return Results.Ok(new { standardDifficulty = updated!.StandardDifficulty, expertDifficulty = updated.ExpertDifficulty });
        });
        // History is served (G4); records are not.
        app.MapGet("/records", () => Results.Redirect("/"));
    }
}

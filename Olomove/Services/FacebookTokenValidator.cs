using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Olomove.Services;

public record FacebookIdentity(string Subject, string? Email, string FirstName, string LastName);

public class FacebookTokenValidator(HttpClient httpClient)
{
    public const string DefaultGraphApiVersion = "v27.0";

    public async Task<FacebookIdentity?> ValidateAsync(
        string credential, string appId, string appSecret, string graphApiVersion,
        CancellationToken cancellationToken)
    {
        if (!Regex.IsMatch(graphApiVersion, @"^v\d+\.\d+$"))
            throw new InvalidOperationException("Invalid Facebook Graph API version.");

        var root = $"https://graph.facebook.com/{graphApiVersion}";
        using var debugRequest = new HttpRequestMessage(HttpMethod.Get,
            $"{root}/debug_token?input_token={Uri.EscapeDataString(credential)}");
        debugRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"{appId}|{appSecret}");
        using var debug = await GetAsync(debugRequest, cancellationToken);
        if (debug is null)
            return null;

        var token = debug.RootElement.Deserialize<TokenResponse>()?.Data;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (token is null || !token.IsValid || token.AppId != appId || token.Type != "USER"
            || string.IsNullOrWhiteSpace(token.UserId) || token.ExpiresAt <= now
            || (token.DataAccessExpiresAt > 0 && token.DataAccessExpiresAt <= now))
            return null;

        var proof = Convert.ToHexStringLower(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(appSecret), Encoding.UTF8.GetBytes(credential)));
        using var profileRequest = new HttpRequestMessage(HttpMethod.Get,
            $"{root}/me?fields=id,email,first_name,last_name&appsecret_proof={proof}");
        profileRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);
        using var profile = await GetAsync(profileRequest, cancellationToken);
        if (profile is null)
            return null;

        var user = profile.RootElement.Deserialize<ProfileResponse>();
        if (user is null || user.Id != token.UserId)
            return null;

        return new FacebookIdentity(user.Id, user.Email, user.FirstName ?? "", user.LastName ?? "");
    }

    private async Task<JsonDocument?> GetAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return null;

        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("data")] public TokenData? Data { get; init; }
    }

    private sealed class TokenData
    {
        [JsonPropertyName("is_valid")] public bool IsValid { get; init; }
        [JsonPropertyName("app_id")] public string? AppId { get; init; }
        [JsonPropertyName("type")] public string? Type { get; init; }
        [JsonPropertyName("user_id")] public string? UserId { get; init; }
        [JsonPropertyName("expires_at")] public long ExpiresAt { get; init; }
        [JsonPropertyName("data_access_expires_at")] public long DataAccessExpiresAt { get; init; }
    }

    private sealed class ProfileResponse
    {
        [JsonPropertyName("id")] public string? Id { get; init; }
        [JsonPropertyName("email")] public string? Email { get; init; }
        [JsonPropertyName("first_name")] public string? FirstName { get; init; }
        [JsonPropertyName("last_name")] public string? LastName { get; init; }
    }
}

using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Olomove.Services;

public record GoogleIdentity(string Subject, string Email, string FirstName, string LastName, bool AuthoritativeEmail);

public class GoogleTokenValidator
{
    // The configuration manager caches Google's signing keys and refreshes them on rotation.
    private readonly ConfigurationManager<OpenIdConnectConfiguration> configuration = new(
        "https://accounts.google.com/.well-known/openid-configuration",
        new OpenIdConnectConfigurationRetriever());

    public async Task<GoogleIdentity?> ValidateAsync(string credential, string clientId, CancellationToken cancellationToken)
    {
        var metadata = await configuration.GetConfigurationAsync(cancellationToken);
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(credential, new TokenValidationParameters
        {
            ValidIssuers = ["https://accounts.google.com", "accounts.google.com"],
            ValidAudience = clientId,
            IssuerSigningKeys = metadata.SigningKeys,
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        });

        if (!result.IsValid)
        {
            if (result.Exception is SecurityTokenSignatureKeyNotFoundException)
                configuration.RequestRefresh();
            return null;
        }

        var token = (JsonWebToken)result.SecurityToken;
        if (!token.TryGetPayloadValue<bool>("email_verified", out var verified) || !verified
            || !token.TryGetPayloadValue<string>("email", out var email) || string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(token.Subject))
            return null;

        token.TryGetPayloadValue<string>("given_name", out var firstName);
        token.TryGetPayloadValue<string>("family_name", out var lastName);
        token.TryGetPayloadValue<string>("hd", out var hostedDomain);
        return new GoogleIdentity(token.Subject, email, firstName ?? "", lastName ?? "",
            email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrWhiteSpace(hostedDomain));
    }
}

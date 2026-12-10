using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Identity;

namespace Olomove.Services;

public static class ExternalAuthenticationExtensions
{
    public static IServiceCollection AddOlomoveExternalAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var authentication = services.AddAuthentication();
        var googleId = configuration["Authentication:Google:ClientId"];
        var googleSecret = configuration["Authentication:Google:ClientSecret"];
        if (!string.IsNullOrWhiteSpace(googleId) && !string.IsNullOrWhiteSpace(googleSecret))
        {
            authentication.AddGoogle(options =>
            {
                options.ClientId = googleId;
                options.ClientSecret = googleSecret;
                options.CallbackPath = "/api/auth/google/callback";
                options.SignInScheme = IdentityConstants.ExternalScheme;
                options.SaveTokens = false;
                options.UsePkce = true;
                options.Events = Events();
            });
        }

        var facebookId = configuration["Authentication:Facebook:AppId"];
        var facebookSecret = configuration["Authentication:Facebook:AppSecret"];
        if (!string.IsNullOrWhiteSpace(facebookId) && !string.IsNullOrWhiteSpace(facebookSecret))
        {
            authentication.AddFacebook(options =>
            {
                options.AppId = facebookId;
                options.AppSecret = facebookSecret;
                options.CallbackPath = "/api/auth/facebook/callback";
                options.SignInScheme = IdentityConstants.ExternalScheme;
                var version = configuration["Authentication:Facebook:GraphApiVersion"] ?? "v27.0";
                if (!Regex.IsMatch(version, @"^v\d+\.\d+$"))
                    throw new InvalidOperationException("Invalid Facebook Graph API version.");
                options.AuthorizationEndpoint = $"https://www.facebook.com/{version}/dialog/oauth";
                options.TokenEndpoint = $"https://graph.facebook.com/{version}/oauth/access_token";
                options.UserInformationEndpoint = $"https://graph.facebook.com/{version}/me";
                options.SaveTokens = false;
                options.Fields.Add("first_name");
                options.Fields.Add("last_name");
                options.ClaimActions.MapJsonKey(ClaimTypes.GivenName, "first_name");
                options.ClaimActions.MapJsonKey(ClaimTypes.Surname, "last_name");
                options.Events = Events();
            });
        }

        return services;
    }

    private static OAuthEvents Events() => new()
    {
        OnRemoteFailure = context =>
        {
            var failure = context.Failure?.ToString() ?? "";
            var reason = failure.Contains("Correlation failed", StringComparison.OrdinalIgnoreCase) ? "correlation_failed"
                : failure.Contains("invalid_client", StringComparison.OrdinalIgnoreCase)
                    || failure.Contains("client_secret", StringComparison.OrdinalIgnoreCase) ? "provider_credentials_invalid"
                : failure.Contains("invalid_grant", StringComparison.OrdinalIgnoreCase) ? "authorization_code_invalid"
                : "external_failed";
            // Log only a classified reason, never raw provider responses, codes or tokens.
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                .CreateLogger("Olomove.ExternalAuthentication");
            logger.LogWarning("OAuth provider callback failed. Path {Path}, reason {Reason}, exception {ExceptionType}, trace {TraceId}",
                context.Request.Path.Value, reason, context.Failure?.GetType().Name, context.HttpContext.TraceIdentifier);
            context.HandleResponse();
            context.Response.Redirect($"/login?authError={reason}");
            return Task.CompletedTask;
        },
        OnAccessDenied = context =>
        {
            context.HandleResponse();
            context.Response.Redirect("/login?authError=cancelled");
            return Task.CompletedTask;
        }
    };
}

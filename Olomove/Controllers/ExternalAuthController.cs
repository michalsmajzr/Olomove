using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Olomove.Data;
using Olomove.Models.Users;
using Olomove.Services;

namespace Olomove.Controllers;

[ApiController]
[Route("api/auth/external")]
public class ExternalAuthController(
    IAntiforgery antiforgery,
    IAuthenticationSchemeProvider schemes,
    UserManager<User> userManager,
    SignInManager<User> signInManager,
    ExternalAccountLinker accountLinker,
    ILogger<ExternalAuthController> logger,
    ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("configuration")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Configuration() => Ok(new
    {
        google = await schemes.GetSchemeAsync("Google") is not null,
        facebook = await schemes.GetSchemeAsync("Facebook") is not null,
        csrfToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken
    });

    // A regular browser form POST starts the provider redirect; never fetch the challenge.
    [HttpPost("{provider}/start")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(string provider, [FromForm] bool link = false, [FromForm] string? continueLink = null)
    {
        var scheme = ExternalLoginFlow.Scheme(provider);
        if (scheme is null || await schemes.GetSchemeAsync(scheme) is null)
            return LoginError("not_configured");

        var slug = scheme.ToLowerInvariant();
        var userId = link ? userManager.GetUserId(User) : null;
        if (link && (User.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(userId)))
            return LocalRedirect($"/login?link={slug}");

        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        var properties = signInManager.ConfigureExternalAuthenticationProperties(
            scheme, "/api/auth/external/complete", userId);
        properties.Items["Olomove.Flow"] = link ? "link" : "login";
        properties.Items["Olomove.ContinueLink"] = ExternalLoginFlow.LinkIntent(continueLink);
        logger.LogInformation("OAuth started. Provider {Provider}, flow {Flow}, scheme {RequestScheme}, host {Host}",
            scheme, link ? "link" : "login", Request.Scheme, Request.Host.Value);
        return Challenge(properties, scheme);
    }

    [HttpGet("complete")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Complete()
    {
        // This temporary cookie is created by the OAuth middleware after it has
        // checked the protected state, correlation cookie and provider response.
        var external = await HttpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);
        if (!external.Succeeded || external.Properties is null)
            return LoginError("external_session_missing");

        external.Properties.Items.TryGetValue("Olomove.Flow", out var flow);
        external.Properties.Items.TryGetValue("Olomove.ContinueLink", out var continueLink);
        var linking = flow == "link";
        var intent = ExternalLoginFlow.LinkIntent(continueLink);
        try
        {
            var userId = linking ? userManager.GetUserId(User) : null;
            if (linking && (User.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(userId)))
                return LoginError("session_expired");

            // For linking, Identity also checks that the current user is the same
            // user who started the flow (the XSRF ID is protected in OAuth state).
            var info = await signInManager.GetExternalLoginInfoAsync(userId);
            if (info is null || ExternalLoginFlow.Scheme(info.LoginProvider) is null)
                return LoginError("external_identity_missing");

            if (linking)
            {
                var result = await accountLinker.LinkAsync(User, info.LoginProvider, info.ProviderKey);
                if (result.User is null)
                {
                    logger.LogWarning("OAuth linking failed. Provider {Provider}, reason {Reason}", info.LoginProvider, result.Code);
                    return LocalRedirect($"/link-account?provider={info.LoginProvider.ToLowerInvariant()}&authError={result.Code}");
                }

                var roles = await userManager.GetRolesAsync(result.User);
                return LocalRedirect(ExternalLoginFlow.Destination(roles) + "?accountLinked=1");
            }

            return await SignInAsync(info, intent);
        }
        finally
        {
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        }
    }

    private async Task<IActionResult> SignInAsync(ExternalLoginInfo info, string? intent)
    {
        var user = await userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
        if (user is null)
        {
            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
                return LoginError("email_required");

            // Email alone never grants access to an existing account.
            if (await userManager.FindByEmailAsync(email) is not null)
            {
                logger.LogInformation("OAuth requires existing-account verification. Provider {Provider}", info.LoginProvider);
                return LocalRedirect($"/login?link={info.LoginProvider.ToLowerInvariant()}&authError=account_exists");
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(HttpContext.RequestAborted);
            user = new User
            {
                UserName = email,
                Email = email,
                EmailConfirmed = false,
                FirstName = info.Principal.FindFirstValue(ClaimTypes.GivenName)
                    ?? info.Principal.FindFirstValue(ClaimTypes.Name) ?? "",
                LastName = info.Principal.FindFirstValue(ClaimTypes.Surname) ?? ""
            };
            if (!(await userManager.CreateAsync(user)).Succeeded
                || !(await userManager.AddToRoleAsync(user, "User")).Succeeded
                || !(await userManager.AddLoginAsync(user, info)).Succeeded)
                return LoginError("account_creation_failed");

            await transaction.CommitAsync(HttpContext.RequestAborted);
        }

        var signIn = await signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false);
        if (!signIn.Succeeded)
            return LoginError(signIn.IsLockedOut ? "sign_in_locked"
                : signIn.RequiresTwoFactor ? "two_factor_required" : "sign_in_not_allowed");

        logger.LogInformation("OAuth sign-in completed. Provider {Provider}", info.LoginProvider);
        return LocalRedirect(ExternalLoginFlow.Destination(await userManager.GetRolesAsync(user), intent));
    }

    private LocalRedirectResult LoginError(string code)
    {
        logger.LogWarning("OAuth flow stopped. Reason {Reason}, trace {TraceId}", code, HttpContext.TraceIdentifier);
        return LocalRedirect($"/login?authError={code}");
    }
}

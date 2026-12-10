using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Olomove.Contracts.Auth;
using Olomove.Data;
using Olomove.Models.Users;
using Olomove.Services;

namespace Olomove.Controllers;

[ApiController]
[Route("api/auth/google")]
public class GoogleAuthController(
    IConfiguration configuration,
    IAntiforgery antiforgery,
    GoogleTokenValidator tokenValidator,
    UserManager<User> userManager,
    SignInManager<User> signInManager,
    ExternalAccountLinker accountLinker,
    ApplicationDbContext dbContext) : ControllerBase
{
    // GET: api/auth/google/configuration
    [HttpGet("configuration")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Configuration()
    {
        var clientId = configuration["Authentication:Google:ClientId"];

        return Ok(new
        {
            clientId,
            csrfToken = string.IsNullOrWhiteSpace(clientId) ? null : antiforgery.GetAndStoreTokens(HttpContext).RequestToken
        });
    }

    // POST: api/auth/google
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromBody] GoogleLoginRequest request, CancellationToken cancellationToken)
    {
        var (identity, error) = await ValidateIdentityAsync(request, cancellationToken);
        if (error is not null) return error;
        return await LoginAsync(identity!, cancellationToken);
    }

    [Authorize]
    [HttpPost("link")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Link([FromBody] GoogleLoginRequest request, CancellationToken cancellationToken)
    {
        var (identity, error) = await ValidateIdentityAsync(request, cancellationToken);
        if (error is not null) return error;
        var result = await accountLinker.LinkAsync(User, "Google", identity!.Subject);
        return result.User is not null
            ? Ok(await ToResponse(result.User))
            : StatusCode(result.StatusCode, new { code = result.Code, message = result.Message });
    }

    private async Task<(GoogleIdentity? Identity, IActionResult? Error)> ValidateIdentityAsync(
        GoogleLoginRequest request, CancellationToken cancellationToken)
    {
        var clientId = configuration["Authentication:Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return (null, StatusCode(503, new { message = "Přihlášení přes Google zatím není nastavené." }));
        }

        GoogleIdentity? identity;
        try
        {
            identity = await tokenValidator.ValidateAsync(request.Credential, clientId, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or InvalidOperationException)
        {
            return (null, StatusCode(503, new { message = "Google účet nyní nelze ověřit. Zkuste to prosím později." }));
        }

        if (identity is null)
        {
            return (null, Unauthorized(new { message = "Google účet se nepodařilo ověřit. Zkuste se přihlásit znovu." }));
        }

        return (identity, null);
    }

    private async Task<IActionResult> LoginAsync(GoogleIdentity identity, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var user = await userManager.FindByLoginAsync("Google", identity.Subject);

        if (user is null)
        {
            user = await userManager.FindByEmailAsync(identity.Email);
            if (user is not null)
            {
                // Third-party email addresses must never silently link to existing accounts.
                if (!identity.AuthoritativeEmail)
                {
                    return Conflict(new { code = "account_exists", message = "Účet s tímto e-mailem již existuje. Přihlaste se původním způsobem a potom potvrďte propojení Googlu." });
                }

                var googleLogins = await userManager.GetLoginsAsync(user);
                if (googleLogins.Any(login => login.LoginProvider == "Google"))
                {
                    return Conflict(new { message = "Tento účet je propojený s jiným Google účtem. Přihlaste se pomocí hesla." });
                }
            }
            else
            {
                user = new User
                {
                    UserName = identity.Email,
                    Email = identity.Email,
                    EmailConfirmed = true,
                    FirstName = identity.FirstName,
                    LastName = identity.LastName
                };

                var created = await userManager.CreateAsync(user);
                if (!created.Succeeded)
                {
                    return BadRequest(new { message = "Účet se nepodařilo vytvořit. Zkuste se přihlásit e-mailem nebo akci opakujte." });
                }

                var role = await userManager.AddToRoleAsync(user, "User");
                if (!role.Succeeded)
                {
                    return Problem("Účtu se nepodařilo přiřadit výchozí roli.");
                }
            }

            if (!await signInManager.CanSignInAsync(user) || await userManager.IsLockedOutAsync(user)
                || await userManager.GetTwoFactorEnabledAsync(user))
            {
                return Unauthorized(new { message = "Přihlaste se pomocí e-mailu a hesla a dokončete ověření účtu." });
            }

            var linked = await userManager.AddLoginAsync(user, new UserLoginInfo("Google", identity.Subject, "Google"));
            if (!linked.Succeeded)
            {
                return Conflict(new { message = "Google účet se nepodařilo propojit. Zkuste přihlášení znovu." });
            }
        }

        // Respect Identity's lockout, sign-in restrictions and two-factor requirements.
        var signIn = await signInManager.ExternalLoginSignInAsync(
            "Google",
            identity.Subject,
            isPersistent: false);
        if (!signIn.Succeeded)
        {
            return Unauthorized(new { message = "Přihlášení není povolené. Zkuste přihlášení e-mailem a heslem." });
        }

        await transaction.CommitAsync(cancellationToken);

        return Ok(await ToResponse(user));
    }

    private async Task<object> ToResponse(User user) => new
    {
        user.Id,
        user.Email,
        user.FirstName,
        user.LastName,
        Roles = await userManager.GetRolesAsync(user)
    };
}

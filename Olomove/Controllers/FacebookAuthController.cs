using System.ComponentModel.DataAnnotations;
using System.Text.Json;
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
[Route("api/auth/facebook")]
public class FacebookAuthController(
    IConfiguration configuration,
    IAntiforgery antiforgery,
    FacebookTokenValidator tokenValidator,
    UserManager<User> userManager,
    SignInManager<User> signInManager,
    ExternalAccountLinker accountLinker,
    ApplicationDbContext dbContext) : ControllerBase
{
    // GET: api/auth/facebook/configuration
    [HttpGet("configuration")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Configuration()
    {
        var appId = configuration["Authentication:Facebook:AppId"];
        var configured = !string.IsNullOrWhiteSpace(appId)
            && !string.IsNullOrWhiteSpace(configuration["Authentication:Facebook:AppSecret"]);

        return Ok(new
        {
            appId = configured ? appId : null,
            graphApiVersion = configuration["Authentication:Facebook:GraphApiVersion"]
                ?? FacebookTokenValidator.DefaultGraphApiVersion,
            csrfToken = configured ? antiforgery.GetAndStoreTokens(HttpContext).RequestToken : null
        });
    }

    // POST: api/auth/facebook
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromBody] FacebookLoginRequest request, CancellationToken cancellationToken)
    {
        var (identity, error) = await ValidateIdentityAsync(request, cancellationToken);
        if (error is not null) return error;
        return await LoginAsync(identity!, cancellationToken);
    }

    [Authorize]
    [HttpPost("link")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Link([FromBody] FacebookLoginRequest request, CancellationToken cancellationToken)
    {
        var (identity, error) = await ValidateIdentityAsync(request, cancellationToken);
        if (error is not null) return error;
        var result = await accountLinker.LinkAsync(User, "Facebook", identity!.Subject);
        return result.User is not null
            ? Ok(await ToResponse(result.User))
            : StatusCode(result.StatusCode, new { code = result.Code, message = result.Message });
    }

    private async Task<(FacebookIdentity? Identity, IActionResult? Error)> ValidateIdentityAsync(
        FacebookLoginRequest request, CancellationToken cancellationToken)
    {
        var appId = configuration["Authentication:Facebook:AppId"];
        var appSecret = configuration["Authentication:Facebook:AppSecret"];
        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(appSecret))
            return (null, StatusCode(503, new { message = "Přihlášení přes Facebook zatím není nastavené." }));

        FacebookIdentity? identity;
        try
        {
            identity = await tokenValidator.ValidateAsync(request.Credential, appId, appSecret,
                configuration["Authentication:Facebook:GraphApiVersion"] ?? FacebookTokenValidator.DefaultGraphApiVersion,
                cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or InvalidOperationException or JsonException
            || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return (null, StatusCode(503, new { message = "Facebook účet nyní nelze ověřit. Zkuste to prosím později." }));
        }

        if (identity is null)
            return (null, Unauthorized(new { message = "Facebook účet se nepodařilo ověřit. Zkuste se přihlásit znovu." }));

        return (identity, null);
    }

    private async Task<IActionResult> LoginAsync(FacebookIdentity identity, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var user = await userManager.FindByLoginAsync("Facebook", identity.Subject);
        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(identity.Email) || !new EmailAddressAttribute().IsValid(identity.Email))
                return BadRequest(new { message = "Facebook neposkytl e-mail. Povolte jeho sdílení, nebo se zaregistrujte pomocí e-mailu a hesla." });

            // Facebook does not establish authority over an existing local account's email.
            // Never silently link a Facebook identity to an existing account.
            if (await userManager.FindByEmailAsync(identity.Email) is not null)
                return Conflict(new { code = "account_exists", message = "Účet s tímto e-mailem již existuje. Přihlaste se původním způsobem a potom potvrďte propojení Facebooku." });

            user = new User
            {
                UserName = identity.Email,
                Email = identity.Email,
                EmailConfirmed = false,
                FirstName = identity.FirstName,
                LastName = identity.LastName
            };
            var created = await userManager.CreateAsync(user);
            if (!created.Succeeded)
                return BadRequest(new { message = "Účet se nepodařilo vytvořit. Zkuste se přihlásit e-mailem nebo akci opakujte." });

            var role = await userManager.AddToRoleAsync(user, "User");
            if (!role.Succeeded)
                return Problem("Účtu se nepodařilo přiřadit výchozí roli.");

            var linked = await userManager.AddLoginAsync(user, new UserLoginInfo("Facebook", identity.Subject, "Facebook"));
            if (!linked.Succeeded)
                return Conflict(new { message = "Facebook účet se nepodařilo propojit. Zkuste přihlášení znovu." });
        }

        // Keep Identity's lockout, sign-in restrictions and two-factor checks.
        var signIn = await signInManager.ExternalLoginSignInAsync("Facebook", identity.Subject, isPersistent: false);
        if (!signIn.Succeeded)
            return Unauthorized(new { message = "Přihlášení není povolené. Použijte původní způsob přihlášení a dokončete ověření účtu." });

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

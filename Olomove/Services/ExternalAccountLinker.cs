using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Olomove.Models.Users;

namespace Olomove.Services;

public record ExternalAccountLinkResult(User? User, int StatusCode, string? Code = null, string? Message = null);

public class ExternalAccountLinker(UserManager<User> userManager, SignInManager<User> signInManager)
{
    // Both identities must be proven: the existing account by its authenticated
    // session, and the external identity by the provider's OAuth middleware.
    public async Task<ExternalAccountLinkResult> LinkAsync(ClaimsPrincipal principal, string provider, string subject)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
            return new(null, 401, "sign_in_required", "Nejdřív se přihlaste ke svému účtu.");

        if (!await signInManager.CanSignInAsync(user) || await userManager.IsLockedOutAsync(user))
            return new(null, 403, "sign_in_not_allowed", "Propojení tohoto účtu nyní není povolené.");

        var owner = await userManager.FindByLoginAsync(provider, subject);
        if (owner is not null)
        {
            return owner.Id == user.Id
                ? new(user, 200)
                : new(null, 409, "provider_in_use", "Tento externí účet je už propojený s jiným účtem Olomove.");
        }

        var logins = await userManager.GetLoginsAsync(user);
        if (logins.Any(login => login.LoginProvider == provider))
            return new(null, 409, "provider_already_linked", "S tímto účtem Olomove už je propojený jiný účet stejného poskytovatele.");

        var result = await userManager.AddLoginAsync(user, new UserLoginInfo(provider, subject, provider));
        return result.Succeeded
            ? new(user, 200)
            : new(null, 409, "link_failed", "Účet se nepodařilo propojit. Obnovte stránku a zkuste to znovu.");
    }
}

namespace Olomove.Services;

public static class ExternalLoginFlow
{
    public static string? Scheme(string provider) => provider.ToLowerInvariant() switch
    {
        "google" => "Google",
        "facebook" => "Facebook",
        _ => null
    };

    public static string? LinkIntent(string? intent) => intent is "google" or "facebook" or "accounts" ? intent : null;

    public static string Destination(IEnumerable<string> roles, string? linkIntent = null)
    {
        if (linkIntent is "google" or "facebook") return $"/link-account?provider={linkIntent}";
        if (linkIntent == "accounts") return "/link-account";
        var roleSet = roles.ToHashSet();
        if (roleSet.Contains("Admin")) return "/admin/users";
        if (roleSet.Contains("Instructor")) return "/lecturer";
        if (roleSet.Contains("Teacher")) return "/teacher";
        if (roleSet.Contains("User")) return "/profile";
        return "/";
    }
}

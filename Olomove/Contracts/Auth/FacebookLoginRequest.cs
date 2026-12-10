using System.ComponentModel.DataAnnotations;

namespace Olomove.Contracts.Auth;

public class FacebookLoginRequest
{
    [Required, StringLength(16384)]
    public required string Credential { get; init; }
}

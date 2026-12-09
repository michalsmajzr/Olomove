using System.ComponentModel.DataAnnotations;

namespace Olomove.Contracts.Auth;

public class GoogleLoginRequest
{
    [Required, StringLength(16384)]
    public required string Credential { get; init; }
}

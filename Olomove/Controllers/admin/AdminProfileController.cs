using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Olomove.Models.Users;

namespace Olomove.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/profile")]
public class AdminProfileController(UserManager<User> userManager) : ControllerBase
{
    // GET: api/admin/profile
    [HttpGet]
    public async Task<IActionResult> GetProfile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized();

        return Ok(ToResponse(user));
    }

    public class UpdateProfileRequest
    {
        [Required(ErrorMessage = "Jméno je povinné.")]
        [MaxLength(100)]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Příjmení je povinné.")]
        [MaxLength(100)]
        public string LastName { get; set; } = "";

        [Phone(ErrorMessage = "Telefonní číslo nemá platný formát.")]
        [MaxLength(30)]
        public string? PhoneNumber { get; set; }
    }

    // PUT: api/admin/profile
    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized();

        var firstName = request.FirstName?.Trim();
        var lastName = request.LastName?.Trim();
        var phoneNumber = request.PhoneNumber?.Trim();

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            return BadRequest("Jméno a příjmení jsou povinné.");

        user.FirstName = firstName;
        user.LastName = lastName;
        user.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                Message = "Profil se nepodařilo uložit.",
                Errors = result.Errors.Select(e => e.Description)
            });
        }

        return Ok(ToResponse(user));
    }

    private static object ToResponse(User user) => new
    {
        user.Id,
        user.FirstName,
        user.LastName,
        user.Email,
        user.PhoneNumber,
        user.CreatedAt
    };
}
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Olomove.Models.Users;
using Olomove.Services;

namespace Olomove.Controllers.Lecturer;

[ApiController]
[Authorize(Roles = "Instructor,Teacher,Admin")]
[Route("api/lecturer/profile")]
public class LecturerProfileController(UserManager<User> userManager) : ControllerBase
{
    // GET: api/lecturer/profile
    [HttpGet]
    public async Task<IActionResult> GetProfile()
    {
        var user = await userManager.GetUserAsync(User);

        if (user == null)
            return Unauthorized();

        return Ok(new
        {
            user.Id,
            user.FirstName,
            user.LastName,
            FullName = $"{user.FirstName} {user.LastName}",
            user.Email,
            user.PhoneNumber,
            user.AboutMe,
            user.Lessons,
            user.PublicEmail,
            user.Photo,
            user.CreatedAt
        });
    }

    public class UpdateProfileRequest
    {
        [Required(ErrorMessage = "Jméno je povinné.")]
        [MaxLength(100)]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Příjmení je povinné.")]
        [MaxLength(100)]
        public string LastName { get; set; } = "";

        [MaxLength(4000)]
        public string? AboutMe { get; set; }
        [MaxLength(2000)]
        public string? Lessons { get; set; }
        [EmailAddress, MaxLength(254)]
        public string? PublicEmail { get; set; }
        [MaxLength(2000000)]
        public string? Photo { get; set; }

        [Phone(ErrorMessage = "Telefonní číslo nemá platný formát.")]
        [MaxLength(30)]
        public string? PhoneNumber { get; set; }
    }

    // PUT: api/lecturer/profile
    [HttpPut]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateProfileRequest request)
    {
        var user = await userManager.GetUserAsync(User);

        if (user == null)
            return Unauthorized();

        var firstName = request.FirstName?.Trim();
        var lastName = request.LastName?.Trim();
        var phoneNumber = request.PhoneNumber?.Trim();

        if (string.IsNullOrWhiteSpace(firstName))
            return BadRequest("Jméno je povinné.");

        if (string.IsNullOrWhiteSpace(lastName))
            return BadRequest("Příjmení je povinné.");

        if (!string.IsNullOrEmpty(request.Photo))
        {
            if (!request.Photo.StartsWith(WebpImage.DataUrlPrefix, StringComparison.Ordinal))
                return BadRequest("Fotografie musí být ve formátu WebP.");
            try
            {
                var bytes = Convert.FromBase64String(request.Photo[WebpImage.DataUrlPrefix.Length..]);
                if (!WebpImage.IsValid(bytes, 900, 1350))
                    return BadRequest("Fotografie musí být statický WebP o rozměrech 900 × 1350 px.");
            }
            catch (FormatException) { return BadRequest("Neplatná fotografie."); }
        }
        user.AboutMe = request.AboutMe?.Trim();
        user.Lessons = request.Lessons?.Trim();
        user.PublicEmail = request.PublicEmail?.Trim();
        user.Photo = request.Photo;
        user.FirstName = firstName;
        user.LastName = lastName;
        user.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber)
            ? null
            : phoneNumber;

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                Message = "Profil se nepodařilo uložit.",
                Errors = result.Errors.Select(e => e.Description)
            });
        }

        return Ok(new
        {
            Message = "Profil byl úspěšně aktualizován.",
            user.Id,
            user.FirstName,
            user.LastName,
            FullName = $"{user.FirstName} {user.LastName}",
            user.Email,
            user.PhoneNumber,
            user.AboutMe,
            user.Lessons,
            user.PublicEmail,
            user.Photo,
            user.CreatedAt
        });
    }
}

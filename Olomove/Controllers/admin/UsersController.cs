using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Data;
using Olomove.Models.Payments;
using Olomove.Models.Users;

namespace Olomove.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/users")]
public class UsersController(
    UserManager<User> userManager,
    ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        var users = await userManager.Users
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .Select(user => new
            {
                user.Id,
                user.FirstName,
                user.LastName,
                user.Email,
                user.Credit
            })
            .ToListAsync();

        var response = new List<object>();

        foreach (var user in users)
        {
            var identityUser = await userManager.FindByIdAsync(user.Id.ToString());
            IList<string> roles = identityUser is null
                ? []
                : await userManager.GetRolesAsync(identityUser);

            response.Add(new
            {
                user.Id,
                Name = $"{user.FirstName} {user.LastName}".Trim(),
                user.Email,
                Role = roles.FirstOrDefault() ?? "User",
                user.Credit
            });
        }

        return Ok(response);
    }


    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == id.ToString())
        {
            return BadRequest("Nelze smazat.");
        }

        var user = await userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound("Uživatel nebyl nalezen.");

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Contains("Admin"))
            return BadRequest("Nelze smazat administrátora.");

        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest("Uživatele se nepodařilo smazat.");
        }

        return NoContent();
    }

    public class ChangeRoleRequest
    {
        public required string Role { get; set; }
    }

    [HttpPut("{id:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid id, [FromBody] ChangeRoleRequest request)
    {
        if (request.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Roli Administrátor nelze takto přiřadit.");
        }

        if (!request.Role.Equals("Instructor", StringComparison.OrdinalIgnoreCase)
            && !request.Role.Equals("Teacher", StringComparison.OrdinalIgnoreCase)
            && !request.Role.Equals("User", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Povolené role jsou pouze 'Instructor', 'Teacher' a 'User'.");
        }

        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == id.ToString())
        {
            return BadRequest("Nemůžete změnit roli sami sobě.");
        }

        var user = await userManager.FindByIdAsync(id.ToString());
        if (user == null)
        {
            return NotFound("Uživatel nebyl nalezen.");
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Contains("Admin"))
        {
            return BadRequest("Nelze změnit roli jinému administrátorovi.");
        }

        if (currentRoles.Any())
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                return BadRequest("Nepodařilo se odebrat stávající roli uživatele.");
            }
        }

        var addResult = await userManager.AddToRoleAsync(user, request.Role);
        if (!addResult.Succeeded)
        {
            if (currentRoles.Any())
            {
                await userManager.AddToRolesAsync(user, currentRoles);
            }
            return BadRequest($"Role '{request.Role}' neexistuje nebo se ji nepodařilo přiřadit.");
        }

        var isInstructor = request.Role.Equals("Instructor", StringComparison.OrdinalIgnoreCase)
                           || request.Role.Equals("Teacher", StringComparison.OrdinalIgnoreCase);

        if (!isInstructor)
        {
            var courseInstructorLinks = await dbContext.CourseInstructors
                .Where(link => link.InstructorId == id)
                .ToListAsync();

            if (courseInstructorLinks.Count > 0)
            {
                dbContext.CourseInstructors.RemoveRange(courseInstructorLinks);
                await dbContext.SaveChangesAsync();
            }
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/adjust-credit")]
    public async Task<IActionResult> AdjustCredit(Guid id, [FromBody] AdjustCreditRequest request)
    {
        if (request.Amount == 0)
        {
            return BadRequest("Částka nesmí být nulová.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var user = await dbContext.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound("Uživatel nebyl nalezen.");
        }

        if (!await userManager.IsInRoleAsync(user, "User"))
        {
            return BadRequest("Kredit lze upravovat pouze uživatelům.");
        }

        var updatedCredit = user.Credit + request.Amount;
        if (updatedCredit < 0)
        {
            return BadRequest("Uživatel nemůže mít záporný kredit.");
        }

        var adminIdClaim = userManager.GetUserId(User);
        Guid? adminUserId = Guid.TryParse(adminIdClaim, out var parsedAdminId)
            ? parsedAdminId
            : null;

        user.Credit = updatedCredit;

        var adjustment = new CreditAdjustment
        {
            UserId = user.Id,
            AdminUserId = adminUserId,
            Amount = decimal.Round(request.Amount, 2),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()
        };

        dbContext.CreditAdjustments.Add(adjustment);
        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new { user.Credit });
    }

    public class AdjustCreditRequest
    {
        public decimal Amount { get; set; }
        public string? Note { get; set; }
    }
}

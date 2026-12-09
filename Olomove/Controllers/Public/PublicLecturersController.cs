using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Constants;
using Olomove.Data;

namespace Olomove.Controllers.Public;

[ApiController]
[Route("api/lecturers")]
public class PublicLecturersController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetLecturers()
    {
        var lecturers = await dbContext.Users
            .AsNoTracking()
            .Where(user => dbContext.UserRoles.Any(userRole =>
                userRole.UserId == user.Id
                && dbContext.Roles.Any(role =>
                    role.Id == userRole.RoleId && role.Name == UserRoles.Instructor)))
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .Select(user => new
            {
                user.Id,
                Name = (user.FirstName + " " + user.LastName).Trim(),
                user.AboutMe,
                user.Lessons,
                Email = user.PublicEmail,
                user.PhoneNumber,
                user.Photo
            })
            .ToListAsync();

        return Ok(lecturers);
    }
}

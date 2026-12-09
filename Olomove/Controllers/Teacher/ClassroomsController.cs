using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Constants;
using Olomove.Contracts.Teacher;
using Olomove.Data;
using Olomove.Models.Users;

namespace Olomove.Controllers.Teacher;

[ApiController]
[Authorize(Roles = UserRoles.Teacher)]
[Route("api/teacher/classrooms")]
public class ClassroomsController(
    ApplicationDbContext dbContext,
    UserManager<User> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetClassrooms()
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var teacherId))
        {
            return Unauthorized();
        }

        var classrooms = await dbContext.Classrooms
            .AsNoTracking()
            .Where(classroom => classroom.TeacherId == teacherId)
            .OrderBy(classroom => classroom.Name)
            .Select(classroom => new
            {
                classroom.Id,
                classroom.Name,
                classroom.ClassTeacherName,
                classroom.Note,
                StudentCount = classroom.Students.Count
            })
            .ToListAsync();

        return Ok(classrooms);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetClassroom(Guid id)
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var teacherId))
        {
            return Unauthorized();
        }

        var classroom = await dbContext.Classrooms
            .AsNoTracking()
            .Where(classroom => classroom.Id == id && classroom.TeacherId == teacherId)
            .Select(classroom => new
            {
                classroom.Id,
                classroom.Name,
                classroom.ClassTeacherName,
                classroom.Note
            })
            .FirstOrDefaultAsync();

        return classroom is null
            ? NotFound()
            : Ok(classroom);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateClassroom(Guid id, CreateClassroomRequest request)
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var teacherId))
        {
            return Unauthorized();
        }

        var classroom = await dbContext.Classrooms
            .SingleOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);
        if (classroom is null)
        {
            return NotFound();
        }

        classroom.Name = request.Name.Trim();
        classroom.ClassTeacherName = string.IsNullOrWhiteSpace(request.ClassTeacherName)
            ? null
            : request.ClassTeacherName.Trim();
        classroom.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteClassroom(Guid id)
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var teacherId))
        {
            return Unauthorized();
        }

        var classroom = await dbContext.Classrooms
            .SingleOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);
        if (classroom is null)
        {
            return NotFound();
        }

        dbContext.Classrooms.Remove(classroom);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost]
    public async Task<IActionResult> CreateClassroom(CreateClassroomRequest request)
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var teacherId))
        {
            return Unauthorized();
        }

        var classroom = new Classroom
        {
            Name = request.Name.Trim(),
            ClassTeacherName = string.IsNullOrWhiteSpace(request.ClassTeacherName)
                ? null
                : request.ClassTeacherName.Trim(),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            TeacherId = teacherId
        };

        dbContext.Classrooms.Add(classroom);
        await dbContext.SaveChangesAsync();

        return CreatedAtAction(nameof(GetClassroom), new { id = classroom.Id }, new
        {
            classroom.Id,
            classroom.Name,
            classroom.ClassTeacherName,
            classroom.Note
        });
    }
}

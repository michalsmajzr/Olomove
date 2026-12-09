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

        if (classroom is null) return NotFound();

        var courses = await dbContext.Students
            .AsNoTracking()
            .Where(s => s.ClassroomId == id && s.TeacherId == teacherId && s.CourseId != null)
            .GroupBy(s => new { Id = s.CourseId!.Value, s.Course!.Name })
            .Select(group => new { group.Key.Id, group.Key.Name, StudentCount = group.Count() })
            .OrderBy(course => course.Name)
            .ToListAsync();

        return Ok(new { classroom.Id, classroom.Name, classroom.ClassTeacherName, classroom.Note, Courses = courses });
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

    [HttpPost("{id:guid}/enroll")]
    public async Task<IActionResult> EnrollClassroom(Guid id, EnrollClassroomRequest request)
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var teacherId))
        {
            return Unauthorized();
        }

        if (!await dbContext.Classrooms.AnyAsync(c => c.Id == id && c.TeacherId == teacherId))
        {
            return NotFound();
        }

        if (!await dbContext.Courses.AnyAsync(c => c.Id == request.CourseId && c.CourseType == "school"))
        {
            ModelState.AddModelError(nameof(request.CourseId), "Vyberte existující školní kurz.");
            return ValidationProblem(ModelState);
        }

        var students = await dbContext.Students
            .Where(s => s.ClassroomId == id && s.TeacherId == teacherId)
            .ToListAsync();
        if (students.Count == 0)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Třída nemá žádné žáky k přihlášení.");
        }

        var updatedCount = 0;
        var now = DateTimeOffset.UtcNow;
        foreach (var student in students)
        {
            if (student.CourseId == request.CourseId) continue;
            student.CourseId = request.CourseId;
            student.UpdatedAt = now;
            updatedCount++;
        }

        await dbContext.SaveChangesAsync();
        return Ok(new { StudentCount = students.Count, UpdatedCount = updatedCount });
    }

    [HttpDelete("{id:guid}/courses/{courseId:guid}")]
    public async Task<IActionResult> UnenrollClassroom(Guid id, Guid courseId)
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var teacherId))
        {
            return Unauthorized();
        }

        if (!await dbContext.Classrooms.AnyAsync(c => c.Id == id && c.TeacherId == teacherId))
        {
            return NotFound();
        }

        var students = await dbContext.Students
            .Where(s => s.ClassroomId == id && s.TeacherId == teacherId && s.CourseId == courseId)
            .ToListAsync();
        var now = DateTimeOffset.UtcNow;
        foreach (var student in students)
        {
            student.CourseId = null;
            student.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync();
        return Ok(new { StudentCount = students.Count });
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

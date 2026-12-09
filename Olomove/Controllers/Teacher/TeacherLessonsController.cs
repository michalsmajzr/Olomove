using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Data;
using Olomove.Models.Users;

namespace Olomove.Controllers.Teacher;

[ApiController]
[Authorize(Roles = "Teacher")]
[Route("api/teacher/lessons")]
public class TeacherLessonsController(
    ApplicationDbContext dbContext,
    UserManager<User> userManager) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var teacherId))
        {
            return Unauthorized();
        }

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "Europe/Prague").DateTime);

        var courses = dbContext.Courses
            .AsNoTracking()
            .Where(c => c.CourseType == "school" && c.Students.Any(s => s.TeacherId == teacherId));

        return Ok(new
        {
            TotalCourses = await courses.CountAsync(),
            ActiveCourses = await courses.CountAsync(c => c.StartDate <= today && c.EndDate >= today),
            Students = await dbContext.Students.CountAsync(s => s.TeacherId == teacherId)
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetLessons(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to)
    {
        if (from == default || to == default)
        {
            return BadRequest("Je nutné zadat období od a do.");
        }

        if (from > to)
        {
            return BadRequest("Datum od nesmí být větší než datum do.");
        }

        if (to.DayNumber - from.DayNumber > 366)
        {
            return BadRequest("Maximální rozsah je 366 dní.");
        }

        var userId = userManager.GetUserId(User);

        if (!Guid.TryParse(userId, out var teacherId))
        {
            return Unauthorized();
        }

        var courses = await dbContext.Courses
            .AsNoTracking()
            .Where(c =>
                c.CourseType == "school" && c.Students.Any(s => s.TeacherId == teacherId)
                && c.StartDate <= to
                && c.EndDate >= from
            )
            .Include(c => c.Sessions)
                .ThenInclude(s => s.Room)
            .ToListAsync();

        var lessons = courses
            .SelectMany(course =>
                course.Sessions.SelectMany(session =>
                    Enumerable.Range(
                        0,
                        to.DayNumber - from.DayNumber + 1
                    )
                    .Select(offset => from.AddDays(offset))
                    .Where(date =>
                        date >= course.StartDate &&
                        date <= course.EndDate &&
                        (int)session.Weekday ==
                            ((int)date.DayOfWeek + 6) % 7
                    )
                    .Select(date => new
                    {
                        Id = $"{session.Id}-{date:yyyyMMdd}",
                        SessionId = session.Id,
                        CourseId = course.Id,
                        CourseName = course.Name,
                        Date = date,
                        StartsAt = session.StartsAt,
                        EndsAt = session.EndsAt,
                        Room = session.Room?.Name
                    })
                )
            )
            .OrderBy(x => x.Date)
            .ThenBy(x => x.StartsAt)
            .ThenBy(x => x.CourseName)
            .ToList();

        return Ok(lessons);
    }
}

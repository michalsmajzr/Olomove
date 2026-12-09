using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Data;
using Olomove.Models.Payments;
using Olomove.Models.Users;

namespace Olomove.Controllers.Teacher;

[ApiController]
[Authorize(Roles = "Teacher")]
[Route("api/teacher/credit")]
public class TeacherCreditController(
    ApplicationDbContext dbContext,
    UserManager<User> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var id))
        {
            return Unauthorized();
        }

        var credit = await dbContext.Users
            .Where(u => u.Id == id)
            .Select(u => u.Credit)
            .SingleAsync();

        var courses = await dbContext.Courses
            .AsNoTracking()
            .Where(c => c.CourseType == "school" && c.Students.Any(s => s.TeacherId == id))
            .OrderBy(c => c.StartDate)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Price,
                c.StartDate,
                c.EndDate,
                StudentCount = c.Students.Count(s => s.TeacherId == id),
                Payment = dbContext.SchoolCoursePayments
                    .Where(p => p.CourseId == c.Id)
                    .Select(p => new { p.Amount, p.CreatedAt })
                    .FirstOrDefault()
            })
            .ToListAsync();

        return Ok(new { Credit = credit, Courses = courses });
    }

    public record PayRequest(decimal ExpectedPrice);

    [HttpPost("courses/{courseId:guid}/pay")]
    public async Task<IActionResult> Pay(Guid courseId, PayRequest request)
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var id))
        {
            return Unauthorized();
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var course = await dbContext.Courses
            .AsNoTracking()
            .SingleOrDefaultAsync(c =>
                c.Id == courseId
                && c.CourseType == "school"
                && c.Students.Any(s => s.TeacherId == id));
        if (course is null)
        {
            return NotFound();
        }

        if (await dbContext.SchoolCoursePayments.AnyAsync(p => p.CourseId == courseId))
        {
            return Conflict(new { detail = "Kurz už byl uhrazen." });
        }

        if (course.Price <= 0 || course.Price != request.ExpectedPrice)
        {
            return Conflict(new { detail = "Cena kurzu se změnila nebo není platná. Obnovte přehled." });
        }

        try
        {
            var updated = await dbContext.Users
                .Where(u => u.Id == id && u.Credit >= course.Price)
                .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.Credit, u => u.Credit - course.Price));
            if (updated != 1)
            {
                return BadRequest(new { detail = "Nemáte dostatek kreditů. Nejprve si dobijte kredit." });
            }

            dbContext.SchoolCoursePayments.Add(new SchoolCoursePayment
            {
                CourseId = courseId,
                UserId = id,
                Amount = course.Price
            });
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { detail = "Celý kurz byl uhrazen." });
        }
        catch (Exception ex) when (ex is DbUpdateException || ex is Npgsql.PostgresException { SqlState: "40001" })
        {
            await transaction.RollbackAsync();

            return Conflict(new { detail = "Platbu se nepodařilo dokončit. Obnovte přehled a zkontrolujte stav kurzu." });
        }
    }
}
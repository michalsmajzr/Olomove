using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Olomove.Data;
using Olomove.Models.Courses;
using Olomove.Models.Courses.Enums;
using Olomove.Models.Users;

namespace Olomove.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/courses/{courseId:guid}/participants")]
public class CourseParticipantsController(ApplicationDbContext db, UserManager<User> userManager) : ControllerBase
{
    public record Participant(Guid Id, string PersonType, string Name, string? Email,
        string? DanceRole, Guid? EnrollmentId = null, string? RegisteredWith = null);
    public record AddRequest(Guid UserId, string? DanceRole);

    [HttpGet]
    public async Task<IActionResult> Get(Guid courseId)
    {
        var course = await db.Courses.AsNoTracking().Where(c => c.Id == courseId)
            .Select(c => new
            {
                c.Capacity, c.BalancedRoles,
                Instructors = c.CourseInstructors.Select(i => new
                {
                    i.InstructorId,
                    Name = i.Instructor!.FirstName + " " + i.Instructor.LastName,
                    i.Instructor.Email
                }).ToList()
            }).FirstOrDefaultAsync();
        if (course is null) return NotFound();

        var enrollments = await db.CourseEnrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId && e.Status == CourseEnrollmentStatus.Registered)
            .Include(e => e.User).Include(e => e.SavedPartner).ToListAsync();
        var participants = new List<Participant>();
        foreach (var e in enrollments)
        {
            var userName = $"{e.User.FirstName} {e.User.LastName}".Trim();
            var partnerName = e.SavedPartner is null ? null
                : $"{e.SavedPartner.FirstName} {e.SavedPartner.LastName}".Trim();
            participants.Add(new(e.UserId, "User", userName, e.User.Email,
                e.DanceRole?.ToString(), e.Id, partnerName));
            if (e.SavedPartner is not null)
                participants.Add(new(e.SavedPartner.Id, "Partner", partnerName!, e.SavedPartner.Email,
                    e.PartnerDanceRole?.ToString(), e.Id, userName));
        }
        var students = await db.Students.AsNoTracking().Where(s => s.CourseId == courseId).ToListAsync();
        participants.AddRange(students.Select(s => new Participant(s.Id, "Student",
            $"{s.FirstName} {s.LastName}".Trim(), null, s.DanceRole)));
        return Ok(new
        {
            course.Capacity, course.BalancedRoles, course.Instructors,
            Participants = participants.OrderBy(p => p.Name),
            TotalCount = participants.Count
        });
    }

    [HttpPost]
    public async Task<IActionResult> Add(Guid courseId, AddRequest request)
    {
        return await Mutate(async () =>
        {
            var course = await db.Courses.FindAsync(courseId);
            if (course is null) return NotFound();
            var user = await userManager.FindByIdAsync(request.UserId.ToString());
            if (user is null || !await userManager.IsInRoleAsync(user, "User"))
                return BadRequest("Vyberte uživatele s rolí klienta.");

            DanceRole? role = null;
            if (course.BalancedRoles)
            {
                if (!Enum.TryParse<DanceRole>(request.DanceRole, true, out var parsed)
                    || !Enum.IsDefined(parsed))
                    return BadRequest("Vyberte taneční roli Leader nebo Follower.");
                role = parsed;
            }

            var existing = await db.CourseEnrollments.FirstOrDefaultAsync(e =>
                e.CourseId == courseId && e.UserId == request.UserId);
            if (existing is not null && existing.Status != CourseEnrollmentStatus.Cancelled)
                return Conflict("Uživatel už je přihlášen nebo je na čekací listině.");

            var active = await db.CourseEnrollments.AsNoTracking()
                .Where(e => e.CourseId == courseId && e.Status == CourseEnrollmentStatus.Registered)
                .Select(e => new { e.SavedPartnerId, e.DanceRole, e.PartnerDanceRole }).ToListAsync();
            var students = await db.Students.AsNoTracking().Where(s => s.CourseId == courseId)
                .Select(s => s.DanceRole).ToListAsync();
            var occupied = active.Count + active.Count(e => e.SavedPartnerId.HasValue) + students.Count;
            if (occupied >= course.Capacity) return Conflict("Kapacita kurzu je naplněna.");
            if (role.HasValue)
            {
                var roleCount = active.Count(e => e.DanceRole == role)
                    + active.Count(e => e.SavedPartnerId.HasValue && e.PartnerDanceRole == role)
                    + students.Count(r => string.Equals(r, role.ToString(), StringComparison.OrdinalIgnoreCase));
                if (roleCount >= course.Capacity / 2)
                    return Conflict("Kapacita vybrané taneční role je naplněna.");
            }

            // Administrativní změna účasti neprovádí platbu ani refundaci.
            var enrollment = existing ?? new CourseEnrollment { CourseId = courseId, UserId = request.UserId };
            enrollment.Status = CourseEnrollmentStatus.Registered;
            enrollment.DanceRole = role;
            enrollment.Rotation = true;
            enrollment.SavedPartnerId = null;
            enrollment.PartnerDanceRole = null;
            enrollment.PartnerRotation = null;
            enrollment.PaidCredits = 0;
            enrollment.CreatedAt = DateTimeOffset.UtcNow;
            if (existing is null) db.CourseEnrollments.Add(enrollment);
            return NoContent();
        });
    }

    [HttpDelete("{personType}/{participantId:guid}")]
    public async Task<IActionResult> Remove(Guid courseId, string personType, Guid participantId,
        [FromQuery] Guid? enrollmentId)
    {
        return await Mutate(async () =>
        {
            if (personType == "Student")
            {
                var student = await db.Students.FirstOrDefaultAsync(s => s.Id == participantId && s.CourseId == courseId);
                if (student is null) return NotFound();
                student.CourseId = null;
                student.UpdatedAt = DateTimeOffset.UtcNow;
                return NoContent();
            }
            if (personType is not ("User" or "Partner")) return BadRequest();
            var enrollment = await db.CourseEnrollments.FirstOrDefaultAsync(e => e.Id == enrollmentId
                && e.CourseId == courseId && e.Status == CourseEnrollmentStatus.Registered
                && (personType == "User" ? e.UserId == participantId : e.SavedPartnerId == participantId));
            if (enrollment is null) return NotFound();
            if (personType == "User")
            {
                // Přihláška zahrnuje také případného partnera.
                enrollment.Status = CourseEnrollmentStatus.Cancelled;
            }
            else
            {
                enrollment.SavedPartnerId = null;
                enrollment.PartnerDanceRole = null;
                enrollment.PartnerRotation = null;
            }
            return NoContent();
        });
    }

    private async Task<IActionResult> Mutate(Func<Task<IActionResult>> action)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var result = await action();
            if (result is NoContentResult)
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            return result;
        }
        catch (DbUpdateException)
        {
            return Conflict("Změnu se nepodařilo uložit. Obnovte seznam a zkuste to znovu.");
        }
        catch (PostgresException ex) when (ex.SqlState is "40001" or "40P01")
        {
            return Conflict("Účastníci byli mezitím změněni. Obnovte seznam a zkuste to znovu.");
        }
    }
}

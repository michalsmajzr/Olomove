using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Data;
using Olomove.Models;
using Olomove.Models.Users;
using System.Security.Claims;
using System.Text.Json;

namespace Olomove.Controllers.Teacher;

[ApiController]
[Authorize]
[Route("api/teacher")]
public class TeacherController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TeacherController(ApplicationDbContext context)
    {
        _context = context;
    }

    private Guid GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            throw new UnauthorizedAccessException("Nepodařilo se určit ID přihlášeného uživatele.");
        }

        return userId;
    }

    public record CreateClassRequest(
        string Name,
        string? TeacherName,
        string? Note,
        Guid? CourseId
    );

    public record UpdateClassRequest(
        string Name,
        string? TeacherName,
        string? Note,
        Guid? CourseId
    );

    [HttpGet("classes")]
    public async Task<IActionResult> GetClasses()
    {
        var teacherId = GetCurrentUserId();

        var classes = await _context.SchoolClasses
            .Where(s => s.TeacherId == teacherId || _context.Students.Any(st => st.SchoolClassId == s.Id))
            .OrderBy(s => s.Name)
            .Select(s => new
            {
                id = s.Id,
                name = s.Name,
                teacherName = s.TeacherName,
                note = s.Note,
                courseId = s.CourseId,
                courseName = s.Course != null ? s.Course.Name : null,
                studentCount = _context.Students.Count(st => st.SchoolClassId == s.Id)
            })
            .ToListAsync();

        return Ok(classes);
    }

    [HttpPost("classes")]
    public async Task<IActionResult> CreateClass([FromBody] CreateClassRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Název třídy je povinný." });
        }

        var teacherId = GetCurrentUserId();
        var trimmedName = request.Name.Trim();

        var exists = await _context.SchoolClasses.AnyAsync(s =>
            s.TeacherId == teacherId &&
            s.Name.ToLower() == trimmedName.ToLower());

        if (exists)
        {
            return BadRequest(new { message = "Třída s tímto názvem už existuje." });
        }

        if (request.CourseId.HasValue)
        {
            var courseExists = await _context.Courses.AnyAsync(c => c.Id == request.CourseId.Value);
            if (!courseExists)
            {
                return BadRequest(new { message = "Vybraný kurz neexistuje." });
            }
        }

        var schoolClass = new SchoolClass
        {
            Id = Guid.NewGuid(),
            Name = trimmedName,
            TeacherName = string.IsNullOrWhiteSpace(request.TeacherName) ? null : request.TeacherName.Trim(),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            TeacherId = teacherId,
            CourseId = request.CourseId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.SchoolClasses.Add(schoolClass);
        await _context.SaveChangesAsync();

        var courseName = request.CourseId.HasValue
            ? await _context.Courses.Where(c => c.Id == request.CourseId.Value).Select(c => c.Name).FirstOrDefaultAsync()
            : null;

        return Ok(new
        {
            id = schoolClass.Id,
            name = schoolClass.Name,
            teacherName = schoolClass.TeacherName,
            note = schoolClass.Note,
            courseId = schoolClass.CourseId,
            courseName,
            studentCount = 0
        });
    }

    [HttpPut("classes/{id:guid}")]
    public async Task<IActionResult> UpdateClass(Guid id, [FromBody] UpdateClassRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Název třídy je povinný." });
        }

        var teacherId = GetCurrentUserId();
        var schoolClass = await _context.SchoolClasses
            .FirstOrDefaultAsync(s => s.Id == id && s.TeacherId == teacherId);

        if (schoolClass == null)
        {
            return NotFound(new { message = "Třída nebyla nalezena." });
        }

        var trimmedName = request.Name.Trim();
        var duplicate = await _context.SchoolClasses.AnyAsync(s =>
            s.Id != id &&
            s.TeacherId == teacherId &&
            s.Name.ToLower() == trimmedName.ToLower());

        if (duplicate)
        {
            return BadRequest(new { message = "Třída s tímto názvem už existuje." });
        }

        if (request.CourseId.HasValue)
        {
            var courseExists = await _context.Courses.AnyAsync(c => c.Id == request.CourseId.Value);
            if (!courseExists)
            {
                return BadRequest(new { message = "Vybraný kurz neexistuje." });
            }
        }

        schoolClass.Name = trimmedName;
        schoolClass.TeacherName = string.IsNullOrWhiteSpace(request.TeacherName) ? null : request.TeacherName.Trim();
        schoolClass.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        schoolClass.CourseId = request.CourseId;

        await _context.SaveChangesAsync();

        var studentCount = await _context.Students.CountAsync(st => st.SchoolClassId == id);
        var courseName = schoolClass.CourseId.HasValue
            ? await _context.Courses.Where(c => c.Id == schoolClass.CourseId.Value).Select(c => c.Name).FirstOrDefaultAsync()
            : null;

        return Ok(new
        {
            id = schoolClass.Id,
            name = schoolClass.Name,
            teacherName = schoolClass.TeacherName,
            note = schoolClass.Note,
            courseId = schoolClass.CourseId,
            courseName,
            studentCount
        });
    }

    [HttpDelete("classes/{id:guid}")]
    public async Task<IActionResult> DeleteClass(Guid id)
    {
        var teacherId = GetCurrentUserId();
        var schoolClass = await _context.SchoolClasses
            .FirstOrDefaultAsync(s => s.Id == id && s.TeacherId == teacherId);

        if (schoolClass == null)
        {
            return NotFound(new { message = "Třída nebyla nalezena." });
        }

        var studentsInClass = await _context.Students
            .Where(st => st.SchoolClassId == id)
            .ToListAsync();

        foreach (var student in studentsInClass)
        {
            student.SchoolClassId = null;
        }

        _context.SchoolClasses.Remove(schoolClass);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("students")]
    public async Task<IActionResult> GetStudents()
    {
        var students = await _context.Students
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .Select(s => new
            {
                id = s.Id,
                firstName = s.FirstName,
                lastName = s.LastName,
                dateOfBirth = s.DateOfBirth,
                phoneNumber = s.PhoneNumber ?? "",
                guardianName = s.GuardianName ?? "",
                guardianEmail = s.GuardianEmail ?? "",
                guardianPhone = s.GuardianPhone ?? "",
                schoolClassId = s.SchoolClassId,
                schoolClassName = s.SchoolClass != null ? s.SchoolClass.Name : "",
                courseId = s.CourseId,
                courseName = s.Course != null ? s.Course.Name : "",
                danceRole = s.DanceRole ?? "",
                rotation = s.Rotation,
                note = s.Note ?? ""
            })
            .ToListAsync();

        return Ok(students);
    }

    private static string? GetStringIgnoreCase(JsonElement root, params string[] names)
    {
        foreach (var prop in root.EnumerateObject())
        {
            foreach (var name in names)
            {
                if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    if (prop.Value.ValueKind == JsonValueKind.String)
                    {
                        var val = prop.Value.GetString()?.Trim();
                        if (!string.IsNullOrEmpty(val)) return val;
                    }
                    else if (prop.Value.ValueKind == JsonValueKind.Number ||
                             prop.Value.ValueKind == JsonValueKind.True ||
                             prop.Value.ValueKind == JsonValueKind.False)
                    {
                        return prop.Value.ToString();
                    }
                }
            }
        }
        return null;
    }

    private static Guid? GetGuidIgnoreCase(JsonElement root, params string[] names)
    {
        var raw = GetStringIgnoreCase(root, names);
        if (!string.IsNullOrWhiteSpace(raw) && Guid.TryParse(raw, out var guid) && guid != Guid.Empty)
        {
            return guid;
        }
        return null;
    }

    private static bool GetBoolIgnoreCase(JsonElement root, params string[] names)
    {
        foreach (var prop in root.EnumerateObject())
        {
            foreach (var name in names)
            {
                if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    if (prop.Value.ValueKind == JsonValueKind.True) return true;
                    if (prop.Value.ValueKind == JsonValueKind.False) return false;
                    if (prop.Value.ValueKind == JsonValueKind.String &&
                        bool.TryParse(prop.Value.GetString(), out var b))
                    {
                        return b;
                    }
                }
            }
        }
        return false;
    }

    private static DateOnly? GetDateOnlyIgnoreCase(JsonElement root, params string[] names)
    {
        var raw = GetStringIgnoreCase(root, names);
        if (!string.IsNullOrWhiteSpace(raw) && DateOnly.TryParse(raw, out var d))
        {
            return d;
        }
        return null;
    }

    [HttpPut("students/{id:guid}/assign-class")]
    public async Task<IActionResult> AssignStudentClass(Guid id, [FromBody] JsonElement body)
    {
        try
        {
            if (body.ValueKind != JsonValueKind.Object)
            {
                return BadRequest(new { message = "Neplatný formát požadavku." });
            }

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.Id == id);

            if (student == null)
            {
                return NotFound(new { message = "Žák nebyl nalezen." });
            }

            var schoolClassId = GetGuidIgnoreCase(body, "schoolClassId", "SchoolClassId", "classId", "ClassId");
            string schoolClassName = "";

            if (schoolClassId.HasValue)
            {
                var schoolClass = await _context.SchoolClasses
                    .FirstOrDefaultAsync(sc => sc.Id == schoolClassId.Value);

                if (schoolClass == null)
                {
                    return BadRequest(new { message = "Vybraná třída neexistuje." });
                }

                student.SchoolClassId = schoolClass.Id;
                schoolClassName = schoolClass.Name;
            }
            else
            {
                student.SchoolClassId = null;
            }

            var requestedCourseId = GetGuidIgnoreCase(body, "courseId", "CourseId");
            if (requestedCourseId.HasValue)
            {
                var courseExists = await _context.Courses.AnyAsync(c => c.Id == requestedCourseId.Value);
                if (courseExists)
                {
                    student.CourseId = requestedCourseId.Value;
                }
            }

            var note = GetStringIgnoreCase(body, "note", "Note");
            if (note != null)
            {
                student.Note = note;
            }

            student.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            var courseName = await _context.Courses
                .Where(c => c.Id == student.CourseId)
                .Select(c => c.Name)
                .FirstOrDefaultAsync() ?? "";

            return Ok(new
            {
                id = student.Id,
                firstName = student.FirstName,
                lastName = student.LastName,
                dateOfBirth = student.DateOfBirth,
                phoneNumber = student.PhoneNumber ?? "",
                guardianName = student.GuardianName ?? "",
                guardianEmail = student.GuardianEmail ?? "",
                guardianPhone = student.GuardianPhone ?? "",
                schoolClassId = student.SchoolClassId,
                schoolClassName,
                courseId = student.CourseId,
                courseName,
                danceRole = student.DanceRole ?? "",
                rotation = student.Rotation,
                note = student.Note ?? ""
            });
        }
        catch (Exception ex)
        {
            var detail = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new { message = $"Chyba při přiřazování žáka: {detail}" });
        }
    }

    [HttpPost("students")]
    public async Task<IActionResult> CreateStudent([FromBody] JsonElement body)
    {
        try
        {
            if (body.ValueKind != JsonValueKind.Object)
            {
                return BadRequest(new { message = "Neplatný formát požadavku (očekáván JSON objekt)." });
            }

            var firstName = GetStringIgnoreCase(body, "firstName", "FirstName");
            var lastName = GetStringIgnoreCase(body, "lastName", "LastName");
            var fullName = GetStringIgnoreCase(body, "fullName", "FullName", "name", "Name");

            if (string.IsNullOrWhiteSpace(firstName) && !string.IsNullOrWhiteSpace(fullName))
            {
                var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                firstName = parts.FirstOrDefault();
                lastName = parts.Length > 1 ? string.Join(' ', parts.Skip(1)) : "-";
            }

            if (string.IsNullOrWhiteSpace(firstName))
            {
                return BadRequest(new { message = "Jméno žáka je povinné." });
            }

            lastName = string.IsNullOrWhiteSpace(lastName) ? "-" : lastName;

            var phoneNumber = GetStringIgnoreCase(body, "phoneNumber", "PhoneNumber");
            var guardianName = GetStringIgnoreCase(body, "guardianName", "GuardianName");
            var guardianEmail = GetStringIgnoreCase(body, "guardianEmail", "GuardianEmail", "contact2", "Contact2");
            var guardianPhone = GetStringIgnoreCase(body, "guardianPhone", "GuardianPhone", "contact1", "Contact1") ?? phoneNumber;
            var note = GetStringIgnoreCase(body, "note", "Note");
            var danceRole = GetStringIgnoreCase(body, "danceRole", "DanceRole");
            var rotation = GetBoolIgnoreCase(body, "rotation", "Rotation");
            var dateOfBirth = GetDateOnlyIgnoreCase(body, "dateOfBirth", "DateOfBirth");

            var teacherId = GetCurrentUserId();

            var schoolClassId = GetGuidIgnoreCase(body, "schoolClassId", "SchoolClassId", "classId", "ClassId");
            if (schoolClassId.HasValue)
            {
                var classExists = await _context.SchoolClasses.AnyAsync(sc => sc.Id == schoolClassId.Value);
                if (!classExists)
                {
                    return BadRequest(new { message = "Vybraná třída v databázi neexistuje." });
                }
            }

            var requestedCourseId = GetGuidIgnoreCase(body, "courseId", "CourseId");
            Guid courseId;
            string courseName = "";

            if (requestedCourseId.HasValue)
            {
                var course = await _context.Courses
                    .Where(c => c.Id == requestedCourseId.Value)
                    .Select(c => new { c.Id, c.Name })
                    .FirstOrDefaultAsync();

                if (course == null)
                {
                    return BadRequest(new { message = "Vybraný kurz v databázi neexistuje." });
                }
                courseId = course.Id;
                courseName = course.Name;
            }
            else
            {
                var fallbackCourse = await _context.Courses
                    .OrderBy(c => c.CreatedAt)
                    .Select(c => new { c.Id, c.Name })
                    .FirstOrDefaultAsync();

                if (fallbackCourse == null)
                {
                    return BadRequest(new { message = "V databázi není vytvořen žádný kurz." });
                }
                courseId = fallbackCourse.Id;
                courseName = fallbackCourse.Name;
            }

            var now = DateTime.UtcNow;
            var student = new Student
            {
                Id = Guid.NewGuid(),
                FirstName = firstName,
                LastName = lastName,
                DateOfBirth = dateOfBirth,
                PhoneNumber = phoneNumber,
                GuardianName = guardianName,
                GuardianEmail = guardianEmail,
                GuardianPhone = guardianPhone,
                SchoolClassId = schoolClassId,
                CourseId = courseId,
                TeacherId = teacherId,
                DanceRole = danceRole,
                Rotation = rotation,
                Note = note,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            var schoolClassName = student.SchoolClassId.HasValue
                ? await _context.SchoolClasses
                    .Where(sc => sc.Id == student.SchoolClassId.Value)
                    .Select(sc => sc.Name)
                    .FirstOrDefaultAsync() ?? ""
                : "";

            return Ok(new
            {
                id = student.Id,
                firstName = student.FirstName,
                lastName = student.LastName,
                dateOfBirth = student.DateOfBirth,
                phoneNumber = student.PhoneNumber ?? "",
                guardianName = student.GuardianName ?? "",
                guardianEmail = student.GuardianEmail ?? "",
                guardianPhone = student.GuardianPhone ?? "",
                schoolClassId = student.SchoolClassId,
                schoolClassName,
                courseId = student.CourseId,
                courseName,
                danceRole = student.DanceRole ?? "",
                rotation = student.Rotation,
                note = student.Note ?? ""
            });
        }
        catch (Exception ex)
        {
            var detail = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new { message = $"Chyba při vytváření žáka: {detail}" });
        }
    }

    [HttpGet("courses")]
    public async Task<IActionResult> GetCourses()
    {
        var courses = await _context.Courses
            .OrderBy(c => c.StartDate)
            .ThenBy(c => c.Name)
            .Select(c => new
            {
                id = c.Id,
                name = c.Name
            })
            .ToListAsync();

        return Ok(courses);
    }
}
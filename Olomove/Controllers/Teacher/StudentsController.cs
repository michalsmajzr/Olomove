using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Constants;
using Olomove.Contracts.Teacher;
using Olomove.Data;
using Olomove.Models.Users;
using Olomove.Services;

namespace Olomove.Controllers.Teacher;

[ApiController]
[Authorize(Roles = UserRoles.Teacher)]
[Route("api/teacher/students")]
public class StudentsController(
    ApplicationDbContext dbContext,
    UserManager<User> userManager) : ControllerBase
{
    private Guid? TeacherId => Guid.TryParse(userManager.GetUserId(User), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> List()
    {
        if (TeacherId is not Guid teacherId)
        {
            return Unauthorized();
        }

        var students = await dbContext.Students
            .AsNoTracking()
            .Where(s => s.TeacherId == teacherId)
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .Include(s => s.Classroom)
            .Include(s => s.Course)
            .ToListAsync();

        return Ok(students.Select(s => new
        {
            s.Id,
            Name = (s.FirstName + " " + s.LastName).Trim(),
            s.ClassroomId,
            ClassroomName = s.Classroom != null ? s.Classroom.Name : null,
            CourseName = s.Course?.Name,
            s.DanceRole,
            s.GuardianName,
            s.GuardianEmail,
            s.GuardianPhone,
            s.PhoneNumber,
            s.Note,
            MissingInformation = StudentImportMapping.MissingInformation(s)
        }));
    }

    [HttpGet("import-template")]
    public IActionResult ImportTemplate()
    {
        return File(
            StudentExcelExport.Create([StudentExcelImport.Headers]),
            StudentExcelExport.ContentType,
            "sablona-zaci.xlsx");
    }

    [HttpPost("import")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Import([FromForm] IFormFile file, [FromForm] Guid classroomId)
    {
        if (TeacherId is not Guid teacherId)
        {
            return Unauthorized();
        }

        if (!await dbContext.Classrooms.AnyAsync(c => c.Id == classroomId && c.TeacherId == teacherId))
        {
            return BadRequest(new { detail = "Vyberte vlastní třídu pro import." });
        }

        if (file.Length == 0
            || file.Length > 5 * 1024 * 1024
            || !Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { detail = "Vyberte soubor Excel (.xlsx) o velikosti nejvýše 5 MB." });
        }

        List<Student> students;
        try
        {
            using var stream = file.OpenReadStream();

            var rows = StudentExcelImport.Read(stream);

            var schoolCourses = await dbContext.Courses
                .AsNoTracking()
                .Where(c => c.CourseType == "school")
                .Select(c => new { c.Id, c.Name })
                .ToListAsync();

            var coursesByName = schoolCourses
                .GroupBy(c => StudentExcelImport.Normalize(c.Name))
                .ToDictionary(group => group.Key, group => group.Select(c => c.Id).ToArray());

            students = rows
                .Select(row => StudentImportMapping.Create(
                    row,
                    teacherId,
                    classroomId,
                    StudentImportMapping.ResolveCourse(row, coursesByName)))
                .ToList();
        }
        catch (Exception exception) when (exception is InvalidDataException or System.Xml.XmlException or ArgumentException or OverflowException)
        {
            return BadRequest(new { detail = exception is InvalidDataException ? exception.Message : "Soubor není platný Excel (.xlsx). Použijte šablonu importu." });
        }

        dbContext.Students.AddRange(students);
        await dbContext.SaveChangesAsync();

        return Ok(new
        {
            importedCount = students.Count,
            incompleteCount = students.Count(s => StudentImportMapping.MissingInformation(s).Length > 0)
        });
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] Guid? classroomId = null, [FromQuery] bool unassignedOnly = false)
    {
        if (TeacherId is not Guid teacherId)
        {
            return Unauthorized();
        }

        if (classroomId.HasValue && unassignedOnly)
        {
            return BadRequest(new { detail = "Vyberte buď konkrétní třídu, nebo žáky bez třídy." });
        }

        if (classroomId.HasValue && !await dbContext.Classrooms.AnyAsync(c => c.Id == classroomId.Value && c.TeacherId == teacherId))
        {
            return NotFound();
        }

        var query = dbContext.Students
            .AsNoTracking()
            .Where(s => s.TeacherId == teacherId);

        if (classroomId.HasValue)
        {
            query = query.Where(s => s.ClassroomId == classroomId.Value);
        }
        else if (unassignedOnly)
        {
            query = query.Where(s => s.ClassroomId == null);
        }

        var students = await query
            .Include(s => s.Classroom)
            .Include(s => s.Course)
            .OrderBy(s => s.ClassroomId == null)
            .ThenBy(s => s.Classroom != null ? s.Classroom.Name : "")
            .ThenBy(s => s.ClassroomId)
            .ThenBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ToListAsync();

        var rows = new List<string[]>
        {
            new[]
            {
                "Křestní jméno",
                "Příjmení",
                "Třída",
                "Třídní učitel",
                "Kurz",
                "Datum narození",
                "Telefon žáka",
                "Zákonný zástupce",
                "Telefon zákonného zástupce",
                "E-mail zákonného zástupce",
                "Taneční role",
                "Střídání partnerů",
                "Poznámka"
            }
        };
        rows.AddRange(students.Select(s => new[]
        {
            s.FirstName,
            s.LastName,
            s.Classroom?.Name ?? "",
            s.Classroom?.ClassTeacherName ?? "",
            s.Course?.Name ?? "",
            s.DateOfBirth?.ToString("dd.MM.yyyy") ?? "",
            s.PhoneNumber ?? "",
            s.GuardianName ?? "",
            s.GuardianPhone ?? "",
            s.GuardianEmail ?? "",
            s.DanceRole ?? "",
            s.Rotation ? "Ano" : "Ne",
            s.Note ?? ""
        }));

        return File(StudentExcelExport.Create(rows), StudentExcelExport.ContentType, $"zaci-{DateTime.UtcNow:yyyy-MM-dd}.xlsx");
    }

    [HttpGet("school-courses")]
    public async Task<IActionResult> SchoolCourses()
    {
        var courses = await dbContext.Courses
            .AsNoTracking()
            .Where(c => c.CourseType == "school")
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, c.StartDate, c.EndDate })
            .ToListAsync();

        return Ok(courses);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        if (TeacherId is not Guid teacherId)
        {
            return Unauthorized();
        }

        var student = await dbContext.Students
            .AsNoTracking()
            .Where(s => s.Id == id && s.TeacherId == teacherId)
            .Select(s => new
            {
                s.Id,
                s.FirstName,
                s.LastName,
                s.DateOfBirth,
                s.PhoneNumber,
                s.GuardianName,
                s.GuardianEmail,
                s.GuardianPhone,
                s.CourseId,
                s.ClassroomId,
                s.DanceRole,
                s.Rotation,
                s.Note
            })
            .FirstOrDefaultAsync();

        return student is null
            ? NotFound()
            : Ok(student);
    }

    [HttpPost]
    public async Task<IActionResult> Create(SaveStudentRequest request)
    {
        if (TeacherId is not Guid teacherId)
        {
            return Unauthorized();
        }

        await Validate(request, teacherId);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var student = new Student
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            TeacherId = teacherId
        };
        Apply(student, request);
        dbContext.Students.Add(student);
        await dbContext.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = student.Id }, new { student.Id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveStudentRequest request)
    {
        if (TeacherId is not Guid teacherId)
        {
            return Unauthorized();
        }

        var student = await dbContext.Students
            .SingleOrDefaultAsync(s => s.Id == id && s.TeacherId == teacherId);
        if (student is null)
        {
            return NotFound();
        }

        await Validate(request, teacherId);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        Apply(student, request);
        student.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (TeacherId is not Guid teacherId)
        {
            return Unauthorized();
        }

        var student = await dbContext.Students
            .SingleOrDefaultAsync(s => s.Id == id && s.TeacherId == teacherId);
        if (student is null)
        {
            return NotFound();
        }

        dbContext.Students.Remove(student);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    private async Task Validate(SaveStudentRequest request, Guid teacherId)
    {
        if (request.CourseId.HasValue && !await dbContext.Courses.AnyAsync(c => c.Id == request.CourseId && c.CourseType == "school"))
        {
            ModelState.AddModelError(nameof(request.CourseId), "Vyberte existující školní kurz.");
        }

        if (request.ClassroomId is Guid classroomId && !await dbContext.Classrooms.AnyAsync(c => c.Id == classroomId && c.TeacherId == teacherId))
        {
            ModelState.AddModelError(nameof(request.ClassroomId), "Vyberte vlastní třídu.");
        }

        if (request.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(request.DateOfBirth), "Datum narození nemůže být v budoucnosti.");
        }
    }

    private static void Apply(Student student, SaveStudentRequest request)
    {
        static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        student.FirstName = request.FirstName.Trim();
        student.LastName = request.LastName.Trim();
        student.DateOfBirth = request.DateOfBirth;
        student.PhoneNumber = Clean(request.PhoneNumber);
        student.GuardianName = Clean(request.GuardianName);
        student.GuardianEmail = Clean(request.GuardianEmail);
        student.GuardianPhone = Clean(request.GuardianPhone);
        student.CourseId = request.CourseId;
        student.ClassroomId = request.ClassroomId;
        student.DanceRole = Clean(request.DanceRole);
        student.Rotation = request.Rotation;
        student.Note = Clean(request.Note);
    }
}

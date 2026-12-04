using Olomove.Models.Courses;

namespace Olomove.Models.Users;

public class SchoolClass
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string Name { get; set; }

    public string? TeacherName { get; set; }

    public string? Note { get; set; }

    public Guid? TeacherId { get; set; }
    public User? Teacher { get; set; }

    public Guid? CourseId { get; set; }
    public Course? Course { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Student> Students { get; set; } = [];
}
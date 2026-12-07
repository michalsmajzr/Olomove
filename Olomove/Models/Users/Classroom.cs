namespace Olomove.Models.Users;

public class Classroom
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string Name { get; set; }
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public string? ClassTeacherName { get; set; }
    public string? Note { get; set; }

    public Guid TeacherId { get; set; }
    public User Teacher { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

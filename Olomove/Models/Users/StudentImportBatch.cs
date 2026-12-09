namespace Olomove.Models.Users;
public class StudentImportBatch
{
    public Guid Id { get; set; }
    public Guid TeacherId { get; set; }
    public int ImportedCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

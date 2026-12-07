using System.ComponentModel.DataAnnotations;
namespace Olomove.Contracts.Teacher;
public class SaveStudentRequest
{
    [Required, StringLength(100)] public required string FirstName { get; set; }
    [Required, StringLength(100)] public required string LastName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    [StringLength(50)] public string? PhoneNumber { get; set; }
    [StringLength(200)] public string? GuardianName { get; set; }
    [EmailAddress, StringLength(254)] public string? GuardianEmail { get; set; }
    [StringLength(50)] public string? GuardianPhone { get; set; }
    public Guid? CourseId { get; set; }
    public Guid? ClassroomId { get; set; }
    [RegularExpression("^(Leader|Follower)$")] public string? DanceRole { get; set; }
    public bool Rotation { get; set; } = true;
    [StringLength(1000)] public string? Note { get; set; }
}

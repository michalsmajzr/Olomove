using System.ComponentModel.DataAnnotations;

namespace Olomove.Contracts.Teacher;

public class CreateClassroomRequest
{
    [Required(ErrorMessage = "Název třídy je povinný.")]
    [StringLength(100, ErrorMessage = "Název třídy může mít nejvýše 100 znaků.")]
    public required string Name { get; set; }

    [StringLength(200, ErrorMessage = "Jméno třídního učitele může mít nejvýše 200 znaků.")]
    public string? ClassTeacherName { get; set; }

    [StringLength(1000, ErrorMessage = "Poznámka může mít nejvýše 1000 znaků.")]
    public string? Note { get; set; }
}

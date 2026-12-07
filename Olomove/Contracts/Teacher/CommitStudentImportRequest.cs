namespace Olomove.Contracts.Teacher;
public class CommitStudentImportRequest
{
    public required string Token { get; set; }
    public required int[] SelectedRows { get; set; }
    public int[] ConfirmedDuplicates { get; set; } = [];
}

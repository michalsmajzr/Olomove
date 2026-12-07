using System.Globalization;
using Olomove.Models.Users;

namespace Olomove.Services;

public static class StudentImportMapping
{
    public static Guid? ResolveCourse(StudentExcelImport.Row row, IReadOnlyDictionary<string, Guid[]> courses)
    {
        var name = row.Cells.GetValueOrDefault(StudentExcelImport.Normalize("Kurz"), "");
        if (string.IsNullOrWhiteSpace(name)) return null;
        if (!courses.TryGetValue(StudentExcelImport.Normalize(name), out var matches) || matches.Length == 0)
            throw new InvalidDataException($"Řádek {row.Number}: školní kurz „{name}“ nebyl nalezen. Opravte název nebo nechte Kurz prázdný a přiřaďte ho později.");
        if (matches.Length != 1)
            throw new InvalidDataException($"Řádek {row.Number}: názvu „{name}“ odpovídá více školních kurzů. Nechte Kurz prázdný a vyberte ho později ručně.");
        return matches[0];
    }

    public static Student Create(StudentExcelImport.Row row, Guid teacherId, Guid classroomId, Guid? courseId)
    {
        string? Value(string header, int maxLength)
        {
            var value = row.Cells.GetValueOrDefault(StudentExcelImport.Normalize(header), "");
            if (value.Length > maxLength)
                throw new InvalidDataException($"Řádek {row.Number}: {header} může mít nejvýše {maxLength} znaků.");
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        var dateText = Value("Datum narození", 50);
        DateOnly? date = null;
        if (dateText is not null)
        {
            if (!DateOnly.TryParseExact(dateText, ["yyyy-MM-dd", "d.M.yyyy", "d. M. yyyy", "dd.MM.yyyy"],
                    CultureInfo.GetCultureInfo("cs-CZ"), DateTimeStyles.AllowWhiteSpaces, out var parsed)
                || parsed > DateOnly.FromDateTime(DateTime.Today))
                throw new InvalidDataException($"Řádek {row.Number}: neplatné datum narození. Použijte datum Excelu nebo formát DD.MM.RRRR.");
            date = parsed;
        }
        var role = Value("Taneční role", 20);
        if (role is not null)
        {
            role = role.ToUpperInvariant() switch
            {
                "LEADER" => "Leader", "FOLLOWER" => "Follower",
                _ => throw new InvalidDataException($"Řádek {row.Number}: taneční role musí být Leader, Follower nebo prázdná.")
            };
        }
        var rotation = Value("Střídání partnerů", 10);
        var rotates = rotation is null || StudentExcelImport.Normalize(rotation) switch
        {
            "ANO" => true, "NE" => false,
            _ => throw new InvalidDataException($"Řádek {row.Number}: střídání partnerů musí být Ano, Ne nebo prázdné.")
        };
        return new Student
        {
            FirstName = Value("Křestní jméno", 100) ?? "", LastName = Value("Příjmení", 100) ?? "",
            DateOfBirth = date, PhoneNumber = Value("Telefon žáka", 50),
            GuardianName = Value("Zákonný zástupce", 200), GuardianPhone = Value("Telefon zákonného zástupce", 50),
            GuardianEmail = Value("E-mail zákonného zástupce", 254), DanceRole = role, Rotation = rotates,
            Note = Value("Poznámka", 1000), TeacherId = teacherId, ClassroomId = classroomId, CourseId = courseId
        };
    }

    public static string[] MissingInformation(Student student)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(student.FirstName)) missing.Add("křestní jméno");
        if (string.IsNullOrWhiteSpace(student.LastName)) missing.Add("příjmení");
        if (student.DateOfBirth is null) missing.Add("datum narození");
        if (string.IsNullOrWhiteSpace(student.GuardianName)) missing.Add("jméno zákonného zástupce");
        if (string.IsNullOrWhiteSpace(student.GuardianPhone) && string.IsNullOrWhiteSpace(student.GuardianEmail))
            missing.Add("kontakt na zákonného zástupce");
        return missing.ToArray();
    }
}

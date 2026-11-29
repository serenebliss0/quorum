namespace Quorum.Data.Models;

public class AcademicPolicy
{
    public int MinCredits { get; set; }

    public int MaxCredits { get; set; }

    public DateTime RegistrationStart { get; set; }

    public DateTime RegistrationEnd { get; set; }

    public string AllowedEmailDomain { get; set; } = string.Empty;

    public List<string> Departments { get; set; } =
    [
        "Computer Science",
        "Software Engineering",
        "Information Systems",
        "Mechanical Engineering",
        "Electrical Engineering"
    ];

    public List<string> Levels { get; set; } =
    [
        "100 Level",
        "200 Level",
        "300 Level",
        "400 Level"
    ];
}
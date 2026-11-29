using Quorum.Data.Models;
using Quorum.Data.Storage;

namespace Quorum.Logic.Services;

public class AuthService
{
    private readonly IDataStore _store;

    public AuthService(IDataStore store)
    {
        _store = store;
    }

    public OperationResult RegisterStudent(
        string fullName,
        string username,
        string password,
        string matricNo,
        string email = "",
        string department = "",
        string level = "")
    {
        if (string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(matricNo))
        {
            return OperationResult.Failure(
                "All fields are required."
            );
        }

        if (!ValidateMetadataForRole(
                UserRole.Student,
                email,
                department,
                level,
                out string resolvedDept,
                out string resolvedLevel,
                out string? metaError))
        {
            return OperationResult.Failure(metaError!);
        }

        List<User> users = _store.LoadUsers();

        OperationResult? conflict = ValidateStudentUniqueness(users, username, matricNo);
        if (conflict is not null)
            return conflict;

        Student student = CreateStudentEntity(
            fullName, username, password, matricNo, email, resolvedDept, resolvedLevel
        );

        users.Add(student);

        _store.SaveUsers(users);

        return OperationResult.Success(
            "Student account created successfully."
        );
    }

    public OperationResult RegisterTeacher(
        string fullName,
        string username,
        string password,
        string email = "",
        string department = "")
    {
        if (string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            return OperationResult.Failure(
                "All fields are required."
            );
        }

        if (!ValidateMetadataForRole(
                UserRole.Teacher,
                email,
                department,
                "",
                out string resolvedDept,
                out _,
                out string? metaError))
        {
            return OperationResult.Failure(metaError!);
        }

        List<User> users = _store.LoadUsers();

        if (users.Any(u =>
                u.Username.Equals(
                    username.Trim(),
                    StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult.Failure(
                "Username already exists."
            );
        }

        var credentials = PasswordHasher.HashPassword(password);

        User teacher = new()
        {
            FullName = fullName.Trim(),
            Username = username.Trim(),
            Email = email.Trim(),
            Department = resolvedDept,
            PasswordHash = credentials.Hash,
            Salt = credentials.Salt,
            Role = UserRole.Teacher
        };

        users.Add(teacher);

        _store.SaveUsers(users);

        return OperationResult.Success(
            "Teacher account created successfully."
        );
    }

    public List<User> GetTeachers()
    {
        return _store.LoadUsers()
            .Where(u => u.Role == UserRole.Teacher)
            .ToList();
    }

    public List<Student> GetStudents()
    {
        return _store.LoadUsers()
            .OfType<Student>()
            .ToList();
    }

    public OperationResult ImportStudentsFromCsv(
        User actor,
        string csvContent,
        string defaultPassword = "")
    {
        if (actor is null || actor.Role != UserRole.Administrator)
            return OperationResult.Failure("Only an Administrator can import students.");

        if (string.IsNullOrWhiteSpace(csvContent))
            return OperationResult.Failure("CSV file is empty.");

        string[] rawLines = csvContent
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);

        List<User> users = _store.LoadUsers();
        int imported = 0;
        List<string> skipped = [];

        for (int i = 0; i < rawLines.Length; i++)
        {
            List<string> cols = ParseCsvRow(rawLines[i]);
            if (cols.Count == 0) continue;

            if (i == 0 && cols[0].Equals("FullName", StringComparison.OrdinalIgnoreCase))
                continue;

            if (cols.Count < 3 ||
                string.IsNullOrWhiteSpace(cols[0]) ||
                string.IsNullOrWhiteSpace(cols[1]) ||
                string.IsNullOrWhiteSpace(cols[2]))
            {
                skipped.Add($"Row {i + 1}: missing FullName, Username, or MatricNumber");
                continue;
            }

            string fullName = cols[0];
            string username = cols[1];
            string matricNo = cols[2];
            string email = cols.Count > 3 ? cols[3] : "";
            string department = cols.Count > 4 ? cols[4] : "";
            string level = cols.Count > 5 ? cols[5] : "";
            string password = cols.Count > 6 && !string.IsNullOrWhiteSpace(cols[6])
                ? cols[6]
                : (string.IsNullOrWhiteSpace(defaultPassword) ? matricNo.Trim() : defaultPassword);

            if (!ValidateMetadataForRole(
                    UserRole.Student,
                    email,
                    department,
                    level,
                    out string resolvedDept,
                    out string resolvedLevel,
                    out string? metaError))
            {
                skipped.Add($"Row {i + 1} ({username}): {metaError}");
                continue;
            }

            OperationResult? conflict = ValidateStudentUniqueness(users, username, matricNo);
            if (conflict is not null)
            {
                skipped.Add($"Row {i + 1} ({username}): {conflict.Message}");
                continue;
            }

            users.Add(CreateStudentEntity(fullName, username, password, matricNo, email, resolvedDept, resolvedLevel));
            imported++;
        }

        if (imported == 0)
        {
            string reason = skipped.Count > 0 ? string.Join("; ", skipped.Take(3)) : "No valid student rows found.";
            return OperationResult.Failure($"No students imported. {reason}");
        }

        _store.SaveUsers(users);
        string summary = skipped.Count == 0
            ? $"Imported {imported} student(s) successfully."
            : $"Imported {imported} student(s); skipped {skipped.Count} row(s) ({string.Join("; ", skipped.Take(2))}).";

        return OperationResult.Success(summary);
    }

    public OperationResult UpdateUserProfile(
        User actor,
        string fullName,
        string email,
        string department,
        string? matricNumber = null,
        string? level = null,
        string? profilePhotoPath = null)
    {
        if (actor is null)
            return OperationResult.Failure("User session is invalid.");

        if (string.IsNullOrWhiteSpace(fullName))
            return OperationResult.Failure("Full name is required.");

        if (!ValidateMetadataForRole(
                actor.Role,
                email,
                department,
                level ?? string.Empty,
                out string resolvedDept,
                out string resolvedLevel,
                out string? metaError))
        {
            return OperationResult.Failure(metaError!);
        }

        List<User> users = _store.LoadUsers();
        User? stored = users.FirstOrDefault(u => u.Id == actor.Id);
        if (stored is null)
            return OperationResult.Failure("Account record not found.");

        if (stored is Student storedStudent)
        {
            string nextMatric = matricNumber?.Trim() ?? storedStudent.MatricNumber;
            if (string.IsNullOrWhiteSpace(nextMatric))
                return OperationResult.Failure("Matriculation number is required for students.");

            bool duplicateMatric = users.OfType<Student>().Any(s =>
                s.Id != storedStudent.Id &&
                s.MatricNumber.Equals(nextMatric, StringComparison.OrdinalIgnoreCase));

            if (duplicateMatric)
                return OperationResult.Failure("Matriculation number already belongs to another student.");

            storedStudent.MatricNumber = nextMatric;
            storedStudent.Level = resolvedLevel;

            if (actor is Student actorStudent)
            {
                actorStudent.MatricNumber = storedStudent.MatricNumber;
                actorStudent.Level = storedStudent.Level;
            }
        }

        stored.FullName = fullName.Trim();
        stored.Email = email.Trim();
        stored.Department = resolvedDept;
        if (profilePhotoPath is not null)
            stored.ProfilePhotoPath = profilePhotoPath.Trim();

        actor.FullName = stored.FullName;
        actor.Email = stored.Email;
        actor.Department = stored.Department;
        actor.ProfilePhotoPath = stored.ProfilePhotoPath;

        _store.SaveUsers(users);

        return OperationResult.Success("Profile updated successfully.");
    }

    private static OperationResult? ValidateStudentUniqueness(
        List<User> users,
        string username,
        string matricNo)
    {
        if (users.Any(u =>
                u.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult.Failure("Username already exists.");
        }

        if (users.OfType<Student>().Any(s =>
                s.MatricNumber.Equals(matricNo.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult.Failure("Matriculation number already exists.");
        }

        return null;
    }

    private static Student CreateStudentEntity(
        string fullName,
        string username,
        string password,
        string matricNo,
        string email,
        string department,
        string level)
    {
        var credentials = PasswordHasher.HashPassword(password);
        return new Student
        {
            FullName = fullName.Trim(),
            Username = username.Trim(),
            MatricNumber = matricNo.Trim(),
            Email = email.Trim(),
            Department = department.Trim(),
            Level = level.Trim(),
            PasswordHash = credentials.Hash,
            Salt = credentials.Salt
        };
    }

    private bool ValidateMetadataForRole(
        UserRole role,
        string email,
        string department,
        string level,
        out string resolvedDept,
        out string resolvedLevel,
        out string? errorMessage)
    {
        resolvedDept = string.Empty;
        resolvedLevel = string.Empty;

        if (!IsValidEmailForPolicy(email, out errorMessage))
            return false;

        AcademicPolicy policy = new PolicyService(_store).GetPolicy();

        if (role != UserRole.Administrator || !string.IsNullOrWhiteSpace(department))
        {
            string? matchedDept = policy.Departments.FirstOrDefault(d =>
                d.Equals(department?.Trim(), StringComparison.OrdinalIgnoreCase));

            if (matchedDept is null)
            {
                errorMessage = "Select a valid configured department.";
                return false;
            }

            resolvedDept = matchedDept;
        }

        if (role == UserRole.Student)
        {
            string? matchedLevel = policy.Levels.FirstOrDefault(l =>
                l.Equals(level?.Trim(), StringComparison.OrdinalIgnoreCase));

            if (matchedLevel is null)
            {
                errorMessage = "Select a valid configured academic level.";
                return false;
            }

            resolvedLevel = matchedLevel;
        }

        errorMessage = null;
        return true;
    }

    private bool IsValidEmailForPolicy(string email, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            errorMessage = "Email address is required.";
            return false;
        }

        if (!IsValidOptionalEmail(email))
        {
            errorMessage = "Enter a valid email address.";
            return false;
        }

        string allowedDomain = PolicyService.NormalizeEmailDomain(
            _store.LoadPolicy().AllowedEmailDomain
        );

        if (!string.IsNullOrEmpty(allowedDomain))
        {
            string trimmed = email.Trim().ToLowerInvariant();
            if (!trimmed.EndsWith($"@{allowedDomain}", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = $"Email must belong to the institutional domain (@{allowedDomain}).";
                return false;
            }
        }

        errorMessage = null;
        return true;
    }

    private static List<string> ParseCsvRow(string line)
    {
        List<string> fields = [];
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                fields.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        fields.Add(current.ToString().Trim());
        return fields;
    }

    private static bool IsValidOptionalEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return true;

        string trimmed = email.Trim();
        int atIndex = trimmed.IndexOf('@');
        return atIndex > 0 && trimmed.IndexOf('.', atIndex) > atIndex + 1 && !trimmed.Contains(' ');
    }

    public User? Login(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        List<User> users = _store.LoadUsers();

        User? user = users.FirstOrDefault(u =>
            u.Username.Equals(
                username.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (user is null)
            return null;

        bool passwordIsValid = PasswordHasher.VerifyPassword(
            password,
            user.PasswordHash,
            user.Salt
        );

        return passwordIsValid ? user : null;
    }
}
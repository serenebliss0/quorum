
using System.IO;
using System.Text.Json;
using Quorum.Data.Models;
using Quorum.Data.Storage;
using Quorum.Logic.Services;

namespace Quorum.UI.Services;

public sealed record CourseDisplayItem(
    string Code,
    string Title,
    int Credits,
    string CapacityText,
    int Capacity,
    int MinToRun,
    string Status,
    string InstructorsText,
    string Department,
    string Level);

public sealed record RegistrationDisplayItem(
    string CourseCode,
    string Title,
    int Credits,
    string RegisteredAtText,
    string InstructorsText);

public sealed record EnrolmentDisplayItem(
    string MatricNumber,
    string FullName,
    string Username,
    string CourseCode,
    string Department,
    string Level,
    string Email);

public sealed record TeacherDisplayItem(
    string Id,
    string FullName,
    string Username,
    string Email,
    string Department,
    string ProfilePhotoPath);

public sealed record StudentDisplayItem(
    string Id,
    string FullName,
    string Username,
    string MatricNumber,
    string Department,
    string Level,
    string Email);

public interface IQuorumGateway
{
    bool HasAdminAccount();
    string GetInstitutionName();
    OperationResult SaveInstitutionName(User actor, string institutionName);
    OperationResult SetupInstitutionAndAdmin(
        string institutionName,
        string fullName,
        string username,
        string password);

    User? Login(string username, string password);
    OperationResult RegisterStudent(
        string fullName,
        string username,
        string password,
        string matricNo,
        string email = "",
        string department = "",
        string level = "");
    OperationResult RegisterTeacher(
        string fullName,
        string username,
        string password,
        string email = "",
        string department = "");

    OperationResult UpdateUserProfile(
        User actor,
        string fullName,
        string email,
        string department,
        string? matricNumber = null,
        string? level = null,
        string? profilePhotoPath = null);
    string SaveProfilePhoto(string userId, string sourceFilePath);

    List<TeacherDisplayItem> GetTeachers(User actor);
    OperationResult AddTeacherByAdmin(
        User actor,
        string fullName,
        string username,
        string password,
        string email = "",
        string department = "");
    List<StudentDisplayItem> GetStudents(User actor);
    OperationResult AddStudentByAdmin(
        User actor,
        string fullName,
        string username,
        string password,
        string matricNo,
        string email = "",
        string department = "",
        string level = "");
    OperationResult ImportStudentsFromCsv(
        User actor,
        string csvContent,
        string defaultPassword = "");

    List<CourseDisplayItem> BrowseCourses();
    List<RegistrationDisplayItem> GetStudentRegistrations(string studentId);
    bool IsBelowMinCredits(string studentId);
    OperationResult Register(string studentId, string courseCode);
    OperationResult Drop(string studentId, string courseCode);

    List<CourseDisplayItem> GetTeacherCourses(User actor);
    OperationResult CreateCourse(
        User actor,
        string code,
        string title,
        int capacity,
        int minToRun,
        string department = "",
        string level = "");
    List<string> GetConfiguredDepartments();
    List<string> GetConfiguredLevels();
    OperationResult AssignCoTeacher(
        User actor,
        string courseCode,
        string teacherId);
    List<TeacherDisplayItem> GetCourseTeachers(string courseCode);
    List<EnrolmentDisplayItem> GetCourseEnrolments(
        User actor,
        string courseCode);

    OperationResult UpdateCourseCredits(
        User actor,
        string courseCode,
        int credits);
    AcademicPolicy GetPolicy();
    OperationResult SavePolicy(User actor, AcademicPolicy policy);
}

public sealed class QuorumGateway : IQuorumGateway
{
    private readonly IDataStore _store;
    private readonly AuthService _authService;
    private readonly CourseService _courseService;
    private readonly PolicyService _policyService;
    private readonly RegistrationService _registrationService;
    private readonly string _institutionPath;

    public QuorumGateway()
    {
        _store = new JsonDataStore();

        _authService = new AuthService(_store);
        _courseService = new CourseService(_store);
        _policyService = new PolicyService(_store);
        _registrationService = new RegistrationService(
            _store,
            _policyService
        );

        string dataDirectory = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "Quorum");

        Directory.CreateDirectory(dataDirectory);

        _institutionPath = Path.Combine(
            dataDirectory,
            "institution.json"
        );
    }

    // Institution and administrator setup

    public bool HasAdminAccount()
    {
        return _store.LoadUsers()
            .Any(user => user.Role == UserRole.Administrator);
    }

    public string GetInstitutionName()
    {
        if (!File.Exists(_institutionPath))
            return "Quorum University";

        try
        {
            string json = File.ReadAllText(_institutionPath);

            using JsonDocument document = JsonDocument.Parse(json);

            if (document.RootElement.TryGetProperty(
                    "InstitutionName",
                    out JsonElement property))
            {
                string? name = property.GetString();

                if (!string.IsNullOrWhiteSpace(name))
                    return name;
            }
        }
        catch (JsonException)
        {
            // Use the default name if the settings file is invalid.
        }
        catch (IOException)
        {
            // Use the default name if the settings file cannot be read.
        }

        return "Quorum University";
    }

    public OperationResult SaveInstitutionName(
        User actor,
        string institutionName)
    {
        if (actor is null ||
            actor.Role != UserRole.Administrator)
        {
            return OperationResult.Failure(
                "Only an Administrator can update institution settings."
            );
        }

        if (string.IsNullOrWhiteSpace(institutionName))
        {
            return OperationResult.Failure(
                "Institution name is required."
            );
        }

        WriteInstitutionName(institutionName.Trim());

        return OperationResult.Success(
            "Institution name updated successfully."
        );
    }

    public OperationResult SetupInstitutionAndAdmin(
        string institutionName,
        string fullName,
        string username,
        string password)
    {
        if (HasAdminAccount())
        {
            return OperationResult.Failure(
                "An Administrator account has already been configured."
            );
        }

        if (string.IsNullOrWhiteSpace(institutionName) ||
            string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            return OperationResult.Failure(
                "All setup fields are required."
            );
        }

        List<User> users = _store.LoadUsers();

        if (users.Any(user =>
                user.Username.Equals(
                    username.Trim(),
                    StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult.Failure(
                "Username already exists."
            );
        }

        var credentials = PasswordHasher.HashPassword(password);

        User administrator = new()
        {
            FullName = fullName.Trim(),
            Username = username.Trim(),
            PasswordHash = credentials.Hash,
            Salt = credentials.Salt,
            Role = UserRole.Administrator
        };

        users.Add(administrator);
        _store.SaveUsers(users);

        WriteInstitutionName(institutionName.Trim());

        return OperationResult.Success(
            "Institution and Administrator account configured successfully."
        );
    }

    private void WriteInstitutionName(string name)
    {
        string json = JsonSerializer.Serialize(
            new { InstitutionName = name },
            new JsonSerializerOptions { WriteIndented = true }
        );

        File.WriteAllText(_institutionPath, json);
    }

    // Authentication and account management

    public User? Login(string username, string password)
        => _authService.Login(username, password);

    public OperationResult RegisterStudent(
        string fullName,
        string username,
        string password,
        string matricNo,
        string email = "",
        string department = "",
        string level = "")
        => _authService.RegisterStudent(
            fullName,
            username,
            password,
            matricNo,
            email,
            department,
            level
        );

    public OperationResult RegisterTeacher(
        string fullName,
        string username,
        string password,
        string email = "",
        string department = "")
        => _authService.RegisterTeacher(
            fullName,
            username,
            password,
            email,
            department
        );

    public OperationResult UpdateUserProfile(
        User actor,
        string fullName,
        string email,
        string department,
        string? matricNumber = null,
        string? level = null,
        string? profilePhotoPath = null)
        => _authService.UpdateUserProfile(
            actor,
            fullName,
            email,
            department,
            matricNumber,
            level,
            profilePhotoPath
        );

    public string SaveProfilePhoto(string userId, string sourceFilePath)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            return string.Empty;

        string avatarsDir = Path.Combine(
            Path.GetDirectoryName(_institutionPath) ?? AppContext.BaseDirectory,
            "avatars"
        );
        Directory.CreateDirectory(avatarsDir);

        string ext = Path.GetExtension(sourceFilePath);
        if (string.IsNullOrWhiteSpace(ext))
            ext = ".png";

        string targetPath = Path.Combine(avatarsDir, $"{userId}_{Guid.NewGuid():N}{ext}");
        File.Copy(sourceFilePath, targetPath, overwrite: true);
        return targetPath;
    }

    public List<TeacherDisplayItem> GetTeachers(User actor)
    {
        if (actor is null ||
            (actor.Role != UserRole.Administrator && actor.Role != UserRole.Teacher))
        {
            return [];
        }

        return _authService.GetTeachers()
            .Select(ToTeacherDisplayItem)
            .ToList();
    }

    public OperationResult AddTeacherByAdmin(
        User actor,
        string fullName,
        string username,
        string password,
        string email = "",
        string department = "")
    {
        if (actor is null ||
            actor.Role != UserRole.Administrator)
        {
            return OperationResult.Failure(
                "Only an Administrator can add teachers."
            );
        }

        return _authService.RegisterTeacher(
            fullName,
            username,
            password,
            email,
            department
        );
    }

    public List<StudentDisplayItem> GetStudents(User actor)
    {
        if (actor is null || actor.Role != UserRole.Administrator)
            return [];

        return _authService.GetStudents()
            .Select(student => new StudentDisplayItem(
                student.Id,
                student.FullName,
                student.Username,
                student.MatricNumber,
                string.IsNullOrWhiteSpace(student.Department) ? "—" : student.Department,
                string.IsNullOrWhiteSpace(student.Level) ? "—" : student.Level,
                string.IsNullOrWhiteSpace(student.Email) ? "—" : student.Email))
            .ToList();
    }

    public OperationResult AddStudentByAdmin(
        User actor,
        string fullName,
        string username,
        string password,
        string matricNo,
        string email = "",
        string department = "",
        string level = "")
    {
        if (actor is null || actor.Role != UserRole.Administrator)
            return OperationResult.Failure("Only an Administrator can add students.");

        return _authService.RegisterStudent(
            fullName,
            username,
            password,
            matricNo,
            email,
            department,
            level);
    }

    public OperationResult ImportStudentsFromCsv(
        User actor,
        string csvContent,
        string defaultPassword = "")
        => _authService.ImportStudentsFromCsv(actor, csvContent, defaultPassword);

    private static TeacherDisplayItem ToTeacherDisplayItem(User user)
        => new(
            user.Id,
            user.FullName,
            user.Username,
            user.Email,
            user.Department,
            user.ProfilePhotoPath);

    // Course browsing and management

    public List<CourseDisplayItem> BrowseCourses()
    {
        return BuildCourseDisplayItems(
            _courseService.BrowseCourses()
        );
    }

    public List<CourseDisplayItem> GetTeacherCourses(User actor)
    {
        return BuildCourseDisplayItems(
            _courseService.GetTeacherCourses(actor)
        );
    }

    private List<CourseDisplayItem> BuildCourseDisplayItems(
        List<Course> courses)
    {
        List<Registration> registrations = _store.LoadRegistrations();
        Dictionary<string, string> teacherNames = _store.LoadUsers()
            .ToDictionary(u => u.Id, u => u.FullName);

        return courses.Select(course =>
        {
            int enrolled = registrations.Count(registration =>
                registration.CourseCode.Equals(
                    course.Code,
                    StringComparison.OrdinalIgnoreCase));

            string status = _courseService
                .GetCourseStatus(course.Code)
                .ToString();

            List<string> instructors = [];
            if (!string.IsNullOrWhiteSpace(course.TeacherId) &&
                teacherNames.TryGetValue(course.TeacherId, out string? lead))
            {
                instructors.Add(lead);
            }
            foreach (string coId in course.CoTeacherIds)
            {
                if (teacherNames.TryGetValue(coId, out string? co) && !instructors.Contains(co))
                    instructors.Add(co);
            }

            string instructorsText = instructors.Count > 0
                ? string.Join(", ", instructors)
                : "Unassigned";

            return new CourseDisplayItem(
                course.Code,
                course.Title,
                course.Credits,
                $"{enrolled} / {course.Capacity}",
                course.Capacity,
                course.MinToRun,
                status,
                instructorsText,
                string.IsNullOrWhiteSpace(course.Department) ? "All Departments" : course.Department,
                string.IsNullOrWhiteSpace(course.Level) ? "All Levels" : course.Level
            );
        }).ToList();
    }

    public OperationResult CreateCourse(
        User actor,
        string code,
        string title,
        int capacity,
        int minToRun,
        string department = "",
        string level = "")
        => _courseService.CreateCourse(
            actor,
            code,
            title,
            capacity,
            minToRun,
            department,
            level
        );

    public List<string> GetConfiguredDepartments() => _policyService.GetPolicy().Departments;

    public List<string> GetConfiguredLevels() => _policyService.GetPolicy().Levels;

    public OperationResult AssignCoTeacher(
        User actor,
        string courseCode,
        string teacherId)
        => _courseService.AssignCoTeacher(actor, courseCode, teacherId);

    public List<TeacherDisplayItem> GetCourseTeachers(string courseCode)
        => _courseService.GetCourseTeachers(courseCode)
            .Select(ToTeacherDisplayItem)
            .ToList();

    public OperationResult UpdateCourseCredits(
        User actor,
        string courseCode,
        int credits)
        => _courseService.UpdateCourseCredits(
            actor,
            courseCode,
            credits
        );

    // Student registrations

    public List<RegistrationDisplayItem> GetStudentRegistrations(
        string studentId)
    {
        List<CourseDisplayItem> courses = BrowseCourses();

        Dictionary<string, CourseDisplayItem> courseLookup = courses
            .ToDictionary(
                course => course.Code,
                StringComparer.OrdinalIgnoreCase
            );

        return _registrationService
            .GetStudentRegistrations(studentId)
            .Where(registration =>
                courseLookup.ContainsKey(registration.CourseCode))
            .Select(registration =>
            {
                CourseDisplayItem course = courseLookup[registration.CourseCode];

                return new RegistrationDisplayItem(
                    course.Code,
                    course.Title,
                    course.Credits,
                    registration.RegisteredAt.ToString("yyyy-MM-dd"),
                    course.InstructorsText
                );
            })
            .ToList();
    }

    public bool IsBelowMinCredits(string studentId)
        => _registrationService.IsBelowMinCredits(studentId);

    public OperationResult Register(
        string studentId,
        string courseCode)
        => _registrationService.Register(studentId, courseCode);

    public OperationResult Drop(
        string studentId,
        string courseCode)
        => _registrationService.Drop(studentId, courseCode);

    // Course enrolments

    public List<EnrolmentDisplayItem> GetCourseEnrolments(
        User actor,
        string courseCode)
    {
        return _registrationService
            .GetCourseEnrolments(actor, courseCode)
            .Select(student => new EnrolmentDisplayItem(
                student.MatricNumber,
                student.FullName,
                student.Username,
                courseCode,
                string.IsNullOrWhiteSpace(student.Department) ? "—" : student.Department,
                string.IsNullOrWhiteSpace(student.Level) ? "—" : student.Level,
                string.IsNullOrWhiteSpace(student.Email) ? "—" : student.Email
            ))
            .ToList();
    }

    // Academic policy

    public AcademicPolicy GetPolicy()
        => _policyService.GetPolicy();

    public OperationResult SavePolicy(
        User actor,
        AcademicPolicy policy)
        => _policyService.SavePolicy(actor, policy);
}


using Quorum.Data.Models;
using Quorum.Data.Storage;

namespace Quorum.Logic.Services;

public class CourseService
{
    private readonly IDataStore _store;

    public CourseService(IDataStore store)
    {
        _store = store;
    }

    public OperationResult CreateCourse(
        User actor,
        string code,
        string title,
        int capacity,
        int minToRun,
        string department = "",
        string level = "")
    {
        if (actor is null ||
            (actor.Role != UserRole.Teacher &&
            actor.Role != UserRole.Administrator))
        {
            return OperationResult.Failure(
                "Only teachers and admins can create courses."
            );
        }

        if (string.IsNullOrWhiteSpace(code) ||
            string.IsNullOrWhiteSpace(title))
        {
            return OperationResult.Failure(
                "Course code and title are required."
            );
        }

        if (capacity <= 0 || minToRun < 0 || minToRun > capacity)
        {
            return OperationResult.Failure(
                "Invalid course capacity or minimum-to-run value."
            );
        }

        AcademicPolicy policy = new PolicyService(_store).GetPolicy();
        string resolvedDept = ResolveCourseScope(
            department, policy.Departments, "All Departments", "department", out string? deptErr);
        if (deptErr is not null)
            return OperationResult.Failure(deptErr);

        string resolvedLevel = ResolveCourseScope(
            level, policy.Levels, "All Levels", "academic level", out string? levelErr);
        if (levelErr is not null)
            return OperationResult.Failure(levelErr);

        List<Course> courses = _store.LoadCourses();

        if (courses.Any(c =>
                c.Code.Equals(
                    code.Trim(),
                    StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult.Failure(
                "A course with this code already exists."
            );
        }

        Course course = new()
        {
            Code = code.Trim(),
            Title = title.Trim(),
            Capacity = capacity,
            MinToRun = minToRun,
            Credits = 3,
            Department = resolvedDept,
            Level = resolvedLevel,
            TeacherId = actor.Id
        };

        courses.Add(course);
        _store.SaveCourses(courses);

        return OperationResult.Success(
            "Course created successfully."
        );
    }

    public List<Course> BrowseCourses()
    {
        return _store.LoadCourses();
    }

    public List<Course> GetTeacherCourses(User actor)
    {
        if (actor is null || actor.Role != UserRole.Teacher)
            return [];

        return _store.LoadCourses()
            .Where(c => c.TeacherId == actor.Id || c.CoTeacherIds.Contains(actor.Id))
            .ToList();
    }

    public OperationResult AssignCoTeacher(
        User actor,
        string courseCode,
        string teacherId)
    {
        if (actor is null || string.IsNullOrWhiteSpace(courseCode) || string.IsNullOrWhiteSpace(teacherId))
            return OperationResult.Failure("Course code and teacher are required.");

        List<Course> courses = _store.LoadCourses();
        Course? course = courses.FirstOrDefault(c =>
            c.Code.Equals(courseCode.Trim(), StringComparison.OrdinalIgnoreCase));

        if (course is null)
            return OperationResult.Failure("Course not found.");

        bool canAssign = actor.Role == UserRole.Administrator ||
            (actor.Role == UserRole.Teacher &&
             (course.TeacherId == actor.Id || course.CoTeacherIds.Contains(actor.Id)));

        if (!canAssign)
            return OperationResult.Failure("Only an Administrator or course instructor can assign co-teachers.");

        User? target = _store.LoadUsers().FirstOrDefault(u => u.Id == teacherId);
        if (target is null || target.Role != UserRole.Teacher)
            return OperationResult.Failure("Selected user must be a registered teacher.");

        if (course.TeacherId == target.Id || course.CoTeacherIds.Contains(target.Id))
            return OperationResult.Failure("That teacher is already assigned to this course.");

        course.CoTeacherIds.Add(target.Id);
        _store.SaveCourses(courses);

        return OperationResult.Success($"{target.FullName} assigned to {course.Code}.");
    }

    public List<User> GetCourseTeachers(string courseCode)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
            return [];

        Course? course = _store.LoadCourses().FirstOrDefault(c =>
            c.Code.Equals(courseCode.Trim(), StringComparison.OrdinalIgnoreCase));

        if (course is null)
            return [];

        Dictionary<string, User> userLookup = _store.LoadUsers()
            .ToDictionary(u => u.Id, u => u);

        List<User> instructors = [];
        if (!string.IsNullOrWhiteSpace(course.TeacherId) && userLookup.TryGetValue(course.TeacherId, out User? lead))
            instructors.Add(lead);

        foreach (string coId in course.CoTeacherIds)
        {
            if (userLookup.TryGetValue(coId, out User? co) && instructors.All(i => i.Id != co.Id))
                instructors.Add(co);
        }

        return instructors;
    }

    public OperationResult UpdateCourseCredits(
        User actor,
        string courseCode,
        int credits)
    {
        if (actor is null ||
            actor.Role != UserRole.Administrator)
        {
            return OperationResult.Failure(
                "Only administrators can update course credits."
            );
        }

        if (credits < 1 || credits > 6)
        {
            return OperationResult.Failure(
                "Course credits must be between 1 and 6."
            );
        }

        List<Course> courses = _store.LoadCourses();

        Course? course = courses.FirstOrDefault(c =>
            c.Code.Equals(
                courseCode?.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (course is null)
        {
            return OperationResult.Failure(
                "Course not found."
            );
        }

        course.Credits = credits;
        _store.SaveCourses(courses);

        return OperationResult.Success(
            "Course credits updated successfully."
        );
    }

    public CourseStatus GetCourseStatus(string courseCode)
    {
        Course? course = _store.LoadCourses()
            .FirstOrDefault(c =>
                c.Code.Equals(
                    courseCode,
                    StringComparison.OrdinalIgnoreCase));

        if (course is null)
            throw new KeyNotFoundException("Course not found.");

        int enrolmentCount = _store.LoadRegistrations()
            .Count(r => r.CourseCode.Equals(
                course.Code,
                StringComparison.OrdinalIgnoreCase));

        if (enrolmentCount >= course.Capacity)
            return CourseStatus.Full;

        if (enrolmentCount >= course.MinToRun)
            return CourseStatus.Running;

        return CourseStatus.Open;
    }

    private static string ResolveCourseScope(
        string value,
        List<string> allowed,
        string allLabel,
        string fieldLabel,
        out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(value) ||
            value.Trim().Equals(allLabel, StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        string? match = allowed.FirstOrDefault(a =>
            a.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            error = $"Selected {fieldLabel} is not in the school's configured list.";
            return string.Empty;
        }

        return match;
    }
}

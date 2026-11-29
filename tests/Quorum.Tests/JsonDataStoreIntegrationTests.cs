using Quorum.Data.Models;
using Quorum.Data.Storage;
using Quorum.Logic.Services;

namespace Quorum.Tests;

/// <summary>
/// Integration tests verifying Logic services end-to-end against JsonDataStore (TC-INT-001 through TC-INT-008).
/// </summary>
public sealed class JsonDataStoreIntegrationTests : IDisposable
{
    private readonly string _tempDir;

    public JsonDataStoreIntegrationTests()
    {
        _tempDir = Path.Combine(
            Path.GetTempPath(),
            "QuorumTests_" + Guid.NewGuid().ToString("N")
        );
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private JsonDataStore OpenStore() => new(_tempDir);

    private static User SeedAdmin(IDataStore store)
    {
        User admin = new()
        {
            Id = "admin-int-1",
            FullName = "Integration Admin",
            Username = "intadmin",
            Role = UserRole.Administrator
        };

        List<User> users = store.LoadUsers();
        users.Add(admin);
        store.SaveUsers(users);
        return admin;
    }

    private static User RequireLogin(AuthService auth, string username, string password)
    {
        User? user = auth.Login(username, password);
        Assert.NotNull(user);
        return user!;
    }

    [Fact]
    public void TC_INT_001_AuthServicePersistsStudentAndTeacherAcrossReload()
    {
        AuthService authWriter = new(OpenStore());
        Assert.True(authWriter.RegisterStudent(
            "Semire Ajayi", "semire", "pass123", "PAU100",
            "semire@pau.edu.ng", "Computer Science", "200 Level").IsSuccess);
        Assert.True(authWriter.RegisterTeacher(
            "Dr. Ada", "ada", "pass456",
            "ada@pau.edu.ng", "Computer Science").IsSuccess);

        JsonDataStore reloadedStore = OpenStore();
        List<User> users = reloadedStore.LoadUsers();
        Assert.Equal(2, users.Count);

        Student student = Assert.IsType<Student>(Assert.Single(users, u => u.Role == UserRole.Student));
        Assert.Equal("PAU100", student.MatricNumber);
        Assert.NotEqual("pass123", student.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(student.Salt));

        AuthService authReader = new(reloadedStore);
        User loggedInStudent = RequireLogin(authReader, "SEMIRE", "pass123");
        User loggedInTeacher = RequireLogin(authReader, "ada", "pass456");
        Assert.Equal(UserRole.Student, loggedInStudent.Role);
        Assert.Equal(UserRole.Teacher, loggedInTeacher.Role);
    }

    [Fact]
    public void TC_INT_002_CourseServicePersistsTeacherAndAdminCoursesWithDefaultCredits()
    {
        JsonDataStore writerStore = OpenStore();
        AuthService auth = new(writerStore);
        auth.RegisterTeacher("Teacher One", "teach1", "pw", "teach1@pau.edu.ng", "Computer Science");
        User teacher = RequireLogin(auth, "teach1", "pw");
        User admin = SeedAdmin(writerStore);

        CourseService writerCourses = new(writerStore);
        Assert.True(writerCourses.CreateCourse(teacher, "CSC201", "Data Structures", 30, 5).IsSuccess);
        Assert.True(writerCourses.CreateCourse(admin, "SEN201", "Software Engineering", 40, 10).IsSuccess);

        CourseService readerCourses = new(OpenStore());
        List<Course> loaded = readerCourses.BrowseCourses();
        Assert.Equal(2, loaded.Count);

        Course teacherCourse = Assert.Single(loaded, c => c.Code == "CSC201");
        Assert.Equal(teacher.Id, teacherCourse.TeacherId);
        Assert.Equal(3, teacherCourse.Credits);

        Course adminCourse = Assert.Single(loaded, c => c.Code == "SEN201");
        Assert.Equal(admin.Id, adminCourse.TeacherId);
        Assert.Equal(3, adminCourse.Credits);
    }

    [Fact]
    public void TC_INT_003_RegistrationServicePersistsRegistrationOnceAcrossReload()
    {
        JsonDataStore writerStore = OpenStore();
        User admin = SeedAdmin(writerStore);
        new PolicyService(writerStore).SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 3,
            MaxCredits = 18,
            RegistrationStart = DateTime.Today.AddDays(-1),
            RegistrationEnd = DateTime.Today.AddDays(5)
        });

        AuthService auth = new(writerStore);
        auth.RegisterStudent("Student One", "stud1", "pw", "PAU001", "s1@pau.edu.ng", "Computer Science", "100 Level");
        auth.RegisterTeacher("Teacher One", "teach1", "pw", "t1@pau.edu.ng", "Computer Science");
        User student = RequireLogin(auth, "stud1", "pw");
        User teacher = RequireLogin(auth, "teach1", "pw");

        new CourseService(writerStore).CreateCourse(teacher, "CSC201", "Data Structures", 30, 5);
        RegistrationService regWriter = new(writerStore, new PolicyService(writerStore));
        Assert.True(regWriter.Register(student.Id, "CSC201").IsSuccess);

        RegistrationService regReader = new(OpenStore(), new PolicyService(OpenStore()));
        List<Registration> regs = regReader.GetStudentRegistrations(student.Id);
        Registration reg = Assert.Single(regs);
        Assert.Equal(student.Id, reg.StudentId);
        Assert.Equal("CSC201", reg.CourseCode);
        Assert.NotEqual(default, reg.RegisteredAt);
    }

    [Fact]
    public void TC_INT_004_PolicyServicePersistsAcademicPolicyAcrossReload()
    {
        JsonDataStore writerStore = OpenStore();
        User admin = SeedAdmin(writerStore);
        DateTime start = new(2026, 11, 1);
        DateTime end = new(2026, 12, 10);

        OperationResult saveResult = new PolicyService(writerStore).SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 12,
            MaxCredits = 24,
            RegistrationStart = start,
            RegistrationEnd = end
        });
        Assert.True(saveResult.IsSuccess);

        AcademicPolicy reloaded = new PolicyService(OpenStore()).GetPolicy();
        Assert.Equal(12, reloaded.MinCredits);
        Assert.Equal(24, reloaded.MaxCredits);
        Assert.Equal(start, reloaded.RegistrationStart);
        Assert.Equal(end, reloaded.RegistrationEnd);
    }

    [Fact]
    public void TC_INT_005_UpdateCourseCreditsPersistsAcrossReload()
    {
        JsonDataStore writerStore = OpenStore();
        User admin = SeedAdmin(writerStore);
        CourseService writerCourses = new(writerStore);
        Assert.True(writerCourses.CreateCourse(admin, "CSC201", "Data Structures", 30, 5).IsSuccess);
        Assert.True(writerCourses.UpdateCourseCredits(admin, "CSC201", 5).IsSuccess);

        Course reloaded = Assert.Single(new CourseService(OpenStore()).BrowseCourses());
        Assert.Equal(5, reloaded.Credits);
    }

    [Fact]
    public void TC_INT_006_PersistedRecordsSupportStudentRegistrationsAndCourseEnrolments()
    {
        JsonDataStore writerStore = OpenStore();
        User admin = SeedAdmin(writerStore);
        new PolicyService(writerStore).SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 24,
            RegistrationStart = DateTime.Today.AddDays(-1),
            RegistrationEnd = DateTime.Today.AddDays(5)
        });

        AuthService auth = new(writerStore);
        auth.RegisterStudent("Student One", "stud1", "pw", "PAU001", "s1@pau.edu.ng", "Computer Science", "100 Level");
        auth.RegisterTeacher("Teacher One", "teach1", "pw", "t1@pau.edu.ng", "Computer Science");
        User student = RequireLogin(auth, "stud1", "pw");
        User teacher = RequireLogin(auth, "teach1", "pw");

        new CourseService(writerStore).CreateCourse(teacher, "CSC201", "Data Structures", 30, 5);
        new RegistrationService(writerStore, new PolicyService(writerStore)).Register(student.Id, "CSC201");

        JsonDataStore readerStore = OpenStore();
        RegistrationService regReader = new(readerStore, new PolicyService(readerStore));

        Assert.Single(regReader.GetStudentRegistrations(student.Id));
        Student enrolled = Assert.Single(regReader.GetCourseEnrolments(teacher, "CSC201"));
        Assert.Equal("PAU001", enrolled.MatricNumber);
        Assert.Single(regReader.GetCourseEnrolments(admin, "CSC201"));
    }

    [Fact]
    public void TC_INT_007_RejectedRegistrationsDoNotMutatePersistedJson()
    {
        JsonDataStore writerStore = OpenStore();
        User admin = SeedAdmin(writerStore);
        PolicyService policySvc = new(writerStore);
        policySvc.SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 4,
            RegistrationStart = DateTime.Today.AddDays(-2),
            RegistrationEnd = DateTime.Today.AddDays(2)
        });

        AuthService auth = new(writerStore);
        auth.RegisterStudent("Student One", "stud1", "pw", "PAU001", "s1@pau.edu.ng", "Computer Science", "100 Level");
        auth.RegisterStudent("Student Two", "stud2", "pw", "PAU002", "s2@pau.edu.ng", "Computer Science", "100 Level");
        auth.RegisterTeacher("Teacher One", "teach1", "pw", "t1@pau.edu.ng", "Computer Science");
        User s1 = RequireLogin(auth, "stud1", "pw");
        User s2 = RequireLogin(auth, "stud2", "pw");
        User teacher = RequireLogin(auth, "teach1", "pw");

        CourseService courses = new(writerStore);
        courses.CreateCourse(teacher, "CSC101", "Intro", 1, 1);
        courses.CreateCourse(teacher, "CSC102", "Systems", 10, 2);

        RegistrationService regSvc = new(writerStore, policySvc);
        Assert.True(regSvc.Register(s1.Id, "CSC101").IsSuccess);

        // Duplicate, full course, and MaxCredits exceeded should all fail without persisting
        Assert.False(regSvc.Register(s1.Id, "CSC101").IsSuccess);
        Assert.False(regSvc.Register(s2.Id, "CSC101").IsSuccess);
        Assert.False(regSvc.Register(s1.Id, "CSC102").IsSuccess);

        // Closed period rejection should also leave registrations unchanged
        policySvc.SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 10,
            RegistrationStart = DateTime.Today.AddDays(1),
            RegistrationEnd = DateTime.Today.AddDays(5)
        });
        Assert.False(regSvc.Register(s2.Id, "CSC102").IsSuccess);

        List<Registration> persisted = OpenStore().LoadRegistrations();
        Registration only = Assert.Single(persisted);
        Assert.Equal(s1.Id, only.StudentId);
        Assert.Equal("CSC101", only.CourseCode);
    }

    [Fact]
    public void TC_INT_008_UpdatedCreditsAndPolicyApplyOnlyToFutureRegistrationsAcrossReload()
    {
        JsonDataStore writerStore = OpenStore();
        User admin = SeedAdmin(writerStore);
        PolicyService policySvc = new(writerStore);
        policySvc.SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 6,
            RegistrationStart = DateTime.Today.AddDays(-2),
            RegistrationEnd = DateTime.Today.AddDays(5)
        });

        AuthService auth = new(writerStore);
        auth.RegisterStudent("Student One", "stud1", "pw", "PAU001", "s1@pau.edu.ng", "Computer Science", "100 Level");
        auth.RegisterTeacher("Teacher One", "teach1", "pw", "t1@pau.edu.ng", "Computer Science");
        User student = RequireLogin(auth, "stud1", "pw");
        User teacher = RequireLogin(auth, "teach1", "pw");

        CourseService courseSvc = new(writerStore);
        courseSvc.CreateCourse(teacher, "CSC101", "Intro", 10, 1);
        courseSvc.CreateCourse(teacher, "CSC102", "Algorithms", 10, 1);

        RegistrationService regSvc = new(writerStore, policySvc);
        Assert.True(regSvc.Register(student.Id, "CSC101").IsSuccess);

        // Update credits and keep MaxCredits=6 so existing CSC101 stays intact while CSC102 is blocked
        Assert.True(courseSvc.UpdateCourseCredits(admin, "CSC101", 6).IsSuccess);
        Assert.True(policySvc.SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 6,
            RegistrationStart = DateTime.Today.AddDays(-2),
            RegistrationEnd = DateTime.Today.AddDays(5)
        }).IsSuccess);

        JsonDataStore readerStore = OpenStore();
        RegistrationService regReader = new(readerStore, new PolicyService(readerStore));
        Assert.Single(regReader.GetStudentRegistrations(student.Id));
        Assert.False(regReader.Register(student.Id, "CSC102").IsSuccess);
    }
}

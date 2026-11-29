using Quorum.Data.Models;
using Quorum.Data.Storage;
using Quorum.Logic.Services;

namespace Quorum.Tests;

/// <summary>
/// Unit and JSON persistence tests for Increment 4 profile metadata, avatars, and co-teaching.
/// </summary>
public sealed class Increment4ProfileAndFacultyTests : IDisposable
{
    private readonly string _tempDir;

    public Increment4ProfileAndFacultyTests()
    {
        _tempDir = Path.Combine(
            Path.GetTempPath(),
            "QuorumInc4Tests_" + Guid.NewGuid().ToString("N")
        );
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private JsonDataStore OpenStore() => new(_tempDir);

    [Fact]
    public void StudentAndTeacherMetadataPersistsAcrossJsonReload()
    {
        JsonDataStore writer = OpenStore();
        AuthService auth = new(writer);

        Assert.True(auth.RegisterStudent(
            "Semire Ajayi", "semire", "pw123", "PAU/2025/001",
            "semire@pau.edu.ng", "Computer Science", "200 Level").IsSuccess);
        Assert.True(auth.RegisterTeacher(
            "Dr. Ada", "ada", "pw456",
            "ada@pau.edu.ng", "Software Engineering").IsSuccess);

        AuthService reader = new(OpenStore());
        Student student = Assert.IsType<Student>(reader.Login("semire", "pw123"));
        Assert.Equal("PAU/2025/001", student.MatricNumber);
        Assert.Equal("semire@pau.edu.ng", student.Email);
        Assert.Equal("Computer Science", student.Department);
        Assert.Equal("200 Level", student.Level);

        User? teacher = reader.Login("ada", "pw456");
        Assert.NotNull(teacher);
        Assert.Equal("ada@pau.edu.ng", teacher!.Email);
        Assert.Equal("Software Engineering", teacher.Department);
    }

    [Fact]
    public void UpdateUserProfile_UpdatesMetadataAndPhotoAcrossReload()
    {
        JsonDataStore writer = OpenStore();
        AuthService auth = new(writer);
        auth.RegisterStudent("Student One", "stud1", "pw", "MAT001", "s1@pau.edu.ng", "Computer Science", "100 Level");
        auth.RegisterStudent("Student Two", "stud2", "pw", "MAT002", "s2@pau.edu.ng", "Computer Science", "100 Level");

        Student? stud1 = auth.Login("stud1", "pw") as Student;
        Assert.NotNull(stud1);

        // Invalid email fails cleanly
        Assert.False(auth.UpdateUserProfile(stud1!, "Student One", "not-an-email", "Computer Science", "MAT001", "100 Level").IsSuccess);

        // Duplicate matric fails cleanly
        Assert.False(auth.UpdateUserProfile(stud1!, "Student One", "s1@pau.edu", "Computer Science", "MAT002", "200 Level").IsSuccess);

        // Valid update persists photo path and details
        OperationResult ok = auth.UpdateUserProfile(
            stud1!,
            "Semire Updated",
            "semire@pau.edu",
            "Computer Science",
            "PAU999",
            "300 Level",
            @"C:\fake\avatar.png");
        Assert.True(ok.IsSuccess);

        Student reloaded = Assert.IsType<Student>(new AuthService(OpenStore()).Login("stud1", "pw"));
        Assert.Equal("Semire Updated", reloaded.FullName);
        Assert.Equal("semire@pau.edu", reloaded.Email);
        Assert.Equal("Computer Science", reloaded.Department);
        Assert.Equal("PAU999", reloaded.MatricNumber);
        Assert.Equal("300 Level", reloaded.Level);
        Assert.Equal(@"C:\fake\avatar.png", reloaded.ProfilePhotoPath);
    }

    [Fact]
    public void CoTeacherAssignment_GrantsCourseAndEnrolmentVisibilityAcrossReload()
    {
        JsonDataStore writer = OpenStore();
        AuthService auth = new(writer);
        auth.RegisterTeacher("Lead Teacher", "lead", "pw", "lead@pau.edu", "Computer Science");
        auth.RegisterTeacher("Co Teacher", "coteach", "pw", "co@pau.edu", "Computer Science");
        auth.RegisterTeacher("Other Teacher", "other", "pw", "other@pau.edu", "Mechanical Engineering");
        auth.RegisterStudent("Student A", "studA", "pw", "MAT101", "a@pau.edu", "Computer Science", "200 Level");

        User lead = auth.Login("lead", "pw")!;
        User coTeacher = auth.Login("coteach", "pw")!;
        User otherTeacher = auth.Login("other", "pw")!;
        Student student = Assert.IsType<Student>(auth.Login("studA", "pw"));

        User admin = new() { Id = "admin-1", FullName = "Admin", Username = "admin", Role = UserRole.Administrator };
        List<User> allUsers = writer.LoadUsers();
        allUsers.Add(admin);
        writer.SaveUsers(allUsers);

        new PolicyService(writer).SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 24,
            RegistrationStart = DateTime.Today.AddDays(-1),
            RegistrationEnd = DateTime.Today.AddDays(7)
        });

        CourseService courses = new(writer);
        Assert.True(courses.CreateCourse(lead, "SEN201", "Software Engineering", 30, 5).IsSuccess);
        Assert.True(new RegistrationService(writer, new PolicyService(writer)).Register(student.Id, "SEN201").IsSuccess);

        // Unrelated teacher cannot assign a co-teacher
        Assert.False(courses.AssignCoTeacher(otherTeacher, "SEN201", coTeacher.Id).IsSuccess);

        // Lead teacher assigns co-teacher
        Assert.True(courses.AssignCoTeacher(lead, "SEN201", coTeacher.Id).IsSuccess);

        // Duplicate co-teacher rejected
        Assert.False(courses.AssignCoTeacher(admin, "SEN201", coTeacher.Id).IsSuccess);

        // Reload and verify co-teacher sees course, both teachers appear in GetCourseTeachers, and co-teacher sees enrolments
        JsonDataStore reader = OpenStore();
        CourseService courseReader = new(reader);
        RegistrationService regReader = new(reader, new PolicyService(reader));

        Assert.Single(courseReader.GetTeacherCourses(coTeacher));
        List<User> faculty = courseReader.GetCourseTeachers("SEN201");
        Assert.Equal(2, faculty.Count);
        Assert.Contains(faculty, t => t.Id == lead.Id);
        Assert.Contains(faculty, t => t.Id == coTeacher.Id);

        Student enrolled = Assert.Single(regReader.GetCourseEnrolments(coTeacher, "SEN201"));
        Assert.Equal("MAT101", enrolled.MatricNumber);
        Assert.Equal("200 Level", enrolled.Level);
    }

    [Fact]
    public void AllowedEmailDomain_NormalizesAndEnforcesSignUpAndProfileUpdates()
    {
        JsonDataStore store = OpenStore();
        User admin = new() { Id = "admin-dom", FullName = "Admin", Username = "admin", Role = UserRole.Administrator };
        store.SaveUsers([admin]);

        PolicyService policySvc = new(store);
        Assert.False(policySvc.SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 24,
            RegistrationStart = DateTime.Today,
            RegistrationEnd = DateTime.Today.AddDays(5),
            AllowedEmailDomain = "invalid domain"
        }).IsSuccess);

        OperationResult saved = policySvc.SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 24,
            RegistrationStart = DateTime.Today,
            RegistrationEnd = DateTime.Today.AddDays(5),
            AllowedEmailDomain = "  @PAU.EDU.NG "
        });
        Assert.True(saved.IsSuccess);
        Assert.Equal("pau.edu.ng", policySvc.GetPolicy().AllowedEmailDomain);

        AuthService auth = new(store);
        Assert.False(auth.RegisterStudent("Bad Email", "bad1", "pw", "MAT1", "user@gmail.com", "Computer Science", "100 Level").IsSuccess);
        Assert.False(auth.RegisterStudent("No Email", "bad2", "pw", "MAT2", "", "Computer Science", "100 Level").IsSuccess);
        Assert.False(auth.RegisterTeacher("Bad Teach", "tbad", "pw", "t@yahoo.com", "Computer Science").IsSuccess);

        Assert.True(auth.RegisterStudent("Good Student", "good1", "pw", "MAT3", "good1@pau.edu.ng", "Computer Science", "200 Level").IsSuccess);
        Student? student = auth.Login("good1", "pw") as Student;
        Assert.NotNull(student);
        Assert.False(auth.UpdateUserProfile(student!, "Good Student", "other@gmail.com", "Computer Science", "MAT3", "200 Level").IsSuccess);
        Assert.True(auth.UpdateUserProfile(student!, "Good Student", "updated@pau.edu.ng", "Computer Science", "MAT3", "200 Level").IsSuccess);
    }

    [Fact]
    public void AdminCsvImport_ImportsValidStudentsRespectsDomainAndSkipsConflicts()
    {
        JsonDataStore store = OpenStore();
        User admin = new() { Id = "admin-csv", FullName = "Admin", Username = "admin", Role = UserRole.Administrator };
        User studentActor = new() { Id = "stud-actor", FullName = "Student", Username = "sactor", Role = UserRole.Student };
        store.SaveUsers([admin, studentActor]);

        new PolicyService(store).SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 24,
            RegistrationStart = DateTime.Today,
            RegistrationEnd = DateTime.Today.AddDays(5),
            AllowedEmailDomain = "pau.edu.ng"
        });

        string csv = string.Join("\n",
        [
            "FullName,Username,MatricNumber,Email,Department,Level,Password",
            "Ada Lovelace,ada1,PAU001,ada1@pau.edu.ng,Computer Science,200 Level,secret1",
            "\"Okeke, Kene\",kene1,PAU002,kene@pau.edu.ng,Software Engineering,200 Level,",
            "Outsider User,out1,PAU003,out@gmail.com,Computer Science,200 Level,pw",
            "Dup User,ada1,PAU004,ada2@pau.edu.ng,Computer Science,200 Level,pw"
        ]);

        AuthService auth = new(store);
        Assert.False(auth.ImportStudentsFromCsv(studentActor, csv).IsSuccess);

        OperationResult result = auth.ImportStudentsFromCsv(admin, csv);
        Assert.True(result.IsSuccess, result.Message);

        AuthService reader = new(OpenStore());
        Student ada = Assert.IsType<Student>(reader.Login("ada1", "secret1"));
        Assert.Equal("PAU001", ada.MatricNumber);

        // Blank CSV password falls back to MatricNumber
        Student kene = Assert.IsType<Student>(reader.Login("kene1", "PAU002"));
        Assert.Equal("Okeke, Kene", kene.FullName);
        Assert.Equal("Software Engineering", kene.Department);
        Assert.Null(reader.Login("out1", "pw"));
    }

    [Fact]
    public void CustomPolicyDepartmentsAndLevels_EnforcedDuringRegistrationAndCourseEnrolment()
    {
        JsonDataStore store = OpenStore();
        User admin = new() { Id = "admin-elig", FullName = "Admin", Username = "admin", Role = UserRole.Administrator };
        store.SaveUsers([admin]);

        PolicyService policySvc = new(store);
        Assert.True(policySvc.SavePolicy(admin, new AcademicPolicy
        {
            MinCredits = 0,
            MaxCredits = 24,
            RegistrationStart = DateTime.Today.AddDays(-1),
            RegistrationEnd = DateTime.Today.AddDays(5),
            Departments = ["Computer Science", "Mechanical Engineering"],
            Levels = ["Year 1", "Year 2"]
        }).IsSuccess);

        AuthService auth = new(store);
        Assert.False(auth.RegisterStudent("Random Dept", "rand1", "pw", "M0", "r@pau.edu", "Biology", "Year 1").IsSuccess);
        Assert.False(auth.RegisterStudent("Random Year", "rand2", "pw", "M9", "r2@pau.edu", "Computer Science", "100 Level").IsSuccess);
        Assert.True(auth.RegisterStudent("CS Year 1", "cs1", "pw", "M1", "cs1@pau.edu", "Computer Science", "Year 1").IsSuccess);
        Student csYear1 = Assert.IsType<Student>(auth.Login("cs1", "pw"));

        CourseService courseSvc = new(store);
        Assert.True(courseSvc.CreateCourse(admin, "MEE101", "Intro to Fluid Mechanics", 30, 5, "Mechanical Engineering", "Year 1").IsSuccess);
        Assert.True(courseSvc.CreateCourse(admin, "CSC201", "Data Structures & Algorithms", 30, 5, "Computer Science", "Year 2").IsSuccess);
        Assert.True(courseSvc.CreateCourse(admin, "CSC101", "Intro to Computing", 30, 5, "Computer Science", "Year 1").IsSuccess);
        Assert.True(courseSvc.CreateCourse(admin, "GST101", "Communication Skills", 100, 10, "All Departments", "All Levels").IsSuccess);

        RegistrationService regSvc = new(store, policySvc);

        // Wrong department (Computer Science student cannot take Mechanical Engineering Fluid Mechanics)
        Assert.False(regSvc.Register(csYear1.Id, "MEE101").IsSuccess);
        // Wrong level (Year 1 student cannot take Year 2 Data Structures)
        Assert.False(regSvc.Register(csYear1.Id, "CSC201").IsSuccess);
        // Matching department + level AND general university elective succeed
        Assert.True(regSvc.Register(csYear1.Id, "CSC101").IsSuccess);
        Assert.True(regSvc.Register(csYear1.Id, "GST101").IsSuccess);
    }
}

using Quorum.Data.Models;
using Quorum.Logic.Services;
using Quorum.Tests.Fakes;

namespace Quorum.Tests;

public class AuthServiceTests
{
    private readonly InMemoryDataStore _store;
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _store = new InMemoryDataStore();
        _auth = new AuthService(_store);
    }

    [Fact]
    public void RegisterStudent_ValidDetails_CreatesAccount()
    {
        OperationResult result = _auth.RegisterStudent(
            "Semire Ajayi",
            "semire",
            "password123",
            "PAU123",
            "semire@pau.edu.ng",
            "Computer Science",
            "200 Level"
        );

        Assert.True(result.IsSuccess);
        Assert.Single(_store.Users);

        Student student = Assert.IsType<Student>(
            _store.Users[0]
        );

        Assert.Equal("PAU123", student.MatricNumber);
        Assert.Equal("semire@pau.edu.ng", student.Email);
        Assert.Equal("Computer Science", student.Department);
        Assert.Equal("200 Level", student.Level);
        Assert.Equal(UserRole.Student, student.Role);
    }

    [Fact]
    public void RegisterStudent_DuplicateUsername_Fails()
    {
        _auth.RegisterStudent(
            "First Student",
            "student",
            "password123",
            "PAU001",
            "first@pau.edu.ng",
            "Computer Science",
            "100 Level"
        );

        OperationResult result = _auth.RegisterStudent(
            "Second Student",
            "STUDENT",
            "password456",
            "PAU002",
            "second@pau.edu.ng",
            "Computer Science",
            "100 Level"
        );

        Assert.False(result.IsSuccess);
        Assert.Single(_store.Users);
    }

    [Fact]
    public void RegisterStudent_DuplicateMatricNumber_Fails()
    {
        _auth.RegisterStudent(
            "First Student",
            "student1",
            "password123",
            "PAU001",
            "first@pau.edu.ng",
            "Computer Science",
            "100 Level"
        );

        OperationResult result = _auth.RegisterStudent(
            "Second Student",
            "student2",
            "password456",
            "pau001",
            "second@pau.edu.ng",
            "Computer Science",
            "100 Level"
        );

        Assert.False(result.IsSuccess);
        Assert.Single(_store.Users);
    }

    [Fact]
    public void RegisterTeacher_ValidDetails_CreatesTeacher()
    {
        OperationResult result = _auth.RegisterTeacher(
            "Teacher One",
            "teacher1",
            "password123",
            "teacher1@pau.edu.ng",
            "Computer Science"
        );

        Assert.True(result.IsSuccess);
        Assert.Single(_store.Users);
        Assert.Equal(UserRole.Teacher, _store.Users[0].Role);
    }

    [Fact]
    public void RegisterTeacher_DuplicateUsername_Fails()
    {
        _auth.RegisterTeacher(
            "Teacher One",
            "teacher",
            "password123",
            "t1@pau.edu.ng",
            "Computer Science"
        );

        OperationResult result = _auth.RegisterTeacher(
            "Teacher Two",
            "TEACHER",
            "password456",
            "t2@pau.edu.ng",
            "Computer Science"
        );

        Assert.False(result.IsSuccess);
        Assert.Single(_store.Users);
    }

    [Fact]
    public void RegisterStudent_MissingFields_Fails()
    {
        OperationResult result = _auth.RegisterStudent(
            "",
            "student",
            "password123",
            "PAU001",
            "s@pau.edu.ng",
            "Computer Science",
            "100 Level"
        );

        Assert.False(result.IsSuccess);
        Assert.Empty(_store.Users);
    }

    [Fact]
    public void RegisterStudent_MissingEmailOrInvalidDepartmentOrLevel_Fails()
    {
        Assert.False(_auth.RegisterStudent(
            "Student", "s1", "pw", "PAU1", "", "Computer Science", "100 Level").IsSuccess);
        Assert.False(_auth.RegisterStudent(
            "Student", "s2", "pw", "PAU2", "s2@pau.edu.ng", "Astrophysics", "100 Level").IsSuccess);
        Assert.False(_auth.RegisterStudent(
            "Student", "s3", "pw", "PAU3", "s3@pau.edu.ng", "Computer Science", "999 Level").IsSuccess);
        Assert.Empty(_store.Users);
    }

    [Fact]
    public void Login_ValidCredentials_ReturnsUser()
    {
        _auth.RegisterStudent(
            "Semire Ajayi",
            "semire",
            "password123",
            "PAU123",
            "semire@pau.edu.ng",
            "Computer Science",
            "200 Level"
        );

        User? user = _auth.Login(
            "semire",
            "password123"
        );

        Assert.NotNull(user);
        Assert.Equal("semire", user.Username);
    }

    [Fact]
    public void Login_CaseInsensitiveUsername_Succeeds()
    {
        _auth.RegisterStudent(
            "Semire Ajayi",
            "semire",
            "password123",
            "PAU123",
            "semire@pau.edu.ng",
            "Computer Science",
            "200 Level"
        );

        User? user = _auth.Login(
            "SEMIRE",
            "password123"
        );

        Assert.NotNull(user);
    }

    [Fact]
    public void Login_WrongPassword_ReturnsNull()
    {
        _auth.RegisterStudent(
            "Semire Ajayi",
            "semire",
            "password123",
            "PAU123",
            "semire@pau.edu.ng",
            "Computer Science",
            "200 Level"
        );

        User? user = _auth.Login(
            "semire",
            "wrongpassword"
        );

        Assert.Null(user);
    }

    [Fact]
    public void Login_UnknownUsername_ReturnsNull()
    {
        User? user = _auth.Login(
            "unknown",
            "password123"
        );

        Assert.Null(user);
    }

    [Fact]
    public void PasswordHasher_SamePassword_UsesDifferentSalts()
    {
        var first = PasswordHasher.HashPassword("password123");
        var second = PasswordHasher.HashPassword("password123");

        Assert.NotEqual(first.Salt, second.Salt);
        Assert.NotEqual(first.Hash, second.Hash);

        Assert.True(
            PasswordHasher.VerifyPassword(
                "password123",
                first.Hash,
                first.Salt
            )
        );
    }
}

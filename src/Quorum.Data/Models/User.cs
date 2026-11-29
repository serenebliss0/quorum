namespace Quorum.Data.Models;

public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string Salt { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public string Email { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    public string ProfilePhotoPath { get; set; } = string.Empty;
}
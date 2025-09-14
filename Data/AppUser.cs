using System.ComponentModel.DataAnnotations;

namespace Win_Forms_App.Data;

public class AppUser
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    // For demo simplicity; in production store salted hash
    [MaxLength(200)]
    public string Password { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    // optional profile
    [MaxLength(200)]
    public string? FullName { get; set; }

    // extended profile
    [MaxLength(100)]
    public string? Department { get; set; }

    [MaxLength(40)]
    public string? Phone { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }
}

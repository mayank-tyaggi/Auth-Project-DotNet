using Auth.Common.Enums;

namespace Auth.Repository.Dtos;

/// <summary>
/// Repository-layer DTO. This is the shape consumed and produced by
/// <see cref="Auth.Repository.Interfaces.IUserRepository"/>. Includes
/// PasswordHash because the Business layer needs it to verify logins
/// and to seed it on register.
/// </summary>
public class UserDto
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime CreatedAt { get; set; }
}

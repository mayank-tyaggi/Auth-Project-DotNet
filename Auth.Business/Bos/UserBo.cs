using Auth.Common.Enums;

namespace Auth.Business.Bos;

/// <summary>
/// Business Object representing a user as the BLL sees it.
/// Deliberately does NOT carry PasswordHash — that field lives only at the
/// Repository boundary.
/// </summary>
public class UserBo
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime CreatedAt { get; set; }
}

using Auth.Business.Bos;
using Auth.Repository.Dtos;
using Auth.Utilities.Models;

namespace Auth.Business.Mappers;

/// <summary>
/// Business layer mapper. Converts between:
///   - UserDto (repository boundary) ↔ UserBo (BLL model)
///   - RegisterBo + hashed password   → UserDto (for inserts)
///   - UserBo                         → TokenSubject (for JWT issuance)
/// </summary>
public static class UserBusinessMapper
{
    public static UserBo ToBo(this UserDto dto) => new()
    {
        Id = dto.Id,
        UserName = dto.UserName,
        Email = dto.Email,
        Role = dto.Role,
        CreatedAt = dto.CreatedAt
    };

    public static UserDto ToInsertDto(this RegisterBo bo, string passwordHash) => new()
    {
        UserName = bo.UserName,
        Email = bo.Email,
        PasswordHash = passwordHash,
        Role = bo.Role,
        CreatedAt = DateTime.UtcNow
    };

    public static TokenSubject ToTokenSubject(this UserBo bo) =>
        new(bo.Id, bo.UserName, bo.Email, bo.Role);
}

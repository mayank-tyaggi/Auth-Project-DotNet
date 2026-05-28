using Auth.Repository.Dtos;
using Auth.Repository.Entities;

namespace Auth.Repository.Mappers;

/// <summary>
/// UserEntity ↔ UserDto. Lives inside the repository layer because that is the
/// only place the entity type is allowed to leak out as a DTO.
/// </summary>
public static class UserEntityMapper
{
    public static UserDto ToDto(this UserEntity entity) => new()
    {
        Id = entity.Id,
        UserName = entity.UserName,
        Email = entity.Email,
        PasswordHash = entity.PasswordHash,
        Role = entity.Role,
        CreatedAt = entity.CreatedAt
    };

    public static UserEntity ToEntity(this UserDto dto) => new()
    {
        Id = dto.Id,
        UserName = dto.UserName,
        Email = dto.Email,
        PasswordHash = dto.PasswordHash,
        Role = dto.Role,
        CreatedAt = dto.CreatedAt == default ? DateTime.UtcNow : dto.CreatedAt
    };
}

using Auth.Repository.Dtos;

namespace Auth.Repository.Interfaces;

/// <summary>
/// All inputs and outputs are <see cref="UserDto"/>. The Entity type never
/// leaves this layer.
/// </summary>
public interface IUserRepository
{
    Task<UserDto?> GetByEmailAsync(string email);
    Task<UserDto?> GetByUserNameAsync(string userName);
    Task<UserDto?> GetByIdAsync(int id);
    Task<bool> EmailExistsAsync(string email);
    Task<bool> UserNameExistsAsync(string userName);
    Task<IReadOnlyList<UserDto>> GetAllAsync();

    /// <summary>Persists a new user and returns the stored DTO (Id populated).</summary>
    Task<UserDto> AddAsync(UserDto dto);
}

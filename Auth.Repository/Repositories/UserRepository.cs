using Auth.Repository.Data;
using Auth.Repository.Dtos;
using Auth.Repository.Interfaces;
using Auth.Repository.Mappers;
using Microsoft.EntityFrameworkCore;

namespace Auth.Repository.Implementations;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<UserDto?> GetByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;

        var entity = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email);

        return entity?.ToDto();
    }

    public async Task<UserDto?> GetByUserNameAsync(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName)) return null;

        var entity = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserName == userName);

        return entity?.ToDto();
    }

    public async Task<UserDto?> GetByIdAsync(int id)
    {
        var entity = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        return entity?.ToDto();
    }

    public Task<bool> EmailExistsAsync(string email) =>
        string.IsNullOrWhiteSpace(email)
            ? Task.FromResult(false)
            : _db.Users.AnyAsync(u => u.Email == email);

    public Task<bool> UserNameExistsAsync(string userName) =>
        string.IsNullOrWhiteSpace(userName)
            ? Task.FromResult(false)
            : _db.Users.AnyAsync(u => u.UserName == userName);

    public async Task<IReadOnlyList<UserDto>> GetAllAsync()
    {
        var entities = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .ToListAsync();

        return entities.Select(e => e.ToDto()).ToList();
    }

    public async Task<UserDto> AddAsync(UserDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var entity = dto.ToEntity();
        _db.Users.Add(entity);
        await _db.SaveChangesAsync();
        return entity.ToDto();
    }
}

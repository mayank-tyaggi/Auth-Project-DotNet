using Auth.Business.Bos;
using Auth.Business.Interfaces;
using Auth.Business.Mappers;
using Auth.Common.Exceptions;
using Auth.Repository.Interfaces;

namespace Auth.Business.Implementations;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<IReadOnlyList<UserBo>> GetAllUsersAsync()
    {
        var dtos = await _userRepository.GetAllAsync();
        return dtos.Select(d => d.ToBo()).ToList();
    }

    public async Task<UserBo> GetUserDetailsAsync(int userId)
    {
        if (userId <= 0)
            throw new AuthException("Invalid user id.", 400);

        var dto = await _userRepository.GetByIdAsync(userId);
        if (dto is null)
            throw new AuthException("User not found.", 404);

        return dto.ToBo();
    }
}

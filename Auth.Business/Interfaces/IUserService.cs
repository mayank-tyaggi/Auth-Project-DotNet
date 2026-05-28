using Auth.Business.Bos;

namespace Auth.Business.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserBo>> GetAllUsersAsync();
    Task<UserBo> GetUserDetailsAsync(int userId);
}

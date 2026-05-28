using Auth.Business.Bos;

namespace Auth.Business.Interfaces;

public interface IAuthService
{
    Task<AuthResultBo> RegisterAsync(RegisterBo bo);
    Task<AuthResultBo> LoginAsync(LoginBo bo);
}

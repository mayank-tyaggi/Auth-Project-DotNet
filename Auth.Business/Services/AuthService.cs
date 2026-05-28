using Auth.Business.Bos;
using Auth.Business.Interfaces;
using Auth.Business.Mappers;
using Auth.Common.Exceptions;
using Auth.Repository.Interfaces;
using Auth.Utilities.Interfaces;

namespace Auth.Business.Implementations;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtService _jwtService;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtService jwtService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
    }

    public async Task<AuthResultBo> RegisterAsync(RegisterBo bo)
    {
        ArgumentNullException.ThrowIfNull(bo);

        // Normalisation
        bo.Email = bo.Email.Trim().ToLowerInvariant();
        bo.UserName = bo.UserName.Trim();

        // Uniqueness
        if (await _userRepository.EmailExistsAsync(bo.Email))
            throw new AuthException("Email is already registered.", 409);
        if (await _userRepository.UserNameExistsAsync(bo.UserName))
            throw new AuthException("Username is already taken.", 409);

        // Hash + persist (Bo → Dto via mapper)
        var hash = _passwordHasher.Hash(bo.Password);
        var insertDto = bo.ToInsertDto(hash);
        var storedDto = await _userRepository.AddAsync(insertDto);

        // Dto → Bo and issue token
        var userBo = storedDto.ToBo();
        return IssueToken(userBo);
    }

    public async Task<AuthResultBo> LoginAsync(LoginBo bo)
    {
        ArgumentNullException.ThrowIfNull(bo);

        var normalizedEmail = bo.Email.Trim().ToLowerInvariant();

        var dto = await _userRepository.GetByEmailAsync(normalizedEmail);
        if (dto is null)
            throw new AuthException("Invalid email.", 401);

        if (!_passwordHasher.Verify(bo.Password, dto.PasswordHash))
            throw new AuthException("Invalid password.", 401);

        var userBo = dto.ToBo();
        return IssueToken(userBo);
    }

    private AuthResultBo IssueToken(UserBo user)
    {
        var token = _jwtService.GenerateToken(user.ToTokenSubject());
        return new AuthResultBo
        {
            Token = token.Token,
            ExpiresAt = token.ExpiresAt,
            UserName = user.UserName,
            Email = user.Email,
            Role = user.Role
        };
    }
}

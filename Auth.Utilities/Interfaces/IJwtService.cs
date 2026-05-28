using Auth.Utilities.Models;

namespace Auth.Utilities.Interfaces;

public interface IJwtService
{
    TokenResult GenerateToken(TokenSubject subject);
}

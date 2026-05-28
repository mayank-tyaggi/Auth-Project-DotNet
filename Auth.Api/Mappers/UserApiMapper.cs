using Auth.Api.RequestModels;
using Auth.Api.ResponseModels;
using Auth.Business.Bos;

namespace Auth.Api.Mappers;

/// <summary>
/// API layer mapper. Converts between:
///   RegisterRequestModel → RegisterBo
///   LoginRequestModel    → LoginBo
///   AuthResultBo         → AuthResponseModel
///   UserBo               → UserResponseModel
/// </summary>
public static class UserApiMapper
{
    public static RegisterBo ToBo(this RegisterRequestModel request) => new()
    {
        UserName = request.UserName,
        Email = request.Email,
        Password = request.Password,
        Role = request.Role
    };

    public static LoginBo ToBo(this LoginRequestModel request) => new()
    {
        Email = request.Email,
        Password = request.Password
    };

    public static AuthResponseModel ToResponse(this AuthResultBo bo) => new()
    {
        Token = bo.Token,
        ExpiresAt = bo.ExpiresAt,
        UserName = bo.UserName,
        Email = bo.Email,
        Role = bo.Role
    };

    public static UserResponseModel ToResponse(this UserBo bo) => new()
    {
        Id = bo.Id,
        UserName = bo.UserName,
        Email = bo.Email,
        Role = bo.Role,
        CreatedAt = bo.CreatedAt
    };
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Auth.Api.Mappers;
using Auth.Business.Interfaces;
using Auth.Common.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>Admin-only. Returns every user.</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll()
    {
        var bos = await _userService.GetAllUsersAsync();
        var response = bos.Select(b => b.ToResponse()).ToList();
        return Ok(response);
    }

    /// <summary>Returns the current authenticated user (read from the JWT).</summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var userId = GetCurrentUserId();
        var userBo = await _userService.GetUserDetailsAsync(userId);
        return Ok(userBo.ToResponse());
    }

    private int GetCurrentUserId()
    {
        // JwtBearer default mapping translates "sub" → ClaimTypes.NameIdentifier
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(raw, out var id) || id <= 0)
            throw new AuthException("Token does not contain a valid user id.", 401);

        return id;
    }
}

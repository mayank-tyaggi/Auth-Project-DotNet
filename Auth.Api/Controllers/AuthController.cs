using Auth.Api.Mappers;
using Auth.Api.RequestModels;
using Auth.Business.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestModel request)
    {
        // Request → Bo
        var registerBo = request.ToBo();

        // Bo in / Bo out across the BLL
        var resultBo = await _authService.RegisterAsync(registerBo);

        // Bo → Response
        var response = resultBo.ToResponse();
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestModel request)
    {
        var loginBo = request.ToBo();
        var resultBo = await _authService.LoginAsync(loginBo);
        var response = resultBo.ToResponse();
        return Ok(response);
    }
}

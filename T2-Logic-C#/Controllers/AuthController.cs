using Microsoft.AspNetCore.Mvc;
using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;

namespace TtoT_Logic_Server.Controllers;

[ApiController]
[Route("[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthLogic authLogic;
    private readonly ITokenService tokenService;

    public AuthController(IAuthLogic authLogic, ITokenService tokenService)
    {
        this.authLogic = authLogic;
        this.tokenService = tokenService;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request)
    {
        UserDto? user = await authLogic.LoginAsync(request);
        if (user == null)
        {
            return Unauthorized("invalid username or password");
        }
        return Ok(new LoginResponseDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Token = tokenService.CreateToken(user)
        });
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register([FromBody] RegisterRequestDto request)
    {
        try
        {
            UserDto user = await authLogic.RegisterAsync(request);
            return Ok(user);
        }
        catch (ArgumentException e)
        {
            return BadRequest(e.Message);
        }
        catch (InvalidOperationException e)
        {
            return Conflict(e.Message);
        }
    }
}
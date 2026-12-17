using Microsoft.AspNetCore.Mvc;
using TtoT_Logic_Server.Controllers;
using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;
using TtoT_Logic_Server.Models;
using TtoT_Logic_Server.Tests.Doubles;

namespace TtoT_Logic_Server.Tests.Controllers;

public class AuthControllerTests
{
    private readonly SpyUserDataClient dataClient = new();
    private readonly AuthController controller;

    public AuthControllerTests()
    {
        controller = new AuthController(new AuthLogic(dataClient), new StubTokenService());
    }

    [Fact]
    public async Task LoginZero()
    {
        ActionResult<LoginResponseDto> result = await controller.Login(new LoginRequestDto());

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact]
    public async Task LoginOne()
    {
        dataClient.Users.Add(new User { Id = 7, UserName = "victor", Password = "1234" });

        ActionResult<LoginResponseDto> result =
            await controller.Login(new LoginRequestDto { UserName = "victor", Password = "1234" });

        OkObjectResult ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal("test token", ((LoginResponseDto)ok.Value!).Token);
    }

    [Fact]
    public async Task RegisterExceptionNameIsTaken()
    {
        RegisterRequestDto request = new() { UserName = "victor", Password = "1234", ConfirmPassword = "1234" };
        await controller.Register(request);

        ActionResult<UserDto> result = await controller.Register(request);

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    private class StubTokenService : ITokenService
    {
        public string CreateToken(UserDto user) => "test token";
    }
}

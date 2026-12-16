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
    public async Task LoginZeroGives401()
    {
        ActionResult<LoginResponseDto> result = await controller.Login(new LoginRequestDto());

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact]
    public async Task LoginOneGivesAToken()
    {
        dataClient.Users.Add(new User { Id = 7, UserName = "victor", Password = "1234" });

        ActionResult<LoginResponseDto> result =
            await controller.Login(new LoginRequestDto { UserName = "victor", Password = "1234" });

        OkObjectResult ok = Assert.IsType<OkObjectResult>(result.Result);
        LoginResponseDto response = Assert.IsType<LoginResponseDto>(ok.Value);
        Assert.Equal(7, response.Id);
        Assert.Equal("victor", response.UserName);
        Assert.Equal("token for victor", response.Token);
    }

    [Fact]
    public async Task RegisterZeroGives400()
    {
        ActionResult<UserDto> result = await controller.Register(new RegisterRequestDto());

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task RegisterOne()
    {
        ActionResult<UserDto> result = await controller.Register(NewUser("victor"));

        OkObjectResult ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal("victor", Assert.IsType<UserDto>(ok.Value).UserName);
    }

    [Fact]
    public async Task RegisterExceptionNameIsTakenGives409()
    {
        await controller.Register(NewUser("victor"));

        ActionResult<UserDto> result = await controller.Register(NewUser("victor"));

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    private static RegisterRequestDto NewUser(string userName) =>
        new() { UserName = userName, Password = "1234", ConfirmPassword = "1234" };

    private class StubTokenService : ITokenService
    {
        public string CreateToken(UserDto user) => "token for " + user.UserName;
    }
}

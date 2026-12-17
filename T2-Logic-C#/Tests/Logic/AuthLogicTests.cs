using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;
using TtoT_Logic_Server.Models;
using TtoT_Logic_Server.Tests.Doubles;

namespace TtoT_Logic_Server.Tests.Logic;

public class AuthLogicTests
{
    private readonly SpyUserDataClient dataClient = new();
    private readonly AuthLogic logic;

    public AuthLogicTests()
    {
        logic = new AuthLogic(dataClient);
    }

    [Fact]
    public async Task LoginZero()
    {
        Assert.Null(await Login("victor", "1234"));
    }

    [Fact]
    public async Task LoginOne()
    {
        AddVictor();

        UserDto? result = await Login("victor", "1234");

        Assert.Equal(7, result!.Id);
    }

    [Fact]
    public async Task LoginExceptionWrongPassword()
    {
        AddVictor();

        Assert.Null(await Login("victor", "123"));
    }

    [Fact]
    public async Task RegisterOne()
    {
        UserDto result = await Register(" victor ", "1234", "1234");

        Assert.Equal("victor", result.UserName);
        Assert.Single(dataClient.Users);
    }

    [Theory]
    [InlineData("", "1234", "1234")]
    [InlineData("victor", "", "")]
    [InlineData("victor", "1234", "123")]
    public async Task RegisterExceptionBadInput(string userName, string password, string confirm)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Register(userName, password, confirm));
        Assert.Empty(dataClient.Users);
    }

    [Fact]
    public async Task RegisterExceptionNameIsTaken()
    {
        AddVictor();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Register("victor", "5678", "5678"));
    }

    private void AddVictor() =>
        dataClient.Users.Add(new User { Id = 7, UserName = "victor", Password = "1234" });

    private Task<UserDto?> Login(string userName, string password) =>
        logic.LoginAsync(new LoginRequestDto { UserName = userName, Password = password });

    private Task<UserDto> Register(string userName, string password, string confirm) =>
        logic.RegisterAsync(new RegisterRequestDto { UserName = userName, Password = password, ConfirmPassword = confirm });
}

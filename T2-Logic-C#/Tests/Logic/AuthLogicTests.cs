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

    [Theory]
    [InlineData("", "1234")]
    [InlineData("   ", "1234")]
    [InlineData("victor", "")]
    public async Task LoginZeroEmptyFieldsDoNotAskT3(string userName, string password)
    {
        Assert.Null(await Login(userName, password));
        Assert.False(dataClient.WasCalled);
    }

    [Fact]
    public async Task LoginZeroNoUsersExist()
    {
        Assert.Null(await Login("victor", "1234"));
    }

    [Fact]
    public async Task LoginOne()
    {
        AddUser(7, "victor", "1234");

        UserDto? result = await Login("victor", "1234");

        Assert.Equal(7, result!.Id);
        Assert.Equal("victor", result.UserName);
    }

    [Fact]
    public async Task LoginManyFindsTheRightUser()
    {
        AddUser(1, "victor", "1");
        AddUser(2, "bator", "2");
        AddUser(3, "martin", "3");

        UserDto? result = await Login("bator", "2");

        Assert.Equal(2, result!.Id);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12345")]
    [InlineData("1234 ")]
    public async Task LoginBoundaryAlmostTheRightPassword(string password)
    {
        AddUser(7, "victor", "1234");

        Assert.Null(await Login("victor", password));
    }

    [Fact]
    public async Task LoginBoundaryPasswordIsCaseSensitive()
    {
        AddUser(7, "victor", "abcd");

        Assert.Null(await Login("victor", "ABCD"));
    }

    [Theory]
    [InlineData("", "1234", "1234")]
    [InlineData("   ", "1234", "1234")]
    [InlineData("victor", "", "")]
    public async Task RegisterZeroEmptyFields(string userName, string password, string confirm)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Register(userName, password, confirm));
        Assert.False(dataClient.WasCalled);
    }

    [Fact]
    public async Task RegisterOneNameIsTrimmed()
    {
        UserDto result = await Register("  victor ", "1234", "1234");

        Assert.Equal("victor", result.UserName);
        Assert.Equal("1234", Assert.Single(dataClient.Users).Password);
    }

    [Fact]
    public async Task RegisterMany()
    {
        await Register("victor", "1", "1");
        await Register("bator", "2", "2");
        await Register("martin", "3", "3");

        Assert.Equal(["victor", "bator", "martin"], dataClient.Users.Select(u => u.UserName));
    }

    [Theory]
    [InlineData("1234", "123")]
    [InlineData("1234", "")]
    [InlineData("abcd", "ABCD")]
    public async Task RegisterExceptionPasswordsDoNotMatch(string password, string confirm)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Register("victor", password, confirm));
        Assert.Empty(dataClient.Users);
    }

    [Fact]
    public async Task RegisterExceptionNameIsTaken()
    {
        AddUser(7, "victor", "1234");

        await Assert.ThrowsAsync<InvalidOperationException>(() => Register("victor", "5678", "5678"));
        Assert.Single(dataClient.Users);
    }

    private void AddUser(int id, string userName, string password) =>
        dataClient.Users.Add(new User { Id = id, UserName = userName, Password = password });

    private Task<UserDto?> Login(string userName, string password) =>
        logic.LoginAsync(new LoginRequestDto { UserName = userName, Password = password });

    private Task<UserDto> Register(string userName, string password, string confirm) =>
        logic.RegisterAsync(new RegisterRequestDto { UserName = userName, Password = password, ConfirmPassword = confirm });
}

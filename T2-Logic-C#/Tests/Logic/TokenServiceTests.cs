using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;

namespace TtoT_Logic_Server.Tests.Logic;

public class TokenServiceTests
{
    private readonly UserDto victor = new() { Id = 7, UserName = "victor" };

    [Fact]
    public void CreateTokenOne()
    {
        JsonWebToken token = new(Service("only-for-unit-tests-0123456789abcdef").CreateToken(victor));

        Assert.Equal("7", token.GetClaim(ClaimTypes.NameIdentifier).Value);
        Assert.Equal("victor", token.GetClaim(ClaimTypes.Name).Value);
    }

    [Fact]
    public void CreateTokenExceptionKeyTooShort()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Service("short").CreateToken(victor));
    }

    private static TokenService Service(string key)
    {
        Dictionary<string, string?> settings = new() { ["Jwt:Key"] = key };
        return new TokenService(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
    }
}

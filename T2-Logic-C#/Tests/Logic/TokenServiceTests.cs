using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;

namespace TtoT_Logic_Server.Tests.Logic;

public class TokenServiceTests
{
    private const string TestKey = "only-for-unit-tests-0123456789abcdef";

    private static readonly UserDto Victor = new() { Id = 7, UserName = "victor" };

    [Fact]
    public void CreateTokenZeroUserWithoutNameStillGetsAToken()
    {
        JsonWebToken token = Read(Service().CreateToken(new UserDto()));

        Assert.Equal("0", token.GetClaim(ClaimTypes.NameIdentifier).Value);
        Assert.Equal("", token.GetClaim(ClaimTypes.Name).Value);
    }

    [Fact]
    public void CreateTokenOneHoldsTheUser()
    {
        JsonWebToken token = Read(Service().CreateToken(Victor));

        Assert.Equal("7", token.GetClaim(ClaimTypes.NameIdentifier).Value);
        Assert.Equal("victor", token.GetClaim(ClaimTypes.Name).Value);
        Assert.Equal("test-issuer", token.Issuer);
        Assert.Equal("test-audience", Assert.Single(token.Audiences));
    }

    [Fact]
    public void CreateTokenManyUsersGetTheirOwnToken()
    {
        TokenService service = Service();

        string first = service.CreateToken(Victor);
        string second = service.CreateToken(new UserDto { Id = 8, UserName = "bator" });

        Assert.Equal("7", Read(first).GetClaim(ClaimTypes.NameIdentifier).Value);
        Assert.Equal("8", Read(second).GetClaim(ClaimTypes.NameIdentifier).Value);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("30", 30)]
    [InlineData(null, 7)]
    public void CreateTokenBoundaryExpiryDate(string? setting, int days)
    {
        DateTime before = DateTime.UtcNow.AddDays(days);

        JsonWebToken token = Read(Service(expiresDays: setting).CreateToken(Victor));

        Assert.InRange(token.ValidTo, before.AddSeconds(-1), DateTime.UtcNow.AddDays(days));
    }

    [Theory]
    [InlineData(TestKey, true)]
    [InlineData("some-other-key-0123456789abcdefghij", false)]
    public async Task CreateTokenBoundaryOnlyTheRightKeyFits(string key, bool valid)
    {
        string token = Service().CreateToken(Victor);

        TokenValidationResult result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "test-issuer",
            ValidAudience = "test-audience",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
        });

        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public void CreateTokenExceptionNoKey()
    {
        Assert.Throws<ArgumentNullException>(() => Service(key: null).CreateToken(Victor));
    }

    [Fact]
    public void CreateTokenExceptionKeyTooShort()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Service(key: "short").CreateToken(Victor));
    }

    private static TokenService Service(string? key = TestKey, string? expiresDays = null)
    {
        Dictionary<string, string?> settings = new()
        {
            ["Jwt:Key"] = key,
            ["Jwt:Issuer"] = "test-issuer",
            ["Jwt:Audience"] = "test-audience"
        };
        if (expiresDays != null)
        {
            settings["Jwt:ExpiresDays"] = expiresDays;
        }
        return new TokenService(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
    }

    private static JsonWebToken Read(string token) => new(token);
}

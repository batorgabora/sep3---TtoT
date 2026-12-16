using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TtoT_Logic_Server.Controllers;
using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Tests.Doubles;

namespace TtoT_Logic_Server.Tests.Controllers;

public class ItemsControllerTests
{
    private readonly StubItemLogic logic = new();
    private readonly ItemsController controller;

    public ItemsControllerTests()
    {
        controller = new ItemsController(logic);
        LogInAs("7");
    }

    [Fact]
    public async Task GetAllZero()
    {
        Assert.Empty(OkValue(await controller.GetAll()));
    }

    [Fact]
    public async Task GetAllOne()
    {
        logic.Item = new ItemDto { Id = 1 };

        Assert.Equal(1, Assert.Single(OkValue(await controller.GetAll())).Id);
    }

    [Fact]
    public async Task GetPageOne()
    {
        Assert.NotNull(OkValue(await controller.GetPage(new ItemQueryDto())));
    }

    [Fact]
    public async Task GetPageExceptionGives400()
    {
        logic.Error = new ArgumentException("bad filter");

        AssertError(400, "bad filter", (await controller.GetPage(new ItemQueryDto())).Result);
    }

    [Fact]
    public async Task GetByIdZeroGives404()
    {
        AssertError(404, "item with id 1 not found", (await controller.GetById(1)).Result);
    }

    [Fact]
    public async Task GetByIdOne()
    {
        logic.Item = new ItemDto { Id = 1 };

        Assert.Equal(1, OkValue(await controller.GetById(1)).Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not a number")]
    public async Task CreateZeroWithoutAUserIdGives401(string? userId)
    {
        LogInAs(userId);

        ActionResult<ItemDto> result = await controller.Create(new CreateItemDto());

        Assert.IsType<UnauthorizedResult>(result.Result);
        Assert.Null(logic.Created);
    }

    [Fact]
    public async Task CreateOneUploaderComesFromTheToken()
    {
        logic.Item = new ItemDto { Id = 1 };

        ActionResult<ItemDto> result = await controller.Create(new CreateItemDto { UploaderId = 99 });

        Assert.Equal(1, OkValue(result).Id);
        Assert.Equal(7, logic.Created!.UploaderId);
    }

    [Fact]
    public async Task CreateExceptionGives400()
    {
        logic.Error = new ArgumentException("name is required");

        AssertError(400, "name is required", (await controller.Create(new CreateItemDto())).Result);
    }

    [Fact]
    public async Task UpdateZeroWithoutAUserIdGives401()
    {
        LogInAs(null);

        ActionResult<ItemDto> result = await controller.Update(1, new UpdateItemDto());

        Assert.IsType<UnauthorizedResult>(result.Result);
        Assert.Null(logic.UserId);
    }

    [Fact]
    public async Task UpdateOne()
    {
        logic.Item = new ItemDto { Id = 1 };

        Assert.Equal(1, OkValue(await controller.Update(1, new UpdateItemDto())).Id);
        Assert.Equal(7, logic.UserId);
    }

    public static TheoryData<Exception, int> UpdateErrors => new()
    {
        { new KeyNotFoundException("nope"), 404 },
        { new UnauthorizedAccessException("nope"), 403 },
        { new ArgumentException("nope"), 400 }
    };

    [Theory]
    [MemberData(nameof(UpdateErrors), DisableDiscoveryEnumeration = true)]
    public async Task UpdateException(Exception error, int statusCode)
    {
        logic.Error = error;

        AssertError(statusCode, "nope", (await controller.Update(1, new UpdateItemDto())).Result);
    }

    [Fact]
    public async Task MarkGoneOne()
    {
        logic.Item = new ItemDto { Id = 1 };

        Assert.Equal(1, OkValue(await controller.MarkGone(1)).Id);
        Assert.True(logic.Gone);
    }

    [Fact]
    public async Task UnmarkGoneOne()
    {
        logic.Item = new ItemDto { Id = 1 };

        Assert.Equal(1, OkValue(await controller.UnmarkGone(1)).Id);
        Assert.False(logic.Gone);
    }

    [Fact]
    public async Task MarkGoneExceptionGives404()
    {
        logic.Error = new KeyNotFoundException("nope");

        AssertError(404, "nope", (await controller.MarkGone(1)).Result);
    }

    [Fact]
    public async Task DeleteZeroWithoutAUserIdGives401()
    {
        LogInAs(null);

        Assert.IsType<UnauthorizedResult>(await controller.Delete(1));
        Assert.Null(logic.UserId);
    }

    [Fact]
    public async Task DeleteOneGives204()
    {
        Assert.IsType<NoContentResult>(await controller.Delete(1));
        Assert.Equal(7, logic.UserId);
    }

    public static TheoryData<Exception, int> DeleteErrors => new()
    {
        { new KeyNotFoundException("nope"), 404 },
        { new UnauthorizedAccessException("nope"), 403 }
    };

    [Theory]
    [MemberData(nameof(DeleteErrors), DisableDiscoveryEnumeration = true)]
    public async Task DeleteException(Exception error, int statusCode)
    {
        logic.Error = error;

        AssertError(statusCode, "nope", await controller.Delete(1));
    }

    private void LogInAs(string? userId)
    {
        ClaimsIdentity identity = new("test");
        if (userId != null)
        {
            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, userId));
        }
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }

    private static T OkValue<T>(ActionResult<T> result)
    {
        OkObjectResult ok = Assert.IsType<OkObjectResult>(result.Result);
        return Assert.IsAssignableFrom<T>(ok.Value);
    }

    private static void AssertError(int statusCode, string message, IActionResult? result)
    {
        ObjectResult error = Assert.IsAssignableFrom<ObjectResult>(result);
        Assert.Equal(statusCode, error.StatusCode);
        Assert.Equal(message, error.Value);
    }
}

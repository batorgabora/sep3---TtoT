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
        ClaimsIdentity identity = new(new[] { new Claim(ClaimTypes.NameIdentifier, "7") });
        controller = new ItemsController(logic)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    [Fact]
    public async Task GetByIdZero()
    {
        ActionResult<ItemDto> result = await controller.GetById(1);

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task GetByIdOne()
    {
        logic.Item = new ItemDto { Id = 1 };

        ActionResult<ItemDto> result = await controller.GetById(1);

        Assert.IsType<OkObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateOneUsesIdFromToken()
    {
        await controller.Create(new CreateItemDto { UploaderId = 99 });

        Assert.Equal(7, logic.Created!.UploaderId);
    }

    [Fact]
    public async Task CreateExceptionNotLoggedIn()
    {
        controller.ControllerContext.HttpContext.User = new ClaimsPrincipal();

        ActionResult<ItemDto> result = await controller.Create(new CreateItemDto());

        Assert.IsType<UnauthorizedResult>(result.Result);
    }

    [Fact]
    public async Task DeleteExceptionNotTheOwner()
    {
        logic.Error = new UnauthorizedAccessException("not yours");

        ObjectResult result = Assert.IsType<ObjectResult>(await controller.Delete(1));

        Assert.Equal(403, result.StatusCode);
    }
}

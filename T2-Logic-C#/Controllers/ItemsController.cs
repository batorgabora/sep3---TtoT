using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;

namespace TtoT_Logic_Server.Controllers;

[ApiController]
[Route("[controller]")]
public class ItemsController : ControllerBase
{
    private readonly IItemLogic itemLogic;

    public ItemsController(IItemLogic itemLogic)
    {
        this.itemLogic = itemLogic;
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemDto>>> GetAll()
    {
        List<ItemDto> items = await itemLogic.GetAllAsync();
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ItemDto>> GetById(int id)
    {
        ItemDto? item = await itemLogic.GetByIdAsync(id);

        if (item == null)
        {
            return NotFound($"item with id {id} not found");
        }

        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<ItemDto>> Create([FromBody] CreateItemDto request)
    {
        try
        {
            ItemDto item = await itemLogic.CreateAsync(request);
            return Ok(item);
        }
        catch (ArgumentException e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ItemDto>> Update(int id, [FromBody] UpdateItemDto request)
    {
        int? currentUserId = GetCurrentUserId();
        if (currentUserId == null)
        {
            return Unauthorized("you must be logged in to edit an item");
        }

        try
        {
            ItemDto item = await itemLogic.UpdateAsync(id, request, currentUserId.Value);
            return Ok(item);
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(e.Message);
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, e.Message);
        }
        catch (ArgumentException e)
        {
            return BadRequest(e.Message);
        }
    }

    private int? GetCurrentUserId()
    {
        // with JWT: the user id comes from the token
        string? value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // TEMPORARY until JWT is in: fall back to the X-User-Id header sent by Blazor. delete this line then
        value ??= Request.Headers["X-User-Id"].FirstOrDefault();

        return int.TryParse(value, out int userId) ? userId : null;
    }
}
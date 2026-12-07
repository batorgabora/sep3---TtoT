using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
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

    [HttpGet("page")]
    public async Task<ActionResult<ItemPageDto>> GetPage([FromQuery] ItemQueryDto query)
    {
        try
        {
            return Ok(await itemLogic.GetPageAsync(query));
        }
        catch (ArgumentException e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("uploaders")]
    public async Task<ActionResult<List<UploaderDto>>> SearchUploaders([FromQuery] string? search)
    {
        return Ok(await itemLogic.SearchUploadersAsync(search));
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
    [Authorize]
    public async Task<ActionResult<ItemDto>> Create([FromBody] CreateItemDto request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            return Unauthorized();
        }
        request.UploaderId = userId;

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
    [Authorize]
    public async Task<ActionResult<ItemDto>> Update(int id, [FromBody] UpdateItemDto request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            return Unauthorized();
        }

        try
        {
            ItemDto item = await itemLogic.UpdateAsync(id, request, userId);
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

    [HttpPost("{id:int}/gone")]
    [Authorize]
    public Task<ActionResult<ItemDto>> MarkGone(int id) => SetGone(id, true);

    [HttpDelete("{id:int}/gone")]
    [Authorize]
    public Task<ActionResult<ItemDto>> UnmarkGone(int id) => SetGone(id, false);

    private async Task<ActionResult<ItemDto>> SetGone(int id, bool gone)
    {
        try
        {
            return Ok(await itemLogic.SetGoneAsync(id, gone));
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(e.Message);
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            return Unauthorized();
        }

        try
        {
            await itemLogic.DeleteAsync(id, userId);
            return NoContent();
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(e.Message);
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, e.Message);
        }
    }
}

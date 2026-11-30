using TtoT_Logic_Server.Dtos;

namespace TtoT_Logic_Server.Logic;

public interface IItemLogic
{
    Task<List<ItemDto>> GetAllAsync();
    Task<ItemDto?> GetByIdAsync(int id);
<<<<<<< HEAD
    Task<ItemDto> CreateAsync(CreateItemDto item);
    Task<ItemDto> UpdateAsync(int id, UpdateItemDto item, int currentUserId);
=======
    Task<ItemDto> CreateAsync(CreateItemDto request);
>>>>>>> origin/main
}
using TtoT_Logic_Server.Data;
using TtoT_Logic_Server.Models;

namespace TtoT_Logic_Server.Tests.Doubles;

public class SpyUserDataClient : IUserDataClient
{
    public List<User> Users { get; } = new();

    public Task<User?> GetByUserNameAsync(string userName) =>
        Task.FromResult(Users.FirstOrDefault(u => u.UserName == userName));

    public Task<User?> GetByIdAsync(int id) => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

    public Task<User?> CreateAsync(string userName, string password)
    {
        if (Users.Any(u => u.UserName == userName))
        {
            return Task.FromResult<User?>(null);
        }

        User user = new() { Id = Users.Count + 1, UserName = userName, Password = password };
        Users.Add(user);
        return Task.FromResult<User?>(user);
    }
}

using TtoT_Logic_Server.Data;
using TtoT_Logic_Server.Models;

namespace TtoT_Logic_Server.Tests.Doubles;

public class SpyUserDataClient : IUserDataClient
{
    public List<User> Users { get; } = new();

    public bool WasCalled { get; private set; }

    public Task<User?> GetByUserNameAsync(string userName)
    {
        WasCalled = true;
        return Task.FromResult(Users.FirstOrDefault(u => u.UserName == userName));
    }

    public Task<User?> GetByIdAsync(int id)
    {
        WasCalled = true;
        return Task.FromResult(Users.FirstOrDefault(u => u.Id == id));
    }

    public Task<User?> CreateAsync(string userName, string password)
    {
        WasCalled = true;
        if (Users.Any(u => u.UserName == userName))
        {
            return Task.FromResult<User?>(null);
        }

        User user = new() { Id = Users.Count + 1, UserName = userName, Password = password };
        Users.Add(user);
        return Task.FromResult<User?>(user);
    }
}

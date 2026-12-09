
using Microsoft.EntityFrameworkCore;
using studenskoZivljenje.Model;

namespace studenskoZivljenje.Storage;

public class Storage : IStorage
{
    private readonly AppDbContext _context = new AppDbContext();

    public bool IsExist(string login)
    {
        return _context.Users.Any(user => user.Login == login);
    }

    public void CreateUser(string login, string hashedPassword)
    {
        var user = new UserEntity
        {
            Login = login,
            PasswordHash = hashedPassword,
            Role = "user"
        };

        _context.Users.Add(user);
        _context.SaveChanges();
    }

    public UserData GetUser(string login)
    {
        var user = _context.Users.FirstOrDefault(user => user.Login == login);

        if (user == null)
        {
            return new UserData(0, "", "", "");
        }

        return new UserData(
            user.Id,
            user.Login,
            user.PasswordHash,
            user.Role
        );
    }

    public void DeleteUser(int id)
    {
        var user = _context.Users.Find(id);

        if (user != null)
        {
            _context.Users.Remove(user);
            _context.SaveChanges();
        }
    }

    public UserData GetUserByRefreshTokenHash(string refreshTokenHash)
        => throw new NotImplementedException();

    public void SaveOrUpdateRefreshToken(string login, string refreshTokenHash, int expiresAt)
        => throw new NotImplementedException();

    public void DropRefreshToken(int id)
        => throw new NotImplementedException();
}

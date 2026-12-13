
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

    public List<Restaurant> SearchRestaurants(string query, string? name, string? type, string? address, bool? delivery, int nameMatchPriority,
        int addressMatchPriority, int menuItemNameMatchPriority, int menuItemTypeMatchPriority)
    {
        throw new NotImplementedException();
    }

    public List<Restaurant> SearchFavoriteRestaurants(string query, int userId, string? name, string? type, string? address, bool? delivery,
        int nameMatchPriority, int addressMatchPriority, int menuItemNameMatchPriority, int menuItemTypeMatchPriority)
    {
        throw new NotImplementedException();
    }

    public void AddRestaurantToUserPriorities(int restaurantId, int userId)
    {
        if (!_context.Users.Any(user => user.Id == userId)) throw new InvalidOperationException("User not found");
        if (!_context.Restaurants.Any(rest => rest.Id == restaurantId)) throw new InvalidOperationException("Restaurant not found");

        _context.UserRestaurants.Add(new UserRestaurantEntity
            {
                UserId = userId,
                RestaurantId = restaurantId
            }
        );
        _context.SaveChanges();
    }

    public void RemoveRestaurantFromUserPriorities(int restaurantId, int userId)
    {
        var entity =
            _context.UserRestaurants.FirstOrDefault(rest => rest.RestaurantId == restaurantId && rest.UserId == userId)
            ?? throw new InvalidOperationException("Relation not found");
        
        _context.UserRestaurants.Remove(entity);
        _context.SaveChanges();
    }

    public List<Restaurant> GetAllRestaurantsFromUserPriorities(int userId)
    {
        var restaurants = _context.UserRestaurants
            .Where(r => r.UserId == userId)
            .Select(r => new Restaurant
            {
                Name = r.RestaurantEntity.Name,
                Address = r.RestaurantEntity.Address,
                City = r.RestaurantEntity.City,
                
                MenuItems = r.RestaurantEntity.MenuItems
                    .Select(m => new MenuItem
                    {
                        Name = m.Name,
                        Type = m.Type.Name
                    })
                    .ToList()
            })
            .ToList();
        return restaurants;
    }
}

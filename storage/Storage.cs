
using Microsoft.EntityFrameworkCore;
using studenskoZivljenje.Model;

namespace studenskoZivljenje.Storage;

public class Storage : IStorage
{
    private readonly AppDbContext _context = new ();

    public Storage()
    {
        _context.Database.Migrate();
    }

    public bool IsExist(string login)
    {
        return _context.Users.Any(user => user.Login == login);
    }

    public void CreateUser(string login, string hashedPassword, string role)
    {
        if (IsExist(login)) return;
        
        var user = new UserEntity
        {
            Login = login,
            PasswordHash = hashedPassword,
            Role = role
        };

        _context.Users.Add(user);
        _context.SaveChanges();
    }

    public UserData? GetUser(string login)
    {
        var user = _context.Users.FirstOrDefault(user => user.Login == login);

        if (user == null)
        {
            return null;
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

    public UserData? GetUserByRefreshTokenHash(string refreshTokenHash)
    {
        var query = _context.RefreshTokens
            .Where(t => t.TokenHash == refreshTokenHash &&
                        t.ExpiresAt > DateTime.UtcNow);

        return Queryable.FirstOrDefault(
            Queryable.Select<RefreshTokenEntity, UserData>(
                query,
                t => new UserData
                (
                    t.User.Id,
                    t.User.Login,
                    t.User.PasswordHash,
                    t.User.Role
                )
            )
        );
    }

    public void SaveOrUpdateRefreshToken(string login, string refreshTokenHash, int expiresAt)
    {
        var token = _context.RefreshTokens
            .FirstOrDefault(t => t.User.Login == login);

        var expirationDate = DateTime.UtcNow.AddDays(expiresAt);

        if (token == null)
        {
            token = new RefreshTokenEntity
            {
                UserId = _context.Users
                    .Where(u => u.Login == login)
                    .Select(u => u.Id)
                    .First()
            };

            _context.RefreshTokens.Add(token);
        }

        token.TokenHash = refreshTokenHash;
        token.ExpiresAt = expirationDate;

        _context.SaveChanges();
    }

    public void DropRefreshToken(int id)
    {
        var token = _context.RefreshTokens.FirstOrDefault(t => t.UserId == id);

        if (token == null)
            return;

        _context.RefreshTokens.Remove(token);
        _context.SaveChanges();
    }

    public void SaveRestaurant(Restaurant restaurant)
    {
        var types = _context.MenuItemTypes
            .ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);

        if (_context.Restaurants.Any(r => r.Name == restaurant.Name)) return;
        
        var restaurantEntity = new RestaurantEntity
        {
            Name = restaurant.Name,
            Address = restaurant.Address,
            City = restaurant.City,
            Price = restaurant.Price,
            Surcharge = restaurant.Surcharge,
            MenuItems = restaurant.MenuItems.Select(m =>
            {
                if (!types.TryGetValue(m.Type, out var type))
                {
                    type = new MenuItemTypeEntity
                    {
                        Name = m.Type
                    };

                    types.Add(m.Type, type);
                }

                return new MenuItemEntity
                {
                    Name = m.Name,
                    Type = type
                };
            }).ToList()
        };
        
        _context.Restaurants.Add(restaurantEntity);
        _context.SaveChanges();
    }

    public void SaveRestaurants(List<Restaurant> restaurants)
    {
        var types = _context.MenuItemTypes
            .ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);
        
        foreach (var restaurant in restaurants)
        {
            if (_context.Restaurants.Any(r => r.Name == restaurant.Name)) continue;
            
            var restaurantEntity = new RestaurantEntity
            {
                Name = restaurant.Name,
                Address = restaurant.Address,
                City = restaurant.City,
                Price = restaurant.Price,
                Surcharge = restaurant.Surcharge,
                MenuItems = restaurant.MenuItems.Select(m =>
                {
                    if (!types.TryGetValue(m.Type, out var type))
                    {
                        type = new MenuItemTypeEntity
                        {
                            Name = m.Type
                        };

                        types.Add(m.Type, type);
                    }

                    return new MenuItemEntity
                    {
                        Name = m.Name,
                        Type = type
                    };
                }).ToList()
            };
            
            _context.Restaurants.Add(restaurantEntity);
        }
        _context.SaveChanges();
    }

    public List<Restaurant> SearchRestaurants(string query, string? name, string? type, string? address, string? city, bool? delivery, int nameMatchPriority,
        int addressMatchPriority, int menuItemNameMatchPriority, int menuItemTypeMatchPriority)
    {
        return Search(
            _context.Restaurants,
            query, name, type, address, city, delivery,
            nameMatchPriority, addressMatchPriority,
            menuItemNameMatchPriority, menuItemTypeMatchPriority
        );
    }

    public List<Restaurant> SearchFavoriteRestaurants(string query, int userId, string? name, string? type, string? address, string? city, bool? delivery,
        int nameMatchPriority, int addressMatchPriority, int menuItemNameMatchPriority, int menuItemTypeMatchPriority)
    {
        return Search(
            _context.Restaurants.Where(r => r.UserRestaurants.Any(u => u.UserId == userId)),
            query, name, type, address, city, delivery,
            nameMatchPriority, addressMatchPriority,
            menuItemNameMatchPriority, menuItemTypeMatchPriority
        );
    }

    public void AddRestaurantToUserPriorities(int restaurantId, int userId)
    {
        if (!_context.Users.Any(user => user.Id == userId)) throw new InvalidOperationException("User not found");
        if (!_context.Restaurants.Any(rest => rest.Id == restaurantId)) throw new InvalidOperationException("Restaurant not found");
        if (_context.UserRestaurants.Any(ur => ur.UserId == userId && ur.RestaurantId == restaurantId)) throw new InvalidOperationException("Already in favorites");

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
                Price = r.RestaurantEntity.Price,
                Surcharge = r.RestaurantEntity.Surcharge,
                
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
    
    private static List<Restaurant> Search(
        IQueryable<RestaurantEntity> restaurants,
        string query,
        string? name,
        string? type,
        string? address,
        string? city,
        bool? delivery,
        int namePriority,
        int addressPriority,
        int menuItemNamePriority,
        int menuItemTypePriority)
    {
        if (!string.IsNullOrWhiteSpace(name))
            restaurants = restaurants.Where(r => r.Name == name);

        if (!string.IsNullOrWhiteSpace(address))
            restaurants = restaurants.Where(r => r.Address == address);
        
        if (!string.IsNullOrWhiteSpace(city))
            restaurants = restaurants.Where(r => r.City.ToLower() == city.ToLower()); // может стоит перенести в индексацию

        if (!string.IsNullOrWhiteSpace(type))
            restaurants = restaurants
                .Where(r => r.MenuItems.Any(m => m.Type.Name == type));

        if (delivery.HasValue)
            restaurants = restaurants.Where(r => 
                r.Name.ToLower().Contains("dostava"));
        
        var candidates = restaurants
            .Include(r => r.MenuItems
                    .Where(m => string.IsNullOrWhiteSpace(type) || m.Type.Name == type))
                .ThenInclude(m => m.Type)
            .ToList();

        var terms = query.Split(' ');
        var normalizedQuery = string.Join(" ", terms);

        var results = candidates
            .Select(r => new
            {
                Restaurant = r,
                Score = CalculateScore(
                    r,
                    terms,
                    normalizedQuery,
                    namePriority,
                    addressPriority,
                    menuItemNamePriority,
                    menuItemTypePriority
                )
            })
            .Where(x => terms.Length == 0 || x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Restaurant.Name)
            .Select(x => new Restaurant
            {
                Name = x.Restaurant.Name,
                Address = x.Restaurant.Address,
                City = x.Restaurant.City,
                Price = x.Restaurant.Price,
                Surcharge = x.Restaurant.Surcharge,

                MenuItems = x.Restaurant.MenuItems.Select(m => new MenuItem
                {
                    Name = m.Name,
                    Type = m.Type.Name
                }).ToList()
            })
            .ToList();

        return results;
    }
    
    private static int CalculateScore(
        RestaurantEntity restaurant,
        string[] terms,
        string normalizedQuery,
        int namePriority,
        int addressPriority,
        int menuItemNamePriority,
        int menuItemTypePriority)
    {
        if (terms.Length == 0)
            return 0;

        var score = 0;

        var pfields = new[]
        {
            (Value: restaurant.Name, Priority: namePriority),
            (Value: restaurant.Address, Priority: addressPriority)
        };

        var menuItemNames = restaurant.MenuItems
            .Select(m => m.Name)
            .ToArray();

        var menuItemTypes = restaurant.MenuItems
            .Select(m => m.Type.Name)
            .ToArray();
        
        foreach (var term in terms)
        {
            foreach (var pfield in pfields)
            {
                if (pfield.Value.Contains(term, StringComparison.OrdinalIgnoreCase))
                    score += pfield.Priority;
            }

            if (menuItemNames.Any(n =>
                    n.Contains(term, StringComparison.OrdinalIgnoreCase)))
                score += menuItemNamePriority;

            if (menuItemTypes.Any(t =>
                    t.Contains(term, StringComparison.OrdinalIgnoreCase)))
                score += menuItemTypePriority;
        }
        
        if (restaurant.Name.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            score += Convert.ToInt32(Math.Pow(namePriority, 2));

        if (restaurant.Address.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            score += Convert.ToInt32(Math.Pow(addressPriority, 2));

        if (menuItemNames.Any(n =>
                n.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase)))
            score += Convert.ToInt32(Math.Pow(menuItemNamePriority, 2));

        if (menuItemTypes.Any(t =>
                t.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase)))
            score += Convert.ToInt32(Math.Pow(menuItemTypePriority, 2));

        return score;
    }
}
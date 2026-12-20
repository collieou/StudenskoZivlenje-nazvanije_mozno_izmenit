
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

    public Task<bool> IsExistAsync(string login)
    {
        return _context.Users.AnyAsync(user => user.Login == login);
    }

    public async Task CreateUserAsync(string login, string hashedPassword, string role)
    {
        if (await IsExistAsync(login)) return;
        
        var user = new UserEntity
        {
            Login = login,
            PasswordHash = hashedPassword,
            Role = role
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
    }

    public async Task<UserData?> GetUserAsync(string login)
    {
        var user = await _context.Users.FirstOrDefaultAsync(user => user.Login == login);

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

    public async Task UpdateUserEmailAsync(int userId, string newEmail)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) throw new Exception("User not found");
        
        if (await IsExistAsync(newEmail))
        {
            if (user.Id != userId) throw new Exception("User with this email already exists");
            throw new Exception("User already have this email");
        }
        
        user.Login = newEmail;
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateUserPasswordAsync(int userId, string oldPasswordHash, string newPasswordHash)
    {
        var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == userId && user.PasswordHash == oldPasswordHash);
        if (user == null) throw new Exception("User not found or invalid password");
        
        user.PasswordHash = newPasswordHash;
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteUserAsync(int id)
    {
        var user = await _context.Users.FindAsync(id);

        if (user != null)
        {
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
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

    public async Task SaveOrUpdateRefreshTokenAsync(string login, string refreshTokenHash, int expiresAt)
    {
        var tokenTask = _context.RefreshTokens
            .FirstOrDefaultAsync(t => t.User.Login == login);

        var expirationDate = DateTime.UtcNow.AddDays(expiresAt);
        
        var token = await tokenTask;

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

        await _context.SaveChangesAsync();
    }

    public async Task DropRefreshTokenAsync(int id)
    {
        var token = await _context.RefreshTokens.FirstOrDefaultAsync(t => t.UserId == id);

        if (token == null)
            return;

        _context.RefreshTokens.Remove(token);
        await _context.SaveChangesAsync();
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

    public async Task SaveRestaurantsAsync(List<Restaurant> restaurants)
    {
        var types = await _context.MenuItemTypes
            .ToDictionaryAsync(t => t.Name, StringComparer.OrdinalIgnoreCase);
        
        foreach (var restaurant in restaurants)
        {
            if (await _context.Restaurants.AnyAsync(r => r.Name == restaurant.Name)) continue;
            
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
        await _context.SaveChangesAsync();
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

    public async Task AddRestaurantToUserPrioritiesAsync(int restaurantId, int userId)
    {
        if (!await _context.Users.AnyAsync(user => user.Id == userId)) throw new InvalidOperationException("User not found");
        if (!await _context.Restaurants.AnyAsync(rest => rest.Id == restaurantId)) throw new InvalidOperationException("Restaurant not found");
        if (await _context.UserRestaurants.AnyAsync(ur => ur.UserId == userId && ur.RestaurantId == restaurantId)) throw new InvalidOperationException("Already in favorites");

        _context.UserRestaurants.Add(new UserRestaurantEntity
            {
                UserId = userId,
                RestaurantId = restaurantId
            }
        );
        await _context.SaveChangesAsync();
    }

    public async Task RemoveRestaurantFromUserPrioritiesAsync(int restaurantId, int userId)
    {
        var entity = await
            _context.UserRestaurants.FirstOrDefaultAsync(rest => rest.RestaurantId == restaurantId && rest.UserId == userId)
            ?? throw new InvalidOperationException("Relation not found");
        
        _context.UserRestaurants.Remove(entity);
        await _context.SaveChangesAsync();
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

    public async Task RateRestaurantFoodAsync(int userId, int foodId, double rate)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId) ?? throw new InvalidOperationException("User not found");
        if (!await _context.MenuItems.AnyAsync(m => m.Id == foodId)) throw new InvalidOperationException("Food not found");
        var possibleExist =
            await _context.UserMenuItemsRatings.FirstOrDefaultAsync(um =>
                um.UserId == userId && um.MenuItemId == foodId);
        if (possibleExist != null)
        {
            possibleExist.Rating = rate;
            await _context.SaveChangesAsync();
            return;
        }

        await _context.UserMenuItemsRatings.AddAsync(new UserMenuItemsRatingEntity
        {
            UserId = user.Id,
            MenuItemId = foodId,
            Rating = rate
        });
        
        await _context.SaveChangesAsync();
    }

    public async Task DeleteMyReviewAsync(int userId, int foodId)
    {
        if (!await _context.Users.AnyAsync(u => u.Id == userId)) throw new InvalidOperationException("User not found");
        if (!await _context.MenuItems.AnyAsync(m => m.Id == foodId)) throw new InvalidOperationException("Food not found");
        
        var review = await _context.UserMenuItemsRatings.FirstOrDefaultAsync(um => um.UserId == userId && um.MenuItemId == foodId);
        if (review == null) throw new InvalidOperationException("Review not found");
        _context.UserMenuItemsRatings.Remove(review);
        await _context.SaveChangesAsync();
    }

    public async Task<List<FoodRating>> GetAllMyReviewsAsync(int userId)
    {
        return await _context.UserMenuItemsRatings.Where(m => m.UserId == userId)
            .Select(um => new FoodRating
            {
                Item = new MenuItem
                {
                    Name = um.MenuItemEntity.Name,
                    Type = um.MenuItemEntity.Type.Name
                },
                Rating = um.Rating
            }).ToListAsync();
    }

    public async Task<double> GetAvgRatingAsync(int foodId)
    {
        var avg = await _context.UserMenuItemsRatings
            .Where(um => um.MenuItemId == foodId)
            .Select(um => (double?)um.Rating)
            .AverageAsync();
        return avg.GetValueOrDefault();
    }
}
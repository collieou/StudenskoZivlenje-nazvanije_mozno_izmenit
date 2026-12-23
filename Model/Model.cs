namespace studenskoZivljenje.Model;

public interface IStorage
{
    Task<bool> IsExistAsync(string login); // проверка есть ли пользователь с таким логином
    Task CreateUserAsync(string login, string hashedPassword, Role role); // создать запись пользователя
    Task<UserData?> GetUserAsync(string login); // передать полную структуру пользователя, без пустых полей
    Task UpdateUserEmailAsync(int userId, string newEmail);
    Task UpdateUserPasswordAsync(int userId, string oldPasswordHash, string newPasswordHash);
    Task DeleteUserAsync(int id); // очевидно
    
    UserData? GetUserByRefreshTokenHash(string refreshTokenHash); // чтоб обновить токены, все методы токенов будут вызываться часто
    Task SaveOrUpdateRefreshTokenAsync(string login, string refreshTokenHash, int expiresAt); // токен обновления, вызывается и для создания записи и для обновления, поле expiresAt в днях от UTC
    Task DropRefreshTokenAsync(int id); // удалить запись о токене

    // void SaveRestaurant(Restaurant restaurant);
    Task SaveRestaurantsAsync(List<Restaurant> restaurants);
    /*
    Грубо говоря, если есть значение по фильтру, оно обязательно, если нет, но совпадение поощаряется 
     */
    List<Restaurant> SearchRestaurants(string query, string? name, string? type, string? address, string? city, bool? delivery, int nameMatchPriority, int addressMatchPriority, int menuItemNameMatchPriority, int menuItemTypeMatchPriority); // поиск по совпадению полей + сортировка по совпадениям/фильтр если переданы в параметрах
    List<Restaurant> SearchFavoriteRestaurants(string query, int userId, string? name, string? type, string? address, string? city, bool? delivery, int nameMatchPriority, int addressMatchPriority, int menuItemNameMatchPriority, int menuItemTypeMatchPriority);
    
    Task AddRestaurantToUserPrioritiesAsync(int restaurantId, int userId);
    Task RemoveRestaurantFromUserPrioritiesAsync(int restaurantId, int userId);
    List<Restaurant> GetAllRestaurantsFromUserPriorities(int userId);

    Task RateRestaurantFoodAsync(int userId, int foodId, double rate);
    Task DeleteMyReviewAsync(int userId, int foodId);
    Task<List<FoodRating>> GetAllMyReviewsAsync(int userId);
    Task<double> GetAvgRatingAsync(int foodId);
}

public interface IParserAsync
{
    Task<List<Restaurant>> ParseFromBasePageAsync(string uri);
}

public class Restaurant
{
    public required string Name { get; set; }
    public required string Address { get; set; }
    public required string City { get; set; }
    public double Price { get; set; }
    public double Surcharge { get; set; }
    public required List<MenuItem> MenuItems { get; set; }
}

public class FoodRating
{
    public required MenuItem Item { get; set; }
    public double Rating { get; set; }
}

public class MenuItem
{
    public required string Name { get; set; }
    public required string Type { get; set; }
}

public record UserData(int Id, string Login, string PasswordHash, Role Role); // id надо будет поменять тип на uuid

public record LoginRequest(string Login, string Password);
public record RefreshRequest(string RefreshToken);
public record UpdatePasswordRequest(string OldPasswordHash, string NewPasswordHash);

public class PasswordService
{
    public string Hash(string password) 
        => BCrypt.Net.BCrypt.HashPassword(password);
    
    public bool Verify(string password, string hash) 
        => BCrypt.Net.BCrypt.Verify(password, hash);
}

public enum Role
{
    Admin,
    User
}
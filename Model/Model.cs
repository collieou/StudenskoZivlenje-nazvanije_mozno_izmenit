namespace studenskoZivljenje.Model;

public interface IStorage
{
    bool IsExist(string login); // проверка есть ли пользователь с таким логином
    void CreateUser(string login, string hashedPassword, string role); // создать запись пользователя
    UserData? GetUser(string login); // передать полную структуру пользователя, без пустых полей
    void DeleteUser(int id); // очевидно
    
    UserData? GetUserByRefreshTokenHash(string refreshTokenHash); // чтоб обновить токены, все методы токенов будут вызываться часто
    void SaveOrUpdateRefreshToken(string login, string refreshTokenHash, int expiresAt); // токен обновления, вызывается и для создания записи и для обновления, поле expiresAt в днях от UTC
    void DropRefreshToken(int id); // удалить запись о токене

    // void SaveRestaurant(Restaurant restaurant);
    void SaveRestaurants(List<Restaurant> restaurants);
    /*
    Грубо говоря, если есть значение по фильтру, оно обязательно, если нет, но совпадение поощаряется 
     */
    List<Restaurant> SearchRestaurants(string query, string? name, string? type, string? address, string? city, bool? delivery, int nameMatchPriority, int addressMatchPriority, int menuItemNameMatchPriority, int menuItemTypeMatchPriority); // поиск по совпадению полей + сортировка по совпадениям/фильтр если переданы в параметрах
    List<Restaurant> SearchFavoriteRestaurants(string query, int userId, string? name, string? type, string? address, string? city, bool? delivery, int nameMatchPriority, int addressMatchPriority, int menuItemNameMatchPriority, int menuItemTypeMatchPriority);
    
    void AddRestaurantToUserPriorities(int restaurantId, int userId);
    void RemoveRestaurantFromUserPriorities(int restaurantId, int userId);
    List<Restaurant> GetAllRestaurantsFromUserPriorities(int userId);
}

public interface IParser
{
    List<Restaurant> ParseFromBasePage(string uri);
}

public class Restaurant
{
    public string Name { get; set; }
    public string Address { get; set; }
    public string City { get; set; }
    public double Price { get; set; }
    public double Surcharge { get; set; }
    public List<MenuItem> MenuItems { get; set; }
}

public class MenuItem
{
    public string Name { get; set; }
    public string Type { get; set; }
}

public record UserData(int Id, string Login, string PasswordHash, string Role); // id надо будет поменять тип на uuid

public record LoginRequest(string Login, string Password);
public record RefreshRequest(string RefreshToken);
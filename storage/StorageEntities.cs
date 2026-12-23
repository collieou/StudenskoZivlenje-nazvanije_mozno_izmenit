using studenskoZivljenje.Model;

namespace studenskoZivljenje.Storage;

public class UserEntity
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public Role Role { get; set; }
    
    public ICollection<UserRestaurantEntity> UserRestaurants { get; set; } = new List<UserRestaurantEntity>();
    public ICollection<UserMenuItemsRatingEntity> UserMenuItemsRatings { get; set; } = new List<UserMenuItemsRatingEntity>();
}

public class UserRestaurantEntity
{
    public int UserId { get; set; }
    public UserEntity UserEntity { get; set; } = null!;
    
    public int RestaurantId { get; set; }
    public RestaurantEntity RestaurantEntity { get; set; } = null!;
}

public class UserMenuItemsRatingEntity
{
    public int UserId { get; set; }
    public UserEntity UserEntity { get; set; } = null!;
    
    public int MenuItemId { get; set; }
    public MenuItemEntity MenuItemEntity { get; set; } = null!;
    
    public double Rating { get; set; }
}

public class RestaurantEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
    public double Price { get; set; }
    public double Surcharge { get; set; }
    
    public ICollection<MenuItemEntity> MenuItems { get; set; } = new List<MenuItemEntity>();
    
    public ICollection<UserRestaurantEntity> UserRestaurants { get; set; } = new List<UserRestaurantEntity>();
}

public class MenuItemEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    
    public int RestaurantId { get; set; }
    public RestaurantEntity Restaurant { get; set; } = null!;
    
    public int TypeId { get; set; }
    public MenuItemTypeEntity Type { get; set; } = null!;
}

public class RefreshTokenEntity
{
    public int Id { get; set; }

    public string TokenHash { get; set; } = "";

    public int UserId { get; set; }
    public UserEntity User { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }
}

public class MenuItemTypeEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    
    public ICollection<MenuItemEntity> MenuItem { get; set; } = new List<MenuItemEntity>();
}
namespace studenskoZivljenje.Storage;

public class UserEntity
{
    public int Id { get; set; }

    public string Login { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    public string Role { get; set; } = "";
}
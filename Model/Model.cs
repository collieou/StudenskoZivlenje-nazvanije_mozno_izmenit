namespace studenskoZivljenje.Model;

public interface IStorage
{
    bool IsExist(string login);
    UserData CreateUser(string login, string password);
    UserData GetUser(string login);
    void SaveRefreshToken(string login, string refreshTokenHash);
    void DropRefreshToken(string login);
    void DeleteUser(string login);
}

public record UserData(int Id, string Login, string PasswordHash, string Role); // id надо будет поменять тип на uuid
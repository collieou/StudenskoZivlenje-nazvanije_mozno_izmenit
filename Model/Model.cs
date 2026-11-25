namespace studenskoZivljenje.Model;

public interface IStorage
{
    bool IsExist(string login); // проверка есть ли пользователь с таким логином
    void CreateUser(string login, string hashedPassword); // создать запись пользователя
    UserData GetUser(string login); // передать полную структуру пользователя, без пустых полей
    void DeleteUser(int id); // очевидно
    
    UserData GetUserByRefreshTokenHash(string refreshTokenHash); // чтоб обновить токены, все методы токенов будут вызываться часто
    void SaveOrUpdateRefreshToken(string login, string refreshTokenHash, int expiresAt); // токен обновления, вызывается и для создания записи и для обновления, поле expiresAt в днях от UTC
    void DropRefreshToken(int id); // удалить запись о токене
}

public record UserData(int Id, string Login, string PasswordHash, string Role); // id надо будет поменять тип на uuid


public abstract record LoginRequest(string Login, string Password);
public abstract record RefreshRequest(string RefreshToken);
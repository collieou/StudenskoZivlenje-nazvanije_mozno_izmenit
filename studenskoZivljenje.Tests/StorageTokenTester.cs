using studenskoZivljenje.Services.Api;

namespace studenskoZivljenje.Tests;

[TestClass]
public class StorageTokenTester
{
    private readonly Storage.Storage _storage = new ();
    [TestMethod]
    public void TestStorageToken()
    {
        const string login = "email@.gmail.com";
        const string password = "password";
        _storage.CreateUser(login, password, "user");
        var userData = _storage.GetUser(login);
        Assert.IsNotNull(userData);
        
        var accessToken = JwtTokenHandler.CreateAccessToken(userData, "9d71a96c5fc12db494fc02c14cd4b2b2", "", "");
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();
        
        _storage.SaveOrUpdateRefreshToken(login, refreshTokenData.hash, 30);
        var user = _storage.GetUserByRefreshTokenHash(refreshTokenData.hash);
        Assert.IsNotNull(user);
        Assert.AreEqual(login, user.Login);
        
        _storage.DropRefreshToken(user.Id);
        Assert.IsNull(_storage.GetUserByRefreshTokenHash(refreshTokenData.hash));
        
        _storage.DeleteUser(user.Id);
        Assert.IsFalse(_storage.IsExist(login));
    }
}
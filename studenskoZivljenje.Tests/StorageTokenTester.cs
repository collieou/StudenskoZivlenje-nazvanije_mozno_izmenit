using studenskoZivljenje.Services.Api;

namespace studenskoZivljenje.Tests;

[TestClass]
public class StorageTokenTester
{
    private readonly Storage.Storage _storage = new ();
    
    [TestMethod]
    public async Task TestStorageToken()
    {
        const string login = "email@.gmail.com";
        const string password = "password";
        
        await _storage.CreateUserAsync(login, password, "user");
        var userData = await _storage.GetUserAsync(login);
        Assert.IsNotNull(userData);
        
        var accessToken = JwtTokenHandler.CreateAccessToken(userData, "9d71a96c5fc12db494fc02c14cd4b2b2", "", "");
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();
        
        await _storage.SaveOrUpdateRefreshTokenAsync(login, refreshTokenData.hash, 30);
        var user = _storage.GetUserByRefreshTokenHash(refreshTokenData.hash);
        Assert.IsNotNull(user);
        Assert.AreEqual(login, user.Login);
        
        await _storage.DropRefreshTokenAsync(user.Id);
        Assert.IsNull(_storage.GetUserByRefreshTokenHash(refreshTokenData.hash));
        
        await _storage.DeleteUserAsync(user.Id);
        Assert.IsFalse(await _storage.IsExistAsync(login));
    }
}
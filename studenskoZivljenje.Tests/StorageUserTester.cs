namespace studenskoZivljenje.Tests;


[TestClass]
public sealed class StorageUserTester
{
    private readonly Storage.Storage _storage = new ();
    
    [TestMethod]
    [DoNotParallelize]
    public async Task Test_UserCreation()
    {
        const string testMail = "example@gmail.com";
        await _storage.CreateUserAsync(testMail, "", "user");
        Assert.IsTrue(await _storage.IsExistAsync(testMail));
        var user = await _storage.GetUserAsync(testMail);
        Assert.IsNotNull(user);
        Assert.AreEqual(testMail, user.Login);
    }
    
    [TestMethod]
    [DoNotParallelize]
    public async Task Test_UserDeletion()
    {
        const string testMail = "example@gmail.com";
        await _storage.CreateUserAsync(testMail, "", "user");
        var user = await _storage.GetUserAsync(testMail);
        Assert.IsNotNull(user);
        await _storage.DeleteUserAsync(user.Id);
        Assert.IsFalse(await _storage.IsExistAsync(testMail));
    }
    
    [TestMethod]
    [DoNotParallelize]
    public async Task Test_UserRole()
    {
        const string testMail = "not_admin_email@gmail.com";
        const string expectedRole = "user";
        await _storage.CreateUserAsync(testMail, "", expectedRole);
        Assert.IsTrue(await _storage.IsExistAsync(testMail));
        var user = await _storage.GetUserAsync(testMail);
        Assert.IsNotNull(user);
        Assert.AreEqual(expectedRole, user.Role);
        await _storage.DeleteUserAsync(user.Id);
        Assert.IsFalse(await _storage.IsExistAsync(testMail));
    }
}
using studenskoZivljenje.Model;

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
        await _storage.CreateUserAsync(testMail, "", Role.User);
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
        await _storage.CreateUserAsync(testMail, "", Role.User);
        var user = await _storage.GetUserAsync(testMail);
        Assert.IsNotNull(user);
        await _storage.DeleteUserAsync(user.Id);
        Assert.IsFalse(await _storage.IsExistAsync(testMail));
    }
    
    [TestMethod]
    [DoNotParallelize]
    public async Task Test_UserRole()
    {
        const string testMail = "example@gmail.com";
        const Role expectedRole = Role.User;
        await _storage.CreateUserAsync(testMail, "", expectedRole);
        Assert.IsTrue(await _storage.IsExistAsync(testMail));
        var user = await _storage.GetUserAsync(testMail);
        Assert.IsNotNull(user);
        Assert.AreEqual(expectedRole, user.Role);
        await _storage.DeleteUserAsync(user.Id);
        Assert.IsFalse(await _storage.IsExistAsync(testMail));
    }
    
    [TestMethod]
    [DoNotParallelize]
    public async Task Test_UpdateUserEmail()
    {
        const string testMail = "example@gmail.com";
        const string newMail = "new_example@gmail.com";
        await _storage.CreateUserAsync(testMail, "", Role.User);
        var user = await _storage.GetUserAsync(testMail);
        Assert.IsNotNull(user);
        await _storage.UpdateUserEmailAsync(user.Id, newMail);
        var newUser = await _storage.GetUserAsync(newMail);
        Assert.IsNotNull(newUser);
        Assert.AreEqual(user.Id, newUser.Id);
        Assert.AreEqual(user.PasswordHash, newUser.PasswordHash);
        await _storage.DeleteUserAsync(user.Id);
        Assert.IsFalse(await _storage.IsExistAsync(testMail));
    }
    
    [TestMethod]
    [DoNotParallelize]
    public async Task Test_UpdateUserPassword()
    {
        const string testMail = "example@gmail.com";
        const string oldPassword = "old_password";
        const string newPassword = "new_password";
        await _storage.CreateUserAsync(testMail, oldPassword, Role.User);
        var user = await _storage.GetUserAsync(testMail);
        Assert.IsNotNull(user);
        await _storage.UpdateUserPasswordAsync(user.Id, oldPassword, newPassword);
        var newUser = await _storage.GetUserAsync(testMail);
        Assert.IsNotNull(newUser);
        Assert.AreEqual(user.Id, newUser.Id);
        Assert.AreEqual(user.Login, newUser.Login);
        Assert.AreNotEqual(user.PasswordHash, newUser.PasswordHash);
        await _storage.DeleteUserAsync(user.Id);
        Assert.IsFalse(await _storage.IsExistAsync(testMail));
    }
}
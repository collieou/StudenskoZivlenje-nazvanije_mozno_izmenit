namespace studenskoZivljenje.Tests;


[TestClass]
public sealed class StorageUserTester
{
    private readonly Storage.Storage _storage = new ();
    
    [TestMethod]
    public void Test_UserCreation()
    {
        const string testMail = "example@gmail.com";
        _storage.CreateUser(testMail, "", "user");
        Assert.IsTrue(_storage.IsExist(testMail));
        var user = _storage.GetUser(testMail);
        Assert.IsNotNull(user);
        Assert.AreEqual(testMail, user.Login);
    }
    
    [TestMethod]
    public void Test_UserDeletion()
    {
        const string testMail = "example@gmail.com";
        _storage.CreateUser(testMail, "", "user");
        var user = _storage.GetUser(testMail);
        Assert.IsNotNull(user);
        _storage.DeleteUser(user.Id);
        Assert.IsFalse(_storage.IsExist(testMail));
    }
    
    [TestMethod]
    public void Test_UserRole()
    {
        const string testMail = "not_admin_email@gmail.com";
        const string expectedRole = "user";
        _storage.CreateUser(testMail, "", expectedRole);
        Assert.IsTrue(_storage.IsExist(testMail));
        var user = _storage.GetUser(testMail);
        Assert.IsNotNull(user);
        Assert.AreEqual(expectedRole, user.Role);
        _storage.DeleteUser(user.Id);
        Assert.IsFalse(_storage.IsExist(testMail));
    }
}
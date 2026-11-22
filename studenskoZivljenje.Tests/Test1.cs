namespace studenskoZivljenje.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using studenskoZivljenje;

[TestClass]
public sealed class ServerTester
{
    Server _server = new Server([]);
    
    [TestMethod]
    public void Test_MailHostValidation()
    {
        Assert.IsTrue(_server.IsValidEmail("dfjkhgrj.,?@gmail.com"));
        Assert.IsTrue(_server.IsValidEmail("validEmail@gmail.com"));
    }
    
    [TestMethod]
    public void Test_MailDomainValidation()
    {
        Assert.IsFalse(_server.IsValidEmail("non_valid_email@.com"));
        Assert.IsFalse(_server.IsValidEmail("non_valid_email@."));
        Assert.IsFalse(_server.IsValidEmail("non_valid_email"));
    }
}
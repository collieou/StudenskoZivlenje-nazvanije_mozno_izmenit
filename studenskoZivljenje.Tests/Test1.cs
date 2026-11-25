using studenskoZivljenje.Services.Api;

namespace studenskoZivljenje.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using studenskoZivljenje;

[TestClass]
public sealed class ServerTester
{
    [TestMethod]
    public void Test_MailHostValidation()
    {
        Assert.IsTrue(AuthController.IsValidEmail("dfjkhgrj.,?@gmail.com"));
        Assert.IsTrue(AuthController.IsValidEmail("validEmail@gmail.com"));
    }
    
    [TestMethod]
    public void Test_MailDomainValidation()
    {
        Assert.IsFalse(AuthController.IsValidEmail("non_valid_email@.com"));
        Assert.IsFalse(AuthController.IsValidEmail("non_valid_email@."));
        Assert.IsFalse(AuthController.IsValidEmail("non_valid_email"));
    }
}
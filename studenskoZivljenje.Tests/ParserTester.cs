using studenskoZivljenje.Services.Parser;

namespace studenskoZivljenje.studenskoZivljenje.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class ParserTester
{
    [TestMethod]
    public void Test_HtmlFetcher()
    {
        var text = File.ReadAllText("../../../example.html");
        Assert.IsFalse(string.IsNullOrEmpty(text));
        var fromFunc = Parser.FetchHtml("https://example.com");
        Assert.IsFalse(string.IsNullOrEmpty(fromFunc));
        Assert.AreEqual(text, fromFunc);
    }
}
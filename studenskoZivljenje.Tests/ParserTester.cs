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
    
    [TestMethod]
    public void Test_RestaurantParser()
    {
        var parser = new Parser();
        var restaurants = parser.ParseFromBasePage(Parser.FetchHtml("https://www.studentska-prehrana.si/sl/restaurant"));
        Assert.IsNotEmpty(restaurants);
        Assert.HasCount(353, restaurants);
        foreach (var restaurant in restaurants)
        {
            Assert.IsNotEmpty(restaurant.Name);
            Assert.IsNotEmpty(restaurant.Address);
            Assert.IsNotEmpty(restaurant.City);
            Assert.AreNotEqual(0, restaurant.Price);
            Assert.AreNotEqual(0, restaurant.Surcharge);
            if (restaurant.Name == "DIJAŠKI DOM VIČ" || restaurant.Name == "BISTRO SITULA" || restaurant.Name == "GOSTILNA GODEC" || restaurant.Name == "KITAJSKA RESTAVRACIJA MING ZHU" || restaurant.Name == "PICERIJA PAVON" || restaurant.Name == "PRFECT MEALS - DOSTAVA" || restaurant.Name == "RESTAVRACIJA VRTNICA" || restaurant.Name == "U SUSHI")
                continue;
            // if (restaurant.MenuItems.Count == 0) throw new Exception($"{restaurant.Name}, {restaurant.Address},{restaurant.City},{restaurant.Price}");
            Assert.IsNotEmpty(restaurant.MenuItems);
            foreach (var menuItem in restaurant.MenuItems)
            {
                Assert.IsNotEmpty(menuItem.Name);
                Assert.IsNotEmpty(menuItem.Type);
            }
        }
    }
}
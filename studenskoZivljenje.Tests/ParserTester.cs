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
        var restaurants = parser.ParseFromBasePage("https://www.studentska-prehrana.si/sl/restaurant");
        Assert.IsNotEmpty(restaurants);
        Assert.HasCount(353, restaurants);
        // List<string> exceptionNameArray = [
        //     "BIOTEHNIŠKI IZOBRAŽEVALNI CENTER LJUBLJANA",
        //     "DIJAŠKI DOM VIČ",
        //     "BISTRO SITULA",
        //     "GOSTILNA GODEC",
        //     "KITAJSKA RESTAVRACIJA MING ZHU",
        //     "PICERIJA PAVON",
        //     "PRFECT MEALS - DOSTAVA",
        //     "RESTAVRACIJA VRTNICA",
        //     "U SUSHI"
        // ];
        foreach (var restaurant in restaurants)
        {
            Assert.IsNotEmpty(restaurant.Name);
            Assert.IsNotEmpty(restaurant.Address);
            Assert.IsNotEmpty(restaurant.City);
            Assert.AreNotEqual(0, restaurant.Price);
            // Assert.AreNotEqual(0, restaurant.Surcharge);
            // if (exceptionNameArray.Contains(restaurant.Name))
            //     continue;
            // if (restaurant.MenuItems.Count == 0) throw new Exception($"{restaurant.Name}, {restaurant.Address},{restaurant.City},{restaurant.Price}");
            // Assert.IsNotEmpty(restaurant.MenuItems);
            foreach (var menuItem in restaurant.MenuItems)
            {
                Assert.IsNotEmpty(menuItem.Name);
                Assert.IsNotEmpty(menuItem.Type);
            }
        }
    }
}
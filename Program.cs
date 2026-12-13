using studenskoZivljenje.Services.Api;
using studenskoZivljenje.Services.Parser;
using studenskoZivljenje.Storage;

public static class Program
{
    public static void Main(string[] args)
    {
        var parser = new Parser();
        try
        {
            var restaurants = parser.ParseFromBasePage("https://www.studentska-prehrana.si/sl/restaurant");
            var storage = new Storage();
            storage.SaveRestaurants(restaurants);
            var srv = new Server(args, storage, parser);
            srv.Run().GetAwaiter().GetResult();
        } catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }
}
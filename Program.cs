using studenskoZivljenje.Services.Api;
using studenskoZivljenje.Services.Parser;
using studenskoZivljenje.Storage;

public static class Program
{
    public static async Task Main(string[] args)
    {
        var parser = new Parser();
        try
        {
            var parseTask = parser.ParseFromBasePageAsync("https://www.studentska-prehrana.si/sl/restaurant");
            var storage = new Storage();
            var srv = new Server(args, storage, parser);
            var serverTask = srv.RunAsync();
            var storageTask = storage.SaveRestaurantsAsync(await parseTask);
            await Task.WhenAll(storageTask, serverTask);
        } catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }
}
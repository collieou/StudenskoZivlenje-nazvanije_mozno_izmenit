using studenskoZivljenje.Services.Api;
using studenskoZivljenje.Storage;

public static class Program
{
    public static void Main(string[] args)
    {
        var srv = new Server(args, new Storage());
        srv.Run().GetAwaiter().GetResult();
    }
}
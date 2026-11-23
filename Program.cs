using studenskoZivljenje.Services.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var srv = new Server(args, null);
        srv.Run();
    }
}
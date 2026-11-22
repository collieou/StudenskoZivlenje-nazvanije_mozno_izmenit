using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

public class Program
{
    public static void Main(string[] args)
    {
        var srv = new Server(args);
        srv.Run();
    }
}

public class Server
{
    private WebApplicationBuilder builder;
    private WebApplication app;

    public Server(string[] args)
    {
        builder = WebApplication.CreateBuilder(args);
        builder.Services.AddOpenApi();
        app = builder.Build();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }
    }
    
    public bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        try
        {
            email = Regex.Replace(email, @"(@)(.+)$", DomainMapper,
                RegexOptions.None, TimeSpan.FromMilliseconds(200));
        
            string DomainMapper(Match match)
            {
                var idn = new IdnMapping();
            
                var domainName = idn.GetAscii(match.Groups[2].Value);

                return match.Groups[1].Value + domainName;
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }

        try
        {
            return Regex.IsMatch(email,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
                RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(250));
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    private void AssignHandlers()
    {
        var users = new List<User>();
        
        app.MapPost("/auth/signup", ([FromBody] User userData) => // потом тут будут создаваться jwt токены, и хэш пароля будет закинут в дб
        {
            if (!IsValidEmail(userData.Login)) Results.BadRequest("Invalid credentials.");
    
            users.ForEach(el =>
            {
                if (el.Login == userData.Login)
                {
                    Results.BadRequest("You have already registered the user.");
                }
            } );
    
            users.Add(userData);
            Results.Created();
        });

        app.MapPost("/auth/login", ([FromBody] User userData) =>
        {
            if (!IsValidEmail(userData.Login)) Results.BadRequest("Invalid credentials.");
    
            users.ForEach(el =>
            {
                if (el.Login == userData.Login)
                {
                    if (el.Password != userData.Password)
                    {
                        Results.BadRequest("Invalid credentials."); // по сути это можно убрать, но я где то слышал, что писать неверный пароль это бэд практис
                    }
                    else
                    {
                        Results.Ok("Congrats");
                    }
                }
            } );
            Results.BadRequest("Invalid credentials.");
        });

        app.MapGet("/auth/logout", () =>
        {
            Results.Ok(""); // костыль
        });

        app.MapGet("/auth/delete", ([FromBody] User userData) => // тоже костыль, тут по сути только токен передаваться должен
        {
            if (!IsValidEmail(userData.Login)) Results.BadRequest("Invalid credentials.");
    
            if (!users.Remove(userData)) Results.BadRequest("User not found.");
            Results.Ok();
        });
    }

    public void Run()
    {
        AssignHandlers();
        app.Run();
    }
}

record User(string Login, string Password); // это потом в модели будет
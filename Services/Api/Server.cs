using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

using studenskoZivljenje.Model;

namespace studenskoZivljenje.Services.Api;

public class Server
{
    private readonly WebApplicationBuilder _builder;
    private readonly WebApplication _app;
    
    private record LoginData(string Login, string Password);

    public Server(string[] args, IStorage storage)
    {
        _builder = WebApplication.CreateBuilder(args);
        _builder.Services.AddOpenApi();
        _builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = _builder.Configuration["Jwt:Issuer"],
                    ValidAudience = _builder.Configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(_builder.Configuration["Jwt:Key"]!))
                };
            });
        _builder.Services.AddScoped<JwtTokenHandler>(); // класс jwt обработки
        _builder.Services.AddSingleton<IPasswordHasher<LoginData>, PasswordHasher<LoginData>>(); // хэширование
        _builder.Services.AddSingleton(storage);
        _app = _builder.Build();
        
        _app.UseAuthentication();
        _app.UseAuthorization();
        
        if (_app.Environment.IsDevelopment())
        {
            _app.MapOpenApi();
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
        _app.MapPost("/auth/signup", (
            LoginData reqData,
            IPasswordHasher<LoginData> passwordHasher,
            IStorage storage,
            JwtTokenHandler tokenHandler
            ) =>
        {
            if (!IsValidEmail(reqData.Login)) return Results.BadRequest("Invalid credentials.");
            
            if (storage.IsExist(reqData.Login)) return Results.BadRequest("You have already registered the user.");
            
            var userData = storage.CreateUser(reqData.Login, reqData.Password);
            
            var accessToken = tokenHandler.CreateAccessToken(userData, _builder.Configuration["Jwt:Key"]!, _builder.Configuration["Jwt:Issuer"]!, _builder.Configuration["Jwt:Audience"]!);
            var refreshTokenData = tokenHandler.CreateRefreshToken();
            
            storage.SaveRefreshToken(reqData.Login, refreshTokenData.hash);
            
            return Results.Created($"/users/{userData.Id}", new { accessToken, refreshToken = refreshTokenData.raw });
        });

        _app.MapPost("/auth/login", (
            LoginData reqData,
            IPasswordHasher<LoginData> passwordHasher,
            IStorage storage,
            JwtTokenHandler tokenHandler
            ) =>
        {
            if (!IsValidEmail(reqData.Login)) Results.BadRequest("Invalid credentials.");
            
            var userData = storage.GetUser(reqData.Login);
    
            var result = passwordHasher.VerifyHashedPassword(reqData, userData.PasswordHash, reqData.Password);  
            if  (result == PasswordVerificationResult.Failed) return Results.Unauthorized();

            var accessToken = tokenHandler.CreateAccessToken(userData, _builder.Configuration["Jwt:Key"]!, _builder.Configuration["Jwt:Issuer"]!, _builder.Configuration["Jwt:Audience"]!);
            var refreshTokenData = tokenHandler.CreateRefreshToken();

            storage.SaveRefreshToken(reqData.Login, refreshTokenData.hash);
            return Results.Ok(new { accessToken, refreshToken = refreshTokenData.raw });
        });

        _app.MapGet("/auth/logout", (
            IStorage storage,
            ClaimsPrincipal user
            ) =>
        {
            storage.DropRefreshToken(user.FindFirstValue(ClaimTypes.Email)!);
            Results.Ok(""); // уже не костыль
        }).RequireAuthorization();

        _app.MapGet("/auth/delete", ([FromBody] User userData) => // тоже костыль, тут по сути только токен передаваться должен
        {
            if (!IsValidEmail(userData.Login)) Results.BadRequest("Invalid credentials.");
    
            if (!users.Remove(userData)) Results.BadRequest("User not found.");
            Results.Ok();
        });
    }

    public void Run()
    {
        AssignHandlers();
        _app.Run();
    }
}
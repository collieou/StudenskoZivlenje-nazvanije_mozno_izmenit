using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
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
    
    private record LoginRequest(string Login, string Password);
    private record RefreshRequest(string RefreshToken);
    
    public const int DefaultRefreshExpireTime = 30;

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
        _builder.Services.AddSingleton<IPasswordHasher<LoginRequest>, PasswordHasher<LoginRequest>>(); // хэширование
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
            LoginRequest reqData,
            IPasswordHasher<LoginRequest> passwordHasher,
            IStorage storage
            ) =>
        {
            if (!IsValidEmail(reqData.Login)) return Results.BadRequest("Invalid credentials.");
            
            if (storage.IsExist(reqData.Login)) return Results.BadRequest("You have already registered the user.");
            
            storage.CreateUser(reqData.Login, passwordHasher.HashPassword(reqData,  reqData.Password));
            var userData = storage.GetUser(reqData.Login);
            if (userData.Login == "") return Results.InternalServerError();
            
            var accessToken = JwtTokenHandler.CreateAccessToken(userData, _builder.Configuration["Jwt:Key"]!, _builder.Configuration["Jwt:Issuer"]!, _builder.Configuration["Jwt:Audience"]!);
            var refreshTokenData = JwtTokenHandler.CreateRefreshToken();
            
            storage.SaveOrUpdateRefreshToken(reqData.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
            
            return Results.Created($"/users/{userData.Id}", new { accessToken, refreshToken = refreshTokenData.raw });
        });
        
        _app.MapGet("/auth/refresh", (
            RefreshRequest reqData,
            IStorage storage
        ) =>
        {
            var hash = JwtTokenHandler.HashToken(reqData.RefreshToken);
            
            var user = storage.GetUserByRefreshTokenHash(hash);
            if (user.Login == "") return Results.Unauthorized();
            
            var accessToken = JwtTokenHandler.CreateAccessToken(user, _builder.Configuration["Jwt:Key"]!, _builder.Configuration["Jwt:Issuer"]!, _builder.Configuration["Jwt:Audience"]!);
            var refreshTokenData = JwtTokenHandler.CreateRefreshToken();
            
            storage.SaveOrUpdateRefreshToken(user.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
            
            return Results.Created($"/users/{user.Id}", new { accessToken, refreshToken = refreshTokenData.raw });
        });

        _app.MapPost("/auth/login", (
            LoginRequest reqData,
            IPasswordHasher<LoginRequest> passwordHasher,
            IStorage storage
            ) =>
        {
            if (!IsValidEmail(reqData.Login)) Results.BadRequest("Invalid credentials.");
            
            var userData = storage.GetUser(reqData.Login);
    
            var result = passwordHasher.VerifyHashedPassword(reqData, userData.PasswordHash, reqData.Password);  
            if  (result == PasswordVerificationResult.Failed) return Results.Unauthorized();

            var accessToken = JwtTokenHandler.CreateAccessToken(userData, _builder.Configuration["Jwt:Key"]!, _builder.Configuration["Jwt:Issuer"]!, _builder.Configuration["Jwt:Audience"]!);
            var refreshTokenData = JwtTokenHandler.CreateRefreshToken();

            storage.SaveOrUpdateRefreshToken(reqData.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
            return Results.Ok(new { accessToken, refreshToken = refreshTokenData.raw });
        });

        _app.MapGet("/auth/logout", (
            IStorage storage,
            ClaimsPrincipal user
            ) =>
        {
            storage.DropRefreshToken(Convert.ToInt32(user.FindFirstValue(JwtRegisteredClaimNames.Sub)));
            Results.Ok("");
        }).RequireAuthorization();

        _app.MapGet("/auth/delete", (
            IStorage storage,
            ClaimsPrincipal user
        ) =>
        {
            var userId = Convert.ToInt32(user.FindFirstValue(JwtRegisteredClaimNames.Sub));
            
            storage.DropRefreshToken(userId); // по сути это бесполезно, если базе на таблице будет on delete cascade
            storage.DeleteUser(userId);
            
            Results.Ok();
        }).RequireAuthorization();
    }

    public void Run()
    {
        AssignHandlers();
        _app.Run();
    }
}
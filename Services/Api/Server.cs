using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

using studenskoZivljenje.Model;

namespace studenskoZivljenje.Services.Api;

public class Server
{
    private readonly WebApplication _app;

    public Server(string[] args, IStorage storage, IParserAsync parser)
    {
        var builder = WebApplication.CreateBuilder(args);
        var jwtKey = builder.Configuration["Jwt:Key"] 
                     ?? throw new InvalidOperationException("Jwt:Key is not configured");
        builder.Services.AddControllers();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidAudience = builder.Configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtKey))
                };
            });
        builder.Services.AddScoped<PasswordService>();
        builder.Services.AddSingleton(parser);
        builder.Services.AddSingleton(storage);
        _app = builder.Build();
        
        AddInitialDataAsync().Wait();
        
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapControllers();
    }

    private async Task AddInitialDataAsync()
    {
        var adminData = new UserData
        (
            -1,
            "admin_login@examle.com",
            BCrypt.Net.BCrypt.HashPassword("password"),
            Role.Admin
        );
        
        using var scope = _app.Services.CreateScope();
        var userService = scope.ServiceProvider.GetRequiredService<IStorage>();
        
        if (await userService.IsExistAsync(adminData.Login)) return;
        await userService.CreateUserAsync(adminData.Login, adminData.PasswordHash, adminData.Role);
    }

    public async Task RunAsync() => await _app.RunAsync();
}
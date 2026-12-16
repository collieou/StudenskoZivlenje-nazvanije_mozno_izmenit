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
        builder.Services.AddSingleton<IPasswordHasher<LoginRequest>, PasswordHasher<LoginRequest>>(); // хэширование
        builder.Services.AddSingleton(parser);
        builder.Services.AddSingleton(storage);
        _app = builder.Build();
        
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapControllers();
    }

    public async Task RunAsync() => await _app.RunAsync();
}
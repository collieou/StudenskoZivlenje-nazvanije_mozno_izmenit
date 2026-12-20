using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using studenskoZivljenje.Model;

namespace studenskoZivljenje.Services.Api;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _config;

    public AuthController(IConfiguration config) => _config = config;
    
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> RegisterUser (
        [FromBody] LoginRequest reqData,
        IPasswordHasher<LoginRequest> passwordHasher,
        IStorage storage
        )
    {
        if (!IsValidEmail(reqData.Login)) return BadRequest("Invalid credentials.");
        
        if (await storage.IsExistAsync(reqData.Login)) return BadRequest("You have already registered the user.");
        
        await storage.CreateUserAsync(reqData.Login, passwordHasher.HashPassword(reqData,  reqData.Password), reqData.Login == "example@gmail.com" ? "admin" : "user"); // очевидный костыль
        var userData = await storage.GetUserAsync(reqData.Login);
        if (userData == null || userData.Login == "") return Unauthorized();
            
        var accessToken = JwtTokenHandler.CreateAccessToken(userData, _config["Jwt:Key"] ?? throw new Exception("No token key"),
            _config["Jwt:Issuer"] ?? throw new Exception("No token Issuer"),
            _config["Jwt:Audience"] ?? throw new Exception("No token Audience")
            );
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();
            
        await storage.SaveOrUpdateRefreshTokenAsync(reqData.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
            
        return Created($"/users/{userData.Id}", new { accessToken, refreshToken = refreshTokenData.raw });
    }
    
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> UpdateTokens (
        [FromBody] RefreshRequest reqData,
        IStorage storage
        )
    {
        var hash = JwtTokenHandler.HashToken(reqData.RefreshToken);
        
        var user = storage.GetUserByRefreshTokenHash(hash);
        if (user == null || user.Login == "") return Unauthorized();
            
        var accessToken = JwtTokenHandler.CreateAccessToken(user, _config["Jwt:Key"]!, _config["Jwt:Issuer"]!, _config["Jwt:Audience"]!);
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();
            
        await storage.SaveOrUpdateRefreshTokenAsync(user.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
            
        return Created($"/users/{user.Id}", new { accessToken, refreshToken = refreshTokenData.raw });
    }
    
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> LoginUser (
        [FromBody] LoginRequest reqData,
        IPasswordHasher<LoginRequest> passwordHasher,
        IStorage storage
        )
    {
        if (!IsValidEmail(reqData.Login)) return BadRequest("Invalid credentials.");
            
        var userData = await storage.GetUserAsync(reqData.Login);
        if (userData == null || userData.Login == "") return Unauthorized();
    
        var result = passwordHasher.VerifyHashedPassword(reqData, userData.PasswordHash, reqData.Password);  
        if  (result == PasswordVerificationResult.Failed) return Unauthorized();

        var accessToken = JwtTokenHandler.CreateAccessToken(userData, _config["Jwt:Key"]!, _config["Jwt:Issuer"]!, _config["Jwt:Audience"]!);
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();

        await storage.SaveOrUpdateRefreshTokenAsync(reqData.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
        return Ok(new { accessToken, refreshToken = refreshTokenData.raw });
    }
    
    [Authorize]
    [HttpPost("logout")]
    public async Task<OkResult> LogoutUser (
        IStorage storage
        )
    {
        await storage.DropRefreshTokenAsync(Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier)));
        return Ok();
    }
    
    [Authorize]
    [HttpDelete("delete")]
    public async Task<NoContentResult> DeleteUser (
        IStorage storage
        )
    {
        var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            
        await storage.DropRefreshTokenAsync(userId); // по сути это бесполезно, если в базе на таблице будет on delete cascade
        await storage.DeleteUserAsync(userId);
            
        return NoContent();
    }
    
    public static bool IsValidEmail(string email)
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
    
    private const int DefaultRefreshExpireTime = 30;
}
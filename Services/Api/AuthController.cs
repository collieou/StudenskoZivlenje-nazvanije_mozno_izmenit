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
    public IActionResult RegisterUser (
        [FromBody] LoginRequest reqData,
        IPasswordHasher<LoginRequest> passwordHasher,
        IStorage storage
        )
    {
        if (!IsValidEmail(reqData.Login)) return BadRequest("Invalid credentials.");
        
        if (storage.IsExist(reqData.Login)) return BadRequest("You have already registered the user.");
        
        storage.CreateUser(reqData.Login, passwordHasher.HashPassword(reqData,  reqData.Password), reqData.Login == "example@gmail.com" ? "admin" : "user"); // очевидный костыль
        var userData = storage.GetUser(reqData.Login);
        if (userData == null || userData.Login == "") return Unauthorized();
            
        var accessToken = JwtTokenHandler.CreateAccessToken(userData, _config["Jwt:Key"]!, _config["Jwt:Issuer"]!, _config["Jwt:Audience"]!);
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();
            
        storage.SaveOrUpdateRefreshToken(reqData.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
            
        return Created($"/users/{userData.Id}", new { accessToken, refreshToken = refreshTokenData.raw });
    }
    
    [AllowAnonymous]
    [HttpPost("refresh")]
    public IActionResult UpdateTokens (
        [FromBody] RefreshRequest reqData,
        IStorage storage
        )
    {
        var hash = JwtTokenHandler.HashToken(reqData.RefreshToken);
        
        var user = storage.GetUserByRefreshTokenHash(hash);
        if (user == null || user.Login == "") return Unauthorized();
            
        var accessToken = JwtTokenHandler.CreateAccessToken(user, _config["Jwt:Key"]!, _config["Jwt:Issuer"]!, _config["Jwt:Audience"]!);
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();
            
        storage.SaveOrUpdateRefreshToken(user.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
            
        return Created($"/users/{user.Id}", new { accessToken, refreshToken = refreshTokenData.raw });
    }
    
    [AllowAnonymous]
    [HttpPost("login")]
    public IActionResult LoginUser (
        [FromBody] LoginRequest reqData,
        IPasswordHasher<LoginRequest> passwordHasher,
        IStorage storage
        )
    {
        if (!IsValidEmail(reqData.Login)) return BadRequest("Invalid credentials.");
            
        var userData = storage.GetUser(reqData.Login);
    
        var result = passwordHasher.VerifyHashedPassword(reqData, userData.PasswordHash, reqData.Password);  
        if  (result == PasswordVerificationResult.Failed) return Unauthorized();

        var accessToken = JwtTokenHandler.CreateAccessToken(userData, _config["Jwt:Key"]!, _config["Jwt:Issuer"]!, _config["Jwt:Audience"]!);
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();

        storage.SaveOrUpdateRefreshToken(reqData.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
        return Ok(new { accessToken, refreshToken = refreshTokenData.raw });
    }
    
    [Authorize]
    [HttpPost("logout")]
    public OkResult LogoutUser (
        IStorage storage
        )
    {
        storage.DropRefreshToken(Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier)));
        return Ok();
    }
    
    [Authorize]
    [HttpDelete("delete")]
    public NoContentResult DeleteUser (
        IStorage storage
        )
    {
        var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            
        storage.DropRefreshToken(userId); // по сути это бесполезно, если в базе на таблице будет on delete cascade
        storage.DeleteUser(userId);
            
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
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
    private readonly PasswordService _hasher;

    public AuthController(IConfiguration config, PasswordService passwordHasher)
    {
        _config = config;
        _hasher = passwordHasher;
    }
    
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> RegisterUser (
        [FromBody] LoginRequest reqData,
        IStorage storage
        )
    {
        if (!IsValidEmail(reqData.Login)) return BadRequest("Invalid credentials.");
        
        if (await storage.IsExistAsync(reqData.Login)) return BadRequest("You have already registered the user.");
        
        await storage.CreateUserAsync(reqData.Login, _hasher.Hash(reqData.Password), Role.User);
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
            
        var accessToken = JwtTokenHandler.CreateAccessToken(user, _config["Jwt:Key"] ?? throw new Exception("No token key"),
            _config["Jwt:Issuer"] ?? throw new Exception("No token Issuer"),
            _config["Jwt:Audience"] ?? throw new Exception("No token Audience")
        );
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();
            
        await storage.SaveOrUpdateRefreshTokenAsync(user.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
            
        return Created($"/users/{user.Id}", new { accessToken, refreshToken = refreshTokenData.raw });
    }
    
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> LoginUser (
        [FromBody] LoginRequest reqData,
        IStorage storage
        )
    {
        if (!IsValidEmail(reqData.Login)) return BadRequest("Invalid credentials.");
            
        var userData = await storage.GetUserAsync(reqData.Login);
        if (userData == null || userData.Login == "") return Unauthorized();
    
        var result = _hasher.Verify(reqData.Password, userData.PasswordHash);  
        if (!result) return Unauthorized();

        var accessToken = JwtTokenHandler.CreateAccessToken(userData, _config["Jwt:Key"] ?? throw new Exception("No token key"),
            _config["Jwt:Issuer"] ?? throw new Exception("No token Issuer"),
            _config["Jwt:Audience"] ?? throw new Exception("No token Audience")
        );
        var refreshTokenData = JwtTokenHandler.CreateRefreshToken();

        await storage.SaveOrUpdateRefreshTokenAsync(reqData.Login, refreshTokenData.hash, DefaultRefreshExpireTime);
        return Ok(new { accessToken, refreshToken = refreshTokenData.raw });
    }
    
    [Authorize]
    [HttpPut("update_email")]
    public async Task<IActionResult> UpdateUserEmail (
        IStorage storage,
        [FromBody] UpdateUserData email
    )
    {
        try
        {
            if (!IsValidEmail(email.Email)) throw new Exception("Invalid email");
            
            await storage.UpdateUserEmailAsync(Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new Exception("Invalid token")), email.Email);
            return Ok();
        }
        catch (Exception e)
        {
            return BadRequest(e.Message);
        }
    }
    
    [Authorize]
    [HttpPut("update_password")]
    public async Task<IActionResult> UpdateUserPassword (
        IStorage storage,
        [FromBody] UpdatePasswordRequest body
    )
    {
        try
        {
            var uId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                                      throw new Exception("Invalid token"));
            var user = await storage.GetUserAsync(User.FindFirstValue(ClaimTypes.Email) ??
                                                  throw new Exception("Invalid token"));
            if (user == null || user.Login == "") return Unauthorized();
            if (!_hasher.Verify(body.OldPassword, user.PasswordHash)) return BadRequest("Old password is incorrect");
            await storage.UpdateUserPasswordAsync(uId, 
                _hasher.Hash(body.OldPassword),
                _hasher.Hash(body.NewPassword));
            return Ok();
        }
        catch (Exception e)
        {
            return BadRequest(e.Message);
        }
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

    public record UpdateUserData(string Email);
    private const int DefaultRefreshExpireTime = 30;
}
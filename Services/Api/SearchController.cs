using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using studenskoZivljenje.Model;

namespace studenskoZivljenje.Services.Api;

[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly IConfiguration _config;

    public SearchController(IConfiguration config) => _config = config;

    [HttpGet("search")]
    private IActionResult Search(
        [FromQuery] string query,
        [FromQuery] string? name,
        [FromQuery] string? type,
        [FromQuery] string? address,
        [FromQuery] bool? delivery,
        IStorage storage
    )
    {
        if (string.IsNullOrEmpty(query))
        {
            return BadRequest("empty query");
        }
        var rests = storage.SearchRestaurants(query, name, type, address, delivery, 2, 2, 3, 1);
        return Ok(rests);
    }
    
    [Authorize]
    [HttpGet("search/favorites")]
    private IActionResult SearchFavorites(
        [FromQuery] string query,
        [FromQuery] string? name,
        [FromQuery] string? type,
        [FromQuery] string? address,
        [FromQuery] bool? delivery,
        ClaimsPrincipal user,
        IStorage storage
    )
    {
        if (string.IsNullOrEmpty(query))
        {
            return BadRequest("empty query");
        }
        var rests = storage.SearchFavoriteRestaurants(query, Convert.ToInt32(user.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new Exception("empty user Id")), name, type, address, delivery, 2, 2, 3, 1);
        return Ok(rests);
    }

    [Authorize]
    [HttpGet("update")]
    private IActionResult UpdateInternalData( // на всякий случай
        ClaimsPrincipal user,
        IStorage storage,
        IParser parser
    )
    {
        if (user.FindFirstValue(ClaimTypes.Role) == "user") return Unauthorized();

        try
        {
            var restaurants = parser.ParseFromBasePage("https://www.studentska-prehrana.si/sl/restaurant");
            
            storage.SaveRestaurants(restaurants);
        } catch (Exception e)
        {
            return BadRequest(e.Message);
        }
        return Ok();
    }
}
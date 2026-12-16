using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using studenskoZivljenje.Model;

namespace studenskoZivljenje.Services.Api;

[ApiController]
[Route("api")]
public class SearchController : ControllerBase
{
    private readonly IConfiguration _config;

    public SearchController(IConfiguration config) => _config = config;

    [AllowAnonymous]
    [HttpGet("search")]
    public IActionResult Search(
        [FromQuery] string query,
        [FromQuery] string? name,
        [FromQuery] string? type,
        [FromQuery] string? address,
        [FromQuery] string? city,
        [FromQuery] bool? delivery,
        IStorage storage
    )
    {
        if (string.IsNullOrEmpty(query))
        {
            return BadRequest("empty query");
        }
        var rests = storage.SearchRestaurants(query, name, type, address, city, delivery, 2, 2, 3, 1);
        return Ok(rests);
    }
    
    [Authorize]
    [HttpGet("search/favorites")]
    public IActionResult SearchFavorites(
        [FromQuery] string query,
        [FromQuery] string? name,
        [FromQuery] string? type,
        [FromQuery] string? address,
        [FromQuery] string? city,
        [FromQuery] bool? delivery,
        IStorage storage
    )
    {
        if (string.IsNullOrEmpty(query))
        {
            return BadRequest("empty query");
        }
        var rests = storage.SearchFavoriteRestaurants(query, Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new Exception("empty user Id")), name, type, address, city, delivery, 2, 2, 3, 1);
        return Ok(rests);
    }

    [Authorize]
    [HttpGet("update")]
    public IActionResult UpdateInternalData( // на всякий случай
        IStorage storage,
        IParser parser
    )
    {
        if (User.FindFirstValue(ClaimTypes.Role) == "user") return Unauthorized();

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
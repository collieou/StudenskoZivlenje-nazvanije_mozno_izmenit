using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using studenskoZivljenje.Model;

namespace studenskoZivljenje.Services.Api;

[Route("api/favorites/[controller]")]
public class FavoritesController : ControllerBase
{
    private readonly IConfiguration _config;

    public FavoritesController(IConfiguration config) => _config = config;

    [Authorize]
    [HttpPost("add")]
    private IActionResult AddRestaurant(
        [FromQuery] int id,
        ClaimsPrincipal user,
        IStorage storage
    )
    {
        if (id < 0 || id >= 500)
        {
            return BadRequest("Invalid id");
        }
        storage.AddRestaurantToUserPriorities(id, Convert.ToInt32(user.FindFirst(JwtRegisteredClaimNames.Sub)));
        return Created();
    }
    
    [Authorize]
    [HttpDelete("remove")]
    private IActionResult RemoveRestaurant(
        [FromQuery] int id,
        ClaimsPrincipal user,
        IStorage storage
    )
    {
        if (id < 0 || id >= 500)
        {
            return BadRequest("Invalid id");
        }
        storage.RemoveRestaurantFromUserPriorities(id, Convert.ToInt32(user.FindFirst(JwtRegisteredClaimNames.Sub)));
        return NoContent();
    }
    
    [Authorize]
    [HttpGet("")]
    private IActionResult GetAllRestaurants(
        ClaimsPrincipal user,
        IStorage storage
    )
    {
        return Ok(storage.GetAllRestaurantsFromUserPriorities(Convert.ToInt32(user.FindFirst(JwtRegisteredClaimNames.Sub))));
    }
}
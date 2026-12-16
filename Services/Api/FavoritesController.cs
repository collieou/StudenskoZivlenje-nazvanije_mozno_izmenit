using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using studenskoZivljenje.Model;

namespace studenskoZivljenje.Services.Api;

[ApiController]
[Route("api/favorites")]
public class FavoritesController : ControllerBase
{
    private readonly IConfiguration _config;

    public FavoritesController(IConfiguration config) => _config = config;

    [Authorize]
    [HttpPost("add")]
    public async Task<IActionResult> AddRestaurant(
        [FromQuery] int? id,
        IStorage storage
    )
    {
        if (id == null)
        {
            return BadRequest("empty id");
        }
        if (id < 0 || id >= 500)
        {
            return BadRequest("Invalid id");
        }

        try
        {
            await storage.AddRestaurantToUserPrioritiesAsync(id ?? 999,
                Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                                throw new Exception("empty user Id")));
        }
        catch (Exception e)
        {
            return BadRequest(e.Message);
        }
        return Created();
    }
    
    [Authorize]
    [HttpDelete("remove")]
    public async Task<IActionResult> RemoveRestaurant(
        [FromQuery] int? id,
        IStorage storage
    )
    {
        if (id == null || id < 0 || id >= 500)
        {
            return BadRequest("Invalid id");
        }
        await storage.RemoveRestaurantFromUserPrioritiesAsync(id ?? 999, Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new Exception("empty user Id")));
        return NoContent();
    }
    
    [Authorize]
    [HttpGet("")]
    public IActionResult GetAllRestaurants(
        IStorage storage
    )
    {
        return Ok(storage.GetAllRestaurantsFromUserPriorities(Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new Exception("empty user Id"))));
    }
}
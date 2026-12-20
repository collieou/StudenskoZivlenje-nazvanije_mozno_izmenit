using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using studenskoZivljenje.Model;

namespace studenskoZivljenje.Services.Api;

[ApiController]
[Route("api/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly IConfiguration _config;

    public ReviewsController(IConfiguration config) => _config = config;

    [Authorize]
    [HttpPost("rate")]
    public async Task<IActionResult> RateFood(
        IStorage storage,
        [FromBody] RatingData ratingData
    )
    {
        if (ratingData.FoodId < 0) return BadRequest("invalid id");
        if (ratingData.Rating < 1 || ratingData.Rating > 5) return BadRequest("invalid rate");

        try
        {
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new Exception("invalid access token"));

            await storage.RateRestaurantFoodAsync(userId, ratingData.FoodId, ratingData.Rating);
        }
        catch (Exception e)
        {
            return BadRequest(e.Message);
        }
        return Ok();
    }
    
    [Authorize]
    [HttpDelete("rate")]
    public async Task<IActionResult> DeleteMyReview(
        IStorage storage,
        [FromQuery] int foodId
    )
    {
        if (foodId < 0) return BadRequest("invalid id");

        try
        {
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new Exception("invalid access token"));

            await storage.DeleteMyReviewAsync(userId, foodId);
        }
        catch (Exception e)
        {
            return BadRequest(e.Message);
        }
        return Ok();
    }

    [Authorize]
    [HttpGet("rate")]
    public async Task<IActionResult> GetAllMyReviews(
        IStorage storage
    )
    {
        try
        {
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new Exception("invalid access token"));

            var reviewsTask = storage.GetAllMyReviewsAsync(userId);
            
            return Ok(await reviewsTask);
        }
        catch (Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("rating")]
    public async Task<IActionResult> GetAverageRating(
        IStorage storage,
        [FromQuery] int foodId
    )
    {
        if (foodId < 0) return BadRequest("invalid id");
        try
        {
            var rating = await storage.GetAvgRatingAsync(foodId);
            return Ok(rating);
        }
        catch (Exception e)
        {
            return BadRequest(e.Message);
        }
    }
    
    public record RatingData(int FoodId, double Rating);
}
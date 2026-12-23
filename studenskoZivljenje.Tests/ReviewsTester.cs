using studenskoZivljenje.Model;

namespace studenskoZivljenje.Tests;

[TestClass]
public class ReviewsTester
{
    private readonly Storage.Storage _storage = new ();
    private readonly Services.Parser.Parser _parser = new();

    [TestMethod]
    [DoNotParallelize]
    public async Task Test_RateMenuItem()
    {
        var parsingTask = _parser.ParseFromBasePageAsync("https://www.studentska-prehrana.si/sl/restaurant");
        const string testUserMail = "mail@mail.com";
        const string testUserPassword = "password";
        await _storage.CreateUserAsync(testUserMail, testUserPassword, Role.User);
        var user = await _storage.GetUserAsync(testUserMail);
        Assert.IsNotNull(user);
        
        await _storage.SaveRestaurantsAsync(await parsingTask);
        await _storage.RateRestaurantFoodAsync(user.Id, 1, 5.0);
        Assert.AreEqual(5.0, await _storage.GetAvgRatingAsync(1));
    }
    
    [TestMethod]
    [DoNotParallelize]
    public async Task Test_UserReviews()
    {
        const string testUserMail = "mail@mail.com";
        var user = await _storage.GetUserAsync(testUserMail);
        Assert.IsNotNull(user);
        
        Assert.AreEqual(5.0, await _storage.GetAvgRatingAsync(1));
        var rates = await _storage.GetAllMyReviewsAsync(user.Id);
        Assert.HasCount(1, rates);
        Assert.AreEqual(5.0, rates[0].Rating);
    }
    
    [TestMethod]
    [DoNotParallelize]
    public async Task Test_DeleteReview()
    {
        const string testUserMail = "mail@mail.com";
        var user = await _storage.GetUserAsync(testUserMail);
        Assert.IsNotNull(user);
        
        await _storage.DeleteMyReviewAsync(user.Id, 1);
        
        Assert.AreEqual(0.0, await _storage.GetAvgRatingAsync(1));
        var rates = await _storage.GetAllMyReviewsAsync(user.Id);
        Assert.HasCount(0, rates);
        await _storage.DeleteUserAsync(user.Id);
        Assert.IsNull(await _storage.GetUserAsync(testUserMail));
    }
}
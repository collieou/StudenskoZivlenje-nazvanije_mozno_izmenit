using AngleSharp;
using studenskoZivljenje.Model;
using System.Globalization;

namespace studenskoZivljenje.Services.Parser;

public class Parser : IParserAsync
{
    private static readonly HttpClient Cli = new ();
    private readonly IBrowsingContext _context = BrowsingContext.New(Configuration.Default);

    public async Task<List<Restaurant>> ParseFromBasePageAsync(string uri)
    {
        var html = await FetchHtmlAsync(uri);
        var document = await _context.OpenAsync(req => req.Content(html));
        var restaurantsDivs = document.QuerySelectorAll("div.restaurant-row");
        List<string> htmls = [];
        List<Restaurant> restaurants = [];
        foreach (var div in restaurantsDivs)
        {
            var restaurant = new Restaurant
            {
                Name = div.GetAttribute("data-lokal") ?? "",
                Address = div.GetAttribute("data-naslov") ?? "",
                City = div.GetAttribute("data-city") ?? "",
                Price = Convert.ToDouble(div.GetAttribute("data-cena") ?? "-1",
                    CultureInfo.GetCultureInfo("sl-SI")),
                Surcharge = Convert.ToDouble(div.GetAttribute("data-doplacilo") ?? "-1",
                    CultureInfo.GetCultureInfo("sl-SI")),
                MenuItems = []
            };
            restaurants.Add(restaurant);
            
            var path = div.GetAttribute("data-detailslink") ?? div.QuerySelector("a")?.GetAttribute("href");
            if (path is null) throw new Exception("empty menu path");
            var restaurantPage = await FetchHtmlAsync("https://www.studentska-prehrana.si" + path);
            if (!string.IsNullOrEmpty(restaurantPage))
                htmls.Add(restaurantPage);
            else
            {
                throw new Exception("empty menu html");
            }
        }
        await ParseMenuForEachRestaurant(htmls, restaurants);
        return restaurants;
    }

    private async Task ParseMenuForEachRestaurant(List<string> htmls, List<Restaurant> restaurants)
    {
        for (var i = 0; i < htmls.Count; i++)
        {
            var doc = await _context.OpenAsync(req => req.Content(htmls[i]));
            var menu = doc.QuerySelector("div#menu-list") ?? throw new Exception("empty menu");
            var items = menu.QuerySelectorAll("div.shadow-wrapper");
            
            foreach (var item in items)
            {
                var attr = item.QuerySelector("strong.color-blue");
                if (attr is null) continue;
                var title = attr.TextContent;
                attr = item.QuerySelector("img.pull-right");
                var typeTitle = attr?.GetAttribute("title") ?? "-";
                restaurants[i].MenuItems.Add(new MenuItem
                {
                    Name = title,
                    Type = typeTitle,
                });
            }
        }
    }
    
    public static async Task<string> FetchHtmlAsync(string url)
    {
        var response = await Cli.GetAsync(url);
        try
        {
            response.EnsureSuccessStatusCode();
            var html = await response.Content.ReadAsStringAsync();
            return html.Length == 0 ? throw new Exception($"empty html by path: {url}") : html;
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            return "";
        }
    }
}
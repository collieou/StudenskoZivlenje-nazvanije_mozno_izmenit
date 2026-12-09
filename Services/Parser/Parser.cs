using AngleSharp;
using AngleSharp.Dom;
using studenskoZivljenje.Model;

namespace studenskoZivljenje.Services.Parser;

public class Parser
{
    private static readonly HttpClient Cli = new ();
    private readonly IBrowsingContext _context = BrowsingContext.New(Configuration.Default);

    public List<Restaurant> ParseFromBasePage(string html)
    {
        var document = _context.OpenAsync(req => req.Content(html)).Result;
        var restaurantsDivs = document.QuerySelectorAll("div.restaurant-row");
        Dictionary<string, string> keymap = new();
        List<Restaurant> restaurants = [];
        restaurantsDivs.ToList().ForEach((div) =>
        {
            Restaurant restaurant = new Restaurant
            {
                Name = div.GetAttribute("data-lokal") ?? "",
                Address = div.GetAttribute("data-naslov") ?? "",
                City = div.GetAttribute("data-city") ?? "",
                Price = Convert.ToDouble(div.GetAttribute("data-cena") ?? "-1"),
                Surcharge = Convert.ToDouble(div.GetAttribute("data-doplacila") ?? "-1"),
                MenuItems = []
            };
            restaurants.Add(restaurant);
            
            var path = div.GetAttribute("data-detailslink");
            if (path is null)
            {
                path = div.QuerySelector("a")?.GetAttribute("href");
            }
            if (path is null) throw new Exception("empty menu path");
            var restaurantPage = FetchHtml("https://www.studentska-prehrana.si" + path);
            if (!string.IsNullOrEmpty(restaurantPage))
                keymap.Add(restaurant.Name+restaurant.Address, restaurantPage);
            else
            {
                throw new Exception("empty menu html");
            }
        });
        ParseMenuForEachRestaurant(keymap, restaurants);
        return restaurants;
    }

    private void ParseMenuForEachRestaurant(Dictionary<string, string> dict, List<Restaurant> restaurants)
    {
        foreach (var restaurant in restaurants)
        {
            var doc = _context.OpenAsync(req => req.Content(dict[restaurant.Name+restaurant.Address])).Result;
            var menu = doc.QuerySelector("div#menu-list") ?? throw new Exception("empty menu");
            var items = menu.QuerySelectorAll("div.shadow-wrapper");
            
            foreach (var item in items)
            {
                var attr = item.QuerySelector("strong.color-blue");
                if (attr is null) continue;
                var title = attr.TextContent;
                attr = item.QuerySelector("img.pull-right");
                var typeTitle = attr?.GetAttribute("title") ?? "-";
                restaurant.MenuItems.Add(new MenuItem
                {
                    Name = title,
                    Type = typeTitle!,
                });
            }
        }
    }
    
    public static string FetchHtml(string url)
    {
        var response = Cli.GetAsync(url).Result;
        try
        {
            response.EnsureSuccessStatusCode();
            var html = response.Content.ReadAsStringAsync().Result;
            if (html.Length == 0)
            {
                throw new Exception($"empty html by path: {url}");
            }
            return html;
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            return "";
        }
    }
}
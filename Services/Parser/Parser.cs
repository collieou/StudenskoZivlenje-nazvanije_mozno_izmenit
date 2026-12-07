using AngleSharp;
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
        var htmls = new List<string>();
        List<Restaurant> restaurants = [];
        restaurantsDivs.ToList().ForEach((div) =>
        {
            Restaurant restaurant = new Model.Restaurant
            {
                Name = div.GetAttribute("data-local")!,
                Address = div.GetAttribute("data-naslov")!,
                City = div.GetAttribute("data-city")!,
                Price = Convert.ToDouble(div.GetAttribute("data-cena")!),
                Surcharge = Convert.ToDouble(div.GetAttribute("data-doplacila")!),
                MenuItems = []
            };
            restaurants.Add(restaurant);
            
            var path = div.GetAttribute("data-detailslink");
            if (path is null)
            {
                path = div.QuerySelector("a")?.GetAttribute("href");
            }
            var restaurantPage = FetchHtml("https://www.studentska-prehrana.si" + path);
            if (!string.IsNullOrEmpty(restaurantPage))
                htmls.Add(restaurantPage); // допустим сценарий идеальный и попали все рестораны
        });
        ParseMenuForEachRestaurant(htmls, ref restaurants);
        return restaurants;
    }

    private void ParseMenuForEachRestaurant(List<string> htmls, ref List<Restaurant> restaurants)
    {
        for (var i = 0; i < htmls.Count; i++)
        {
            var doc = _context.OpenAsync(req => req.Content(htmls[i])).Result;
            var menu = doc.QuerySelector("div#menu-list");
            var items = menu?.QuerySelectorAll("div.shadow-wrapper");
            if (items is null) continue;
            
            foreach (var item in items)
            {
                var attr = item.QuerySelector("strong.color-blue");
                if (attr is null) continue;
                var title = attr.TextContent;
                attr = item.QuerySelector("img.pull-right");
                if (attr is null) continue;
                var typeTitle = attr.GetAttribute("title");
                restaurants[i].MenuItems.Add(new MenuItem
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
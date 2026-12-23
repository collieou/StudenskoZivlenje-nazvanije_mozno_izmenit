using AngleSharp;
using studenskoZivljenje.Model;
using System.Globalization;

namespace studenskoZivljenje.Services.Parser;

public class Parser : IParser
{
    private static readonly HttpClient Cli = new ();
    private readonly IBrowsingContext _context = BrowsingContext.New(Configuration.Default);

    public List<Restaurant> ParseFromBasePage(string uri)
    {
        var html = FetchHtml(uri);
        var document = _context.OpenAsync(req => req.Content(html)).Result;
        var restaurantsDivs = document.QuerySelectorAll("div.restaurant-row");
        List<string> htmls = [];
        List<Restaurant> restaurants = [];
        restaurantsDivs.ToList().ForEach((div) =>
        {
            Restaurant restaurant = new Restaurant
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
            var restaurantPage = FetchHtml("https://www.studentska-prehrana.si" + path);
            if (!string.IsNullOrEmpty(restaurantPage))
                htmls.Add(restaurantPage);
            else
            {
                throw new Exception("empty menu html");
            }
        });
        ParseMenuForEachRestaurant(htmls, restaurants);
        return restaurants;
    }

    private void ParseMenuForEachRestaurant(List<string> htmls, List<Restaurant> restaurants)
    {
        for (var i = 0; i < htmls.Count; i++)
        {
            var doc = _context.OpenAsync(req => req.Content(htmls[i])).Result;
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
    
    public static string FetchHtml(string url)
    {
        var response = Cli.GetAsync(url).Result;
        try
        {
            response.EnsureSuccessStatusCode();
            var html = response.Content.ReadAsStringAsync().Result;
            return html.Length == 0 ? throw new Exception($"empty html by path: {url}") : html;
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            return "";
        }
    }
}
using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Customer: search, categories, business page, favorites and recommendations (3.6 a, b).</summary>
[Role("Customer")]
public class BrowseController : BaseController
{
    private readonly ILogger<BrowseController> _log;
    public BrowseController(Db db, ILogger<BrowseController> log) : base(db) { _log = log; }

    private Row? Profile() => SafeQuery("Your address", "SELECT * FROM dbo.h_CustomerProfile(@c)", ("c", Uid)).FirstOrDefault();

    public IActionResult Search(string? q)
    {
        q = q?.Trim() ?? "";
        var vm = new SearchVm { Q = q, Searched = q.Length > 0 };
        if (!vm.Searched) return View(vm);
        if (q.Length > 100) { Err("Type at most 100 characters."); vm.Searched = false; return View(vm); }

        // 1) The search itself (Search_Platform). The keyword is cast to the varchar(100) the function expects.
        List<Row> found;
        try
        {
            found = Db.Query("SELECT * FROM dbo.Search_Platform(@c, CAST(@q AS VARCHAR(100)))", ("c", Uid), ("q", q));
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Search_Platform failed for customer {Customer} and keyword {Keyword}", Uid, q);
            Err("The search could not run right now. Please try again.");
            vm.Searched = false;
            return View(vm);
        }

        // 2) Ratings are extra information: if they cannot be read, the results are still shown.
        var ratings = new Dictionary<int, Row>();
        try
        {
            foreach (var r in Db.Query("SELECT business_id, avg_rating, ratings_count FROM dbo.BusinessRatingsSummary"))
                ratings[r.I("business_id")] = r;
        }
        catch (Exception ex) { _log.LogWarning(ex, "BusinessRatingsSummary could not be read for the search page"); }

        foreach (var r in found)
        {
            ratings.TryGetValue(r.I("business_id"), out var rt);
            r["avg_rating"] = rt?.V("avg_rating");
            r["ratings_count"] = rt?.V("ratings_count") ?? 0;
        }
        vm.Results = found.OrderBy(r => r.IN("priority") ?? 9).ThenBy(r => r.I("business_id")).ToList();
        return View(vm);
    }

    public IActionResult Categories(string? category)
    {
        var p = Profile();
        var vm = new CategoriesVm
        {
            Profile = p, Category = category ?? "",
            Categories = SafeQuery("The list of categories", "SELECT category FROM dbo.h_S5_ProductCategories ORDER BY category").Select(r => r.S("category")).ToList()
        };
        if (!string.IsNullOrWhiteSpace(category) && p?.IN("active_address_id") != null)
        {
            var found = SafeQuery("The businesses for this category",
                "SELECT * FROM dbo.Nearby_Businesses_By_Category(@a, CAST(@cat AS VARCHAR(50)))", ("a", p!.IN("active_address_id")), ("cat", category));
            // Ratings are extra: if they cannot be read the businesses are still listed.
            var ratings = found.Count == 0 ? new List<Row>() : SafeQuery("The ratings", "SELECT business_id, avg_rating, ratings_count FROM dbo.BusinessRatingsSummary");
            var byId = ratings.GroupBy(r => r.I("business_id")).ToDictionary(g => g.Key, g => g.First());
            foreach (var r in found)
            {
                byId.TryGetValue(r.I("business_id"), out var rt);
                r["avg_rating"] = rt?.V("avg_rating");
                r["ratings_count"] = rt?.V("ratings_count") ?? 0;
            }
            vm.Results = found.OrderByDescending(r => r.B("same_zone")).ThenBy(r => r.DN("zone_avg_delivery_time") ?? decimal.MaxValue).ThenBy(r => r.I("business_id")).ToList();
        }
        return View(vm);
    }

    public IActionResult Business(int id)
    {
        var d = Db.One("SELECT * FROM dbo.h_BusinessDetails(@b)", ("b", id));
        if (d == null || d.S("status") != "Active") { Err("This business is not available right now."); return RedirectToAction("Search"); }
        var favProducts = SafeQuery("Your favorite products", "SELECT product_id FROM dbo.My_Favorites(@c)", ("c", Uid)).Select(r => r.I("product_id")).ToHashSet();
        return View(new BusinessPageVm
        {
            Details = d,
            Products = Db.Query("SELECT * FROM dbo.h_BusinessProducts(@b) ORDER BY category, product_name", ("b", id)),
            IsFavorite = SafeQuery("Your favorite businesses", "SELECT business_id FROM dbo.h_S5_MyFavoriteBusinesses(@c)", ("c", Uid)).Any(r => r.I("business_id") == id),
            FavoriteProducts = favProducts,
            MyZone = Profile()?.S("active_zone") ?? ""
        });
    }

    [HttpPost]
    public IActionResult ToggleFavorite(int itemId, string itemType, int? businessId, string? back)
    {
        var rc = Db.Proc("Toggle_Favorite", ("customer_id", Uid), ("item_id", itemId), ("item_type", itemType));
        Flash(rc, "Favorite", itemType == "Business" ? "Your favorite businesses were updated." : "Your favorite products were updated.");
        if (back == "favorites") return RedirectToAction("Favorites");
        return businessId != null ? RedirectToAction("Business", new { id = businessId }) : RedirectToAction("Favorites");
    }

    public IActionResult Favorites() => View(new FavoritesVm
    {
        Businesses = SafeQuery("Your favorite businesses", "SELECT * FROM dbo.h_S5_MyFavoriteBusinesses(@c) ORDER BY business_name", ("c", Uid)),
        Products = SafeQuery("Your favorite products", "SELECT * FROM dbo.My_Favorites(@c) ORDER BY product_name", ("c", Uid)),
        Recommended = SafeQuery("The recommendations", "SELECT * FROM dbo.Recommended_Products(@c)", ("c", Uid))
    });
}

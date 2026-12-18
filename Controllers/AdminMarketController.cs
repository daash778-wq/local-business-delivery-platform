using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Admin: riders and market insights (3.3 e, f).</summary>
[Role("Admin")]
public class AdminMarketController : BaseController
{
    public AdminMarketController(Db db) : base(db) { }

    public IActionResult Riders(string? from, string? to)
    {
        var ok = ParseRange(from, to, out var f, out var t, out var fd, out var td);
        var vm = new RidersVm { From = f, To = t };
        vm.All = Db.Query("SELECT * FROM dbo.RiderPerformanceSummary ORDER BY completed_deliveries DESC, rider_name");
        vm.AvgDeliveries = vm.All.Count == 0 ? 0 : (decimal)vm.All.Average(r => r.I("completed_deliveries"));
        if (ok) vm.Top = Db.Query("SELECT * FROM dbo.TopRiders(@f, @t) ORDER BY rider_rank", ("f", fd), ("t", td));
        return View(vm);
    }

    public IActionResult Market() => View(new MarketVm
    {
        Products = Db.Query("SELECT * FROM dbo.TopSellingProducts ORDER BY units_sold DESC, product_id"),
        Businesses = Db.Query("SELECT * FROM dbo.BusinessRatingsSummary ORDER BY CASE WHEN avg_rating IS NULL THEN 1 ELSE 0 END, avg_rating DESC, business_name")
    });
}

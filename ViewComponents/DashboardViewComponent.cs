using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.ViewComponents;

/// <summary>Platform dashboard shown on the admin home page (3.3 a), with charts of orders per zone and best sellers.</summary>
public class DashboardViewComponent : ViewComponent
{
    private readonly Db _db;
    public DashboardViewComponent(Db db) { _db = db; }

    public IViewComponentResult Invoke()
    {
        var from = DateTime.Today.AddDays(-120);
        var to = DateTime.Today;
        var vm = new DashboardVm
        {
            Snapshot = _db.One("SELECT * FROM dbo.Platform_Health_Snapshot()"),
            Mismatches = _db.Query("SELECT * FROM dbo.Reconcile_Order_Totals() ORDER BY order_id"),
            PendingApprovals = _db.Query("SELECT business_id FROM dbo.PendingBusinessApprovals").Count,
            Blacklisted = _db.Query("SELECT customer_id FROM dbo.h_BlacklistedCustomers").Count,
            ActiveVouchers = _db.Query("SELECT voucher_id FROM dbo.ActiveVouchers").Count,
            TopProducts = _db.Query("SELECT TOP 5 * FROM dbo.TopSellingProducts ORDER BY units_sold DESC, product_id")
        };
        vm.EarnedToday = _db.Query("SELECT platform_commission FROM dbo.Daily_Revenue_Report(@d)", ("d", to)).Sum(r => r.D("platform_commission"));
        foreach (var z in _db.Query("SELECT zone_id, zone_name FROM dbo.h_ZoneList ORDER BY zone_name"))
        {
            var rep = _db.One("SELECT number_of_orders FROM dbo.ZoneOrderReport(@z, @f, @t)", ("z", z.I("zone_id")), ("f", from), ("t", to));
            vm.ZoneOrders.Add(new KeyValuePair<string, int>(z.S("zone_name"), rep?.I("number_of_orders") ?? 0));
        }
        return View(vm);
    }
}

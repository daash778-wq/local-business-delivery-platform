using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Admin: zones, zone comparison and daily revenue (3.3 b, c, d).</summary>
[Role("Admin")]
public class AdminZonesController : BaseController
{
    public AdminZonesController(Db db) : base(db) { }

    public IActionResult Zones() => View(ZoneRows());

    [HttpPost]
    public IActionResult CreateZone(string zoneName, string fee)
    {
        var problem = Validate.First(Validate.Required(zoneName, "The zone name"), Validate.Money(fee, "The delivery fee", out var f, allowZero: true));
        if (problem != null) { Err(problem); return RedirectToAction("Zones"); }
        Flash(Db.Proc("Create_Zone", ("zone_name", zoneName.Trim()), ("delivery_fee", f), ("super_admin_id", Uid)), "CreateZone", $"The zone {zoneName.Trim()} was created.");
        return RedirectToAction("Zones");
    }

    [HttpPost]
    public IActionResult UpdateFee(int zoneId, string fee)
    {
        var problem = Validate.Money(fee, "The delivery fee", out var f, allowZero: true);
        if (problem != null) { Err(problem); return RedirectToAction("Zones"); }
        Flash(Db.Proc("Update_Zone_Fee", ("zone_id", zoneId), ("new_fee", f), ("super_admin_id", Uid)), "ZoneFee", "The delivery fee was updated.");
        return RedirectToAction("Zones");
    }

    public IActionResult Compare(string? from, string? to)
    {
        var ok = ParseRange(from, to, out var f, out var t, out var fd, out var td);
        var vm = new CompareVm { From = f, To = t };
        if (!ok) return View(vm);

        var businesses = Db.Query("SELECT zone_id, business_count FROM dbo.BusinessesPerZone").ToDictionary(r => r.I("zone_id"), r => r.I("business_count"));
        var speed = Db.Query("SELECT zone_id, delivery_count, avg_tracking_time FROM dbo.ZoneDeliveryPerformance").ToDictionary(r => r.I("zone_id"));
        foreach (var z in ZoneRows())
        {
            var id = z.I("zone_id");
            var rep = Db.One("SELECT * FROM dbo.ZoneOrderReport(@z, @f, @t)", ("z", id), ("f", fd), ("t", td));
            speed.TryGetValue(id, out var sp);
            vm.Zones.Add(new ZoneCmp
            {
                Zone = z.S("zone_name"), Fee = z.D("delivery_fee"),
                Businesses = businesses.GetValueOrDefault(id),
                Orders = rep?.I("number_of_orders") ?? 0, AvgOrder = rep?.DN("avg_order_total"),
                Commission = rep?.D("platform_commission") ?? 0,
                Deliveries = sp?.I("delivery_count") ?? 0, AvgDelivery = sp?.DN("avg_tracking_time")
            });
        }
        if (vm.Zones.Count > 0)
        {
            var best = vm.Zones.OrderByDescending(z => z.Orders).ThenByDescending(z => z.Commission).First();
            var worst = vm.Zones.OrderBy(z => z.Orders).ThenByDescending(z => z.AvgDelivery ?? 0).First();
            best.Tag = "Strongest";
            if (worst != best) worst.Tag = "Needs help";
        }
        return View(vm);
    }

    public IActionResult Revenue(string? date)
    {
        var d = string.IsNullOrWhiteSpace(date) ? DateTime.Today.ToString("yyyy-MM-dd") : date;
        if (Validate.Date(d, "The date", out var parsed) != null) { Err("Choose a valid date."); parsed = DateTime.Today; d = parsed.ToString("yyyy-MM-dd"); }
        return View(new RevenueVm { Date = d, Rows = Db.Query("SELECT * FROM dbo.Daily_Revenue_Report(@d) ORDER BY zone_name, business_type", ("d", parsed)) });
    }
}

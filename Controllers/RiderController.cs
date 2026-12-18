using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Rider: availability, active deliveries and performance (3.4 e, f, g).</summary>
[Role("Rider")]
public class RiderController : BaseController
{
    public RiderController(Db db) : base(db) { }

    [HttpPost]
    public IActionResult SetAvailability(bool available)
    {
        Flash(Db.Proc("Set_Rider_Availability", ("rider_id", Uid), ("is_available", available)), "Availability",
              available ? "You are online. New deliveries can be assigned to you." : "You are offline. You will not get new deliveries.");
        return RedirectToAction("Rider", "Portal");
    }

    public IActionResult Deliveries() => View(Db.Query("SELECT * FROM dbo.My_Active_Deliveries(@r) ORDER BY assigned_at", ("r", Uid)));

    private bool Mine(int deliveryId) => Db.Query("SELECT delivery_id FROM dbo.My_Active_Deliveries(@r)", ("r", Uid)).Any(x => x.I("delivery_id") == deliveryId);

    [HttpPost]
    public IActionResult PickedUp(int id)
    {
        if (!Mine(id)) { Err("This delivery is not yours."); return RedirectToAction("Deliveries"); }
        Flash(Db.Proc("Mark_Picked_Up", ("delivery_id", id)), "PickedUp", "Marked as picked up. Take it to the customer now.");
        return RedirectToAction("Deliveries");
    }

    [HttpPost]
    public IActionResult Delivered(int id)
    {
        if (!Mine(id)) { Err("This delivery is not yours."); return RedirectToAction("Deliveries"); }
        if (Flash(Db.Proc("Mark_Delivered", ("delivery_id", id)), "Delivered", "Marked as delivered. Great job!")) TempData["confetti"] = 1;
        return RedirectToAction("Deliveries");
    }

    public IActionResult Performance(string? from, string? to)
    {
        var ok = ParseRange(from, to, out var f, out var t, out var fd, out var td);
        var vm = new RiderPerformanceVm { From = f, To = t };
        vm.Rating = Db.One("SELECT * FROM dbo.My_Rating_Summary(@r)", ("r", Uid));
        if (!ok) return View(vm);
        vm.Earnings = Db.One("SELECT * FROM dbo.My_Earnings(@r, @f, @t)", ("r", Uid), ("f", fd), ("t", td));
        vm.History = Db.Query("SELECT * FROM dbo.My_Delivery_History(@r, @f, @t) ORDER BY assigned_at DESC", ("r", Uid), ("f", fd), ("t", td));
        var times = vm.History.Where(h => h.V("tracking_time") != null).Select(h => h.D("tracking_time")).ToList();
        vm.AvgMinutes = times.Count == 0 ? null : Math.Round(times.Average(), 1);
        return View(vm);
    }
}

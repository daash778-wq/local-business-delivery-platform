using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Customer: my orders with progress and estimated arrival, cancel, reorder, feedback (3.6 c, d, e).</summary>
[Role("Customer")]
public class OrdersController : BaseController
{
    public OrdersController(Db db) : base(db) { }

    private bool OwnsOrder(int orderId) => Convert.ToInt32(Db.Scalar("SELECT dbo.h_S5_OwnsOrder(@c, @o)", ("c", Uid), ("o", orderId)) ?? 0) == 1;
    private bool OwnsSub(int subId) => Convert.ToInt32(Db.Scalar("SELECT dbo.h_S5_OwnsSuborder(@c, @s)", ("c", Uid), ("s", subId)) ?? 0) == 1;

    /// <summary>
    /// Estimated arrival, predicted from data the database already has:
    ///  - zone speed = the zone's real average delivery time (ZoneDeliveryPerformance), 30 min when the zone has no history;
    ///  - a part not picked up yet: assigned time + the average of the business's promised time and the zone speed;
    ///  - a part already picked up: pick-up time + the zone speed.
    /// The order arrives when its slowest unfinished part arrives.
    /// </summary>
    private static DateTime? EstimateArrival(Row order, List<Row> parts, decimal zoneAvg)
    {
        DateTime? eta = null;
        foreach (var p in parts)
        {
            var st = p.S("status");
            if (st == "Delivered" || st == "Cancelled") continue;
            DateTime e;
            if (p.DT("picked_up_at") is { } pu) e = pu.AddMinutes((double)zoneAvg);
            else
            {
                var start = p.DT("assigned_at") ?? order.DT("order_date") ?? DateTime.Now;
                e = start.AddMinutes((double)Math.Round((p.D("expected_delivery_time") + zoneAvg) / 2, 0));
            }
            if (eta == null || e > eta) eta = e;
        }
        return eta;
    }

    public IActionResult Index()
    {
        var orders = Db.Query("SELECT * FROM dbo.My_Order_History(@c) ORDER BY order_date DESC", ("c", Uid));
        var speed = Db.Query("SELECT zone_name, avg_tracking_time FROM dbo.ZoneDeliveryPerformance").ToDictionary(r => r.S("zone_name"), r => r.DN("avg_tracking_time") ?? 30m);
        var vm = new OrdersVm();
        foreach (var o in orders)
        {
            var parts = Db.Query("SELECT * FROM dbo.h_OrderSubOrders(@o) ORDER BY suborder_id", ("o", o.I("order_id")));
            var status = o.S("status");
            var card = new OrderCard { Order = o, Parts = parts, OnTheWay = status == "Placed" || status == "In Progress" };
            card.CanCancel = card.OnTheWay && !parts.Any(p => p.S("status") == "Picked Up" || p.S("status") == "Delivered");
            if (card.OnTheWay) card.Eta = EstimateArrival(o, parts, speed.GetValueOrDefault(o.S("zone_name"), 30m));
            if (card.CanCancel)
            {
                var rp = SafeQuery("The refund preview", "SELECT * FROM dbo.h_S5_RefundPreview(@o)", ("o", o.I("order_id"))).FirstOrDefault();
                if (rp != null)
                    card.RefundText = rp.D("returned_to_wallet") > 0
                        ? $"{Fmt.Money(rp.D("returned_to_wallet"))} will be refunded to your wallet."
                        : "You paid by cash, so nothing was charged and nothing needs to be refunded.";
            }
            vm.Orders.Add(card);
        }
        return View(vm);
    }

    [HttpPost]
    public IActionResult Cancel(int orderId)
    {
        if (!OwnsOrder(orderId)) { Err("This order is not yours."); return RedirectToAction("Index"); }
        var rp = SafeQuery("The refund preview", "SELECT * FROM dbo.h_S5_RefundPreview(@o)", ("o", orderId)).FirstOrDefault();
        var rc = Db.Proc("Cancel_Order", ("order_id", orderId));
        var back = rp != null && rp.D("returned_to_wallet") > 0 ? $" {Fmt.Money(rp.D("returned_to_wallet"))} was refunded to your wallet." : " Nothing was charged, so no refund is needed.";
        Flash(rc, "Cancel", $"Order #{orderId} was cancelled.{back}");
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult Reorder(int orderId)
    {
        var o = Db.Query("SELECT * FROM dbo.My_Order_History(@c)", ("c", Uid)).FirstOrDefault(x => x.I("order_id") == orderId);
        if (o == null) { Err("This order is not yours."); return RedirectToAction("Index"); }
        return View(new ReorderVm { Order = o, Addresses = Db.Query("SELECT * FROM dbo.h_MyAddresses(@c) ORDER BY address_id", ("c", Uid)) });
    }

    [HttpPost]
    public IActionResult Reorder(int orderId, int? addressId)
    {
        if (!OwnsOrder(orderId)) { Err("This order is not yours."); return RedirectToAction("Index"); }
        if (addressId == null) { Err("Choose the address to deliver to."); return RedirectToAction("Reorder", new { orderId }); }
        var rc = Db.Proc("Reorder", ("order_id", orderId), ("address_id", addressId));
        if (rc != 0) { Err(Msg.For(rc, "Reorder")); return RedirectToAction("Reorder", new { orderId }); }
        Ok("The products of this order were added to a new cart and the address is now your active address. Review it and check out.");
        return RedirectToAction("Index", "Cart");
    }

    [HttpGet]
    public IActionResult Feedback(int orderId, int suborderId)
    {
        if (!OwnsOrder(orderId) || !OwnsSub(suborderId)) { Err("This order is not yours."); return RedirectToAction("Index"); }
        var part = Db.Query("SELECT * FROM dbo.h_OrderSubOrders(@o)", ("o", orderId)).FirstOrDefault(p => p.I("suborder_id") == suborderId);
        if (part == null || part.S("status") != "Delivered") { Err(Msg.For(-4, "Feedback")); return RedirectToAction("Index"); }
        return View(new FeedbackVm { OrderId = orderId, Part = part });
    }

    [HttpPost]
    public IActionResult SubmitFeedback(int orderId, int suborderId, string headline, string? description, int rating)
    {
        if (!OwnsSub(suborderId)) { Err("This order is not yours."); return RedirectToAction("Index"); }
        var problem = Validate.First(Validate.Required(headline, "The headline"), rating < 1 || rating > 5 ? "Choose a rating from 1 to 5." : null);
        if (problem != null) { Err(problem); return RedirectToAction("Feedback", new { orderId, suborderId }); }
        var rc = Db.Proc("Submit_Feedback", ("suborder_id", suborderId), ("headline", headline.Trim()), ("description", description), ("rating", rating));
        if (Flash(rc, "Feedback", "Thank you! Your feedback was saved.")) TempData["confetti"] = 1;
        return RedirectToAction("Feedback", new { orderId, suborderId });
    }

    [HttpPost]
    public IActionResult RateRider(int orderId, int suborderId, int rating)
    {
        if (!OwnsSub(suborderId)) { Err("This order is not yours."); return RedirectToAction("Index"); }
        if (rating < 1 || rating > 5) { Err(Msg.For(-1, "RateRider")); return RedirectToAction("Feedback", new { orderId, suborderId }); }
        if (Flash(Db.Proc("Rate_Rider", ("suborder_id", suborderId), ("rider_rating", rating)), "RateRider", "Thank you! Your rider rating was saved.")) TempData["confetti"] = 1;
        return RedirectToAction("Feedback", new { orderId, suborderId });
    }
}

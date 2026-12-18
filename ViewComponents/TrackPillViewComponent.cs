using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.ViewComponents;

/// <summary>Smart shortcut in the customer menu: "Track order N" while an order is on its way.</summary>
public class TrackPillViewComponent : ViewComponent
{
    private readonly Db _db;
    public TrackPillViewComponent(Db db) { _db = db; }

    public IViewComponentResult Invoke()
    {
        var uid = HttpContext.Session.GetInt32("uid");
        if (uid == null || HttpContext.Session.GetString("role") != "Customer") return View(0);
        var o = _db.Query("SELECT order_id, status FROM dbo.My_Order_History(@c) ORDER BY order_date DESC", ("c", uid))
                   .FirstOrDefault(r => r.S("status") == "Placed" || r.S("status") == "In Progress");
        return View(o?.I("order_id") ?? 0);
    }
}

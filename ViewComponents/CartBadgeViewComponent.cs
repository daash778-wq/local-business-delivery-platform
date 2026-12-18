using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.ViewComponents;

/// <summary>The little number on the Cart link: how many items are in the active cart.</summary>
public class CartBadgeViewComponent : ViewComponent
{
    private readonly Db _db;
    public CartBadgeViewComponent(Db db) { _db = db; }

    public IViewComponentResult Invoke()
    {
        var uid = HttpContext.Session.GetInt32("uid");
        int count = 0;
        if (uid != null && HttpContext.Session.GetString("role") == "Customer")
        {
            var cart = _db.Scalar("SELECT dbo.h_MyActiveCart(@c)", ("c", uid));
            if (cart != null) count = _db.Query("SELECT quantity FROM dbo.h_CartItems(@k)", ("k", Convert.ToInt32(cart))).Sum(r => r.I("quantity"));
        }
        return View(count);
    }
}

using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.ViewComponents;

/// <summary>A small number on a menu link: items in my cart, businesses awaiting approval, my active deliveries.</summary>
public class NavBadgeViewComponent : ViewComponent
{
    private readonly Db _db;
    public NavBadgeViewComponent(Db db) { _db = db; }

    public IViewComponentResult Invoke(string kind)
    {
        int uid = HttpContext.Session.GetInt32("uid") ?? 0, n = 0;
        try
        {
            if (kind == "cart")
            {
                var cart = _db.Scalar("SELECT dbo.h_MyActiveCart(@c)", ("c", uid));
                if (cart != null) n = _db.Query("SELECT quantity FROM dbo.h_CartItems(@k)", ("k", Convert.ToInt32(cart))).Sum(r => r.I("quantity"));
            }
            else if (kind == "approvals") n = _db.Query("SELECT business_id FROM dbo.PendingBusinessApprovals").Count;
            else if (kind == "deliveries") n = _db.Query("SELECT delivery_id FROM dbo.My_Active_Deliveries(@r)", ("r", uid)).Count;
        }
        catch (Microsoft.Data.SqlClient.SqlException) { n = 0; }   // a badge must never break a page
        return View(n);
    }
}

using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>The home page (with a dashboard) of each user type.</summary>
public class PortalController : BaseController
{
    public PortalController(Db db) : base(db) { }

    [Role("Admin")]
    public IActionResult Admin() => View(Db.One("SELECT * FROM dbo.h_AdminProfile(@a)", ("a", Uid)));

    [Role("Partner")]
    public IActionResult Partner()
    {
        var vm = new PartnerDashVm { Biz = Db.One("SELECT * FROM dbo.h_MyBusiness(@p)", ("p", Uid)) };
        var products = Db.Query("SELECT is_available FROM dbo.h_MyProducts(@p)", ("p", Uid));
        vm.ProductsTotal = products.Count;
        vm.ProductsOn = products.Count(x => x.B("is_available"));
        if (vm.Biz != null)
        {
            var id = vm.Biz.I("business_id");
            vm.Phones = Db.Query("SELECT * FROM dbo.h_BusinessPhones(@b)", ("b", id));
            vm.Sales = Db.Query("SELECT TOP 5 * FROM dbo.BusinessSalesReport(@b, @f, @t) ORDER BY revenue_per_product DESC",
                ("b", id), ("f", DateTime.Today.AddDays(-120)), ("t", DateTime.Today));
            vm.Feedback = Db.One("SELECT * FROM dbo.BusinessFeedbackOverview(@b)", ("b", id));
        }
        return View(vm);
    }

    [Role("Rider")]
    public IActionResult Rider() => View(new RiderDashVm
    {
        Profile = Db.One("SELECT * FROM dbo.h_RiderProfile(@r)", ("r", Uid)),
        Earnings = Db.One("SELECT * FROM dbo.My_Earnings(@r, @f, @t)", ("r", Uid), ("f", DateTime.Today.AddDays(-120)), ("t", DateTime.Today)),
        Rating = Db.One("SELECT * FROM dbo.My_Rating_Summary(@r)", ("r", Uid)),
        Active = Db.Query("SELECT * FROM dbo.My_Active_Deliveries(@r) ORDER BY assigned_at", ("r", Uid))
    });

    [Role("Customer")]
    public IActionResult Customer()
    {
        var orders = Db.Query("SELECT * FROM dbo.My_Order_History(@c) ORDER BY order_date DESC", ("c", Uid));
        var cart = Db.Scalar("SELECT dbo.h_MyActiveCart(@c)", ("c", Uid));
        var vm = new CustomerDashVm
        {
            Profile = Db.One("SELECT * FROM dbo.h_CustomerProfile(@c)", ("c", Uid)),
            TotalOrders = orders.Count,
            ActiveOrders = orders.Count(o => o.S("status") == "Placed" || o.S("status") == "In Progress"),
            TotalSpent = orders.Where(o => o.S("status") != "Cancelled").Sum(o => o.D("total_amount")),
            Vouchers = Db.Query("SELECT voucher_id FROM dbo.h_MyVouchers(@c)", ("c", Uid)).Count,
            Favorites = Db.Query("SELECT product_id FROM dbo.My_Favorites(@c)", ("c", Uid)).Count,
            CartItems = cart == null ? 0 : Db.Query("SELECT quantity FROM dbo.h_CartItems(@k)", ("k", Convert.ToInt32(cart))).Sum(r => r.I("quantity")),
            Recent = orders.Take(3).ToList(),
            Picks = Db.Query("SELECT * FROM dbo.Recommended_Products(@c)", ("c", Uid)).Take(4).ToList(),
            Popular = Db.Query("SELECT TOP 6 * FROM dbo.TopSellingProducts ORDER BY units_sold DESC, product_id")
        };
        var act = orders.FirstOrDefault(o => o.S("status") == "Placed" || o.S("status") == "In Progress");
        if (act != null)
        {
            vm.ActiveOrderId = act.I("order_id");
            var parts = Db.Query("SELECT status FROM dbo.h_OrderSubOrders(@o)", ("o", vm.ActiveOrderId)).Where(p => p.S("status") != "Cancelled").ToList();
            vm.ActivePct = parts.Count == 0 ? 0 : (int)parts.Average(p => p.S("status") switch { "Placed" => 8, "Assigned" => 35, "Picked Up" => 68, "Delivered" => 100, _ => 0 });
        }
        return View(vm);
    }
}

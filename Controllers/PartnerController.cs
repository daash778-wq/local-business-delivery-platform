using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Partner: business, products and performance (3.4 b, c, d).</summary>
[Role("Partner")]
public class PartnerController : BaseController
{
    public PartnerController(Db db) : base(db) { }

    private Row? MyBiz() => Db.One("SELECT * FROM dbo.h_MyBusiness(@p)", ("p", Uid));

    // ---- 3.4 b: business ----
    public IActionResult Business()
    {
        var b = MyBiz();
        return View(new PartnerBusinessVm
        {
            Biz = b, Zones = ZoneRows(),
            Phones = b == null ? new() : Db.Query("SELECT * FROM dbo.h_BusinessPhones(@b)", ("b", b.I("business_id")))
        });
    }

    [HttpPost]
    public IActionResult RegisterBusiness(string name, string? description, string? website, int? zoneId, string opening, string closing,
        string expectedTime, string? phone, string businessType, string? cuisine, string? foodCategory, string? pharmacyType)
    {
        var t1 = Validate.Time(opening, "The opening hour", out var open);
        var t2 = Validate.Time(closing, "The closing hour", out var close);
        var t3 = Validate.Int(expectedTime, "The expected delivery time (minutes)", 1, 600, out var minutes);
        var problem = Validate.First(Validate.Required(name, "The business name"), zoneId == null ? "Choose the zone of your business." : null,
            t1, t2, t3, Validate.Phone(phone, "The business phone", required: false),
            businessType == "Restaurant" ? Validate.First(Validate.Required(cuisine, "The cuisine type"), Validate.Required(foodCategory, "The food category")) : null,
            businessType == "Pharmacy" ? Validate.Required(pharmacyType, "The pharmacy type") : null);
        if (problem != null) { Err(problem); return RedirectToAction("Business"); }
        var rc = Db.Proc("Register_Business", ("partner_id", Uid), ("name", name.Trim()), ("description", description), ("link_website", string.IsNullOrWhiteSpace(website) ? null : website.Trim()),
            ("zone_id", zoneId), ("opening_hour", open), ("closing_hour", close), ("expected_delivery_time", minutes),
            ("phone", string.IsNullOrWhiteSpace(phone) ? null : phone), ("business_type", businessType),
            ("cuisine_type", businessType == "Restaurant" ? cuisine : null), ("food_category", businessType == "Restaurant" ? foodCategory : null),
            ("pharmacy_type", businessType == "Pharmacy" ? pharmacyType : null));
        Flash(rc, "RegBusiness", "Your business was sent for approval. Its status is now Pending.");
        return RedirectToAction("Business");
    }

    [HttpPost]
    public IActionResult UpdateBusiness(string? opening, string? closing, string? website, string? phone)
    {
        var b = MyBiz();
        if (b == null) { Err("Register your business first."); return RedirectToAction("Business"); }
        TimeSpan? open = null, close = null;
        if (!string.IsNullOrWhiteSpace(opening)) { if (Validate.Time(opening, "The opening hour", out var o) != null) { Err("Enter a valid opening hour."); return RedirectToAction("Business"); } open = o; }
        if (!string.IsNullOrWhiteSpace(closing)) { if (Validate.Time(closing, "The closing hour", out var c) != null) { Err("Enter a valid closing hour."); return RedirectToAction("Business"); } close = c; }
        var phoneErr = Validate.Phone(phone, "The phone", required: false);
        if (phoneErr != null) { Err(phoneErr); return RedirectToAction("Business"); }
        var rc = Db.Proc("Update_Business_Info", ("business_id", b.I("business_id")), ("opening_hour", open), ("closing_hour", close),
            ("phone", string.IsNullOrWhiteSpace(phone) ? null : phone), ("link_website", string.IsNullOrWhiteSpace(website) ? null : website.Trim()));
        Flash(rc, "UpdateBusiness", "Your business information was updated.");
        return RedirectToAction("Business");
    }

    // ---- 3.4 c: products ----
    public IActionResult Products(int? edit)
    {
        var list = Db.Query("SELECT * FROM dbo.h_MyProducts(@p) ORDER BY category, product_name", ("p", Uid));
        return View(new PartnerProductsVm { Biz = MyBiz(), Products = list, Editing = edit == null ? null : list.FirstOrDefault(r => r.I("product_id") == edit) });
    }

    [HttpPost]
    public IActionResult SaveProduct(int? productId, string name, string? description, string category, string price, bool available = true)
    {
        var b = MyBiz();
        if (b == null) { Err("Register your business first."); return RedirectToAction("Business"); }
        var problem = Validate.First(Validate.Required(name, "The product name"), Validate.Required(category, "The category"), Validate.Money(price, "The price", out var p));
        if (problem != null) { Err(problem); return RedirectToAction("Products", new { edit = productId }); }
        var rc = Db.Proc("Upsert_Product", ("business_id", b.I("business_id")), ("product_id", productId), ("name", name.Trim()),
            ("description", description), ("category", category.Trim()), ("price", p), ("is_available", available));
        Flash(rc, "Product", productId == null ? $"{name.Trim()} was added to your products." : $"{name.Trim()} was updated.");
        return RedirectToAction("Products");
    }

    private bool Owns(int productId) => Db.Query("SELECT product_id FROM dbo.h_MyProducts(@p)", ("p", Uid)).Any(r => r.I("product_id") == productId);

    [HttpPost]
    public IActionResult ToggleProduct(int id, bool available)
    {
        if (!Owns(id)) { Err(Msg.For(-3, "Product")); return RedirectToAction("Products"); }
        Flash(Db.Proc("Toggle_Product_Status", ("product_id", id), ("is_available", available)), "Toggle",
              available ? "The product is available again." : "The product was deactivated. Customers cannot order it now.");
        return RedirectToAction("Products");
    }

    [HttpPost]
    public IActionResult SetPromo(int id, string discount)
    {
        if (!Owns(id)) { Err(Msg.For(-3, "Product")); return RedirectToAction("Products"); }
        var problem = Validate.Money(discount, "The discount", out var d, allowZero: true);
        if (problem != null) { Err(problem); return RedirectToAction("Products"); }
        Flash(Db.Proc("Set_Product_Promotion", ("product_id", id), ("discount_amount", d)), "Promo", d == 0 ? "The discount was removed." : "The discount was saved.");
        return RedirectToAction("Products");
    }

    // ---- 3.4 d: performance ----
    public IActionResult Performance(string? from, string? to)
    {
        var ok = ParseRange(from, to, out var f, out var t, out var fd, out var td);
        var vm = new PartnerPerformanceVm { From = f, To = t };
        var b = MyBiz();
        vm.HasBusiness = b != null;
        if (b == null || !ok) return View(vm);
        var id = b.I("business_id");
        vm.Sales = Db.Query("SELECT * FROM dbo.BusinessSalesReport(@b, @f, @t) ORDER BY revenue_per_product DESC", ("b", id), ("f", fd), ("t", td));
        vm.Feedback = Db.One("SELECT * FROM dbo.BusinessFeedbackOverview(@b)", ("b", id));
        return View(vm);
    }
}

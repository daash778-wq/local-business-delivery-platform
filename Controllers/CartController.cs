using System.Globalization;
using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Customer: cart and checkout (3.5 d, e).</summary>
[Role("Customer")]
public class CartController : BaseController
{
    public CartController(Db db) : base(db) { }

    private int? MyCart() => Db.Scalar("SELECT dbo.h_MyActiveCart(@c)", ("c", Uid)) is { } v ? Convert.ToInt32(v) : null;

    public IActionResult Index()
    {
        var vm = new CartVm { Profile = Db.One("SELECT * FROM dbo.h_CustomerProfile(@c)", ("c", Uid)), CartId = MyCart() };
        if (vm.CartId != null)
        {
            vm.Items = Db.Query("SELECT * FROM dbo.h_CartItems(@k) ORDER BY business_name, product_name", ("k", vm.CartId));
            vm.Subtotal = vm.Items.Sum(i => i.D("line_total"));
        }
        return View(vm);
    }

    [HttpPost]
    public IActionResult Create()
    {
        Flash(Db.Proc("Create_Cart", ("customer_id", Uid)), "Cart", "A new cart was created for your active address.");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Add(int productId, string quantity, string? notes, int? businessId)
    {
        IActionResult Back() => businessId != null ? RedirectToAction("Business", "Browse", new { id = businessId }) : RedirectToAction("Index");
        var qErr = Validate.Int(quantity, "The quantity", 1, 1000, out var q);
        if (qErr != null) { Err(qErr); return Back(); }
        var cart = MyCart();
        if (cart == null)
        {
            var rcCreate = Db.Proc("Create_Cart", ("customer_id", Uid));
            if (rcCreate != 0) { Flash(rcCreate, "Cart", ""); return Back(); }
            cart = MyCart();
        }
        var rc = Db.Proc("Add_To_Cart", ("cart_id", cart), ("product_id", productId), ("quantity", q), ("notes", string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()));
        Flash(rc, "AddToCart", "Added to your cart.");
        return Back();
    }

    [HttpPost]
    public IActionResult Remove(int productId)
    {
        var cart = MyCart();
        if (cart == null) { Err("You have no active cart."); return RedirectToAction("Index"); }
        Flash(Db.Proc("Remove_From_Cart", ("cart_id", cart), ("product_id", productId)), "Remove", "The product was removed from your cart.");
        return RedirectToAction("Index");
    }

    // ---- checkout ----
    private CheckoutVm? BuildCheckout(int? voucherId)
    {
        var cart = MyCart();
        if (cart == null) return null;
        var vm = new CheckoutVm { Profile = Db.One("SELECT * FROM dbo.h_CustomerProfile(@c)", ("c", Uid)) };
        var items = Db.Query("SELECT * FROM dbo.h_CartItems(@k) ORDER BY business_name, product_name", ("k", cart));
        var fee = Db.One("SELECT delivery_fee FROM dbo.h_ZoneList WHERE zone_id = @z", ("z", vm.Profile?.IN("active_zone_id")))?.D("delivery_fee") ?? 0m;
        vm.HasUnavailable = items.Any(i => !i.B("is_available"));
        vm.Groups = items.GroupBy(i => i.S("business_name"))
            .Select(g => new CheckoutGroup { Business = g.Key, Items = g.ToList(), Subtotal = g.Sum(i => i.D("line_total")), Fee = fee }).ToList();
        vm.Subtotal = vm.Groups.Sum(g => g.Subtotal);
        vm.Fees = vm.Groups.Sum(g => g.Fee);
        vm.Vouchers = Db.Query("SELECT * FROM dbo.h_MyVouchers(@c) ORDER BY expiry_date", ("c", Uid));
        vm.Cards = Db.Query("SELECT * FROM dbo.h_MyCards(@c) ORDER BY card_id", ("c", Uid));
        var v = voucherId == null ? null : vm.Vouchers.FirstOrDefault(x => x.I("voucher_id") == voucherId);
        if (v != null)
        {
            vm.VoucherId = voucherId;
            vm.Discount = Convert.ToDecimal(Db.Scalar("SELECT dbo.Calculate_Voucher_Discount(@v, @s)", ("v", voucherId), ("s", vm.Subtotal)) ?? 0m, CultureInfo.InvariantCulture);
            vm.VoucherText = v.B("is_percentage") ? $"{v.D("amount"):0.##}% of the products ({Fmt.Money(vm.Subtotal)})" : $"{Fmt.Money(v.D("amount"))} off the products";
        }
        return vm;
    }

    public IActionResult Checkout(int? voucherId)
    {
        var vm = BuildCheckout(voucherId);
        if (vm == null) { Err(Msg.For(-9, "Checkout")); return RedirectToAction("Index"); }
        if (vm.Groups.Count == 0) { Err(Msg.For(-9, "Checkout")); return RedirectToAction("Index"); }
        return View(vm);
    }

    [HttpPost]
    public IActionResult Checkout(int? voucherId, string method, int? cardId)
    {
        var vm = BuildCheckout(voucherId);
        var cart = MyCart();
        if (vm == null || cart == null) { Err(Msg.For(-9, "Checkout")); return RedirectToAction("Index"); }
        if (method != "Cash" && method != "Card" && method != "Wallet") { Err("Choose a payment method."); return RedirectToAction("Checkout", new { voucherId }); }
        if (method == "Card" && cardId == null) { Err("Choose which saved card to pay with, or save a card first."); return RedirectToAction("Checkout", new { voucherId }); }
        var rc = Db.Proc("Checkout_Cart", ("cart_id", cart), ("voucher_id", vm.VoucherId), ("payment_method", method), ("card_id", method == "Card" ? cardId : null));
        if (rc != 0) { Err(Msg.For(rc, "Checkout:" + method)); return RedirectToAction("Checkout", new { voucherId }); }
        TempData["ride"] = 1;
        Ok($"Your order was placed! You will pay {Fmt.Money(vm.Total)} by {method.ToLower()}. Track it from My orders.");
        return RedirectToAction("Index", "Orders");
    }
}

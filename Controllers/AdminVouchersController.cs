using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Admin: vouchers and blacklist (3.2 e, f).</summary>
[Role("Admin")]
public class AdminVouchersController : BaseController
{
    public AdminVouchersController(Db db) : base(db) { }

    public IActionResult Vouchers() => View(new VouchersVm
    {
        Active = Db.Query(@"SELECT v.promo_code, c.customer_name,
                                   CASE WHEN v.is_percentage = 1 THEN 'Percentage' ELSE 'Fixed amount' END AS discount_type,
                                   v.amount, v.expiry_date
                            FROM dbo.ActiveVouchers v
                            JOIN dbo.h_CustomerList c ON c.customer_id = v.customer_id
                            ORDER BY v.expiry_date, v.promo_code"),
        Customers = Db.Query("SELECT customer_id, customer_name, username, account_status FROM dbo.h_CustomerList ORDER BY customer_name")
    });

    [HttpPost]
    public IActionResult IssueVoucher(int? customerId, string promoCode, string discountType, string amount, string expiry)
    {
        var amountErr = Validate.Money(amount, "The amount", out var amt);
        var dateErr = Validate.Date(expiry, "The expiry date", out var exp);
        var problem = Validate.First(customerId == null ? "Choose the customer." : null, Validate.Required(promoCode, "The promo code"),
            amountErr, dateErr,
            amountErr == null && discountType == "percent" && (amt < 1 || amt > 100) ? "A percentage must be between 1 and 100." : null,
            dateErr == null && exp.Date < DateTime.Today ? "The expiry date cannot be in the past." : null);
        if (problem != null) { Err(problem); return RedirectToAction("Vouchers"); }

        var who = Db.One("SELECT customer_name FROM dbo.h_CustomerList WHERE customer_id = @c", ("c", customerId));
        var rc = Db.Proc("Issue_Voucher", ("customer_id", customerId), ("promo_code", promoCode.Trim()), ("is_percentage", discountType == "percent"),
                         ("amount", amt), ("expiry_date", exp.Date), ("admin_id", Uid));
        Flash(rc, "Voucher", $"The voucher {promoCode.Trim()} was issued to {who?.S("customer_name")}.");
        return RedirectToAction("Vouchers");
    }

    public IActionResult Blacklist() => View(new BlacklistVm
    {
        Customers = Db.Query("SELECT customer_id, customer_name, username, active_zone FROM dbo.h_CustomerList WHERE account_status = 'Active' ORDER BY customer_name"),
        Blacklisted = Db.Query("SELECT * FROM dbo.h_BlacklistedCustomers ORDER BY customer_name"),
        MyId = Uid
    });

    [HttpPost]
    public IActionResult BlacklistCustomer(int? customerId, string reason)
    {
        if (customerId == null || string.IsNullOrWhiteSpace(reason)) { Err(Msg.For(-1, "Blacklist")); return RedirectToAction("Blacklist"); }
        var who = Db.One("SELECT customer_name FROM dbo.h_CustomerList WHERE customer_id = @c", ("c", customerId));
        var rc = Db.Proc("Blacklist_Customer", ("customer_id", customerId), ("admin_id", Uid), ("reason", reason.Trim()));
        Flash(rc, "Blacklist", $"{who?.S("customer_name")} was blacklisted. Open orders were cancelled and refunded, and unused vouchers were removed.");
        return RedirectToAction("Blacklist");
    }

    [HttpPost]
    public IActionResult LiftBlacklist(int customerId)
    {
        var who = Db.One("SELECT customer_name FROM dbo.h_CustomerList WHERE customer_id = @c", ("c", customerId));
        Flash(Db.Proc("Lift_Customer_Blacklist", ("customer_id", customerId), ("admin_id", Uid)), "Lift", $"The blacklist of {who?.S("customer_name")} was lifted.");
        return RedirectToAction("Blacklist");
    }
}

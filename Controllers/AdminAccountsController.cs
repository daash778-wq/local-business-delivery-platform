using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Admin: approvals, suspend/reinstate, business profiles, admins and zone assignment (3.2 b, c, d).</summary>
[Role("Admin")]
public class AdminAccountsController : BaseController
{
    public AdminAccountsController(Db db) : base(db) { }

    // ---- 3.2 b: approvals ----
    public IActionResult Approvals() => View(Db.Query("SELECT * FROM dbo.PendingBusinessApprovals ORDER BY business_name"));

    [HttpPost]
    public IActionResult Approve(int id)
    {
        Flash(Db.Proc("Approve_Business", ("business_id", id), ("admin_id", Uid)), "Approve", "The business was approved and is now Active.");
        return RedirectToAction("Approvals");
    }

    [HttpPost]
    public IActionResult Reject(int id)
    {
        Flash(Db.Proc("Reject_Business", ("business_id", id), ("admin_id", Uid)), "Approve", "The business was rejected. The partner can fix it and register again.");
        return RedirectToAction("Approvals");
    }

    // ---- 3.2 c: businesses (filter, suspend, reinstate) ----
    public IActionResult Businesses(string status = "", string type = "")
    {
        var rows = Db.Query(@"SELECT * FROM dbo.allBusinessProfiles
                              WHERE (@s = '' OR status = @s) AND (@t = '' OR business_type = @t)
                              ORDER BY business_name", ("s", status ?? ""), ("t", type ?? ""));
        var reasons = Db.Query("SELECT business_id, suspension_reason FROM dbo.h_SuspendedBusinesses")
                        .ToDictionary(r => r.I("business_id"), r => r.S("suspension_reason"));
        return View(new BusinessesVm { Rows = rows, Reasons = reasons, Status = status ?? "", Type = type ?? "" });
    }

    [HttpPost]
    public IActionResult Suspend(int id, string reason, string status = "", string type = "")
    {
        if (string.IsNullOrWhiteSpace(reason)) { Err("Write a reason for the suspension."); }
        else Flash(Db.Proc("Suspend_Business", ("business_id", id), ("admin_id", Uid), ("reason", reason.Trim())), "Suspend",
                   "The business was suspended. Its products were switched off and its open orders were cancelled and refunded.");
        return RedirectToAction("Businesses", new { status, type });
    }

    [HttpPost]
    public IActionResult Reinstate(int id, string status = "", string type = "")
    {
        Flash(Db.Proc("Reinstate_Business", ("business_id", id), ("super_admin_id", Uid)), "Reinstate", "The business is Active again. The partner can switch products back on.");
        return RedirectToAction("Businesses", new { status, type });
    }

    // ---- 3.2 d: admins (Super Admin only) ----
    public IActionResult Admins()
    {
        if (!IsSuper) { Err("Only a Super Admin can open the admins page."); return RedirectToAction("Admin", "Portal"); }
        return View(new AdminsVm { Admins = Db.Query("SELECT * FROM dbo.h_AdminList ORDER BY admin_id"), Zones = ZoneRows() });
    }

    [HttpPost]
    public IActionResult CreateAdmin(string firstName, string? middleName, string lastName, string username, string password,
                                     string email, string phone, string dob, string role, int? zoneId)
    {
        if (!IsSuper) { Err(Msg.For(-3, "CreateAdmin")); return RedirectToAction("Admin", "Portal"); }
        var dobErr = Validate.Date(dob, "Birth date", out var d);
        var problem = Validate.First(Validate.Required(firstName, "First name"), Validate.Required(lastName, "Last name"),
            Validate.Required(username, "Username"), Validate.Required(password, "Password"), Validate.Email(email),
            Validate.Phone(phone), dobErr, dobErr == null && d > DateTime.Today ? "Birth date cannot be in the future." : null,
            role == "Zone Admin" && zoneId == null ? "A Zone Admin needs a zone." : null);
        if (problem != null) { Err(problem); return RedirectToAction("Admins"); }
        var rc = Db.Proc("Create_Admin", ("first_name", firstName.Trim()), ("middle_name", string.IsNullOrWhiteSpace(middleName) ? null : middleName.Trim()),
            ("last_name", lastName.Trim()), ("username", username.Trim()), ("password", password), ("email", email.Trim()),
            ("phone", phone), ("dob", d), ("role", role), ("zone_id", role == "Zone Admin" ? zoneId : null), ("super_admin_id", Uid));
        Flash(rc, "CreateAdmin", $"The {role} {firstName} {lastName} was created.");
        return RedirectToAction("Admins");
    }

    [HttpPost]
    public IActionResult AssignZone(int adminId, int zoneId)
    {
        Flash(Db.Proc("Assign_Admin_Zone", ("admin_id", adminId), ("zone_id", zoneId), ("super_admin_id", Uid)), "AssignZone", "The Zone Admin now manages the chosen zone.");
        return RedirectToAction("Admins");
    }
}

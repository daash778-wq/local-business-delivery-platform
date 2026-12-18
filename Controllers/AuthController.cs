using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

public class AuthController : BaseController
{
    public AuthController(Db db) : base(db) { }

    private static readonly Dictionary<string, string> LoginFn = new()
    {
        ["Admin"] = "AdminLoginValidation", ["Partner"] = "PartnerLoginValidation",
        ["Rider"] = "RiderLoginValidation", ["Customer"] = "CustomerLoginValidation"
    };

    [HttpGet]
    public IActionResult Login(string role = "Customer")
    {
        if (!LoginFn.ContainsKey(role)) role = "Customer";
        ViewData["Role"] = role;
        return View();
    }

    [HttpPost]
    public IActionResult Login(string role, string username, string password)
    {
        if (!LoginFn.TryGetValue(role ?? "", out var fn)) return RedirectToAction("Index", "Home");
        ViewData["Role"] = role;
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            Err("Enter your username and your password.");
            return View();
        }
        var ok = Convert.ToInt32(Db.Scalar($"SELECT dbo.{fn}(@u, @p)", ("u", username.Trim()), ("p", password)) ?? 0);
        if (ok != 1)
        {
            ModelState.Clear();
            ViewData["Error"] = "Wrong username or password";
            Err("Wrong username or password. Check them and try again.");
            return View();
        }
        var id = Convert.ToInt32(Db.Scalar("SELECT dbo.h_GetUserId(@u)", ("u", username.Trim())));
        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("uid", id);
        HttpContext.Session.SetString("role", role!);
        HttpContext.Session.SetString("uname", username.Trim());
        if (role == "Admin")
        {
            var p = Db.One("SELECT role, zone_id FROM dbo.h_AdminProfile(@a)", ("a", id));
            HttpContext.Session.SetString("arole", p?.S("role") ?? "Zone Admin");
        }
        return RedirectToAction(role!, "Portal");
    }

    [HttpGet]
    public IActionResult Register(string role = "Customer")
    {
        if (role != "Customer" && role != "Partner" && role != "Rider") return RedirectToAction("Index", "Home");
        ViewData["Role"] = role;
        return View(new RegisterVm { Role = role, Zones = ZoneRows() });
    }

    [HttpPost]
    public IActionResult Register(RegisterVm m)
    {
        m.Zones = ZoneRows();
        ViewData["Role"] = m.Role;
        if (m.Role != "Customer" && m.Role != "Partner" && m.Role != "Rider") return RedirectToAction("Index", "Home");
        var dobOk = Validate.Date(m.Dob, "Birth date", out var dob);
        var problem = Validate.First(
            Validate.Required(m.FirstName, "First name"), Validate.Required(m.LastName, "Last name"),
            Validate.Required(m.Username, "Username"), Validate.Required(m.Password, "Password"),
            Validate.Email(m.Email), Validate.Phone(m.Phone), dobOk,
            dobOk == null && dob > DateTime.Today ? "Birth date cannot be in the future." : null,
            m.Role == "Rider" ? Validate.First(Validate.Required(m.VehicleType, "Vehicle type"), Validate.Required(m.PlateNo, "Plate number"),
                                               Validate.Required(m.LicenseNo, "License number"), m.ZoneId == null ? "Choose your zone." : null) : null);
        if (problem != null) { Err(problem); return View(m); }

        var common = new (string, object?)[]
        {
            ("first_name", m.FirstName!.Trim()), ("middle_name", string.IsNullOrWhiteSpace(m.MiddleName) ? null : m.MiddleName.Trim()),
            ("last_name", m.LastName!.Trim()), ("username", m.Username!.Trim()), ("password", m.Password),
            ("email", m.Email!.Trim()), ("phone", m.Phone), ("dob", dob)
        };
        int rc;
        string action = "Register";
        if (m.Role == "Customer") rc = Db.Proc("Customer_Register", common);
        else if (m.Role == "Partner") rc = Db.Proc("Partner_Register", common);
        else
        {
            action = "RegisterRider";
            rc = Db.Proc("Rider_Register", common.Concat(new (string, object?)[]
            { ("vehicle_type", m.VehicleType), ("plate_no", m.PlateNo), ("license_no", m.LicenseNo), ("zone_id", m.ZoneId) }).ToArray());
        }
        if (rc != 0) { Err(Msg.For(rc, action)); return View(m); }
        Ok($"Welcome, {m.FirstName}! Your {m.Role.ToLower()} account was created. You can log in now.");
        return RedirectToAction("Login", new { role = m.Role });
    }

    [HttpPost]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        Ok("You were logged out.");
        return RedirectToAction("Index", "Home");
    }
}

using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

public class HomeController : Controller
{
    private readonly Db _db;
    private readonly IWebHostEnvironment _env;
    public HomeController(Db db, IWebHostEnvironment env) { _db = db; _env = env; }

    /// <summary>Developer check (only when running locally): which database is the website using, and does the seed admin log in?</summary>
    [Route("Home/Status")]
    public IActionResult Status()
    {
        if (!_env.IsDevelopment()) return NotFound();
        try
        {
            var ok = _db.Scalar("SELECT dbo.AdminLoginValidation(@u, @p)", ("u", "mona.hassan"), ("p", "Pass@001"));
            var cust = _db.Scalar("SELECT dbo.CustomerLoginValidation(@u, @p)", ("u", "ahmed.salem"), ("p", "Pass@017"));
            return Content(
                "Connected to the database.\n" +
                "Server:   " + _db.Scalar("SELECT @@SERVERNAME") + "\n" +
                "Database: " + _db.Scalar("SELECT DB_NAME()") + "\n" +
                "Users in this database: " + _db.Scalar("SELECT COUNT(*) FROM dbo.Users") + " (the seed has 24)\n" +
                "Zones in this database: " + _db.Scalar("SELECT COUNT(*) FROM dbo.Zone") + " (the seed has 4)\n" +
                "mona.hassan / Pass@001 as Admin: " + (ok is true ? "VALID" : "NOT valid") + "\n" +
                "ahmed.salem / Pass@017 as Customer: " + (cust is true ? "VALID" : "NOT valid") + "\n",
                "text/plain");
        }
        catch (Exception ex)
        {
            return Content("The website cannot use the database:\n" + ex.Message, "text/plain");
        }
    }

    /// <summary>Start page: Login and Register for each user type (admins only log in).</summary>
    public IActionResult Index()
    {
        var role = HttpContext.Session.GetString("role");
        if (role != null) return RedirectToAction(role, "Portal");
        return View(new HomeVm
        {
            Zones = _db.Query("SELECT zone_name, delivery_fee FROM dbo.h_ZoneList ORDER BY zone_name")
        });
    }

    [Route("Home/Error")]
    [IgnoreAntiforgeryToken]
    public IActionResult Error() => View("~/Views/Shared/Error.cshtml");
}

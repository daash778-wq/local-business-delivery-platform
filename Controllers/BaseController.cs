using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LocalDelivery.Controllers;

/// <summary>Opens a controller/action only for a signed-in user of the given type (Admin, Partner, Rider, Customer).</summary>
public class RoleAttribute : ActionFilterAttribute
{
    private readonly string _role;
    public RoleAttribute(string role) { _role = role; }
    public override void OnActionExecuting(ActionExecutingContext ctx)
    {
        var current = ctx.HttpContext.Session.GetString("role");
        if (current != _role)
        {
            if (ctx.Controller is Controller c)
                c.TempData["err"] = $"Please log in as {(_role == "Admin" ? "an" : "a")} {_role} to open this page.";
            ctx.Result = new RedirectToActionResult("Login", "Auth", new { role = _role });
        }
    }
}

public abstract class BaseController : Controller
{
    protected readonly Db Db;
    protected BaseController(Db db) { Db = db; }

    /// <summary>Id of the signed-in user. Users never type their own id.</summary>
    protected int Uid => HttpContext.Session.GetInt32("uid") ?? 0;
    protected bool IsSuper => HttpContext.Session.GetString("arole") == "Super Admin";

    /// <summary>Reads one part of a page. If that part fails (for example a helper is missing from the database),
    /// the rest of the page still opens, the user sees a short message and the real error goes to the terminal.</summary>
    protected List<Row> SafeQuery(string what, string sql, params (string, object?)[] p)
    {
        try { return Db.Query(sql, p); }
        catch (Exception ex)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<BaseController>>()
                .LogError(ex, "Could not load {What}. Query: {Sql}", what, sql);
            var msg = $"{what} could not be loaded right now.";
            var prev = TempData.Peek("err") as string;
            TempData["err"] = string.IsNullOrEmpty(prev) ? msg : prev + " " + msg;
            return new List<Row>();
        }
    }

    protected void Ok(string message) => TempData["ok"] = message;
    /// <summary>Shows an error. If an earlier step of the same request chain already set one (for example a refused
    /// action that then redirects to a page with its own check), the first message is kept: it is the real reason.</summary>
    protected void Err(string message)
    {
        if (TempData.Peek("err") is string first && !string.IsNullOrEmpty(first)) return;
        TempData["err"] = message;
    }

    /// <summary>Shows success or the message of the return code, and returns true when the action succeeded.</summary>
    protected bool Flash(int rc, string action, string okMessage)
    {
        if (rc == 0) { Ok(okMessage); return true; }
        Err(Msg.For(rc, action));
        return false;
    }

    /// <summary>Default date range for report pages: last 120 days.</summary>
    protected static (string from, string to) DefaultRange(string? from, string? to)
        => (string.IsNullOrWhiteSpace(from) ? DateTime.Today.AddDays(-120).ToString("yyyy-MM-dd") : from,
            string.IsNullOrWhiteSpace(to) ? DateTime.Today.ToString("yyyy-MM-dd") : to);

    protected List<Row> ZoneRows() => Db.Query("SELECT zone_id, zone_name, delivery_fee FROM dbo.h_ZoneList ORDER BY zone_name");

    /// <summary>Reads a date range from the page. Returns false (and flashes a message) when a date is invalid or the start is after the end.</summary>
    protected bool ParseRange(string? from, string? to, out string f, out string t, out DateTime fd, out DateTime td)
    {
        (f, t) = DefaultRange(from, to);
        fd = td = DateTime.Today;
        if (Validate.Date(f, "The start date", out fd) != null || Validate.Date(t, "The end date", out td) != null)
        { Err("Choose valid dates."); return false; }
        if (fd > td) { Err("The start date must be before the end date."); return false; }
        return true;
    }
}

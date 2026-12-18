using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Customer: saved cards (3.5 c). Only the last 4 digits are ever shown.</summary>
[Role("Customer")]
public class CardsController : BaseController
{
    public CardsController(Db db) : base(db) { }

    public IActionResult Index() => View(new CardsVm { Cards = Db.Query("SELECT * FROM dbo.h_MyCards(@c) ORDER BY card_id", ("c", Uid)) });

    [HttpPost]
    public IActionResult Add(string cardNo, string holder, string expiry)
    {
        cardNo = (cardNo ?? "").Replace(" ", "");
        var dateErr = Validate.Date(expiry, "The expiry date", out var exp);
        var problem = Validate.First(Validate.Card(cardNo), Validate.Required(holder, "The card holder name"), dateErr,
                                     dateErr == null && exp.Date < DateTime.Today ? "This card is expired. Use a card with a later expiry date." : null);
        if (problem != null) { Err(problem); return RedirectToAction("Index"); }
        Flash(Db.Proc("Add_Card", ("customer_id", Uid), ("card_no", cardNo), ("card_holder_name", holder.Trim()), ("expiration_date", exp.Date)), "Card",
              $"The card ending in {cardNo[^4..]} was saved.");
        return RedirectToAction("Index");
    }
}

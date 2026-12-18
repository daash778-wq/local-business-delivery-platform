using LocalDelivery.Models;
using LocalDelivery.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Controllers;

/// <summary>Customer: addresses (3.5 b).</summary>
[Role("Customer")]
public class AddressesController : BaseController
{
    public AddressesController(Db db) : base(db) { }

    public IActionResult Index(int? edit)
    {
        var list = Db.Query("SELECT * FROM dbo.h_MyAddresses(@c) ORDER BY address_id", ("c", Uid));
        return View(new AddressesVm { Addresses = list, Zones = ZoneRows(), Editing = edit == null ? null : list.FirstOrDefault(a => a.I("address_id") == edit) });
    }

    [HttpPost]
    public IActionResult Add(string description, int? zoneId)
    {
        var problem = Validate.First(Validate.Required(description, "The address description"), zoneId == null ? "Choose the zone of the address." : null);
        if (problem != null) { Err(problem); return RedirectToAction("Index"); }
        Flash(Db.Proc("Add_Customer_Address", ("customer_id", Uid), ("description", description.Trim()), ("zone_id", zoneId)), "Address",
              "The address was added and is now your active address.");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Update(int addressId, string description, int? zoneId)
    {
        var problem = Validate.First(Validate.Required(description, "The address description"), zoneId == null ? "Choose the zone of the address." : null);
        if (problem != null) { Err(problem); return RedirectToAction("Index", new { edit = addressId }); }
        Flash(Db.Proc("Update_Delete_Customer_Address", ("customer_id", Uid), ("address_id", addressId), ("description", description.Trim()), ("zone_id", zoneId), ("action", "Update")),
              "Address", "The address was updated.");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int addressId)
    {
        Flash(Db.Proc("Update_Delete_Customer_Address", ("customer_id", Uid), ("address_id", addressId), ("description", null), ("zone_id", null), ("action", "Delete")),
              "Address", "The address was deleted.");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult SetActive(int addressId)
    {
        Flash(Db.Proc("Change_Active_Address", ("customer_id", Uid), ("new_address_id", addressId)), "ActiveAddress",
              "Your active address was changed. Businesses and carts now follow this address.");
        return RedirectToAction("Index");
    }
}

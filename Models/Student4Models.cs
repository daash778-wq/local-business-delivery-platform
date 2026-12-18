using LocalDelivery.Services;

namespace LocalDelivery.Models;

public class AddressesVm
{
    public List<Row> Addresses { get; set; } = new();
    public List<Row> Zones { get; set; } = new();
    public Row? Editing { get; set; }
}

public class CardsVm { public List<Row> Cards { get; set; } = new(); }

public class CartVm
{
    public Row? Profile { get; set; }
    public int? CartId { get; set; }
    public List<Row> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
}

public class CheckoutGroup
{
    public string Business { get; set; } = "";
    public List<Row> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal Fee { get; set; }
}

public class CheckoutVm
{
    public Row? Profile { get; set; }
    public List<CheckoutGroup> Groups { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal Fees { get; set; }
    public decimal Discount { get; set; }
    public decimal Total => Subtotal + Fees - Discount;
    public List<Row> Vouchers { get; set; } = new();
    public List<Row> Cards { get; set; } = new();
    public int? VoucherId { get; set; }
    public string VoucherText { get; set; } = "";
    public bool HasUnavailable { get; set; }
}

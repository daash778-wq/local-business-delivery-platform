using LocalDelivery.Services;

namespace LocalDelivery.Models;

public class RegisterVm
{
    public string Role { get; set; } = "Customer";
    public string? FirstName { get; set; }
    public string? MiddleName { get; set; }
    public string? LastName { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Dob { get; set; }
    public string? VehicleType { get; set; }
    public string? PlateNo { get; set; }
    public string? LicenseNo { get; set; }
    public int? ZoneId { get; set; }
    public List<Row> Zones { get; set; } = new();
}

public class AdminsVm
{
    public List<Row> Admins { get; set; } = new();
    public List<Row> Zones { get; set; } = new();
}

public class BusinessesVm
{
    public List<Row> Rows { get; set; } = new();
    public Dictionary<int, string> Reasons { get; set; } = new();
    public string Status { get; set; } = "";
    public string Type { get; set; } = "";
}

public class CustomerDashVm
{
    public Row? Profile { get; set; }
    public int ActiveOrders { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalSpent { get; set; }
    public int Vouchers { get; set; }
    public int Favorites { get; set; }
    public int CartItems { get; set; }
    public List<Row> Recent { get; set; } = new();
    public List<Row> Picks { get; set; } = new();
    public List<Row> Popular { get; set; } = new();
    public int? ActiveOrderId { get; set; }
    public int ActivePct { get; set; }
}

public class PartnerDashVm
{
    public Row? Biz { get; set; }
    public List<Row> Phones { get; set; } = new();
    public List<Row> Sales { get; set; } = new();
    public Row? Feedback { get; set; }
    public int ProductsTotal { get; set; }
    public int ProductsOn { get; set; }
}

public class RiderDashVm
{
    public Row? Profile { get; set; }
    public Row? Earnings { get; set; }
    public Row? Rating { get; set; }
    public List<Row> Active { get; set; } = new();
}

public class HomeVm
{
    public List<Row> Zones { get; set; } = new();
    public List<Row> Best { get; set; } = new();
}

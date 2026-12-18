using LocalDelivery.Services;

namespace LocalDelivery.Models;

public class VouchersVm
{
    public List<Row> Active { get; set; } = new();
    public List<Row> Customers { get; set; } = new();
}

public class BlacklistVm
{
    public List<Row> Customers { get; set; } = new();
    public List<Row> Blacklisted { get; set; } = new();
    public int MyId { get; set; }
}

public class ZoneCmp
{
    public string Zone { get; set; } = "";
    public decimal Fee { get; set; }
    public int Businesses { get; set; }
    public int Orders { get; set; }
    public decimal? AvgOrder { get; set; }
    public decimal Commission { get; set; }
    public int Deliveries { get; set; }
    public decimal? AvgDelivery { get; set; }
    public string Tag { get; set; } = "";
}

public class CompareVm
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public List<ZoneCmp> Zones { get; set; } = new();
}

public class RevenueVm
{
    public string Date { get; set; } = "";
    public List<Row> Rows { get; set; } = new();
}

public class DashboardVm
{
    public Row? Snapshot { get; set; }
    public List<Row> Mismatches { get; set; } = new();
    public int PendingApprovals { get; set; }
    public int Blacklisted { get; set; }
    public int ActiveVouchers { get; set; }
    public decimal EarnedToday { get; set; }
    public List<KeyValuePair<string, int>> ZoneOrders { get; set; } = new();
    public List<Row> TopProducts { get; set; } = new();
}

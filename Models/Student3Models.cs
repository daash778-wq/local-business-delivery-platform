using LocalDelivery.Services;

namespace LocalDelivery.Models;

public class PartnerBusinessVm
{
    public Row? Biz { get; set; }
    public List<Row> Phones { get; set; } = new();
    public List<Row> Zones { get; set; } = new();
}

public class PartnerProductsVm
{
    public Row? Biz { get; set; }
    public List<Row> Products { get; set; } = new();
    public Row? Editing { get; set; }
}

public class PartnerPerformanceVm
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public bool HasBusiness { get; set; }
    public List<Row> Sales { get; set; } = new();
    public Row? Feedback { get; set; }
}

public class RiderPerformanceVm
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public Row? Earnings { get; set; }
    public Row? Rating { get; set; }
    public List<Row> History { get; set; } = new();
    public decimal? AvgMinutes { get; set; }
}

public class RidersVm
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public List<Row> Top { get; set; } = new();
    public List<Row> All { get; set; } = new();
    public decimal AvgDeliveries { get; set; }
}

public class MarketVm
{
    public List<Row> Products { get; set; } = new();
    public List<Row> Businesses { get; set; } = new();
}

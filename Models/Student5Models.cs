using LocalDelivery.Services;

namespace LocalDelivery.Models;

public class SearchVm
{
    public string Q { get; set; } = "";
    public bool Searched { get; set; }
    public List<Row> Results { get; set; } = new();
}

public class CategoriesVm
{
    public List<string> Categories { get; set; } = new();
    public string Category { get; set; } = "";
    public Row? Profile { get; set; }
    public List<Row> Results { get; set; } = new();
}

public class BusinessPageVm
{
    public Row? Details { get; set; }
    public List<Row> Products { get; set; } = new();
    public bool IsFavorite { get; set; }
    public HashSet<int> FavoriteProducts { get; set; } = new();
    public string MyZone { get; set; } = "";
}

public class FavoritesVm
{
    public List<Row> Products { get; set; } = new();
    public List<Row> Businesses { get; set; } = new();
    public List<Row> Recommended { get; set; } = new();
}

public class OrderCard
{
    public Row Order { get; set; } = new();
    public List<Row> Parts { get; set; } = new();
    public bool OnTheWay { get; set; }
    public DateTime? Eta { get; set; }
    public bool CanCancel { get; set; }
    public string RefundText { get; set; } = "";
}

public class OrdersVm { public List<OrderCard> Orders { get; set; } = new(); }

public class ReorderVm
{
    public Row Order { get; set; } = new();
    public List<Row> Addresses { get; set; } = new();
}

public class FeedbackVm
{
    public int OrderId { get; set; }
    public Row Part { get; set; } = new();
}

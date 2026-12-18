using System.Text.RegularExpressions;

namespace LocalDelivery.Services;

/// <summary>Runs once when the website starts. Prints in the terminal which database objects the website uses
/// but cannot find, so a missing script (for example Team_92.sql) is spotted at once instead of as a broken page.</summary>
public static class DbCheck
{
    // Every view, function, table and procedure the website calls.
    private static readonly string[] Needed =
    {
        "ActiveVouchers", "Add_Card", "Add_Customer_Address", "Add_To_Cart", "AdminLoginValidation", "Approve_Business",
        "Assign_Admin_Zone", "Blacklist_Customer", "BusinessFeedbackOverview", "BusinessRatingsSummary", "BusinessSalesReport", "BusinessesPerZone",
        "Calculate_Voucher_Discount", "Cancel_Order", "Change_Active_Address", "Checkout_Cart", "Create_Admin", "Create_Cart",
        "Create_Zone", "CustomerLoginValidation", "Customer_Register", "Daily_Revenue_Report", "Issue_Voucher", "Lift_Customer_Blacklist",
        "Mark_Delivered", "Mark_Picked_Up", "My_Active_Deliveries", "My_Delivery_History", "My_Earnings", "My_Favorites",
        "My_Order_History", "My_Rating_Summary", "Nearby_Businesses_By_Category", "Partner_Register", "PendingBusinessApprovals", "Platform_Health_Snapshot",
        "Rate_Rider", "Recommended_Products", "Reconcile_Order_Totals", "Register_Business", "Reinstate_Business", "Reject_Business",
        "Remove_From_Cart", "Reorder", "RiderPerformanceSummary", "Rider_Register", "Search_Platform", "Set_Product_Promotion",
        "Set_Rider_Availability", "Submit_Feedback", "Suspend_Business", "Toggle_Favorite", "Toggle_Product_Status", "TopRiders",
        "TopSellingProducts", "Update_Business_Info", "Update_Delete_Customer_Address", "Update_Zone_Fee", "Upsert_Product", "Users",
        "Zone", "ZoneDeliveryPerformance", "ZoneOrderReport", "allBusinessProfiles", "h_AdminList", "h_AdminProfile",
        "h_BlacklistedCustomers", "h_BusinessDetails", "h_BusinessPhones", "h_BusinessProducts", "h_CartItems", "h_CustomerList",
        "h_CustomerProfile", "h_GetUserId", "h_MyActiveCart", "h_MyAddresses", "h_MyBusiness", "h_MyCards",
        "h_MyProducts", "h_MyVouchers", "h_OrderSubOrders", "h_RiderProfile", "h_S5_MyFavoriteBusinesses", "h_S5_OwnsOrder",
        "h_S5_OwnsSuborder", "h_S5_ProductCategories", "h_S5_RefundPreview", "h_SuspendedBusinesses", "h_ZoneList",
    };

    public static void Run(Db db, ILogger log, string connectionString)
    {
        var dbName = Regex.Match(connectionString, @"(?:Database|Initial Catalog)=([^;]+)", RegexOptions.IgnoreCase).Groups[1].Value;
        try
        {
            var values = string.Join(",", Needed.Select(n => $"('{n}')"));
            var missing = db.Query($"SELECT v.name FROM (VALUES {values}) v(name) WHERE OBJECT_ID(N'dbo.' + v.name) IS NULL ORDER BY v.name")
                            .Select(r => r.S("name")).ToList();
            if (missing.Count == 0)
            {
                log.LogInformation("Database check: {Db} has every object the website needs.", dbName);
                return;
            }
            var helpers = missing.Where(m => m.StartsWith("h_S5_")).ToList();
            log.LogWarning("Database check: {Db} is missing {Count} object(s) the website needs: {List}", dbName, missing.Count, string.Join(", ", missing));
            if (helpers.Count > 0)
                log.LogWarning("The h_S5_ helpers come from Team_92.sql: run it in SSMS on {Db}. Without them Browse, Favorites and parts of My orders cannot load.", dbName);
            if (missing.Count > helpers.Count)
                log.LogWarning("The other missing objects come from the given database script: run it on {Db} (with the database name changed to {Db}).", dbName, dbName);
        }
        catch (Exception ex)
        {
            log.LogError("Database check: could not reach the database {Db}. Check the server and database name in appsettings.json. ({Message})", dbName, ex.Message);
        }
    }
}

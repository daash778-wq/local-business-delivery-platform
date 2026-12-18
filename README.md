# local-business-delivery-platform

A multi-vendor food and pharmacy delivery marketplace built with **SQL Server** and **ASP.NET Core MVC (.NET 8)** by a team of 5 for Databases I (Winter 2026).

## Key Features
- **Relational Database (`Team_92.sql`):** 25-table normalized SQL Server schema using subtype tables, primary/foreign keys, and constraints across users, businesses, riders, admins, orders, payments, and vouchers.
- **Stored Procedures & Validation:** Standardized return-code scheme for input validation, role checks, and state transitions.
- **Business Suspension & Reporting:** Workflows to suspend businesses (disabling listings, cancelling open order segments, refunding wallets, restoring vouchers, recalculating parent order status), plus zone management and revenue/commission reports.
- **Multi-Role Web Portal:** Separate interfaces for Customers (browse, cart, addresses, orders), Partners (business management), Riders (deliveries), and Admins (accounts, market, vouchers, zones).

## Tech Stack
- **Database:** SQL Server (SQL)
- **Backend / Web:** ASP.NET Core MVC (.NET 8, C#)
- **Frontend:** Razor Views, CSS, JavaScript

## Project Structure
- `Team_92.sql` — Database schema, tables, constraints, views, functions, and stored procedures
- `Controllers/` — MVC controllers for Auth, Admin, Customer, Partner, and Rider flows
- `Models/` — View models (`Shared.cs`, `Student1Models.cs` – `Student5Models.cs`)
- `Services/` — Database connection (`Db.cs`, `DbCheck.cs`), formatting (`Fmt.cs`), messaging (`Msg.cs`), and validation (`Validate.cs`)
- `ViewComponents/` — Reusable UI badges and dashboard widgets
- `Views/` — Razor pages grouped by controller
- `wwwroot/` — Static assets (`css/site.css`, `js/site.js`)

## How to Run Locally
1. Open `Team_92.sql` in SQL Server Management Studio (SSMS) and execute it to create the database and objects.
2. Update the connection string in `appsettings.json` to match your local SQL Server instance.
3. Open the `Source/` folder in Visual Studio or VS Code and run:
   ```bash
   dotnet run


Dana Ashraf — Database schema & SQL procedures (Team_92.sql), core DB services (Services/Db.cs, DbCheck.cs), Admin Zones (AdminZonesController.cs, Views/AdminZones/), Student1Models.cs.

Zein Abdelbaky — Authentication & Accounts (AuthController.cs, AdminAccountsController.cs, BaseController.cs), shared layouts, Student2Models.cs.

Rawan Amgad — Browsing, Cart, Cards & Addresses (BrowseController.cs, CartController.cs, CardsController.cs, AddressesController.cs), Student3Models.cs.

Mariam Wessam — Orders, Partner Portal & Market Admin (OrdersController.cs, PartnerController.cs, AdminMarketController.cs), Student4Models.cs.

Seifeldin — Rider Portal, Vouchers & Home/Portal dashboards (RiderController.cs, AdminVouchersController.cs, PortalController.cs, HomeController.cs), ViewComponents/, wwwroot/, helper services (Fmt.cs, Msg.cs, Validate.cs), Student5Models.cs.

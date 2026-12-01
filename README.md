# SaigonBite — Cloud-Kitchen Food Delivery Hub

SaigonBite is a cloud-kitchen food-delivery web application built for Team F5's Introduction to Software Engineering project.

| Project detail | Value |
|---|---|
| Team | F5 |
| Chosen tier | Tier 2 |
| Framework | ASP.NET Core MVC / .NET 8 |
| Data access | Entity Framework Core, Database-First |
| Database | Microsoft SQL Server / SQL Server Express |
| UI | Razor Views and Bootstrap 5 |
| IDE | Visual Studio 2022 |

The application supports Local Customers and Foreign Tourists, with separate operational workflows for Kitchen Staff, Shippers and System Admins.

## Features

### Customer ordering — UC1

- Register and sign in as a Local Customer or Foreign Tourist.
- Discover active hubs and browse available menu items from brands assigned to the selected hub.
- Build a basket using items from one hub, update quantities and remove items.
- Preview checkout pricing and see the subtotal, discounts, delivery fee, surcharges and rounded total.
- Apply one eligible voucher to an order.
- Place an order, view its status history, edit items while the order is `Placed`, or cancel when permitted.
- Use actor-specific mock payment methods:
  - Local Customers: MoMo, VNPay or Cash on Delivery.
  - Foreign Tourists: Apple Pay, PayPal or Cash on Delivery.
- Demonstrate an online payment decline and retry in Development mode.

### Hub administration — UC2

- Create, view and edit hubs.
- Assign active brands to a hub.
- Set a positive whole-number kitchen capacity.
- View current load calculated from orders in `Confirmed` or `Preparing`.
- Deactivate hubs while preserving their order history.
- Prevent new orders when hub load reaches 90% or more.

### Admin management

- Create, edit, deactivate and reactivate brands and menu items.
- Control menu-item availability.
- Permanently delete only inactive, unreferenced menu items and brands; records used by order history are retained.
- Create, edit, deactivate and reactivate vouchers.
- Toggle the Heavy-Rain setting used by new orders.
- Manage operational user accounts for Kitchen Staff, Shippers and Admins. Customer accounts use the customer registration flow.

### Order operations and reports

- Kitchen Staff can process orders for their assigned hub through the permitted order-state transitions.
- Admins can assign Shippers to orders that are Ready.
- Shippers can act only on orders assigned to them. Cash on Delivery requires cash confirmation before an order can be marked Delivered.
- R1 Revenue Report groups revenue by menu category and payment method and excludes Cancelled and Failed orders.
- R2 Hub Utilization Report shows orders handled, average Confirmed-to-Ready preparation time, current load and Quiet Kitchen discount counts.

## Business-rule implementation

The application centralizes pricing in `Services/PricingService.cs` and order-state validation in `Services/OrderWorkflowService.cs`.

The implementation covers the specified minimum subtotal and delivery-distance limits; distance-based delivery fees; rush-hour and heavy-rain surcharges; Quiet Kitchen discounts; voucher validation and limits; free delivery; final rounding to the nearest VND 1,000; basket line and quantity limits; hub-capacity protection; actor-specific payment options; COD restrictions; cancellation/refund simulation; order snapshots and status history.

Payment gateways and registration verification are simulated. The project does not connect to live payment providers or send real SMS/email OTP messages.

## Architecture and repository structure

The project uses an MVC structure:

- `Controllers/` — HTTP endpoints and role-gated request handling.
- `Services/` — pricing, order placement, workflow, payments, hub management, admin management and reporting logic.
- `Data/` — SQL Server DbContext and entity mappings.
- `Models/` and `ViewModels/` — service models and page models.
- `Views/` — Razor user-interface pages.
- `wwwroot/` — CSS and static assets.
- `sql/` — SQL Server database creation script.
- `QA/` — UC1, UC2 and admin test plans.
- `SaigonBite.UC1.Tests/` — xUnit service and workflow tests using an isolated SQLite in-memory database.

## Requirements

Install the following before running the application:

- .NET 8 SDK.
- Visual Studio 2022 with the ASP.NET and web development workload, or the .NET CLI.
- SQL Server Express (the default configuration uses `.\\SQLEXPRESS`).
- SQL Server Management Studio (SSMS), or another SQL client, to execute the database script.

## Database setup

1. Clone the repository and open `SaigonBite.sln` in Visual Studio 2022.
2. Start the SQL Server Express instance `.\\SQLEXPRESS`.
3. Open `sql/01_Create_SaigonBite.sql` in SSMS and execute it. The script creates the `SaigonBiteDb` database and the required tables.
4. Check the `SaigonBite` connection string in `appsettings.json`. The default value is configured for local SQL Server Express with Windows Authentication:

   ```text
   Server=.\SQLEXPRESS;Database=SaigonBiteDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
   ```

5. Restore NuGet packages and build the solution.
6. Set `SaigonBite.Web` as the startup project and run the `SaigonBite.Web` Development launch profile (F5).

The Development launch profile uses:

- HTTPS: `https://localhost:7188`
- HTTP: `http://localhost:5188`

The application seeds sample hubs, menu items and demo accounts only when running in the Development environment. Do not use the sample accounts on a production deployment.

## Run and test from PowerShell

Run these commands from the repository root:

```powershell
dotnet restore .\SaigonBite.sln
dotnet build .\SaigonBite.sln
dotnet test .\SaigonBite.sln --logger "console;verbosity=normal"
dotnet run --project .\SaigonBite.Web.csproj --launch-profile SaigonBite.Web
```

The test project uses SQLite in-memory databases for isolated service and workflow tests. Running the tests does not require the SQL Server Express database.

## Development demo accounts

When the application is running in the Development environment and the database has been seeded, these sample accounts are available:

| Role | Login | Password |
|---|---|---|
| System Admin | `admin@saigonbite.test` | `SaigonBite123!` |
| Kitchen Staff | `kitchen@saigonbite.test` | `SaigonBite123!` |
| Shipper | `shipper@saigonbite.test` | `SaigonBite123!` |
| Local Customer | `local@saigonbite.test` | `SaigonBite123!` |
| Foreign Tourist | `tourist@saigonbite.test` | `SaigonBite123!` |

These accounts and passwords are for local demonstrations only. They are not production credentials. New customer registrations use a simulated verification code displayed by the Development registration flow.

## Figma design

[SaigonBite — Team F5 Figma design](https://www.figma.com/design/Ed0YkECRk5N2oILDq3ZYKe/Team-F5?node-id=3-2&t=ADr9UFkCcWfoYqwU-1)

The interface uses a navy navigation shell, orange primary actions, neutral backgrounds, responsive layouts and status indicators.

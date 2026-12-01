# SaigonBite — UC1 Place and Manage Orders

**UC1 owner:** Ngô Xuân Thịnh (524K0029)  
**Tier:** 2 — ASP.NET Core MVC, SQL Server, Bootstrap  
**Database:** SQL Server Express (`.\\SQLEXPRESS`)  
**Target framework:** .NET 8 (Visual Studio 2022 17.8+)

This repository contains the UC1 implementation for SaigonBite: customer hub/menu browsing, basket management, checkout and pricing, mock payment strategies, order creation/editing/tracking/cancellation, shared order lifecycle support, and the R1 Revenue Report.

## Included features

- Customer-only hub discovery and menu access. Guests are redirected to sign in; only Local Customers and Foreign Tourists can browse.
- One-hub basket with per-line quantity updates/removal, quantity limits, and basket clearing.
- Pricing rules BR1–BR11, including Quiet Kitchen discounts, vouchers, distance-based delivery, rush-hour/rain surcharges, free delivery, and final VND 1,000 rounding.
- Order validation and hub load protection (BR8, BR12).
- Actor-specific mock payments using a Strategy pattern (BR13–BR14), with a Development-only decline/retry demonstration.
- Order placement, immutable pricing-condition snapshots, edit while Placed, tracking/status history, cancellation and simulated refunds (BR15–BR17).
- A limited kitchen/shipper hand-off workflow to exercise the shared order state machine.
- R1 Revenue Report (FR18), excluding Cancelled and Failed orders.
- Automated unit and service workflow tests using an isolated SQLite in-memory database.

## Open in Visual Studio

1. Open `SaigonBite.sln` in Visual Studio 2022 (17.8 or newer).
2. Restore NuGet packages.
3. Connect SSMS to `\\.\\SQLEXPRESS` using Windows Authentication.
4. Execute `sql/01_Create_SaigonBite.sql`.
5. Confirm `appsettings.json` points to `Server=.\\SQLEXPRESS;Database=SaigonBiteDb`.
6. Set `SaigonBite.Web` as the startup project and run with F5.

See [the detailed setup and demonstration guide](docs/UC1-IMPLEMENTATION.md) for database setup, demo accounts, payment retry, and test instructions.

## Scope

This repository implements UC1 and only the operational hand-off endpoints needed to exercise UC1's shared order lifecycle. It does **not** implement the UC2 Hub Management CRUD or the R2 Hub Utilization report. Payment gateways and registration verification are simulated; no live payment API or SMS/email service is connected.

## Figma reference

[SaigonBite Team F5 design](https://www.figma.com/design/Ed0YkECRk5N2oILDq3ZYKe/Team-F5?node-id=3-2&t=ADr9UFkCcWfoYqwU-1)

The implementation follows the report's navy sidebar, orange actions, pale neutral backgrounds, cards, price breakdown, and order-tracking timeline. Food illustrations use placeholders rather than original Figma image assets.

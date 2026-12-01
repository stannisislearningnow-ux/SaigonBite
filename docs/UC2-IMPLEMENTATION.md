# UC2 - Manage Hubs & Capacity

**Owner:** Huỳnh Kỳ Anh (524K0013)  
**Project:** SaigonBite · Team F5 · Tier 2  
**Stack:** ASP.NET Core MVC / Database-First / SQL Server / Bootstrap / .NET 8

## 1. Scope and compatibility

UC2 adds the Admin hub-management workflow and R2 Hub Utilization report to the existing UC1 application. It deliberately reuses the UC1 database contract and does not add or rename tables, change the Hub entity, change the existing pricing/order services, or create a second application shell.

Existing tables/entities used:

- `Hubs`: `HubId`, `Name`, `District`, `Address`, `Capacity`, `IsActive`.
- `HubBrands`: the many-to-many link between a hub and its virtual brands.
- `Brands`: current brand name and active flag.
- `Orders`: hub reference, current status, placement time and `QuietKitchenDiscount`.
- `OrderStatusHistories`: timestamped Confirmed and Ready events.

The UC1 `BrowseController` already excludes inactive hubs. The existing UC1 `OrderService` independently calculates the load and rejects a new order when it is at least 90%. UC2 uses the same definition for its list, details and report screens; it does not replace this final UC1 order-placement check.

## 2. Requirement traceability

| Requirement | UC2 implementation |
|---|---|
| FR4 / BR8 | `HubService` counts only Confirmed and Preparing orders, divides by positive capacity and marks load >=90% as blocked. UC1 retains its own pre-placement guard. |
| FR14 | `HubsController` and `HubService` provide Admin-only create, read, update and deactivate operations. Capacity is a positive integer. |
| FR19 | `HubUtilizationReportService` and the R2 view report orders handled, Confirmed-to-Ready preparation minutes, live current load and Quiet Kitchen discount count. |
| FR1 / FR15 dependency | Brand-to-hub assignment uses the existing `HubBrands` table and only permits active brands. UC1 menu browse already queries this relation. |
| BR17 dependency | Capacity edits never update an existing order's `LoadSnapshot`; each order retains its original snapshot. |
| NFR3 | UC2 uses Bootstrap forms, responsive tables/cards and a namespaced stylesheet for 360px / 768px / desktop layouts. |
| NFR4 | The whole controller is protected by `[Authorize(Roles = "SystemAdmin")]`; POST actions use anti-forgery tokens. |

## 3. Use case specification

**Use case name / ID:** UC2 - Manage Hubs & Capacity (CRUD: create, view, edit, deactivate / soft-delete hubs; set capacity; view current load).

**Primary actor:** System Admin.  
**Supporting components:** UC1 `OrderService`, existing `Hub`/`Order` entities, and R2 report service.

**Preconditions:** The signed-in user has the SystemAdmin role; SQL Server and the existing SaigonBite database are available; capacity is a positive whole number.

### Main flow

1. Admin opens Hub Management.
2. System shows all hubs and indicates active/inactive status, location, capacity, current Confirmed/Preparing count and derived load.
3. Admin creates a hub by entering its name, district, address and capacity.
4. Admin optionally assigns active virtual brands using the existing HubBrands relationship.
5. `HubService` validates required fields, a positive integer capacity and active brand IDs before saving the hub as active.
6. Admin opens a hub and edits its details, brand assignments or capacity.
7. `HubService` recalculates the displayed current load from the latest Confirmed/Preparing count and the edited capacity. The load is derived and is not manually editable.
8. At load >=90%, the hub is marked Capacity blocked. UC1 also rejects new order placement for that hub and asks the customer to choose another hub.
9. Admin may deactivate a hub. `IsActive` is set to false; the row, order references and brand links remain.
10. Admin opens R2 and filters by a Vietnam-local date range.
11. R2 reports confirmed orders handled, mean preparation time for orders with a Ready event, live load and count of orders with a positive Quiet Kitchen discount.

### Alternate flows

- **A1 - Capacity edited:** Save a positive integer. The display load changes immediately because it is recalculated from active work / new capacity. Existing order snapshots do not change.
- **A2 - Hub deactivated:** Set `IsActive=false` and preserve historical data. The hub is excluded from UC1's active hub selection but remains visible to Admin and R2.
- **A3 - Brand assignments edited:** Only currently active brands can be newly assigned. Existing links to inactive brands are preserved rather than silently deleted.
- **A4 - No Ready event in period:** The report still counts the order as handled after Confirmed, but it is omitted from the average preparation duration until a Ready event exists.

### Exception flows

- **E1:** Blank/invalid text or capacity <=0 is rejected by model validation and `HubService`; no row is saved or updated.
- **E2:** Any non-System Admin account receives an authorization denial.
- **E3:** A missing or inactive hub cannot be edited; a message is returned without changing it.
- **E4:** A database save exception produces an error and no success message.
- **E5:** UC1 excludes inactive hubs from browsing and rejects inactive hub IDs at order placement.

**Postconditions:** A created/updated hub has a positive integer capacity. Deactivation is soft. Current load is derived from current statuses and capacity; 90% or greater blocks new orders. Existing order history and load snapshots remain intact.

## 4. R2 definitions

| Metric | Definition |
|---|---|
| Orders handled | Distinct orders with a Confirmed status-history event inside the selected date range. |
| Average preparation | For each handled order that has a Ready event after Confirmed, duration from the first Confirmed event to the first subsequent Ready event; average in minutes. Orders not yet Ready do not enter this average. |
| Current load | Current orders in Confirmed or Preparing divided by hub capacity; this is a live measure, not restricted by the report date filter. |
| Quiet Kitchen discounts | Orders placed in the date range with `QuietKitchenDiscount > 0`. |
| Date boundary | Vietnam local time UTC+7. The from date is inclusive from 00:00 and the to date is inclusive through the end of that local day. |

Inactive hubs remain in the report so old orders are not lost when a hub is deactivated.

## 5. Visual design

The new views reuse the UC1 `_Layout.cshtml`, Bootstrap, typography, `.page-heading`, `.eyebrow`, `.panel-card`, `.btn-primary-orange`, `.btn-outline-soft`, `.custom-input` and `.empty-state` conventions. `saigonbite-uc2.css` adds only `uc2-` prefixed classes. The screens follow the Figma direction: navy navigation shell, pale neutral background, white cards, orange primary actions, green normal status, amber busy status, red capacity-blocked status and horizontal utilization bars.

- Hub management page: summary KPI cards, hub table and create/edit/view/deactivate actions.
- Hub detail page: live capacity gauge, current work count and assigned virtual brands.
- R2 page: date filters, report KPI cards and utilization table.

The layout stacks the form/report panels for mobile and keeps tables inside Bootstrap responsive containers.

Figma reference: https://www.figma.com/design/Ed0YkECRk5N2oILDq3ZYKe/Team-F5?node-id=3-2&t=ADr9UFkCcWfoYqwU-1

## 6. Apply and run

1. Check out `feature/uc2-manage-hubs-capacity` in your local SaigonBite clone.
2. Extract this package outside the repository.
3. From the repository root, run `scripts/Apply-UC2-ReadyToMerge.ps1` from the extracted package with `-RepositoryPath` set to the clone root. The script refuses to run on the wrong branch and refuses to overwrite existing files. It copies new files and registers the service classes and Admin navigation/CSS in `Program.cs` and `_Layout.cshtml`.
4. In Visual Studio 2022, restore NuGet packages and run `sql/01_Create_SaigonBite.sql` only if the UC1 database has not already been created. UC2 adds no SQL schema script.
5. Run `dotnet restore`, `dotnet test .\SaigonBite.sln`, and `dotnet build .\SaigonBite.sln`.
6. Run the web project and sign in with the existing Development System Admin demo account (`admin@saigonbite.test`, `SaigonBite123!`).
7. Open Hub management and R2 Hub Utilization from the Admin sidebar.

Do not rerun the database creation script over a live database just to add UC2; UC2 reuses the existing UC1 tables.

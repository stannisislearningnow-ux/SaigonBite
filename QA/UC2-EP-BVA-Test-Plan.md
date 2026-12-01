# UC2 QA Test Plan - Hub Management & Capacity

| Test ID | Feature / input | Expected result | FR / BR |
|---|---|---|---|
| UC2-H01 | Admin opens Hub Management | All hubs display name, district, address, capacity, derived load and status. | FR14 |
| UC2-H02 | Non-admin requests `/Hubs/Index` | Access denied; no hub data is returned. | FR14, NFR4 |
| UC2-H03 | Create hub with valid name/location and capacity 1 | New active hub is saved with capacity 1. | FR14 |
| UC2-H04 | Create hub with capacity 0 | Validation error; no hub is saved. | FR14, BR8 |
| UC2-H05 | Create hub with capacity -1 | Validation error; no hub is saved. | FR14, BR8 |
| UC2-H06 | Submit missing name, district or address | Field validation error; no hub is saved. | FR14 |
| UC2-H07 | Assign one active brand | HubBrands link is saved; UC1 can see the brand under that hub. | FR1, FR14, FR15 |
| UC2-H08 | Attempt to assign an inactive/nonexistent brand ID | Service rejects the command; no invalid link is saved. | FR15 |
| UC2-H09 | Hub has 8 Confirmed/Preparing orders, capacity 10 | Current load displays 80%; accepting orders. | FR4, BR8 |
| UC2-H10 | Hub has 9 Confirmed/Preparing orders, capacity 10 | Current load displays 90%; capacity blocked. | FR4, BR8 |
| UC2-H11 | Hub has 10 Confirmed/Preparing orders, capacity 10 | Current load displays 100%; capacity blocked. | FR4, BR8 |
| UC2-H12 | Same hub also has Placed, Ready, Delivered, Cancelled or Failed orders | These statuses do not contribute to current load. | FR4, BR8 |
| UC2-H13 | Edit capacity from 10 to 20 with 9 live orders | Load changes from 90% to 45%; order LoadSnapshot values remain unchanged. | FR4, BR8, BR17 |
| UC2-H14 | Edit missing/inactive hub | Not-found/inactive message; no modification. | FR14 |
| UC2-H15 | Deactivate hub with historical orders | IsActive becomes false; orders and HubBrands records remain. | FR14 |
| UC2-H16 | Customer opens browse after deactivation | Inactive hub is not listed for a new order. | FR1, FR14 |
| UC2-H17 | R2 filter from=to=one date | Both selected date boundaries are included in Vietnam local time. | FR19 |
| UC2-H18 | Order Confirmed in date range and Ready 35 minutes later | Counted as handled; preparation time contributes 35 minutes. | FR19 |
| UC2-H19 | Order Confirmed in range with no later Ready event | Counted as handled; not included in preparation-time average. | FR19 |
| UC2-H20 | Order placed in range with QuietKitchenDiscount > 0 | Adds one to that hub's Quiet Kitchen discount count. | FR19, BR7 |
| UC2-H21 | Order placed in range with QuietKitchenDiscount = 0 | Does not increment Quiet Kitchen discount count. | FR19, BR7 |
| UC2-H22 | Inactive hub had historical orders | Hub remains visible in R2; old figures remain reportable. | FR19 |
| UC2-H23 | R2 end date earlier than start date | Validation message; invalid range is not used. | FR19 |
| UC2-H24 | DB error while creating/updating/deactivating | Error message, no success confirmation. | FR14 |

## Automated tests included

- `HubServiceTests.cs`: valid create/brand link; capacity lower bounds; current load status filtering; 90% boundary; capacity edit and snapshot preservation; soft deactivation; invalid brand assignment.
- `HubUtilizationReportServiceTests.cs`: confirmed-to-ready average, live load and quiet discount aggregation; inactive hub retention; invalid date range.

These tests are included in the existing `SaigonBite.UC1.Tests` project and use its SQLite in-memory fixture. Run them on a machine with .NET 8 SDK installed. A local build/test has not been executed as part of packaging because the authoring environment does not have the .NET SDK.

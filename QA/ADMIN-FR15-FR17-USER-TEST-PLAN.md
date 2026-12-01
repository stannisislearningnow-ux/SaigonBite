# Admin Management QA Plan — FR15, FR16, FR17 and User Management

Run each case against the integrated local application. Enter actual result, Pass/Fail, tester, date and screenshot/evidence in the Team Workbook only after executing it. These are planned tests, not pre-filled test results.

| Test ID | FR / BR | Technique | Input / Action | Expected result |
|---|---|---|---|---|
| A15-01 | FR15 | Positive | Create a brand with valid name and description | Active brand saved |
| A15-02 | FR15 | Negative | Create a brand with blank name | Rejected; no row saved |
| A15-03 | FR15 | Negative | Create duplicate brand name | Rejected |
| A15-04 | FR15 | Positive | Edit existing brand name/description | Changes saved |
| A15-05 | FR15 | EP | Deactivate a brand linked to a hub/menu item | IsActive=false; HubBrands and MenuItems retained |
| A15-06 | FR15 / FR1 | Integration | Browse as Customer after brand deactivation | Brand's items are excluded from new browsing |
| A15-07 | FR15 | Positive | Create item under an active brand | Item saved and active |
| A15-08 | FR15 | Negative | Create item under inactive/nonexistent brand | Rejected |
| A15-09 | FR15 | BVA | Create item with price = 0 | Accepted |
| A15-10 | FR15 | Negative | Create item with negative price | Rejected |
| A15-11 | FR15 | Positive | Mark active menu item unavailable | IsAvailable=false; excluded from new customer browsing |
| A15-12 | FR15 | History | Deactivate menu item referenced by OrderLine | Row and existing order-line snapshots remain readable |
| A16-01 | FR16 / BR9 | Positive | Create PERCENT voucher with valid fields | Voucher saved active |
| A16-02 | FR16 / BR9 | Positive | Create FIXED voucher with valid fields | Voucher saved active |
| A16-03 | FR16 | Negative | Create voucher with duplicate code | Rejected |
| A16-04 | FR16 / BR9 | BVA | Percentage value = 100 | Accepted |
| A16-05 | FR16 / BR9 | BVA above | Percentage value = 100.01 | Rejected |
| A16-06 | FR16 / BR9 | Negative | Negative value, max discount or minimum subtotal | Rejected |
| A16-07 | FR16 | Negative | ValidTo earlier than ValidFrom | Rejected |
| A16-08 | FR16 / BR9 | Positive | Voucher code includes lowercase and spaces | Stored normalized uppercase without surrounding spaces |
| A16-09 | FR16 / BR9 | Negative | Deactivate voucher, then try to use it at checkout | Voucher not applied; validation message shown |
| A16-10 | FR16 / BR17 | Snapshot | Place order using voucher, edit voucher in Admin, then edit Placed order | Existing order uses saved voucher snapshot; new orders use updated terms |
| A17-01 | FR17 / BR5 | Positive | Enable HeavyRain setting and place new valid order | New order has RainSnapshot=true and RainSurcharge=10,000 |
| A17-02 | FR17 / BR5 | Positive | Disable HeavyRain setting and place new valid order | New order has RainSnapshot=false and RainSurcharge=0 |
| A17-03 | FR17 / BR17 | Snapshot | Place order while rain is on, then turn rain off | Existing RainSnapshot and RainSurcharge remain unchanged |
| A17-04 | FR17 / NFR4 | Security | Customer posts to UpdateHeavyRain | Access denied; setting unchanged |
| AU-01 | User management | Positive | Admin creates Kitchen Staff with active Hub | User and KitchenStaffProfile saved in one transaction |
| AU-02 | User management | Positive | Admin creates Shipper | User saved with Shipper role |
| AU-03 | User management | Positive | Admin creates second System Admin | User saved with SystemAdmin role |
| AU-04 | User management / FR13 | Guard | Admin attempts to create Local Customer / Foreign Tourist through Admin form/service | Rejected; customer registration + verification flow remains the creation route |
| AU-05 | NFR4 | Security | Inspect password value after Admin creates an account | Stored PasswordHash verifies with PasswordHasher; plaintext is not stored |
| AU-06 | User management | Negative | Create account with duplicate email | Rejected |
| AU-07 | User management | Negative | Create Kitchen Staff without active hub | Rejected; no user row remains |
| AU-08 | User management | Validation | Create with password under 8 characters | Rejected |
| AU-09 | User management | Soft delete | Deactivate a customer referenced by an order | IsActive=false; order remains readable |
| AU-10 | NFR4 | Security | Deactivate user, then request an authenticated page with old cookie | Cookie validation rejects the inactive account |
| AU-11 | User management | Guard | Admin tries to deactivate own currently signed-in account | Rejected |
| AU-12 | User management | Guard | Try to deactivate last active System Admin | Rejected |
| AU-13 | User management | Positive | Reactivate previously deactivated account | IsActive=true; account may sign in again |
| AU-14 | NFR4 | Security | Customer/Kitchen Staff/Shipper opens Admin controller | Access denied |

## Manual responsive / localization checks

Check these pages at 360px, 768px and 1366px widths:

- Brand Management
- Menu Management
- Voucher Management
- Heavy-Rain Settings
- User Management

Toggle EN/VI and verify the new Admin navigation labels. Record screenshots and actual results.

## Notes

- Do not physically delete brands, menu items, vouchers or users that may be referenced by historical orders.
- `IsAvailable` is separate from `IsActive`: unavailable items remain administratively active but are hidden from new orders.
- The existing `PricingService` remains the only location for voucher and price calculations.
- HeavyRain is read by UC1 OrderService when placing an order; order snapshots preserve the previous setting.
- This plan is not a completed result sheet. Record only tests that were actually run.

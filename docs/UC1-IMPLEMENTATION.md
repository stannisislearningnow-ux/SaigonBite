# SaigonBite — UC1 Place and Manage Orders

**Owner in the team report:** Ngô Xuân Thịnh (524K0029)
**Tier:** Tier 2
**Architecture:** ASP.NET Core MVC, SQL Server, Entity Framework Core Database-First, Bootstrap
**Scope:** UC1 only, plus the shared order lifecycle support and R1 Revenue Report assigned to the UC1 owner.

This is a starter implementation based on the supplied SaigonBite Part 1/Part 2 reports, project specification, workbook and Figma board. It implements the customer-facing screens and core service layer; it does not implement UC2 Hub CRUD or R2 Hub Utilization.

## Sign-in requirement for hub browsing

- Hub discovery and menu browsing are protected by a class-level `[Authorize(Roles = "LocalCustomer,ForeignTourist")]` rule on `BrowseController`; the controller applies the gate server-side to every action. Only signed-in `LocalCustomer` and `ForeignTourist` accounts can open `/Browse/Index` or select a hub.
- A guest who opens `/`, `/Browse`, or a direct `/Browse/Index?hubId=...` URL is redirected to the sign-in page by cookie authentication. The requested local URL is preserved in `ReturnUrl`, so after a successful customer sign-in the customer returns to the page they requested.
- Basket actions remain customer-role protected, and `OrdersController` already requires the same two customer roles.
- The sidebar shows hub browsing links only to signed-in customers. Guests see sign-in and account-creation links instead. Accounts with operational roles see an access-denied page rather than the customer hub. `AccountController.Login` validates the return URL as a local URL and redirects the customer back to the page requested before sign-in.

### Manual sign-in acceptance test

1. Run the app and open a private/incognito browser window, or sign out.
2. Navigate directly to `/Browse/Index?hubId=1`. The browser should be redirected to `/Account/Login` with a `ReturnUrl` parameter. No hub or menu data should be rendered before sign-in.
3. Sign in with a Local Customer or Foreign Tourist account. The browser should return to the requested Browse page.
4. Sign out and repeat the direct URL test. It should require sign-in again.
5. Sign in using a Kitchen Staff, Shipper or System Admin account and try `/Browse/Index`. The app should show Access Denied because hub browsing is customer-only.
6. Run the `BrowseAuthorizationTests` in Test Explorer to ensure the controller remains protected by the customer-role authorization metadata.

## 1. What is included

### Customer use case screens

- **Browse hubs and menus:** one selected hub per basket, only active/available items belonging to brands operated by that hub.
- **Editable basket:** update each line quantity (1–20), remove one item, clear the full basket, and see the refreshed subtotal before checkout.
- **Checkout:** delivery address and simulated distance, optional voucher, customer-type-specific payment methods and a full price breakdown. In Development only, a checkbox can force an online mock payment to decline so the customer can see the failure and retry.
- **My orders / tracking:** order list, lifecycle progress, item/price snapshots, address and audit history.
- **Edit placed order:** only while the order is `Placed`; recalculation uses the original placement timestamp, load snapshot and rain snapshot.
- **Cancel order:** customer may cancel only `Placed` or `Confirmed`; online payments get a full *simulated* refund record.

### UC1 business layer

- `PricingService` implements BR1–BR11 and the exact BR10 calculation sequence.
- `OrderService` validates hub/menu membership, item availability, line/quantity limits, 50,000 VND minimum, 8 km coverage, hub load protection and order persistence.
- `PaymentStrategyFactory` selects the strategies permitted to each customer type; each payment strategy is a mock (no live API). Development checkout can force a declined online authorization; the failed attempt saves no order/payment, keeps the basket, and allows a retry after the switch is unticked.
- `OrderWorkflowService` enforces the allowed lifecycle transitions and actor permissions in the service layer.
- `RevenueReportService` generates the UC1 owner's R1 report (FR18), excluding Cancelled and Failed orders.
- Registration supports the local phone / tourist passport profiles and a local-only simulated verification code.
- A small operations queue is included only to exercise the UC1 order hand-off states. It is not the teammate's full kitchen/delivery use case.

## 2. Figma visual direction

The customer pages follow the Figma board's structure and visual style: navy left sidebar, orange primary actions, pale grey-blue canvas, white rounded cards, green quiet-kitchen/status labels, compact top bar, hub cards, category chips, menu tiles, checkout columns, payment list and horizontal order progress.

Figma reference from the report:

https://www.figma.com/design/Ed0YkECRk5N2oILDq3ZYKe/Team-F5?node-id=3-2&t=ADr9UFkCcWfoYqwU-1

The menu artwork in this starter uses emoji placeholders rather than the original Figma food images. Replace these with image assets exported for your project if your team has them. The Figma screenshot was used as the visual reference; layer-level design tokens/code could not be retrieved in this session, so treat spacing and colours as close visual matching, not a certified pixel-perfect export.

## 3. Software prerequisites

This compatibility build targets **.NET 8** and Entity Framework Core **8.0.34**, so it can be opened with **Visual Studio 2022 17.8 or later** (ASP.NET and web development workload). The project was initially generated for .NET 10; the target framework and EF packages have been downgraded together to match Visual Studio 2022. If your Visual Studio is older than 17.8, update Visual Studio using Visual Studio Installer. For a new long-lived/production project, upgrade to Visual Studio 2026 and retarget to a currently supported .NET release; this .NET 8 target is provided for compatibility with your current coursework environment.

You also need SQL Server Express running as the named instance `SQLEXPRESS` (your server name is `localhost\SQLEXPRESS`).

## 4. Open in Visual Studio

1. Extract the ZIP into your project folder.
2. Start Visual Studio.
3. Choose **File → Open → Project/Solution**.
4. Open `SaigonBite.sln`.
5. In Solution Explorer, right-click the solution and choose **Restore NuGet Packages**.
6. If Visual Studio offers to install a missing .NET SDK, install the .NET 8 SDK and restart Visual Studio.
7. Wait for NuGet restore to finish. Run the SQL script and check the connection string before starting the application.

### Fix for CS0579 duplicate assembly attributes (important)

The test project is stored in the `SaigonBite.UC1.Tests` subfolder beneath the web project. The web project's SDK uses recursive source-file inclusion by default, so without an exclusion it can compile the test project's generated `obj/**/AssemblyInfo.cs` files a second time. `SaigonBite.Web.csproj` now explicitly excludes `SaigonBite.UC1.Tests/**/*.cs` from the web project's Compile items. Keep this exclusion if you reorganize the solution.

If you previously built an older ZIP, close Visual Studio and delete these generated folders from the extracted project before reopening it: `bin`, `obj`, `SaigonBite.UC1.Tests/bin`, `SaigonBite.UC1.Tests/obj`, and `.vs` inside the extracted `SaigonBite_UC1_Starter` folder. Do not delete your `.cs`, `.csproj`, `.sln`, or `sql` files. Reopen the solution, restore NuGet packages, then choose **Build → Rebuild Solution**.

## 5. Create the database

1. Open SQL Server Management Studio (SSMS) or Visual Studio's SQL Server Object Explorer.
2. Connect to `.\SQLEXPRESS` or `localhost\SQLEXPRESS` in SSMS / SQL Server Object Explorer. Use Windows Authentication unless your SQL Server instance is configured for SQL Authentication.
3. Open and execute `sql/01_Create_SaigonBite.sql`.
4. Confirm that the `SaigonBiteDb` database and its tables are visible.
5. If your team already has a shared database/schema, compare this script with the team's approved ERD before running it. Do not overwrite your teammate's UC2 tables or existing data.

**Important:** Use the same SQL Server instance in SSMS and in the application. This project is configured for `Server=.\SQLEXPRESS`. The equivalent explicit server name is `localhost\SQLEXPRESS`.

The `Orders`, `OrderLines`, `Payments` and `OrderStatusHistories` tables are shared integration points. Coordinate their final schema with the UC2 owner before merging.

## 6. EF Core Database-First mapping

The starter includes `Data/SaigonBiteContext.cs` and one POCO file per SQL table under `Data/Entities`. They map the supplied SQL Server schema; the SQL script remains the source of truth. No EF migrations or Code-First database creation are used.

You can build the solution after the database script has been run. If your team later changes the SQL schema, refresh the mapping from the database:

1. In Visual Studio, open **Tools → NuGet Package Manager → Package Manager Console**.
2. Set **Default project** to `SaigonBite.Web`.
3. Run:

```powershell
Scaffold-DbContext "Server=.\SQLEXPRESS;Database=SaigonBiteDb;Trusted_Connection=True;TrustServerCertificate=True" Microsoft.EntityFrameworkCore.SqlServer -OutputDir Data/Entities -ContextDir Data -Context SaigonBiteContext -Namespace SaigonBite.Web.Data.Entities -ContextNamespace SaigonBite.Web.Data -NoOnConfiguring -DataAnnotations -Force
```

4. Check that `Data/SaigonBiteContext.cs` and the entity classes match the SQL schema, then build and test the solution.
5. Re-scaffolding replaces the matching context/entity files. Review the diff before committing it; do not keep duplicate class definitions in additional files.

The same command is documented in `Data/README.md`.

## 7. Check the connection string and run

1. Open `appsettings.json`.
2. Check the `SaigonBite` connection string. It points to your SQL Server Express instance:

```json
"SaigonBite": "Server=.\\SQLEXPRESS;Database=SaigonBiteDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

3. In Visual Studio, set `SaigonBite.Web` as the startup project.
4. Build the solution (**Build → Build Solution**).
5. Run with **F5** or **Ctrl+F5**.
6. The Visual Studio launch profile uses the `Development` environment. On first Development run, the demo seeder adds sample hub/menu data when the hub table is empty, plus demo user records if they do not already exist. The seeder is not run in Production.

### Demo accounts

All demo passwords are `SaigonBite123!`.

| Role | Login |
|---|---|
| Local Customer | `local@saigonbite.test` or `0912345678` |
| Foreign Tourist | `tourist@saigonbite.test` |
| Kitchen Staff | `kitchen@saigonbite.test` |
| Shipper | `shipper@saigonbite.test` |
| System Admin | `admin@saigonbite.test` |

The customer registration screen displays the simulated OTP/email code on the page. It does not send a real SMS or email. All payment strategies also return mock results. Do not use the sample users or mock payments in production.

## 8. Demonstrate individual basket editing and payment retry

### Edit one basket line

1. Run the web project with the `Development` launch profile and sign in as `local@saigonbite.test` or `tourist@saigonbite.test`.
2. Browse one hub and add two or more dishes.
3. On the Browse page, scroll to **Your current basket**.
4. Change the number next to one item and select **Update**. Valid quantities are 1–20; the displayed line total and basket subtotal refresh.
5. Select **Remove** next to one item to remove only that dish. Use **Clear basket** only to remove everything.
6. Continue to checkout when the basket is correct.

### Demonstrate an online payment decline and retry

1. Keep the Development launch profile selected. The payment failure demonstration is deliberately hidden and ignored outside Development.
2. Add enough food to meet the VND 50,000 minimum and open Checkout.
3. Select an online method available to the account (MoMo/VNPay for a Local Customer; Apple Pay/PayPal for a Foreign Tourist).
4. Tick **Demonstrate an online payment failure** and select **Place order**.
5. The mock gateway returns `DECLINED`. The page displays the failure message. The order and payment counts remain unchanged, and the basket/delivery details stay available.
6. Untick the failure simulation and select **Retry payment**. The mock authorization succeeds and the order is saved as `Placed`.
7. COD is not force-declined by this demo toggle; the checkbox is intended to demonstrate an online authorization failure.

### Run the automated order workflow tests

1. In Visual Studio, open **Test → Test Explorer**.
2. Build the solution so NuGet can restore the SQLite test provider.
3. Run all tests in `SaigonBite.UC1.Tests` (or run `dotnet test SaigonBite.sln` in the Developer PowerShell).
4. The tests create a disposable SQLite in-memory database, seed test actors/hub/menu items, run real service methods and dispose the database. They do not modify `SaigonBiteDb` on `.\SQLEXPRESS`.
5. Review failures before recording a Pass result in the team workbook. This source package includes the tests but does not claim they have passed on your computer.

## 9. Main code locations

| File / folder | Responsibility |
|---|---|
| `Controllers/BrowseController.cs` | Hub/menu discovery, session basket, individual quantity updates and item removal |
| `Controllers/OrdersController.cs` | Checkout, order placement, order history, tracking, edit and customer cancellation |
| `Controllers/OperationsController.cs` | Limited kitchen/shipper/admin hand-off actions for lifecycle testing |
| `Controllers/RevenueController.cs` | R1 report endpoint |
| `Services/PricingService.cs` | BR1–BR11 calculation rules |
| `Services/OrderService.cs` | UC1 validation, snapshots and transactional create/edit |
| `Services/PaymentStrategies.cs` | Strategy pattern, actor/payment eligibility and deterministic Development decline simulation |
| `Services/OrderWorkflowService.cs` | BR14–BR16 lifecycle/cash/refund checks |
| `Services/RevenueReportService.cs` | FR18 R1 aggregates |
| `Views/Browse/Index.cshtml` | Figma-inspired hub discovery, menu and editable basket panel |
| `Views/Orders/Checkout.cshtml` | Checkout and price breakdown |
| `Views/Orders/Details.cshtml` | Customer tracking |
| `wwwroot/css/saigonbite.css` | Navy/orange/card design and responsive breakpoints |
| `sql/01_Create_SaigonBite.sql` | Database schema |
| `QA/UC1-EP-BVA-and-State-Test-Plan.md` | Planned boundary and lifecycle test cases |

## 10. Important implementation notes / assumptions

- Delivery distance is entered/simulated by the customer because the specification permits simulated distance; this is not a map/geocoding integration. Browse-card distance labels are demo placeholders, not routing calculations.
- Online payments are mock authorizations. Cancellation records a full simulated refund; no real gateway is contacted.
- Admin manually assigns a shipper after `Ready` (A-01). The assignment is saved and recorded in the order activity history.
- Failed delivery requires a reason and does not automatically refund an online payment (A-02).
- R1 category revenue uses the saved order-line category/price snapshots (gross food line totals). Revenue by payment method and the overall total use the order's final rounded total. Review this interpretation with your instructor if the intended accounting allocation differs.
- Voucher terms are snapshotted on the order as an additional safeguard so a Placed-order edit can reuse the original placement conditions and not be changed by later admin edits.
- UC2 Hub CRUD, R2 Hub Utilization, general menu administration and complete kitchen/delivery dashboards are outside this UC1 starter. UC1 reads the shared Hub, Brand, HubBrand, MenuItem and SystemSettings records that the other team member/admin module must maintain.
- I could not compile or execute this project in this environment because the .NET SDK is not installed here. The SQL-mapped context/entities are included, but you must build and run it on your Visual Studio machine after creating the database. Report and fix any compile/runtime errors before merging to `main`.

## 11. QA steps

1. Build the solution after creating the SQL database (and after any optional re-scaffold).
2. Open **Test → Test Explorer**.
3. Run the `SaigonBite.UC1.Tests` project to exercise pricing boundaries, payment eligibility/failure, order placement retry, and role-checked order lifecycle transitions. The database-backed tests use an isolated SQLite in-memory database and do not connect to your SQL Server Express database.
4. Manually execute the cases in `QA/UC1-EP-BVA-and-State-Test-Plan.md`, including the customer basket update/remove screens and the Development-only payment-failure demonstration.
5. Record real Actual Result, Pass/Fail, Tester ID, Date and evidence in the supplied Team Workbook. The test plan contains expectations, not completed results.
6. Capture screenshots of successful and rejected cases, and update the RTM with real code components and test IDs.

---

# GitHub workflow — feature branches and meaningful history

Your project rubric asks for **more than 10 meaningful commits per student**. The workbook currently has no actual commit IDs/links recorded, so start logging real commits after you implement and test each feature. Do not backdate commits, make empty commits, change authorship, or claim work that another teammate did.

## A. One-time setup in Visual Studio

1. Clone the team's GitHub repository: Visual Studio **Git → Clone Repository**, paste the real repository URL, and choose a local folder.
2. If the team repository already contains a solution, copy/merge the UC1 project files into the agreed project location inside that clone. Keep the existing `.git` folder; do not initialize a second repository inside it. If the GitHub repository is empty, extract this starter into the cloned folder.
3. Open the team's `.sln` (or `SaigonBite.sln` if this starter is the team's only solution).
4. Select **Git → Manage Branches**. Check out `main`.
5. Use **Fetch** and **Pull** to get the latest team changes.
6. Confirm the correct GitHub account is signed in: **File → Account Settings**.
7. Before starting a feature, make sure the working tree is clean in the **Git Changes** window.

## B. Repeat this cycle for every feature

1. **Create a branch:** Git → New Branch. Enter the feature branch name from the table below. Set the base to `main` and tick **Checkout branch**.
2. **Implement one feature:** edit the relevant files and include its test or manual QA evidence.
3. **Review the changes:** open **Git Changes**. Inspect every file. Use **Open in Diff** to make sure unrelated teammate work is not included.
4. **Commit meaningful work:** stage only the feature files, enter the suggested commit summary (or a more accurate one), and click **Commit Staged**. Use more than one commit when there are genuinely separate, reviewable milestones.
5. **Check locally:** Build, run relevant tests, and inspect the page. In a terminal, run `git status` and `git diff --check`.
6. **Push the branch:** click **Push** or **Publish Branch** in Visual Studio. This creates the remote feature branch on GitHub.
7. **Open a Pull Request:** on GitHub, choose **Compare & pull request**. Use `main` as the base. In the PR description list the FR/BR IDs, implementation summary, test evidence and screenshots. Request a real teammate review.
8. **Merge:** after review and passing checks, merge the PR. Do not merge a failing or unreviewed branch just to increase the count.
9. **Sync:** return to Visual Studio, check out `main`, Pull, and delete the merged local feature branch. Delete the remote branch through GitHub if your team policy allows it.
10. Start the next branch from the updated `main`.

## C. Branch roadmap — use honestly

Important: this ZIP already contains the UC1 implementation. Do not import the completed code and then create branches that pretend each existing feature was developed later. That would create misleading history. If you have not started coding and are using this as a roadmap while implementing from scratch, use the sequence below. If you import the completed starter, commit it as the real initial baseline, then create new branches only for genuine fixes, tests, and improvements you actually make. The commit subject is a suggestion, not a commit to manufacture.

| Order | Branch name | Meaningful commit subject |
|---:|---|---|
| 1 | `feature/uc1-database-schema` | `feat(db): add UC1 orders payment and history schema` |
| 2 | `feature/uc1-ef-database-first` | `feat(data): scaffold SaigonBite database entities` |
| 3 | `feature/uc1-customer-auth` | `feat(auth): add local and tourist customer verification` |
| 4 | `feature/uc1-hub-menu-browse` | `feat(browse): show available menus for a selected hub` |
| 5 | `feature/uc1-session-basket` | `feat(basket): enforce one hub and quantity limits` |
| 6 | `feature/uc1-pricing-br1-br8` | `feat(pricing): implement subtotal fees load and surcharge rules` |
| 7 | `feature/uc1-voucher-br9` | `feat(voucher): apply validity minimum and discount caps` |
| 8 | `feature/uc1-payment-strategy` | `feat(payment): add actor-specific payment strategies` |
| 9 | `feature/uc1-checkout-preview` | `feat(checkout): add delivery form and live price preview` |
| 10 | `feature/uc1-place-order` | `feat(order): persist placed order and pricing snapshots` |
| 11 | `feature/uc1-customer-tracking` | `feat(tracking): show customer orders and status history` |
| 12 | `feature/uc1-edit-cancel` | `feat(order): support placed edits and valid cancellations` |
| 13 | `feature/uc1-order-state-machine` | `feat(workflow): enforce role-based order transitions` |
| 14 | `feature/uc1-r1-revenue` | `feat(report): add R1 revenue by category and payment method` |
| 15 | `feature/uc1-qa-boundaries` | `test(uc1): cover pricing boundaries and state transitions` |
| 16 | `feature/uc1-responsive-figma-ui` | `style(uc1): align customer views with Figma breakpoints` |
| 17 | `docs/uc1-runbook-rtm` | `docs(uc1): document setup tests and requirement traceability` |
| 18 | `feature/uc1-basket-edit-remove` | `feat(basket): update line quantities and remove individual items` |
| 19 | `feature/uc1-payment-failure-retry` | `feat(payment): demonstrate declined mock payments and retry` |
| 20 | `test/uc1-order-workflow-integration` | `test(workflow): cover order transitions and payment retry` |

If a branch needs multiple real milestones, examples are:

- `feat(pricing): add delivery fee distance bands`
- `feat(pricing): apply free-delivery and rush-hour rules`
- `test(pricing): cover half-up rounding boundary`

These are examples, not commits to manufacture. A branch does not need exactly one commit; make commits when a coherent part of the feature is complete.

## D. Git command equivalent (optional)

Use these if you prefer the Visual Studio terminal. Replace the branch and file paths with the feature you are actually working on.

```bash
git switch main
git pull --ff-only origin main

git switch -c feature/uc1-pricing-br1-br8

# Make the code change, run the relevant tests, then inspect the diff:
git status
git diff --check
dotnet test
dotnet build

# Stage only files belonging to this feature:
git add Services/PricingService.cs SaigonBite.UC1.Tests/PricingServiceTests.cs
git commit -m "feat(pricing): implement BR1-BR8 pricing rules"
git push -u origin feature/uc1-pricing-br1-br8
```

After the Pull Request is merged:

```bash
git switch main
git pull --ff-only origin main
git branch -d feature/uc1-pricing-br1-br8
```

## E. How to prove the history is genuine

- Each student commits using their own GitHub account and pushes their own work.
- Keep PRs small enough that a teammate can review them. A useful PR contains a requirement reference, a short implementation explanation, test evidence and a screenshot when the UI changes.
- Do not make empty commits, reuse a teammate's identity, backdate timestamps or split one unchanged file into meaningless commits.
- In the Team Workbook's **Contribution & Commits** sheet, paste the actual GitHub commit URL/PR URL and describe the feature actually delivered.
- In the final demo, show the GitHub **Commits** graph or run:

```bash
git log --oneline --decorate --graph --all
```

The target in the specification is more than 10 meaningful commits per student; quality, reviewability and traceability matter more than simply creating many branches.


### Visual Studio compile fixes (30 Nov 2026)

- `AccountController.cs` imports `SaigonBite.Web.Services` so the `VietnamTime` helper resolves.
- `CheckoutVm.AvailablePaymentMethods` uses `IReadOnlyList<string>`, matching `PaymentStrategyFactory.GetAvailableMethods` and removing implicit `IReadOnlyList<string>` to `List<string>` conversion errors.
- Keep the SQL Server Express connection string in `appsettings.json` (`Server=.\\SQLEXPRESS`).

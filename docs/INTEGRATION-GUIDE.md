# Integration Guide — UC2 + SVG Navigation Fix

This guide is written for the teammate integrating UC2 into the existing UC1 SaigonBite repository and pushing the result to GitHub.

## 1. What to integrate

The package provides UC2 — **Manage Hubs & Capacity** — and the required **R2 Hub Utilization** report. The implementation reuses the existing UC1 SQL Server Database-First schema and the same MVC shell and Bootstrap styling. It does not replace UC1 order placement, pricing, authentication, order workflow or R1 reporting code.

The script also replaces the shared sidebar's Unicode icon characters with inline SVGs. The earlier icons were stored as text glyphs (for example house, plus, gear and chart symbols); when decoded using a different Windows code page, they appeared as strings such as `â...` or `ï...`. SVG paths are ordinary ASCII markup and do not depend on the installed font or file code page.

## 2. Before applying

1. Make sure UC1 is already in the repository's `main` branch, or that you are working from the latest accepted UC1 commit.
2. Clone the repository:

   ```powershell
   git clone https://github.com/stannisislearningnow-ux/SaigonBite.git
   cd SaigonBite
   ```

   If you already have the clone, open PowerShell in its root folder.
3. Fetch the remote branches and switch to the UC2 integration branch:

   ```powershell
   git fetch origin
   git switch --track origin/feature/uc2-manage-hubs-capacity
   ```

   If that local branch exists already:

   ```powershell
   git switch feature/uc2-manage-hubs-capacity
   git pull
   ```

4. Confirm the working tree is clean:

   ```powershell
   git status
   ```

   The script intentionally refuses to run if there are uncommitted or untracked changes. Commit or stash unrelated work first.
5. Extract the ZIP outside the repository, for example:

   `C:\Users\Hello\Downloads\SaigonBite_UC2_Integration`

## 3. Apply UC2 and the SVG fix

**Use PowerShell, not Command Prompt (CMD).** In Visual Studio, you can open View → Terminal and select PowerShell, or open Windows PowerShell separately.

Run:

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force

& "C:\Users\Hello\Downloads\SaigonBite_UC2_Integration\scripts\Apply-UC2-And-SVG-Fix.ps1" `
  -PackagePath "C:\Users\Hello\Downloads\SaigonBite_UC2_Integration" `
  -RepositoryPath "C:\Users\Hello\Downloads\SaigonBite"
```

Change the two paths if the package and repository are extracted somewhere else.

The script:

- verifies the repository and solution paths;
- verifies the branch name and clean Git working tree;
- checks that the target files do not already exist, to avoid overwriting another implementation;
- backs up `Program.cs`, `SaigonBite.Web.csproj` and `Views/Shared/_Layout.cshtml` to a timestamped folder under `%TEMP%`;
- copies the new UC2 Models, Services, ViewModels, Controllers, Views, CSS, QA plan, docs and tests;
- registers `HubService` and `HubUtilizationReportService` in dependency injection;
- loads `saigonbite-uc2.css` after the existing UC1 stylesheet;
- replaces the Workspace and Help & Account navigation blocks with SVG-based icons, preserving the role checks and adding the two UC2 Admin links;
- adds the Web SDK exclusion for the nested `SaigonBite.UC1.Tests/**` folder to avoid recursive scanning of its `bin`/`obj` outputs (the existing `Compile Remove` remains in place).

It does not edit SQL scripts or UC1 order/pricing code. If the script stops before completion, it reports the reason. If an error occurs during integration, it restores the three backed-up shared files and removes files it copied during that run.

## 4. Restore, test and build

From the repository root, execute:

```powershell
dotnet restore .\SaigonBite.sln
dotnet test .\SaigonBite.sln --logger "console;verbosity=normal"
dotnet build .\SaigonBite.sln
```

Expected result:

- all UC1 and UC2 tests pass;
- build succeeds with 0 errors.

Do not accept the Visual Studio Output window's `dotnet.exe exited with code 0` line as the only evidence for test success. Check the actual test summary for `Failed: 0` and the total number of tests.

## 5. Run the website and test UC2

1. Open `SaigonBite.sln` in Visual Studio 2022.
2. Right-click `SaigonBite.Web` → **Set as Startup Project**.
3. Ensure the existing UC1 SQL Server Express database is available. If the database has not been created yet, run the original `sql/01_Create_SaigonBite.sql` once. Do not recreate an existing database to add UC2.
4. Press F5.
5. Sign in with the Development-only System Admin account already seeded by UC1:
   - Email: `admin@saigonbite.test`
   - Password: `SaigonBite123!`
6. Select **Hub management** from the left sidebar. Test create, view, edit, capacity validation, brand assignment and deactivation.
7. Select **Hub utilization**. Set a date range and verify the R2 measures.
8. Check the navigation icons on the guest page, customer page and System Admin page. Icons should render as SVGs; no `â...` or `ï...` symbols should remain in the sidebar.

The demo account is for the Development environment only. Do not deploy it as a production credential.

## 6. UC2 verification checklist

| Test | Expected result |
|---|---|
| Open Hubs as a non-admin | Authorization denied / no Admin link visible |
| Create hub with valid details and positive integer capacity | Hub saved active |
| Capacity is blank, 0, negative or non-integer | Validation blocks save |
| Update hub capacity | Load recalculates from current Confirmed + Preparing count |
| Current load below 90% | Status is accepting orders |
| Current load exactly 90% or above | Status is capacity blocked |
| Edit assigned brands | Only active brands may be newly selected; HubBrands links are updated |
| Deactivate a hub | `IsActive=false`; order and HubBrand references remain |
| New customer browsing after deactivation | Inactive hub is excluded by existing UC1 browsing |
| R2 report date range | Includes orders with a Confirmed history event within Vietnam-local date range |
| R2 preparation metric | Uses Confirmed-to-first-subsequent-Ready duration |
| R2 live load | Counts current Confirmed and Preparing orders, independent of report dates |
| R2 Quiet Kitchen count | Counts orders in the selected date range with a positive saved QuietKitchenDiscount |
| Sidebar at guest/customer/admin roles | SVG icons appear without corrupted symbol text |

## 7. Commit and push

Review the exact diff first:

```powershell
git status
git diff --check
git diff -- Program.cs SaigonBite.Web.csproj Views/Shared/_Layout.cshtml
```

Then commit the implementation and push the feature branch:

```powershell
git add .
git commit -m "Implement UC2 hub management and utilization report"
git push -u origin feature/uc2-manage-hubs-capacity
```

Create a Pull Request with:

- **Base:** `main`
- **Compare:** `feature/uc2-manage-hubs-capacity`

Ask the UC1 owner to review the shared `Program.cs`, `_Layout.cshtml` and project-file changes before merging. The UC2-specific code is isolated in its own files.

For the course's meaningful-commit requirement, make commits as real units of work during development/review (for example hub service, CRUD controller/views, R2 service/view, tests, and documentation). Do not split one already-finished change into artificial commits solely to inflate the count.

## 8. Troubleshooting

### Script says the current branch is wrong

Run `git branch --show-current`. Switch to `feature/uc2-manage-hubs-capacity` and retry.

### Script says the working tree is not clean

Run `git status`. Commit or stash changes before retrying. Do not discard a teammate's work.

### Script reports file collisions

The same UC2 files may already have been copied. Stop and compare those files; do not overwrite them blindly. The script is designed for a first-time integration.

### Build shows duplicate types or recursive paths under the test project

Check that `SaigonBite.Web.csproj` contains both the original:

```xml
<Compile Remove="SaigonBite.UC1.Tests/**/*.cs" />
```

and the package-added:

```xml
<DefaultItemExcludesInProjectFolder>$(DefaultItemExcludesInProjectFolder);SaigonBite.UC1.Tests/**</DefaultItemExcludesInProjectFolder>
```

Then close Visual Studio, delete only generated `bin` and `obj` folders, reopen the solution and run restore/test/build again.

### Icons still look corrupted

Hard-refresh the browser with `Ctrl + F5`. Confirm `_Layout.cshtml` uses `class="nav-icon"` spans containing inline `<svg>` elements, and `saigonbite-uc2.css` is loaded after `saigonbite.css`.

### Database connection fails

Use the existing UC1 SQL Server connection string and ensure `SQLEXPRESS` is running. UC2 does not need another database or new SQL script.

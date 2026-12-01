# UC1 GitHub import and commit workflow

Repository: `stannisislearningnow-ux/SaigonBite`  
Feature branch: `feature/uc1-place-manage-orders`

The GitHub repository was empty before its project overview README was initialized. The actual UC1 application files are supplied in the separate `SaigonBite_UC1_Starter_VS2022_NET8_SIGNIN_REQUIRED.zip` archive. Use this workflow to import those real files and create separate commits grouped by the actual implementation areas. These commits are created when you run the script; they are not backdated or represented as work that happened earlier.

## 1. Clone the feature branch

Open PowerShell in a folder where you want the repository:

```powershell
git clone --branch feature/uc1-place-manage-orders https://github.com/stannisislearningnow-ux/SaigonBite.git
cd SaigonBite
```

Sign in to GitHub when Git Credential Manager prompts you. Confirm your Git author identity is configured with your own name and email:

```powershell
git config user.name
git config user.email
```

Set them if they are empty, using your own GitHub-associated details:

```powershell
git config user.name "YOUR NAME"
git config user.email "YOUR GITHUB EMAIL"
```

## 2. Extract the UC1 ZIP

Extract `SaigonBite_UC1_Starter_VS2022_NET8_SIGNIN_REQUIRED.zip`. The source folder should contain `SaigonBite.Web.csproj` and `SaigonBite.sln`. Keep the extracted source folder outside the cloned repository until the import script runs.

## 3. Run the import script

Download `scripts/Import-UC1-And-Create-Commits.ps1` from the repository or use the supplied copy. From the **root of the cloned repository**, run:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\Import-UC1-And-Create-Commits.ps1 -SourcePath "C:\path\to\SaigonBite_UC1_Starter"
```

Replace the path with the actual extracted folder. The script switches to the feature branch, copies the actual project source (preserving the repository overview README), and creates separate commits only for groups that contain changes.

## 4. The commit groups

The script uses these real file groups and messages:

1. `build: add Visual Studio solution and .NET 8 project setup`
2. `feat(data): add SQL Server schema and Database-First entity mappings`
3. `feat(pricing): implement BR1-BR11 pricing calculation rules`
4. `feat(payment): add actor-specific mock payment strategies`
5. `feat(orders): add order creation, validation, snapshots and payment retry`
6. `feat(workflow): enforce order lifecycle, actor permissions and COD guards`
7. `feat(auth): add local and tourist customer sign-in and registration`
8. `feat(browse): add customer-only hub discovery and editable basket`
9. `feat(orders-ui): add checkout, order history, editing and tracking views`
10. `feat(operations): add kitchen and shipper lifecycle hand-off screens`
11. `feat(report): add R1 revenue report by category and payment method`
12. `style(ui): apply responsive SaigonBite Figma-inspired application shell`
13. `docs(uc1): add implementation guide and EP-BVA test plan`

These are logical import commits, not claims that the work was developed in thirteen separate historical sessions. If you want more commits, make further commits only for additional changes you actually implement and review, such as a specific validation fix or a test correction.

## 5. Review before pushing

```powershell
git status
git log --oneline --decorate -15
dotnet build .\SaigonBite.sln
dotnet test .\SaigonBite.sln
```

Do not report build or test success unless the commands complete successfully. Review any failed tests or compiler errors before pushing.

## 6. Push and open a Pull Request

```powershell
git push -u origin feature/uc1-place-manage-orders
```

Open GitHub and create a Pull Request with:

- **Base:** `main`
- **Compare:** `feature/uc1-place-manage-orders`
- **Title:** `feat: implement UC1 place and manage orders`

Describe the features, include the actual build/test outcome and link the report requirements. Ask your teammate to review before merging.

## Important

Do not amend, backdate, or manufacture commits to make the history look older. The commit history should show the real import and any subsequent work you personally do. Keep your own Git identity on the commits, and record genuine PR review/merge activity in the team workbook.

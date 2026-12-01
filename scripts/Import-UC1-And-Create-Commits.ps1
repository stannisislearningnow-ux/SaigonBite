[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$SourcePath
)

$ErrorActionPreference = 'Stop'
$FeatureBranch = 'feature/uc1-place-manage-orders'

function Invoke-Git {
    param([Parameter(Mandatory = $true)][string[]]$GitArgs)
    & git @GitArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Git command failed: git $($GitArgs -join ' ')"
    }
}

$repoRoot = (Get-Location).Path
$source = (Resolve-Path -LiteralPath $SourcePath).Path

if (-not (Test-Path -LiteralPath (Join-Path $repoRoot '.git'))) {
    throw 'Run this script from the root of your cloned SaigonBite Git repository.'
}
if (-not (Test-Path -LiteralPath (Join-Path $source 'SaigonBite.Web.csproj'))) {
    throw 'SourcePath must point to the extracted SaigonBite_UC1_Starter folder containing SaigonBite.Web.csproj.'
}
if (-not (Test-Path -LiteralPath (Join-Path $source 'SaigonBite.sln'))) {
    throw 'SaigonBite.sln was not found in SourcePath.'
}

$branch = (& git branch --show-current).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Could not read the current Git branch.' }
if ($branch -ne $FeatureBranch) {
    if ((& git status --porcelain).Length -gt 0) {
        throw 'Your repository has uncommitted changes. Commit or stash them before switching branches.'
    }
    Invoke-Git -GitArgs @('fetch', 'origin')
    $remoteBranch = (& git branch -r --list "origin/$FeatureBranch").Trim()
    if ($remoteBranch) {
        Invoke-Git -GitArgs @('switch', '--track', "origin/$FeatureBranch")
    } else {
        Invoke-Git -GitArgs @('switch', '-c', $FeatureBranch)
    }
}

if ((& git status --porcelain).Length -gt 0) {
    throw 'The feature branch is not clean. Commit or stash the existing changes before importing the UC1 files.'
}

# Preserve the repository overview README; keep the starter guide separately.
New-Item -ItemType Directory -Force -Path (Join-Path $repoRoot 'docs') | Out-Null
Get-ChildItem -LiteralPath $source -Force | Where-Object { $_.Name -ne 'README.md' } | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination $repoRoot -Recurse -Force
}
Copy-Item -LiteralPath (Join-Path $source 'README.md') -Destination (Join-Path $repoRoot 'docs/UC1-IMPLEMENTATION.md') -Force

$groups = @(
    @{
        Message = 'build: add Visual Studio solution and .NET 8 project setup'
        Paths = @('.gitignore', 'SaigonBite.sln', 'SaigonBite.Web.csproj', 'SaigonBite.UC1.Tests/SaigonBite.UC1.Tests.csproj', 'Program.cs', 'appsettings.json', 'Properties/launchSettings.json')
    },
    @{
        Message = 'feat(data): add SQL Server schema and Database-First entity mappings'
        Paths = @('sql', 'Data')
    },
    @{
        Message = 'feat(pricing): implement BR1-BR11 pricing calculation rules'
        Paths = @('Models/PricingModels.cs', 'Services/PricingService.cs', 'SaigonBite.UC1.Tests/PricingServiceTests.cs')
    },
    @{
        Message = 'feat(payment): add actor-specific mock payment strategies'
        Paths = @('Services/PaymentStrategies.cs', 'SaigonBite.UC1.Tests/PaymentStrategyTests.cs')
    },
    @{
        Message = 'feat(orders): add order creation, validation, snapshots and payment retry'
        Paths = @('Services/DomainException.cs', 'Services/OrderService.cs', 'SaigonBite.UC1.Tests/SqliteTestDatabase.cs', 'SaigonBite.UC1.Tests/OrderServicePaymentRetryTests.cs')
    },
    @{
        Message = 'feat(workflow): enforce order lifecycle, actor permissions and COD guards'
        Paths = @('Services/OrderWorkflowService.cs', 'SaigonBite.UC1.Tests/OrderWorkflowServiceTests.cs')
    },
    @{
        Message = 'feat(auth): add local and tourist customer sign-in and registration'
        Paths = @('Controllers/AccountController.cs', 'Services/VietnamTime.cs', 'Services/DemoDataSeeder.cs', 'Views/Account')
    },
    @{
        Message = 'feat(browse): add customer-only hub discovery and editable basket'
        Paths = @('Controllers/BrowseController.cs', 'ViewModels/OrderingViewModels.cs', 'Views/Browse', 'SaigonBite.UC1.Tests/BrowseAuthorizationTests.cs')
    },
    @{
        Message = 'feat(orders-ui): add checkout, order history, editing and tracking views'
        Paths = @('Controllers/OrdersController.cs', 'Views/Orders')
    },
    @{
        Message = 'feat(operations): add kitchen and shipper lifecycle hand-off screens'
        Paths = @('Controllers/OperationsController.cs', 'Views/Operations')
    },
    @{
        Message = 'feat(report): add R1 revenue report by category and payment method'
        Paths = @('Controllers/RevenueController.cs', 'Services/RevenueReportService.cs', 'Views/Revenue')
    },
    @{
        Message = 'style(ui): apply responsive SaigonBite Figma-inspired application shell'
        Paths = @('Controllers/HomeController.cs', 'Views/Shared', 'Views/Home', 'Views/_ViewImports.cshtml', 'Views/_ViewStart.cshtml', 'wwwroot')
    },
    @{
        Message = 'docs(uc1): add implementation guide and EP-BVA test plan'
        Paths = @('QA', 'docs/UC1-IMPLEMENTATION.md')
    }
)

Write-Host "Importing UC1 source into $repoRoot" -ForegroundColor Cyan
foreach ($group in $groups) {
    Invoke-Git -GitArgs (@('add', '--') + $group.Paths)
    $staged = (& git diff --cached --name-only)
    if ($LASTEXITCODE -ne 0) { throw 'Could not inspect staged files.' }
    if (-not $staged) {
        Write-Host "Skipping empty group: $($group.Message)" -ForegroundColor Yellow
        continue
    }
    Invoke-Git -GitArgs @('commit', '-m', $group.Message)
    Write-Host "Committed: $($group.Message)" -ForegroundColor Green
}

Write-Host ''
Write-Host 'UC1 import commits are ready.' -ForegroundColor Green
Write-Host 'Review the history with: git log --oneline --decorate -15'
Write-Host 'Review the files with: git status'
Write-Host "Push the feature branch with: git push -u origin $FeatureBranch"
Write-Host 'Then open a Pull Request from the feature branch to main.'

param(
    [Parameter(Mandatory = $true)]
    [string]$Message
)

$ErrorActionPreference = "Stop"

Set-Location $PSScriptRoot

function Invoke-Git {
    & git @args

    if ($LASTEXITCODE -ne 0) {
        throw "Git command failed: $args"
    }
}

function Invoke-GH {
    & gh @args

    if ($LASTEXITCODE -ne 0) {
        throw "GitHub CLI command failed: $args"
    }
}

$repo = "DDominik15/SpaceWar"

$branch = Invoke-Git branch --show-current

$allowedBranches = @(
    "dev/DDominik",
    "dev/Gabor",
    "dev/Lorinc"
)

if ($branch -notin $allowedBranches) {
    throw "Switch to your personal branch first!"
}

if (Test-Path (Invoke-Git rev-parse --git-path MERGE_HEAD)) {
    throw "Unfinished merge! Resolve and commit it first."
}

if (Invoke-Git ls-files -u) {
    throw "Unresolved merge conflicts found!"
}

Write-Host "Current branch: $branch" -ForegroundColor Cyan

# 1. Check changes

$changes = Invoke-Git status --porcelain

if ($changes) {
    Write-Host "Committing changes..." -ForegroundColor Yellow

    Invoke-Git status --short
    Invoke-Git add .
    Invoke-Git commit -m $Message
}

# 2. Synchronize branches

Write-Host "Fetching updates..." -ForegroundColor Yellow

Invoke-Git fetch origin
Invoke-Git merge --ff-only "origin/$branch"
Invoke-Git merge origin/develop

# 3. Build project

Write-Host "Building SpaceWar..." -ForegroundColor Yellow

& dotnet build SpaceWar/SpaceWar.csproj --configuration Release

if ($LASTEXITCODE -ne 0) {
    throw "Build failed! Push cancelled."
}

# 4. Push changes

Write-Host "Pushing changes..." -ForegroundColor Yellow

Invoke-Git push origin $branch

# 5. Check if a Pull Request is needed

$diff = Invoke-Git diff --name-only origin/develop HEAD

if (-not $diff) {
    Write-Host "No changes to merge." -ForegroundColor Green
    return
}

# 6. Find existing Pull Request

$prs = Invoke-GH pr list --repo $repo --head $branch --base develop --state open --json "url,isCrossRepository,autoMergeRequest" |
    ConvertFrom-Json

$pr = $prs |
    Where-Object { -not $_.isCrossRepository } |
    Select-Object -First 1

if ($pr) {
    $prUrl = $pr.url
    Write-Host "Existing Pull Request: $prUrl"
}
else {
    Write-Host "Creating Pull Request..." -ForegroundColor Yellow

    $prUrl = Invoke-GH pr create --repo $repo --base develop --head $branch --title $Message --body "Automated submission from $branch"
}

# 7. Enable automatic merge

if (-not $pr -or -not $pr.autoMergeRequest) {
    Write-Host "Enabling auto-merge..." -ForegroundColor Yellow

    $headCommit = Invoke-Git rev-parse HEAD

    Invoke-GH pr merge $prUrl --repo $repo --auto --merge --match-head-commit $headCommit
}

Write-Host ""
Write-Host "SUBMISSION SUCCESSFUL!" -ForegroundColor Green
Write-Host "Pull Request: $prUrl"
Write-Host "Check GitHub for the final merge status."
$ErrorActionPreference = "Stop"

Set-Location $PSScriptRoot

function Invoke-Git {
    & git @args

    if ($LASTEXITCODE -ne 0) {
        throw "Git command failed: $args"
    }
}

$branch = Invoke-Git branch --show-current

$allowedBranches = @(
    "dev/DDominik",
    "dev/Gabor",
    "dev/Lorinc"
)

if ($branch -notin $allowedBranches) {
    throw "Switch to your personal branch first!"
}

$changes = Invoke-Git status --porcelain

if ($changes) {
    throw "Uncommitted changes found! Commit them first."
}

Write-Host "Current branch: $branch" -ForegroundColor Cyan

Write-Host "Fetching updates..." -ForegroundColor Yellow
Invoke-Git fetch origin

Write-Host "Updating personal branch..." -ForegroundColor Yellow
Invoke-Git merge --ff-only "origin/$branch"

Write-Host "Synchronizing with develop..." -ForegroundColor Yellow
Invoke-Git merge origin/develop

Write-Host ""
Write-Host "READY TO WORK!" -ForegroundColor Green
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
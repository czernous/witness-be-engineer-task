# Cleanup Script - Removes old database files

Write-Host "=== Database Cleanup ===" -ForegroundColor Cyan

# 1. Remove old TEMP database
Write-Host "`n[1/2] Removing old database from TEMP folder..." -ForegroundColor Yellow
$tempDb = "$env:TEMP\leasecache.db"
$tempDbWal = "$env:TEMP\leasecache.db-wal"
$tempDbShm = "$env:TEMP\leasecache.db-shm"

foreach ($file in @($tempDb, $tempDbWal, $tempDbShm)) {
    if (Test-Path $file) {
        Remove-Item $file -Force
        Write-Host "  ✓ Removed: $file" -ForegroundColor Green
    }
}

# 2. Remove database from solution folder (if exists)
Write-Host "`n[2/2] Removing database from solution folder..." -ForegroundColor Yellow
$solutionDb = "leasecache.db"
$solutionDbWal = "leasecache.db-wal"
$solutionDbShm = "leasecache.db-shm"

foreach ($file in @($solutionDb, $solutionDbWal, $solutionDbShm)) {
    if (Test-Path $file) {
        Remove-Item $file -Force
        Write-Host "  ✓ Removed: $file" -ForegroundColor Green
    }
}

Write-Host "`n✓ Database cleanup complete!" -ForegroundColor Green
Write-Host "The database will be recreated in the solution folder on next run." -ForegroundColor Gray

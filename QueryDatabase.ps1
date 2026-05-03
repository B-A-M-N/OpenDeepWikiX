# KoalaWiki Database Query Tool
Write-Host "KoalaWiki Database Query Tool" -ForegroundColor Green
Write-Host "=========================" -ForegroundColor Green

# Database path
$dbPath = Join-Path $PSScriptRoot "src\KoalaWiki\KoalaWiki.db"

if (-not (Test-Path $dbPath)) {
    Write-Host "Error: Database file does not exist: $dbPath" -ForegroundColor Red
    Write-Host "Searching for database file..." -ForegroundColor Yellow
    
    # Search for possible database files
    $possiblePaths = @(
        ".\KoalaWiki.db",
        ".\src\KoalaWiki\KoalaWiki.db", 
        ".\data\KoalaWiki.db",
        ".\bin\Debug\net9.0\KoalaWiki.db"
    )
    
    foreach ($path in $possiblePaths) {
        $fullPath = Join-Path $PSScriptRoot $path
        if (Test-Path $fullPath) {
            $dbPath = $fullPath
            Write-Host "Found database file: $dbPath" -ForegroundColor Green
            break
        }
    }
    
    if (-not (Test-Path $dbPath)) {
        Write-Host "Database file not found, please specify path manually" -ForegroundColor Red
        return
    }
}

Write-Host "Database path: $dbPath" -ForegroundColor Cyan
Write-Host ""

# Check if SQLite tool is available
try {
    $sqliteVersion = sqlite3 --version 2>$null
    if ($LASTEXITCODE -ne 0) {
        throw "SQLite is not installed"
    }
    Write-Host "SQLite version: $sqliteVersion" -ForegroundColor Green
} catch {
    Write-Host "Downloading SQLite tool..." -ForegroundColor Yellow
    
    # Download SQLite tool
    $sqliteUrl = "https://www.sqlite.org/2024/sqlite-tools-win32-x64-3450000.zip"
    $sqliteZip = "$env:TEMP\sqlite-tools.zip"
    $sqliteDir = "$env:TEMP\sqlite-tools"
    
    try {
        Invoke-WebRequest -Uri $sqliteUrl -OutFile $sqliteZip -UseBasicParsing
        Expand-Archive -Path $sqliteZip -DestinationPath $sqliteDir -Force
        $sqlitePath = Get-ChildItem -Path $sqliteDir -Name "sqlite3.exe" -Recurse | Select-Object -First 1
        $sqliteExe = Join-Path $sqliteDir $sqlitePath
        
        Write-Host "SQLite tool download complete: $sqliteExe" -ForegroundColor Green
    } catch {
        Write-Host "Unable to download SQLite tool, please install SQLite manually" -ForegroundColor Red
        return
    }
}

# Database query function
function Invoke-SqlQuery {
    param(
        [string]$Query,
        [string]$DatabasePath = $dbPath
    )
    
    if ($sqliteExe -and (Test-Path $sqliteExe)) {
        & $sqliteExe $DatabasePath $Query 2>$null
    } else {
        sqlite3 $DatabasePath $Query 2>$null
    }
}

# Get all tables
Write-Host "=== Database table list ===" -ForegroundColor Yellow
$tables = Invoke-SqlQuery ".tables"
if ($tables) {
    $tableList = $tables -split "\s+" | Where-Object { $_ -ne "" }
    $tableCount = 0
    foreach ($table in $tableList) {
        Write-Host "- $table" -ForegroundColor White
        $tableCount++
    }
    Write-Host "Total: $tableCount tables" -ForegroundColor Cyan
} else {
    Write-Host "No tables found or database is empty" -ForegroundColor Red
}
Write-Host ""

# Query statistics for each table
Write-Host "=== Table statistics ===" -ForegroundColor Yellow

# Define main business tables
$businessTables = @("Warehouses", "Users", "Documents", "DocumentCatalogs", "TrainingDatasets", "FineTuningTasks", "Roles", "AccessRecords", "UserInRoles", "WarehouseInRoles")

foreach ($table in $businessTables) {
    try {
        # Check if table exists
        $exists = Invoke-SqlQuery "SELECT name FROM sqlite_master WHERE type='table' AND name='$table';"
        if (-not $exists) {
            continue
        }
        
        # Get row count
        $count = Invoke-SqlQuery "SELECT COUNT(*) FROM $table;"
        Write-Host "$table`: $count rows" -ForegroundColor Green
        
        # Get column info
        $schema = Invoke-SqlQuery "PRAGMA table_info($table);"
        if ($schema) {
            $columns = $schema -split "\n" | ForEach-Object {
                $parts = $_ -split "\|"
                if ($parts.Count -ge 2) { $parts[1] }
            } | Where-Object { $_ -ne "" }
            Write-Host "  Columns: $($columns -join ', ')" -ForegroundColor Gray
        }
        
        # Display first 2 rows of data
        if ([int]$count -gt 0) {
            Write-Host "  Example data:" -ForegroundColor Gray
            $data = Invoke-SqlQuery "SELECT * FROM $table LIMIT 2;"
            $rows = $data -split "\n" | Where-Object { $_ -ne "" }
            $rowNum = 0
            foreach ($row in $rows) {
                $rowNum++
                Write-Host "    Row $rowNum`: $row" -ForegroundColor DarkGray
            }
        }
        Write-Host ""
    } catch {
        Write-Host "$table`: Query failed - $($_.Exception.Message)" -ForegroundColor Red
        Write-Host ""
    }
}

# Execute some specific queries
Write-Host "=== Business data query ===" -ForegroundColor Yellow

# Recently created 5 repositories
Write-Host "\nRecently created 5 repositories:" -ForegroundColor Cyan
try {
    $recentWarehouses = Invoke-SqlQuery @"
SELECT Name, OrganizationName, Status, CreatedAt 
FROM Warehouses 
ORDER BY CreatedAt DESC 
LIMIT 5
"@
    if ($recentWarehouses) {
        $rows = $recentWarehouses -split "\n" | Where-Object { $_ -ne "" }
        foreach ($row in $rows) {
            Write-Host "  $row" -ForegroundColor White
        }
    } else {
        Write-Host "  Repository data not found" -ForegroundColor Gray
    }
} catch {
    Write-Host "  Query failed: $($_.Exception.Message)" -ForegroundColor Red
}

# User activity statistics (Top 5)
Write-Host "\nUser activity statistics (Top 5):" -ForegroundColor Cyan
try {
    $activeUsers = Invoke-SqlQuery @"
SELECT u.Name, u.Email, COUNT(ar.Id) as AccessCount
FROM Users u
LEFT JOIN AccessRecords ar ON u.Id = ar.UserId
GROUP BY u.Id, u.Name, u.Email
ORDER BY AccessCount DESC
LIMIT 5
"@
    if ($activeUsers) {
        $rows = $activeUsers -split "\n" | Where-Object { $_ -ne "" }
        foreach ($row in $rows) {
            Write-Host "  $row" -ForegroundColor White
        }
    } else {
        Write-Host "  User data not found" -ForegroundColor Gray
    }
} catch {
    Write-Host "  Query failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Document category statistics
Write-Host "\nDocument category statistics:" -ForegroundColor Cyan
try {
    $docStats = Invoke-SqlQuery @"
SELECT dc.Name, COUNT(d.Id) as DocumentCount
FROM DocumentCatalogs dc
LEFT JOIN Documents d ON dc.Id = d.CatalogId
GROUP BY dc.Id, dc.Name
ORDER BY DocumentCount DESC
LIMIT 10
"@
    if ($docStats) {
        $rows = $docStats -split "\n" | Where-Object { $_ -ne "" }
        foreach ($row in $rows) {
            Write-Host "  $row" -ForegroundColor White
        }
    } else {
        Write-Host "  Document data not found" -ForegroundColor Gray
    }
} catch {
    Write-Host "  Query failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host "\nDatabase query complete!" -ForegroundColor Green
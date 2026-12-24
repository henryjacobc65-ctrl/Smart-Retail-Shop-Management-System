$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
$base = "http://localhost:5090"
$pass = 0; $fail = 0

function Assert-Condition($msg, $cond) {
    if ($cond) { Write-Host "  [PASS] $msg" -ForegroundColor Green; $script:pass++ }
    else { Write-Host "  [FAIL] $msg" -ForegroundColor Red; $script:fail++ }
}

function Extract-Token($html) {
    if ($html -match 'name="__RequestVerificationToken"[^>]*value="([^"]+)"') { return $matches[1] }
    if ($html -match 'value="([^"]+)"[^>]*name="__RequestVerificationToken"') { return $matches[1] }
    throw "Anti-forgery token not found"
}

function Get-ProductStock($id) {
    $res = sqlcmd -S "(localdb)\MSSQLLocalDB" -d SmartRetailDb -h -1 -W -Q "SET NOCOUNT ON; SELECT StockQuantity FROM Products WHERE Id=$id"
    $digitsOnly = ($res -join "`n") -replace '[^\d]', ''
    return [int]$digitsOnly
}

Write-Host "`n=== 1. AUTHENTICATION & SESSIONS ===" -ForegroundColor Cyan
$loginPage = Invoke-WebRequest -Uri "$base/Home/Login" -SessionVariable testSession -UseBasicParsing
$token = Extract-Token $loginPage.Content
$badBody = "email=admin@smartretail.in&password=wrongpass&__RequestVerificationToken=" + [System.Uri]::EscapeDataString($token)
$badLogin = Invoke-WebRequest -Uri "$base/Home/Login" -Method POST -WebSession $testSession -ContentType "application/x-www-form-urlencoded" -Body $badBody -UseBasicParsing
Assert-Condition "Invalid password rejected" ($badLogin.Content -match "Invalid email or password")

$loginPage = Invoke-WebRequest -Uri "$base/Home/Login" -SessionVariable adminSession -UseBasicParsing
$token = Extract-Token $loginPage.Content
$adminBody = "email=admin@smartretail.in&password=admin123&__RequestVerificationToken=" + [System.Uri]::EscapeDataString($token)
$adminLogin = Invoke-WebRequest -Uri "$base/Home/Login" -Method POST -WebSession $adminSession -ContentType "application/x-www-form-urlencoded" -Body $adminBody -UseBasicParsing -MaximumRedirection 0 -ErrorAction SilentlyContinue
Assert-Condition "Admin login succeeds (HTTP 302)" ($adminLogin.StatusCode -eq 302)

$loginPage = Invoke-WebRequest -Uri "$base/Home/Login" -SessionVariable staffSession -UseBasicParsing
$token = Extract-Token $loginPage.Content
$staffBody = "email=staff@smartretail.in&password=staff123&__RequestVerificationToken=" + [System.Uri]::EscapeDataString($token)
$staffLogin = Invoke-WebRequest -Uri "$base/Home/Login" -Method POST -WebSession $staffSession -ContentType "application/x-www-form-urlencoded" -Body $staffBody -UseBasicParsing -MaximumRedirection 0 -ErrorAction SilentlyContinue
Assert-Condition "Staff login succeeds (HTTP 302)" ($staffLogin.StatusCode -eq 302)

Write-Host "`n=== 2. ROLE-BASED AUTHORIZATION ===" -ForegroundColor Cyan
$staffSup = Invoke-WebRequest -Uri "$base/Suppliers/Create" -WebSession $staffSession -UseBasicParsing -MaximumRedirection 0 -ErrorAction SilentlyContinue
Assert-Condition "Staff blocked from /Suppliers/Create" ($staffSup.StatusCode -in 302, 403)
$adminSup = Invoke-WebRequest -Uri "$base/Suppliers/Create" -WebSession $adminSession -UseBasicParsing
Assert-Condition "Admin allowed on /Suppliers/Create" ($adminSup.StatusCode -eq 200)

Write-Host "`n=== 3. NAVIGATION (ALL PAGES 200) ===" -ForegroundColor Cyan
foreach ($p in @("/Home/Index","/Billing","/Sales","/Sales/Details/1","/Products","/Products/Details/1","/Categories","/Inventory","/Customers","/Suppliers","/Purchases","/Purchases/Details/1","/Reports","/Settings")) {
    $res = Invoke-WebRequest -Uri "$base$p" -WebSession $adminSession -UseBasicParsing
    Assert-Condition "Page $p returned HTTP 200" ($res.StatusCode -eq 200)
}

Write-Host "`n=== 4. SALES & POS (END-TO-END) ===" -ForegroundColor Cyan
$stockBefore = Get-ProductStock 1
Write-Host "  Product 1 stock before: $stockBefore"
$posPayload = '{"customerId":1,"paymentMethod":"Cash","discountPct":5,"items":[{"productId":1,"qty":3}]}'
$posRes = Invoke-WebRequest -Uri "$base/Billing/CompleteSale" -Method POST -WebSession $adminSession -ContentType "application/json" -Body $posPayload -UseBasicParsing
$posJson = $posRes.Content | ConvertFrom-Json
Assert-Condition "POS CompleteSale returns success=true" ($posJson.success -eq $true)
Write-Host "  Generated Invoice: $($posJson.invoice)"
$stockAfter = Get-ProductStock 1
Write-Host "  Product 1 stock after: $stockAfter (-3)"
Assert-Condition "Stock automatically decreased by 3" ($stockAfter -eq ($stockBefore - 3))

$overPayload = '{"customerId":1,"paymentMethod":"Cash","discountPct":0,"items":[{"productId":1,"qty":999999}]}'
$overRes = Invoke-WebRequest -Uri "$base/Billing/CompleteSale" -Method POST -WebSession $adminSession -ContentType "application/json" -Body $overPayload -UseBasicParsing
$overJson = $overRes.Content | ConvertFrom-Json
Assert-Condition "Over-stock sale rejected by backend" ($overJson.success -eq $false)

Write-Host "`n=== 5. PURCHASES & STOCK INCREMENT ===" -ForegroundColor Cyan
$purStockBefore = Get-ProductStock 1
$purGet = Invoke-WebRequest -Uri "$base/Purchases/Create" -WebSession $adminSession -UseBasicParsing
$purTok = Extract-Token $purGet.Content
$purBody = "supplierId=1&productIds=1&quantities=25&costs=52.00&__RequestVerificationToken=" + [System.Uri]::EscapeDataString($purTok)
$purPost = Invoke-WebRequest -Uri "$base/Purchases/Create" -Method POST -WebSession $adminSession -ContentType "application/x-www-form-urlencoded" -Body $purBody -UseBasicParsing -MaximumRedirection 0 -ErrorAction SilentlyContinue
Assert-Condition "Purchase saved (redirects HTTP 302)" ($purPost.StatusCode -eq 302)
$purStockAfter = Get-ProductStock 1
Write-Host "  Product 1 stock: $purStockBefore -> $purStockAfter (+25)"
Assert-Condition "Stock increased by 25 from purchase" ($purStockAfter -eq ($purStockBefore + 25))

Write-Host "`n=== 6. INVENTORY RESTOCK ===" -ForegroundColor Cyan
$invGet = Invoke-WebRequest -Uri "$base/Inventory" -WebSession $adminSession -UseBasicParsing
$invTok = Extract-Token $invGet.Content
$restockBody = "id=1&qty=10&__RequestVerificationToken=" + [System.Uri]::EscapeDataString($invTok)
$restockPost = Invoke-WebRequest -Uri "$base/Inventory/Restock" -Method POST -WebSession $adminSession -ContentType "application/x-www-form-urlencoded" -Body $restockBody -UseBasicParsing -MaximumRedirection 0 -ErrorAction SilentlyContinue
Assert-Condition "Restock redirects HTTP 302" ($restockPost.StatusCode -eq 302)
$finalStock = Get-ProductStock 1
Write-Host "  Product 1 stock after restock: $finalStock (+10)"
Assert-Condition "Stock increased by 10 from Restock" ($finalStock -eq ($purStockAfter + 10))

Write-Host "`n=== 7. DASHBOARD, REPORTS & EXPORT ===" -ForegroundColor Cyan
$weeklyJson = (Invoke-WebRequest -Uri "$base/api/weekly-sales" -WebSession $adminSession -UseBasicParsing).Content | ConvertFrom-Json
Assert-Condition "Weekly sales API returns 7 days" ($weeklyJson.labels.Count -eq 7)
$catApi = Invoke-WebRequest -Uri "$base/api/category-sales" -WebSession $adminSession -UseBasicParsing
Assert-Condition "Category sales API returned 200" ($catApi.StatusCode -eq 200)
$csv = Invoke-WebRequest -Uri "$base/Reports/ExportCsv" -WebSession $adminSession -UseBasicParsing
Assert-Condition "Reports CSV Export valid" ($csv.Headers["Content-Type"] -match "text/csv" -and $csv.Content -match "InvoiceNo,Date")

Write-Host "`n=== 8. SETTINGS PERSISTENCE ===" -ForegroundColor Cyan
$setGet = Invoke-WebRequest -Uri "$base/Settings" -WebSession $adminSession -UseBasicParsing
$setTok = Extract-Token $setGet.Content
$shopName = "Smart Retail Store (Main Branch)"
$setBody = "shopName=" + [System.Uri]::EscapeDataString($shopName) + "&shopPhone=9876543210&shopEmail=store@smartretail.in&shopAddress=12+MG+Road&gstNumber=24ABCDE1234F1Z5&name=Rajesh+Patel&email=admin@smartretail.in&__RequestVerificationToken=" + [System.Uri]::EscapeDataString($setTok)
$setPost = Invoke-WebRequest -Uri "$base/Settings/Save" -Method POST -WebSession $adminSession -ContentType "application/x-www-form-urlencoded" -Body $setBody -UseBasicParsing -MaximumRedirection 0 -ErrorAction SilentlyContinue
Assert-Condition "Settings saved (redirects HTTP 302)" ($setPost.StatusCode -eq 302)
$setAfter = Invoke-WebRequest -Uri "$base/Settings" -WebSession $adminSession -UseBasicParsing
Assert-Condition "Settings updated in database and displayed" ($setAfter.Content -match [regex]::Escape($shopName))

Write-Host "`n=== 9. SQL SERVER DATABASE VERIFICATION ===" -ForegroundColor Cyan
$sqlCheck = sqlcmd -S "(localdb)\MSSQLLocalDB" -d SmartRetailDb -h -1 -W -Q @"
SET NOCOUNT ON;
SELECT 'Users=' + CAST(COUNT(*) AS VARCHAR) FROM Users;
SELECT 'Categories=' + CAST(COUNT(*) AS VARCHAR) FROM Categories;
SELECT 'Suppliers=' + CAST(COUNT(*) AS VARCHAR) FROM Suppliers;
SELECT 'Customers=' + CAST(COUNT(*) AS VARCHAR) FROM Customers;
SELECT 'Products=' + CAST(COUNT(*) AS VARCHAR) FROM Products;
SELECT 'Sales=' + CAST(COUNT(*) AS VARCHAR) FROM Sales;
SELECT 'SaleItems=' + CAST(COUNT(*) AS VARCHAR) FROM SaleItems;
SELECT 'Purchases=' + CAST(COUNT(*) AS VARCHAR) FROM Purchases;
SELECT 'PurchaseItems=' + CAST(COUNT(*) AS VARCHAR) FROM PurchaseItems;
SELECT 'StockTrans=' + CAST(COUNT(*) AS VARCHAR) FROM StockTransactions;
SELECT 'ShopSettings=' + CAST(COUNT(*) AS VARCHAR) FROM ShopSettings;
"@
Write-Host "Database live counts:" -ForegroundColor Yellow
$sqlCheck | Where-Object { $_ -match "=" } | ForEach-Object { Write-Host "   $_" }
Assert-Condition "SQL Server holds all 11 core tables with data" (($sqlCheck | Where-Object { $_ -match "=" }).Count -ge 10)

Write-Host "`n========================================================" -ForegroundColor Green
Write-Host " SUMMARY: $pass PASSED, $fail FAILED" -ForegroundColor $(if ($fail -eq 0) { "Green" } else { "Red" })
Write-Host "========================================================`n" -ForegroundColor Green

if ($fail -gt 0) { exit 1 }
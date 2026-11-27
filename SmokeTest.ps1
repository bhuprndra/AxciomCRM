param([string]$BaseUrl = "https://localhost:7240")
$ErrorActionPreference = "Stop"
$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
function Read-Token {
    (Invoke-RestMethod "$BaseUrl/api/auth/csrf" -WebSession $session).token
}
function Send-Post($Path, $Body) {
    Invoke-RestMethod "$BaseUrl/api/$Path" -WebSession $session -Method Post -ContentType "application/json" -Headers @{"X-CSRF-TOKEN"=$script:token} -Body ($Body | ConvertTo-Json)
}
$id = [guid]::NewGuid().ToString("N")
$credentials = @{email="demo-$id@example.org"; password="Tmp!9$id"}
$token = Read-Token
$null = Send-Post "auth/register" $credentials
function Expect-Status($Expected, [scriptblock]$Action) {
    try { & $Action | Out-Null }
    catch {
        if ($_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq $Expected) { return }
        throw
    }
    throw "Expected HTTP $Expected, but request succeeded"
}
foreach ($role in @("Admin", "Manager")) {
    $token = Read-Token
    Expect-Status 401 { Send-Post "auth/login" @{email=$credentials.email; password=$credentials.password; role=$role} }
}
Expect-Status 401 { Invoke-RestMethod "$BaseUrl/api/auth/me" -WebSession $session }
$token = Read-Token
Expect-Status 400 { Send-Post "auth/login" $credentials }
$token = Read-Token
$null = Send-Post "auth/login" @{email=$credentials.email; password=$credentials.password; role="SalesExecutive"}
$me = Invoke-RestMethod "$BaseUrl/api/auth/me" -WebSession $session
if ($me.roles -notcontains "SalesExecutive") { throw "Incorrect role" }
Expect-Status 403 { Invoke-RestMethod "$BaseUrl/api/users" -WebSession $session }
Expect-Status 403 { Invoke-RestMethod "$BaseUrl/api/reports/audit" -WebSession $session }
$token = Read-Token
$customer = Send-Post "customers" @{customerName="Demo customer"; email="client-$id@example.org"; phone=("9"+[Convert]::ToUInt64($id.Substring(0,10),16).ToString("D13"))}
$saved = Invoke-RestMethod "$BaseUrl/api/customers/$($customer.id)" -WebSession $session
if ($saved.email -ne "client-$id@example.org") { throw "Customer lookup failed" }
$dashboard = Invoke-RestMethod "$BaseUrl/api/dashboard" -WebSession $session
if ($dashboard.totalCustomers -ne 1) { throw "Unexpected customer count" }
$null = Send-Post "auth/logout" @{}
Expect-Status 401 { Invoke-RestMethod "$BaseUrl/api/auth/me" -WebSession $session }
Write-Host "Passed registration, portal role validation, access denial, scoped dashboard, customer create/read and logout checks."

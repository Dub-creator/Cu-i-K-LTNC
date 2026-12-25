$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
Write-Host 'Building Windows Forms and Core...'
dotnet build .\Group9_LTNC.sln -c Debug
if ($LASTEXITCODE -ne 0) { throw 'Build failed. Fix compilation/restore errors before testing.' }
$dir = Join-Path $PSScriptRoot 'NetCafe.WinForms\bin\Debug\net8.0-windows'
$exe = Join-Path $dir 'NetCafe.WinForms.exe'
$log = Join-Path $dir 'self-test-result.txt'
if (Test-Path $log) { Remove-Item $log }
Write-Host 'Running CRUD and transaction tests on a separate MySQL test database...'
$p = Start-Process -FilePath $exe -ArgumentList '--self-test' -Wait -PassThru
if (Test-Path $log) { Get-Content $log -Encoding UTF8; Copy-Item $log (Join-Path $PSScriptRoot 'KET_QUA_KIEM_THU.txt') -Force }
if ($p.ExitCode -ne 0) { throw 'Integration test failed. See KET_QUA_KIEM_THU.txt.' }
Write-Host 'ALL INTEGRATION CHECKS PASSED' -ForegroundColor Green

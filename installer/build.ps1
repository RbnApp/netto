# One command: tests -> Release build -> setup exe in dist\. Stops if a test fails.
#   powershell -ExecutionPolicy Bypass -File installer\build.ps1
# The version is only read from Directory.Build.props; nothing here changes it.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot

$dotnet = "$env:ProgramFiles\dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = 'dotnet' }
$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
          "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 (ISCC.exe) not found.' }

[xml]$props = Get-Content (Join-Path $root 'Directory.Build.props') -Raw -Encoding UTF8
$name = "$($props.Project.PropertyGroup.Product)".Trim()
$description = "$($props.Project.PropertyGroup.Description)".Trim()
$version = "$($props.Project.PropertyGroup.Version)".Trim()

& $dotnet test (Join-Path $root 'tests') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Tests failed; no setup was built.' }

# Start from an empty output folder so the setup never picks up old files.
$output = Join-Path $root 'app\bin\Release'
if (Test-Path $output) { Remove-Item $output -Recurse -Force }
& $dotnet build (Join-Path $root 'app') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

& $iscc /Q "/DAppName=$name" "/DAppDescription=$description" "/DAppVersion=$version" (Join-Path $PSScriptRoot 'Netto.iss')
if ($LASTEXITCODE -ne 0) { throw 'Setup compilation failed.' }

$setup = Get-Item (Join-Path $root "dist\$name-Setup-$version.exe")
'{0}  {1:N2} MB' -f $setup.FullName, ($setup.Length / 1MB)
'SHA256 {0}' -f (Get-FileHash $setup.FullName -Algorithm SHA256).Hash

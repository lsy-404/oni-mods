$ErrorActionPreference = "Stop"

$repo = Split-Path $PSScriptRoot -Parent
$stage = Join-Path $repo "bin\workshop\content"

dotnet build (Join-Path $repo "RanchPlus.csproj") -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

# Stage only the shipped files so a local PLib config.json never gets uploaded.
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -Confirm:$false }
New-Item -ItemType Directory -Force (Join-Path $stage "translations") | Out-Null
Copy-Item (Join-Path $repo "bin\Release\RanchPlus.dll"), (Join-Path $repo "mod.yaml"), (Join-Path $repo "mod_info.yaml") $stage
Copy-Item (Join-Path $repo "translations\*.po") (Join-Path $stage "translations")

$stage

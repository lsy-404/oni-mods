param(
    [string]$ChangeNote = "",
    [string]$Uploader = $(if ($env:STEAM_UPLOADER_URL) { $env:STEAM_UPLOADER_URL } else { "https://steam.wuyilingwei.com" }),
    [switch]$DryRun
)
$ErrorActionPreference = "Stop"

$repo = Split-Path $PSScriptRoot -Parent
$idFile = Join-Path $PSScriptRoot "publishedfileid.txt"
if (-not (Test-Path $idFile)) { throw "No workshop item yet: create it once with upload.ps1" }
$id = (Get-Content $idFile -Raw).Trim()
if (-not $DryRun -and -not $env:STEAM_UPLOADER_TOKEN) { throw "Set STEAM_UPLOADER_TOKEN" }

$stage = (& (Join-Path $PSScriptRoot "stage.ps1") | Select-Object -Last 1)
$version = (Select-String -Path (Join-Path $repo "mod_info.yaml") -Pattern '^version:\s*(\S+)').Matches[0].Groups[1].Value
$tag = "v$version"
$zip = Join-Path $repo "bin\workshop\RanchPlus-$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Confirm:$false }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
if ($DryRun) { Write-Host "Packed $zip for $tag (item $id)"; return }

gh release view $tag *> $null
if ($LASTEXITCODE -eq 0) {
    gh release upload $tag $zip --clobber
} else {
    gh release create $tag $zip --title $tag --notes $(if ($ChangeNote) { $ChangeNote } else { $tag })
}
if ($LASTEXITCODE -ne 0) { throw "GitHub release failed" }

$nwo = gh repo view --json nameWithOwner --jq .nameWithOwner
$zipUrl = "https://github.com/$nwo/releases/download/$tag/$(Split-Path $zip -Leaf)"
$response = Invoke-RestMethod -Method Post -Uri "$($Uploader.TrimEnd('/'))/workshop/upload" `
    -Headers @{ Authorization = "Bearer $env:STEAM_UPLOADER_TOKEN" } `
    -Form @{ appid = "457140"; publishedfileid = $id; zip_url = $zipUrl; changenote = $ChangeNote }
$response | ConvertTo-Json
if (-not $response.success) { throw "Workshop upload failed" }

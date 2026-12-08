param(
    [string]$ChangeNote = "",
    [string]$Uploader = $(if ($env:STEAM_UPLOADER_URL) { $env:STEAM_UPLOADER_URL } else { "https://api.leisiyu.dev/mods/steam/workshop" }),
    [switch]$DryRun
)
$ErrorActionPreference = "Stop"

$repo = Split-Path $PSScriptRoot -Parent
$idFile = Join-Path $PSScriptRoot "publishedfileid.txt"
$appId = "457140"
if (-not $DryRun -and -not $env:STEAM_UPLOADER_TOKEN) { throw "Set STEAM_UPLOADER_TOKEN" }

dotnet build (Join-Path $repo "RanchPlus.csproj") -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

# Pack only the shipped files so a local PLib config.json never gets uploaded.
$stage = Join-Path $repo "bin\workshop\content"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -Confirm:$false }
New-Item -ItemType Directory -Force (Join-Path $stage "translations") | Out-Null
Copy-Item (Join-Path $repo "bin\Release\RanchPlus.dll"), (Join-Path $repo "mod.yaml"), (Join-Path $repo "mod_info.yaml") $stage
Copy-Item (Join-Path $repo "translations\*.po") (Join-Path $stage "translations")

$version = (Select-String -Path (Join-Path $repo "mod_info.yaml") -Pattern '^version:\s*(\S+)').Matches[0].Groups[1].Value
$tag = "v$version"
$zip = Join-Path $repo "bin\workshop\RanchPlus-$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Confirm:$false }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
$id = if (Test-Path $idFile) { (Get-Content $idFile -Raw).Trim() } else { $null }
if ($DryRun) { Write-Host "Packed $zip for $tag ($(if ($id) { "update $id" } else { 'create' }))"; return }

gh release view $tag *> $null
if ($LASTEXITCODE -eq 0) {
    gh release upload $tag $zip --clobber
} else {
    gh release create $tag $zip --title $tag --notes $(if ($ChangeNote) { $ChangeNote } else { $tag })
}
if ($LASTEXITCODE -ne 0) { throw "GitHub release failed" }

$nwo = gh repo view --json nameWithOwner --jq .nameWithOwner
$form = @{
    appid = $appId
    zip_url = "https://github.com/$nwo/releases/download/$tag/$(Split-Path $zip -Leaf)"
    changenote = $(if ($ChangeNote) { $ChangeNote } else { $tag })
}
if ($id) {
    $endpoint = "upload"
    $form.publishedfileid = $id
} else {
    $endpoint = "create"
    $form.title = (Get-Content (Join-Path $PSScriptRoot "english/title.txt") -Raw -Encoding UTF8).Trim()
    $form.description = Get-Content (Join-Path $PSScriptRoot "english/description.txt") -Raw -Encoding UTF8
    $form.visibility = "0"
    $form.preview = Get-Item (Join-Path $PSScriptRoot "preview.jpg")
}

$response = Invoke-RestMethod -Method Post -Uri "$($Uploader.TrimEnd('/'))/$endpoint" `
    -Headers @{ Authorization = "Bearer $env:STEAM_UPLOADER_TOKEN" } -Form $form -TimeoutSec 1200
$response | ConvertTo-Json
if (-not $id) {
    Set-Content $idFile $response.publishedfileid -NoNewline
    Write-Host "Workshop item: https://steamcommunity.com/sharedfiles/filedetails/?id=$($response.publishedfileid)"
}

# Each workshop/<steam language>/ folder sets the text Steam shows viewers using that language.
$itemId = $(if ($id) { $id } else { $response.publishedfileid })
foreach ($dir in Get-ChildItem $PSScriptRoot -Directory) {
    $text = @{
        publishedfileid = $itemId
        language = $dir.Name
        title = (Get-Content (Join-Path $dir.FullName "title.txt") -Raw -Encoding UTF8).Trim()
        description = Get-Content (Join-Path $dir.FullName "description.txt") -Raw -Encoding UTF8
    }
    Invoke-RestMethod -Method Post -Uri "$($Uploader.TrimEnd('/'))/text" `
        -Headers @{ Authorization = "Bearer $env:STEAM_UPLOADER_TOKEN" } -Form $text -TimeoutSec 600 | ConvertTo-Json
}

# Tags drive the Workshop category and the DLC compatibility list on the item page.
$tags = @(Get-Content (Join-Path $PSScriptRoot "tags.txt") -Encoding UTF8 | Where-Object { $_.Trim() })
Invoke-RestMethod -Method Put -Uri "$($Uploader.TrimEnd('/'))/tags/$itemId" `
    -Headers @{ Authorization = "Bearer $env:STEAM_UPLOADER_TOKEN" } -Form @{ appid = $appId; tags = $tags } -TimeoutSec 600 | ConvertTo-Json -Compress

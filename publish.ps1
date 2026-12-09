param(
    [Parameter(Mandatory)][string]$Mod,
    [string]$ChangeNote = "",
    [string]$Uploader = $(if ($env:STEAM_UPLOADER_URL) { $env:STEAM_UPLOADER_URL } else { "https://api.leisiyu.dev/platform/steam/workshop" }),
    [switch]$DryRun
)
$ErrorActionPreference = "Stop"

# Each mod lives in <Mod>/ with its project <Mod>.csproj and Workshop metadata in <Mod>/workshop/.
$repo = Join-Path $PSScriptRoot $Mod
$workshop = Join-Path $repo "workshop"
if (-not (Test-Path (Join-Path $repo "$Mod.csproj"))) { throw "No mod named $Mod" }
$idFile = Join-Path $workshop "publishedfileid.txt"
$appId = "457140"
if (-not $DryRun -and -not $env:STEAM_UPLOADER_TOKEN) { throw "Set STEAM_UPLOADER_TOKEN" }

dotnet build (Join-Path $repo "$Mod.csproj") -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

# Pack only the shipped files so a local PLib config.json never gets uploaded.
$stage = Join-Path $repo "bin\workshop\content"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -Confirm:$false }
New-Item -ItemType Directory -Force (Join-Path $stage "translations") | Out-Null
Copy-Item (Join-Path $repo "bin\Release\$Mod.dll"), (Join-Path $repo "mod.yaml"), (Join-Path $repo "mod_info.yaml") $stage
if (Test-Path (Join-Path $repo "translations")) { Copy-Item (Join-Path $repo "translations\*.po") (Join-Path $stage "translations") }
if (Test-Path (Join-Path $repo "anim")) { Copy-Item (Join-Path $repo "anim") $stage -Recurse }

$version = (Select-String -Path (Join-Path $repo "mod_info.yaml") -Pattern '^version:\s*(\S+)').Matches[0].Groups[1].Value
$tag = "$Mod-v$version"
$zip = Join-Path $repo "bin\workshop\$Mod-$version.zip"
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

function Invoke-Workshop([hashtable]$Fields) {
    $response = Invoke-RestMethod -Method Post -Uri $Uploader -Headers @{ Authorization = "Bearer $env:STEAM_UPLOADER_TOKEN" } `
        -Form $Fields -TimeoutSec 1200
    # The body's code is 200 only when Steam accepted the operation; otherwise it is Steam's EResult.
    if ($response.code -ne 200) { throw "$($Fields.action) failed: Steam code $($response.code), $($response.message)" }
    $response
}

$nwo = gh repo view --json nameWithOwner --jq .nameWithOwner
$form = @{
    appid = $appId
    zip_url = "https://github.com/$nwo/releases/download/$tag/$(Split-Path $zip -Leaf)"
    changenote = $(if ($ChangeNote) { $ChangeNote } else { $tag })
}
if ($id) {
    $form.action = "upload"
    $form.publishedfileid = $id
} else {
    $form.action = "create"
    $form.title = (Get-Content (Join-Path $workshop "english/title.txt") -Raw -Encoding UTF8).Trim()
    $form.description = Get-Content (Join-Path $workshop "english/description.txt") -Raw -Encoding UTF8
    $form.visibility = "0"
    $form.preview = Get-Item (Join-Path $workshop "preview.jpg")
}

$response = Invoke-Workshop $form
$response | ConvertTo-Json -Compress
if (-not $id) {
    Set-Content $idFile $response.publishedfileid -NoNewline
    Write-Host "Workshop item: https://steamcommunity.com/sharedfiles/filedetails/?id=$($response.publishedfileid)"
}

# Each workshop/<steam language>/ folder sets the text Steam shows viewers using that language.
$itemId = $(if ($id) { $id } else { $response.publishedfileid })
foreach ($dir in Get-ChildItem $workshop -Directory) {
    Invoke-Workshop @{
        action = "set_text"
        publishedfileid = $itemId
        language = $dir.Name
        title = (Get-Content (Join-Path $dir.FullName "title.txt") -Raw -Encoding UTF8).Trim()
        description = Get-Content (Join-Path $dir.FullName "description.txt") -Raw -Encoding UTF8
    } | ConvertTo-Json -Compress
}

# Tags drive the Workshop category and the DLC compatibility list on the item page.
$tags = @(Get-Content (Join-Path $workshop "tags.txt") -Encoding UTF8 | Where-Object { $_.Trim() })
Invoke-Workshop @{ action = "set_tags"; appid = $appId; publishedfileid = $itemId; tags = $tags } | ConvertTo-Json -Compress

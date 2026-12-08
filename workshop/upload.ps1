param(
    [Parameter(Mandatory = $true)][string]$SteamUser,
    [string]$ChangeNote = "",
    [switch]$DryRun
)
$ErrorActionPreference = "Stop"

$repo = Split-Path $PSScriptRoot -Parent
$idFile = Join-Path $PSScriptRoot "publishedfileid.txt"
$vdf = Join-Path $repo "bin\workshop\item.vdf"

$stage = (& (Join-Path $PSScriptRoot "stage.ps1") | Select-Object -Last 1)

$id = if (Test-Path $idFile) { (Get-Content $idFile -Raw).Trim() } else { "0" }
$isNew = $id -eq "0"
function Esc([string]$s) { $s.Replace('\', '\\').Replace('"', '\"') }

$lines = @(
    '"workshopitem"', '{',
    "`t`"appid`" `"457140`"",
    "`t`"publishedfileid`" `"$id`"",
    "`t`"contentfolder`" `"$(Esc $stage)`"",
    "`t`"changenote`" `"$(Esc $ChangeNote)`""
)
if ($isNew) {
    $description = Get-Content (Join-Path $PSScriptRoot "description.txt") -Raw -Encoding UTF8
    $lines += @(
        "`t`"previewfile`" `"$(Esc (Join-Path $PSScriptRoot 'preview.png'))`"",
        "`t`"visibility`" `"0`"",
        "`t`"title`" `"$(Esc (Get-Content (Join-Path $PSScriptRoot 'title.txt') -Raw -Encoding UTF8).Trim())`"",
        "`t`"description`" `"$(Esc $description)`""
    )
}
$lines += '}'
[System.IO.File]::WriteAllLines($vdf, $lines, (New-Object System.Text.UTF8Encoding $false))
if ($DryRun) { Write-Host "Wrote $vdf"; return }

steamcmd +login $SteamUser +workshop_build_item $vdf +quit
if ($LASTEXITCODE -ne 0) { throw "steamcmd failed" }

# steamcmd writes the new item id back into the VDF.
$match = Select-String -Path $vdf -Pattern '"publishedfileid"\s+"(\d+)"'
if ($match -and $match.Matches[0].Groups[1].Value -ne "0") {
    Set-Content $idFile $match.Matches[0].Groups[1].Value -NoNewline
    Write-Host "Workshop item: https://steamcommunity.com/sharedfiles/filedetails/?id=$($match.Matches[0].Groups[1].Value)"
}

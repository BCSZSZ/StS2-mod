# Publish only the independently staged SantaHats package.
param(
    [switch]$AllowLocalMod,
    [switch]$CreateItem
)
$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $PSScriptRoot
$repo = Split-Path -Parent $project
$settings = [Environment]::GetEnvironmentVariable($env:STS2_MOD_PROFILE, "User") | ConvertFrom-Json
if (!$settings.modsPath) { throw "Configure STS2_MOD_PROFILE first." }
if (!$AllowLocalMod -and (Test-Path -LiteralPath (Join-Path $settings.modsPath "SantaHats"))) {
    throw "Use -AllowLocalMod only if the publisher is not subscribed to SantaHats."
}
$steam = $env:STEAMCMD_PATH
if (!$steam) { $steam = [Environment]::GetEnvironmentVariable("STEAMCMD_PATH", "User") }
if (!$steam -or !(Test-Path -LiteralPath $steam -PathType Leaf)) { throw "Set STEAMCMD_PATH first." }

$idPath = Join-Path $project "workshop\publishedfileid.txt"
$itemId = (Get-Content -LiteralPath $idPath -Raw).Trim()
if (($itemId -eq "0") -ne $CreateItem.IsPresent) {
    throw "Use -CreateItem only for the first SantaHats release."
}
& "$PSScriptRoot\package-workshop.ps1"
$vdf = Join-Path $repo "dist\workshop\SantaHats\workshop_item.local.vdf"
$result = & $steam +login BC_SZSZ +workshop_build_item $vdf +quit 2>&1
$exitCode = $LASTEXITCODE
$result
# SteamCMD writes the newly assigned item ID to the VDF, even on some failed uploads.
if ((Get-Content -LiteralPath $vdf -Raw) -notmatch '"publishedfileid"\s+"([1-9]\d*)"') {
    throw "No item ID returned. Check workshop_log.txt before attempting another upload."
}
$published = $Matches[1]
if ($CreateItem) {
    [IO.File]::WriteAllText($idPath, $published + [Environment]::NewLine)
} elseif ($published -ne $itemId) {
    throw "Unexpected SantaHats Workshop ID $published."
}
if ($exitCode -ne 0 -or ($result -join " ") -notmatch 'Committing update\.\.\.\s*Success|Success\.\s*Published File Id') {
    throw "Check SteamCMD logs for Workshop item $published. Exit code: $exitCode."
}
Write-Output "https://steamcommunity.com/sharedfiles/filedetails/?id=$published"

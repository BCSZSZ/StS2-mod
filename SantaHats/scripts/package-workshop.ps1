# Prepare a new, private Workshop item. This command does not contact Steam.
$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $PSScriptRoot
$repo = Split-Path -Parent $project
$output = Join-Path $repo "dist\workshop\SantaHats"
$content = Join-Path $output "content"
& "$PSScriptRoot\build-staged-mod.ps1" -Target workshop -Destination $content
$manifest = Get-Content -LiteralPath (Join-Path $content "SantaHats.json") -Raw -Encoding UTF8 | ConvertFrom-Json
$preview = Join-Path $output "preview.png"
foreach ($file in "preview.png", "icon.png", "description.txt") {
    Copy-Item -LiteralPath (Join-Path $project "workshop\$file") -Destination $output -Force
}
if ((Get-Item -LiteralPath $preview).Length -ge 1MB) { throw "Preview must be smaller than 1 MiB." }
$lines = Get-Content -LiteralPath (Join-Path $output "description.txt") -Encoding UTF8
if ($lines.Count -ne 3 -or ($lines -join [char]10) -cne $manifest.description) {
    throw "The three Workshop lines must match the in-game description."
}
# Keep the opening and greeting on separate lines with SteamCMD's single-line KeyValues.
$description = "[h2]$($lines[0])[/h2]$($lines[1])[h2]$($lines[2])[/h2]"
if ($description.Contains('"') -or [Text.Encoding]::UTF8.GetByteCount($description) -gt 8000) {
    throw "Invalid Workshop description. Use at most 8000 UTF-8 bytes and no double quotes."
}
$zip = Join-Path $output "SantaHats-$($manifest.version).zip"
Compress-Archive -Path (Join-Path $content "*") -DestinationPath $zip -Force

function ConvertTo-WorkshopValue([string]$Value) {
    return $Value.Replace("\", "\\").Replace('"', '\"')
}

$vdf = @"
"workshopitem"
{
    "appid"           "2868840"
    "publishedfileid" "0"
    "visibility"      "2"
    "contentfolder"   "$(ConvertTo-WorkshopValue $content)"
    "previewfile"     "$(ConvertTo-WorkshopValue $preview)"
    "title"           "$(ConvertTo-WorkshopValue $manifest.name)"
    "description"     "$(ConvertTo-WorkshopValue $description)"
    "changenote"      "$($manifest.version)"
}
"@
[IO.File]::WriteAllText((Join-Path $output "workshop_item.local.vdf"), $vdf)
Write-Output "Prepared $zip. No upload performed."

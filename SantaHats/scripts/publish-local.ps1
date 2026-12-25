$ErrorActionPreference = "Stop"
$profileName = [Environment]::GetEnvironmentVariable("STS2_MOD_PROFILE", "User")
if (!$profileName) { throw "Set STS2_MOD_PROFILE before installing." }
$settings = [Environment]::GetEnvironmentVariable($profileName, "User") | ConvertFrom-Json
if (!$settings.modsPath) { throw "The active profile does not define modsPath." }
$destination = Join-Path $settings.modsPath "SantaHats"
& "$PSScriptRoot\build-staged-mod.ps1" -Target local -Destination $destination

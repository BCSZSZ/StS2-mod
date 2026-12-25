# Use standalone Godot with the installed Spine extension. Never start the game.
$ErrorActionPreference = "Stop"
$project = Join-Path (Split-Path -Parent $PSScriptRoot) "Tests"
$profileName = [Environment]::GetEnvironmentVariable("STS2_MOD_PROFILE", "User")
$settings = [Environment]::GetEnvironmentVariable($profileName, "User") | ConvertFrom-Json
$game = $settings.sts2Path
$godot = $settings.godotPath.Replace(".exe", "_console.exe")
$cache = Join-Path $project ".godot"
New-Item -ItemType Directory -Path $cache -Force | Out-Null
$library = (Join-Path $game "libspine_godot.windows.template_release.x86_64.dll").Replace("\", "/")
@"
[configuration]
entry_symbol = "spine_godot_library_init"
compatibility_minimum = "4.1"
[libraries]
windows.x86_64 = "$library"
"@ | Set-Content -LiteralPath (Join-Path $cache "spine.gdextension") -Encoding ascii
"res://.godot/spine.gdextension" | Set-Content -LiteralPath (Join-Path $cache "extension_list.cfg") -Encoding ascii
& dotnet build (Join-Path $project "FittingTest.csproj") -v minimal
if ($LASTEXITCODE) { throw "Test build failed." }
$pack = Join-Path $game "SlayTheSpire2.pck"
$result = & $godot --headless --path $project -s verify.gd --quit-after 600 -- $pack 2>&1
$result
if ($LASTEXITCODE -or !($result -match "^SantaHats PASS") -or $result -match "ERROR:") {
    throw "Offline fitting test failed."
}

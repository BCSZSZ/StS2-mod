param(
    [Parameter(Mandatory)][ValidateSet("local", "workshop")][string]$Target,
    [Parameter(Mandatory)][string]$Destination
)

$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $PSScriptRoot
$repo = Split-Path -Parent $project
$dist = [IO.Path]::GetFullPath((Join-Path $repo "dist"))
$stage = Join-Path $dist "$Target-staging\SantaHats-$([Guid]::NewGuid().ToString('N'))"
$files = @("SantaHats.dll", "SantaHats.json")
$dotnet = if ($env:LIAO_DOTNET) { $env:LIAO_DOTNET } else { "dotnet" }

try {
    & $dotnet publish (Join-Path $project "SantaHats.csproj") -c Release -o $stage -v minimal
    if ($LASTEXITCODE -ne 0) { throw "SantaHats publish failed with exit code $LASTEXITCODE." }
    $manifest = Get-Content -LiteralPath (Join-Path $stage "SantaHats.json") -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($manifest.id -cne "SantaHats" -or !$manifest.has_dll -or $manifest.has_pck -or $manifest.affects_gameplay) {
        throw "Invalid SantaHats cosmetic manifest."
    }
    if ($Target -eq "local" -and (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue)) {
        throw "Close Slay the Spire 2 before installing SantaHats."
    }
    New-Item -ItemType Directory -Path $Destination -Force | Out-Null
    $unknown = Get-ChildItem -LiteralPath $Destination -Force | Where-Object { $_.PSIsContainer -or $_.Name -notin $files }
    if ($unknown) { throw "Unexpected contents in $Destination, refusing to overwrite." }
    foreach ($name in $files) {
        $source = Join-Path $stage $name
        $output = Join-Path $Destination $name
        Copy-Item -LiteralPath $source -Destination $output -Force
        if ((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $output).Hash) {
            throw "SHA256 mismatch for $name."
        }
    }
    Write-Output "SantaHats $($manifest.version) verified at $Destination"
} finally {
    if ((Test-Path -LiteralPath $stage) -and [IO.Path]::GetFullPath($stage).StartsWith("$dist\")) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}

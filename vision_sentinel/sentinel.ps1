param (
    [Parameter(Mandatory=$true, HelpMessage="Path to the image file in the drop_zone.")]
    [string]$ImagePath
)

param (
    [Parameter(Mandatory=$true, HelpMessage="Path to the image file in the drop_zone.")]
    [string]$ImagePath
)

$ScriptPath = Join-Path -Path $PSScriptRoot -ChildPath "vision_bridge.py"

if (-not (Test-Path $ImagePath)) {
    Write-Error "Image not found at: $ImagePath"
    exit 1
}

Write-Host "--- 👁️  Visual Sentinel Active ---" -ForegroundColor Cyan
Write-Host "Processing vision on CPU..." -ForegroundColor Gray

# Execute the Python bridge
$result = python $ScriptPath $ImagePath

if ($LASTEXITCODE -ne 0) {
    Write-Error "Sentinel failed to process the image."
} else {
    Write-Host "Vision Report:" -ForegroundColor Green
    Write-Output $result
}


if (-not (Test-Path $ImagePath)) {
    Write-Error "Image not found at: $ImagePath"
    exit 1
}

Write-Host "--- 👁️  Visual Sentinel Active ---" -ForegroundColor Cyan
Write-Host "Processing vision on CPU..." -ForegroundColor Gray

# Execute the Python bridge
$result = python $ScriptPath $ImagePath

if ($LASTEXITCODE -ne 0) {
    Write-Error "Sentinel failed to process the image."
} else {
    Write-Host "Vision Report:" -ForegroundColor Green
    Write-Output $result
}

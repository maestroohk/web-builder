# Builds the Next.js sample that the test suite writes, proving the export compiles.
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..\artifacts\exports\next-site')
try {
    if (-not (Test-Path node_modules)) { npm install --no-audit --no-fund --prefer-offline }
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    $env:NEXT_TELEMETRY_DISABLED = '1'
    npm run build
    exit $LASTEXITCODE
}
finally { Pop-Location }

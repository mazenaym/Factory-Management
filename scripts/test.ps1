$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    dotnet build
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    dotnet run --no-build -- --self-test
    if ($LASTEXITCODE -ne 0) { throw 'Integration checks failed.' }
}
finally { Pop-Location }

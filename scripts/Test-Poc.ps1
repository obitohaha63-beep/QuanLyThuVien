param()
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $testBuildOutput = Join-Path $env:TEMP 'library-poc-xunit-build\'
    $testResults = Join-Path (Get-Location) 'artifacts/TestResults'

    & dotnet test tests/Library.Tests/Library.Tests.csproj -m:1 "-p:BaseOutputPath=$testBuildOutput" --logger 'trx;LogFileName=library-api-tests.trx' --results-directory $testResults
    if ($LASTEXITCODE -ne 0) { throw 'Library API/Web xUnit tests failed.' }

    & dotnet test tests/Library.Desktop.Tests/Library.Desktop.Tests.csproj -m:1 "-p:BaseOutputPath=$testBuildOutput" --logger 'trx;LogFileName=library-desktop-tests.trx' --results-directory $testResults
    if ($LASTEXITCODE -ne 0) { throw 'Library Desktop xUnit tests failed.' }
} finally { Pop-Location }

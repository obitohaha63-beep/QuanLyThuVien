param([string]$DatabaseName = 'LibraryUniversityPoc20261023')

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$serverProject = Join-Path $projectRoot 'src/Library.Server/Library.Server.csproj'
$outputFile = Join-Path $PSScriptRoot 'CreateDatabase.sql'
$temporaryFile = Join-Path $projectRoot 'artifacts/database-migrations.generated.sql'

Push-Location $projectRoot
try {
    New-Item -ItemType Directory -Force (Split-Path $temporaryFile -Parent) | Out-Null

    # Generate the idempotent schema script directly from the current EF Core migrations.
    $previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
    $env:ASPNETCORE_ENVIRONMENT = 'Testing'
    try {
        & dotnet tool restore
        if ($LASTEXITCODE -ne 0) {
            throw 'Không khôi phục được công cụ EF Core từ .config/dotnet-tools.json.'
        }
        & dotnet ef migrations script 0 --idempotent `
            --project $serverProject `
            --startup-project $serverProject `
            --output $temporaryFile
        if ($LASTEXITCODE -ne 0) {
            throw 'Không tạo được script migration từ EF Core.'
        }
    }
    finally {
        if ($null -eq $previousEnvironment) {
            Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
        }
        else {
            $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
        }
    }

    # Create and select the database before running the generated migration batches.
    $databaseLiteral = $DatabaseName.Replace("'", "''")
    $databaseIdentifier = $DatabaseName.Replace(']', ']]')
    $header = @"
-- Generated from Library.Server EF Core migrations.
-- Re-run scripts/database/Generate-DatabaseScript.ps1 after adding a migration.
-- Run the server once after this script to insert roles and demo data from SeedData.
IF DB_ID(N'$databaseLiteral') IS NULL
BEGIN
    CREATE DATABASE [$databaseIdentifier];
END;
GO
USE [$databaseIdentifier];
GO

"@

    $migrationSql = Get-Content -LiteralPath $temporaryFile -Raw
    $utf8WithoutBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($outputFile, $header + $migrationSql, $utf8WithoutBom)
    Write-Host "Đã tạo script cơ sở dữ liệu: $outputFile"
}
finally {
    Remove-Item -LiteralPath $temporaryFile -Force -ErrorAction SilentlyContinue
    Pop-Location
}

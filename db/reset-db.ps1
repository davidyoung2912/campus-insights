<#
.SYNOPSIS
  Full reset of the Campus Insights database: drop every object, create the schema, load the seed, verify.

.DESCRIPTION
  Runs, in order, with sqlcmd and -b (stops at the first error):
    1. db/00-drop-all.sql             drops every object the schema creates (tables, views, schemas); never the database
    2. db/01-schema.sql               creates the schemas, tables, constraints, indexes and views
    3. db/seed/01-synthetic-seed.sql  loads the fictional portfolio (one atomic transaction; takes a little while)
    4. db/02-verify.sql               read-only checks; read the output: every Result column should say PASS
    5. db/03-roles.sql                the ci_api, ci_etl and ci_migrator roles (skip with -SkipRoles)

  DESTRUCTIVE: all data in the Campus Insights objects is lost. Use on test databases only. The database must already exist and be empty or
  hold only Campus Insights objects. Windows authentication is used unless -User and -Password are given. Nothing is written to disk and no
  connection string is stored. -I turns QUOTED_IDENTIFIER on, which the scripts need.

.EXAMPLE
  ./db/reset-db.ps1                                  # localhost, database CampusInsights, Windows auth
  ./db/reset-db.ps1 -Server "localhost\SQL2022"
  ./db/reset-db.ps1 -User sa -Password $env:SA_PASSWORD
  ./db/reset-db.ps1 -SkipDrop                        # schema and seed only (an empty database)
  ./db/reset-db.ps1 -SkipRoles
#>
[CmdletBinding()]
param(
  [string]$Server = 'localhost',
  [string]$Database = 'CampusInsights',
  [string]$User,
  [string]$Password,
  [switch]$SkipDrop,
  [switch]$SkipRoles
)

$ErrorActionPreference = 'Stop'

if ($Database -ne 'CampusInsights') {
  Write-Warning "Database is '$Database', not 'CampusInsights'. The scripts check the database name and will refuse to run elsewhere."
}

if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
  throw 'sqlcmd was not found on PATH. Install the SQL Server command line tools (or go-sqlcmd) and try again.'
}

# Absolute paths throughout: this works from any folder, including a \\wsl.localhost share, where a child process cannot use the folder as its working directory.
$steps = [System.Collections.Generic.List[string]]::new()
if (-not $SkipDrop) { $steps.Add((Join-Path $PSScriptRoot '00-drop-all.sql')) }
$steps.Add((Join-Path $PSScriptRoot '01-schema.sql'))
$steps.Add((Join-Path $PSScriptRoot 'seed/01-synthetic-seed.sql'))
$steps.Add((Join-Path $PSScriptRoot '02-verify.sql'))
if (-not $SkipRoles) { $steps.Add((Join-Path $PSScriptRoot '03-roles.sql')) }

[string[]]$sqlArgs = @('-S', $Server, '-d', $Database)
if ($User) { $sqlArgs += @('-U', $User, '-P', $Password) } else { $sqlArgs += '-E' }
$sqlArgs += @('-C', '-b', '-I')

$clock = [System.Diagnostics.Stopwatch]::StartNew()
foreach ($step in $steps) {
  Write-Host "==> $(Split-Path -Leaf $step)" -ForegroundColor Cyan
  & sqlcmd @sqlArgs -i $step
  if ($LASTEXITCODE -ne 0) { throw "$step failed (sqlcmd exit code $LASTEXITCODE). Nothing after it was run." }
}
Write-Host ("Database '{0}' on '{1}' reset in {2:n1}s." -f $Database, $Server, $clock.Elapsed.TotalSeconds) -ForegroundColor Green

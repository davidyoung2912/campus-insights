<#
.SYNOPSIS
  Full reset of the Campus Insights database: drop every object, create the schema, load the seed, verify.

.DESCRIPTION
  Runs, in order, with sqlcmd and -b (stops at the first error):
    1. db/00-drop-all.sql             drops every object the schema creates (tables, views, schemas); never the database
    2. db/01-schema.sql               creates the schemas, tables, constraints, indexes and views
    3. db/seed/*.sql and db/sim-procedures.sql  every seed, 01 (the fictional portfolio) to 126 (the DataScope stories), in manifest order; takes a few minutes
    4. db/02-verify.sql               read-only checks; read the output: every Result column should say PASS
    5. db/mycroft-capture-sim.sql     Mycroft's simulated change capture (triggers on nine source tables), installed after the seed so the seed is not captured
    6. db/mycroft-simulator.sql       Mycroft's simulator procedures (demonstration databases only): the one way the API changes demonstration facts
    7. db/03-roles.sql                the ci_api, ci_etl and ci_migrator roles (skip with -SkipRoles)
  The steps are listed in db/reset-manifest.json (every seed included); this script reads it, so it cannot drift from db/run-all.sql or the in-app reset.

  DESTRUCTIVE: all data in the Campus Insights objects is lost. Use on test databases only. The database must already exist and be empty or
  hold only Campus Insights objects. Windows authentication is used unless -User and -Password are given. Nothing is written to disk and no
  connection string is stored. -I turns QUOTED_IDENTIFIER on, which the scripts need.

  -Remote targets the hosted test database (server tcp:db85994.public.databaseasp.net,1433, database and user db85994), encrypted and trusting
  the server certificate. -Server, -Database and -User still override these. The password is never stored: pass -Password or set
  CAMPUS_INSIGHTS_REMOTE_DB_PASSWORD. The first run needs an empty database: it marks it
  (database extended property CampusInsightsDatabase), and the scripts accept a marked database under any name. A database that has tables
  but no mark is refused. -Remote skips db/03-roles.sql, which a shared host may not allow and the API does not need there.

.EXAMPLE
  ./db/reset-db.ps1                                  # localhost, database CampusInsights, Windows auth
  ./db/reset-db.ps1 -Server "localhost\SQL2022"
  ./db/reset-db.ps1 -User sa -Password $env:SA_PASSWORD
  ./db/reset-db.ps1 -SkipDrop                        # schema and seed only (an empty database)
  ./db/reset-db.ps1 -SkipRoles
  ./db/reset-db.ps1 -Remote -Password '<password>'   # the hosted test database
#>
[CmdletBinding()]
param(
  [string]$Server,
  [string]$Database,
  [string]$User,
  [string]$Password,
  [switch]$SkipDrop,
  [switch]$SkipRoles,
  [switch]$Remote
)

$ErrorActionPreference = 'Stop'

if ($Remote) {
  if (-not $Server) { $Server = 'tcp:db85994.public.databaseasp.net,1433' }
  if (-not $Database) { $Database = 'db85994' }
  if (-not $User) { $User = 'db85994' }
  if (-not $Password) { $Password = $env:CAMPUS_INSIGHTS_REMOTE_DB_PASSWORD }
  if (-not $Password) { throw 'The remote database needs a password: pass -Password or set the CAMPUS_INSIGHTS_REMOTE_DB_PASSWORD environment variable.' }
  $SkipRoles = $true
} else {
  if (-not $Server) { $Server = 'localhost' }
  if (-not $Database) { $Database = 'CampusInsights' }
  if ($Database -ne 'CampusInsights') {
    Write-Warning "Database is '$Database', not 'CampusInsights'. The scripts will refuse it unless it was marked by an earlier -Remote run."
  }
}

if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
  throw 'sqlcmd was not found on PATH. Install the SQL Server command line tools (or go-sqlcmd) and try again.'
}

# Absolute paths throughout: this works from any folder, including a \\wsl.localhost share, where a child process cannot use the folder as its working directory.
$steps = [System.Collections.Generic.List[string]]::new()
$manifest = Get-Content -Raw -Path (Join-Path $PSScriptRoot 'reset-manifest.json') | ConvertFrom-Json
foreach ($entry in $manifest.steps) {
  if ($entry.kind -eq 'drop' -and $SkipDrop) { continue }
  if ($entry.kind -eq 'roles' -and $SkipRoles) { continue }
  $steps.Add((Join-Path $PSScriptRoot $entry.file))
}

[string[]]$sqlArgs = @('-S', $Server, '-d', $Database)
if ($User) { $sqlArgs += @('-U', $User, '-P', $Password) } else { $sqlArgs += '-E' }
$sqlArgs += @('-C', '-b', '-I')
if ($Remote) { $sqlArgs += '-N' }   # encrypt the connection; -C above trusts the server certificate

$clock = [System.Diagnostics.Stopwatch]::StartNew()
if ($Remote) {
  Write-Host "==> checking the target database '$Database'" -ForegroundColor Cyan
  # Mark an empty database once. One with tables and no mark belongs to something else and is left alone.
  $mark = @"
SET NOCOUNT ON;
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'CampusInsightsDatabase')
BEGIN
  IF EXISTS(SELECT 1 FROM sys.tables WHERE is_ms_shipped=0)
    RAISERROR(N'This database has tables and is not marked as a Campus Insights database. Use an empty database. Nothing was changed.',16,1);
  ELSE
    EXEC sys.sp_addextendedproperty @name=N'CampusInsightsDatabase', @value=N'1';
END
"@
  & sqlcmd @sqlArgs -Q $mark
  if ($LASTEXITCODE -ne 0) { throw "The target database was refused (sqlcmd exit code $LASTEXITCODE). No script was run." }
}
$timings = [System.Collections.Generic.List[string]]::new()
foreach ($step in $steps) {
  Write-Host "==> $(Split-Path -Leaf $step)" -ForegroundColor Cyan
  $stepClock = [System.Diagnostics.Stopwatch]::StartNew()
  & sqlcmd @sqlArgs -i $step
  if ($LASTEXITCODE -ne 0) { throw "$step failed (sqlcmd exit code $LASTEXITCODE). Nothing after it was run." }
  $timings.Add(('{0,7:n1}s  {1}' -f $stepClock.Elapsed.TotalSeconds, (Split-Path -Leaf $step)))
}
# Per-step timings (Mycroft M0 spike c): the in-app reset has to fit inside a web request's patience, so each step's cost is recorded.
Write-Host 'Step timings:' -ForegroundColor Cyan
$timings | ForEach-Object { Write-Host "  $_" }
Write-Host ("Database '{0}' on '{1}' reset in {2:n1}s." -f $Database, $Server, $clock.Elapsed.TotalSeconds) -ForegroundColor Green

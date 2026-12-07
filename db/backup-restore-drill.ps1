<#
.SYNOPSIS
  Backup and restore drill for the Campus Insights database: back it up, restore the copy under a different name, and compare row counts.

.DESCRIPTION
  Proves a backup can actually be restored (spec section 23.3). Steps, with sqlcmd and -b:
    1. BACKUP DATABASE CampusInsights to a file (COPY_ONLY, so it does not disturb any backup chain).
    2. RESTORE the file as CampusInsights_RestoreDrill, moving its files next to the server's default data path.
    3. Compare the row count of every user table in both databases. Any difference fails the drill.
    4. Drop CampusInsights_RestoreDrill (skip with -Keep).
  The original database is only read. The restored copy is dropped only if its name is exactly CampusInsights_RestoreDrill.
  The backup file is written on the SQL Server machine (-BackupPath must be a folder that the SQL Server service account can write to).
  Test databases only: the restored copy holds synthetic data. No password is stored; Windows authentication unless -User and -Password are given.

.EXAMPLE
  ./db/backup-restore-drill.ps1 -BackupPath 'C:\SqlBackups'
  ./db/backup-restore-drill.ps1 -BackupPath 'C:\SqlBackups' -Server "localhost\SQL2022" -Keep
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory)][string]$BackupPath,
  [string]$Server = 'localhost',
  [string]$User,
  [string]$Password,
  [switch]$Keep
)
$ErrorActionPreference = 'Stop'
$source = 'CampusInsights'
$copy = 'CampusInsights_RestoreDrill'
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd was not found on PATH.' }
$auth = if ($User) { @('-U', $User, '-P', $Password) } else { @('-E') }
$file = Join-Path $BackupPath ("{0}_drill_{1:yyyyMMdd_HHmmss}.bak" -f $source, (Get-Date))

function Invoke-Sql([string]$Query, [string]$Db = 'master') {
  $out = & sqlcmd -S $Server -d $Db @auth -C -b -h -1 -W -Q $Query
  if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $out" }
  $out
}

Write-Host "1. Backing up $source to $file"
Invoke-Sql "BACKUP DATABASE [$source] TO DISK = N'$file' WITH COPY_ONLY, CHECKSUM, INIT, STATS = 25" | Out-Null

Write-Host "2. Verifying the backup file"
Invoke-Sql "RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM" | Out-Null

Write-Host "3. Restoring as $copy"
$dataDir = (Invoke-Sql "SET NOCOUNT ON; SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(512))" | Select-Object -First 1).Trim()
$logical = Invoke-Sql "SET NOCOUNT ON; RESTORE FILELISTONLY FROM DISK = N'$file'" | Where-Object { $_ -match '\S' }
$moves = @()
foreach ($line in $logical) {
  $cols = $line -split '\s+'
  $name = $cols[0]; $type = $cols[2]
  $ext = if ($type -eq 'L') { 'ldf' } else { 'mdf' }
  $moves += "MOVE N'$name' TO N'$dataDir${copy}_$name.$ext'"
}
Invoke-Sql "RESTORE DATABASE [$copy] FROM DISK = N'$file' WITH $($moves -join ', '), REPLACE, STATS = 25" | Out-Null

Write-Host "4. Comparing row counts"
$countSql = "SET NOCOUNT ON; SELECT s.name + '.' + t.name + '=' + CAST(SUM(p.rows) AS varchar(20)) FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0,1) GROUP BY s.name, t.name ORDER BY 1"
$a = Invoke-Sql $countSql $source
$b = Invoke-Sql $countSql $copy
$diff = Compare-Object @($a) @($b)
if ($diff) { $diff | Format-Table | Out-String | Write-Host; Write-Error 'DRILL FAILED: row counts differ between the original and the restored copy.' }
Write-Host ("Row counts match across {0} tables." -f @($a).Count)

if (-not $Keep) {
  Write-Host "5. Dropping $copy"
  Invoke-Sql "ALTER DATABASE [$copy] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$copy]" | Out-Null
}
Write-Host "DRILL PASSED. Backup file kept at $file (delete it when you no longer need it)."

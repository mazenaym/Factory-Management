# Exports master data (materials, production stages, expense categories, parties)
# from the current database into Data/Seed/master-data.json.
# Usage: powershell -File tools/export-master-data.ps1 [-ConnectionString "..."]
param(
    [string]$ConnectionString = "Server=DESKTOP-NATUBS0\SQLEXPRESS;Database=PlasticFactory;Trusted_Connection=True;TrustServerCertificate=True"
)
$ErrorActionPreference = "Stop"
$out = Join-Path $PSScriptRoot "..\Data\Seed\master-data.json"
$c = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
$c.Open()
function Get-Rows([string]$sql) {
    $cmd = $c.CreateCommand(); $cmd.CommandText = $sql
    $t = New-Object System.Data.DataTable; $t.Load($cmd.ExecuteReader())
    ,@($t.Rows | ForEach-Object { $row = $_; $o = [ordered]@{}; foreach ($col in $t.Columns) { $v = $row[$col.ColumnName]; $o[$col.ColumnName] = if ($v -is [DBNull]) { $null } else { $v } }; [pscustomobject]$o })
}
$data = [ordered]@{
    Items             = Get-Rows "SELECT Code, Name, Category, Stage, IsActive, Notes FROM Items ORDER BY Id"
    ProductionStages  = Get-Rows "SELECT Name, IsActive FROM ProductionStage ORDER BY Id"
    ExpenseCategories = Get-Rows "SELECT Name FROM ExpenseCategory ORDER BY Id"
    Parties           = Get-Rows "SELECT Kind, Name, Phone, Address, Notes, IsActive FROM Parties WHERE Name NOT LIKE N'%تجريبي%' ORDER BY Id"
}
$c.Close()
$json = $data | ConvertTo-Json -Depth 5
[System.IO.File]::WriteAllText((Resolve-Path (Split-Path $out)).Path + "\master-data.json", $json, (New-Object System.Text.UTF8Encoding $false))
Write-Host "Exported to $out"

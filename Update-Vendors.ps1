$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$tmp = Join-Path $env:TEMP ('coreynet-oui-' + [guid]::NewGuid() + '.csv')
try {
  Invoke-WebRequest -Uri 'https://standards-oui.ieee.org/oui/oui.csv' -OutFile $tmp
  $rows = @(Import-Csv $tmp | Where-Object { $_.Assignment -match '^[0-9A-Fa-f]{6}$' })
  if ($rows.Count -lt 1000) { throw 'Unexpected IEEE registry format or incomplete download.' }
  $rows | ForEach-Object { $_.Assignment + ',' + ($_."Organization Name" -replace ',', ' ' -replace '"','') } | Set-Content -Encoding utf8 .\oui.csv
  
  $local = Join-Path $env:LOCALAPPDATA CoreyNet
  New-Item -ItemType Directory -Force -Path $local | Out-Null
  Copy-Item .\oui.csv (Join-Path $local oui.csv) -Force
  Write-Host "Saved $($rows.Count) IEEE MA-L prefixes. Rebuild to embed the registry."
} finally { Remove-Item $tmp -ErrorAction SilentlyContinue }

$ErrorActionPreference = 'Stop'
$registries = @(
  @{ Name='MA-L'; Url='https://standards-oui.ieee.org/oui/oui.csv'; Length=6; Minimum=1000 },
  @{ Name='MA-M'; Url='https://standards-oui.ieee.org/oui28/mam.csv'; Length=7; Minimum=100 },
  @{ Name='MA-S'; Url='https://standards-oui.ieee.org/oui36/oui36.csv'; Length=9; Minimum=100 }
)
$local = Join-Path $env:LOCALAPPDATA CoreyNet
$work = Join-Path $env:TEMP ('coreynet-vendors-' + [guid]::NewGuid())
$utf8 = New-Object System.Text.UTF8Encoding($false)
$all = New-Object 'System.Collections.Generic.List[string]'
function Save-Registry([string]$destination, [string[]]$lines) {
  $temp = $destination + '.' + [guid]::NewGuid() + '.tmp'
  try {
    [System.IO.File]::WriteAllLines($temp, $lines, $utf8)
    if ([System.IO.File]::Exists($destination)) {
      [System.IO.File]::Replace($temp, $destination, $null)
    } else { [System.IO.File]::Move($temp, $destination) }
  } finally { Remove-Item -LiteralPath $temp -Force -ErrorAction SilentlyContinue }
}
New-Item -ItemType Directory -Force -Path $work | Out-Null
try {
  foreach ($registry in $registries) {
    $file = Join-Path $work ($registry.Name + '.csv')
    Invoke-WebRequest -UseBasicParsing -Uri $registry.Url -OutFile $file
    $pattern = '^[0-9A-Fa-f]{' + $registry.Length + '}$'
    $rows = @(Import-Csv -LiteralPath $file -Encoding UTF8 | Where-Object { $_.Assignment -match $pattern -and $_.'Organization Name' })
    if ($rows.Count -lt $registry.Minimum) { throw "Unexpected $($registry.Name) registry format or incomplete download; existing registry retained." }
    foreach ($row in $rows) {
      $name = ($row.'Organization Name' -replace '[\r\n]', ' ' -replace '"','').Trim()
      if ($name) { $all.Add($row.Assignment.ToUpperInvariant() + ',' + $name) }
    }
    Write-Host "$($registry.Name): $($rows.Count) prefixes"
  }
  New-Item -ItemType Directory -Force -Path $local | Out-Null
  Save-Registry (Join-Path $local 'oui.csv') ($all.ToArray())
  Save-Registry (Join-Path $PSScriptRoot 'oui.csv') ($all.ToArray())
  Write-Host "Saved $($all.Count) IEEE prefixes. Restart CoreyNet to reload; rebuild only to embed the registry."
} finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }

param(
    [string]$ProductId = "70ab0229-2863-4d4d-8709-0e9b26621445",
    [string]$Device = "xd"
)

$ErrorActionPreference = "Stop"

$isetool = Join-Path ${env:ProgramFiles(x86)} "Microsoft SDKs\Windows Phone\v8.1\Tools\IsolatedStorageExplorerTool\ISETool.exe"
if (-not (Test-Path $isetool)) {
    Write-Error "ISETool.exe non trovato: installa l'SDK Windows Phone 8.1."
    exit 1
}

$id = $ProductId.Trim('{', '}')
$temp = Join-Path $env:TEMP ("scuolaonline-log-" + [guid]::NewGuid().ToString("N"))
$dest = Join-Path $env:USERPROFILE "Downloads\ScuolaOnLine-log"

New-Item -ItemType Directory -Force -Path $temp | Out-Null
New-Item -ItemType Directory -Force -Path $dest | Out-Null

Write-Host "Scarico lo spazio isolato dell'app $id da $Device..."
& $isetool ts $Device $id $temp
if ($LASTEXITCODE -ne 0) {
    Write-Error "ISETool ha fallito (codice $LASTEXITCODE). L'app e' installata e avviata almeno una volta sull'emulatore/dispositivo?"
    exit $LASTEXITCODE
}

$logs = Get-ChildItem -Path $temp -Recurse -Filter *.log -ErrorAction SilentlyContinue
if (-not $logs) {
    Write-Warning "Nessun file .log trovato nello spazio isolato. Apri il menu Log nell'app e riprova."
    exit 2
}

$logs | Copy-Item -Destination $dest -Force
Remove-Item -Recurse -Force $temp

Write-Host ""
Write-Host ("Copiati {0} file di log in: {1}" -f $logs.Count, $dest)
Get-ChildItem -Path $dest -Filter *.log | Sort-Object LastWriteTime -Descending | Select-Object -First 5 Name, Length, LastWriteTime | Format-Table

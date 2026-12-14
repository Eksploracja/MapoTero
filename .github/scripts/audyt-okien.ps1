# Uruchamiany wyłącznie w zadaniu audytu na maszynie GitHub Actions.
# Każdy test ma własny proces i własne TEMP, żeby nie przejął wyników innego przebiegu.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or !$IsWindows) {
    throw 'Audyt otwiera okna. Wymagany jest runner Windows utrzymywany przez GitHub.'
}

$wyniki = Join-Path $env:RUNNER_TEMP 'wyniki-audytu'
New-Item -ItemType Directory -Path $wyniki | Out-Null
Add-Type -AssemblyName System.Windows.Forms
$ekran = [System.Windows.Forms.Screen]::PrimaryScreen
$grafika = [System.Drawing.Graphics]::FromHwnd([IntPtr]::Zero)
try {
    [ordered]@{
        commit = $env:GITHUB_SHA
        przebieg = $env:GITHUB_RUN_ID
        system = [Environment]::OSVersion.VersionString
        jezyk = (Get-UICulture).Name
        ekran = $ekran.Bounds.ToString()
        obszarRoboczy = $ekran.WorkingArea.ToString()
        dpiProcesuPowerShell = $grafika.DpiX
        symulowaneSkaleUkladu = @(100, 125, 150)
    } | ConvertTo-Json | Set-Content "$wyniki/srodowisko.json"
} finally {
    $grafika.Dispose()
}

$proby = @(
    @{ Katalog='zrzuty'; Flaga='MAPOTERO_ZRZUTY'; Raport='zrzuty/raport.txt'
       Test='AudytZrzutyOkienTesty.ZrzutyIPomiaryOkien' }
    @{ Katalog='uklad'; Flaga='MAPOTERO_AUDYT'; Raport='uklad.txt'
       Test='AudytUkladOkienTesty.UkladOkienPrzySkalowaniu' }
    @{ Katalog='okna_na_ekranie'; Flaga='MAPOTERO_AUDYT_EKRAN'; Raport='okna_na_ekranie.txt'
       Test='AudytOknaNaEkranieTesty.OknaMieszczaSieNaEkranieLaptopa' }
)

$bledy = @()
foreach ($proba in $proby) {
    $nazwa = $proba.Katalog
    $cel = Join-Path $wyniki $nazwa
    $roboczy = Join-Path $env:RUNNER_TEMP "proba-$nazwa"
    New-Item -ItemType Directory -Path $cel, "$roboczy/audyt" | Out-Null
    $poprzedniTemp = $env:TEMP
    $poprzedniTmp = $env:TMP
    try {
        $env:TEMP = $env:TMP = $roboczy
        [Environment]::SetEnvironmentVariable($proba.Flaga, '1')
        $test = 'MapoTero.Tests.' + $proba.Test
        dotnet test MapoTero.Tests/MapoTero.Tests.vbproj -c Release --no-build -m:1 -p:UseSharedCompilation=false `
            --filter "FullyQualifiedName=$test" --results-directory $roboczy --logger 'trx;LogFileName=test.trx' `
            --blame-hang-timeout 5m --blame-hang-dump-type none
        $kod = $LASTEXITCODE
    } finally {
        [Environment]::SetEnvironmentVariable($proba.Flaga, $null)
        $env:TEMP = $poprzedniTemp
        $env:TMP = $poprzedniTmp
    }

    try {
        # Nie publikujemy całego TEMP ani katalogu sesji utworzonego przez test.
        $obrazy = "$roboczy/audyt/$nazwa"
        if (Test-Path $obrazy) {
            Get-ChildItem -LiteralPath $obrazy -File -Filter '*.png' | Copy-Item -Destination $cel
        }
        Copy-Item -LiteralPath "$roboczy/audyt/$($proba.Raport)" -Destination "$cel/raport.txt"
        & "$PSScriptRoot/sprawdz-audyt.ps1" -Katalog $cel -Test $test -Trx "$roboczy/test.trx"
        if ($kod -ne 0) { throw "dotnet test zwrócił kod $kod" }
    } catch {
        $bledy += "$nazwa – $_"
        Write-Warning $bledy[-1]
    }
}
if ($bledy.Count) {
    $bledy | Set-Content "$wyniki/bledy.txt"
    throw 'Niepełny audyt. Sprawdź bledy.txt w artefakcie.'
}

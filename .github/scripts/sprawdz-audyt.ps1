# Kontrola samych plików. Nie uruchamia testów ani okien.
param(
    [Parameter(Mandatory)][string]$Katalog,
    [Parameter(Mandatory)][string]$Test,
    [Parameter(Mandatory)][string]$Trx
)
$ErrorActionPreference = 'Stop'
$raport = Get-Content -LiteralPath "$Katalog/raport.txt" -Raw -Encoding utf8
$pliki = @(Get-ChildItem -LiteralPath $Katalog -File -Filter '*.png' | Sort-Object Name)
if (!$pliki.Count) { throw 'Brak zrzutów PNG.' }
$pliki | ForEach-Object {
    $obraz = [System.Drawing.Image]::FromFile($_.FullName)
    try {
        [pscustomobject]@{ Plik=$_.Name; Szerokosc=$obraz.Width; Wysokosc=$obraz.Height }
    } finally {
        $obraz.Dispose()
    }
} | Export-Csv "$Katalog/spis.csv" -NoTypeInformation -Encoding utf8

[xml]$wynik = Get-Content -LiteralPath $Trx -Raw -Encoding utf8
$testy = @($wynik.TestRun.Results.UnitTestResult)
if ($testy.Count -ne 1 -or $testy[0].testName -ne $Test -or $testy[0].outcome -ne 'Passed') {
    throw "Nie potwierdzono wykonania dokładnie jednego testu $Test."
}
# Niektóre wyjątki DrawToBitmap trafiają tylko do raportu, nawet przy zielonym TRX.
if ($raport -match '(?im)^(?:PRZERWANE:|.*(?:zrzut nieudany:|brak zrzutu:|WYJĄTEK:)|\s*- wyjątek\b)') {
    throw "Raport zawiera błąd wykonania: $($Matches[0])"
}
switch (Split-Path $Katalog -Leaf) {
    'zrzuty' {
        $oczekiwane = [regex]::Matches($raport, '(?m)^### .* plik ([^\r\n]+\.png)') | ForEach-Object { $_.Groups[1].Value }
        if (@($oczekiwane).Count -lt 2 -or $raport -notmatch 'Okno główne najmniejsze') {
            throw 'Brak pełnego opisu okna głównego.'
        }
    }
    'uklad' {
        # 15 formularzy w trzech skalach.
        $oczekiwane = 'Form1_100.png','Form1_125.png','Form1_150.png'
        if ($pliki.Count -lt 45) { throw "Brak części zrzutów układu ($($pliki.Count)/45)." }
    }
    'okna_na_ekranie' {
        # 24 okna pomocnicze, pięć stanów kreatora i okno główne.
        $oczekiwane = 'Form1_100.png','FormKreatorMapy_k4r_100.png'
        if ($pliki.Count -lt 30) { throw "Brak części zrzutów ekranu ($($pliki.Count)/30)." }
    }
    default { throw "Nieznany katalog audytu $Katalog." }
}
foreach ($plik in $oczekiwane) {
    if ($plik -notin $pliki.Name) { throw "Brak zrzutu $plik." }
}
Write-Host "$Test – liczba sprawdzonych zrzutów: $($pliki.Count)."

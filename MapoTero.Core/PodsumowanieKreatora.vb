'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.IO

#Region "Opis celu kreatora"

''' <summary>Szczegóły wybranego celu wyświetlane w kroku 1 obok kart wyboru.</summary>
Public NotInheritable Class OpisCeluMapy
    Public Property Tytul As String = ""
    Public Property Podsumowanie As String = ""
    Public Property Formaty As String = ""
    Public Property Aplikacje As String = ""
    Public Property Mozliwosci As String = ""
    Public Property Wskazowka As String = ""
End Class

#End Region

''' <summary>
''' Krok 4 i generowanie w szybkim kreatorze mapy: nazwy plików i folderów, siatka pobierania, sprawdzenie obszaru przed
''' generowaniem, opisy szacunku, formatu i wyniku.
''' </summary>
Public Module PodsumowanieKreatora

    ''' <summary>Zwraca czytelne zestawienie formatów, aplikacji i możliwości dla wybranego celu kreatora.</summary>
    Public Function OpisCeluKreatora(cel As CelMapy) As OpisCeluMapy
        Select Case cel
            Case CelMapy.TelefonTablet
                Return New OpisCeluMapy With {
                    .Tytul = "Mapa offline na telefon lub tablet",
                    .Podsumowanie = "Kreator przygotuje kafelkową mapę gotową do użycia w terenie bez dostępu do internetu.",
                    .Formaty = "MBTiles (zalecany, ze skalami) albo SQLiteDB (np. dla OsmAnd).",
                    .Aplikacje = "Locus Map, OsmAnd, OruxMaps, QField.",
                    .Mozliwosci = "Wiele skal przy oddalaniu i przybliżaniu, opcjonalna ortofotomapa oraz bezpośrednie przesłanie na telefon przez Wi-Fi i kod QR.",
                    .Wskazowka = "Wybierz ten wariant na wycieczkę pieszą, rowerową lub do nawigacji terenowej na smartfonie."
                }
            Case CelMapy.OdbiornikGarmin
                Return New OpisCeluMapy With {
                    .Tytul = "Mapa dla odbiornika lub zegarka Garmin",
                    .Podsumowanie = "Ustawienia są dopasowane do wymagań pamięciowych urządzeń Garmin oraz czytelności na małym ekranie.",
                    .Formaty = "Garmin KMZ (Custom Maps) albo Garmin JNX (BirdsEye).",
                    .Aplikacje = "GPSMAP, eTrex, Montana, Edge, Fenix, Epix i BaseCamp.",
                    .Mozliwosci = "Kontrola limitu kafli KMZ i podziału na tomy, kolejność wyświetlania (DrawOrder), wieloskalowe JNX oraz profil korekty MIP.",
                    .Wskazowka = "KMZ działa od razu w większości urządzeń przy mniejszych obszarach. JNX sprawdza się przy dużych mapach i kilku skalach."
                }
            Case CelMapy.WydrukKomputer
                Return New OpisCeluMapy With {
                    .Tytul = "Wydruk, obraz graficzny albo atlas PDF",
                    .Podsumowanie = "Powstanie pojedynczy arkusz w wysokiej rozdzielczości albo wielostronicowy atlas gotowy do druku.",
                    .Formaty = "Obraz JPEG, PNG, GeoTIFF (.tif) lub wielostronicowy Atlas PDF.",
                    .Aplikacje = "Drukarka domowa i ploter, przeglądarka PDF, programy graficzne.",
                    .Mozliwosci = "Automatyczny dobór rozmiaru papieru (A5–A0) i skali wydruku oraz konfiguracja siatki stron i nakładek w oknie Atlasu.",
                    .Wskazowka = "Wybierz wariant pojedynczego obrazu dla plakatu lub jednej karty A4/A3, a Atlas PDF do podzielenia większego terenu na strony."
                }
            Case CelMapy.ProjektCadGis
                Return New OpisCeluMapy With {
                    .Tytul = "Podkład georeferencyjny do GIS lub Avenza Maps",
                    .Podsumowanie = "Kreator wygeneruje mapę w polskim układzie państwowym albo lekką piramidę kafli do analiz przestrzennych.",
                    .Formaty = "Kafelkowany GeoTIFF w PL-1992 (EPSG:2180) albo piramida MBTiles.",
                    .Aplikacje = "QGIS, ArcGIS, Avenza Maps, QField.",
                    .Mozliwosci = "Wewnętrzne piramidy zmniejszeń w GeoTIFF dla błyskawicznego wczytywania oraz obsługa masek tras GPX/KML/GPKG.",
                    .Wskazowka = "Dla Avenza Maps i QGIS najlepszy jest GeoTIFF w PL-1992. MBTiles przyda się przy dużych obszarach do szybkiego przeglądania."
                }
            Case Else
                Return New OpisCeluMapy With {
                    .Tytul = "Podkład rastrowy do projektu CAD",
                    .Podsumowanie = "Powstanie gotowy pakiet plików z osadzonym obrazem we właściwej skali i układzie geodezyjnym.",
                    .Formaty = "Rysunek DXF + skrypt SCR (opcjonalnie LISP) + raster JPG/PNG/TIFF z georeferencją i plikiem .prj.",
                    .Aplikacje = "AutoCAD, ZWCAD, BricsCAD, GstarCAD.",
                    .Mozliwosci = "Automatyczny dobór strefy PL-2000 (lub PL-1992), kwadratowe piksele pod polecenie -IMAGE oraz bezpieczna podmiana całego pakietu.",
                    .Wskazowka = "Otwórz wygenerowany plik DXF w programie CAD albo wklej podkład do istniejącego rysunku poleceniem PASTEORIG."
                }
        End Select
    End Function

#Region "Pliki i foldery"

    ''' <summary>Nazwa bez znaków niedozwolonych w nazwie pliku, spacje zamienione na podkreślenia (pusta - „mapa”).</summary>
    Public Function OczyscNazwePliku(nazwa As String) As String
        If String.IsNullOrWhiteSpace(nazwa) Then Return "mapa"
        Dim niedozwolone = Path.GetInvalidFileNameChars()
        Dim czyste = New String(nazwa.Trim().Select(Function(c) If(c = " "c, "_"c, c)).Where(Function(c) Not niedozwolone.Contains(c)).ToArray())
        Return If(String.IsNullOrWhiteSpace(czyste), "mapa", czyste)
    End Function

    ''' <summary>
    ''' Nazwa pliku z miejsca, stylu i daty, np. „Mapa_Zakopane_piesza_gory_2026-11-21” (dawniej bez miejsca powstawało
    ''' „Mapa_Mapa_…”). <paramref name="nazwaMiejsca"/> - nazwa trasy albo miejscowości; Nothing - nazwa bez miejsca.
    ''' </summary>
    Public Function ProponowanaNazwaPliku(nazwaMiejsca As String, idSzablonu As String, data As DateTime) As String
        Dim czesci As New List(Of String) From {"Mapa"}
        If nazwaMiejsca IsNot Nothing Then czesci.Add(OczyscNazwePliku(nazwaMiejsca))
        czesci.Add(If(String.IsNullOrEmpty(idSzablonu), "kreator", idSzablonu))
        czesci.Add(data.ToString("yyyy-MM-dd", Globalization.CultureInfo.InvariantCulture))
        Return String.Join("_", czesci)
    End Function

    ''' <summary>
    ''' Dopasowuje ścieżkę wybraną przez użytkownika do nowego rozszerzenia: zamienia znane rozszerzenie mapy
    ''' albo dopisuje nowe, nie ucinając kropek w samej nazwie (np. „Moja.Mapa.2026” → „Moja.Mapa.2026.mbtiles”).
    ''' </summary>
    Public Function DopasujRozszerzenieSciezki(sciezka As String, rozszerzenie As String) As String
        If String.IsNullOrWhiteSpace(sciezka) OrElse String.IsNullOrWhiteSpace(rozszerzenie) Then Return sciezka
        Dim czyste = sciezka.Trim()
        If Not rozszerzenie.StartsWith("."c) Then rozszerzenie = "." & rozszerzenie
        If czyste.EndsWith(rozszerzenie, StringComparison.OrdinalIgnoreCase) Then Return czyste
        Dim znane As String() = {".mbtiles", ".sqlitedb", ".kmz", ".jnx", ".tif", ".tiff", ".jpg", ".jpeg", ".png", ".dxf", ".gpkg", ".tar"}
        Dim obecne = Path.GetExtension(czyste)
        If znane.Any(Function(e) String.Equals(e, obecne, StringComparison.OrdinalIgnoreCase)) Then
            Return Path.ChangeExtension(czyste, rozszerzenie)
        End If
        Return czyste & rozszerzenie
    End Function

    ''' <summary>
    ''' Ścieżka, pod którą nie ma jeszcze mapy (dopisuje _2, _3…), żeby nie nadpisać poprzedniej.
    ''' <paramref name="istnieje"/> - czy pod ścieżką jest już mapa (plik, folder albo tomy KMZ).
    ''' </summary>
    Public Function UnikalnaSciezka(sciezka As String, istnieje As Func(Of String, Boolean)) As String
        If Not istnieje(sciezka) Then Return sciezka
        Dim folder = Path.GetDirectoryName(sciezka)
        Dim nazwa = Path.GetFileNameWithoutExtension(sciezka)
        Dim ext = Path.GetExtension(sciezka)
        For i = 2 To Integer.MaxValue
            Dim kandydat = Path.Combine(folder, $"{nazwa}_{i}{ext}")
            If Not istnieje(kandydat) Then Return kandydat
        Next
        Throw New IOException("Nie udało się znaleźć wolnej nazwy mapy.")
    End Function

    ''' <summary>
    ''' Nazwa folderu segmentów sesji kreatora: „Kreator_” + nazwa mapy + czas z milisekundami (każde generowanie osobno).
    ''' Końcową datę z nazwy pliku („_2026-11-29” albo „_2026-11-29_2”) pomija, bo czas ją zawiera - dawniej
    ''' powstawało „…_2026-11-29_2_20261129_230026_218”.
    ''' </summary>
    Public Function NazwaFolderuSesji(plikDocelowy As String, czas As DateTime) As String
        Dim nazwa = Text.RegularExpressions.Regex.Replace(Path.GetFileNameWithoutExtension(plikDocelowy), "_\d{4}-\d{2}-\d{2}(_\d+)?$", "")
        Return "Kreator_" & OczyscNazwePliku(nazwa) & "_" &
               czas.ToString("yyyyMMdd_HHmmss_fff", Globalization.CultureInfo.InvariantCulture)
    End Function

    ''' <summary>
    ''' Folder sesji stopnia skali o numerze <paramref name="indeks"/>: najdokładniejszy w folderze sesji, pozostałe obok
    ''' (_skala2, _skala3…). Ścieżki kończą się ukośnikiem.
    ''' </summary>
    Public Function FolderStopnia(folderSesji As String, indeks As Integer) As String
        If indeks = 0 Then Return folderSesji
        Return folderSesji.TrimEnd("\"c) & "_skala" & (indeks + 1) & "\"
    End Function

#End Region

#Region "Sprawdzenie przed generowaniem"

    ''' <summary>Siatka pobierania kreatora: bok segmentu dobrany do małego obszaru bez zmiany piksela.</summary>
    Public Function SiatkaKreatora(zasieg As Zasieg, piksel As Double) As Siatka
        Return New Siatka(zasieg, piksel, ZarzadcaSzablonow.BokSegmentuKreatora(zasieg, piksel))
    End Function

    ''' <summary>Powód, dla którego z siatki nie powstanie mapa („obszar jest zbyt duży” albo opis błędu siatki); Nothing - siatka dobra.</summary>
    Public Function BladSiatki(siatka As Siatka) As String
        If siatka.Poprawna AndAlso Not siatka.ZbytDuza Then Return Nothing
        Return If(siatka.ZbytDuza, "obszar jest zbyt duży", siatka.PowodNiepoprawnosci)
    End Function

    ''' <summary>Miejsce potrzebne na dysku: segmenty sesji i plik wynikowy zajmują razem ok. 2 razy szacowany rozmiar pliku.</summary>
    Public Function PotrzebneMiejsceBajty(szacunek As SzacunekKreatora) As Long
        Return CLng(szacunek.SzacowanyRozmiarMbMax * 2.0 * 1024 * 1024)
    End Function

    ''' <summary>Pytanie przed pobraniem dużego obszaru - te same progi i ten sam format, co szacunek w kroku 4.</summary>
    Public Function PytanieDuzyObszar(szacunek As SzacunekKreatora) As String
        Return szacunek.Ostrzezenie & vbCrLf & vbCrLf &
               $"Segmenty: {szacunek.LiczbaSegmentow:N0}, plik ok. {szacunek.SformatowanyPrzedzialRozmiaru()}, czas ok. {szacunek.SformatowanyCzas()}." & vbCrLf & vbCrLf &
               "Czy mimo to rozpocząć pobieranie?"
    End Function

    ''' <summary>
    ''' Stan, w którym kreator nie zapisuje mapy po pobraniu (Nothing - zapisuje). Bez żadnego segmentu nie ma czego zapisać.
    ''' Cudzą lub wcześniejszą mapę chroni zapis tylko kompletnej, ale własny wynik z brakami tej samej sesji
    ''' (<paramref name="plikZBrakami"/>) ponowienie zastępuje uzupełnioną mapą (dawniej zostawał stary plik z większymi brakami).
    ''' </summary>
    Public Function PowodWstrzymaniaZapisu(wszystkie As Integer, nieudane As Integer, istniejeWynik As Boolean,
                                           plikDocelowy As String, plikZBrakami As String) As String
        If wszystkie <= nieudane Then Return "Nie pobrano danych mapy."
        Dim chroniony = istniejeWynik AndAlso Not String.Equals(plikDocelowy, plikZBrakami, StringComparison.OrdinalIgnoreCase)
        If nieudane > 0 AndAlso chroniony Then Return "Zachowano poprzednią mapę."
        Return Nothing
    End Function

    ''' <summary>Liczba poprawnie pobranych segmentów.</summary>
    Public Function IlePobrano(wszystkie As Integer, nieudane As Integer) As Integer
        If wszystkie <= 0 Then Return 0
        Return Math.Max(0, wszystkie - Math.Max(0, nieudane))
    End Function

    ''' <summary>Procent ukończenia według rzeczywiście pobranych segmentów (0–100), bez zaliczania błędów jako postępu.</summary>
    Public Function ProcentPobranych(wszystkie As Integer, nieudane As Integer) As Integer
        If wszystkie <= 0 Then Return 0
        Return Math.Max(0, Math.Min(100, CInt(IlePobrano(wszystkie, nieudane) * 100L \ wszystkie)))
    End Function

    ''' <summary>
    ''' Czy błąd pierwszego nieudanego segmentu rokuje poprawę przy automatycznym ponowieniu (przekroczenie czasu,
    ''' przeciążenie HTTP 429/502/503/504, chwilowy problem sieci). Błędy konfiguracji (HTTP 400/401/403/404,
    ''' odrzucony układ współrzędnych) przy kolejnej próbie powtórzą się tak samo.
    ''' </summary>
    Public Function CzyBladRokujePonowienie(opisBledu As String) As Boolean
        If String.IsNullOrWhiteSpace(opisBledu) Then Return True
        Dim tekst = opisBledu.Trim()
        Dim stale As String() = {
            "HTTP 400", "HTTP 401", "HTTP 403", "HTTP 404", "HTTP 405", "HTTP 410",
            "invalidcrs", "invalidsrs", "invalid crs", "invalid srs",
            "crs not supported", "srs not supported", "unsupported crs", "unsupported srs",
            "invalidlayer", "layer not defined",
            "brak obsługi układu", "odrzucić układ",
            "nie wybrano żadnej warstwy", "niepoprawny adres"
        }
        For Each wzor In stale
            If tekst.IndexOf(wzor, StringComparison.OrdinalIgnoreCase) >= 0 Then Return False
        Next
        Return True
    End Function

    ''' <summary>Czytelny opis braków jednej skali: np. „1:10 000: brakuje 12 z 64”.</summary>
    Public Function FormatujBrakSkali(nazwa As String, nieudane As Integer, wszystkie As Integer) As String
        Return $"{nazwa}: brakuje {Math.Max(0, nieudane):N0} z {Math.Max(0, wszystkie):N0}"
    End Function

    ''' <summary>
    ''' Zbiorczy opis liczby pobranych i brakujących segmentów oraz porównanie z poprzednim podejściem,
    ''' aby użytkownik od razu widział, czy ponowne pobieranie albo automat przyniosły poprawę.
    ''' </summary>
    Public Function OpisBrakowSegmentow(wszystkie As Integer, nieudane As Integer,
                                         Optional poprzednieBraki As Integer? = Nothing,
                                         Optional brakujaceSkale As IEnumerable(Of String) = Nothing,
                                         Optional uzupelnilAutomat As Boolean = False) As String
        If wszystkie <= 0 Then Return ""
        If nieudane <= 0 Then
            If poprzednieBraki.HasValue AndAlso poprzednieBraki.Value > 0 Then
                Dim naglowek = If(uzupelnilAutomat,
                                  "Automat uzupełnił wszystkie brakujące segmenty",
                                  "Ponowne pobieranie uzupełniło wszystkie brakujące segmenty")
                Return $"{naglowek} (+{poprzednieBraki.Value:N0}, komplet {wszystkie:N0}/{wszystkie:N0})."
            End If
            Return $"Pobrano wszystkie segmenty ({wszystkie:N0}/{wszystkie:N0})."
        End If

        Dim pobrano = IlePobrano(wszystkie, nieudane)
        Dim wynik = $"Pobrano {pobrano:N0} z {wszystkie:N0} segmentów (brakuje {nieudane:N0})"
        If poprzednieBraki.HasValue Then
            Dim poprawa = poprzednieBraki.Value - nieudane
            If poprawa > 0 Then
                wynik &= If(uzupelnilAutomat,
                            $" · automat uzupełnił +{poprawa:N0} (z {poprzednieBraki.Value:N0} brakujących)",
                            $" · w tej próbie uzupełniono +{poprawa:N0} (poprzednio brakowało {poprzednieBraki.Value:N0})")
            ElseIf poprawa = 0 Then
                wynik &= If(uzupelnilAutomat,
                            " · automat nie zmniejszył liczby braków",
                            " · ponowne pobieranie bez poprawy")
            Else
                wynik &= $" · poprzednio brakowało {poprzednieBraki.Value:N0}"
            End If
        End If

        If brakujaceSkale IsNot Nothing Then
            Dim lista = brakujaceSkale.Where(Function(s) Not String.IsNullOrWhiteSpace(s)).ToList()
            If lista.Count > 0 Then
                wynik &= ". " & String.Join(", ", lista)
            End If
        End If
        Return wynik & "."
    End Function

    ''' <summary>Skraca pierwszą przyczynę błędu do czytelnego komunikatu widocznego w oknie postępu.</summary>
    Public Function SkrotPrzyczynyBledu(przyczyna As String, Optional maksZnakow As Integer = 150) As String
        If String.IsNullOrWhiteSpace(przyczyna) Then Return ""
        Dim pojedynczaLinia = String.Join(" ", przyczyna.Split({" "c, vbTab, vbCr, vbLf}, StringSplitOptions.RemoveEmptyEntries))
        If pojedynczaLinia.Length <= maksZnakow OrElse maksZnakow < 4 Then Return pojedynczaLinia
        Return pojedynczaLinia.Substring(0, maksZnakow - 1).TrimEnd() & "…"
    End Function

#End Region

#Region "Opisy kroku 4 i wyniku"

    ''' <summary>Opis liczby segmentów do pobrania; <paramref name="liczbaSkal"/> &gt; 0 - mapa wieloskalowa.</summary>
    Public Function OpisPobierania(szacunek As SzacunekKreatora, liczbaSkal As Integer) As String
        Dim segmenty = $"{szacunek.LiczbaSegmentow:N0} {ZarzadcaSzablonow.Odmiana(szacunek.LiczbaSegmentow, "segment", "segmenty", "segmentów")}"
        If liczbaSkal > 0 Then Return $"Pobieranie: {segmenty} w {liczbaSkal} {ZarzadcaSzablonow.Odmiana(liczbaSkal, "skali", "skalach", "skalach")}"
        If szacunek.CzyKorytarz Then Return $"Korytarz trasy: {segmenty} (oszczędność {szacunek.OszczednoscProcent}% względem prostokąta)"
        Return $"Segmenty do pobrania: {szacunek.SiatkaKolumny} × {szacunek.SiatkaWiersze}"
    End Function

    ''' <summary>Opis formatu wyniku, np. „Format: MBTiles wieloskalowy, powiększenia 8-16”.</summary>
    Public Function OpisFormatu(format As RodzajEksportu, wieloskalowa As Boolean, poziomMin As Integer, poziomMax As Integer) As String
        Return "Format: " & ZarzadcaSzablonow.NazwaFormatu(format) & If(wieloskalowa, " wieloskalowy", "") &
               If(ZarzadcaSzablonow.CzyFormatWielopoziomowy(format), $", powiększenia {poziomMin}-{poziomMax}", ", jeden poziom szczegółowości")
    End Function

    ''' <summary>
    ''' Zaokrągla zasięg w górę i w prawo do całkowitej liczby pikseli o zadanym rozmiarze, aby piksele podkładu CAD
    ''' były dokładnie kwadratowe (wymóg skryptów SCR / LISP polecenia -IMAGE).
    ''' </summary>
    Public Function ZasiegKwadratowychPikseli(zasieg As Zasieg, piksel As Double) As Zasieg
        If Not zasieg.Poprawny OrElse piksel <= 0 Then Return zasieg
        Dim szerPx = Math.Max(1L, CLng(Math.Ceiling(zasieg.Szerokosc / piksel - 0.000000001)))
        Dim wysPx = Math.Max(1L, CLng(Math.Ceiling(zasieg.Wysokosc / piksel - 0.000000001)))
        Return New Zasieg(zasieg.XDol, zasieg.YLewy, zasieg.XDol + wysPx * piksel, zasieg.YLewy + szerPx * piksel)
    End Function

    ''' <summary>Opis plików wynikowych dla celu Projekt CAD.</summary>
    Public Function OpisFormatuCad(formatRastra As FormatArkusza, zLisp As Boolean) As String
        Dim plikiCad = "Pliki: .dxf, .scr" & If(zLisp, ", .lsp", "")
        Select Case formatRastra
            Case FormatArkusza.Jpeg
                Return plikiCad & " + raster .jpg (.jpgw, .prj)"
            Case FormatArkusza.Png
                Return plikiCad & " + raster .png (.pngw, .prj)"
            Case Else
                Return plikiCad & " + raster .tif (.tfw, .prj)"
        End Select
    End Function

    ''' <summary>Krótka wskazówka otwarcia lub wstawienia projektu CAD po wygenerowaniu w kreatorze.</summary>
    Public Function WskazowkaCad(plikDxf As String, zLisp As Boolean) As String
        Dim nazwaDxf = Path.GetFileName(plikDxf)
        Dim nazwaScr = Path.GetFileName(Path.ChangeExtension(plikDxf, ".scr"))
        Dim nazwaLsp = Path.GetFileName(Path.ChangeExtension(plikDxf, ".lsp"))
        Return "Otwórz " & nazwaDxf & " w programie CAD (do istniejącego rysunku wklej przez PASTEORIG), albo uruchom _SCRIPT dla " &
               nazwaScr & If(zLisp, " lub APPLOAD dla " & nazwaLsp, "") & "."
    End Function

    ''' <summary>Opis piksela obok pola: skala wydruku o tej samej rozdzielczości i szczegółowość.</summary>
    Public Function CzyPokazacSkaleWydruku(cel As CelMapy, czyAtlas As Boolean) As Boolean
        Return cel = CelMapy.WydrukKomputer AndAlso Not czyAtlas
    End Function

    Public Function OpisSkaliWydruku(piksel As Double) As String
        Return $"ok. 1:{ZarzadcaSzablonow.SkalaWydruku(piksel):N0} przy 254 dpi"
    End Function

    Public Function OpisPiksela(piksel As Double, pokazSkaleWydruku As Boolean) As String
        Dim skala = If(pokazSkaleWydruku, " · " & OpisSkaliWydruku(piksel), "")
        Return "m/px" & skala & " · " & ZarzadcaSzablonow.OpisSzczegolowosci(piksel)
    End Function

    ''' <summary>
    ''' Piksel podpowiadany, gdy wybrany jest dokładniejszy niż dane warstw (mniejszy nie doda szczegółów, a powiększy
    ''' plik); 0 - piksel jest w porządku.
    ''' </summary>
    Public Function PikselZalecany(zestaw As ZestawWarstw, piksel As Double) As Double
        Dim najmniejszy = ZarzadcaSzablonow.NajmniejszyPrzydatnyPiksel(zestaw)
        If najmniejszy > 0 AndAlso piksel < najmniejszy - 0.0001 Then Return najmniejszy * 2
        Return 0
    End Function

    ''' <summary>
    ''' Zakres powiększeń kroku 4: z planu skal mapy wieloskalowej (Nothing - mapa jednoskalowa), inaczej zalecany dla
    ''' piksela i wymiarów mapy. Nothing - zostaje zakres ustawiony przez użytkownika.
    ''' </summary>
    Public Function ZakresPowiekszen(plan As IList(Of PlanStopnia), piksel As Double, szerokoscGeo As Double, wlasnyZakres As Boolean,
                                    Optional krotszyBokMetry As Double = 0) As Tuple(Of Integer, Integer)
        If plan IsNot Nothing AndAlso plan.Count > 0 Then Return Tuple.Create(plan.Min(Function(ps) ps.PoziomMin), plan.Max(Function(ps) ps.PoziomMax))
        If wlasnyZakres Then Return Nothing
        Return ZarzadcaSzablonow.ZalecanyZakresPowiekszen(piksel, szerokoscGeo, krotszyBokMetry)
    End Function

    ''' <summary>Podpowiedź pola „Mapa wieloskalowa”: piksel i powiększenia każdej skali planu.</summary>
    Public Function OpisPlanu(plan As IEnumerable(Of PlanStopnia)) As String
        Return String.Join(vbCrLf, plan.Select(Function(ps) $"{ps.Stopien.Opis}: piksel {ps.Piksel:0.##} m, powiększenia {ps.PoziomMin}-{ps.PoziomMax}"))
    End Function

    ''' <summary>Tekst pola „Ortofotomapa przy zbliżeniu” z powiększeniami, które dostaną ortofotomapę.</summary>
    Public Function OpisOrtofotomapy(planOrtofotomapy As PlanStopnia) As String
        Dim tekst = "Ortofotomapa przy zbliżeniu"
        If planOrtofotomapy Is Nothing Then Return tekst
        If planOrtofotomapy.PoziomMin = planOrtofotomapy.PoziomMax Then Return tekst & $" (zoom {planOrtofotomapy.PoziomMin})"
        Return tekst & $" (zoom {planOrtofotomapy.PoziomMin}-{planOrtofotomapy.PoziomMax})"
    End Function

    ''' <summary>Rozmiar pliku mapy w MB (od 1 MB) albo KB (najmniej 1 KB).</summary>
    Public Function OpisRozmiaru(bajty As Long) As String
        If bajty >= 1024 * 1024 Then Return $"{bajty / (1024.0 * 1024.0):0.0} MB"
        Return $"{Math.Max(1, bajty / 1024.0):0} KB"
    End Function

    ''' <summary>Skale gotowej mapy wieloskalowej pod nazwą pliku, np. „Skale: 3 · Powiększenia: 8–16”.</summary>
    Public Function OpisSkalWyniku(plan As IList(Of PlanStopnia)) As String
        Return $"Skale: {plan.Count} · Powiększenia: {plan.Min(Function(ps) ps.PoziomMin)}–{plan.Max(Function(ps) ps.PoziomMax)}"
    End Function

    ''' <summary>Wykaz skal gotowej mapy w podpowiedzi, po jednej w wierszu: „1:25 000 (14–16)”.</summary>
    Public Function WykazSkalWyniku(plan As IEnumerable(Of PlanStopnia)) As String
        Return String.Join(vbCrLf, plan.Select(Function(ps) $"{ps.Stopien.Opis} ({ps.PoziomMin}–{ps.PoziomMax})"))
    End Function

#End Region

    ''' <summary>Pliki, które może zastąpić zapis projektu CAD kreatora w wybranym formacie.</summary>
    Public Function PlikiPakietuCad(plikDxf As String, format As FormatArkusza, zLisp As Boolean) As String()
        Dim rozszerzenie = ZapisRastra.Rozszerzenie(format)
        Dim pliki As New List(Of String) From {plikDxf, Path.ChangeExtension(plikDxf, ".scr"),
            Path.ChangeExtension(plikDxf, "." & rozszerzenie),
            Path.ChangeExtension(plikDxf, "." & Georeferencja.RozszerzenieWorldFile(rozszerzenie)),
            Path.ChangeExtension(plikDxf, ".prj")}
        If format = FormatArkusza.GeoTiff Then pliki.Add(Path.ChangeExtension(plikDxf, ".tfw"))
        If zLisp Then pliki.Add(Path.ChangeExtension(plikDxf, ".lsp"))
        Return pliki.ToArray()
    End Function

End Module

'Copyright (C) <2015>  pajakt

'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.

'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Collections.Concurrent
Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core

''' <summary>Parametry jednego pobierania segmentów mapy z serwera WMS.</summary>
Public Class ZadaniePobierania
    ''' <summary>Opcjonalna kontrola podkładu, współdzielona podczas ponawiania pobierania.</summary>
    Public Property KontrolaPodkladu As KontrolaPokryciaPodkladu

    Public Property AdresSerwera As String = ""
    Public Property Warstwy As New List(Of String)
    ''' <summary>Krycie kolejnych warstw (procent); brak wartości - warstwa w pełni kryjąca.</summary>
    Public Property Krycia As New List(Of Integer)
    Public Property TrybyMieszania As String = ""
    ''' <summary>Adresy serwerów WMS / usług WMTS kolejnych warstw; brak wartości - AdresSerwera.</summary>
    Public Property Adresy As New List(Of String)
    ''' <summary>Nazwy zbiorów map kolejnych warstw (indeksy w <see cref="ZrodlaMap"/>).</summary>
    Public Property Zbiory As New List(Of String)
    ''' <summary>Odczytane zbiory map sesji (np. metadane XYZ/TMS: zakres powiększeń, nakładka, subdomeny, odstęp zapytań).</summary>
    Public Property ZrodlaMap As New Dictionary(Of String, PlikWarstw)(StringComparer.OrdinalIgnoreCase)
    Public Property Uklad As UkladWspolrzednych = UkladWspolrzednych.PL1992
    Public Property Siatka As Siatka
    Public Property Format As String = "jpeg"
    Public Property Prefiks As String = "_"
    Public Property Numeracja As StylNumeracji = StylNumeracji.WierszKolumna
    ''' <summary>Folder segmentów (zakończony "\").</summary>
    Public Property Folder As String = ""
    Public Property ZamienOsie As Boolean
    Public Property IloscProb As Integer = 3
    Public Property PrzerwaSekundy As Integer = 5
    Public Property LiczbaWatkow As Integer = 4
    ''' <summary>Limit czasu oczekiwania na odpowiedź serwera [s].</summary>
    Public Property LimitCzasuSekundy As Integer = 60
    ''' <summary>WMTS: pozostawienie pobranych kafli w folderze sesji po pobraniu wszystkich segmentów.</summary>
    Public Property ZachowajKafleWmts As Boolean
    ''' <summary>WMTS: jakość JPEG segmentów składanych z kafli.</summary>
    Public Property JakoscJpegWmts As Integer = 90
    Public Property Georeferencja As New OpcjeGeoreferencji()
    Public Property TrekBuddy As Boolean
    ''' <summary>Dopisek do nazwy paczki TrekBuddy / Locus Map.</summary>
    Public Property NazwaTrekBuddy As String = ""
    ''' <summary>Przezroczyste tło segmentów PNG / GIF (parametr TRANSPARENT=TRUE zapytań WMS).</summary>
    Public Property Przezroczystosc As Boolean
    ''' <summary>Ponawia próbę pobrania segmentu, jeśli serwer zwrócił czysto biały kadr (zalecane dla ortofotomapy i cieniowania NMT).</summary>
    Public Property PonawiajBialeSegmenty As Boolean = True
    ''' <summary>Obszar wzdłuż trasy: pobierane są tylko segmenty przecinające korytarz; Nothing - cały prostokąt.</summary>
    Public Property Korytarz As Korytarz
    ''' <summary>Opcjonalny filtr pomijający wybrane segmenty siatki (wiersz, kolumna od 1).</summary>
    Public Property PominSegment As Func(Of Integer, Integer, Boolean)
    ''' <summary>Wspólny plan segmentów obszaru (omija iterację po polach poza obrysem i pilnuje zgodności sesji).</summary>
    Public Property PlanObszaru As PlanSegmentowObszaru
    ''' <summary>
    ''' Odświeżenie mapy: wszystkie segmenty pobierane są ponownie (istniejący plik zastępowany jest dopiero po
    ''' udanym pobraniu nowego), a kafle WMTS zachowane w folderze sesji - usuwane przed pobieraniem.
    ''' </summary>
    Public Property Odswiez As Boolean
    ''' <summary>Pobieranie segmentów bez weryfikacji certyfikatu SSL (dla serwerów dodanych z opcją ignorowania błędów SSL).</summary>
    Public Property IgnorujSsl As Boolean
    ''' <summary>Po ilu sekundach buforowany na dysku kafel sprawdza na serwerze aktualizację przez ETag / Last-Modified (domyślnie 15 min).</summary>
    Public Property WiekWalidacjiCacheSekundy As Integer = 900

    ''' <summary>Ogranicza zapytanie przy ponawianiu: nie nadpisuje pliku koordynaty.txt (przydatne dla sondy 1 segmentu i automatycznego uzupełniania).</summary>
    Public Property PomijajZapisKoordynatow As Boolean
    Public Property ZapisujStanSegmentow As Boolean
    ''' <summary>
    ''' Przerwy [s] przed kolejnymi rundami ponawiania segmentów, w których podkład lub cieniowanie wróciło puste
    ''' (<see cref="PustaWarstwa"/>); rundy odbywają się po głównym pobieraniu. Pusta tablica - bez rund.
    ''' </summary>
    Public Property PrzerwyPonowienPustych As Integer() = CType(PustaWarstwa.DomyslnePrzerwySekundy.Clone(), Integer())

    Public ReadOnly Property Rozszerzenie As String
        Get
            Return Wms.RozszerzeniePliku(Format)
        End Get
    End Property

    Friend Function ZnajdzZrodlo(indeks As Integer, adres As String) As PlikWarstw
        If ZrodlaMap Is Nothing OrElse ZrodlaMap.Count = 0 Then Return Nothing
        If indeks >= 0 AndAlso indeks < Zbiory.Count AndAlso Not String.IsNullOrEmpty(Zbiory(indeks)) Then
            Dim zb As PlikWarstw = Nothing
            If ZrodlaMap.TryGetValue(Zbiory(indeks), zb) AndAlso zb IsNot Nothing Then Return zb
        End If
        If Not String.IsNullOrEmpty(adres) Then
            For Each zb In ZrodlaMap.Values
                If zb IsNot Nothing AndAlso String.Equals(zb.Adres, adres, StringComparison.OrdinalIgnoreCase) Then Return zb
            Next
        End If
        Return Nothing
    End Function

    ''' <summary>Warstwy z kryciem, adresem serwera i typem źródła.</summary>
    Public Function WybranyZestaw() As ZestawWarstw
        Dim z As New ZestawWarstw()
        Dim tryby = ZestawWarstw.TrybyMieszaniaZTekstu(TrybyMieszania, Warstwy.Count)
        For i = 0 To Warstwy.Count - 1
            Dim adres As String = If(i < Adresy.Count AndAlso Not String.IsNullOrEmpty(Adresy(i)), Adresy(i), AdresSerwera)
            Dim zbior As String = If(i < Zbiory.Count, Zbiory(i), "")
            Dim src = ZnajdzZrodlo(i, adres)
            Dim typZrodla As TypUslugiMapowej = If(src IsNot Nothing, src.EfektywnyTyp, TypUslugiMapowej.Nieznana)
            Dim nakladka As Boolean = If(src IsNot Nothing, src.OpcjeKafli(Warstwy(i)).Nakladka, False)
            Dim bezSsl As Boolean = IgnorujSsl OrElse If(src IsNot Nothing, src.IgnorujSsl, False)
            z.Dodaj(Warstwy(i), If(i < Krycia.Count, Krycia(i), ZestawWarstw.PelneKrycie), adres, zbior, 0, typZrodla, nakladka, False, bezSsl, tryby(i))
        Next
        Return z
    End Function
End Class

''' <summary>Stan pobierania przekazywany do okna programu.</summary>
Public Class PostepPobierania
    Public Property Pobrane As Integer
    Public Property Wszystkie As Integer
    Public Property Proba As Integer
    Public Property Segment As String = ""
    ''' <summary>Komunikat dla użytkownika (np. o oczekiwaniu na kolejną próbę); pusty - bez zmian.</summary>
    Public Property Komunikat As String = ""
    ''' <summary>Raport z rund ponawiania segmentów z pustą warstwą (Pobrane/Wszystkie liczą tylko te segmenty).</summary>
    Public Property PonawianiePustych As Boolean
End Class

''' <summary>Wynik pobierania.</summary>
Public Class WynikPobierania
    Public Property Wszystkie As Integer
    ''' <summary>Liczba segmentów, których nie udało się pobrać (wykaz w error.txt).</summary>
    Public Property Nieudane As Integer
    Public Property PierwszyBlad As String = ""
    Public Property StanSegmentow As StanSegmentowSesji
    Public Property Przerwano As Boolean
    ''' <summary>Czy zestaw ma warstwę uzupełniającą (tryb „Tylko w lukach”) pod inną warstwą.</summary>
    Public Property MaUzupelnienie As Boolean
    ''' <summary>Liczba segmentów, dla których pobrano warstwę uzupełniającą (warstwa nad nią miała luki).</summary>
    Public Property Uzupelnione As Integer
    ''' <summary>Segmenty, w których podkład lub cieniowanie pozostało puste po wszystkich rundach ponawiania (także wpisy z poprzednich pobrań sesji).</summary>
    Public Property PusteWarstwy As New List(Of PustaWarstwaSegmentu)
End Class

''' <summary>
''' Pobieranie segmentów mapy z serwera WMS (lub usługi WMTS - zob. ZrodloWmts). Dawniej odbywało się w wątku okna (Application.DoEvents, Sleep z kernel32),
''' po jednym segmencie i bez limitu czasu. Teraz: HttpClient, kilka segmentów jednocześnie, przerywanie
''' w dowolnej chwili, okno programu pozostaje w pełni responsywne.
''' </summary>
Public NotInheritable Class PobieranieSegmentow

    Private Sub New()
    End Sub

    Private Shared _klient As HttpClient = UtworzKlienta(Nothing, False)
    Private Shared _klientBezSsl As HttpClient = UtworzKlienta(Nothing, True)
    Private Shared _nadpisanyKlient As Boolean

    Friend Shared Property Klient As HttpClient
        Get
            Return _klient
        End Get
        Set(value As HttpClient)
            _nadpisanyKlient = (value IsNot Nothing)
            _klient = If(value, UtworzKlienta(Nothing, False))
        End Set
    End Property

    Friend Shared Function WybierzKlienta(ignorujSsl As Boolean) As HttpClient
        If _nadpisanyKlient OrElse Not ignorujSsl Then Return _klient
        Return _klientBezSsl
    End Function

    Friend Shared Function UtworzKlienta(handler As HttpMessageHandler, Optional ignorujSsl As Boolean = False) As HttpClient
        Dim obsluga As HttpMessageHandler = handler
        If obsluga Is Nothing Then
            Dim h As New HttpClientHandler() With {.AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate}
            If ignorujSsl Then
                h.ServerCertificateCustomValidationCallback = Function(m, c, ch, err) True
            End If
            obsluga = h
        End If
        'limit czasu ustawiany osobno dla każdego zapytania (LimitCzasu) - wartość z ustawień może się zmieniać
        Dim k As New HttpClient(obsluga, disposeHandler:=handler Is Nothing) With {.Timeout = Threading.Timeout.InfiniteTimeSpan}
        k.DefaultRequestHeaders.UserAgent.ParseAdd(UstawieniaSilnika.UserAgent & " (+https://github.com/Eksploracja/MapoTero)")
        Return k
    End Function

    ''' <summary>
    ''' Token przerwania zapytania: przerwanie przez użytkownika albo przekroczenie limitu czasu.
    ''' Przekroczenie limitu rozpoznaje się po tym, że token użytkownika nie został przerwany.
    ''' </summary>
    Friend Shared Function LimitCzasu(sekundy As Integer, token As CancellationToken) As CancellationTokenSource
        Dim cts = CancellationTokenSource.CreateLinkedTokenSource(token)
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, sekundy)))
        Return cts
    End Function

    ''' <summary>Opis błędu przekroczenia limitu czasu.</summary>
    Friend Shared Function OpisLimituCzasu(sekundy As Integer) As String
        Return "przekroczono czas oczekiwania na odpowiedź serwera (" & sekundy & " s)"
    End Function

    ''' <summary>
    ''' Segment do pobrania: sam wiersz i kolumna siatki - nazwa, zasięg i adres wyznaczane są w razie potrzeby (dawniej
    ''' każdy segment przechowywał gotowy adres zapytania, co przy milionach segmentów wyczerpywało pamięć).
    ''' </summary>
    Private Structure OpisSegmentu
        Public Indeks As Integer
        Public Wiersz As Integer
        Public Kolumna As Integer
    End Structure

    ''' <summary>Przerwa [ms] przed natychmiastowym ponowieniem warstwy, która wróciła pusta (testy ustawiają 0).</summary>
    Friend Shared Property PrzerwaSzybkiegoPonowieniaMs As Integer = 2000

    ''' <summary>Odstęp raportów postępu [ms] - przy setkach segmentów na sekundę okno nie nadążało z ich obsługą.</summary>
    Private Const OdstepRaportuMs As Long = 100

    Private Shared Function DodajUkosnikKoncowy(folder As String) As String
        If String.IsNullOrEmpty(folder) Then Return ""
        Return If(folder.EndsWith("\") OrElse folder.EndsWith("/"), folder, folder & Path.DirectorySeparatorChar)
    End Function

    Private Shared Function FolderDocelowySegmentow(z As ZadaniePobierania) As String
        If z.TrekBuddy Then Return New MapaTrekBuddy(z).FolderSet
        Return DodajUkosnikKoncowy(z.Folder)
    End Function

    Private Shared Function ZbudujSegmentyZadania(z As ZadaniePobierania) As List(Of OpisSegmentu)
        Dim segmenty As New List(Of OpisSegmentu)
        If z.PlanObszaru IsNot Nothing Then
            For Each poz In z.PlanObszaru.WymienSegmentyDoPobrania()
                If z.PominSegment IsNot Nothing AndAlso z.PominSegment(poz.Wiersz, poz.Kolumna) Then Continue For
                segmenty.Add(New OpisSegmentu With {.Indeks = segmenty.Count, .Wiersz = poz.Wiersz, .Kolumna = poz.Kolumna})
            Next
            Return segmenty
        End If
        Dim s As Siatka = z.Siatka
        Dim wKorytarzu As HashSet(Of Integer) = Nothing
        If z.Korytarz IsNot Nothing AndAlso z.Korytarz.Poprawny Then wKorytarzu = z.Korytarz.Segmenty(s, z.Uklad)
        For w = 1 To s.LiczbaWierszy
            For k = 1 To s.LiczbaKolumn
                If wKorytarzu IsNot Nothing AndAlso Not wKorytarzu.Contains(s.NumerKolejny(w, k) - 1) Then Continue For
                If z.PominSegment IsNot Nothing AndAlso z.PominSegment(w, k) Then Continue For
                segmenty.Add(New OpisSegmentu With {.Indeks = segmenty.Count, .Wiersz = w, .Kolumna = k})
            Next
        Next
        Return segmenty
    End Function

    Private Shared Function NazwaSegmentuZadania(z As ZadaniePobierania, sg As OpisSegmentu) As String
        If z.TrekBuddy Then Return z.Siatka.NazwaSegmentuTrekBuddy(z.Prefiks, sg.Wiersz, sg.Kolumna)
        Return z.Siatka.NazwaSegmentu(z.Prefiks, z.Numeracja, sg.Wiersz, sg.Kolumna)
    End Function

    Private Shared Function CzySegmentBrakuje(z As ZadaniePobierania, folderDocelowy As String, sg As OpisSegmentu) As Boolean
        Dim sciezka = Path.Combine(folderDocelowy, NazwaSegmentuZadania(z, sg) & "." & z.Rozszerzenie)
        Dim fi As New FileInfo(sciezka)
        Return Not fi.Exists OrElse fi.Length = 0
    End Function

    ''' <summary>Liczba segmentów z zadania <paramref name="z"/>, których jeszcze nie ma na dysku (brak pliku lub plik 0 B).</summary>
    Public Shared Function PoliczBrakujace(z As ZadaniePobierania) As Integer
        If z Is Nothing OrElse z.Siatka Is Nothing OrElse Not z.Siatka.Poprawna Then Return 0
        Dim folderDocelowy = FolderDocelowySegmentow(z)
        Dim segmenty = ZbudujSegmentyZadania(z)
        Dim brakujace = 0
        For Each sg In segmenty
            If CzySegmentBrakuje(z, folderDocelowy, sg) Then brakujace += 1
        Next
        Return brakujace
    End Function

    ''' <summary>Współrzędne siatki (Wiersz, Kolumna od 1) pierwszego brakującego segmentu zadania lub Nothing, gdy komplet jest na dysku.</summary>
    Public Shared Function PierwszyBrakujacySegment(z As ZadaniePobierania) As Tuple(Of Integer, Integer)
        If z Is Nothing OrElse z.Siatka Is Nothing OrElse Not z.Siatka.Poprawna Then Return Nothing
        Dim folderDocelowy = FolderDocelowySegmentow(z)
        For Each sg In ZbudujSegmentyZadania(z)
            If CzySegmentBrakuje(z, folderDocelowy, sg) Then Return Tuple.Create(sg.Wiersz, sg.Kolumna)
        Next
        Return Nothing
    End Function

    ''' <summary>Tworzy kopię zadania na potrzeby automatycznego uzupełniania braków bez nadpisywania istniejących plików i koordynaty.txt.</summary>
    Public Shared Function KopiaDoUzupelnienia(z As ZadaniePobierania, liczbaWatkow As Integer, limitCzasuSekundy As Integer,
                                               iloscProb As Integer, przerwaSekundy As Integer,
                                               Optional pominSegment As Func(Of Integer, Integer, Boolean) = Nothing) As ZadaniePobierania
        Return New ZadaniePobierania With {
            .AdresSerwera = z.AdresSerwera,
            .Warstwy = New List(Of String)(z.Warstwy),
            .Krycia = New List(Of Integer)(z.Krycia),
            .TrybyMieszania = z.TrybyMieszania,
            .Adresy = New List(Of String)(z.Adresy),
            .Zbiory = New List(Of String)(z.Zbiory),
            .ZrodlaMap = z.ZrodlaMap,
            .KontrolaPodkladu = z.KontrolaPodkladu,
            .Uklad = z.Uklad,
            .Siatka = z.Siatka,
            .Format = z.Format,
            .Prefiks = z.Prefiks,
            .Numeracja = z.Numeracja,
            .Folder = z.Folder,
            .ZamienOsie = z.ZamienOsie,
            .IloscProb = Math.Max(1, iloscProb),
            .PrzerwaSekundy = Math.Max(0, przerwaSekundy),
            .LiczbaWatkow = Math.Max(1, liczbaWatkow),
            .LimitCzasuSekundy = Math.Max(5, limitCzasuSekundy),
            .ZachowajKafleWmts = z.ZachowajKafleWmts,
            .JakoscJpegWmts = z.JakoscJpegWmts,
            .Georeferencja = z.Georeferencja,
            .TrekBuddy = z.TrekBuddy,
            .NazwaTrekBuddy = z.NazwaTrekBuddy,
            .Przezroczystosc = z.Przezroczystosc,
            .PonawiajBialeSegmenty = z.PonawiajBialeSegmenty,
            .Korytarz = z.Korytarz,
            .PlanObszaru = z.PlanObszaru,
            .PominSegment = If(pominSegment, z.PominSegment),
            .Odswiez = False,
            .IgnorujSsl = z.IgnorujSsl,
            .WiekWalidacjiCacheSekundy = z.WiekWalidacjiCacheSekundy,
            .PrzerwyPonowienPustych = z.PrzerwyPonowienPustych,
            .PomijajZapisKoordynatow = True
        }
    End Function

    ''' <summary>
    ''' Pobieranie uruchamiane z okna: cała praca, także część przed pierwszym zapytaniem (wykaz segmentów, koordynaty.txt,
    ''' stan pustych warstw), idzie w wątku puli. Przy 360 000 segmentów ta część trwała kilkadziesiąt sekund w wątku okna,
    ''' które przestawało odpowiadać (ręczne testy B7b). Postęp IProgress utworzony w oknie nadal trafia do wątku okna.
    ''' </summary>
    Public Shared Function PobierzWTleAsync(z As ZadaniePobierania, postep As IProgress(Of PostepPobierania),
                                            token As CancellationToken) As Task(Of WynikPobierania)
        Return Task.Run(Function() PobierzAsync(z, postep, token))
    End Function

    Private Shared Sub UsunPlikStanu(plikStanu As String)
        If Not File.Exists(plikStanu) Then Return
        Try
            File.Delete(plikStanu)
        Catch ex As IOException
            Debug.WriteLine(ex)
        Catch ex As UnauthorizedAccessException
            Debug.WriteLine(ex)
        End Try
    End Sub

    Public Shared Async Function PobierzAsync(z As ZadaniePobierania, postep As IProgress(Of PostepPobierania),
                                              token As CancellationToken) As Task(Of WynikPobierania)
        Dim s As Siatka = z.Siatka
        Dim ext As String = z.Rozszerzenie
        Dim wynik As New WynikPobierania()
        Dim plikStanu = Path.Combine(z.Folder, StanSegmentowSesji.NazwaPliku)
        Dim idPlanu = If(z.PlanObszaru IsNot Nothing, z.PlanObszaru.IdentyfikatorPlanu, "")
        'segmenty z pustą warstwą z poprzedniego pobrania - składane od nowa
        Dim poprzedniePuste = StanSegmentowSesji.WczytajPusteWarstwy(z.Folder, s, idPlanu)
        'Do końca pobierania w folderze zostaje sam wykaz tych segmentów (Wszystkie = 0, więc nie jest raportem o brakach).
        'Dawniej plik był usuwany od razu i przerwanie przed pierwszym segmentem, błąd albo zamknięcie programu gubiły wykaz:
        'segmenty bez podkładu wyglądały potem na dobre i nikt ich nie składał od nowa.
        Dim zostawionoWykaz = False
        If poprzedniePuste.Count > 0 Then
            Try
                Call New StanSegmentowSesji With {.IdentyfikatorPlanu = idPlanu, .PusteWarstwy = poprzedniePuste}.Zapisz(z.Folder)
                zostawionoWykaz = True
            Catch ex As IOException
                Debug.WriteLine(ex)
            Catch ex As UnauthorizedAccessException
                Debug.WriteLine(ex)
            End Try
        End If
        If Not zostawionoWykaz Then UsunPlikStanu(plikStanu)

        'łącznie (segmenty WMS i kafle WMTS) najwyżej tyle jednoczesnych zapytań do serwera, ile wątków; hamowanie przy przeciążeniu
        RegulatorZapytan.Pobieranie.Rozpocznij(z.LiczbaWatkow, Sub(tekst) postep?.Report(New PostepPobierania With {.Komunikat = tekst}))

        'grupy warstw: z jednego serwera i o pełnym kryciu - razem, pozostałe osobno (nakładane w programie)
        Dim grupy As List(Of GrupaZapytania) = z.WybranyZestaw().GrupyZapytan()
        If grupy.Count = 0 Then Throw New InvalidOperationException("nie wybrano żadnej warstwy")

        'usługi kafelkowe (WMTS, XYZ, TMS) - warstwy składane z kafli; wspólny folder kafli sesji
        Dim maKafelkowe As Boolean = grupy.Any(Function(g) g.CzyKafelkowa)
        Dim domyslnyFolderKafli As String = Path.Combine(z.Folder, "_kafle_wmts") & Path.DirectorySeparatorChar
        If maKafelkowe AndAlso z.Odswiez Then
            Try
                If Directory.Exists(domyslnyFolderKafli) Then Directory.Delete(domyslnyFolderKafli, True)
            Catch
            End Try
        End If
        Dim uslugiWmts As New Dictionary(Of String, ZrodloWmts)(StringComparer.OrdinalIgnoreCase)
        For Each adresUslugi In grupy.Where(Function(g) g.CzyKafelkowa).Select(Function(g) g.Adres).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            Dim grupyAdresu = grupy.Where(Function(g) g.CzyKafelkowa AndAlso String.Equals(g.Adres, adresUslugi, StringComparison.OrdinalIgnoreCase)).ToList()
            Dim nazwyWarstw = grupyAdresu.SelectMany(Function(g) g.Warstwy).Distinct(StringComparer.Ordinal).ToList()
            Dim typUslugi = grupyAdresu(0).EfektywnyTyp
            Dim idx = Enumerable.Range(0, z.Warstwy.Count).FirstOrDefault(
                Function(ix) String.Equals(If(ix < z.Adresy.Count AndAlso Not String.IsNullOrEmpty(z.Adresy(ix)), z.Adresy(ix), z.AdresSerwera), adresUslugi, StringComparison.OrdinalIgnoreCase), -1)
            Dim zrodloPliku As PlikWarstw = z.ZnajdzZrodlo(idx, adresUslugi)
            Try
                uslugiWmts(adresUslugi) = Await ZrodloWmts.PrzygotujAsync(z, adresUslugi, nazwyWarstw, token,
                                                                           typUslugi:=typUslugi, plikWarstw:=zrodloPliku)
            Catch ex As OperationCanceledException
                wynik.Przerwano = True
                Return wynik
            End Try
        Next
        If uslugiWmts.Count > 0 Then
            Dim pierwsza = uslugiWmts.Values.First()
            UsunPlikiTymczasowe(pierwsza.FolderKafli, "*.tmp")
        End If

        'jedna grupa WMS o pełnym kryciu i zwykłym trybie mieszania - jedno zapytanie i zapis tego, co przysłał serwer (jak w starszych wersjach);
        'w pozostałych przypadkach segment składany jest z grup w programie
        Dim skladanie As Boolean = z.KontrolaPodkladu IsNot Nothing OrElse grupy.Count > 1 OrElse grupy(0).CzyKafelkowa OrElse
            grupy(0).Krycie < ZestawWarstw.PelneKrycie OrElse grupy(0).TrybMieszania <> TrybMieszania.Zwykly

        Dim nazwa As Func(Of OpisSegmentu, String) = Function(sg) NazwaSegmentuZadania(z, sg)
        'adres do wykazów koordynaty.txt i error.txt - zapytanie (lub kafel) pierwszej grupy
        Dim adres As Func(Of OpisSegmentu, String) =
            Function(sg)
                Dim zasiegSegmentu = s.Segment(sg.Wiersz, sg.Kolumna)
                Dim g = grupy(0)
                If g.CzyKafelkowa Then Return uslugiWmts(g.Adres).AdresSegmentu(zasiegSegmentu)
                Return Wms.ZapytanieGetMap(g.Adres, g.Warstwy, z.Uklad, zasiegSegmentu, z.Format, s.BokSegmentuPx, s.BokSegmentuPx, z.ZamienOsie,
                                           z.Przezroczystosc)
            End Function

        'lista segmentów w kolejności wierszami od góry
        Dim segmenty As List(Of OpisSegmentu) = ZbudujSegmentyZadania(z)
        Dim ukladyZastepcze As New ConcurrentDictionary(Of String, UkladWspolrzednych)(StringComparer.OrdinalIgnoreCase)
        wynik.Wszystkie = segmenty.Count
        If uslugiWmts.Count > 0 Then
            postep?.Report(New PostepPobierania With {.Komunikat = "Trwa pobieranie segmentów (" & segmenty.Count & "); kafle: " &
                                                                    String.Join("; ", uslugiWmts.Values.Select(Function(u) u.Opis))})
        End If

        'foldery mapy TrekBuddy / Locus Map
        Dim folderDocelowy As String = DodajUkosnikKoncowy(z.Folder)
        Dim tb As MapaTrekBuddy = Nothing
        If z.TrekBuddy Then
            tb = New MapaTrekBuddy(z)
            tb.PrzygotujFoldery()
            folderDocelowy = tb.FolderSet
        End If

        'pliki tymczasowe segmentów po przerwanym pobieraniu (np. zamknięciu programu w trakcie zapisu)
        UsunPlikiTymczasowe(folderDocelowy, z.Prefiks & "*." & ext & "*.tmp")
        If Not z.PomijajZapisKoordynatow Then ZapiszKoordynaty(z, segmenty, nazwa, adres)

        'brakujące segmenty są zawsze pobierane, istniejące pliki pomijane - wznowienie i uzupełnienie sesji nie wymaga opcji;
        'dawna opcja „pobieraj tylko powyżej ostatniego” (z czasów, gdy program pobierał wszystko od nowa) pomijała luki
        'przed ostatnim segmentem, więc zostawiała dziury - usunięta, pole w conf.txt zostaje dla zgodności.
        Dim doPobrania As List(Of OpisSegmentu) = segmenty

        Dim plikBledow As String = Path.Combine(z.Folder, "error.txt")
        Dim przyczyny As New ConcurrentDictionary(Of Integer, String)
        'segmenty, dla których pobrano warstwę uzupełniającą (tryb „Tylko w lukach”) - do podsumowania oszczędności
        Dim uzupelnione As New ConcurrentDictionary(Of Integer, Byte)
        wynik.MaUzupelnienie = Enumerable.Range(0, grupy.Count).Any(Function(ix) GrupaZapytania.CzyUzupelnienie(grupy, ix))
        'odświeżanie: segmenty już pobrane ponownie (kolejne próby pomijają je); każdy wątek zapisuje inne pozycje
        Dim odswiezone(Math.Max(0, segmenty.Count - 1)) As Boolean
        'segmenty z pustym podkładem lub cieniowaniem: nazwy pustych warstw, liczba prób i wymuszenie ponownego złożenia
        Dim pusteSegmenty As New ConcurrentDictionary(Of Integer, String)
        Dim probyPustych(odswiezone.Length - 1) As Integer
        Dim wymus(odswiezone.Length - 1) As Boolean
        Dim pozostalePuste As New List(Of PustaWarstwaSegmentu)
        If poprzedniePuste.Count > 0 Then
            Dim wSesji As New Dictionary(Of (Integer, Integer), OpisSegmentu)
            For Each sg In segmenty
                wSesji((sg.Wiersz, sg.Kolumna)) = sg
            Next
            For Each p In poprzedniePuste
                Dim sg As OpisSegmentu
                If Not wSesji.TryGetValue((p.Wiersz, p.Kolumna), sg) Then
                    'segment poza tym przebiegiem (np. sonda jednego segmentu) - wpis zostaje bez zmian
                    pozostalePuste.Add(p)
                ElseIf skladanie Then
                    wymus(sg.Indeks) = True
                    probyPustych(sg.Indeks) = Math.Max(0, p.Proby)
                    pusteSegmenty(sg.Indeks) = p.Warstwa
                End If
            Next
        End If
        Dim zapiszPuste As Func(Of Integer, Action(Of List(Of String))) =
            Function(indeks) Sub(puste)
                                 If puste.Count = 0 Then
                                     pusteSegmenty.TryRemove(indeks, Nothing)
                                 Else
                                     pusteSegmenty(indeks) = String.Join("; ", puste)
                                     Interlocked.Increment(probyPustych(indeks))
                                 End If
                             End Sub
        Dim rozpoczete As Boolean() = Nothing, zapisane As Boolean() = Nothing
        If z.ZapisujStanSegmentow Then
            ReDim rozpoczete(odswiezone.Length - 1)
            ReDim zapisane(odswiezone.Length - 1)
        End If

        Try
            For proba = 1 To Math.Max(1, z.IloscProb)
                'plik error.txt istnieje w trakcie pobierania - sygnał niekompletnego zestawu dla narzędzia scalania
                File.WriteAllText(plikBledow, "")
                przyczyny.Clear()
                Dim licznik As Integer = 0
                Dim nastepny As Integer = -1
                Dim ostatniRaport As Long = 0
                Dim biezacaProba As Integer = proba

                Dim pobierzSegment =
                    Async Function(sg As OpisSegmentu) As Task
                        If rozpoczete IsNot Nothing Then rozpoczete(sg.Indeks) = True
                        Dim nazwaSegmentu As String = nazwa(sg)
                        Dim plik As String = Path.Combine(folderDocelowy, nazwaSegmentu & "." & ext)
                        Try
                            Dim blad As String = ""
                            Dim zasieg = s.Segment(sg.Wiersz, sg.Kolumna)
                            Dim plikNaDysku As New FileInfo(plik)
                            Dim pobierz As Boolean = Not plikNaDysku.Exists OrElse plikNaDysku.Length = 0 OrElse
                                (z.Odswiez AndAlso Not odswiezone(sg.Indeks)) OrElse wymus(sg.Indeks)
                            If pobierz Then
                                If skladanie Then
                                    blad = Await ZlozSegmentAsync(z, grupy, uslugiWmts, zasieg, s.BokSegmentuPx, plik, token, ukladyZastepcze,
                                                                  Sub() uzupelnione.TryAdd(sg.Indeks, 0), zapiszPuste(sg.Indeks)).ConfigureAwait(False)
                                Else
                                    blad = Await PobierzPojedynczySegmentWmsAsync(z, grupy(0), zasieg, s.BokSegmentuPx, plik, ukladyZastepcze, token).ConfigureAwait(False)
                                End If
                                If blad = "" AndAlso zapisane IsNot Nothing Then zapisane(sg.Indeks) = True
                                If blad = "" Then wymus(sg.Indeks) = False
                            End If
                            'biały kadr: jedno natychmiastowe ponowienie zapytania; drugi biały wynik to obszar naprawdę biały
                            '(np. poza zasięgiem danych) i zostaje przyjęty. Dawniej biały segment liczył się jako błąd, więc każdy
                            'taki segment pobierano tyle razy, ile prób w ustawieniach, z przerwą i komunikatem o niepobranych.
                            'Segmenty składane z kafli WMTS/XYZ nie są ponawiane - kafle są już w folderze i wynik byłby ten sam.
                            If pobierz AndAlso blad = "" AndAlso z.PonawiajBialeSegmenty AndAlso Not z.Przezroczystosc AndAlso Not maKafelkowe AndAlso
                               CzyPustyBialyPlik(plik) Then
                                If skladanie Then
                                    blad = Await ZlozSegmentAsync(z, grupy, uslugiWmts, zasieg, s.BokSegmentuPx, plik, token, ukladyZastepcze,
                                                                  Sub() uzupelnione.TryAdd(sg.Indeks, 0), zapiszPuste(sg.Indeks)).ConfigureAwait(False)
                                Else
                                    blad = Await PobierzPojedynczySegmentWmsAsync(z, grupy(0), zasieg, s.BokSegmentuPx, plik, ukladyZastepcze, token).ConfigureAwait(False)
                                End If
                            End If
                            If pobierz AndAlso blad = "" Then odswiezone(sg.Indeks) = True
                            If File.Exists(plik) AndAlso blad = "" AndAlso Not z.TrekBuddy AndAlso z.Georeferencja.Dowolna Then
                                Try
                                    ZapisGeoreferencji.ZapiszPliki(ZapisGeoreferencji.Obraz(z.Uklad, zasieg, s.BokSegmentuPx, s.BokSegmentuPx,
                                                                                           folderDocelowy, nazwaSegmentu & "." & ext),
                                                                  folderDocelowy, nazwaSegmentu, ext, z.Georeferencja)
                                Catch ex As Exception
                                    blad = "nie udało się zapisać plików georeferencyjnych: " & OpisBledu.Z(ex)
                                End Try
                            End If
                            If blad <> "" OrElse Not File.Exists(plik) OrElse New FileInfo(plik).Length = 0 Then
                                przyczyny(sg.Indeks) = If(blad <> "", blad, "brak lub pusty plik segmentu po pobraniu")
                            End If
                        Catch ex As OperationCanceledException When token.IsCancellationRequested
                            Throw
                        Catch ex As Exception
                            'błąd jednego segmentu (np. zapisu na dysku) nie przerywa pobierania pozostałych - trafia do error.txt
                            przyczyny(sg.Indeks) = OpisBledu.Z(ex).Replace(vbCr, " ").Replace(vbLf, " ")
                        Finally
                            Dim n As Integer = Interlocked.Increment(licznik)
                            Dim teraz As Long = Environment.TickCount64
                            If n = doPobrania.Count OrElse teraz - Interlocked.Read(ostatniRaport) >= OdstepRaportuMs Then
                                Interlocked.Exchange(ostatniRaport, teraz)
                                postep?.Report(New PostepPobierania With {.Pobrane = n, .Wszystkie = doPobrania.Count, .Proba = biezacaProba, .Segment = nazwaSegmentu})
                            End If
                        End Try
                    End Function

                'stała liczba wątków pobierających kolejne segmenty (dawniej osobne zadanie dla każdego segmentu naraz)
                Dim watki As New List(Of Task)
                For i = 1 To Math.Max(1, Math.Min(z.LiczbaWatkow, doPobrania.Count))
                    watki.Add(Task.Run(
                        Async Function()
                            Do
                                token.ThrowIfCancellationRequested()
                                Dim j As Integer = Interlocked.Increment(nastepny)
                                If j >= doPobrania.Count Then Exit Do
                                Await pobierzSegment(doPobrania(j)).ConfigureAwait(False)
                            Loop
                        End Function, token))
                Next
                Await Task.WhenAll(watki).ConfigureAwait(False)

                'przed zakończeniem pętli upewnij się, że wszystkie pliki segmentów faktycznie istnieją i nie są puste
                For Each sg In doPobrania
                    Dim sciezkaSeg As String = Path.Combine(folderDocelowy, nazwa(sg) & "." & ext)
                    If Not File.Exists(sciezkaSeg) OrElse New FileInfo(sciezkaSeg).Length = 0 Then
                        If Not przyczyny.ContainsKey(sg.Indeks) Then
                            przyczyny(sg.Indeks) = "brak kompletnego pliku segmentu"
                        End If
                    End If
                Next

                If przyczyny.IsEmpty OrElse proba >= z.IloscProb Then Exit For

                postep?.Report(New PostepPobierania With {.Pobrane = 0, .Wszystkie = doPobrania.Count, .Proba = proba,
                    .Komunikat = "Nie pobrano " & przyczyny.Count & If(przyczyny.Count = 1, " segmentu", " segmentów") & ". Kolejna próba (" & (proba + 1) & " z " & z.IloscProb & ") za " & z.PrzerwaSekundy & " s"})
                Await Task.Delay(TimeSpan.FromSeconds(Math.Max(0, z.PrzerwaSekundy)), token).ConfigureAwait(False)
            Next

            'Rundy ponawiania segmentów z pustym podkładem lub cieniowaniem. Serwer TOPO_SERIA losowo zwraca pusty obraz dla
            'obszaru z danymi, a to samo zapytanie kilka minut później daje pełną mapę - dlatego segment jest zapisywany,
            'a po głównym pobieraniu składany od nowa z rosnącą przerwą. Wpis znika po udanej próbie.
            Dim przerwy = If(z.PrzerwyPonowienPustych, Array.Empty(Of Integer)())
            For runda = 0 To If(skladanie, przerwy.Length - 1, -1)
                Dim doPonowienia = doPobrania.Where(Function(sg) pusteSegmenty.ContainsKey(sg.Indeks) AndAlso Not przyczyny.ContainsKey(sg.Indeks)).ToList()
                If doPonowienia.Count = 0 Then Exit For
                Dim warstwyPuste = String.Join("; ", doPonowienia.Select(Function(sg) pusteSegmenty.GetValueOrDefault(sg.Indeks, "")).
                                                     Where(Function(t) t <> "").Distinct(StringComparer.OrdinalIgnoreCase))
                postep?.Report(New PostepPobierania With {.Pobrane = 0, .Wszystkie = doPonowienia.Count, .Proba = runda + 1, .PonawianiePustych = True,
                    .Komunikat = "Pusta warstwa (" & warstwyPuste & ") w " & doPonowienia.Count & " " &
                                 Odmiana(doPonowienia.Count, "segmencie", "segmentach", "segmentach") & ". Ponowne złożenie (" & (runda + 1) &
                                 " z " & przerwy.Length & ") za " & Math.Max(0, przerwy(runda)) & " s"})
                Await Task.Delay(TimeSpan.FromSeconds(Math.Max(0, przerwy(runda))), token).ConfigureAwait(False)
                Dim nastepnyR As Integer = -1, gotowe As Integer = 0
                Dim biezacaRunda = runda + 1
                Dim watkiR As New List(Of Task)
                For i = 1 To Math.Max(1, Math.Min(z.LiczbaWatkow, doPonowienia.Count))
                    watkiR.Add(Task.Run(
                        Async Function()
                            Do
                                token.ThrowIfCancellationRequested()
                                Dim j As Integer = Interlocked.Increment(nastepnyR)
                                If j >= doPonowienia.Count Then Exit Do
                                Dim sg = doPonowienia(j)
                                Dim nazwaSegmentu = nazwa(sg)
                                Dim plik As String = Path.Combine(folderDocelowy, nazwaSegmentu & "." & ext)
                                Try
                                    'błąd zapytania zostawia poprzedni obraz segmentu i wpis o pustej warstwie
                                    Await ZlozSegmentAsync(z, grupy, uslugiWmts, s.Segment(sg.Wiersz, sg.Kolumna), s.BokSegmentuPx, plik, token,
                                                           ukladyZastepcze, Sub() uzupelnione.TryAdd(sg.Indeks, 0), zapiszPuste(sg.Indeks)).ConfigureAwait(False)
                                Catch ex As OperationCanceledException When token.IsCancellationRequested
                                    Throw
                                Catch ex As Exception
                                    Debug.WriteLine(ex)
                                End Try
                                Dim n = Interlocked.Increment(gotowe)
                                postep?.Report(New PostepPobierania With {.Pobrane = n, .Wszystkie = doPonowienia.Count, .Proba = biezacaRunda, .Segment = nazwaSegmentu,
                                                                          .PonawianiePustych = True})
                            Loop
                        End Function, token))
                Next
                Await Task.WhenAll(watkiR).ConfigureAwait(False)
            Next
        Catch ex As OperationCanceledException
            wynik.Przerwano = True
        End Try

        'wpisy segmentów z pustą warstwą: z tego przebiegu i spoza niego (poprzednie pobrania sesji)
        For Each sg In doPobrania
            Dim warstwa As String = Nothing
            If pusteSegmenty.TryGetValue(sg.Indeks, warstwa) AndAlso Not CzySegmentBrakuje(z, folderDocelowy, sg) Then
                pozostalePuste.Add(New PustaWarstwaSegmentu With {.Wiersz = sg.Wiersz, .Kolumna = sg.Kolumna, .Nazwa = nazwa(sg) & "." & ext,
                                                                  .Warstwa = warstwa, .Proby = probyPustych(sg.Indeks)})
            End If
        Next
        wynik.PusteWarstwy = pozostalePuste
        'wykaz z poprzedniego pobrania jest już nieaktualny; nowy stan zapisywany jest niżej tylko wtedy, gdy ma treść
        If zostawionoWykaz AndAlso pozostalePuste.Count = 0 Then UsunPlikStanu(plikStanu)

        'wykaz brakujących segmentów (także po przerwaniu - scalanie ostrzeże o niekompletnym zestawie); brakujący jest
        'też segment z błędem ostatniej próby (np. zapisu plików georeferencyjnych) i - przy odświeżaniu - segment,
        'którego nie udało się pobrać ponownie (pozostał stary plik)
        Dim brakujace As New List(Of OpisSegmentu)
        For Each sg In doPobrania
            If CzySegmentBrakuje(z, folderDocelowy, sg) OrElse przyczyny.ContainsKey(sg.Indeks) OrElse
               (z.Odswiez AndAlso Not odswiezone(sg.Indeks)) Then
                brakujace.Add(sg)
            End If
        Next
        wynik.Nieudane = brakujace.Count
        wynik.Uzupelnione = uzupelnione.Count
        Dim zapiszStan = Sub(stanSesji As StanSegmentowSesji)
                             Try
                                 stanSesji.Zapisz(z.Folder)
                             Catch ex As IOException
                                 postep?.Report(New PostepPobierania With {.Komunikat = "Nie udało się zapisać stanu segmentów: " & OpisBledu.Z(ex)})
                             Catch ex As UnauthorizedAccessException
                                 postep?.Report(New PostepPobierania With {.Komunikat = "Nie udało się zapisać stanu segmentów: " & OpisBledu.Z(ex)})
                             End Try
                         End Sub
        If brakujace.Count = 0 Then
            If File.Exists(plikBledow) Then File.Delete(plikBledow)
            'komplet segmentów - pobrane kafle WMTS nie są już potrzebne
            If uslugiWmts.Count > 0 AndAlso Not wynik.Przerwano AndAlso Not z.ZachowajKafleWmts Then uslugiWmts.Values.First().UsunKafle()
            'komplet plików, ale z pustymi warstwami - stan sesji bez wykazu błędów zapamiętuje je dla wznowienia i scalania
            If pozostalePuste.Count > 0 Then zapiszStan(New StanSegmentowSesji With {.Wszystkie = wynik.Wszystkie, .IdentyfikatorPlanu = idPlanu, .PusteWarstwy = pozostalePuste})
        Else
            Dim stan = If(z.ZapisujStanSegmentow, New StanSegmentowSesji With {.Wszystkie = wynik.Wszystkie, .IdentyfikatorPlanu = idPlanu}, Nothing)
            Using plik As New StreamWriter(plikBledow, False, KodowanieSystemowe())
                For Each sg In brakujace
                    plik.WriteLine(nazwa(sg))
                    plik.WriteLine(MetadaneMapy.MaskujSekrety(adres(sg)))
                    Dim przyczyna As String = Nothing
                    If przyczyny.TryGetValue(sg.Indeks, przyczyna) AndAlso przyczyna <> "" Then
                        Dim opis = MetadaneMapy.MaskujSekrety(przyczyna)
                        If wynik.PierwszyBlad = "" Then wynik.PierwszyBlad = opis
                        plik.WriteLine("przyczyna: " & opis.Replace(""""c, "'"c))
                    ElseIf wynik.Przerwano Then
                        plik.WriteLine("przyczyna: przerwano pobieranie")
                    End If
                    If stan IsNot Nothing Then
                        Dim brakObrazu = CzySegmentBrakuje(z, folderDocelowy, sg)
                        Dim poprzedni = Not brakObrazu AndAlso z.Odswiez AndAlso Not zapisane(sg.Indeks)
                        If brakObrazu Then
                            stan.BrakObrazu += 1
                        Else
                            stan.ZObrazemIProblemem += 1
                            If poprzedni Then stan.PoprzednieObrazy += 1
                        End If
                        Dim opisStanu = If(String.IsNullOrEmpty(przyczyna),
                            If(wynik.Przerwano, If(rozpoczete(sg.Indeks), "Przerwano pobieranie.", "Nie rozpoczęto przed przerwaniem."), "Nie ukończono pobierania segmentu."),
                            MetadaneMapy.MaskujSekrety(przyczyna))
                        opisStanu = opisStanu.Substring(0, Math.Min(opisStanu.Length, 400))
                        If stan.PierwszaPrzyczyna = "" Then stan.PierwszaPrzyczyna = opisStanu
                        If brakujace.Count <= StanSegmentowSesji.MaksymalnaLiczbaLokalizacji Then
                            stan.Problemy.Add(New ProblemSegmentuSesji With {
                                .Wiersz = sg.Wiersz, .Kolumna = sg.Kolumna, .Nazwa = nazwa(sg) & "." & ext,
                                .BrakObrazu = brakObrazu, .PoprzedniObraz = poprzedni, .Przyczyna = opisStanu})
                        End If
                    End If
                Next
            End Using
            If stan IsNot Nothing Then
                If stan.BrakObrazu = stan.Wszystkie Then stan.Problemy.Clear()
                stan.PusteWarstwy = pozostalePuste
                wynik.StanSegmentow = stan
                zapiszStan(stan)
            ElseIf pozostalePuste.Count > 0 Then
                zapiszStan(New StanSegmentowSesji With {.Wszystkie = wynik.Wszystkie, .IdentyfikatorPlanu = idPlanu, .PusteWarstwy = pozostalePuste})
            End If
        End If

        If tb IsNot Nothing Then
            tb.ZapiszListeSegmentow(segmenty.Select(Function(sg) nazwa(sg) & "." & ext))
            If Not wynik.Przerwano Then
                Try
                    tb.UtworzArchiwumTar()
                Catch ex As Exception
                    Debug.WriteLine("Nie udało się utworzyć archiwum TAR: " & ex.Message)
                End Try
            End If
        End If

        Return wynik
    End Function

    ''' <summary>Usuwa pliki tymczasowe pasujące do wzorca (pozostałe po przerwanym zapisie); zablokowane pomija.</summary>
    Private Shared Sub UsunPlikiTymczasowe(folder As String, wzorzec As String)
        Try
            If Not Directory.Exists(folder) Then Exit Sub
            For Each plik In Directory.EnumerateFiles(folder, wzorzec)
                If Not plik.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) Then Continue For
                Try
                    File.Delete(plik)
                Catch
                End Try
            Next
        Catch
        End Try
    End Sub

    ''' <summary>
    ''' Pobiera jeden segment i zapisuje go w pliku. Zwraca pusty tekst, gdy się udało, albo opis błędu
    ''' (np. komunikat serwera WMS), gdy segmentu nie pobrano.
    ''' </summary>
    Public Shared Async Function PobierzSegmentAsync(adres As String, plikDocelowy As String, limitCzasuSekundy As Integer,
                                                     token As CancellationToken, Optional ignorujSsl As Boolean = False) As Task(Of String)
        Dim wynik = Await PobierzObrazAsync(adres, limitCzasuSekundy, token, ignorujSsl).ConfigureAwait(False)
        If wynik.Item2 <> "" Then Return wynik.Item2
        Try
            'zapisuje dokładnie to, co przysłał serwer - bez ponownej kompresji obrazka
            ZapiszPlik(plikDocelowy, wynik.Item1)
            Return ""
        Catch ex As Exception
            Return OpisBledu.Z(ex).Replace(vbCr, " ").Replace(vbLf, " ")
        End Try
    End Function

    ''' <summary>Zapis przez plik tymczasowy - przerwany zapis nie zostawia uszkodzonego segmentu.</summary>
    Private Shared Sub ZapiszPlik(plikDocelowy As String, dane() As Byte)
        ZapisAtomowy.Bajty(plikDocelowy, dane, zezwalajNaZapisBezposredni:=False)
    End Sub

    ''' <summary>
    ''' Pobiera obraz z serwera WMS. Wynik: (dane obrazu, pusty tekst) albo (Nothing, opis błędu - np. komunikat serwera).
    ''' </summary>
    Friend Shared Function PobierzObrazAsync(adres As String, limitCzasuSekundy As Integer,
                                             token As CancellationToken, Optional ignorujSsl As Boolean = False) As Task(Of Tuple(Of Byte(), String))
        Return PobierzObrazInternalAsync(adres, limitCzasuSekundy, token, ignorujSsl, uzyjRegulatora:=True)
    End Function

    ''' <summary>
    ''' Pobiera obraz z serwera WMS bezpośrednio (bez kolejki regulatora pobierania). Używane dla interaktywnego podglądu.
    ''' </summary>
    Friend Shared Function PobierzObrazBezRegulatoraAsync(adres As String, limitCzasuSekundy As Integer,
                                                         token As CancellationToken, Optional ignorujSsl As Boolean = False) As Task(Of Tuple(Of Byte(), String))
        Return PobierzObrazInternalAsync(adres, limitCzasuSekundy, token, ignorujSsl, uzyjRegulatora:=False)
    End Function

    Private Shared Async Function PobierzObrazInternalAsync(adres As String, limitCzasuSekundy As Integer,
                                                            token As CancellationToken, ignorujSsl As Boolean,
                                                            uzyjRegulatora As Boolean) As Task(Of Tuple(Of Byte(), String))
        'regulacja obciążenia serwera - limit czasu odpowiedzi liczony od wysłania zapytania, bez oczekiwania na przepustkę
        Dim przepustka As RegulatorZapytan.Przepustka = Nothing
        Try
            If uzyjRegulatora Then przepustka = Await RegulatorZapytan.Pobieranie.WejdzAsync(adres, token).ConfigureAwait(False)
            Using limit = LimitCzasu(limitCzasuSekundy, token),
                  odpowiedz = Await WybierzKlienta(ignorujSsl).GetAsync(adres, HttpCompletionOption.ResponseContentRead, limit.Token).ConfigureAwait(False)
                przepustka?.Odpowiedz(odpowiedz)
                Dim dane() As Byte = Await odpowiedz.Content.ReadAsByteArrayAsync(limit.Token).ConfigureAwait(False)
                przepustka?.Dispose()
                Dim typ As String = If(odpowiedz.Content.Headers.ContentType?.MediaType, "")

                If Not odpowiedz.IsSuccessStatusCode Then
                    Dim tekstBledu As String = Text.Encoding.UTF8.GetString(dane, 0, Math.Min(dane.Length, 500)).Replace(vbCr, " ").Replace(vbLf, " ")
                    Return Blad("HTTP " & CInt(odpowiedz.StatusCode) & " " & odpowiedz.ReasonPhrase & PodpowiedzUkladu(adres, CInt(odpowiedz.StatusCode)) & ": " & tekstBledu)
                End If
                If Not CzyObraz(dane) Then
                    'serwer WMS w razie błędu zwraca zwykle dokument XML (ServiceException) zamiast obrazka
                    Dim tekst As String = Text.Encoding.UTF8.GetString(dane, 0, Math.Min(dane.Length, 500)).Replace(vbCr, " ").Replace(vbLf, " ")
                    If CzyOdrzuconyUkladWms(tekst) Then
                        Return Blad("brak obsługi układu współrzędnych przez serwer WMS: " & tekst)
                    End If
                    Return Blad("serwer nie zwrócił obrazka (" & typ & "): " & tekst)
                End If
                Return Tuple.Create(dane, "")
            End Using
        Catch ex As OperationCanceledException When token.IsCancellationRequested
            Throw
        Catch ex As OperationCanceledException
            przepustka?.Blad()
            Return Blad(OpisLimituCzasu(limitCzasuSekundy))
        Catch ex As Exception
            If TypeOf ex Is HttpRequestException Then przepustka?.Blad()
            Dim opis As String = OpisBledu.Z(ex)
            If ex.InnerException IsNot Nothing AndAlso Not TypeOf ex Is HttpRequestException Then opis &= " (" & ex.InnerException.Message & ")"
            Return Blad(opis.Replace(vbCr, " ").Replace(vbLf, " "))
        Finally
            przepustka?.Dispose()
        End Try
    End Function

    ''' <summary>Czy odpowiedź XML / tekst serwera WMS oznacza odrzucenie żądanego układu współrzędnych (CRS/SRS).</summary>
    Public Shared Function CzyOdrzuconyUkladWms(tekst As String) As Boolean
        If String.IsNullOrEmpty(tekst) Then Return False
        Dim wzorce As String() = {
            "InvalidCRS", "InvalidSRS", "Invalid CRS", "Invalid SRS",
            "CRS not supported", "SRS not supported", "unsupported CRS", "unsupported SRS"
        }
        For Each w In wzorce
            If tekst.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0 Then Return True
        Next
        Return False
    End Function

    Private Shared Function CzyBladNieobslugiwanegoUkladu(bladOpis As String) As Boolean
        If String.IsNullOrEmpty(bladOpis) Then Return False
        Return bladOpis.IndexOf("brak obsługi układu współrzędnych", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               bladOpis.IndexOf("odrzucić układ", StringComparison.OrdinalIgnoreCase) >= 0
    End Function

    ''' <summary>
    ''' Podpowiedź do błędu 5xx zapytania GetMap: część serwerów (np. MapProxy Brandenburgii) na nieobsługiwany układ
    ''' odpowiada błędem HTTP 500 zamiast komunikatu InvalidCRS, więc sam kod błędu nie mówił użytkownikowi, co zmienić.
    ''' </summary>
    Friend Shared Function PodpowiedzUkladu(adres As String, kod As Integer) As String
        If kod < 500 OrElse adres Is Nothing OrElse adres.IndexOf("GetMap", StringComparison.OrdinalIgnoreCase) < 0 Then Return ""
        Dim m = Text.RegularExpressions.Regex.Match(adres, "[?&](CRS|SRS)=([^&]+)", Text.RegularExpressions.RegexOptions.IgnoreCase)
        If Not m.Success Then Return ""
        Return " (serwer mógł odrzucić układ " & Uri.UnescapeDataString(m.Groups(2).Value) & " - spróbuj innego układu, np. WGS84)"
    End Function

    Private Shared Function Blad(opis As String) As Tuple(Of Byte(), String)
        Return Tuple.Create(CType(Nothing, Byte()), opis)
    End Function

    ''' <summary>Wymiar obrazu zapytania zastępczego: co najmniej bok, najwyżej 2048 px; liczba ograniczana przed CInt.</summary>
    Private Shared Function OgraniczWymiarWms(wartosc As Double, bok As Integer) As Integer
        If Not Double.IsFinite(wartosc) OrElse wartosc <= bok Then Return bok
        Return Math.Max(bok, CInt(Math.Min(Math.Max(2048.0, bok), Math.Ceiling(wartosc))))
    End Function

    Private Shared Async Function PobierzIPrzeliczWmsAsync(z As ZadaniePobierania, g As GrupaZapytania, ukladZrodla As UkladWspolrzednych,
                                                           zasiegCelu As Zasieg, bok As Integer, format As String, przezroczyste As Boolean,
                                                           token As CancellationToken, Optional uzyjRegulatora As Boolean = True) As Task(Of Tuple(Of Integer(), String))
        Dim zasiegZrodla = z.Uklad.PrzeliczZasieg(ukladZrodla, zasiegCelu)
        If zasiegZrodla.Szerokosc <= 0 OrElse zasiegZrodla.Wysokosc <= 0 Then
            Return Tuple.Create(CType(Nothing, Integer()), "niepoprawny zasięg układu zastępczego")
        End If
        Dim szerZrodla As Integer = bok, wysZrodla As Integer = bok
        If ukladZrodla.Geograficzny AndAlso Not z.Uklad.Geograficzny Then
            ' sesja metryczna, serwer zastępczy w stopniach: rozmiar źródła = stopnie * metry/stopień / metry na piksel
            Dim mSz As Double, mDl As Double
            Georeferencja.MetrowNaStopien(zasiegZrodla.Srodek.X, mSz, mDl)
            Dim pikselCelu = Math.Max(0.0001, zasiegCelu.Wysokosc / bok)
            If mDl > 0 Then szerZrodla = OgraniczWymiarWms(zasiegZrodla.Szerokosc * mDl / pikselCelu, bok)
            If mSz > 0 Then wysZrodla = OgraniczWymiarWms(zasiegZrodla.Wysokosc * mSz / pikselCelu, bok)
        ElseIf z.Uklad.Geograficzny AndAlso Not ukladZrodla.Geograficzny Then
            ' sesja WGS84, serwer zastępczy metryczny: piksel celu w stopniach przeliczony na metry. Dawniej metrowa
            ' współrzędna trafiała do MetrowNaStopien jako szerokość geograficzna, a CInt przepełniał się (MT-028)
            Dim mSz As Double, mDl As Double
            Georeferencja.MetrowNaStopien(zasiegCelu.Srodek.X, mSz, mDl)
            Dim pikselCeluE = zasiegCelu.Szerokosc * mDl / bok
            Dim pikselCeluN = zasiegCelu.Wysokosc * mSz / bok
            If pikselCeluE > 0 Then szerZrodla = OgraniczWymiarWms(zasiegZrodla.Szerokosc / pikselCeluE, bok)
            If pikselCeluN > 0 Then wysZrodla = OgraniczWymiarWms(zasiegZrodla.Wysokosc / pikselCeluN, bok)
        ElseIf zasiegCelu.Szerokosc > 0 AndAlso zasiegCelu.Wysokosc > 0 Then
            szerZrodla = OgraniczWymiarWms(bok * Math.Max(1.0, zasiegZrodla.Szerokosc / zasiegCelu.Szerokosc), bok)
            wysZrodla = OgraniczWymiarWms(bok * Math.Max(1.0, zasiegZrodla.Wysokosc / zasiegCelu.Wysokosc), bok)
        End If
        Dim adres = Wms.ZapytanieGetMap(g.Adres, g.Warstwy, ukladZrodla, zasiegZrodla, format, szerZrodla, wysZrodla, z.ZamienOsie, przezroczyste)
        Dim obraz = Await PobierzObrazInternalAsync(adres, z.LimitCzasuSekundy, token, z.IgnorujSsl OrElse g.IgnorujSsl, uzyjRegulatora).ConfigureAwait(False)
        If obraz.Item2 <> "" Then Return Tuple.Create(CType(Nothing, Integer()), obraz.Item2)
        Dim px = Await Task.Run(Function() NakladanieObrazow.ReprojektujPiksele(obraz.Item1, ukladZrodla, zasiegZrodla, z.Uklad, zasiegCelu, bok, bok), token).ConfigureAwait(False)
        Return Tuple.Create(px, "")
    End Function

    ''' <summary>Wspólne pobieranie WMS z automatycznym fallbackiem układu CRS (PL-1992 / WGS84) i reprojekcją dwuliniową; wykorzystywane także w podglądzie.</summary>
    Friend Shared Function PobierzGrupeWmsPodgladuAsync(adresSerwera As String, nazwaWarstwy As String, uklad As UkladWspolrzednych,
                                                       zasieg As Zasieg, format As String, bok As Integer, zamienOsie As Boolean,
                                                       przezroczystosc As Boolean, limitCzasuSekundy As Integer, ignorujSsl As Boolean,
                                                       ukladyZastepcze As ConcurrentDictionary(Of String, UkladWspolrzednych),
                                                       token As CancellationToken) As Task(Of Tuple(Of Byte(), Integer(), String))
        Dim z As New ZadaniePobierania With {
            .AdresSerwera = adresSerwera,
            .Uklad = uklad,
            .Format = format,
            .ZamienOsie = zamienOsie,
            .Przezroczystosc = przezroczystosc,
            .LimitCzasuSekundy = Math.Max(5, limitCzasuSekundy),
            .IgnorujSsl = ignorujSsl
        }
        Dim g As New GrupaZapytania With {
            .Adres = adresSerwera,
            .IgnorujSsl = ignorujSsl,
            .Krycie = ZestawWarstw.PelneKrycie,
            .TrybMieszania = TrybMieszania.Zwykly
        }
        g.Warstwy.Add(nazwaWarstwy)
        Return PobierzGrupeWmsAsync(z, g, zasieg, bok, format, przezroczystosc, ukladyZastepcze, token, uzyjRegulatora:=False)
    End Function

    ''' <summary>
    ''' Pobiera grupę WMS: przy bezpośredniej zgodności układu zwraca surowe bajty obrazu bez ponownego kodowania,
    ''' a gdy serwer odrzuci układ docelowy (np. PL-2000 dla TrueOrtho / HighResolution GUGiK) – automatycznie
    ''' pobiera w układzie obsługiwanym (PL-1992 lub WGS84) i przelicza piksele dwuliniowo na siatkę docelową.
    ''' </summary>
    Private Shared Async Function PobierzGrupeWmsAsync(z As ZadaniePobierania, g As GrupaZapytania, zasieg As Zasieg, bok As Integer,
                                                       format As String, przezroczyste As Boolean,
                                                       ukladyZastepcze As ConcurrentDictionary(Of String, UkladWspolrzednych),
                                                       token As CancellationToken, Optional uzyjRegulatora As Boolean = True) As Task(Of Tuple(Of Byte(), Integer(), String))
        Dim klucz = g.Adres & "|" & String.Join(",", g.Warstwy) & "|" & z.Uklad.Epsg
        Dim ukladZastepczy As UkladWspolrzednych = Nothing
        If ukladyZastepcze IsNot Nothing AndAlso ukladyZastepcze.TryGetValue(klucz, ukladZastepczy) Then
            Dim przel = Await PobierzIPrzeliczWmsAsync(z, g, ukladZastepczy, zasieg, bok, format, przezroczyste, token, uzyjRegulatora).ConfigureAwait(False)
            Return Tuple.Create(CType(Nothing, Byte()), przel.Item1, przel.Item2)
        End If

        Dim adres = Wms.ZapytanieGetMap(g.Adres, g.Warstwy, z.Uklad, zasieg, format, bok, bok, z.ZamienOsie, przezroczyste)
        Dim obraz = Await PobierzObrazInternalAsync(adres, z.LimitCzasuSekundy, token, z.IgnorujSsl OrElse g.IgnorujSsl, uzyjRegulatora).ConfigureAwait(False)
        If obraz.Item2 = "" Then Return Tuple.Create(obraz.Item1, CType(Nothing, Integer()), "")

        If CzyBladNieobslugiwanegoUkladu(obraz.Item2) Then
            Dim kandydaci As New List(Of UkladWspolrzednych)()
            If z.Uklad.Epsg <> UkladWspolrzednych.PL1992.Epsg Then kandydaci.Add(UkladWspolrzednych.PL1992)
            If z.Uklad.Epsg <> UkladWspolrzednych.Wgs84.Epsg Then kandydaci.Add(UkladWspolrzednych.Wgs84)
            For Each kandydat In kandydaci
                Dim alt = Await PobierzIPrzeliczWmsAsync(z, g, kandydat, zasieg, bok, format, przezroczyste, token, uzyjRegulatora).ConfigureAwait(False)
                If alt.Item2 = "" Then
                    ukladyZastepcze?.TryAdd(klucz, kandydat)
                    Return Tuple.Create(CType(Nothing, Byte()), alt.Item1, "")
                End If
            Next
        End If
        Return Tuple.Create(CType(Nothing, Byte()), CType(Nothing, Integer()), obraz.Item2)
    End Function

    Private Shared Async Function PobierzPojedynczySegmentWmsAsync(z As ZadaniePobierania, g As GrupaZapytania, zasieg As Zasieg,
                                                                   bok As Integer, plikDocelowy As String,
                                                                   ukladyZastepcze As ConcurrentDictionary(Of String, UkladWspolrzednych),
                                                                   token As CancellationToken) As Task(Of String)
        Dim res = Await PobierzGrupeWmsAsync(z, g, zasieg, bok, z.Format, z.Przezroczystosc, ukladyZastepcze, token).ConfigureAwait(False)
        If res.Item3 <> "" Then Return res.Item3
        Try
            If res.Item1 IsNot Nothing Then
                ZapiszPlik(plikDocelowy, res.Item1)
            ElseIf res.Item2 IsNot Nothing Then
                Dim dane() As Byte = Await Task.Run(Function() ZrodloWmts.Koduj(NakladanieObrazow.DoBitmapy(res.Item2, bok, bok), z.Format, z.JakoscJpegWmts), token).ConfigureAwait(False)
                ZapiszPlik(plikDocelowy, dane)
            End If
            Return ""
        Catch ex As OperationCanceledException When token.IsCancellationRequested
            Throw
        Catch ex As Exception
            Return OpisBledu.Z(ex).Replace(vbCr, " ").Replace(vbLf, " ")
        End Try
    End Function

    ''' <summary>
    ''' Segment złożony z grup warstw (różne serwery WMS, usługi WMTS, krycie): każda grupa WMS pobierana osobnym
    ''' zapytaniem (nad podkładem - z przezroczystym tłem), grupa WMTS składana z kafli; wyniki nakładane z kryciem grup
    ''' i zapisywane w formacie sesji.
    ''' </summary>
    Private Shared Async Function ZlozSegmentAsync(z As ZadaniePobierania, grupy As List(Of GrupaZapytania),
                                                   uslugiWmts As Dictionary(Of String, ZrodloWmts), zasieg As Zasieg,
                                                   bok As Integer, plikDocelowy As String, token As CancellationToken,
                                                   Optional ukladyZastepcze As ConcurrentDictionary(Of String, UkladWspolrzednych) = Nothing,
                                                   Optional poUzupelnieniu As Action = Nothing,
                                                   Optional pusteWarstwy As Action(Of List(Of String)) = Nothing) As Task(Of String)
        Dim maPodklad As Boolean = False
        Dim puste = If(pusteWarstwy IsNot Nothing, New List(Of String), Nothing)
        Dim sprawdzGrupe As Action(Of GrupaZapytania, Integer()) = Nothing
        If z.KontrolaPodkladu IsNot Nothing Then
            sprawdzGrupe = Sub(grupa, piksele)
                               If Not maPodklad Then maPodklad = z.KontrolaPodkladu.ZawieraDane(grupa, piksele, zasieg, bok)
                           End Sub
        End If
        Dim wynik = Await ZlozWarstwyAsync(z, grupy, uslugiWmts, zasieg, bok, token, ukladyZastepcze,
                                         poUzupelnieniu, sprawdzGrupe, puste).ConfigureAwait(False)
        If wynik.Item2 <> "" Then Return wynik.Item2
        Try
            Dim dane() As Byte = Await Task.Run(Function() ZrodloWmts.Koduj(NakladanieObrazow.DoBitmapy(wynik.Item1, bok, bok), z.Format, z.JakoscJpegWmts), token).ConfigureAwait(False)
            ZapiszPlik(plikDocelowy, dane)
            z.KontrolaPodkladu?.ZapiszWynik(plikDocelowy, maPodklad)
            pusteWarstwy?.Invoke(puste)
            Return ""
        Catch ex As OperationCanceledException When token.IsCancellationRequested
            Throw
        Catch ex As Exception
            Return OpisBledu.Z(ex).Replace(vbCr, " ").Replace(vbLf, " ")
        End Try
    End Function

    ''' <summary>
    ''' Pobiera grupy warstw obszaru i nakłada je z kryciem. Wynik: (piksele ARGB wierszami, pusty tekst) albo (Nothing, błąd).
    ''' Grupa w trybie „Tylko w lukach” jest pobierana dopiero po grupie leżącej nad nią i tylko wtedy, gdy ta ma luki
    ''' (przezroczyste piksele); wtedy wywoływane jest <paramref name="poUzupelnieniu"/>.
    ''' Gdy podano <paramref name="pusteWarstwy"/>, podkład i cieniowanie, które wróciły puste, są raz od razu ponawiane,
    ''' a nazwy nadal pustych trafiają do tej listy (<see cref="PustaWarstwa"/>).
    ''' </summary>
    Friend Shared Async Function ZlozWarstwyAsync(z As ZadaniePobierania, grupy As List(Of GrupaZapytania),
                                                  uslugiWmts As Dictionary(Of String, ZrodloWmts), zasieg As Zasieg, bok As Integer,
                                                  token As CancellationToken,
                                                  Optional ukladyZastepcze As ConcurrentDictionary(Of String, UkladWspolrzednych) = Nothing,
                                                  Optional poUzupelnieniu As Action = Nothing,
                                                  Optional sprawdzGrupe As Action(Of GrupaZapytania, Integer()) = Nothing,
                                                  Optional pusteWarstwy As List(Of String) = Nothing) As Task(Of Tuple(Of Integer(), String))
        Dim piksele(bok * bok - 1) As Integer
        Dim i As Integer = 0
        While i < grupy.Count
            Dim g = grupy(i)
            If GrupaZapytania.CzyUzupelnienie(grupy, i) Then
                'najpierw warstwa nad uzupełniającą; uzupełniającą pobiera się tylko pod luki, żeby nie pobierać jej na całym obszarze
                Dim gora = grupy(i + 1)
                Dim pxGora = Await PikseleGrupyAsync(z, grupy, i + 1, uslugiWmts, zasieg, bok, token, ukladyZastepcze).ConfigureAwait(False)
                If pxGora.Item2 <> "" Then Return pxGora
                sprawdzGrupe?.Invoke(gora, pxGora.Item1)
                If LukiWarstwy.MaLuki(pxGora.Item1) Then
                    Dim pxDol = Await PikseleGrupyAsync(z, grupy, i, uslugiWmts, zasieg, bok, token, ukladyZastepcze).ConfigureAwait(False)
                    If pxDol.Item2 <> "" Then Return pxDol
                    sprawdzGrupe?.Invoke(g, pxDol.Item1)
                    NakladanieWarstw.Naloz(piksele, pxDol.Item1, g.Krycie, TrybMieszania.Zwykly)
                    poUzupelnieniu?.Invoke()
                End If
                NakladanieWarstw.Naloz(piksele, pxGora.Item1, gora.Krycie, gora.TrybMieszania)
                i += 2
                Continue While
            End If
            Dim px = Await PikseleGrupyAsync(z, grupy, i, uslugiWmts, zasieg, bok, token, ukladyZastepcze).ConfigureAwait(False)
            If px.Item2 <> "" Then Return px
            If pusteWarstwy IsNot Nothing AndAlso CzySprawdzacPustke(z, grupy, i) AndAlso PustaWarstwa.CzyPusta(px.Item1) Then
                'jedno szybkie ponowienie - chwilowa pustka serwera często mija po kilku sekundach; dalsze próby w rundach PobierzAsync
                Await Task.Delay(Math.Max(0, PrzerwaSzybkiegoPonowieniaMs), token).ConfigureAwait(False)
                Dim ponowne = Await PikseleGrupyAsync(z, grupy, i, uslugiWmts, zasieg, bok, token, ukladyZastepcze).ConfigureAwait(False)
                If ponowne.Item2 = "" Then px = ponowne
                If ponowne.Item2 <> "" OrElse PustaWarstwa.CzyPusta(px.Item1) Then pusteWarstwy.Add(String.Join(",", g.Warstwy))
            End If
            sprawdzGrupe?.Invoke(g, px.Item1)
            NakladanieWarstw.Naloz(piksele, px.Item1, g.Krycie, g.TrybMieszania)
            i += 1
        End While
        Return Tuple.Create(piksele, "")
    End Function

    ''' <summary>
    ''' Czy sprawdzać pustkę grupy. Warstwy map historycznych objęte <see cref="KontrolaPokryciaPodkladu"/> są pomijane:
    ''' ich luki są celowe (arkusze nie pokrywają całego obszaru), a brak danych zgłasza sama kontrola podkładu.
    ''' </summary>
    Private Shared Function CzySprawdzacPustke(z As ZadaniePobierania, grupy As List(Of GrupaZapytania), i As Integer) As Boolean
        Return PustaWarstwa.CzySprawdzac(grupy, i) AndAlso Not (z.KontrolaPodkladu IsNot Nothing AndAlso z.KontrolaPodkladu.ObejmujeGrupe(grupy(i)))
    End Function

    ''' <summary>Piksele jednej grupy warstw segmentu: (piksele ARGB, pusty tekst) albo (Nothing, błąd z nazwą warstwy).</summary>
    Private Shared Async Function PikseleGrupyAsync(z As ZadaniePobierania, grupy As List(Of GrupaZapytania), i As Integer,
                                                    uslugiWmts As Dictionary(Of String, ZrodloWmts), zasieg As Zasieg, bok As Integer,
                                                    token As CancellationToken,
                                                    ukladyZastepcze As ConcurrentDictionary(Of String, UkladWspolrzednych)) As Task(Of Tuple(Of Integer(), String))
        Dim g = grupy(i)
        If g.CzyKafelkowa Then
            'kafle WMTS/XYZ/TMS mają już przezroczystość pikseli - nakładane jak warstwy WMS
            Dim kafle = Await uslugiWmts(g.Adres).PikseleAsync(g.Warstwy, zasieg, bok, token).ConfigureAwait(False)
            If kafle.Item2 <> "" Then Return Tuple.Create(CType(Nothing, Integer()), "warstwa " & String.Join(",", g.Warstwy) & ": " & kafle.Item2)
            Return Tuple.Create(kafle.Item1, "")
        End If
        'warstwy nad podkładem, z innym trybem mieszania i warstwa częściowo przezroczysta - PNG z przezroczystym tłem (JPEG przykryłby niższe warstwy bielą);
        'warstwa uzupełniająca na spodzie nie potrzebuje przezroczystości - jej luki i tak nie mają czego odsłonić
        Dim innyTryb As Boolean = g.TrybMieszania <> TrybMieszania.Zwykly AndAlso Not g.Uzupelniajaca
        Dim przezroczyste As Boolean = i > 0 OrElse g.Krycie < ZestawWarstw.PelneKrycie OrElse innyTryb OrElse z.Przezroczystosc
        Dim format As String = If(przezroczyste, "png", z.Format)
        Dim res = Await PobierzGrupeWmsAsync(z, g, zasieg, bok, format, przezroczyste, ukladyZastepcze, token).ConfigureAwait(False)
        If res.Item3 <> "" Then Return Tuple.Create(CType(Nothing, Integer()), "warstwa " & String.Join(",", g.Warstwy) & ": " & res.Item3)
        Return Tuple.Create(If(res.Item2, NakladanieObrazow.Piksele(res.Item1, bok, bok)), "")
    End Function

    ''' <summary>
    ''' Czy dane są poprawnym obrazem (dekodowanie przez GDI+). <paramref name="dopuszczajWebp"/> = True dla kafli
    ''' WMTS/XYZ/TMS, które przed zapisem segmentu są składane w nową bitmapę; segment WMS zapisywany jest bez zmian
    ''' i czytany później przez GDI+, więc WebP nie może do niego trafić.
    ''' </summary>
    Public Shared Function CzyObraz(dane() As Byte, Optional dopuszczajWebp As Boolean = False) As Boolean
        If dane Is Nothing OrElse dane.Length = 0 Then Return False
        If Not dopuszczajWebp AndAlso DekoderWebp.CzySygnaturaWebp(dane) Then Return False
        Try
            Using obraz As Image = DekoderWebp.OtworzObraz(dane)
                Return obraz.Width > 0 AndAlso obraz.Height > 0
            End Using
        Catch
            Return False
        End Try
    End Function

    ''' <summary>Czy plik segmentu zawiera wyłącznie pusty, czysto biały obraz (błąd generowania kafelka).</summary>
    Private Shared Function CzyPustyBialyPlik(sciezka As String) As Boolean
        Try
            If Not File.Exists(sciezka) Then Return False
            Using bmp As New Bitmap(sciezka)
                Dim piksele = NakladanieObrazow.Piksele(bmp, bmp.Width, bmp.Height)
                Return DetektorSegmentow.CzyPustyBialy(piksele)
            End Using
        Catch
            Return False
        End Try
    End Function

    ''' <summary>Plik koordynaty.txt - wykaz segmentów z adresami i współrzędnymi (format jak w poprzednich wersjach).</summary>
    Private Shared Sub ZapiszKoordynaty(z As ZadaniePobierania, segmenty As List(Of OpisSegmentu),
                                        nazwa As Func(Of OpisSegmentu, String), adres As Func(Of OpisSegmentu, String))
        'zapis strumieniowy - przy milionach segmentów tekst całego pliku nie mieścił się w pamięci
        Using plik As New StreamWriter(Path.Combine(z.Folder, "koordynaty.txt"), False, KodowanieSystemowe())
            plik.WriteLine("""" & z.Folder & """")
            plik.WriteLine(z.Siatka.BokSegmentuPx.ToString(Globalization.CultureInfo.InvariantCulture))
            For Each sg In segmenty
                Dim zasieg = z.Siatka.Segment(sg.Wiersz, sg.Kolumna)
                plik.WriteLine(nazwa(sg))
                plik.WriteLine(MetadaneMapy.MaskujSekrety(adres(sg)))
                plik.WriteLine(Liczba(zasieg.YLewy))
                plik.WriteLine(Liczba(zasieg.XDol))
                plik.WriteLine(Liczba(zasieg.YPrawy))
                plik.WriteLine(Liczba(zasieg.XGora))
            Next
        End Using
    End Sub

End Class

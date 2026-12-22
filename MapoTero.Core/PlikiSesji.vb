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

Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text

''' <summary>
''' Odczyt plików zapisanych instrukcją Write/WriteLine języka Visual Basic (format conf.txt):
''' teksty w cudzysłowach, wartości logiczne #TRUE#/#FALSE#, liczby bez cudzysłowów,
''' pola rozdzielone przecinkami lub końcami wierszy. Zastępuje FileOpen/Input z numerem pliku.
''' </summary>
Public Class CzytnikPlikuVb

    Private ReadOnly _tekst As String
    Private _pozycja As Integer

    Public Sub New(tekst As String)
        _tekst = If(tekst, "")
    End Sub

    Public Shared Function ZPliku(sciezka As String, kodowanie As Encoding) As CzytnikPlikuVb
        Return New CzytnikPlikuVb(File.ReadAllText(sciezka, kodowanie))
    End Function

    ''' <summary>Czy pozostały jeszcze pola do odczytu.</summary>
    Public ReadOnly Property KoniecPliku As Boolean
        Get
            Dim i As Integer = _pozycja
            While i < _tekst.Length AndAlso (Char.IsWhiteSpace(_tekst(i)) OrElse _tekst(i) = ","c)
                i += 1
            End While
            Return i >= _tekst.Length
        End Get
    End Property

    ''' <summary>Następne pole w postaci tekstu (cudzysłowy usunięte). Wyjątek EndOfStreamException na końcu pliku.</summary>
    Public Function Nastepne() As String
        'pomija spacje, tabulatory i znaki końca wierszy przed polem w jednej pętli - pusty wiersz ze spacjami
        '(np. po ręcznej edycji conf.txt) dawał puste pole i przesuwał wszystkie dalsze (MT-BUG-038)
        While _pozycja < _tekst.Length AndAlso (_tekst(_pozycja) = " "c OrElse _tekst(_pozycja) = ChrW(9) OrElse
                                                 _tekst(_pozycja) = ChrW(13) OrElse _tekst(_pozycja) = ChrW(10))
            _pozycja += 1
        End While
        If _pozycja >= _tekst.Length Then Throw New EndOfStreamException("Koniec pliku")

        Dim wynik As String
        If _tekst(_pozycja) = """"c Then
            Dim koniec As Integer = _tekst.IndexOf(""""c, _pozycja + 1)
            If koniec < 0 Then koniec = _tekst.Length
            wynik = _tekst.Substring(_pozycja + 1, koniec - _pozycja - 1)
            _pozycja = Math.Min(koniec + 1, _tekst.Length)
            'pomija resztę do separatora
            While _pozycja < _tekst.Length AndAlso _tekst(_pozycja) <> ","c AndAlso _tekst(_pozycja) <> ChrW(13) AndAlso _tekst(_pozycja) <> ChrW(10)
                _pozycja += 1
            End While
        Else
            Dim start As Integer = _pozycja
            While _pozycja < _tekst.Length AndAlso _tekst(_pozycja) <> ","c AndAlso _tekst(_pozycja) <> ChrW(13) AndAlso _tekst(_pozycja) <> ChrW(10)
                _pozycja += 1
            End While
            wynik = _tekst.Substring(start, _pozycja - start).Trim()
        End If
        'przecinek kończący pole
        If _pozycja < _tekst.Length AndAlso _tekst(_pozycja) = ","c Then _pozycja += 1

        'wartości specjalne zapisywane przez Write dla pustych zmiennych
        If wynik = "#ERROR 448#" OrElse wynik = "#NULL#" Then wynik = ""
        Return wynik
    End Function

    Public Function NastepnyLogiczny() As Boolean
        Dim t As String = Nastepne().Trim("#"c)
        Return t.Equals("TRUE", StringComparison.OrdinalIgnoreCase) OrElse t = "1" OrElse t = "-1"
    End Function

    Public Function NastepnaLiczbaCalkowita() As Integer
        Dim wynik As Integer
        Integer.TryParse(Nastepne(), NumberStyles.Integer, CultureInfo.InvariantCulture, wynik)
        Return wynik
    End Function

End Class

''' <summary>
''' Zapis pliku tekstowego przez plik tymczasowy w tym samym folderze i podmianę na końcu. Dawniej conf.txt,
''' lastsettings.txt i pliki zbiorów map zapisywano wprost (File.WriteAllText), więc brak miejsca na dysku albo
''' zamknięcie programu w trakcie zapisu zostawiały plik obcięty: lastsettings.txt uznawany potem za uszkodzony,
''' a conf.txt sesji - nieczytelny.
''' </summary>
Public NotInheritable Class ZapisAtomowy

    Private Sub New()
    End Sub

    Public Shared Sub Tekst(sciezka As String, tresc As String, kodowanie As Encoding)
        Bajty(sciezka, kodowanie.GetPreamble().Concat(kodowanie.GetBytes(If(tresc, ""))).ToArray())
    End Sub

    Public Shared Sub Bajty(sciezka As String, dane() As Byte)
        Bajty(sciezka, dane, zezwalajNaZapisBezposredni:=True)
    End Sub

    Public Shared Sub Bajty(sciezka As String, dane() As Byte, zezwalajNaZapisBezposredni As Boolean)
        Dim tymczasowy As String = sciezka & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            Try
                File.WriteAllBytes(tymczasowy, dane)
            Catch ex As UnauthorizedAccessException When zezwalajNaZapisBezposredni
                'Folder bez prawa tworzenia plików, choć sam plik można nadpisać.
                File.WriteAllBytes(sciezka, dane)
                Return
            End Try
            File.Move(tymczasowy, sciezka, overwrite:=True)
        Catch
            Try
                File.Delete(tymczasowy)
            Catch
            End Try
            Throw
        End Try
    End Sub

End Class

''' <summary>Zapis w formacie instrukcji WriteLine języka Visual Basic (każde pole w osobnym wierszu).</summary>
Public Class ZapisPlikuVb

    Private ReadOnly _sb As New StringBuilder()

    Public Sub Tekst(wartosc As String)
        _sb.Append(""""c).Append(If(wartosc, "").Replace("""", "'")).Append(""""c).Append((ChrW(13) & ChrW(10)))
    End Sub

    Public Sub Logiczny(wartosc As Boolean)
        _sb.Append(If(wartosc, "#TRUE#", "#FALSE#")).Append((ChrW(13) & ChrW(10)))
    End Sub

    Public Sub LiczbaCalkowita(wartosc As Integer)
        _sb.Append(wartosc.ToString(CultureInfo.InvariantCulture)).Append((ChrW(13) & ChrW(10)))
    End Sub

    Public Overrides Function ToString() As String
        Return _sb.ToString()
    End Function

    Public Sub Zapisz(sciezka As String, kodowanie As Encoding)
        ZapisAtomowy.Tekst(sciezka, _sb.ToString(), kodowanie)
    End Sub

End Class

''' <summary>
''' Parametry sesji pobierania zapisywane w pliku conf.txt w folderze segmentów.
''' Kolejność pól jest zgodna z wcześniejszymi wersjami programu (pola 1-28);
''' nowe pola dopisywane są na końcu, dzięki czemu starsze wersje nadal odczytują plik.
''' Wartości pól formularza przechowywane są jako tekst - tak jak w nich wpisano.
''' </summary>
Public Class KonfiguracjaSesji

    Public Property Folder As String = ""
    Public Property RodzajMapy As String = ""
    ''' <summary>Lewy dolny narożnik obszaru (X - północ).</summary>
    Public Property XDol As String = ""
    ''' <summary>Lewy dolny narożnik obszaru (Y - wschód).</summary>
    Public Property YLewy As String = ""
    ''' <summary>Prawy górny narożnik obszaru (X - północ).</summary>
    Public Property XGora As String = ""
    ''' <summary>Prawy górny narożnik obszaru (Y - wschód).</summary>
    Public Property YPrawy As String = ""
    Public Property BokSegmentuPx As String = ""
    Public Property RozmiarPiksela As String = ""
    Public ReadOnly Property Warstwy As String() = New String(11) {}
    Public Property LiczbaWarstw As Integer
    ''' <summary>Format obrazu WMS, np. jpeg, png, tiff.</summary>
    Public Property Format As String = ""
    Public Property Prefiks As String = "_"
    Public Property PobierajPowyzejOstatniego As Boolean
    Public Property SrodekMapySzerokosc As String = ""
    Public Property SrodekMapyDlugosc As String = ""
    Public Property SkalaMapy As String = ""
    ''' <summary>Styl numeracji segmentów (puste w plikach z bardzo starych wersji).</summary>
    Public Property Numeracja As String = ""
    ''' <summary>Kod EPSG układu współrzędnych sesji (nowe pole; brak w starszych plikach = 2180).</summary>
    Public Property UkladEpsg As Integer = 2180
    ''' <summary>Pobieranie z przezroczystym tłem (parametr TRANSPARENT=TRUE zapytań WMS) - warstwy nakładane na inne mapy.</summary>
    Public Property Przezroczystosc As Boolean
    ''' <summary>Data rozpoczęcia ostatniego pobierania (rrrr-mm-dd); pusta w plikach ze starszych wersji.</summary>
    Public Property DataPobrania As String = ""
    ''' <summary>Adres serwera WMS / WMTS, z którego pobrano segmenty (źródło danych w opisie eksportowanej mapy).</summary>
    Public Property AdresSerwera As String = ""
    ''' <summary>
    ''' Krycie kolejnych warstw w procentach, np. "100;60;100" (nowe pole; pusty tekst lub brak w starszych plikach -
    ''' wszystkie warstwy w pełni kryjące). Format: <see cref="ZestawWarstw.TekstKrycia"/>.
    ''' </summary>
    Public Property KrycieWarstw As String = ""
    ''' <summary>Adresy serwerów kolejnych warstw rozdzielone znakiem | (warstwy z różnych serwerów; puste - AdresSerwera).</summary>
    Public Property AdresyWarstw As String = ""
    ''' <summary>Zbiory map kolejnych warstw rozdzielone znakiem | (puste - RodzajMapy).</summary>
    Public Property ZbioryWarstw As String = ""
    ''' <summary>
    ''' Tryby mieszania kolejnych warstw, np. "0;1;0" (nowe pole; pusty tekst lub brak w starszych plikach -
    ''' wszystkie warstwy w trybie zwykłym).
    ''' </summary>
    Public Property TrybyMieszaniaWarstw As String = ""
    ''' <summary>
    ''' Tryb TrekBuddy / Locus Map (segmenty nazwane wg położenia w pikselach, paczka .tar). Nowe pole na końcu pliku;
    ''' brak w starszych plikach - tryb wyłączony.
    ''' </summary>
    Public Property TrekBuddy As Boolean
    ''' <summary>Opcjonalna nazwa wymaganego pliku geometrii obok conf.txt (np. obszar.json); puste = zwykły prostokąt lub starsza sesja.</summary>
    Public Property WymaganaGeometria As String = ""
    ''' <summary>Opcjonalny identyfikator planu segmentów (SHA-256) wykrywający zmianę maski przy identycznym XY.</summary>
    Public Property IdentyfikatorPlanu As String = ""

    Public Sub New()
        For i = 0 To 11
            Warstwy(i) = ""
        Next
    End Sub

    Public Shared Function Wczytaj(sciezka As String, kodowanie As Encoding) As KonfiguracjaSesji
        Dim c As New KonfiguracjaSesji()
        Dim r = CzytnikPlikuVb.ZPliku(sciezka, kodowanie)
        c.Folder = r.Nastepne()
        c.RodzajMapy = r.Nastepne()
        c.XDol = r.Nastepne()
        c.YLewy = r.Nastepne()
        c.XGora = r.Nastepne()
        c.YPrawy = r.Nastepne()
        c.BokSegmentuPx = r.Nastepne()
        c.RozmiarPiksela = r.Nastepne()
        For i = 0 To 11
            c.Warstwy(i) = r.Nastepne()
        Next
        c.LiczbaWarstw = r.NastepnaLiczbaCalkowita()
        c.Format = r.Nastepne()
        c.Prefiks = r.Nastepne()
        c.PobierajPowyzejOstatniego = r.NastepnyLogiczny()
        c.SrodekMapySzerokosc = r.Nastepne()
        c.SrodekMapyDlugosc = r.Nastepne()
        c.SkalaMapy = r.Nastepne()
        'pola dodane w późniejszych wersjach - mogą nie istnieć
        If Not r.KoniecPliku Then c.Numeracja = r.Nastepne()
        If Not r.KoniecPliku Then
            Dim epsg As Integer = r.NastepnaLiczbaCalkowita()
            If epsg > 0 Then c.UkladEpsg = epsg
        End If
        If Not r.KoniecPliku Then c.Przezroczystosc = r.NastepnyLogiczny()
        If Not r.KoniecPliku Then c.DataPobrania = r.Nastepne()
        If Not r.KoniecPliku Then c.AdresSerwera = r.Nastepne()
        If Not r.KoniecPliku Then c.KrycieWarstw = r.Nastepne()
        If Not r.KoniecPliku Then c.AdresyWarstw = r.Nastepne()
        If Not r.KoniecPliku Then c.ZbioryWarstw = r.Nastepne()
        If Not r.KoniecPliku Then c.TrybyMieszaniaWarstw = r.Nastepne()
        If Not r.KoniecPliku Then c.TrekBuddy = r.NastepnyLogiczny()
        If Not r.KoniecPliku Then c.WymaganaGeometria = r.Nastepne()
        If Not r.KoniecPliku Then c.IdentyfikatorPlanu = r.Nastepne()
        Return c
    End Function

    ''' <summary>Sprawdza, czy folder sesji istnieje, zawiera plik conf.txt oraz daje się poprawnie odczytać.</summary>
    Public Shared Function SprawdzFolderSesji(folder As String, kodowanie As Encoding,
                                              ByRef konfiguracja As KonfiguracjaSesji,
                                              ByRef komunikatBledu As String) As Boolean
        konfiguracja = Nothing
        komunikatBledu = ""
        If String.IsNullOrWhiteSpace(folder) OrElse Not Directory.Exists(folder) Then
            komunikatBledu = "Folder wybranej sesji nie istnieje."
            Return False
        End If
        Dim plikConf = Path.Combine(folder, "conf.txt")
        If Not File.Exists(plikConf) Then
            komunikatBledu = "W wybranym folderze sesji brakuje pliku conf.txt."
            Return False
        End If
        Try
            konfiguracja = Wczytaj(plikConf, kodowanie)
            Return True
        Catch ex As Exception
            komunikatBledu = $"Nie udało się odczytać pliku conf.txt ({OpisBledu.Z(ex)})."
            Return False
        End Try
    End Function

    Public Function DoTekstu() As String
        Dim w As New ZapisPlikuVb()
        w.Tekst(Folder)
        w.Tekst(RodzajMapy)
        w.Tekst(XDol)
        w.Tekst(YLewy)
        w.Tekst(XGora)
        w.Tekst(YPrawy)
        w.Tekst(BokSegmentuPx)
        w.Tekst(RozmiarPiksela)
        For i = 0 To 11
            w.Tekst(Warstwy(i))
        Next
        w.LiczbaCalkowita(LiczbaWarstw)
        w.Tekst(Format)
        w.Tekst(Prefiks)
        w.Logiczny(PobierajPowyzejOstatniego)
        w.Tekst(SrodekMapySzerokosc)
        w.Tekst(SrodekMapyDlugosc)
        w.Tekst(SkalaMapy)
        w.Tekst(Numeracja)
        w.LiczbaCalkowita(UkladEpsg)
        w.Logiczny(Przezroczystosc)
        w.Tekst(DataPobrania)
        w.Tekst(AdresSerwera)
        w.Tekst(KrycieWarstw)
        w.Tekst(AdresyWarstw)
        w.Tekst(ZbioryWarstw)
        w.Tekst(TrybyMieszaniaWarstw)
        w.Logiczny(TrekBuddy)
        If Not String.IsNullOrEmpty(WymaganaGeometria) OrElse Not String.IsNullOrEmpty(IdentyfikatorPlanu) Then
            w.Tekst(WymaganaGeometria)
            w.Tekst(IdentyfikatorPlanu)
        End If
        Return w.ToString()
    End Function

    Public Sub Zapisz(sciezka As String, kodowanie As Encoding)
        ZapisAtomowy.Tekst(sciezka, DoTekstu(), kodowanie)
    End Sub

    ''' <summary>Siatka segmentów sesji (pola zasięgu, rozmiaru piksela i boku segmentu).</summary>
    Public Function SiatkaSesji() As Siatka
        Dim bok As Double = LiczbaZPola(BokSegmentuPx)
        Dim bokZaokraglony As Integer = 0
        If Double.IsFinite(bok) AndAlso bok >= Integer.MinValue AndAlso bok <= Integer.MaxValue Then
            Dim r As Double = Math.Round(bok)
            If r >= Integer.MinValue AndAlso r <= Integer.MaxValue Then bokZaokraglony = CInt(r)
        End If
        Return New Siatka(New Zasieg(LiczbaZPola(XDol), LiczbaZPola(YLewy), LiczbaZPola(XGora), LiczbaZPola(YPrawy)),
                          LiczbaZPola(RozmiarPiksela), bokZaokraglony)
    End Function

    ''' <summary>
    ''' Czy segmenty tej sesji i sesji <paramref name="inna"/> mają te same nazwy, zasięgi i źródło (ta sama siatka, układ,
    ''' serwer, warstwy, sposób zapisu). Tylko wtedy pobieranie do folderu z segmentami drugiej sesji jest jej wznowieniem -
    ''' w przeciwnym razie segmenty o pokrywających się nazwach zostałyby uznane za pobrane, choć przedstawiają inny teren.
    ''' Zasięg porównywany jest po zaokrągleniu do pełnych segmentów (zasięg samego zaznaczenia może się różnić).
    ''' </summary>
    Public Function TaSamaSiatka(inna As KonfiguracjaSesji) As Boolean
        If inna Is Nothing Then Return False
        Dim a = SiatkaSesji(), b = inna.SiatkaSesji()
        If Not a.Poprawna OrElse Not b.Poprawna Then Return False
        If a.BokSegmentuPx <> b.BokSegmentuPx OrElse Not RowneLiczby(a.RozmiarPiksela, b.RozmiarPiksela) Then Return False
        If a.LiczbaKolumn <> b.LiczbaKolumn OrElse a.LiczbaWierszy <> b.LiczbaWierszy Then Return False
        If Not RowneLiczby(a.Obszar.XDol, b.Obszar.XDol) OrElse Not RowneLiczby(a.Obszar.YLewy, b.Obszar.YLewy) Then Return False
        If UkladEpsg <> inna.UkladEpsg OrElse Przezroczystosc <> inna.Przezroczystosc OrElse TrekBuddy <> inna.TrekBuddy Then Return False
        If Not String.Equals(Prefiks, inna.Prefiks, StringComparison.Ordinal) Then Return False
        If Siatka.StylZTekstu(Numeracja) <> Siatka.StylZTekstu(inna.Numeracja) Then Return False
        If Wms.RozszerzeniePliku(Format) <> Wms.RozszerzeniePliku(inna.Format) Then Return False
        'źródło: adres serwera (w starszych plikach brak - wtedy nazwa zbioru map) i lista warstw
        If AdresSerwera <> "" AndAlso inna.AdresSerwera <> "" Then
            If Not String.Equals(AdresSerwera, inna.AdresSerwera, StringComparison.OrdinalIgnoreCase) Then Return False
        ElseIf Not String.Equals(RodzajMapy, inna.RodzajMapy, StringComparison.OrdinalIgnoreCase) Then
            Return False
        End If
        If Not WybraneWarstwy().SequenceEqual(inna.WybraneWarstwy(), StringComparer.Ordinal) Then Return False
        'inne krycie warstw - segmenty wyglądają inaczej, wznowienie mieszałoby je z nowymi
        If Not KryciaWarstw().SequenceEqual(inna.KryciaWarstw()) Then Return False
        'inny tryb mieszania warstw - segmenty wyglądają inaczej, wznowienie mieszałoby je z nowymi
        If Not TrybyMieszaniaWarstwLista().SequenceEqual(inna.TrybyMieszaniaWarstwLista()) Then Return False
        'warstwy o tych samych nazwach z innych serwerów (brak adresu - plik starszej wersji, porównany wyżej zbiór map)
        Dim a1 = AdresyWybranychWarstw(), a2 = inna.AdresyWybranychWarstw()
        For i = 0 To Math.Min(a1.Count, a2.Count) - 1
            If a1(i) <> "" AndAlso a2(i) <> "" AndAlso Not String.Equals(a1(i), a2(i), StringComparison.OrdinalIgnoreCase) Then Return False
        Next
        If Not String.Equals(WymaganaGeometria, inna.WymaganaGeometria, StringComparison.OrdinalIgnoreCase) Then Return False
        'starszy conf.txt nie ma IdentyfikatorPlanu - porównujemy tylko gdy oba pliki go zapisują (zgodność wsteczna)
        If IdentyfikatorPlanu <> "" AndAlso inna.IdentyfikatorPlanu <> "" AndAlso
           Not String.Equals(IdentyfikatorPlanu, inna.IdentyfikatorPlanu, StringComparison.OrdinalIgnoreCase) Then Return False
        Return True
    End Function

    ''' <summary>Krycie kolejnych wybranych warstw (procent) wg pola KrycieWarstw.</summary>
    Public Function KryciaWarstw() As List(Of Integer)
        Return ZestawWarstw.KryciaZTekstu(KrycieWarstw, WybraneWarstwy().Count)
    End Function

    ''' <summary>Tryby mieszania kolejnych wybranych warstw wg pola TrybyMieszaniaWarstw.</summary>
    Public Function TrybyMieszaniaWarstwLista() As List(Of TrybMieszania)
        Return ZestawWarstw.TrybyMieszaniaZTekstu(TrybyMieszaniaWarstw, WybraneWarstwy().Count)
    End Function

    ''' <summary>Wybrane warstwy z kryciem i trybami mieszania.</summary>
    Public Function WybranyZestaw() As ZestawWarstw
        Dim n As Integer = WybraneWarstwy().Count
        Return ZestawWarstw.ZNazw(WybraneWarstwy(), KrycieWarstw, AdresyWybranychWarstw(), ZestawWarstw.Rozdziel(ZbioryWarstw, n, RodzajMapy), TrybyMieszaniaWarstw)
    End Function

    ''' <summary>Adresy serwerów kolejnych wybranych warstw (brak w polu - adres serwera sesji).</summary>
    Public Function AdresyWybranychWarstw() As List(Of String)
        Return ZestawWarstw.Rozdziel(AdresyWarstw, WybraneWarstwy().Count, AdresSerwera)
    End Function

    ''' <summary>
    ''' Sprawdza przedrostek nazw segmentów; zwraca opis błędu albo pusty tekst. Przedrostek staje się początkiem
    ''' nazwy pliku, więc znaki niedozwolone w nazwach plików lub dwukropek (np. "a:b" - ścieżka względem dysku A:)
    ''' kierowałyby zapis segmentów poza folder sesji albo uniemożliwiały go.
    ''' </summary>
    Public Shared Function BladPrzedrostka(prefiks As String) As String
        Dim p As String = If(prefiks, "")
        Dim niedozwolone = Path.GetInvalidFileNameChars().Concat({":"c, "\"c, "/"c, "*"c, "?"c, """"c, "<"c, ">"c, "|"c}).Distinct().ToArray()
        Dim i As Integer = p.IndexOfAny(niedozwolone)
        If i >= 0 Then
            Dim znak As Char = p(i)
            Return "Przedrostek nazw segmentów zawiera niedozwolony znak " &
                   If(Char.IsControl(znak), "sterujący", "'" & znak & "'") & ". Nie używaj znaków \ / : * ? "" < > |."
        End If
        If p.Length > 50 Then Return "Przedrostek nazw segmentów może mieć najwyżej 50 znaków."
        Return ""
    End Function

    ''' <summary>Niepuste nazwy wybranych warstw w kolejności nakładania.</summary>
    Public Function WybraneWarstwy() As List(Of String)
        Dim lista As New List(Of String)
        For i = 0 To Math.Min(LiczbaWarstw, Warstwy.Length) - 1
            If Not String.IsNullOrEmpty(Warstwy(i)) Then lista.Add(Warstwy(i))
        Next
        Return lista
    End Function

    ''' <summary>
    ''' Liczba plików segmentów w folderze, których nazwy mogą pokrywać się z segmentami tej sesji
    ''' (przedrostek i rozszerzenie segmentów tej sesji).
    ''' </summary>
    Public Function LiczbaPlikowSegmentow(folder As String) As Integer
        If String.IsNullOrEmpty(folder) OrElse Not Directory.Exists(folder) Then Return 0
        Try
            Return Directory.GetFiles(folder, If(Prefiks, "") & "*." & Wms.RozszerzeniePliku(Format)).Length
        Catch
            Return 0
        End Try
    End Function

    Private Shared Function LiczbaZPola(tekst As String) As Double
        Dim wynik As Double
        If Double.TryParse(If(tekst, "").Trim().Replace(","c, "."c), NumberStyles.Float, CultureInfo.InvariantCulture, wynik) Then Return wynik
        Return Double.NaN
    End Function

    Private Shared Function RowneLiczby(a As Double, b As Double) As Boolean
        Return Math.Abs(a - b) <= 0.000000001 * Math.Max(1, Math.Max(Math.Abs(a), Math.Abs(b)))
    End Function

    ''' <summary>
    ''' Bezpieczna i czytelna nazwa podfolderu nowej sesji w katalogu download, np. "sesja_orto_2026-11-16_221530"
    ''' lub "sesja_2026-11-16_221530".
    ''' </summary>
    Public Shared Function ProponowanaNazwaFolderuSesji(zbior As String, Optional moment As Nullable(Of DateTime) = Nothing) As String
        Dim data = If(moment.HasValue, moment.Value, DateTime.Now)
        Dim znacznikCzasu = data.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)
        Dim czystyZbior As String = ""
        If Not String.IsNullOrWhiteSpace(zbior) Then
            Dim bezZnakow = System.Text.RegularExpressions.Regex.Replace(zbior.Trim(), "[^a-zA-Z0-9_\-+]", "_")
            bezZnakow = System.Text.RegularExpressions.Regex.Replace(bezZnakow, "_+", "_").Trim("_"c)
            If bezZnakow.Length > 35 Then bezZnakow = bezZnakow.Substring(0, 35).TrimEnd("_"c, "+"c)
            czystyZbior = bezZnakow
        End If
        If czystyZbior <> "" Then
            Return "sesja_" & czystyZbior & "_" & znacznikCzasu
        Else
            Return "sesja_" & znacznikCzasu
        End If
    End Function

    ''' <summary>
    ''' Wyszukuje najnowszy folder sesji (zawierający conf.txt) w podanym katalogu nadrzędnym (np. download).
    ''' Sprawdza podkatalogi wg daty modyfikacji conf.txt/folderu, a jeśli brak podkatalogów z conf.txt,
    ''' sprawdza czy w samym katalogu nadrzędnym znajduje się conf.txt (zgodność ze starszymi wersjami).
    ''' Zwraca pusty ciąg, jeśli nie znaleziono żadnej sesji.
    ''' </summary>
    ''' <summary>
    ''' Ostatnie sesje z katalogu download (podfoldery z conf.txt i sam katalog dawnej wersji), od najnowszej wg daty
    ''' zapisu conf.txt - menu „Ostatnie sesje” (audyt ER-12: powrót do sesji wymagał szukania folderu w oknie wyboru).
    ''' </summary>
    Public Shared Function OstatnieFolderySesji(katalogNadrzedny As String, liczba As Integer) As List(Of String)
        Dim kandydaci As New List(Of KeyValuePair(Of String, DateTime))()
        If String.IsNullOrWhiteSpace(katalogNadrzedny) OrElse Not Directory.Exists(katalogNadrzedny) OrElse liczba <= 0 Then Return New List(Of String)()
        Try
            For Each pod In Directory.GetDirectories(katalogNadrzedny)
                Dim plikConf = Path.Combine(pod, "conf.txt")
                If File.Exists(plikConf) Then kandydaci.Add(New KeyValuePair(Of String, DateTime)(pod.TrimEnd("\"c, "/"c) & "\", File.GetLastWriteTimeUtc(plikConf)))
            Next
            Dim glownyConf = Path.Combine(katalogNadrzedny, "conf.txt")
            If File.Exists(glownyConf) Then
                kandydaci.Add(New KeyValuePair(Of String, DateTime)(katalogNadrzedny.TrimEnd("\"c, "/"c) & "\", File.GetLastWriteTimeUtc(glownyConf)))
            End If
        Catch ex As IOException
        Catch ex As UnauthorizedAccessException
        End Try
        Return kandydaci.OrderByDescending(Function(k) k.Value).Take(liczba).Select(Function(k) k.Key).ToList()
    End Function

    Public Shared Function NajnowszyFolderSesji(katalogNadrzedny As String) As String
        If String.IsNullOrWhiteSpace(katalogNadrzedny) OrElse Not Directory.Exists(katalogNadrzedny) Then Return ""

        Dim kandydaci As New List(Of KeyValuePair(Of String, DateTime))()
        Try
            For Each pod In Directory.GetDirectories(katalogNadrzedny)
                Dim plikConf = Path.Combine(pod, "conf.txt")
                If File.Exists(plikConf) Then
                    Dim czas = File.GetLastWriteTimeUtc(plikConf)
                    kandydaci.Add(New KeyValuePair(Of String, DateTime)(pod.TrimEnd("\"c, "/"c) & "\", czas))
                End If
            Next
        Catch
        End Try

        'sesja starszej wersji w samym katalogu nadrzędnym też jest kandydatem - dawniej pomijano ją, gdy istniał
        'jakikolwiek podfolder sesji, nawet starszy od niej
        Dim glownyConf = Path.Combine(katalogNadrzedny, "conf.txt")
        If File.Exists(glownyConf) Then
            kandydaci.Add(New KeyValuePair(Of String, DateTime)(katalogNadrzedny.TrimEnd("\"c, "/"c) & "\", File.GetLastWriteTimeUtc(glownyConf)))
        End If

        If kandydaci.Count > 0 Then
            Return kandydaci.OrderByDescending(Function(k) k.Value).First().Key
        End If

        Return ""
    End Function

    ''' <summary>
    ''' Folder sesji do wczytania przy starcie programu wg folderu zapamiętanego w lastsettings.txt: zapamiętany folder
    ''' z conf.txt; pusty ciąg (nowa sesja), gdy zapamiętany jest sam katalog download bez conf.txt - tak zapisuje go
    ''' Nowa sesja. Dawniej taki zapis traktowano jak brak zapisu i wczytywano najnowszą sesję z download, więc po
    ''' Nowej sesji i ponownym uruchomieniu wracała poprzednia sesja. W pozostałych przypadkach (brak zapisu, folder
    ''' usunięty) - najnowsza sesja z katalogu download.
    ''' </summary>
    Public Shared Function FolderSesjiDoWczytania(zapamietany As String, katalogDownload As String) As String
        If Not String.IsNullOrWhiteSpace(zapamietany) Then
            If Directory.Exists(zapamietany) AndAlso File.Exists(Path.Combine(zapamietany, "conf.txt")) Then
                Return zapamietany.TrimEnd("\"c, "/"c) & "\"
            End If
            If Not String.IsNullOrWhiteSpace(katalogDownload) AndAlso
               String.Equals(PelnaSciezka(zapamietany), PelnaSciezka(katalogDownload), StringComparison.OrdinalIgnoreCase) Then
                Return ""
            End If
        End If
        Return NajnowszyFolderSesji(katalogDownload)
    End Function

    ''' <summary>Pliki, które program zapisuje w folderze sesji obok segmentów.</summary>
    Private Shared ReadOnly PlikiPomocniczeSesji As String() =
        {"conf.txt", "obszar.json", "stan_segmentow.json", "korytarz.txt", "error.txt", "siatka_heksagonalna.txt", "siatka_kilometrowa.txt"}

    ''' <summary>
    ''' Wybiera z listy plików folderu te, które utworzyło pobieranie sesji: segmenty (przedrostek + numer według
    ''' <paramref name="styl"/> albo nazwa TrekBuddy przedrostek_x_y) z dowolnymi rozszerzeniami, czyli także pliki
    ''' georeferencji (.map, .kml, .jgw, .prj, .aux.xml…), oraz conf.txt i pliki pomocnicze sesji.
    ''' Dawniej „Usuń pobrane” przenosiło do Kosza wszystkie pliki folderu, także obce pliki użytkownika (IN-G04).
    ''' </summary>
    Public Shared Function PlikiPobranejSesji(pliki As IEnumerable(Of String), prefiks As String, styl As StylNumeracji) As List(Of String)
        Dim wynik As New List(Of String)()
        If pliki Is Nothing Then Return wynik
        prefiks = If(prefiks, "")
        Dim wzorNumeru As String = If(styl = StylNumeracji.WierszKolumna, "^\d{2,}_\d{2,}$", "^\d+$")
        For Each sciezka In pliki
            If String.IsNullOrEmpty(sciezka) Then Continue For
            Dim nazwa = Path.GetFileName(sciezka)
            If PlikiPomocniczeSesji.Contains(nazwa, StringComparer.OrdinalIgnoreCase) Then
                wynik.Add(sciezka)
                Continue For
            End If
            If Not nazwa.StartsWith(prefiks, StringComparison.OrdinalIgnoreCase) Then Continue For
            Dim reszta = nazwa.Substring(prefiks.Length)
            Dim kropka = reszta.IndexOf("."c)
            If kropka <= 0 Then Continue For
            Dim numer = reszta.Substring(0, kropka)
            If System.Text.RegularExpressions.Regex.IsMatch(numer, wzorNumeru, System.Text.RegularExpressions.RegexOptions.CultureInvariant) OrElse
               System.Text.RegularExpressions.Regex.IsMatch(numer, "^_\d+_\d+$", System.Text.RegularExpressions.RegexOptions.CultureInvariant) Then
                wynik.Add(sciezka)
            End If
        Next
        Return wynik
    End Function

    Private Shared Function PelnaSciezka(sciezka As String) As String
        Try
            Return Path.GetFullPath(sciezka).TrimEnd("\"c, "/"c)
        Catch
            Return sciezka.TrimEnd("\"c, "/"c)
        End Try
    End Function

End Class

''' <summary>
''' Plik ustawień programu (lastsettings.txt): pary wierszy "nazwa ustawienia" / "wartość".
''' Odczyt po nazwach, a nie po kolejności - brak lub dodanie ustawienia nie przesuwa pozostałych wartości.
''' </summary>
Public Class PlikUstawien

    ''' <summary>
    ''' Plik ustawień z danymi binarnymi albo bez wpisu „folder segmentow” (pierwszego we wszystkich wersjach programu,
    ''' także sprzed 3.12, które nie zapisywały np. wpisu „format”).
    ''' </summary>
    Public Shared Function WygladaNaUszkodzony(tekst As String) As Boolean
        If String.IsNullOrEmpty(tekst) Then Return True
        If tekst.IndexOf("folder segmentow", StringComparison.OrdinalIgnoreCase) < 0 Then Return True
        For Each z As Char In tekst
            If AscW(z) < 32 AndAlso z <> ChrW(13) AndAlso z <> ChrW(10) AndAlso z <> ChrW(9) Then Return True
        Next
        Return False
    End Function

    Private ReadOnly _wartosci As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _kolejnosc As New List(Of String)

    Public Shared Function Wczytaj(sciezka As String, kodowanie As Encoding) As PlikUstawien
        Dim u As New PlikUstawien()
        Dim linie() As String = File.ReadAllLines(sciezka, kodowanie)
        For i = 0 To linie.Length - 2 Step 2
            u.Ustaw(linie(i).Trim(), linie(i + 1).Trim())
        Next
        Return u
    End Function

    Public Sub Ustaw(nazwa As String, wartosc As String)
        If Not _wartosci.ContainsKey(nazwa) Then _kolejnosc.Add(nazwa)
        'plik to pary wierszy "nazwa" / "wartość" - znak końca wiersza w wartości przesunąłby wszystkie dalsze pary
        _wartosci(nazwa) = If(wartosc, "").Replace(ChrW(13), " ").Replace(ChrW(10), " ")
    End Sub

    Public Sub Ustaw(nazwa As String, wartosc As Boolean)
        Ustaw(nazwa, If(wartosc, "True", "False"))
    End Sub

    Public Sub Ustaw(nazwa As String, wartosc As Integer)
        Ustaw(nazwa, wartosc.ToString(CultureInfo.InvariantCulture))
    End Sub

    ''' <summary>Liczba zapisywana z kropką dziesiętną niezależnie od ustawień regionalnych.</summary>
    Public Sub Ustaw(nazwa As String, wartosc As Double)
        Ustaw(nazwa, wartosc.ToString("R", CultureInfo.InvariantCulture))
    End Sub

    ''' <summary>Liczba z kropką dziesiętną; gdy brak lub nie jest liczbą - wartość domyślna.</summary>
    Public Function Liczba(nazwa As String, domyslna As Double) As Double
        Dim w As String = Nothing
        Dim wynik As Double
        If _wartosci.TryGetValue(nazwa, w) AndAlso Double.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, wynik) AndAlso
           Not Double.IsNaN(wynik) AndAlso Not Double.IsInfinity(wynik) Then Return wynik
        Return domyslna
    End Function

    Public Function Zawiera(nazwa As String) As Boolean
        Return _wartosci.ContainsKey(nazwa)
    End Function

    ''' <summary>Wartość tekstowa; gdy brak lub pusta - wartość domyślna.</summary>
    Public Function Tekst(nazwa As String, domyslna As String) As String
        Dim w As String = Nothing
        If _wartosci.TryGetValue(nazwa, w) AndAlso w <> "" Then Return w
        Return domyslna
    End Function

    Public Function Logiczna(nazwa As String, domyslna As Boolean) As Boolean
        Dim w As String = Nothing
        Dim wynik As Boolean
        If _wartosci.TryGetValue(nazwa, w) AndAlso Boolean.TryParse(w, wynik) Then Return wynik
        Return domyslna
    End Function

    Public Function Calkowita(nazwa As String, domyslna As Integer) As Integer
        Dim w As String = Nothing
        Dim wynik As Integer
        If _wartosci.TryGetValue(nazwa, w) AndAlso Integer.TryParse(w, NumberStyles.Integer, CultureInfo.InvariantCulture, wynik) Then Return wynik
        Return domyslna
    End Function

    Public Function DoTekstu() As String
        Dim sb As New StringBuilder()
        For Each nazwa In _kolejnosc
            sb.Append(nazwa).Append((ChrW(13) & ChrW(10))).Append(_wartosci(nazwa)).Append((ChrW(13) & ChrW(10)))
        Next
        Return sb.ToString()
    End Function

    Public Sub Zapisz(sciezka As String, kodowanie As Encoding)
        ZapisAtomowy.Tekst(sciezka, DoTekstu(), kodowanie)
    End Sub

End Class

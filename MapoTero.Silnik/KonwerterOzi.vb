'Copyright (C) <2026>  pajakt
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Data.SQLite
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Globalization
Imports System.IO
Imports System.Threading
Imports MapoTero.Core

''' <summary>Docelowy format eksportu dla konwertera map OziExplorer (.map).</summary>
Public Enum FormatKonwersjiOzi
    Jnx
    Kmz
    Mbtiles
    SQLiteDB
    OruxMaps
    ''' <summary>GeoPackage z kaflami (QField, Mergin Maps, QGIS).</summary>
    GeoPackage
End Enum

''' <summary>Postęp konwersji hurtowej wielu arkuszy OziExplorer.</summary>
Public Class RaportPostepuWsadowego
    Public Property IndeksPliku As Integer
    Public Property LaczniePlikow As Integer
    Public Property NazwaPliku As String = ""
    Public Property ProcentPliku As Integer
    Public Property ProcentCalkowity As Integer
    Public Property StatusTekst As String = ""
End Class

''' <summary>Podsumowanie konwersji hurtowej wielu arkuszy OziExplorer.</summary>
Public Class WynikKonwersjiWsadowej
    Public Property LaczniePlikow As Integer
    Public Property Sukcesy As Integer
    Public Property Pominiete As Integer
    Public Property Bledy As New List(Of String)()
    Public Property WygenerowanePliki As New List(Of String)()
End Class

''' <summary>
''' Silnik konwersji kalibrowanych map OziExplorer (.map) do formatów kafelkowych (KMZ, JNX, MBTiles, SQLiteDB, OruxMaps, GeoPackage).
''' </summary>
Public NotInheritable Class KonwerterOzi

    Private Sub New()
    End Sub

    Friend Const PoziomyPrzegladowe As Integer = 4
    ''' <summary>Limit kafli pliku JNX w odbiornikach Garmin.</summary>
    Friend Const MaksKafliJnx As Integer = 50000

    ''' <summary>Rozszerzenie pliku wynikowego; OruxMaps - pusty (wynikiem jest folder mapy).</summary>
    Public Shared Function RozszerzenieWyniku(format As FormatKonwersjiOzi) As String
        Select Case format
            Case FormatKonwersjiOzi.Jnx : Return ".jnx"
            Case FormatKonwersjiOzi.Kmz : Return ".kmz"
            Case FormatKonwersjiOzi.SQLiteDB : Return ".sqlitedb"
            Case FormatKonwersjiOzi.OruxMaps : Return ""
            Case FormatKonwersjiOzi.GeoPackage : Return ".gpkg"
            Case Else : Return ".mbtiles"
        End Select
    End Function

    ''' <summary>Konwersja jednej mapy do wybranego formatu (okno i tryb wsadowy).</summary>
    Public Shared Sub Konwertuj(ozi As PlikKalibracjiOzi, format As FormatKonwersjiOzi, sciezka As String, kolejnosc As Integer,
                                jakosc As Integer, podzialKmz As Boolean, korekta As OpcjeKorekcjiMip,
                                postep As IProgress(Of Integer), token As CancellationToken)
        Dim rodzaj As RodzajEksportu
        Select Case format
            Case FormatKonwersjiOzi.Kmz : rodzaj = RodzajEksportu.Kmz
            Case FormatKonwersjiOzi.Jnx : rodzaj = RodzajEksportu.Jnx
            Case FormatKonwersjiOzi.SQLiteDB : rodzaj = RodzajEksportu.SQLiteDB
            Case FormatKonwersjiOzi.OruxMaps : rodzaj = RodzajEksportu.OruxMaps
            Case FormatKonwersjiOzi.GeoPackage : rodzaj = RodzajEksportu.GeoPackage
            Case Else : rodzaj = RodzajEksportu.MBTiles
        End Select
        ' wynik powstaje w folderze tymczasowym i zastępuje poprzedni dopiero po udanej konwersji - dawniej przerwanie
        ' lub błąd usuwały poprzedni plik wynikowy (MT-058)
        Dim z As New ZadanieEksportu With {.Rodzaj = rodzaj, .Plik = sciezka}
        EksportMapy.EksportujWFolderzeRoboczym(z, token,
            Sub()
                If rodzaj = RodzajEksportu.Kmz Then
                    KonwertujDoKmz(ozi, z.Plik, kolejnosc, jakosc, podzialKmz, postep, token, korekta)
                ElseIf rodzaj = RodzajEksportu.Jnx Then
                    KonwertujDoJnx(ozi, z.Plik, kolejnosc, jakosc, postep, token, korekta)
                Else
                    KonwertujDoBazyKafli(ozi, rodzaj, z.Plik, jakosc, postep, token, korekta)
                End If
            End Sub)
    End Sub

    ''' <summary>Wyszukuje wszystkie pliki kalibracji .map w podanym folderze (w bieżącym lub podfolderach).</summary>
    Public Shared Function ZnajdzPlikiMapWFolderze(sciezkaFolderu As String) As List(Of String)
        If String.IsNullOrWhiteSpace(sciezkaFolderu) OrElse Not Directory.Exists(sciezkaFolderu) Then
            Return New List(Of String)()
        End If
        'podfoldery bez dostępu (np. skróty "Moja muzyka" w Dokumentach, "Dane aplikacji") są pomijane -
        'wcześniej wyjątek UnauthorizedAccessException przerywał wyszukiwanie po upuszczeniu takiego folderu na okno
        Dim opcje As New EnumerationOptions With {.IgnoreInaccessible = True, .RecurseSubdirectories = False, .MatchCasing = MatchCasing.CaseInsensitive}
        Dim pliki = Directory.GetFiles(sciezkaFolderu, "*.map", opcje).Where(AddressOf CzyPlikKalibracjiOzi).OrderBy(Function(f) f).ToList()
        If pliki.Count = 0 Then
            opcje.RecurseSubdirectories = True
            pliki = Directory.GetFiles(sciezkaFolderu, "*.map", opcje).Where(AddressOf CzyPlikKalibracjiOzi).OrderBy(Function(f) f).ToList()
        End If
        Return pliki
    End Function

    ''' <summary>
    ''' Czy plik .map jest kalibracją OziExplorera (pierwszy wiersz "OziExplorer Map Data File"). Rozszerzenie .map mają też
    ''' mapy źródeł JavaScript (*.js.map), pliki MapServera i MapInfo - w folderze Dokumenty było ich kilkaset.
    ''' </summary>
    Public Shared Function CzyPlikKalibracjiOzi(sciezka As String) As Boolean
        Try
            Dim bufor(63) As Byte
            Dim n As Integer
            Using fs As New FileStream(sciezka, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                n = fs.Read(bufor, 0, bufor.Length)
            End Using
            Dim poczatek = System.Text.Encoding.UTF8.GetString(bufor, 0, n).TrimStart(ChrW(&HFEFF), " "c)
            Return poczatek.StartsWith("OziExplorer Map Data File", StringComparison.OrdinalIgnoreCase)
        Catch
            Return False
        End Try
    End Function

    ''' <summary>Poziom Web Mercator odpowiadający rozdzielczości skanu (10-18).</summary>
    Friend Shared Function PoziomSzczegolowy(ozi As PlikKalibracjiOzi) As Integer
        Dim mPerPx = ozi.RozdzielczoscMetrowNaPiksel
        If mPerPx <= 0 Then mPerPx = 2.5
        Dim srodekSz = (ozi.ZasiegWgs84.Polnoc + ozi.ZasiegWgs84.Poludnie) / 2.0
        Dim z = CInt(Math.Round(Math.Log(156543.03392 * Math.Cos(srodekSz * Math.PI / 180.0) / mPerPx) / Math.Log(2)))
        Return Math.Max(10, Math.Min(18, z))
    End Function

    ''' <summary>
    ''' Rysuje na kaflu fragment skanu. Kafel opisuje funkcja geoDoUv (WGS84 -> piksel kafla). Fragment skanu pod kaflem
    ''' jest wycinany i rysowany przekształceniem afinicznym wyznaczonym lokalnie z kalibracji - kafel uwzględnia obrót
    ''' mapy i nieliniowe modele kalibracji, a GDI+ nie przetwarza całego skanu przy każdym kaflu.
    ''' Duże wycinki (poziomy przeglądowe) są dzielone na ćwiartki.
    ''' </summary>
    ''' <returns>False, gdy kafel nie zachodzi na skan.</returns>
    Friend Shared Function RysujFragment(g As Graphics, src As Bitmap, ozi As PlikKalibracjiOzi,
                                         polnoc As Double, poludnie As Double, wschod As Double, zachod As Double,
                                         geoDoUv As Func(Of Double, Double, PointF), Optional glebokosc As Integer = 0) As Boolean
        Dim t = ozi.Transformacja
        Dim minX = Double.MaxValue, maxX = Double.MinValue, minY = Double.MaxValue, maxY = Double.MinValue
        For i = 0 To 4
            Dim f = i / 4.0
            Dim szer = poludnie + (polnoc - poludnie) * f
            Dim dl = zachod + (wschod - zachod) * f
            For Each p In {t.GeoDoPiksel(polnoc, dl), t.GeoDoPiksel(poludnie, dl), t.GeoDoPiksel(szer, zachod), t.GeoDoPiksel(szer, wschod)}
                minX = Math.Min(minX, p.Item1) : maxX = Math.Max(maxX, p.Item1)
                minY = Math.Min(minY, p.Item2) : maxY = Math.Max(maxY, p.Item2)
            Next
        Next
        Dim w = src.Width, h = src.Height
        If maxX < 0 OrElse maxY < 0 OrElse minX > w OrElse minY > h Then Return False

        If glebokosc < 3 AndAlso (maxX - minX > 1500 OrElse maxY - minY > 1500) Then
            Dim srSz = (polnoc + poludnie) / 2, srDl = (wschod + zachod) / 2
            Dim cwiartki = {
                New Double() {polnoc, srSz, srDl, zachod}, New Double() {polnoc, srSz, wschod, srDl},
                New Double() {srSz, poludnie, srDl, zachod}, New Double() {srSz, poludnie, wschod, srDl}}
            Dim narysowano = False
            For Each c In cwiartki
                Dim lg = geoDoUv(c(0), c(3)), pd = geoDoUv(c(1), c(2))
                Dim stan = g.Save()
                g.SetClip(RectangleF.FromLTRB(Math.Min(lg.X, pd.X), Math.Min(lg.Y, pd.Y), Math.Max(lg.X, pd.X), Math.Max(lg.Y, pd.Y)))
                If RysujFragment(g, src, ozi, c(0), c(1), c(2), c(3), geoDoUv, glebokosc + 1) Then narysowano = True
                g.Restore(stan)
            Next
            Return narysowano
        End If

        Dim x0 = Math.Max(0, CInt(Math.Floor(minX)) - 2)
        Dim y0 = Math.Max(0, CInt(Math.Floor(minY)) - 2)
        Dim x1 = Math.Min(w, CInt(Math.Ceiling(maxX)) + 2)
        Dim y1 = Math.Min(h, CInt(Math.Ceiling(maxY)) + 2)
        If x1 <= x0 OrElse y1 <= y0 Then Return False

        Dim gLG = t.PikselDoGeo(x0, y0), gPG = t.PikselDoGeo(x1, y0), gLD = t.PikselDoGeo(x0, y1)
        Dim punkty = {geoDoUv(gLG.Szerokosc, gLG.Dlugosc), geoDoUv(gPG.Szerokosc, gPG.Dlugosc), geoDoUv(gLD.Szerokosc, gLD.Dlugosc)}
        Using atr As New ImageAttributes()
            'odbicie krawędzi zamiast półprzezroczystej obwódki interpolacji na brzegu wycinka
            atr.SetWrapMode(Drawing2D.WrapMode.TileFlipXY)
            g.DrawImage(src, punkty, New RectangleF(x0, y0, x1 - x0, y1 - y0), GraphicsUnit.Pixel, atr)
        End Using
        Return True
    End Function

    ''' <summary>
    ''' Kafel Web Mercator 256 x 256 ze skanu, opcjonalnie z korektą obrazu; Nothing - kafel poza mapą. Przy wyostrzaniu
    ''' kafel rysowany jest z marginesem 1 px (wyostrzanie na brzegu korzysta z prawdziwych sąsiadów, jak w eksporcie).
    ''' </summary>
    Friend Shared Function KafelMercatora(src As Bitmap, ozi As PlikKalibracjiOzi, x As Integer, y As Integer, z As Integer,
                                          jakosc As Integer, Optional korekta As OpcjeKorekcjiMip = Nothing) As Byte()
        Dim zKorekta As Boolean = korekta IsNot Nothing AndAlso korekta.Wlaczona
        Dim m As Integer = If(zKorekta AndAlso korekta.Wyostrza, 1, 0)
        Dim bok As Integer = 256 + 2 * m
        Dim polnoc = WebMercator.Szerokosc(y * 256.0 - m, z)
        Dim poludnie = WebMercator.Szerokosc((y + 1) * 256.0 + m, z)
        Dim zachod = WebMercator.Dlugosc(x * 256.0 - m, z)
        Dim wschod = WebMercator.Dlugosc((x + 1) * 256.0 + m, z)
        Dim n = 256.0 * (1L << z)
        Dim geoDoUv = Function(lat As Double, lon As Double) As PointF
                          Dim fi = lat * Math.PI / 180.0
                          Dim u = (lon + 180.0) / 360.0 * n - x * 256.0 + m
                          Dim v = (1.0 - Math.Log(Math.Tan(fi) + 1.0 / Math.Cos(fi)) / Math.PI) / 2.0 * n - y * 256.0 + m
                          Return New PointF(CSng(u), CSng(v))
                      End Function
        Using kafelBmp As New Bitmap(bok, bok, PixelFormat.Format24bppRgb)
            Using g = Graphics.FromImage(kafelBmp)
                g.Clear(Color.White)
                g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
                g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                If Not RysujFragment(g, src, ozi, polnoc, poludnie, wschod, zachod, geoDoUv) Then Return Nothing
            End Using
            If Not zKorekta Then Return EksportMapy.Koduj(kafelBmp, False, jakosc)
            Dim piksele = NakladanieObrazow.PikseleBitmapy(kafelBmp)
            KorekcjaMip.Zastosuj(piksele, bok, bok, korekta)
            If m > 0 Then piksele = KorekcjaMip.Wytnij(piksele, bok, bok, m)
            Using wynik = NakladanieObrazow.DoBitmapy(piksele, 256, 256)
                Return EksportMapy.Koduj(wynik, False, jakosc)
            End Using
        End Using
    End Function

    ''' <summary>Kafle piramidy (od poziomu przeglądowego do szczegółowego) pokrywające zasięg mapy.</summary>
    Friend Shared Function KafleDoWygenerowania(ozi As PlikKalibracjiOzi) As List(Of KafelXYZ)
        Dim zMax = PoziomSzczegolowy(ozi)
        Dim zMin = Math.Max(8, zMax - PoziomyPrzegladowe)
        Dim lista As New List(Of KafelXYZ)
        For z = zMin To zMax
            Dim zakres = WebMercator.ZakresKafli(ozi.ZasiegWgs84, z)
            For y = zakres.Item2 To zakres.Item4
                For x = zakres.Item1 To zakres.Item3
                    lista.Add(New KafelXYZ(x, y, z))
                Next
            Next
        Next
        Return lista
    End Function

    ''' <summary>
    ''' Siatka kafli KMZ (1024 px) w stopniach dla zasięgu i rozdzielczości mapy. Bez podziału na tomy rozdzielczość
    ''' jest zmniejszana do najwyżej 100 kafli, bo tylu Garmin wyświetla z jednego pliku - dawniej powstawał plik,
    ''' którego urządzenie nie pokazywało w całości (MT-058).
    ''' </summary>
    Friend Shared Function SiatkaKafliKmz(zasieg As ProstokatGeo, mPerPx As Double, podzial As Boolean) As (StopnieSzer As Double, StopnieDl As Double, W As Integer, H As Integer, Kolumny As Integer, Wiersze As Integer)
        Const kRozmiar As Integer = 1024
        Dim srodekSz = (zasieg.Polnoc + zasieg.Poludnie) / 2.0
        Dim piksel = Math.Max(0.01, mPerPx)
        Do
            Dim stopnieSzer = piksel / 111132.95
            Dim stopnieDl = piksel / (111412.84 * Math.Cos(srodekSz * Math.PI / 180.0))
            Dim w = CInt(Math.Min(Integer.MaxValue, Math.Ceiling((zasieg.Wschod - zasieg.Zachod) / stopnieDl)))
            Dim h = CInt(Math.Min(Integer.MaxValue, Math.Ceiling((zasieg.Polnoc - zasieg.Poludnie) / stopnieSzer)))
            Dim kolumny = CInt(Math.Ceiling(w / CDbl(kRozmiar)))
            Dim wiersze = CInt(Math.Ceiling(h / CDbl(kRozmiar)))
            If podzial OrElse CLng(kolumny) * wiersze <= 100 Then Return (stopnieSzer, stopnieDl, w, h, kolumny, wiersze)
            piksel *= 1.05
        Loop
    End Function

    Friend Shared Sub KonwertujDoKmz(ozi As PlikKalibracjiOzi, plikWyjsciowy As String,
                                      kolejnosc As Integer, jakosc As Integer, podzial As Boolean,
                                      postep As IProgress(Of Integer), token As CancellationToken,
                                      Optional korekta As OpcjeKorekcjiMip = Nothing)
        'KMZ: kafle w siatce szerokości i długości geograficznej (Garmin nie obraca obrazu w LatLonBox) - skan jest
        'przerysowywany do tej siatki; wcześniej prostokąty zasięgu kafli skanu przesuwały obrócone mapy
        Using srcBmp As New Bitmap(ozi.PlikObrazu)
            Dim zasieg = ozi.ZasiegWgs84
            Dim mPerPx = If(ozi.RozdzielczoscMetrowNaPiksel > 0, ozi.RozdzielczoscMetrowNaPiksel, 2.5)
            Const kRozmiar As Integer = 1024
            Dim plan = SiatkaKafliKmz(zasieg, mPerPx, podzial)
            Dim stopnieSzer = plan.StopnieSzer, stopnieDl = plan.StopnieDl
            Dim w = plan.W, h = plan.H, cols = plan.Kolumny, rows = plan.Wiersze
            Dim lacznieKafli = cols * rows

            Dim maxKafliNaTom = If(podzial, 100, Integer.MaxValue)
            Dim liczbaTomow = CInt(Math.Ceiling(lacznieKafli / CDbl(maxKafliNaTom)))

            Dim biezacyTom = 1
            Dim kafliWTomie = 0
            Dim sciezkaTomu = If(liczbaTomow > 1, EksportMapy.NazwaPlikuTomu(plikWyjsciowy, biezacyTom, liczbaTomow), plikWyjsciowy)
            Dim tytul = If(String.IsNullOrEmpty(ozi.Tytul), Path.GetFileNameWithoutExtension(plikWyjsciowy), ozi.Tytul)
            Dim zapisKmz As New ZapisKmz(sciezkaTomu, tytul, kolejnosc)
            Dim utworzone As New List(Of String) From {sciezkaTomu}
            Dim zapisane = 0

            Try
                Dim licznik = 0
                For r = 0 To rows - 1
                    For c = 0 To cols - 1
                        token.ThrowIfCancellationRequested()
                        Dim kSzer = Math.Min(kRozmiar, w - c * kRozmiar)
                        Dim kWys = Math.Min(kRozmiar, h - r * kRozmiar)
                        Dim n = zasieg.Polnoc - r * kRozmiar * stopnieSzer
                        Dim s = n - kWys * stopnieSzer
                        Dim we = zasieg.Zachod + c * kRozmiar * stopnieDl
                        Dim ea = we + kSzer * stopnieDl
                        Dim geoDoUv = Function(lat As Double, lon As Double) New PointF(CSng((lon - we) / stopnieDl), CSng((n - lat) / stopnieSzer))

                        Using kafelBmp As New Bitmap(kSzer, kWys, PixelFormat.Format24bppRgb)
                            Dim jestTresc As Boolean
                            Using g = Graphics.FromImage(kafelBmp)
                                g.Clear(Color.White)
                                g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
                                g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                                jestTresc = RysujFragment(g, srcBmp, ozi, n, s, ea, we, geoDoUv)
                            End Using
                            If jestTresc Then
                                'kafle KMZ do 1024 px - korekta bez marginesu (styk kafli co 1024 px)
                                If korekta IsNot Nothing AndAlso korekta.Wlaczona Then NakladanieObrazow.ZastosujKorekcjeMip(kafelBmp, korekta)
                                Dim jpeg = EksportMapy.Koduj(kafelBmp, False, jakosc)
                                If kafliWTomie >= maxKafliNaTom Then
                                    zapisKmz.Zakoncz()
                                    zapisKmz.Dispose()
                                    biezacyTom += 1
                                    kafliWTomie = 0
                                    sciezkaTomu = EksportMapy.NazwaPlikuTomu(plikWyjsciowy, biezacyTom, liczbaTomow)
                                    zapisKmz = New ZapisKmz(sciezkaTomu, tytul, kolejnosc)
                                    utworzone.Add(sciezkaTomu)
                                End If
                                Dim nazwaKafla = String.Format(CultureInfo.InvariantCulture, "tile_{0:00}_{1:00}.jpg", r, c)
                                zapisKmz.DodajKafel(nazwaKafla, jpeg, New ProstokatGeo(n, s, ea, we))
                                kafliWTomie += 1
                                zapisane += 1
                            End If
                        End Using

                        licznik += 1
                        postep?.Report(CInt(licznik * 100L / lacznieKafli))
                    Next
                Next
                If zapisane = 0 Then Throw New InvalidOperationException("Nie wygenerowano żadnych kafli - kalibracja nie pokrywa obrazu mapy.")
                zapisKmz.Zakoncz()
                zapisKmz.Dispose()
                ' liczba tomów była szacowana razem z pustymi kaflami (obrócona mapa) - nazwy poprawiane do faktycznej
                ' liczby, inaczej powstawał np. „_tom02_z_03” bez tomu 3 (MT-058)
                If liczbaTomow > 1 AndAlso biezacyTom < liczbaTomow Then
                    For tom = 1 To biezacyTom
                        Dim stara = EksportMapy.NazwaPlikuTomu(plikWyjsciowy, tom, liczbaTomow)
                        Dim nowa = If(biezacyTom = 1, plikWyjsciowy, EksportMapy.NazwaPlikuTomu(plikWyjsciowy, tom, biezacyTom))
                        File.Move(stara, nowa, overwrite:=True)
                    Next
                End If
            Catch
                'anulowanie lub błąd: niedokończone tomy KMZ nie mogą zostać na dysku (wyglądałyby na gotową mapę)
                zapisKmz.Dispose()
                For Each plik In utworzone
                    UsunPlikBezpiecznie(plik)
                Next
                Throw
            End Try
        End Using
    End Sub

    Friend Shared Sub KonwertujDoJnx(ozi As PlikKalibracjiOzi, plikWyjsciowy As String,
                                      kolejnosc As Integer, jakosc As Integer,
                                      postep As IProgress(Of Integer), token As CancellationToken,
                                      Optional korekta As OpcjeKorekcjiMip = Nothing)
        Using srcBmp As New Bitmap(ozi.PlikObrazu)
            Dim kafle = KafleDoWygenerowania(ozi)
            If kafle.Count > MaksKafliJnx Then
                Throw New InvalidOperationException($"Mapa wymaga {kafle.Count} kafli, a plik JNX może mieć najwyżej {MaksKafliJnx}. Podziel skan na mniejsze arkusze.")
            End If
            Dim srodekSz = (ozi.ZasiegWgs84.Polnoc + ozi.ZasiegWgs84.Poludnie) / 2.0
            Using bufor As New BuforKafliJnx(plikWyjsciowy, srodekSz)
                Dim licznik = 0
                For Each k In kafle
                    token.ThrowIfCancellationRequested()
                    Dim dane = KafelMercatora(srcBmp, ozi, k.X, k.Y, k.Z, jakosc, korekta)
                    If dane IsNot Nothing Then
                        Dim zasieg As New ProstokatGeo(WebMercator.Szerokosc(k.Y * 256.0, k.Z), WebMercator.Szerokosc((k.Y + 1) * 256.0, k.Z),
                                                      WebMercator.Dlugosc((k.X + 1) * 256.0, k.Z), WebMercator.Dlugosc(k.X * 256.0, k.Z))
                        bufor.Dodaj(k.Z, zasieg, dane)
                    End If
                    licznik += 1
                    postep?.Report(CInt(licznik * 100L / kafle.Count))
                Next

                If bufor.Pusty Then
                    Throw New InvalidOperationException("Nie wygenerowano żadnych kafli - kalibracja nie pokrywa obrazu mapy.")
                End If

                Dim tytul = If(String.IsNullOrEmpty(ozi.Tytul), Path.GetFileNameWithoutExtension(plikWyjsciowy), ozi.Tytul)
                token.ThrowIfCancellationRequested()
                Try
                    bufor.Zapisz(plikWyjsciowy, tytul, kolejnosc, token)
                Catch
                    UsunPlikBezpiecznie(plikWyjsciowy)
                    Throw
                End Try
            End Using
        End Using
    End Sub

    Friend Shared Sub KonwertujDoMbtiles(ozi As PlikKalibracjiOzi, plikWyjsciowy As String,
                                          jakosc As Integer, postep As IProgress(Of Integer), token As CancellationToken,
                                          Optional korekta As OpcjeKorekcjiMip = Nothing)
        KonwertujDoBazyKafli(ozi, RodzajEksportu.MBTiles, plikWyjsciowy, jakosc, postep, token, korekta)
    End Sub

    ''' <summary>
    ''' Konwersja do bazy kafli Web Mercator (MBTiles, SQLiteDB, OruxMaps, GeoPackage - plikWyjsciowy to w OruxMaps folder mapy)
    ''' klasami zapisu z okna Eksport mapy.
    ''' </summary>
    Friend Shared Sub KonwertujDoBazyKafli(ozi As PlikKalibracjiOzi, rodzaj As RodzajEksportu, plikWyjsciowy As String,
                                            jakosc As Integer, postep As IProgress(Of Integer), token As CancellationToken,
                                            Optional korekta As OpcjeKorekcjiMip = Nothing)
        Using srcBmp As New Bitmap(ozi.PlikObrazu)
            Dim kafle = KafleDoWygenerowania(ozi)
            Dim zMax = kafle.Max(Function(k) k.Z)
            Dim zMin = kafle.Min(Function(k) k.Z)
            Dim tytul = If(String.IsNullOrEmpty(ozi.Tytul), Path.GetFileNameWithoutExtension(plikWyjsciowy.TrimEnd("\"c, "/"c)), ozi.Tytul)
            Dim z As New ZadanieEksportu With {.Rodzaj = rodzaj, .Plik = plikWyjsciowy, .Nazwa = tytul, .JakoscJpeg = jakosc,
                                               .PoziomMin = zMin, .PoziomMax = zMax}
            Try
                Dim magazyn As MagazynKafli
                If rodzaj = RodzajEksportu.MBTiles Then
                    magazyn = New MagazynMBTiles(plikWyjsciowy, New OpisMbtiles With {
                        .Nazwa = tytul, .Opis = "Konwersja z mapy OziExplorer (.map)", .PoziomMin = zMin, .PoziomMax = zMax, .Obszar = ozi.ZasiegWgs84})
                Else
                    magazyn = EksportMapy.UtworzMagazyn(z, ozi.ZasiegWgs84)
                End If
                Using magazyn
                    Dim licznik = 0
                    Dim zapisane = 0
                    Dim poziom = -1
                    For Each k In kafle
                        token.ThrowIfCancellationRequested()
                        'kafle uporządkowane poziomami - każdy poziom w osobnej transakcji, jak w eksporcie
                        If k.Z <> poziom Then
                            If poziom >= 0 Then magazyn.ZakonczPoziom()
                            poziom = k.Z
                            magazyn.RozpocznijPoziom(poziom)
                        End If
                        Dim dane = KafelMercatora(srcBmp, ozi, k.X, k.Y, k.Z, jakosc, korekta)
                        If dane IsNot Nothing Then
                            magazyn.Zapisz(k, dane)
                            zapisane += 1
                        End If
                        licznik += 1
                        postep?.Report(CInt(licznik * 100L / kafle.Count))
                    Next
                    If poziom >= 0 Then magazyn.ZakonczPoziom()
                    If zapisane = 0 Then Throw New InvalidOperationException("Nie wygenerowano żadnych kafli - kalibracja nie pokrywa obrazu mapy.")
                    magazyn.ZakonczZapis()
                End Using
            Catch
                'anulowanie lub błąd: niedokończona baza (z plikami -wal, -shm, w OruxMaps także folder) usuwana z dysku
                SQLiteConnection.ClearAllPools()
                Try
                    If rodzaj = RodzajEksportu.OruxMaps Then EksportMapy.UsunWynik(z) Else EksportMapy.UsunPlikBazy(plikWyjsciowy)
                Catch
                End Try
                Throw
            Finally
                SQLiteConnection.ClearAllPools()
            End Try
        End Using
    End Sub

    Private Shared Sub UsunPlikBezpiecznie(plik As String)
        Try
            If File.Exists(plik) Then File.Delete(plik)
        Catch
        End Try
    End Sub

    ''' <summary>Nazwa pliku wynikowego: nazwa pliku .map, przy powtórce poprzedzona nazwą folderu, a w ostateczności numerem.</summary>
    Friend Shared Function UnikalnaNazwaWyniku(plikMap As String, uzyte As HashSet(Of String),
                                               Optional zajetaNaDysku As Func(Of String, Boolean) = Nothing) As String
        Dim rdzen = Path.GetFileNameWithoutExtension(plikMap)
        Dim nazwa = rdzen
        If uzyte.Contains(nazwa) Then
            Dim folder = Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(plikMap)))
            If Not String.IsNullOrEmpty(folder) Then nazwa = folder & "_" & rdzen
        End If
        Dim numer = 2
        Dim kandydat = nazwa
        While uzyte.Contains(kandydat) OrElse If(zajetaNaDysku?.Invoke(kandydat), False)
            kandydat = nazwa & "_" & numer.ToString(CultureInfo.InvariantCulture)
            numer += 1
        End While
        uzyte.Add(kandydat)
        Return kandydat
    End Function

    ''' <summary>Konwertuje hurtowo listę plików kalibracji OziExplorer (.map) do wskazanego folderu.</summary>
    Public Shared Function KonwertujWsadowo(plikiMap As IEnumerable(Of String),
                                            folderWyjsciowy As String,
                                            format As FormatKonwersjiOzi,
                                            kolejnosc As Integer,
                                            jakosc As Integer,
                                            podzialKmz As Boolean,
                                            postep As IProgress(Of RaportPostepuWsadowego),
                                            token As CancellationToken,
                                            Optional korekta As OpcjeKorekcjiMip = Nothing) As WynikKonwersjiWsadowej
        If Not Directory.Exists(folderWyjsciowy) Then
            Directory.CreateDirectory(folderWyjsciowy)
        End If

        Dim lista = plikiMap.Where(Function(p) Not String.IsNullOrWhiteSpace(p)).ToList()
        Dim wynik As New WynikKonwersjiWsadowej With {.LaczniePlikow = lista.Count}
        Dim lacznie = lista.Count
        'mapy o tej samej nazwie z różnych podfolderów nie mogą nadpisać jednego pliku wynikowego
        Dim uzyteNazwy As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim rozszerzenie = RozszerzenieWyniku(format)
        ' Wybór folderu w trybie wsadowym nie pyta o nadpisanie poszczególnych map ani tomów.
        Dim zajetaNaDysku As Func(Of String, Boolean) =
            Function(nazwa)
                Dim sciezka = Path.Combine(folderWyjsciowy, nazwa & rozszerzenie)
                Return File.Exists(sciezka) OrElse Directory.Exists(sciezka) OrElse
                       (format = FormatKonwersjiOzi.Kmz AndAlso EksportMapy.IstniejaceTomyKmz(sciezka).Any())
            End Function

        For i = 0 To lacznie - 1
            token.ThrowIfCancellationRequested()
            Dim plikMap = lista(i)
            Dim nazwaPliku = Path.GetFileName(plikMap)
            Dim nrPliku = i + 1

            postep?.Report(New RaportPostepuWsadowego With {
                .IndeksPliku = nrPliku,
                .LaczniePlikow = lacznie,
                .NazwaPliku = nazwaPliku,
                .ProcentPliku = 0,
                .ProcentCalkowity = CInt(Math.Round((i / CDbl(Math.Max(1, lacznie))) * 100.0)),
                .StatusTekst = $"Wczytywanie [{nrPliku}/{lacznie}]: {nazwaPliku}..."
            })

            Try
                Dim ozi = PlikKalibracjiOzi.Wczytaj(plikMap)
                If Not ozi.PlikObrazuIstnieje Then
                    wynik.Pominiete += 1
                    wynik.Bledy.Add($"{nazwaPliku}: brak pliku obrazu rastrowego na dysku.")
                    Continue For
                End If

                Dim nazwaWyniku = UnikalnaNazwaWyniku(plikMap, uzyteNazwy, zajetaNaDysku)
                Dim sciezkaDocelowa = Path.Combine(folderWyjsciowy, nazwaWyniku & rozszerzenie)
                If ozi.DuzyBladKalibracji Then
                    wynik.Bledy.Add($"{nazwaPliku}: uwaga - duży błąd kalibracji (RMS {ozi.Transformacja.BladRmsMetry:0} m), mapa może być przesunięta.")
                End If
                If Not ozi.DatumObslugiwane Then
                    wynik.Bledy.Add($"{nazwaPliku}: uwaga - nieznany datum ({ozi.Datum}), współrzędne użyte bez korekty.")
                End If
                Dim biezacyIndeks = i

                ' raport synchroniczny: Progress bez kontekstu synchronizacji (wątek roboczy) wysyłał raporty na pulę wątków
                ' w dowolnej kolejności, więc pasek postępu cofał się po rozpoczęciu kolejnego pliku (MT-BUG-030)
                Dim postepPliku = New PostepBezposredni(Of Integer)(Sub(pct)
                                                              Dim calkowity = CInt(Math.Round(((biezacyIndeks + (pct / 100.0)) / CDbl(Math.Max(1, lacznie))) * 100.0))
                                                              postep?.Report(New RaportPostepuWsadowego With {
                                                                  .IndeksPliku = nrPliku,
                                                                  .LaczniePlikow = lacznie,
                                                                  .NazwaPliku = nazwaPliku,
                                                                  .ProcentPliku = pct,
                                                                  .ProcentCalkowity = Math.Min(99, calkowity),
                                                                  .StatusTekst = $"Konwersja [{nrPliku}/{lacznie}]: {nazwaPliku} ({pct}%)"
                                                              })
                                                          End Sub)

                Konwertuj(ozi, format, sciezkaDocelowa, kolejnosc, jakosc, podzialKmz, korekta, postepPliku, token)

                wynik.Sukcesy += 1
                wynik.WygenerowanePliki.Add(sciezkaDocelowa)
            Catch ex As OperationCanceledException
                Throw
            Catch ex As Exception
                wynik.Pominiete += 1
                wynik.Bledy.Add($"{nazwaPliku}: {OpisBledu.Z(ex)}")
            End Try
        Next

        postep?.Report(New RaportPostepuWsadowego With {
            .IndeksPliku = lacznie,
            .LaczniePlikow = lacznie,
            .NazwaPliku = "",
            .ProcentPliku = 100,
            .ProcentCalkowity = 100,
            .StatusTekst = $"Zakończono. Pomyślnie przetworzono {wynik.Sukcesy} z {lacznie} map."
        })

        Return wynik
    End Function

End Class

''' <summary>IProgress wywołujący akcję od razu w wątku raportującym.</summary>
Friend NotInheritable Class PostepBezposredni(Of T)
    Implements IProgress(Of T)

    Private ReadOnly _akcja As Action(Of T)

    Public Sub New(akcja As Action(Of T))
        _akcja = akcja
    End Sub

    Public Sub Report(value As T) Implements IProgress(Of T).Report
        _akcja(value)
    End Sub
End Class

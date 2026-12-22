'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports MapoTero.Core

''' <summary>Rodzaj opracowania w bibliotece map.</summary>
Public Enum RodzajOpracowaniaBiblioteki
    Sesja = 0
    GotowaMapa = 1
End Enum

''' <summary>Ujednolicone metadane sesji lub gotowego pliku mapy dla indeksu biblioteki.</summary>
Public NotInheritable Class MetadaneOpracowaniaBiblioteki
    Public Property Rodzaj As RodzajOpracowaniaBiblioteki
    Public Property Format As String = ""
    Public Property Nazwa As String = ""
    Public Property KodEpsg As Integer?
    Public Property CzyCrsObslugiwany As Boolean
    Public Property CzyWysokosciowyNmt As Boolean
    Public Property CzyPosiadaDodatkowaGeometrie As Boolean
    Public Property ZasiegWgs84 As ProstokatGeo
    Public Property ZrodloZasiegu As ZrodloZasieguBiblioteki = ZrodloZasieguBiblioteki.Nieznany
    Public Property ZoomMin As Integer?
    Public Property ZoomMax As Integer?
    Public Property SzerokoscPx As Integer?
    Public Property WysokoscPx As Integer?
    Public Property Warstwy As IReadOnlyList(Of String) = Array.Empty(Of String)()
    Public Property DataPobrania As String = ""
    Public Property Uwaga As String = ""
    Public Property CzyBladOdczytu As Boolean
End Class

''' <summary>
''' Lekki odczyt metadanych dla sesji, MBTiles, GeoTIFF i innych formatów bez ładowania całych rastrów do pamięci.
''' </summary>
Public NotInheritable Class MetadaneBiblioteki

    Private Sub New()
    End Sub

    ''' <summary>Odczytuje metadane dowolnego rozpoznanego pliku mapy (MBTiles, GeoTIFF lub inny format).</summary>
    Public Shared Function OdczytajPlikMapy(sciezkaPliku As String) As MetadaneOpracowaniaBiblioteki
        If String.IsNullOrWhiteSpace(sciezkaPliku) Then
            Throw New ArgumentException("Ścieżka pliku nie może być pusta.", NameOf(sciezkaPliku))
        End If

        Dim rozsz = Path.GetExtension(sciezkaPliku)
        If rozsz.Equals(".mbtiles", StringComparison.OrdinalIgnoreCase) Then
            Return OdczytajMbtiles(sciezkaPliku)
        End If
        If rozsz.Equals(".tif", StringComparison.OrdinalIgnoreCase) OrElse
           rozsz.Equals(".tiff", StringComparison.OrdinalIgnoreCase) Then
            Return OdczytajGeoTiff(sciezkaPliku)
        End If
        Return OdczytajInnyFormat(sciezkaPliku)
    End Function

    ''' <summary>Opis pliku dostępnego tylko w chmurze: sam format i nazwa, bez otwierania pliku.</summary>
    Public Shared Function DlaPlikuTylkoWChmurze(sciezkaPliku As String) As MetadaneOpracowaniaBiblioteki
        Dim wynik = OdczytajInnyFormat(sciezkaPliku)
        Select Case Path.GetExtension(sciezkaPliku).ToLowerInvariant()
            Case ".mbtiles" : wynik.Format = "MBTiles"
            Case ".tif", ".tiff" : wynik.Format = "GeoTIFF"
        End Select
        wynik.Uwaga = "Plik jest dostępny tylko w chmurze, więc program nie odczytał jego zasięgu. Pobierz plik na dysk i odśwież bibliotekę."
        Return wynik
    End Function

    ''' <summary>Błędna georeferencja (np. metry opisane jako stopnie) daje wartości, do których mapa zasięgów nie może się przybliżyć.</summary>
    Private Shared Function CzyWZakresieSwiata(z As ProstokatGeo) As Boolean
        Const zapas As Double = 0.01
        Return z.Poludnie >= -90 - zapas AndAlso z.Polnoc <= 90 + zapas AndAlso
               z.Zachod >= -180 - zapas AndAlso z.Wschod <= 180 + zapas
    End Function

    ''' <summary>Odczytuje metadane sesji pobierania na podstawie conf.txt, korytarz.txt i opcjonalnie obszar.json.</summary>
    Public Shared Function OdczytajSesje(folderSesji As String) As MetadaneOpracowaniaBiblioteki
        Dim zFolder = ZarzadcaLokalizacji.NormalizujSciezke(folderSesji)
        Dim nazwa = Path.GetFileName(zFolder)
        Dim wynik As New MetadaneOpracowaniaBiblioteki With {
            .Rodzaj = RodzajOpracowaniaBiblioteki.Sesja,
            .Format = "Sesja",
            .Nazwa = If(String.IsNullOrWhiteSpace(nazwa), zFolder, nazwa)
        }

        Dim sciezkaConf = Path.Combine(zFolder, "conf.txt")
        If Not File.Exists(sciezkaConf) Then
            wynik.CzyBladOdczytu = True
            wynik.Uwaga = "Brak pliku conf.txt w folderze sesji."
            Return wynik
        End If

        Try
            Dim conf = KonfiguracjaSesji.Wczytaj(sciezkaConf, NarzedziaTekstu.KodowanieSystemowe())
            wynik.KodEpsg = conf.UkladEpsg
            wynik.DataPobrania = If(conf.DataPobrania, "")
            wynik.Warstwy = conf.WybraneWarstwy()

            Dim uklad = UkladWspolrzednych.SprobujZKodu(conf.UkladEpsg)
            wynik.CzyCrsObslugiwany = uklad IsNot Nothing OrElse conf.UkladEpsg = 3857 OrElse conf.UkladEpsg = 900913

            Dim maObszarJson = File.Exists(Path.Combine(zFolder, "obszar.json"))
            If maObszarJson Then
                wynik.CzyPosiadaDodatkowaGeometrie = True
                Dim obszar As ObszarPobierania = Nothing
                Try
                    obszar = GeometriaSesji.WczytajZFolderu(zFolder)
                Catch
                    obszar = Nothing
                End Try
                If obszar IsNot Nothing AndAlso obszar.Poprawny Then
                    Dim zasiegWgs = obszar.ZasiegWUkladzie(UkladWspolrzednych.Wgs84)
                    If zasiegWgs.Poprawny Then
                        wynik.ZasiegWgs84 = New ProstokatGeo(zasiegWgs.XGora, zasiegWgs.XDol, zasiegWgs.YPrawy, zasiegWgs.YLewy)
                        wynik.ZrodloZasiegu = ZrodloZasieguBiblioteki.ObszarPlanowanySesji
                    End If
                Else
                    wynik.Uwaga = "Sesja wykorzystuje dodatkową geometrię obszaru. Dokładny obrys i kompletność nie zostały sprawdzone."
                End If
            End If

            Dim korytarz = MapoTero.Core.Korytarz.ZFolderu(zFolder)
            If korytarz IsNot Nothing AndAlso korytarz.Linie.Count > 0 Then
                wynik.CzyPosiadaDodatkowaGeometrie = True
                Dim zasiegKor = korytarz.Zasieg(UkladWspolrzednych.Wgs84)
                If zasiegKor.Poprawny Then
                    wynik.ZasiegWgs84 = New ProstokatGeo(zasiegKor.XGora, zasiegKor.XDol, zasiegKor.YPrawy, zasiegKor.YLewy)
                    wynik.ZrodloZasiegu = ZrodloZasieguBiblioteki.ObszarPlanowanySesji
                End If
                Return wynik
            End If

            ' Dla zwykłej sesji prostokątnej (bez obszar.json) wyznaczamy zasięg z conf.txt i jednoznacznego CRS.
            If Not maObszarJson Then
                'SiatkaSesji przyjmuje też przecinek dziesiętny ze starszych sesji (PD-06)
                Dim zasiegSesji = conf.SiatkaSesji().Obszar
                If zasiegSesji.Poprawny Then
                    Dim prostokat As ProstokatGeo = Nothing
                    If SprobujPrzeliczycZasiegNaWgs84(conf.UkladEpsg, zasiegSesji, prostokat) Then
                        If CzyWZakresieSwiata(prostokat) Then
                            wynik.ZasiegWgs84 = prostokat
                            wynik.ZrodloZasiegu = ZrodloZasieguBiblioteki.ObszarPlanowanySesji
                        Else
                            wynik.Uwaga = "Nie ustalono położenia (współrzędne sesji są poza zakresem długości i szerokości geograficznej)."
                        End If
                    ElseIf Not wynik.CzyCrsObslugiwany Then
                        wynik.Uwaga = $"Układ EPSG:{conf.UkladEpsg} nie jest obsługiwany przez mapę zasięgów."
                    End If
                End If
            End If
        Catch ex As Exception
            wynik.CzyBladOdczytu = True
            wynik.Uwaga = OpisBledu.Z(ex)
        End Try

        Return wynik
    End Function

    ''' <summary>Odczytuje metadane rastrowego pliku MBTiles w trybie tylko do odczytu.</summary>
    Public Shared Function OdczytajMbtiles(sciezkaPliku As String) As MetadaneOpracowaniaBiblioteki
        Dim wynik As New MetadaneOpracowaniaBiblioteki With {
            .Rodzaj = RodzajOpracowaniaBiblioteki.GotowaMapa,
            .Format = "MBTiles",
            .Nazwa = Path.GetFileNameWithoutExtension(sciezkaPliku),
            .KodEpsg = 3857,
            .CzyCrsObslugiwany = True
        }

        Try
            Dim czytnik As New CzytnikMbtiles(sciezkaPliku)
            If czytnik.Poziomy.Count > 0 Then
                wynik.ZoomMin = czytnik.Poziomy(0)
                wynik.ZoomMax = czytnik.Poziomy(czytnik.Poziomy.Count - 1)
            End If
            If czytnik.Obszar.Poprawny Then
                wynik.ZasiegWgs84 = czytnik.Obszar
                wynik.ZrodloZasiegu = If(czytnik.CzyZasiegZMetadanych,
                                         ZrodloZasieguBiblioteki.MetadanePliku,
                                         ZrodloZasieguBiblioteki.OszacowanyZKafli)
            End If
        Catch ex As Exception
            wynik.CzyBladOdczytu = True
            wynik.Uwaga = OpisBledu.Z(ex)
        End Try

        Return wynik
    End Function

    ''' <summary>Odczytuje metadane pliku TIFF/GeoTIFF bez ładowania pikseli i bez fallbacku do PL-1992.</summary>
    Public Shared Function OdczytajGeoTiff(sciezkaPliku As String) As MetadaneOpracowaniaBiblioteki
        Dim wynik As New MetadaneOpracowaniaBiblioteki With {
            .Rodzaj = RodzajOpracowaniaBiblioteki.GotowaMapa,
            .Format = "GeoTIFF",
            .Nazwa = Path.GetFileNameWithoutExtension(sciezkaPliku)
        }

        Try
            Dim meta = CzytnikGeoTiff.OdczytajMetadane(sciezkaPliku)
            wynik.SzerokoscPx = meta.Szerokosc
            wynik.WysokoscPx = meta.Wysokosc
            wynik.CzyWysokosciowyNmt = meta.CzyWysokosciowyNmt

            If Not meta.MaGeoreferencje OrElse meta.Georeferencja Is Nothing Then
                wynik.Uwaga = If(meta.CzyWysokosciowyNmt,
                                 "Raster wysokościowy (NMT) bez georeferencji.",
                                 "Nie ustalono położenia (brak georeferencji).")
                Return wynik
            End If

            Dim geo = meta.Georeferencja
            wynik.KodEpsg = geo.KodEpsg
            If Not geo.KodEpsg.HasValue Then
                wynik.Uwaga = "Nie ustalono położenia (brak rozpoznanego kodu EPSG)."
                Return wynik
            End If

            Dim prostokat As ProstokatGeo = Nothing
            If SprobujPrzeliczycGeoTiffNaWgs84(geo, meta.Szerokosc, meta.Wysokosc, prostokat) Then
                wynik.CzyCrsObslugiwany = True
                If Not CzyWZakresieSwiata(prostokat) Then
                    wynik.Uwaga = "Nie ustalono położenia (współrzędne z georeferencji są poza zakresem długości i szerokości geograficznej)."
                    Return wynik
                End If
                wynik.ZasiegWgs84 = prostokat
                wynik.ZrodloZasiegu = ZrodloZasieguBiblioteki.MetadanePliku
                If meta.CzyWysokosciowyNmt Then
                    wynik.Uwaga = "Raster wysokościowy (NMT) – podgląd obrazu nie jest obsługiwany."
                End If
            Else
                wynik.CzyCrsObslugiwany = False
                wynik.Uwaga = $"Układ EPSG:{geo.KodEpsg.Value} nie jest obsługiwany przez mapę zasięgów."
            End If
        Catch ex As Exception
            wynik.CzyBladOdczytu = True
            wynik.Uwaga = OpisBledu.Z(ex)
        End Try

        Return wynik
    End Function

    ''' <summary>Podstawowe metadane dla pozostałych formatów bez zgadywania granic.</summary>
    Public Shared Function OdczytajInnyFormat(sciezkaPliku As String) As MetadaneOpracowaniaBiblioteki
        Dim rozsz = Path.GetExtension(sciezkaPliku).TrimStart("."c).ToUpperInvariant()
        Return New MetadaneOpracowaniaBiblioteki With {
            .Rodzaj = RodzajOpracowaniaBiblioteki.GotowaMapa,
            .Format = If(String.IsNullOrEmpty(rozsz), "Plik", rozsz),
            .Nazwa = Path.GetFileNameWithoutExtension(sciezkaPliku),
            .ZrodloZasiegu = ZrodloZasieguBiblioteki.Nieznany
        }
    End Function

    Private Shared Function SprobujPrzeliczycGeoTiffNaWgs84(geo As GeoreferencjaGeoTiff,
                                                            szerokosc As Integer,
                                                            wysokosc As Integer,
                                                            ByRef wynik As ProstokatGeo) As Boolean
        If Not geo.KodEpsg.HasValue OrElse szerokosc <= 0 OrElse wysokosc <= 0 Then Return False

        Dim punktyWgs84 As New List(Of PunktGeo)()
        Const krokiKrawedzi As Integer = 4

        ' Zagęszczamy wszystkie 4 krawędzie rastra (obsługa obrotu i krzywizny odwzorowania).
        For i As Integer = 0 To krokiKrawedzi
            Dim u = CDbl(i) / krokiKrawedzi
            Dim krawedzie = {
                geo.PikselNaWspolrzedne(u * szerokosc, 0),
                geo.PikselNaWspolrzedne(u * szerokosc, wysokosc),
                geo.PikselNaWspolrzedne(0, u * wysokosc),
                geo.PikselNaWspolrzedne(szerokosc, u * wysokosc)
            }
            For Each p In krawedzie
                Dim pg As PunktGeo
                If Not SprobujPrzeliczycPunktNaWgs84(geo.KodEpsg.Value, p.X, p.Y, pg) Then Return False
                punktyWgs84.Add(pg)
            Next
        Next

        Dim minLat = Double.PositiveInfinity, maxLat = Double.NegativeInfinity
        Dim minLon = Double.PositiveInfinity, maxLon = Double.NegativeInfinity
        For Each pg In punktyWgs84
            If Not Double.IsFinite(pg.Szerokosc) OrElse Not Double.IsFinite(pg.Dlugosc) Then Return False
            minLat = Math.Min(minLat, pg.Szerokosc)
            maxLat = Math.Max(maxLat, pg.Szerokosc)
            minLon = Math.Min(minLon, pg.Dlugosc)
            maxLon = Math.Max(maxLon, pg.Dlugosc)
        Next

        wynik = New ProstokatGeo(maxLat, minLat, maxLon, minLon)
        Return wynik.Poprawny
    End Function

    Private Shared Function SprobujPrzeliczycZasiegNaWgs84(epsg As Integer, z As Zasieg, ByRef wynik As ProstokatGeo) As Boolean
        Dim punkty = {
            (z.YLewy, z.XDol),
            (z.YPrawy, z.XDol),
            (z.YLewy, z.XGora),
            (z.YPrawy, z.XGora),
            ((z.YLewy + z.YPrawy) / 2.0, z.XDol),
            ((z.YLewy + z.YPrawy) / 2.0, z.XGora),
            (z.YLewy, (z.XDol + z.XGora) / 2.0),
            (z.YPrawy, (z.XDol + z.XGora) / 2.0)
        }
        Dim minLat = Double.PositiveInfinity, maxLat = Double.NegativeInfinity
        Dim minLon = Double.PositiveInfinity, maxLon = Double.NegativeInfinity
        For Each pt In punkty
            Dim pg As PunktGeo
            ' Dla UkladWspolrzednych w MapoTero: geodezyjnie X = północ (pt.Item2), Y = wschód (pt.Item1),
            ' a w Punkt2D/GeoTIFF: X = wschód (pt.Item1), Y = północ (pt.Item2).
            Dim uklad = UkladWspolrzednych.SprobujZKodu(epsg)
            If uklad IsNot Nothing Then
                pg = uklad.DoWgs84(pt.Item2, pt.Item1)
            ElseIf epsg = 3857 OrElse epsg = 900913 Then
                Dim p2d = ZestawPoligonow.PunktDoWgs84(RodzinaUkladuPoligonu.WebMercator, New Punkt2D(pt.Item1, pt.Item2))
                pg = New PunktGeo(p2d.Polnoc, p2d.Wschod)
            Else
                Return False
            End If
            If Not Double.IsFinite(pg.Szerokosc) OrElse Not Double.IsFinite(pg.Dlugosc) Then Return False
            minLat = Math.Min(minLat, pg.Szerokosc)
            maxLat = Math.Max(maxLat, pg.Szerokosc)
            minLon = Math.Min(minLon, pg.Dlugosc)
            maxLon = Math.Max(maxLon, pg.Dlugosc)
        Next
        If Not Double.IsFinite(minLat) OrElse Not Double.IsFinite(maxLat) OrElse
           Not Double.IsFinite(minLon) OrElse Not Double.IsFinite(maxLon) Then Return False
        wynik = New ProstokatGeo(maxLat, minLat, maxLon, minLon)
        Return wynik.Poprawny
    End Function

    Private Shared Function SprobujPrzeliczycPunktNaWgs84(epsg As Integer, xWschod As Double, yPolnoc As Double, ByRef wynik As PunktGeo) As Boolean
        If epsg = 3857 OrElse epsg = 900913 Then
            Dim p2d = ZestawPoligonow.PunktDoWgs84(RodzinaUkladuPoligonu.WebMercator, New Punkt2D(xWschod, yPolnoc))
            wynik = New PunktGeo(p2d.Polnoc, p2d.Wschod)
            Return True
        End If

        Dim uklad = UkladWspolrzednych.SprobujZKodu(epsg)
        If uklad Is Nothing Then Return False

        If uklad.Geograficzny Then
            ' W GeoTIFF geograficznym (EPSG:4326/4258) kolumny/X to długość, wiersze/Y to szerokość.
            wynik = New PunktGeo(yPolnoc, xWschod)
            Return True
        End If

        wynik = uklad.DoWgs84(yPolnoc, xWschod)
        Return True
    End Function

End Class

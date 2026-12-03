'Copyright (C) <2026>  pajakt
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Threading
Imports MapoTero.Core

''' <summary>
''' Silnik konwersji i kafelkowania plików GeoTIFF (.tif/.tiff) do formatów kafelkowych
''' (MBTiles, GeoPackage, KMZ, JNX, SQLiteDB, OruxMaps).
''' </summary>
Public NotInheritable Class KonwerterGeoTiff

    Private Sub New()
    End Sub

    ''' <summary>Wyszukuje pliki GeoTIFF w podanym folderze.</summary>
    Public Shared Function ZnajdzPlikiGeoTiffWFolderze(sciezkaFolderu As String) As List(Of String)
        If String.IsNullOrWhiteSpace(sciezkaFolderu) OrElse Not Directory.Exists(sciezkaFolderu) Then
            Return New List(Of String)()
        End If
        Try
            Dim opcje As New EnumerationOptions With {.IgnoreInaccessible = True, .RecurseSubdirectories = False, .MatchCasing = MatchCasing.CaseInsensitive}
            Return Directory.GetFiles(sciezkaFolderu, "*.*", opcje).
                Where(AddressOf OpcjeKonwerteraMapy.CzyRozszerzenieGeoTiff).
                OrderBy(Function(f) f).ToList()
        Catch
            Return New List(Of String)()
        End Try
    End Function

    ''' <summary>Pobiera środkowy wycinek GeoTIFF do podglądu korekty obrazu.</summary>
    Public Shared Function PobierzProbkeGeoTiff(sciezkaTif As String, Optional rozmiar As Integer = 240) As Bitmap
        If String.IsNullOrWhiteSpace(sciezkaTif) OrElse Not File.Exists(sciezkaTif) Then Return Nothing
        Try
            Using czytnik As New CzytnikGeoTiff(sciezkaTif)
                Dim w = Math.Min(rozmiar, czytnik.Szerokosc)
                Dim h = Math.Min(rozmiar, czytnik.Wysokosc)
                If w <= 0 OrElse h <= 0 Then Return Nothing
                Dim x0 = (czytnik.Szerokosc - w) \ 2
                Dim y0 = (czytnik.Wysokosc - h) \ 2
                Dim piksele(w * h - 1) As Integer
                For py = 0 To h - 1
                    Dim rowOff = py * w
                    For px = 0 To w - 1
                        Dim cb As Byte, cg As Byte, cr As Byte, ca As Byte
                        Dim bOut As Byte = 255, gOut As Byte = 255, rOut As Byte = 255
                        If czytnik.PobierzPikselBgra(x0 + px, y0 + py, cb, cg, cr, ca) AndAlso ca > 0 Then
                            If ca = 255 Then
                                bOut = cb : gOut = cg : rOut = cr
                            Else
                                Dim k As Double = ca / 255.0
                                bOut = CByte(Math.Round(cb * k + 255.0 * (1.0 - k)))
                                gOut = CByte(Math.Round(cg * k + 255.0 * (1.0 - k)))
                                rOut = CByte(Math.Round(cr * k + 255.0 * (1.0 - k)))
                            End If
                        End If
                        piksele(rowOff + px) = (&HFF << 24) Or (CInt(rOut) << 16) Or (CInt(gOut) << 8) Or CInt(bOut)
                    Next
                Next
                Dim bmp As New Bitmap(w, h, PixelFormat.Format32bppArgb)
                Dim bd = bmp.LockBits(New Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb)
                Try
                    System.Runtime.InteropServices.Marshal.Copy(piksele, 0, bd.Scan0, piksele.Length)
                Finally
                    bmp.UnlockBits(bd)
                End Try
                Return bmp
            End Using
        Catch
            Return Nothing
        End Try
    End Function

    ''' <summary>Konwertuje pojedynczy plik GeoTIFF do wybranego formatu kafelkowego.</summary>
    Public Shared Sub KonwertujPlikGeoTiff(
        sciezkaWejscia As String,
        sciezkaWyjscia As String,
        rodzaj As RodzajEksportu,
        epsg As Integer,
        zoomMin As Integer,
        zoomMax As Integer,
        jakosc As Integer,
        podzialKmz As Boolean,
        postep As IProgress(Of Integer),
        token As CancellationToken,
        Optional korekta As OpcjeKorekcjiMip = Nothing,
        Optional kolejnoscGarmin As Integer = 50)

        Const ZasiegMercatorM As Double = 20037508.342789244

        Using czytnik As New CzytnikGeoTiff(sciezkaWejscia)
            Dim geo = czytnik.Georeferencja
            Dim sz = czytnik.Szerokosc
            Dim wys = czytnik.Wysokosc
            Dim uklad As UkladWspolrzednych = If(epsg = 3857, Nothing, UkladWspolrzednych.ZKodu(epsg))

            Dim doWgs84 As Func(Of Double, Double, PunktGeo) =
                Function(xEast As Double, yNorth As Double) As PunktGeo
                    If epsg = 3857 Then
                        Dim lon = (xEast / ZasiegMercatorM) * 180.0
                        Dim lat = (180.0 / Math.PI) * (2.0 * Math.Atan(Math.Exp((yNorth / ZasiegMercatorM) * Math.PI)) - Math.PI / 2.0)
                        Return New PunktGeo(lat, lon)
                    End If
                    Return uklad.DoWgs84(yNorth, xEast)
                End Function

            ' Odwrotna transformacja afiniczna: z układu współrzędnych GeoTIFF na piksel rastra
            ' X = A*px + B*py + C (wschód), Y = D*px + E*py + F (północ)
            Dim det = geo.A * geo.E - geo.B * geo.D
            ' próg względny: stały próg 1e-12 odrzucał GeoTIFF-y w EPSG:4326 o pikselu poniżej ok. 11 cm (MT-056)
            Dim skalaDet = Math.Max(Math.Abs(geo.A) + Math.Abs(geo.B), Math.Abs(geo.D) + Math.Abs(geo.E))
            If Not Double.IsFinite(det) OrElse skalaDet = 0 OrElse Math.Abs(det) < 0.000000001 * skalaDet * skalaDet Then
                Throw New InvalidOperationException("Niepoprawna macierz georeferencji GeoTIFF (wyznacznik bliski 0).")
            End If

            Dim invA = geo.E / det
            Dim invB = -geo.B / det
            Dim invD = -geo.D / det
            Dim invE = geo.A / det

            Dim geoDoPx = Function(geoPt As PunktGeo) As PunktXY
                              Dim dx As Double, dy As Double
                              If epsg = 3857 Then
                                  Dim latClamped = Math.Max(-85.05112878, Math.Min(85.05112878, geoPt.Szerokosc))
                                  Dim east = (geoPt.Dlugosc / 180.0) * ZasiegMercatorM
                                  Dim north = Math.Log(Math.Tan((90.0 + latClamped) * Math.PI / 360.0)) * (ZasiegMercatorM / Math.PI)
                                  dx = east - geo.C
                                  dy = north - geo.F
                              Else
                                  Dim wMetrach = uklad.ZWgs84(geoPt)
                                  dx = wMetrach.Y - geo.C
                                  dy = wMetrach.X - geo.F
                              End If
                              Return New PunktXY(invA * dx + invB * dy, invD * dx + invE * dy)
                          End Function

            ' Zasięg w WGS84 z punktów wzdłuż wszystkich krawędzi, nie tylko z narożników: w układzie odwzorowanym krawędź
            ' arkusza jest w WGS84 łukiem (zbieżność południków) - środek górnej krawędzi arkusza PL-1992 szerokiego na
            ' 100 km leży ok. 200 m dalej na północ niż narożniki i ten pas wypadał poza kafle (MT-BUG-021)
            Const PunktowNaKrawedz As Integer = 32
            Dim minLat = Double.MaxValue, maxLat = Double.MinValue, minLon = Double.MaxValue, maxLon = Double.MinValue
            For i = 0 To PunktowNaKrawedz
                Dim t = i / CDbl(PunktowNaKrawedz)
                For Each px In {(t * sz, 0.0), (t * sz, CDbl(wys)), (0.0, t * wys), (CDbl(sz), t * wys)}
                    Dim pw = geo.PikselNaWspolrzedne(px.Item1, px.Item2)
                    Dim g = doWgs84(pw.X, pw.Y)
                    minLat = Math.Min(minLat, g.Szerokosc) : maxLat = Math.Max(maxLat, g.Szerokosc)
                    minLon = Math.Min(minLon, g.Dlugosc) : maxLon = Math.Max(maxLon, g.Dlugosc)
                Next
            Next

            Dim zasiegWgs84 As New ProstokatGeo(maxLat, minLat, maxLon, minLon)

            Dim zadanie As New ZadanieEksportu With {
                .Plik = sciezkaWyjscia,
                .Rodzaj = rodzaj,
                .JakoscJpeg = jakosc,
                .PoziomMin = zoomMin,
                .PoziomMax = zoomMax,
                .PodzialNaTomy = podzialKmz,
                .MaksKafli = 100,
                .KolejnoscRysowania = kolejnoscGarmin,
                .Nazwa = Path.GetFileNameWithoutExtension(sciezkaWyjscia)
            }

            ' wynik powstaje w folderze tymczasowym i dopiero na końcu zastępuje poprzedni plik - dawniej UsunWynik
            ' na starcie kasował poprzedni plik, więc przerwana konwersja go niszczyła (MT-056)
            EksportMapy.EksportujWFolderzeRoboczym(zadanie, token, Sub()
                If rodzaj = RodzajEksportu.Kmz Then
                    Dim pikselMetry As Double
                    If epsg = 4326 Then
                        Dim mSz As Double, mDl As Double
                        Georeferencja.MetrowNaStopien((minLat + maxLat) / 2.0, mSz, mDl)
                        pikselMetry = Math.Max(0.1, Math.Sqrt((geo.A * mDl) ^ 2 + (geo.D * mSz) ^ 2))
                    Else
                        pikselMetry = Math.Max(0.1, Math.Sqrt(geo.A * geo.A + geo.D * geo.D))
                    End If

                    Dim plan As New PlanKmz(zasiegWgs84, pikselMetry, 1024, If(podzialKmz, 0, 100))
                    Dim tomy = If(podzialKmz, plan.WyznaczTomy(100), Nothing)
                    Dim gotowe As Integer = 0
                    Dim zapisane As Integer = 0

                    If tomy IsNot Nothing AndAlso tomy.Count > 1 Then
                        Dim lacznie = Math.Max(1, tomy.Sum(Function(t) t.LiczbaKafli))
                        For Each tom In tomy
                            Dim plikTomu = EksportMapy.NazwaPlikuTomu(zadanie.Plik, tom.Numer, tomy.Count)
                            Dim nazwaTomu = zadanie.Nazwa & " (Tom " & tom.Numer & " z " & tomy.Count & ")"
                            Using kmz As New ZapisKmz(plikTomu, nazwaTomu, kolejnoscGarmin)
                                For Each kfl In tom.Kafle
                                    token.ThrowIfCancellationRequested()
                                    Dim w = kfl.Item1, k = kfl.Item2
                                    Dim px = plan.PikseleKafla(w, k)
                                    Dim siatka As New SiatkaPrzeliczen(px.Item3, px.Item4, 16,
                                                                       Function(x, y) geoDoPx(New PunktGeo(plan.Obszar.Polnoc - (px.Item2 + y) * plan.PikselSzerokosc,
                                                                                                           plan.Obszar.Zachod + (px.Item1 + x) * plan.PikselDlugosc)))
                                    Dim bajty = RenderujKafelGeoTiff(px.Item3, px.Item4, siatka, czytnik, sz, wys, jakosc, korekta)
                                    If bajty IsNot Nothing Then
                                        kmz.DodajKafel("kafel_" & (w + 1).ToString("D2") & "_" & (k + 1).ToString("D2") & ".jpg",
                                                       bajty, plan.ZasiegKafla(w, k))
                                        zapisane += 1
                                    End If
                                    gotowe += 1
                                    postep?.Report(Math.Min(100, gotowe * 100 \ lacznie))
                                Next
                                kmz.Zakoncz()
                            End Using
                        Next
                    Else
                        Dim lacznie = Math.Max(1, plan.Wiersze * plan.Kolumny)
                        Using kmz As New ZapisKmz(zadanie.Plik, zadanie.Nazwa, kolejnoscGarmin)
                            For w = 0 To plan.Wiersze - 1
                                For k = 0 To plan.Kolumny - 1
                                    token.ThrowIfCancellationRequested()
                                    Dim px = plan.PikseleKafla(w, k)
                                    Dim siatka As New SiatkaPrzeliczen(px.Item3, px.Item4, 16,
                                                                       Function(x, y) geoDoPx(New PunktGeo(plan.Obszar.Polnoc - (px.Item2 + y) * plan.PikselSzerokosc,
                                                                                                           plan.Obszar.Zachod + (px.Item1 + x) * plan.PikselDlugosc)))
                                    Dim bajty = RenderujKafelGeoTiff(px.Item3, px.Item4, siatka, czytnik, sz, wys, jakosc, korekta)
                                    If bajty IsNot Nothing Then
                                        kmz.DodajKafel("kafel_" & (w + 1).ToString("D2") & "_" & (k + 1).ToString("D2") & ".jpg",
                                                       bajty, plan.ZasiegKafla(w, k))
                                        zapisane += 1
                                    End If
                                    gotowe += 1
                                    postep?.Report(Math.Min(100, gotowe * 100 \ lacznie))
                                Next
                            Next
                            kmz.Zakoncz()
                        End Using
                    End If

                    If zapisane = 0 Then
                        Throw New InvalidOperationException("Nie wygenerowano żadnych kafli KMZ w wybranym obszarze.")
                    End If
                    Return
                End If

                ' Zbieramy listę kafli Web Mercator
                Dim kafle As New List(Of KafelXYZ)()
                For z = zoomMin To zoomMax
                    Dim zakres = WebMercator.ZakresKafli(zasiegWgs84, z)
                    For y = zakres.Item2 To zakres.Item4
                        For x = zakres.Item1 To zakres.Item3
                            kafle.Add(New KafelXYZ(x, y, z))
                        Next
                    Next
                Next

                If kafle.Count = 0 Then
                    Throw New InvalidOperationException("Brak kafli w wybranym zakresie powiększeń.")
                End If

                Dim zKorekta As Boolean = korekta IsNot Nothing AndAlso korekta.Wlaczona
                Dim margines As Integer = If(zKorekta AndAlso korekta.Wyostrza, 1, 0)
                Dim bokKafla As Integer = 256 + 2 * margines

                Try
                    Using magazyn = EksportMapy.UtworzMagazyn(zadanie, zasiegWgs84)
                        Dim gotowe = 0
                        For Each grupa In kafle.GroupBy(Function(k) k.Z).OrderByDescending(Function(g) g.Key)
                            token.ThrowIfCancellationRequested()
                            Dim poziom = grupa.Key
                            magazyn.RozpocznijPoziom(poziom)

                            For Each k In grupa
                                token.ThrowIfCancellationRequested()
                                Dim xBaz = k.X * 256.0
                                Dim yBaz = k.Y * 256.0
                                Dim siatka As New SiatkaPrzeliczen(bokKafla, bokKafla, 16,
                                                                   Function(x, y) geoDoPx(New PunktGeo(WebMercator.Szerokosc(yBaz + y - margines, poziom),
                                                                                                       WebMercator.Dlugosc(xBaz + x - margines, poziom))))
                                Dim bajtyJpeg = RenderujKafelGeoTiff(256, 256, siatka, czytnik, sz, wys, jakosc, korekta, margines)
                                If bajtyJpeg IsNot Nothing Then
                                    magazyn.Zapisz(k, bajtyJpeg)
                                End If

                                gotowe += 1
                                If gotowe Mod 10 = 0 OrElse gotowe = kafle.Count Then
                                    postep?.Report(CInt(gotowe * 100L \ kafle.Count))
                                End If
                            Next

                            magazyn.ZakonczPoziom()
                        Next

                        magazyn.ZakonczZapis()
                    End Using
                Finally
                    System.Data.SQLite.SQLiteConnection.ClearAllPools()
                End Try
            End Sub)
        End Using
    End Sub

    Private Shared Function RenderujKafelGeoTiff(wPx As Integer, hPx As Integer, siatka As SiatkaPrzeliczen,
                                                 czytnik As CzytnikGeoTiff, sz As Integer, wys As Integer,
                                                 jakosc As Integer, Optional korekta As OpcjeKorekcjiMip = Nothing,
                                                 Optional margines As Integer = 0) As Byte()
        Dim obs = siatka.Obszar
        If obs.XGora < 0 OrElse obs.XDol >= sz OrElse obs.YPrawy < 0 OrElse obs.YLewy >= wys Then Return Nothing

        Dim bokW = wPx + 2 * margines
        Dim bokH = hPx + 2 * margines
        Dim dane(bokW * bokH - 1) As Integer
        Dim maPiksel As Boolean = False

        For py = 0 To bokH - 1
            Dim rowOff = py * bokW
            Dim weWnetrzuY = py >= margines AndAlso py < bokH - margines
            For px = 0 To bokW - 1
                Dim pt = siatka.Punkt(px + 0.5, py + 0.5)
                Dim gx = CInt(Math.Floor(pt.X))
                Dim gy = CInt(Math.Floor(pt.Y))
                Dim bOut As Byte = 255, gOut As Byte = 255, rOut As Byte = 255

                If gx >= 0 AndAlso gx < sz AndAlso gy >= 0 AndAlso gy < wys Then
                    Dim cb As Byte, cg As Byte, cr As Byte, ca As Byte
                    If czytnik.PobierzPikselBgra(gx, gy, cb, cg, cr, ca) AndAlso ca > 0 Then
                        If weWnetrzuY AndAlso px >= margines AndAlso px < bokW - margines Then maPiksel = True
                        If ca = 255 Then
                            bOut = cb : gOut = cg : rOut = cr
                        Else
                            Dim k As Double = ca / 255.0
                            bOut = CByte(Math.Round(cb * k + 255.0 * (1.0 - k)))
                            gOut = CByte(Math.Round(cg * k + 255.0 * (1.0 - k)))
                            rOut = CByte(Math.Round(cr * k + 255.0 * (1.0 - k)))
                        End If
                    End If
                End If

                dane(rowOff + px) = (&HFF << 24) Or (CInt(rOut) << 16) Or (CInt(gOut) << 8) Or CInt(bOut)
            Next
        Next

        If Not maPiksel Then Return Nothing

        If korekta IsNot Nothing AndAlso korekta.Wlaczona Then
            KorekcjaMip.Zastosuj(dane, bokW, bokH, korekta)
        End If
        If margines > 0 Then
            dane = KorekcjaMip.Wytnij(dane, bokW, bokH, margines)
            If dane Is Nothing Then Return Nothing
        End If

        Using kafelBmp As New Bitmap(wPx, hPx, PixelFormat.Format32bppArgb)
            Dim bd = kafelBmp.LockBits(New Rectangle(0, 0, wPx, hPx), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb)
            Try
                System.Runtime.InteropServices.Marshal.Copy(dane, 0, bd.Scan0, dane.Length)
            Finally
                kafelBmp.UnlockBits(bd)
            End Try
            Return EksportMapy.Koduj(kafelBmp, False, jakosc)
        End Using
    End Function

End Class

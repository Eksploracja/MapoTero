'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports MapoTero.Core
Imports Xunit

''' <summary>
''' Testy jednostkowe poprawek spójności interfejsu i wyodrębnionej logiki konwerterów, atlasu oraz korekty folderu.
''' </summary>
Public Class PoprawkiSpojnosciInterfejsuTesty

    <Fact>
    Public Sub MapowanieStosuWarstwAtlasu_PodkladNaDoleNajwyzszaNaGorze()
        ' Model: 0 = podkład, 1 = pierwsza nakładka, 2 = górna nakładka
        ' Widok (od góry do dołu): 0 = indeks modelu 2, 1 = indeks modelu 1, 2 = indeks modelu 0 (podkład)
        Assert.Equal(0, MapoTero.FormWarstwyAtlasu.IndeksWidokuDlaModelu(2, 3))
        Assert.Equal(1, MapoTero.FormWarstwyAtlasu.IndeksWidokuDlaModelu(1, 3))
        Assert.Equal(2, MapoTero.FormWarstwyAtlasu.IndeksWidokuDlaModelu(0, 3))

        Assert.Equal(2, MapoTero.FormWarstwyAtlasu.IndeksModeluDlaWidoku(0, 3))
        Assert.Equal(1, MapoTero.FormWarstwyAtlasu.IndeksModeluDlaWidoku(1, 3))
        Assert.Equal(0, MapoTero.FormWarstwyAtlasu.IndeksModeluDlaWidoku(2, 3))

        ' Poza zakresem -> -1
        Assert.Equal(-1, MapoTero.FormWarstwyAtlasu.IndeksWidokuDlaModelu(-1, 3))
        Assert.Equal(-1, MapoTero.FormWarstwyAtlasu.IndeksModeluDlaWidoku(3, 3))
    End Sub

    <Fact>
    Public Sub WarstwaAtlasu_OpisUwzgledniaPrzezroczystaBielIKorekte()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_AtlasOpis_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim conf As New KonfiguracjaSesji With {.RodzajMapy = "orto", .LiczbaWarstw = 1}
            conf.Warstwy(0) = "Mapa testowa"
            Dim sesja As New MapoTero.SesjaEksportu With {.Folder = folder, .Konfiguracja = conf}
            Dim w As New MapoTero.WarstwaAtlasu(sesja) With {.Krycie = 75, .Tryb = TrybMieszania.Mnozenie, .BialePrzezroczyste = True}
            w.Korekta.UstawWgProfilu(ProfilKorektyRastra.GarminMip)

            Dim opis = w.ToString()
            Assert.Contains("75%", opis)
            Assert.Contains("Mnożenie", opis)
            Assert.Contains("korekta", opis)
            Assert.Contains("bez bieli", opis)
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub KorektaFolderu_NieNadpisujeRecznieWybranegoFolderuDocelowego()
        Assert.True(MapoTero.FormKorektaFolderu.CzyAktualizowacDomyslnyCel(celZmienionyRecznie:=False, folderZrodloIstnieje:=True))
        Assert.False(MapoTero.FormKorektaFolderu.CzyAktualizowacDomyslnyCel(celZmienionyRecznie:=True, folderZrodloIstnieje:=True))
        Assert.False(MapoTero.FormKorektaFolderu.CzyAktualizowacDomyslnyCel(celZmienionyRecznie:=False, folderZrodloIstnieje:=False))
    End Sub

    <Fact>
    Public Sub SilnikiKonwerterowWSilniku_RozszerzeniaIWyszukiwaniePlikow()
        Assert.Equal(".jnx", KonwerterOzi.RozszerzenieWyniku(FormatKonwersjiOzi.Jnx))
        Assert.Equal(".kmz", KonwerterOzi.RozszerzenieWyniku(FormatKonwersjiOzi.Kmz))
        Assert.Equal(".gpkg", KonwerterOzi.RozszerzenieWyniku(FormatKonwersjiOzi.GeoPackage))
        Assert.Equal(".mbtiles", KonwerterOzi.RozszerzenieWyniku(FormatKonwersjiOzi.Mbtiles))
        Assert.Equal("", KonwerterOzi.RozszerzenieWyniku(FormatKonwersjiOzi.OruxMaps))

        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_SilnikKonw_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim tif = Path.Combine(folder, "mapa.tif")
            Dim txt = Path.Combine(folder, "opis.txt")
            File.WriteAllBytes(tif, {0})
            File.WriteAllText(txt, "test")

            Dim znalezioneTif = KonwerterGeoTiff.ZnajdzPlikiGeoTiffWFolderze(folder)
            Assert.Single(znalezioneTif)
            Assert.Equal(tif, znalezioneTif(0))
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub PobieranieSegmentow_LiczyBrakujaceIZachowujeKoordynatyPrzyKopiiDoUzupelnienia()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_BrakiSeg_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim siatka As New Siatka(New Zasieg(500000, 600000, 500200, 600200), 1.0, 100) ' 2 x 2 = 4 segmenty
            Dim z As New ZadaniePobierania With {
                .AdresSerwera = "https://example.com/wms?",
                .Warstwy = New List(Of String) From {"orto"},
                .Siatka = siatka,
                .Format = "png",
                .Prefiks = "seg",
                .Folder = folder
            }
            Assert.Equal(4, PobieranieSegmentow.PoliczBrakujace(z))
            Assert.Equal(Tuple.Create(1, 1), PobieranieSegmentow.PierwszyBrakujacySegment(z))

            ' Utwórz segment (1,1) oraz pusty (0 B) segment (1,2) - pusty nadal liczy się jako brakujący
            File.WriteAllBytes(Path.Combine(folder, siatka.NazwaSegmentu("seg", z.Numeracja, 1, 1) & ".png"), {1, 2, 3})
            File.WriteAllBytes(Path.Combine(folder, siatka.NazwaSegmentu("seg", z.Numeracja, 1, 2) & ".png"), Array.Empty(Of Byte)())

            Assert.Equal(3, PobieranieSegmentow.PoliczBrakujace(z))
            Assert.Equal(Tuple.Create(1, 2), PobieranieSegmentow.PierwszyBrakujacySegment(z))

            Dim kopia = PobieranieSegmentow.KopiaDoUzupelnienia(z, liczbaWatkow:=1, limitCzasuSekundy:=60, iloscProb:=2, przerwaSekundy:=6)
            Assert.True(kopia.PomijajZapisKoordynatow)
            Assert.False(kopia.Odswiez)
            Assert.Equal(1, kopia.LiczbaWatkow)
            Assert.Equal(60, kopia.LimitCzasuSekundy)
            Assert.Equal(2, kopia.IloscProb)
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub NakladanieObrazow_ReprojektujPiksele_PrzeliczaPl1992NaPl2000()
        ' Górna połowa obrazu PL-1992 czerwona, dolna niebieska - środek segmentu PL-2000 po reprojekcji musi zachować ten podział
        Dim uCel = UkladWspolrzednych.PL2000Strefa6
        Dim zasiegCel As New Zasieg(6020000, 6540000, 6020100, 6540100)
        Dim uZrodla = UkladWspolrzednych.PL1992
        Dim zasiegZrodla = uCel.PrzeliczZasieg(uZrodla, zasiegCel)

        Dim danePng() As Byte
        Using bmp As New Drawing.Bitmap(128, 128)
            Using g = Drawing.Graphics.FromImage(bmp)
                g.FillRectangle(Drawing.Brushes.Red, 0, 0, 128, 64)
                g.FillRectangle(Drawing.Brushes.Blue, 0, 64, 128, 64)
            End Using
            Using ms As New MemoryStream()
                bmp.Save(ms, Drawing.Imaging.ImageFormat.Png)
                danePng = ms.ToArray()
            End Using
        End Using

        Dim wynik = NakladanieObrazow.ReprojektujPiksele(danePng, uZrodla, zasiegZrodla, uCel, zasiegCel, 64, 64)
        Assert.NotNull(wynik)
        Assert.Equal(64 * 64, wynik.Length)
        Dim gorny = Drawing.Color.FromArgb(wynik(4 * 64 + 32))
        Dim dolny = Drawing.Color.FromArgb(wynik(59 * 64 + 32))
        Assert.True(gorny.R > 200 AndAlso gorny.B < 50, $"Górny piksel powinien być czerwony, był {gorny}")
        Assert.True(dolny.B > 200 AndAlso dolny.R < 50, $"Dolny piksel powinien być niebieski, był {dolny}")
    End Sub

    <Fact>
    Public Async Function PobieranieSegmentow_GdyWmsOdrzuciPl2000_AutomatyczniePrzeliczaZPl1992() As Threading.Tasks.Task
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_FallbackCrs_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Dim poprzedniKlient = PobieranieSegmentow.Klient
        Try
            Dim zadanie As New ZadaniePobierania With {
                .AdresSerwera = "https://example.invalid/TrueOrtho?request=GetMap&version=1.3.0&CRS=EPSG:2180&layers=",
                .Warstwy = New List(Of String) From {"PrawdziwaOrtofotomapa"},
                .Uklad = UkladWspolrzednych.PL2000Strefa6,
                .Siatka = New Siatka(New Zasieg(6020000, 6540000, 6020100, 6540100), 1.0, 100),
                .Format = "png",
                .Prefiks = "seg",
                .Folder = folder,
                .IloscProb = 1,
                .LiczbaWatkow = 1
            }

            Dim bajtyPng() As Byte
            Using bmp As New Drawing.Bitmap(64, 64)
                Using g = Drawing.Graphics.FromImage(bmp)
                    g.Clear(Drawing.Color.ForestGreen)
                End Using
                Using ms As New MemoryStream()
                    bmp.Save(ms, Drawing.Imaging.ImageFormat.Png)
                    bajtyPng = ms.ToArray()
                End Using
            End Using

            Dim zapytania As New List(Of String)()
            PobieranieSegmentow.Klient = PobieranieSegmentow.UtworzKlienta(New FikcyjnyHandlerWmsFallback(zapytania, bajtyPng))

            Dim wynik = Await PobieranieSegmentow.PobierzAsync(zadanie, Nothing, Threading.CancellationToken.None)
            Assert.Equal(1, wynik.Wszystkie)
            Assert.Equal(0, wynik.Nieudane)
            Assert.Equal("", wynik.PierwszyBlad)
            Assert.Contains(zapytania, Function(u) u.Contains("EPSG:2177"))
            Assert.Contains(zapytania, Function(u) u.Contains("EPSG:2180"))
            Assert.Equal(0, PobieranieSegmentow.PoliczBrakujace(zadanie))
        Finally
            PobieranieSegmentow.Klient = poprzedniKlient
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Function

    <Fact>
    Public Async Function PodgladWarstwSilnik_GdyWmsOdrzuciPl2000_PrzeliczaZPl1992() As Threading.Tasks.Task
        Dim poprzedniKlient = PobieranieSegmentow.Klient
        Try
            Dim bajtyPng() As Byte
            Using bmp As New Drawing.Bitmap(64, 64)
                Using g = Drawing.Graphics.FromImage(bmp)
                    g.Clear(Drawing.Color.RoyalBlue)
                End Using
                Using ms As New MemoryStream()
                    bmp.Save(ms, Drawing.Imaging.ImageFormat.Png)
                    bajtyPng = ms.ToArray()
                End Using
            End Using

            Dim zapytania As New List(Of String)()
            PobieranieSegmentow.Klient = PobieranieSegmentow.UtworzKlienta(New FikcyjnyHandlerWmsFallback(zapytania, bajtyPng))

            Dim uklad = UkladWspolrzednych.PL2000Strefa6
            Dim zasieg As New Zasieg(6020000, 6540000, 6020100, 6540100)
            Dim zrodlo As New Dictionary(Of String, PlikWarstw)(StringComparer.OrdinalIgnoreCase) From {
                {"trueortho", New PlikWarstw With {.Adres = "https://example.invalid/TrueOrtho?request=GetMap&version=1.3.0&CRS=EPSG:2180&layers="}}
            }
            Dim zestaw As New ZestawWarstw()
            zestaw.Dodaj("PrawdziwaOrtofotomapa", 100, "https://example.invalid/TrueOrtho?request=GetMap&version=1.3.0&CRS=EPSG:2180&layers=", "trueortho")

            Dim zadanie As New ZadaniePobierania With {
                .Uklad = uklad,
                .Siatka = New Siatka(zasieg, 1.0, 100),
                .Zbiory = zestaw.Zbiory(),
                .ZrodlaMap = zrodlo,
                .Format = "png",
                .LimitCzasuSekundy = 15,
                .Folder = Path.Combine(Path.GetTempPath(), "MapoTero_podglad_fallback") & Path.DirectorySeparatorChar
            }

            Using silnik As New PodgladWarstwSilnik()
                silnik.Bok = 32
                silnik.SprawdzIZaktualizujParametry(zasieg.Srodek, 1.0, uklad, wymus:=True)
                Dim res = Await silnik.PobierzPodgladAsync(zadanie, zestaw, Threading.CancellationToken.None)
                Using bmpPodgladu = res.Item1
                    Assert.NotNull(bmpPodgladu)
                    Assert.Empty(res.Item2)
                    Dim srodekKolor = bmpPodgladu.GetPixel(16, 16)
                    Assert.True(srodekKolor.B > 180 AndAlso srodekKolor.R < 100, $"Oczekiwano niebieskiego koloru po reprojekcji, otrzymano {srodekKolor}")
                End Using
                Assert.Contains(zapytania, Function(u) u.Contains("EPSG:2177"))
                Assert.Contains(zapytania, Function(u) u.Contains("EPSG:2180"))
            End Using
        Finally
            PobieranieSegmentow.Klient = poprzedniKlient
        End Try
    End Function

    <Fact>
    Public Async Function PobieranieSegmentow_KafleXyzPrzeliczajaSieNaPl2000DoDxf() As Threading.Tasks.Task
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_XyzPl2000_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Dim poprzedniKlient = PobieranieSegmentow.Klient
        Try
            Dim kafelPng() As Byte
            Using bmp As New Drawing.Bitmap(256, 256)
                Using g = Drawing.Graphics.FromImage(bmp)
                    g.Clear(Drawing.Color.Goldenrod)
                End Using
                Using ms As New MemoryStream()
                    bmp.Save(ms, Drawing.Imaging.ImageFormat.Png)
                    kafelPng = ms.ToArray()
                End Using
            End Using

            Dim zapytania As New List(Of String)()
            PobieranieSegmentow.Klient = PobieranieSegmentow.UtworzKlienta(New FikcyjnyHandlerWmsFallback(zapytania, kafelPng))

            Dim plikXyz As New PlikWarstw With {
                .Typ = TypUslugiMapowej.Xyz,
                .Adres = "https://tiles.example.invalid/{z}/{x}/{y}.png",
                .ZMin = 10,
                .ZMax = 18
            }
            plikXyz.Warstwy.Add(New WarstwaMapy With {.Nazwa = "osm", .Tytul = "OSM"})

            Dim zadanie As New ZadaniePobierania With {
                .AdresSerwera = plikXyz.Adres,
                .Warstwy = New List(Of String) From {"osm"},
                .Zbiory = New List(Of String) From {"osm_xyz"},
                .Adresy = New List(Of String) From {plikXyz.Adres},
                .ZrodlaMap = New Dictionary(Of String, PlikWarstw)(StringComparer.OrdinalIgnoreCase) From {{"osm_xyz", plikXyz}},
                .Uklad = UkladWspolrzednych.PL2000Strefa6,
                .Siatka = New Siatka(New Zasieg(6020000, 6540000, 6020100, 6540100), 1.0, 100),
                .Format = "png",
                .Prefiks = "seg",
                .Folder = folder,
                .IloscProb = 1,
                .LiczbaWatkow = 1
            }

            Dim wynik = Await PobieranieSegmentow.PobierzAsync(zadanie, Nothing, Threading.CancellationToken.None)
            Assert.Equal(0, wynik.Nieudane)
            Assert.Equal(0, PobieranieSegmentow.PoliczBrakujace(zadanie))
            Assert.NotEmpty(zapytania)
        Finally
            PobieranieSegmentow.Klient = poprzedniKlient
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Function

    Private NotInheritable Class FikcyjnyHandlerWmsFallback
        Inherits Net.Http.HttpMessageHandler

        Private ReadOnly _zapytania As List(Of String)
        Private ReadOnly _png() As Byte

        Public Sub New(zapytania As List(Of String), png() As Byte)
            _zapytania = zapytania
            _png = png
        End Sub

        Protected Overrides Function SendAsync(request As Net.Http.HttpRequestMessage, cancellationToken As Threading.CancellationToken) As Threading.Tasks.Task(Of Net.Http.HttpResponseMessage)
            Dim url = request.RequestUri.ToString()
            _zapytania.Add(url)
            If url.IndexOf("EPSG:2177", StringComparison.OrdinalIgnoreCase) >= 0 Then
                Dim xml = "<?xml version='1.0' encoding='UTF-8'?><ServiceExceptionReport version=""1.3.0""><ServiceException code=""InvalidSRS"">msWMSLoadGetMapParams(): WMS server error. Invalid CRS given</ServiceException></ServiceExceptionReport>"
                Dim resp As New Net.Http.HttpResponseMessage(Net.HttpStatusCode.OK) With {
                    .Content = New Net.Http.StringContent(xml, System.Text.Encoding.UTF8, "text/xml")
                }
                Return Threading.Tasks.Task.FromResult(resp)
            End If
            Dim imgResp As New Net.Http.HttpResponseMessage(Net.HttpStatusCode.OK) With {
                .Content = New Net.Http.ByteArrayContent(_png)
            }
            imgResp.Content.Headers.ContentType = New Net.Http.Headers.MediaTypeHeaderValue("image/png")
            Return Threading.Tasks.Task.FromResult(imgResp)
        End Function
    End Class

End Class

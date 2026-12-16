'Copyright (C) <2015>  pajakt
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Data.SQLite
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.IO.Compression
Imports System.Threading
Imports System.Xml.Linq
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

<Trait("Kategoria", "Wolne")>
Public Class EksportTesty

    ''' <summary>Siatka 2 x 2 segmenty po 256 px, piksel 1 m (PL-1992, okolice Warszawy).</summary>
    Private Shared Function Siatka2x2() As Siatka
        Return New Siatka(New Zasieg(487000, 637000, 487512, 637512), 1.0, 256)
    End Function

    Private Shared Function NowyFolder() As String
        Dim f = Path.Combine(Path.GetTempPath(), "MapoTero_Eksport_" & Guid.NewGuid().ToString("N")) & Path.DirectorySeparatorChar
        Directory.CreateDirectory(f)
        Return f
    End Function

    Private Shared Sub Usun(folder As String)
        If Not Directory.Exists(folder) Then Exit Sub
        Try
            Directory.Delete(folder, True)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            SQLiteConnection.ClearAllPools()
            GC.Collect()
            GC.WaitForPendingFinalizers()
            Directory.Delete(folder, True)
        End Try
    End Sub

    ''' <summary>Zapisuje 4 segmenty; rysuj - rysowanie zawartości segmentu (wiersz, kolumna) na przezroczystym tle.</summary>
    Private Shared Sub UtworzSegmenty(folder As String, rozszerzenie As String, rysuj As Action(Of Graphics, Integer, Integer))
        For w = 1 To 2
            For k = 1 To 2
                Using bmp As New Bitmap(256, 256, PixelFormat.Format32bppArgb)
                    Using g = Graphics.FromImage(bmp)
                        g.Clear(Color.Transparent)
                        rysuj(g, w, k)
                    End Using
                    Dim plik = folder & "_" & w.ToString("D2") & "_" & k.ToString("D2") & "." & rozszerzenie
                    If rozszerzenie = "jpg" Then
                        Using rgb As New Bitmap(256, 256, PixelFormat.Format24bppRgb)
                            Using g = Graphics.FromImage(rgb)
                                g.Clear(Color.White)
                                g.DrawImage(bmp, 0, 0, 256, 256)
                            End Using
                            rgb.Save(plik, ImageFormat.Jpeg)
                        End Using
                    Else
                        bmp.Save(plik, ImageFormat.Png)
                    End If
                End Using
            Next
        Next
    End Sub

    Private Shared Function Zrodlo(folder As String, rozszerzenie As String) As ZrodloSegmentow
        Return New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, rozszerzenie, Siatka2x2())
    End Function

    <Fact>
    Public Sub EksportKreatora_PrzerwanyZapisZostawiaPoprzedniPlik()
        Dim folder = NowyFolder()
        Try
            Dim plik = Path.Combine(folder, "mapa.mbtiles")
            File.WriteAllText(plik, "poprzednia mapa")
            Dim z = Zadanie(RodzajEksportu.MBTiles, Zrodlo(folder, "png"), plik)
            Assert.ThrowsAny(Of OperationCanceledException)(
                Sub() EksportMapy.EksportujBezpiecznie(z, Nothing, New CancellationToken(True)))
            Assert.Equal("poprzednia mapa", File.ReadAllText(plik))
            Assert.Equal(plik, z.Plik)
            Assert.Empty(Directory.GetDirectories(folder))
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub KreatorCad_WymieniaPakietIZapisujeSciezkeDocelowaRastra()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.Red))
            Dim plikDxf = Path.Combine(folder, "mapa.dxf")
            Dim plikJpg = Path.ChangeExtension(plikDxf, ".jpg")
            File.WriteAllText(plikJpg, "stary raster")
            Dim z = Zadanie(RodzajEksportu.GeoTiff, Zrodlo(folder, "png"), plikJpg)
            z.FormatArkusza = FormatArkusza.Jpeg
            z.Georeferencja = New OpcjeGeoreferencji With {.WorldFile = True}
            Dim wynik = EksportMapy.EksportujProjektCad(z, plikDxf, "", Nothing, True, System.Text.Encoding.ASCII, Nothing, CancellationToken.None)
            Dim pliki = PodsumowanieKreatora.PlikiPakietuCad(plikDxf, FormatArkusza.Jpeg, True)
            Assert.All(pliki, Sub(plik) Assert.Contains(plik, wynik.Pliki))
            Assert.All(pliki, Sub(plik) Assert.True(File.Exists(plik), plik))
            Dim kodowanie = EksportCad.KodowanieRysunku(System.Text.Encoding.ASCII)
            Dim scr = File.ReadAllText(Path.ChangeExtension(plikDxf, ".scr"), kodowanie)
            Dim zapisanaSciezka = kodowanie.GetString(kodowanie.GetBytes(plikJpg))
            Assert.Contains("=""" & zapisanaSciezka & """", scr, StringComparison.OrdinalIgnoreCase)
            Assert.Contains(".\mapa.jpg", File.ReadAllText(plikDxf), StringComparison.OrdinalIgnoreCase)
            Assert.DoesNotContain(".mapotero-", scr)
            Assert.Equal(plikJpg, z.Plik)
            Assert.Empty(Directory.GetDirectories(folder))
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub KreatorCad_KolizjaSkryptuCofaPodmianeRysunkuIRastra()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.Red))
            Dim plikDxf = Path.Combine(folder, "mapa.dxf")
            Dim plikJpg = Path.ChangeExtension(plikDxf, ".jpg")
            File.WriteAllText(plikDxf, "stary rysunek")
            File.WriteAllText(plikJpg, "stary raster")
            Dim blokada = Directory.CreateDirectory(Path.ChangeExtension(plikDxf, ".scr")).FullName
            Dim z = Zadanie(RodzajEksportu.GeoTiff, Zrodlo(folder, "png"), plikJpg)
            z.FormatArkusza = FormatArkusza.Jpeg
            z.Georeferencja = New OpcjeGeoreferencji With {.WorldFile = True}
            Assert.ThrowsAny(Of IOException)(Sub() EksportMapy.EksportujProjektCad(z, plikDxf, "", Nothing, False,
                                                                                   System.Text.Encoding.ASCII, Nothing, CancellationToken.None))
            Assert.Equal("stary rysunek", File.ReadAllText(plikDxf))
            Assert.Equal("stary raster", File.ReadAllText(plikJpg))
            Assert.Equal(blokada, Assert.Single(Directory.GetDirectories(folder)))
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub WymianaPlikow_CofaPodmianeGdyDrugiPlikNieMozeZostacZapisany()
        Dim folder = NowyFolder()
        Try
            Dim roboczy = Directory.CreateDirectory(Path.Combine(folder, "roboczy")).FullName
            File.WriteAllText(Path.Combine(folder, "mapa.tif"), "poprzednia mapa")
            Directory.CreateDirectory(Path.Combine(folder, "mapa.tfw"))
            Dim nowe = {Path.Combine(roboczy, "mapa.tif"), Path.Combine(roboczy, "mapa.tfw")}
            For Each plik In nowe
                File.WriteAllText(plik, "nowy plik")
            Next
            Assert.ThrowsAny(Of IOException)(Sub() WymianaPlikowMapy.Zatwierdz(nowe, folder, Path.Combine(roboczy, "kopie")))
            Assert.Equal("poprzednia mapa", File.ReadAllText(Path.Combine(folder, "mapa.tif")))
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub EksportKreatora_MaskaKorytarzaJestWidocznaWGotowychKaflach()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.Red))
            Dim siatka = Siatka2x2()
            Dim u = UkladWspolrzednych.PL1992
            Dim naTrasie As New PunktXY(487200, 637250)
            Dim pozaTrasa As New PunktXY(487275, 637250)
            Dim trasa As New Korytarz With {.SzerokoscMetry = 30}
            trasa.DodajLinie({u.DoWgs84(487200, 637100), u.DoWgs84(487200, 637400)})
            Dim zr As New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka,
                                          przytnijDoObszaru:=True, maska:=trasa.UtworzMaske(siatka.Obszar, u))
            Dim z = Zadanie(RodzajEksportu.MBTiles, zr, folder & "korytarz.mbtiles")
            z.KaflePng = True
            Dim wyniki = EksportMapy.EksportujBezpiecznie(z, Nothing, CancellationToken.None)
            Assert.Equal(z.Plik, Assert.Single(wyniki))
            Using pol = Polacz(z.Plik)
                For Each punkt In {naTrasie, pozaTrasa}
                    Dim p = PikselKafla(punkt, 16)
                    Dim dane = TryCast(Zapytanie(pol, $"SELECT tile_data FROM tiles WHERE zoom_level=16 AND tile_column={p.Item1} AND tile_row={(1 << 16) - 1 - p.Item2}"), Byte())
                    If punkt.Equals(naTrasie) Then Assert.NotNull(dane)
                    If dane Is Nothing Then Continue For
                    Using bmp = Obraz(dane)
                        Assert.Equal(punkt.Equals(naTrasie), bmp.GetPixel(p.Item3, p.Item4).A > 0)
                    End Using
                Next
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    Private Shared Function Zadanie(rodzaj As RodzajEksportu, zrodlo As ZrodloSegmentow, plik As String) As ZadanieEksportu
        Dim m As New MetadaneMapy With {.Tytul = "Test warstwa", .DataPobrania = New Date(2026, 10, 19)}
        m.Warstwy.Add("Test warstwa")
        m.DodajZrodlo("Źródło testowe")
        Return New ZadanieEksportu With {.Rodzaj = rodzaj, .Zrodlo = zrodlo, .Uklad = UkladWspolrzednych.PL1992, .Plik = plik,
                                         .PoziomMin = 15, .PoziomMax = 16, .JakoscJpeg = 90, .Metadane = m, .Nazwa = m.Nazwa}
    End Function

    Private Shared Function Polacz(plik As String) As SQLiteConnection
        Dim p As New SQLiteConnection("Data Source=" & plik & ";Version=3;Pooling=False;")
        p.Open()
        Return p
    End Function

    Private Shared Function Zapytanie(pol As SQLiteConnection, sql As String) As Object
        Using cmd As New SQLiteCommand(sql, pol)
            Return cmd.ExecuteScalar()
        End Using
    End Function

    Private Shared Function Obraz(dane() As Byte) As Bitmap
        Using ms As New MemoryStream(dane), o = Image.FromStream(ms)
            Return New Bitmap(o)
        End Using
    End Function

    ''' <summary>Kafel i piksel Web Mercator punktu siatki PL-1992 na poziomie z.</summary>
    Private Shared Function PikselKafla(p As PunktXY, z As Integer) As Tuple(Of Integer, Integer, Integer, Integer)
        Dim g = UkladWspolrzednych.PL1992.DoWgs84(p)
        Dim px = WebMercator.PikselX(g.Dlugosc, z), py = WebMercator.PikselY(g.Szerokosc, z)
        Dim tx = CInt(Math.Floor(px / 256)), ty = CInt(Math.Floor(py / 256))
        Return Tuple.Create(tx, ty, CInt(Math.Floor(px - tx * 256)), CInt(Math.Floor(py - ty * 256)))
    End Function

    <Fact>
    Public Sub MBTilesNakladkaZPrzezroczystoscia()
        Dim folder = NowyFolder()
        Try
            'lewa połowa każdego segmentu czerwona, prawa - przezroczysta
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.FillRectangle(Brushes.Red, 0, 0, 128, 256))
            Dim z = Zadanie(RodzajEksportu.MBTiles, Zrodlo(folder, "png"), folder & "mapa.mbtiles")
            z.Nakladka = True
            Assert.True(z.Png)
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)

            Using pol = Polacz(z.Plik)
                Assert.Equal("overlay", Zapytanie(pol, "SELECT value FROM metadata WHERE name = 'type'"))
                Assert.Equal("png", Zapytanie(pol, "SELECT value FROM metadata WHERE name = 'format'"))
                Assert.Equal("Test warstwa (2026-10-19)", Zapytanie(pol, "SELECT value FROM metadata WHERE name = 'name'"))
                Assert.Equal("Źródło: Źródło testowe", Zapytanie(pol, "SELECT value FROM metadata WHERE name = 'attribution'"))
                Assert.Contains("Data pobrania: 2026-10-19", CStr(Zapytanie(pol, "SELECT value FROM metadata WHERE name = 'description'")))
                Assert.True(CLng(Zapytanie(pol, "SELECT COUNT(*) FROM tiles WHERE zoom_level = 16")) > 0)
                Assert.True(CLng(Zapytanie(pol, "SELECT COUNT(*) FROM tiles WHERE zoom_level = 15")) > 0)

                'środek lewej (czerwonej) i prawej (przezroczystej) połowy segmentu (1,1)
                Dim s = Siatka2x2()
                Dim seg = s.Segment(1, 1)
                For Each przypadek In {Tuple.Create(New PunktXY(seg.XDol + 128, seg.YLewy + 64), True),
                                       Tuple.Create(New PunktXY(seg.XDol + 128, seg.YLewy + 192), False)}
                    Dim t = PikselKafla(przypadek.Item1, 16)
                    Dim dane = TryCast(Zapytanie(pol, "SELECT tile_data FROM tiles WHERE zoom_level = 16 AND tile_column = " & t.Item1 &
                                                      " AND tile_row = " & ((1 << 16) - 1 - t.Item2)), Byte())
                    Assert.NotNull(dane)
                    Using bmp = Obraz(dane)
                        Dim kolor = bmp.GetPixel(t.Item3, t.Item4)
                        If przypadek.Item2 Then
                            Assert.Equal(255, kolor.A)
                            Assert.InRange(kolor.R, 250, 255)
                            Assert.InRange(kolor.G, 0, 5)
                        Else
                            Assert.Equal(0, kolor.A)
                        End If
                    End Using
                Next
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub LaczenieWarstwZKryciemIBialymTlem()
        Dim podstawa = NowyFolder()
        Dim nakladka = NowyFolder()
        Try
            UtworzSegmenty(podstawa, "jpg", Sub(g, w, k) g.Clear(Color.Red))
            'nakładka: białe tło z niebieskim kwadratem w środku segmentu (1,1)
            UtworzSegmenty(nakladka, "jpg", Sub(g, w, k)
                                                 g.Clear(Color.White)
                                                 If w = 1 AndAlso k = 1 Then g.FillRectangle(Brushes.Blue, 64, 64, 128, 128)
                                             End Sub)
            Dim warstwa = Zrodlo(nakladka, "jpg")
            warstwa.BialePrzezroczyste = True
            Dim z = Zadanie(RodzajEksportu.MBTiles, Zrodlo(podstawa, "jpg"), podstawa & "mapa.mbtiles")
            z.PoziomMin = 16
            z.Nakladki.Add(New WarstwaEksportu With {.Zrodlo = warstwa, .Uklad = UkladWspolrzednych.PL1992, .Krycie = 0.5})
            Assert.Equal(2, z.WarstwyRenderowania().Count)
            Assert.False(z.Png)
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)

            Using pol = Polacz(z.Plik)
                Assert.Equal("baselayer", Zapytanie(pol, "SELECT value FROM metadata WHERE name = 'type'"))
                Dim seg = Siatka2x2().Segment(1, 1)
                'środek niebieskiego kwadratu: czerwony + niebieski z kryciem 50%; narożnik segmentu (białe tło nakładki) - czerwony
                For Each przypadek In {Tuple.Create(New PunktXY(seg.XDol + 128, seg.YLewy + 128), Color.FromArgb(128, 0, 127)),
                                       Tuple.Create(New PunktXY(seg.XGora - 20, seg.YLewy + 20), Color.FromArgb(255, 0, 0))}
                    Dim t = PikselKafla(przypadek.Item1, 16)
                    Dim dane = TryCast(Zapytanie(pol, "SELECT tile_data FROM tiles WHERE zoom_level = 16 AND tile_column = " & t.Item1 &
                                                      " AND tile_row = " & ((1 << 16) - 1 - t.Item2)), Byte())
                    Assert.NotNull(dane)
                    Using bmp = Obraz(dane)
                        Dim kolor = bmp.GetPixel(t.Item3, t.Item4)
                        Assert.InRange(CInt(kolor.R), przypadek.Item2.R - 25, przypadek.Item2.R + 25)
                        Assert.InRange(CInt(kolor.G), przypadek.Item2.G - 25, przypadek.Item2.G + 25)
                        Assert.InRange(CInt(kolor.B), przypadek.Item2.B - 25, przypadek.Item2.B + 25)
                    End Using
                Next
            End Using
        Finally
            Usun(podstawa)
            Usun(nakladka)
        End Try
    End Sub

    <Fact>
    Public Sub SQLiteDBOdwroconePoziomyITabelaInfo()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "jpg", Sub(g, w, k) g.Clear(Color.Green))
            Dim z = Zadanie(RodzajEksportu.SQLiteDB, Zrodlo(folder, "jpg"), folder & "mapa.sqlitedb")
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)

            Using pol = Polacz(z.Plik)
                Assert.Equal(2L, CLng(Zapytanie(pol, "SELECT COUNT(DISTINCT z) FROM tiles")))
                Assert.Equal(1L, CLng(Zapytanie(pol, "SELECT MIN(z) FROM tiles")))
                Assert.Equal(2L, CLng(Zapytanie(pol, "SELECT MAX(z) FROM tiles")))
                Assert.Equal(0L, CLng(Zapytanie(pol, "SELECT COUNT(*) FROM tiles WHERE s <> 0")))
                Assert.Equal(2L, CLng(Zapytanie(pol, "SELECT maxzoom FROM info")))
                Assert.Equal(1L, CLng(Zapytanie(pol, "SELECT minzoom FROM info")))
                Assert.Equal("BigPlanet", Zapytanie(pol, "SELECT tilenumbering FROM info"))
                'po zapisie baza wraca do zwykłego dziennika (WAL tylko na czas eksportu)
                Assert.Equal("delete", CStr(Zapytanie(pol, "PRAGMA journal_mode")).ToLowerInvariant())
                'kafle numerowane jak XYZ (wiersze od północy)
                Dim r = WebMercator.ZakresKafli(EksportMapy.ObszarKafli(z), 16)
                Assert.Equal(CLng(r.Item1), CLng(Zapytanie(pol, "SELECT MIN(x) FROM tiles WHERE z = 1")))
                Assert.Equal(CLng(r.Item2), CLng(Zapytanie(pol, "SELECT MIN(y) FROM tiles WHERE z = 1")))
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub OruxMapsFolderBazaIKalibracja()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.Yellow))
            Dim z = Zadanie(RodzajEksportu.OruxMaps, Zrodlo(folder, "png"), folder & "_eksport_2x2_oruxmaps")
            Directory.CreateDirectory(z.Plik)
            Dim baza = Path.Combine(z.Plik, MapaOruxMaps.NazwaBazy)
            Dim xmlPlik = Path.Combine(z.Plik, "_eksport_2x2_oruxmaps" & MapaOruxMaps.RozszerzenieKalibracji)
            Dim notatki = Path.Combine(z.Plik, "notatki.txt")
            File.WriteAllText(notatki, "własne pliki")
            File.WriteAllText(baza, "poprzednia baza")
            File.WriteAllText(xmlPlik, "poprzednia kalibracja")

            EksportMapy.EksportujBezpiecznie(z, Nothing, CancellationToken.None)

            Assert.Equal("własne pliki", File.ReadAllText(notatki))
            Assert.True(File.Exists(baza))
            Assert.True(File.Exists(xmlPlik))
            Dim doc = XDocument.Load(xmlPlik)
            Dim ns As XNamespace = "http://oruxtracker.com/app/res/calibration"
            Dim poziomy = doc.Root.Element(ns + "MapCalibration").Elements(ns + "MapCalibration").ToList()
            Assert.Equal(2, poziomy.Count)

            Using pol = Polacz(Path.Combine(z.Plik, MapaOruxMaps.NazwaBazy))
                Assert.Equal("pl_PL", Zapytanie(pol, "SELECT locale FROM android_metadata"))
                For Each p In poziomy
                    Dim poziom = p.Attribute("layerLevel").Value
                    Dim chunks = p.Element(ns + "MapChunks")
                    'kafle poziomu numerowane od 0 i mieszczą się w zakresie z kalibracji
                    Assert.Equal(0L, CLng(Zapytanie(pol, "SELECT MIN(x) FROM tiles WHERE z = " & poziom)))
                    Assert.Equal(0L, CLng(Zapytanie(pol, "SELECT MIN(y) FROM tiles WHERE z = " & poziom)))
                    Assert.True(CLng(Zapytanie(pol, "SELECT MAX(x) FROM tiles WHERE z = " & poziom)) < CLng(chunks.Attribute("xMax").Value))
                    Assert.True(CLng(Zapytanie(pol, "SELECT MAX(y) FROM tiles WHERE z = " & poziom)) < CLng(chunks.Attribute("yMax").Value))
                Next
            End Using
            Assert.Contains("Test warstwa (2026-10-19)", doc.Root.Element(ns + "MapCalibration").Element(ns + "MapName").Value)
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub KmzNakladkaWPngZOpisem()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.FillEllipse(Brushes.Black, 50, 50, 100, 100))
            Dim z = Zadanie(RodzajEksportu.Kmz, Zrodlo(folder, "png"), folder & "mapa.kmz")
            z.Nakladka = True
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Using zip = ZipFile.OpenRead(z.Plik)
                Assert.Contains(zip.Entries, Function(e) e.FullName.StartsWith("files/") AndAlso e.FullName.EndsWith(".png"))
                Using r As New StreamReader(zip.GetEntry("doc.kml").Open())
                    Assert.Contains("Źródło testowe", r.ReadToEnd())
                End Using
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub BrakujaceSegmentyIMaDane()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.Gray))
            File.Delete(folder & "_02_02.png")
            Dim zr = Zrodlo(folder, "png")
            Assert.Equal(3, zr.LiczbaSegmentow)
            Dim s = Siatka2x2()
            Assert.True(zr.MaDane(s.Segment(1, 1)))
            Dim brak = s.Segment(2, 2)
            Assert.False(zr.MaDane(New Zasieg(brak.XDol + 10, brak.YLewy + 10, brak.XGora - 10, brak.YPrawy - 10)))
            Assert.False(zr.MaDane(New Zasieg(0, 0, 10, 10)))
            Dim r As Double, g2 As Double, b As Double, a As Double
            Assert.False(zr.Probka(brak.Srodek.X, brak.Srodek.Y, r, g2, b, a))
            Assert.True(zr.Probka(s.Segment(1, 1).Srodek.X, s.Segment(1, 1).Srodek.Y, r, g2, b, a))
            Assert.Equal(255.0, a, 3)
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub SzacowanieRozmiaruILimit()
        Dim folder = NowyFolder()
        Try
            'segmenty z szumem - kafle JPEG o niebanalnym rozmiarze
            Dim los As New Random(7)
            UtworzSegmenty(folder, "png", Sub(g, w, k)
                                              For i = 0 To 400
                                                  Using pedzel As New SolidBrush(Color.FromArgb(255, los.Next(256), los.Next(256), los.Next(256)))
                                                      g.FillRectangle(pedzel, los.Next(256), los.Next(256), 12, 12)
                                                  End Using
                                              Next
                                          End Sub)
            Dim z = Zadanie(RodzajEksportu.MBTiles, Zrodlo(folder, "png"), folder & "mapa.mbtiles")
            Dim s = EksportMapy.SzacujRozmiar(z, 16, CancellationToken.None)
            Assert.True(s.Probki > 0)
            Assert.True(s.Bajty > 0)
            Assert.Equal(2, s.Poziomy.Count)
            Assert.Equal(16, EksportMapy.PoziomDlaLimitu(s, Long.MaxValue))
            Assert.Equal(-1, EksportMapy.PoziomDlaLimitu(s, 0))
            Assert.Equal(15, EksportMapy.PoziomDlaLimitu(s, s.Poziomy(15)))

            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Using pol = Polacz(z.Plik)
                Dim rzeczywisty = CLng(Zapytanie(pol, "SELECT SUM(LENGTH(tile_data)) FROM tiles"))
                Assert.InRange(rzeczywisty, s.Bajty \ 4, s.Bajty * 4)
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub MBTilesSciezkaZeSrednikiemIStarymDziennikiem()
        'średnik jest dozwolony w nazwach folderów Windows - dawniej psuł tekst połączenia z bazą;
        'pozostały plik -wal przerwanego eksportu nie może trafić do nowej bazy
        Dim folder = NowyFolder()
        Try
            Dim podfolder = folder & "mapy;2026" & Path.DirectorySeparatorChar
            Directory.CreateDirectory(podfolder)
            UtworzSegmenty(podfolder, "png", Sub(g, w, k) g.Clear(Color.Blue))
            Dim plik = podfolder & "mapa.mbtiles"
            File.WriteAllBytes(plik & "-wal", New Byte() {1, 2, 3, 4, 5, 6, 7, 8})
            Dim z = Zadanie(RodzajEksportu.MBTiles, Zrodlo(podfolder, "png"), plik)
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)

            Assert.False(File.Exists(plik & "-wal"))
            Dim b As New SQLiteConnectionStringBuilder With {.DataSource = plik, .Pooling = False}
            Using pol As New SQLiteConnection(b.ToString())
                pol.Open()
                Assert.True(CLng(Zapytanie(pol, "SELECT COUNT(*) FROM tiles")) > 0)
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    ''' <summary>
    ''' Mapa TrekBuddy / Locus Map z okna Eksport mapy: archiwum .tar z kaflami 512 px nazwanymi wg położenia, plikiem .map
    ''' i listą .set; folder roboczy usunięty po spakowaniu.
    ''' </summary>
    <Fact>
    Public Sub EksportTrekBuddy_ArchiwumZKaflamiMapISet()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.FromArgb(255, 30 * w, 40 * k, 100)))
            Dim plikTar = folder & "_trekbuddy.tar"
            Dim z = Zadanie(RodzajEksportu.TrekBuddy, Zrodlo(folder, "png"), plikTar)
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Assert.True(File.Exists(plikTar))
            Assert.False(Directory.Exists(folder & "_trekbuddy.tar.robocze"))
            Dim nazwy As New List(Of String)
            Using fs = File.OpenRead(plikTar), r As New System.Formats.Tar.TarReader(fs)
                Dim wpis = r.GetNextEntry()
                While wpis IsNot Nothing
                    nazwy.Add(wpis.Name.Replace("\"c, "/"c))
                    'ustar jak w dawnej wersji (SharpZipLib) - bez wpisów PAX przed każdym plikiem
                    Assert.Equal(System.Formats.Tar.TarEntryFormat.Ustar, wpis.Format)
                    wpis = r.GetNextEntry()
                End While
            End Using
            Assert.Contains("_trekbuddy.map", nazwy)
            Assert.Contains("_trekbuddy.set", nazwy)
            'arkusz 512 x 512 px - jeden kafel
            Assert.Contains("set/_trekbuddy_0_0.jpg", nazwy)
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub RenderujKafel_WarstwaBezZrodla_JestPomijana()
        ' MT-047: warstwa kreatora wielowarstwowego MBTiles bez pobranej sesji (Zrodlo = Nothing) obok warstwy z dysku
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.ForestGreen))
            Dim warstwy As New List(Of WarstwaEksportu) From {
                New WarstwaEksportu With {.Zrodlo = Nothing},
                New WarstwaEksportu With {.Zrodlo = Zrodlo(folder, "png")}}
            Using kafel = EksportMapy.RenderujKafel(warstwy, 64, 64, 1,
                Function(x, y) UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(487512 - y * 8, 637000 + x * 8)))
                Assert.NotNull(kafel)
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    <Theory>
    <InlineData("Kaszuby")>
    <InlineData("Kaszuby.tar.robocze")>
    Public Sub EksportTrekBuddy_FolderUzytkownika_NieJestUsuwany(nazwaFolderu As String)
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.ForestGreen))
            Dim folderUzytkownika = Path.Combine(folder, nazwaFolderu)
            Directory.CreateDirectory(folderUzytkownika)
            File.WriteAllText(Path.Combine(folderUzytkownika, "conf.txt"), "sesja")
            Dim z = Zadanie(RodzajEksportu.TrekBuddy, Zrodlo(folder, "png"), folder & "Kaszuby.tar")
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Assert.True(File.Exists(folder & "Kaszuby.tar"))
            Assert.Equal("sesja", File.ReadAllText(Path.Combine(folderUzytkownika, "conf.txt")))
            Assert.Single(Directory.GetDirectories(folder))
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub EksportTrekBuddy_PrzerwanieZachowujePoprzednieArchiwum()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.ForestGreen))
            Dim plikTar = Path.Combine(folder, "mapa.tar")
            File.WriteAllText(plikTar, "poprzedni eksport")
            Dim z = Zadanie(RodzajEksportu.TrekBuddy, Zrodlo(folder, "png"), plikTar)

            Assert.ThrowsAny(Of OperationCanceledException)(
                Sub() EksportMapy.Eksportuj(z, Nothing, New CancellationToken(canceled:=True)))

            Assert.Equal("poprzedni eksport", File.ReadAllText(plikTar))
            Assert.Empty(Directory.GetDirectories(folder))
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub EksportTrekBuddy_DlugaPolskaNazwa_MiesciSieWUstar()
        ' MT-054: nazwa pliku ze 100 polskimi znakami przekraczała limit 100 bajtów nazwy w formacie USTAR
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.ForestGreen))
            Dim plikTar = folder & New String("ż"c, 100) & ".tar"
            Dim z = Zadanie(RodzajEksportu.TrekBuddy, Zrodlo(folder, "png"), plikTar)
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Assert.True(File.Exists(plikTar))
            Using fs = File.OpenRead(plikTar), r As New System.Formats.Tar.TarReader(fs)
                Dim wpis = r.GetNextEntry()
                Dim liczba = 0
                While wpis IsNot Nothing
                    Assert.True(System.Text.Encoding.UTF8.GetByteCount(Path.GetFileName(wpis.Name)) <= 100, wpis.Name)
                    liczba += 1
                    wpis = r.GetNextEntry()
                End While
                Assert.True(liczba >= 3)
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    ''' <summary>
    ''' Arkusz JPEG z plikami .tab i world file (formaty dawnego okna scalania); przerwany eksport nie usuwa poprzedniego
    ''' arkusza o tej samej nazwie (zapis przez plik tymczasowy).
    ''' </summary>
    <Fact>
    Public Sub EksportArkuszJpegZGeoreferencja_PrzerwanieZostawiaPoprzedni()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.FromArgb(255, 30 * w, 40 * k, 100)))
            Dim plikJpg = folder & "arkusz.jpg"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, Zrodlo(folder, "png"), plikJpg)
            z.FormatArkusza = FormatArkusza.Jpeg
            z.Georeferencja = New OpcjeGeoreferencji With {.WorldFile = True, .Tab = True}
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Assert.True(File.Exists(plikJpg))
            Assert.True(File.Exists(folder & "arkusz.tab"))
            Assert.True(File.Exists(folder & "arkusz.jpgw"))
            Assert.Empty(z.BrakujaceSegmenty)
            Dim rozmiar = New FileInfo(plikJpg).Length

            Using cts As New CancellationTokenSource()
                cts.Cancel()
                Assert.ThrowsAny(Of OperationCanceledException)(Sub() EksportMapy.Eksportuj(z, Nothing, cts.Token))
            End Using
            Assert.True(File.Exists(plikJpg))
            Assert.Equal(rozmiar, New FileInfo(plikJpg).Length)
            Assert.False(File.Exists(plikJpg & ".tmp"))
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub EksportGeoTiffPodstawowyIPlikiCad()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.FromArgb(255, 30 * w, 40 * k, 100)))
            Dim plikTif = folder & "mapa.tif"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, Zrodlo(folder, "png"), plikTif)
            z.Georeferencja = New OpcjeGeoreferencji With {.WorldFile = True, .Map = True}

            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)

            Assert.True(File.Exists(plikTif))
            Dim fi As New FileInfo(plikTif)
            Assert.True(fi.Length > 1000)

            ' Weryfikacja plików georeferencji CAD / OziExplorer
            Dim plikTfw = folder & "mapa.tfw"
            Dim plikPrj = folder & "mapa.prj"
            Dim plikMap = folder & "mapa.map"

            Assert.True(File.Exists(plikTfw))
            Assert.True(File.Exists(plikPrj))
            Assert.True(File.Exists(plikMap))

            Dim prjTekst = File.ReadAllText(plikPrj)
            Assert.Contains("CS92", prjTekst)
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub TaSamaSiatkaPikseli_PorownujeZasiegIPiksel()
        Dim u = UkladWspolrzednych.PL1992
        Assert.True(EksportMapy.TaSamaSiatkaPikseli(Siatka2x2(), u, Siatka2x2(), u))
        'te same wymiary (2 x 2 segmenty po 256 px), ale siatka przesunięta o 128 m na wschód
        Dim przesunieta As New Siatka(New Zasieg(487000, 637128, 487512, 637640), 1.0, 256)
        Assert.False(EksportMapy.TaSamaSiatkaPikseli(przesunieta, u, Siatka2x2(), u))
        'te same wymiary w pikselach, ale inny rozmiar piksela
        Dim innyPiksel As New Siatka(New Zasieg(487000, 637000, 488024, 638024), 2.0, 256)
        Assert.False(EksportMapy.TaSamaSiatkaPikseli(innyPiksel, u, Siatka2x2(), u))
    End Sub

    <Fact>
    Public Sub EksportGeoTiffNakladkaPrzesunietaIZapisPasami()
        'nakładka o tych samych wymiarach siatki, przesunięta o 128 m na wschód, musi trafić we właściwe miejsce;
        'mały budżet pamięci wymusza zapis pasami po kilkadziesiąt wierszy
        Dim folder = NowyFolder()
        Dim folderNakl = NowyFolder()
        Dim budzet = EksportMapy.BudzetPamieciGeoTiff
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.Red))
            UtworzSegmenty(folderNakl, "png", Sub(g, w, k) g.Clear(Color.Blue))
            Dim plikTif = folder & "mapa.tif"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, Zrodlo(folder, "png"), plikTif)
            z.FormatArkusza = FormatArkusza.GeoTiff
            z.Georeferencja = New OpcjeGeoreferencji()
            Dim siatkaNakl As New Siatka(New Zasieg(487000, 637128, 487512, 637640), 1.0, 256)
            z.Nakladki.Add(New WarstwaEksportu With {
                .Zrodlo = New ZrodloSegmentow(folderNakl, "_", StylNumeracji.WierszKolumna, "png", siatkaNakl),
                .Uklad = UkladWspolrzednych.PL1992, .Krycie = 1})
            EksportMapy.BudzetPamieciGeoTiff = 512L * 7 * 50

            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)

            Using bmp As New Bitmap(plikTif)
                Assert.Equal(512, bmp.Width)
                Assert.Equal(512, bmp.Height)
                For Each y In {10, 49, 50, 300, 511}
                    Assert.Equal(Color.Red.ToArgb(), bmp.GetPixel(60, y).ToArgb())
                    Assert.Equal(Color.Blue.ToArgb(), bmp.GetPixel(200, y).ToArgb())
                    Assert.Equal(Color.Blue.ToArgb(), bmp.GetPixel(500, y).ToArgb())
                Next
            End Using
        Finally
            EksportMapy.BudzetPamieciGeoTiff = budzet
            Usun(folder)
            Usun(folderNakl)
        End Try
    End Sub

    <Fact>
    Public Sub EksportGeoTiffZKorekcjaMip()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "jpg", Sub(g, w, k) g.Clear(Color.DarkGreen))
            Dim plikTif = folder & "mapa_mip.tif"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, Zrodlo(folder, "jpg"), plikTif)
            z.FormatArkusza = FormatArkusza.GeoTiffJpeg
            z.KorekcjaMip = New OpcjeKorekcjiMip With {
                .Wlaczona = True,
                .Kontrast = 1.3F,
                .Nasycenie = 1.2F,
                .Wyostrzanie = 0.5F
            }

            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)

            Assert.True(File.Exists(plikTif))
            Dim fi As New FileInfo(plikTif)
            Assert.True(fi.Length > 500)
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub KmzGarminPodzialNaTomyWPelnejRozdzielczosci()
        'z podziałem na tomy limit kafli dotyczy jednego tomu - mapa nie może tracić rozdzielczości
        Dim folder = NowyFolder()
        Try
            For w = 1 To 2
                For k = 1 To 2
                    Using bmp As New Bitmap(600, 600, PixelFormat.Format24bppRgb)
                        Using g = Graphics.FromImage(bmp)
                            g.Clear(Color.FromArgb(40 * w, 60 * k, 90))
                        End Using
                        bmp.Save(folder & "_" & w.ToString("D2") & "_" & k.ToString("D2") & ".jpg", ImageFormat.Jpeg)
                    End Using
                Next
            Next
            Dim siatka As New Siatka(New Zasieg(270000, 539800, 271200, 541000), 1.0, 600)
            Dim zrodlo As New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "jpg", siatka)
            Dim plik = folder & "mapa.kmz"
            Dim z = Zadanie(RodzajEksportu.KmzGarmin, zrodlo, plik)
            z.MaksKafli = 2
            z.PodzialNaTomy = True

            Dim plan = EksportMapy.PlanKmz(z)
            Assert.True(plan.Pomniejszenie <= 1.001)
            Assert.True(plan.LiczbaKafli > 2)

            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)

            Assert.False(File.Exists(plik))
            Dim tomy = Directory.GetFiles(folder, "mapa_tom*.kmz")
            Assert.True(tomy.Length >= 2, "liczba tomów: " & tomy.Length)
            Dim lacznie = 0
            For Each t In tomy
                Using zip = ZipFile.OpenRead(t)
                    Dim kafle = zip.Entries.Where(Function(e) e.FullName.StartsWith("files/")).Count()
                    Assert.InRange(kafle, 1, 2)
                    lacznie += kafle
                End Using
            Next
            Assert.Equal(plan.LiczbaKafli, lacznie)
        Finally
            Usun(folder)
        End Try
    End Sub

    ''' <summary>
    ''' Kafel z wyostrzaniem renderowany z marginesem: dwa sąsiednie kafle są identyczne z połówkami jednego
    ''' podwójnego kafla, więc na ich styku nie ma linii mniejszej ostrości (dawniej kafel był wyostrzany bez sąsiadów).
    ''' </summary>
    <Fact>
    Public Sub KafleZWyostrzaniemBezSzwowNaStykach()
        Dim folder = NowyFolder()
        Try
            Dim los As New Random(3)
            For w = 1 To 2
                For k = 1 To 2
                    Dim piksele(256 * 256 - 1) As Integer
                    For i = 0 To piksele.Length - 1
                        Dim v = los.Next(40, 216)
                        piksele(i) = (&HFF << 24) Or (v << 16) Or (v << 8) Or v
                    Next
                    Using bmp = NakladanieObrazow.DoBitmapy(piksele, 256, 256)
                        bmp.Save(folder & "_" & w.ToString("D2") & "_" & k.ToString("D2") & ".png", ImageFormat.Png)
                    End Using
                Next
            Next
            Dim warstwy As New List(Of WarstwaEksportu) From {New WarstwaEksportu With {.Zrodlo = Zrodlo(folder, "png"), .Uklad = UkladWspolrzednych.PL1992}}
            Dim s = Siatka2x2()
            Dim korekta As New OpcjeKorekcjiMip()
            korekta.UstawWgProfilu(ProfilKorektyRastra.GarminMip)
            'piksel kafla = piksel segmentu (1 m), x0/y0 - przesunięcie od lewego górnego narożnika siatki
            Dim przelicz = Function(x0 As Integer, y0 As Integer) As Func(Of Double, Double, PunktGeo)
                               Return Function(x, y) UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(s.ZasiegSiatki.XGora - y0 - y, s.ZasiegSiatki.YLewy + x0 + x))
                           End Function
            Dim a, b, ab As Integer()
            Using bmp = EksportMapy.RenderujKafelZKorekta(warstwy, 100, 100, 1, przelicz(100, 100), korekta)
                a = NakladanieObrazow.PikseleBitmapy(bmp)
            End Using
            Using bmp = EksportMapy.RenderujKafelZKorekta(warstwy, 100, 100, 1, przelicz(200, 100), korekta)
                b = NakladanieObrazow.PikseleBitmapy(bmp)
            End Using
            Using bmp = EksportMapy.RenderujKafelZKorekta(warstwy, 200, 100, 1, przelicz(100, 100), korekta)
                ab = NakladanieObrazow.PikseleBitmapy(bmp)
            End Using
            Dim roznice As Integer = 0
            For y = 0 To 99
                For x = 0 To 99
                    For Each para In {Tuple.Create(a(y * 100 + x), ab(y * 200 + x)), Tuple.Create(b(y * 100 + x), ab(y * 200 + 100 + x))}
                        If Math.Abs((para.Item1 And &HFF) - (para.Item2 And &HFF)) > 1 Then roznice += 1
                    Next
                Next
            Next
            Assert.Equal(0, roznice)
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub EksportArkuszGeoPdf_BezRamkiIZRamka_TworzyPoprawnyGeoPdf()
        Dim folder = NowyFolder()
        Try
            UtworzSegmenty(folder, "png", Sub(g, w, k) g.Clear(Color.FromArgb(255, 40 * w, 50 * k, 180)))

            ' 1. Bez ramki
            Dim plikPdf = folder & "arkusz.pdf"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, Zrodlo(folder, "png"), plikPdf)
            z.FormatArkusza = FormatArkusza.GeoPdf
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)

            Assert.True(File.Exists(plikPdf))
            Dim tekst1 = PlanAtlasuTesty.SprawdzPoprawnoscGeoPdf(plikPdf, oczekiwaneStrony:=1, epsg:=2180)
            Assert.Contains("/Filter /DCTDecode", tekst1)
            Assert.Contains("/Name (Mapa)", tekst1)

            ' Sprawdź, że GPTS odpowiada zasięgowi siatki
            Dim mGpts1 = System.Text.RegularExpressions.Regex.Match(tekst1, "/GPTS \[([^\]]+)\]")
            Assert.True(mGpts1.Success)
            Dim gpts1 = mGpts1.Groups(1).Value.Split(" "c, StringSplitOptions.RemoveEmptyEntries).
                Select(Function(s) Double.Parse(s, Globalization.CultureInfo.InvariantCulture)).ToArray()
            Dim ldOczek = z.Uklad.DoWgs84(z.Zrodlo.ZasiegMapy.LewyDolny)
            Assert.True(Math.Abs(ldOczek.Szerokosc - gpts1(0)) < 0.000001)
            Assert.True(Math.Abs(ldOczek.Dlugosc - gpts1(1)) < 0.000001)

            ' 2. Z ramką arkusza (BBox wewnątrz marginesów, GPTS nadal dla zasięgu samej mapy)
            Dim plikRamka = folder & "arkusz_ramka.pdf"
            Dim zRamka = Zadanie(RodzajEksportu.GeoTiff, Zrodlo(folder, "png"), plikRamka)
            zRamka.FormatArkusza = FormatArkusza.GeoPdf
            zRamka.SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {.TylkoRamka = True, .BialyMarginesMm = 10}
            EksportMapy.Eksportuj(zRamka, Nothing, CancellationToken.None)

            Assert.True(File.Exists(plikRamka))
            Dim tekst2 = PlanAtlasuTesty.SprawdzPoprawnoscGeoPdf(plikRamka, oczekiwaneStrony:=1, epsg:=2180)
            Assert.Contains("/Filter /DCTDecode", tekst2)

            Dim mBbox = System.Text.RegularExpressions.Regex.Match(tekst2, "/BBox \[([^\]]+)\]")
            Assert.True(mBbox.Success)
            Dim bbox = mBbox.Groups(1).Value.Split(" "c, StringSplitOptions.RemoveEmptyEntries).
                Select(Function(s) Double.Parse(s, Globalization.CultureInfo.InvariantCulture)).ToArray()
            Assert.True(bbox(0) > 0 AndAlso bbox(1) > 0, "Ramka powinna odsunąć /BBox od krawędzi strony.")
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub ZapisGeoPdf_BardzoDuzyWymiar_SkalujeMediaBoxDoLimitu14400Pt()
        Dim folder = NowyFolder()
        Try
            Dim plikPdf = folder & "duzy.pdf"
            ' 40 000 px przy 150 DPI daje 19 200 pt (> 14 400 pt)
            Using zapis As New ZapisGeoPdf(plikPdf, 40000, 100, 70, UkladWspolrzednych.PL1992, Siatka2x2().ZasiegSiatki, dpi:=150)
                Assert.Equal(14400.0, zapis.SzerokoscStronyPt, 3)
                Assert.True(zapis.WysokoscStronyPt < 100.0)
                Dim wiersz(40000 * 3 - 1) As Byte
                For y = 0 To 99
                    zapis.ZapiszWiersze(wiersz, 1)
                Next
                zapis.Zakoncz()
            End Using

            Dim tekst = PlanAtlasuTesty.SprawdzPoprawnoscGeoPdf(plikPdf, oczekiwaneStrony:=1, epsg:=2180)
            Assert.Contains("/MediaBox [0 0 14400 ", tekst)
        Finally
            Usun(folder)
        End Try
    End Sub

End Class

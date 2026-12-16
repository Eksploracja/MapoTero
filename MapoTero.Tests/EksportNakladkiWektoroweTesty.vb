'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Data.SQLite
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.IO.Compression
Imports System.Text
Imports System.Threading
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

''' <summary>
''' Testy pikseli: własne nakładki wektorowe (czerwona linia i niebieski punkt POI) muszą być wypalone na każdym
''' wyniku eksportu (arkusz GeoTIFF/PNG/GeoPDF, KMZ, MBTiles na dwóch poziomach, JNX, Atlas PDF).
''' </summary>
Public Class EksportNakladkiWektoroweTesty

    Private Shared Function NowyFolder() As String
        Dim f = Path.Combine(Path.GetTempPath(), "MapoTero_NakladkiWekt_" & Guid.NewGuid().ToString("N")) & Path.DirectorySeparatorChar
        Directory.CreateDirectory(f)
        Return f
    End Function

    Private Shared Sub Usun(folder As String)
        SQLiteConnection.ClearAllPools()
        Try
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ' plik tymczasowy testu - brak możliwości usunięcia nie jest błędem testu
        End Try
    End Sub

    ''' <summary>4 białe segmenty 256 x 256 (siatka 2 x 2, piksel 1 m, PL-1992).</summary>
    Private Shared Function BialeSegmenty(folder As String) As ZrodloSegmentow
        For w = 1 To 2
            For k = 1 To 2
                Using bmp As New Bitmap(256, 256, PixelFormat.Format32bppArgb)
                    Using g = Graphics.FromImage(bmp)
                        g.Clear(Color.White)
                    End Using
                    bmp.Save(folder & "_" & w.ToString("D2") & "_" & k.ToString("D2") & ".png", ImageFormat.Png)
                End Using
            Next
        Next
        Return New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", New Siatka(New Zasieg(487000, 637000, 487512, 637512), 1.0, 256))
    End Function

    ''' <summary>Zestaw: pozioma czerwona linia przez środek sesji i niebieski punkt POI (kropka) obok niej.</summary>
    Private Shared Function ZestawTestowy(uklad As UkladWspolrzednych, xLinii As Double, yOd As Double, yDo As Double, xPoi As Double, yPoi As Double) As ZestawNakladekWektorowych
        Dim warstwa As New WarstwaWektorowa With {.Nazwa = "test"}
        warstwa.Linie.Add(New LiniaWektorowa({uklad.DoWgs84(xLinii, yOd), uklad.DoWgs84(xLinii, yDo)}, "", Nothing, Nothing))
        warstwa.Punkty.Add(New PunktWektorowy(uklad.DoWgs84(xPoi, yPoi), "", "", IkonaPoi.Kropka, Nothing, Nothing))
        With warstwa.Styl
            .KolorLiniiArgb = &HFFFF0000
            .GruboscLiniiPx = 6.0F
            .ObwodkaLinii = False
            .KolorIkonyArgb = &HFF0000FF
            .RozmiarIkonyPx = 24.0F
            .PokazujEtykiety = False
        End With
        warstwa.PrzeliczAabb()
        Dim zestaw As New ZestawNakladekWektorowych()
        zestaw.Warstwy.Add(warstwa)
        Return zestaw
    End Function

    Private Shared Function ZestawSesji() As ZestawNakladekWektorowych
        Return ZestawTestowy(UkladWspolrzednych.PL1992, 487256, 637100, 637400, 487356, 637356)
    End Function

    Private Shared Function Zadanie(rodzaj As RodzajEksportu, zrodlo As ZrodloSegmentow, plik As String) As ZadanieEksportu
        Dim m As New MetadaneMapy With {.Tytul = "Test nakładek", .DataPobrania = New Date(2026, 12, 16)}
        m.Warstwy.Add("Test nakładek")
        m.DodajZrodlo("Źródło testowe")
        Return New ZadanieEksportu With {.Rodzaj = rodzaj, .Zrodlo = zrodlo, .Uklad = UkladWspolrzednych.PL1992, .Plik = plik,
                                         .PoziomMin = 15, .PoziomMax = 16, .JakoscJpeg = 92, .Metadane = m, .Nazwa = m.Nazwa,
                                         .NakladkiWektorowe = ZestawSesji()}
    End Function

    Private Shared Function JestCzerwony(c As Color) As Boolean
        Return c.R > 170 AndAlso c.G < 100 AndAlso c.B < 100
    End Function

    Private Shared Function JestNiebieski(c As Color) As Boolean
        Return c.B > 170 AndAlso c.R < 100 AndAlso c.G < 100
    End Function

    Private Shared Function Zawiera(bmp As Bitmap, warunek As Func(Of Color, Boolean)) As Boolean
        For y = 0 To bmp.Height - 1
            For x = 0 To bmp.Width - 1
                If warunek(bmp.GetPixel(x, y)) Then Return True
            Next
        Next
        Return False
    End Function

    Private Shared Function ZawieraBajty(dane As Byte(), warunek As Func(Of Color, Boolean)) As Boolean
        Using ms As New MemoryStream(dane), o = Image.FromStream(ms), bmp As New Bitmap(o)
            Return Zawiera(bmp, warunek)
        End Using
    End Function

    ''' <summary>Pierwszy strumień obrazu JPEG (/DCTDecode) z PDF jako bajty.</summary>
    Private Shared Function JpegiZPdf(plik As String) As List(Of Byte())
        Dim bajty = File.ReadAllBytes(plik)
        Dim tekst = Encoding.Latin1.GetString(bajty)
        Dim wynik As New List(Of Byte())
        Dim poz = 0
        Do
            Dim dct = tekst.IndexOf("/DCTDecode", poz, StringComparison.Ordinal)
            If dct < 0 Then Exit Do
            Dim start = tekst.IndexOf("stream", dct, StringComparison.Ordinal) + "stream".Length
            If tekst(start) = ChrW(13) Then start += 1
            If tekst(start) = ChrW(10) Then start += 1
            Dim koniec = tekst.IndexOf("endstream", start, StringComparison.Ordinal)
            wynik.Add(bajty.Skip(start).Take(koniec - start).ToArray())
            poz = koniec
        Loop
        Return wynik
    End Function

    <Fact>
    Public Sub ArkuszPng_WypalaLinieIPunkt()
        Dim folder = NowyFolder()
        Try
            Dim plik = folder & "arkusz.png"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, BialeSegmenty(folder), plik)
            z.FormatArkusza = FormatArkusza.Png
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Using bmp As New Bitmap(plik)
                Assert.True(Zawiera(bmp, AddressOf JestCzerwony), "brak czerwonych pikseli linii")
                Assert.True(Zawiera(bmp, AddressOf JestNiebieski), "brak niebieskich pikseli punktu POI")
                ' linia leży w środku arkusza (północ 487256 -> wiersz 256), poza nią mapa jest biała
                Assert.True(JestCzerwony(bmp.GetPixel(256, 256)))
                Assert.Equal(Color.White.ToArgb(), bmp.GetPixel(256, 40).ToArgb())
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub ArkuszPng_ZKorekcjaMip_NakladkaWektorowaNieZostajePominieta()
        Dim folder = NowyFolder()
        Try
            Dim plik = folder & "arkusz_mip.png"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, BialeSegmenty(folder), plik)
            z.FormatArkusza = FormatArkusza.Png
            ' korekta pasami ma osobną ścieżkę nakładania grafiki - flaga maNakladkiWydruku musi uwzględniać wektory
            z.KorekcjaMip = New OpcjeKorekcjiMip With {.Wlaczona = True, .Gamma = 1, .Kontrast = 1, .Nasycenie = 1, .Wyostrzanie = 0}
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Using bmp As New Bitmap(plik)
                Assert.True(Zawiera(bmp, AddressOf JestCzerwony), "brak linii po korekcji MIP")
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub ArkuszGeoTiff_WypalaLinie()
        Dim folder = NowyFolder()
        Try
            Dim plik = folder & "arkusz.tif"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, BialeSegmenty(folder), plik)
            z.FormatArkusza = FormatArkusza.GeoTiff
            z.PiramidyGeoTiff = False
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Assert.True(File.Exists(plik))
            Using bmp As New Bitmap(plik)
                Assert.True(Zawiera(bmp, AddressOf JestCzerwony), "brak linii w GeoTIFF")
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub ArkuszGeoPdf_WypalaLinieIPunkt()
        Dim folder = NowyFolder()
        Try
            Dim plik = folder & "arkusz.pdf"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, BialeSegmenty(folder), plik)
            z.FormatArkusza = FormatArkusza.GeoPdf
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Dim jpegi = JpegiZPdf(plik)
            Assert.Single(jpegi)
            Assert.True(ZawieraBajty(jpegi(0), AddressOf JestCzerwony), "brak linii w GeoPDF")
            Assert.True(ZawieraBajty(jpegi(0), AddressOf JestNiebieski), "brak punktu POI w GeoPDF")
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub ArkuszBezNakladek_PozostajeBialy()
        Dim folder = NowyFolder()
        Try
            Dim plik = folder & "bez.png"
            Dim z = Zadanie(RodzajEksportu.GeoTiff, BialeSegmenty(folder), plik)
            z.FormatArkusza = FormatArkusza.Png
            z.NakladkiWektorowe = Nothing
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Using bmp As New Bitmap(plik)
                Assert.False(Zawiera(bmp, AddressOf JestCzerwony))
            End Using
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub KmzGarmin_WypalaLinieNaKaflach()
        Dim folder = NowyFolder()
        Try
            Dim plik = folder & "mapa.kmz"
            Dim z = Zadanie(RodzajEksportu.KmzGarmin, BialeSegmenty(folder), plik)
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Dim znaleziono = False
            Using zip = ZipFile.OpenRead(plik)
                For Each wpis In zip.Entries.Where(Function(e) e.FullName.StartsWith("files/", StringComparison.Ordinal))
                    Using s = wpis.Open(), ms As New MemoryStream()
                        s.CopyTo(ms)
                        If ZawieraBajty(ms.ToArray(), AddressOf JestCzerwony) Then znaleziono = True
                    End Using
                Next
            End Using
            Assert.True(znaleziono, "brak linii na kaflach KMZ")
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub MBTiles_WypalaLinieNaObuPoziomachZoomu()
        Dim folder = NowyFolder()
        Try
            Dim plik = folder & "mapa.mbtiles"
            Dim z = Zadanie(RodzajEksportu.MBTiles, BialeSegmenty(folder), plik)
            Dim minBezposredniPrzed = z.PoziomMin
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Dim poziomy As New Dictionary(Of Integer, Boolean)
            Using pol As New SQLiteConnection("Data Source=" & plik & ";Version=3;Pooling=False;")
                pol.Open()
                Using cmd As New SQLiteCommand("SELECT zoom_level, tile_data FROM tiles", pol), r = cmd.ExecuteReader()
                    While r.Read()
                        Dim poziom = r.GetInt32(0)
                        If Not poziomy.ContainsKey(poziom) Then poziomy(poziom) = False
                        If ZawieraBajty(DirectCast(r.GetValue(1), Byte()), AddressOf JestCzerwony) Then poziomy(poziom) = True
                    End While
                End Using
            End Using
            Assert.Equal(minBezposredniPrzed, z.PoziomMin)
            Assert.Equal(2, poziomy.Count)
            Assert.True(poziomy(15), "brak linii na poziomie 15")
            Assert.True(poziomy(16), "brak linii na poziomie 16")
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub Jnx_WypalaLinieNaKaflach()
        Dim folder = NowyFolder()
        Try
            Dim plik = folder & "mapa.jnx"
            Dim z = Zadanie(RodzajEksportu.Jnx, BialeSegmenty(folder), plik)
            EksportMapy.Eksportuj(z, Nothing, CancellationToken.None)
            Dim bajty = File.ReadAllBytes(plik)
            ' kafle JNX to JPEG bez znacznika SOI (FF D8): każdy zaczyna się od segmentu JFIF (FF E0 00 10 'JFIF') - SOI dopisujemy przy dekodowaniu
            Dim poczatki As New List(Of Integer)
            For i = 0 To bajty.Length - 9
                If bajty(i) = &HFF AndAlso bajty(i + 1) = &HE0 AndAlso bajty(i + 2) = 0 AndAlso bajty(i + 3) = &H10 AndAlso
                   bajty(i + 4) = &H4A AndAlso bajty(i + 5) = &H46 AndAlso bajty(i + 6) = &H49 AndAlso bajty(i + 7) = &H46 Then poczatki.Add(i)
            Next
            Assert.NotEmpty(poczatki)
            Dim znaleziono = False
            For n = 0 To poczatki.Count - 1
                Dim koniec = If(n + 1 < poczatki.Count, poczatki(n + 1), bajty.Length)
                Try
                    If ZawieraBajty({CByte(&HFF), CByte(&HD8)}.Concat(bajty.Skip(poczatki(n)).Take(koniec - poczatki(n))).ToArray(), AddressOf JestCzerwony) Then
                        znaleziono = True
                        Exit For
                    End If
                Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is OutOfMemoryException
                    ' fragment pliku, który nie jest kafelkiem JPEG (np. miniatura w nagłówku)
                End Try
            Next
            Assert.True(znaleziono, "brak linii na kaflach JNX")
        Finally
            Usun(folder)
        End Try
    End Sub

    ''' <summary>Duży segment (100 px = 2000 m) - jedna strona Atlasu PDF obejmuje całą sesję.</summary>
    Private Shared Function ZadanieAtlasu(folder As String) As ZadanieEksportu
        Using mapa As New Bitmap(100, 100)
            Using g = Graphics.FromImage(mapa)
                g.Clear(Color.White)
            End Using
            mapa.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
        End Using
        Dim siatka As New Siatka(New Zasieg(486000, 636000, 488000, 638000), 20, 100)
        Dim uklad = UkladWspolrzednych.PL1992
        Dim zadanie As New ZadanieEksportu With {
            .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka), .Uklad = uklad,
            .NakladkiWektorowe = ZestawTestowy(uklad, 487150, 637000, 637300, 487250, 637250)}
        Return zadanie
    End Function

    <Fact>
    Public Sub AtlasPdf_PodgladIZapis_WypalajaNakladkiNaArkuszuISkorowidzu()
        Dim folder = NowyFolder()
        Try
            Dim zadanie = ZadanieAtlasu(folder)
            Dim uklad = UkladWspolrzednych.PL1992
            Dim plan As New PlanAtlasu(210, 297, 2000, New Zasieg(487000, 637000, 487300, 637300))

            Dim arkuszZNakladka = False
            For nr = 1 To plan.Arkusze.Count
                Using strona = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, nr, 100)
                    If Zawiera(strona, AddressOf JestCzerwony) Then arkuszZNakladka = True
                End Using
            Next
            Assert.True(arkuszZNakladka, "brak linii w podglądzie arkusza")
            Using skorowidz = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 0, 100)
                Assert.True(Zawiera(skorowidz, AddressOf JestCzerwony), "brak linii na skorowidzu")
            End Using

            ' bez nakładek strona nie ma czerwieni (pozostałe elementy strony mają inne kolory)
            Dim nakladki = zadanie.NakladkiWektorowe
            zadanie.NakladkiWektorowe = Nothing
            Using bez = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 1, 100)
                Assert.False(Zawiera(bez, AddressOf JestCzerwony))
            End Using
            zadanie.NakladkiWektorowe = nakladki

            Dim pdf = Path.Combine(folder, "atlas.pdf")
            AtlasPdf.Zapisz(pdf, zadanie, plan, uklad, Nothing, Nothing, CancellationToken.None, zeSkorowidzem:=True, dpi:=100)
            Dim jpegi = JpegiZPdf(pdf)
            Assert.Equal(plan.Arkusze.Count + 1, jpegi.Count)
            Assert.Contains(jpegi, Function(j) ZawieraBajty(j, AddressOf JestCzerwony))
            Assert.True(ZawieraBajty(jpegi(0), AddressOf JestCzerwony), "brak linii na skorowidzu w PDF")
        Finally
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Sub AtlasPdf_ZapiszObrazy_WypalaNakladki()
        Dim folder = NowyFolder()
        Try
            Dim zadanie = ZadanieAtlasu(folder)
            Dim plan As New PlanAtlasu(210, 297, 2000, New Zasieg(487000, 637000, 487300, 637300))
            Dim pliki = AtlasPdf.ZapiszObrazy(Path.Combine(folder, "obrazy"), "atlas", FormatZapisuAtlasu.Png, zadanie, plan,
                                              UkladWspolrzednych.PL1992, Nothing, Nothing, CancellationToken.None, dpi:=100)
            Assert.NotEmpty(pliki)
            Assert.Contains(pliki, Function(p)
                                       Using bmp As New Bitmap(p)
                                           Return Zawiera(bmp, AddressOf JestCzerwony)
                                       End Using
                                   End Function)
        Finally
            Usun(folder)
        End Try
    End Sub

End Class

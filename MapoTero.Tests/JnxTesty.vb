'Copyright (C) <2026>  pajakt
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Threading
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class JnxTesty

    <Fact>
    Public Sub GuidMapy_StalyDlaTejSamejMapy_RoznyDlaInnej()
        ' MT-018: dawniej każdy plik JNX miał GUID złożony z samych zer
        Dim a = ZapisJnx.GuidMapy("Kaszuby", 54.5, 54.0, 18.5, 17.5)
        Assert.Equal(a, ZapisJnx.GuidMapy("Kaszuby", 54.5, 54.0, 18.5, 17.5))
        Assert.NotEqual(a, ZapisJnx.GuidMapy("Mazury", 54.5, 54.0, 18.5, 17.5))
        Assert.NotEqual("00000000-0000-0000-0000-000000000000", a)
        Assert.Equal(36, a.Length)
    End Sub

    <Fact>
    Public Sub PrzeliczenieSemicircles()
        ' 0 stopni = 0
        Assert.Equal(0, ZapisJnx.StopnieDoSemicircles(0))
        Assert.Equal(0.0, ZapisJnx.SemicirclesDoStopni(0), 6)

        ' 180 stopni = 2^31 (Integer.MaxValue)
        Dim semi180 = ZapisJnx.StopnieDoSemicircles(180.0)
        Assert.Equal(Integer.MaxValue, semi180)

        ' -180 stopni = -2^31 (Integer.MinValue)
        Dim semiMinus180 = ZapisJnx.StopnieDoSemicircles(-180.0)
        Assert.Equal(Integer.MinValue, semiMinus180)

        ' Warszawa: 52.2297 N, 21.0122 E
        Dim semiSz = ZapisJnx.StopnieDoSemicircles(52.2297)
        Dim semiDl = ZapisJnx.StopnieDoSemicircles(21.0122)
        Assert.Equal(52.2297, ZapisJnx.SemicirclesDoStopni(semiSz), 6)
        Assert.Equal(21.0122, ZapisJnx.SemicirclesDoStopni(semiDl), 6)
    End Sub

    <Fact>
    Public Sub SkalaDlaPoziomowJnx()
        Dim s10 = ZapisJnx.SkalaDlaPoziomu(10, 52.0)
        Dim s12 = ZapisJnx.SkalaDlaPoziomu(12, 52.0)
        Dim s14 = ZapisJnx.SkalaDlaPoziomu(14, 52.0)
        Dim s16 = ZapisJnx.SkalaDlaPoziomu(16, 52.0)

        ' Im większe zbliżenie (większy zoom), tym mniejsza wartość parametru skali w Garminie
        Assert.True(s10 > s12)
        Assert.True(s12 > s14)
        Assert.True(s14 > s16)
        Assert.True(s16 > 0)
    End Sub

    <Fact>
    Public Sub GenerowanieProductId()
        Dim id1 = ZapisJnx.GenerujProductId("Tatry_Orto")
        Dim id2 = ZapisJnx.GenerujProductId("Tatry_Orto")
        Dim id3 = ZapisJnx.GenerujProductId("Beskidy_Topo")

        Assert.True(id1 > 0)
        Assert.Equal(id1, id2)
        Assert.NotEqual(id1, id3)
    End Sub

    <Fact>
    Public Sub ZapisIWeryfikacjaFormatJnx()
        Dim plik = Path.Combine(Path.GetTempPath(), "test_mapa_" & Guid.NewGuid().ToString("N") & ".jnx")
        Try
            ' Utworzenie testowego obrazka JPEG
            Dim jpegBytes As Byte()
            Using bmp As New Bitmap(256, 256, PixelFormat.Format24bppRgb), ms As New MemoryStream()
                Using g = Graphics.FromImage(bmp)
                    g.Clear(Color.ForestGreen)
                End Using
                bmp.Save(ms, ImageFormat.Jpeg)
                jpegBytes = ms.ToArray()
            End Using

            ' Dwa poziomy powiększenia
            Dim p1 As New PoziomJnx(ZapisJnx.SkalaDlaPoziomu(12, 52.0))
            p1.Kafle.Add(New KafelJnx(New ProstokatGeo(52.2, 52.1, 21.1, 21.0), jpegBytes))

            Dim p2 As New PoziomJnx(ZapisJnx.SkalaDlaPoziomu(13, 52.0))
            p2.Kafle.Add(New KafelJnx(New ProstokatGeo(52.2, 52.15, 21.05, 21.0), jpegBytes))
            p2.Kafle.Add(New KafelJnx(New ProstokatGeo(52.2, 52.15, 21.1, 21.05), jpegBytes))
            p2.Kafle.Add(New KafelJnx(New ProstokatGeo(52.15, 52.1, 21.05, 21.0), jpegBytes))
            p2.Kafle.Add(New KafelJnx(New ProstokatGeo(52.15, 52.1, 21.1, 21.05), jpegBytes))

            Dim poziomy As New List(Of PoziomJnx) From {p1, p2}
            ZapisJnx.Zapisz(plik, "MojaMapaJnx", 75, poziomy)

            Assert.True(File.Exists(plik))
            Dim fi As New FileInfo(plik)
            Assert.True(fi.Length > jpegBytes.Length * 5)

            Dim wersja As Integer, liczbaPoziomow As Integer, zOrder As Integer, productId As Integer, tytul As String = ""
            Dim ok = ZapisJnx.WeryfikujJnx(plik, wersja, liczbaPoziomow, zOrder, productId, tytul)
            Assert.True(ok)
            Assert.Equal(4, wersja)
            Assert.Equal(2, liczbaPoziomow)
            Assert.Equal(75, zOrder)
            Assert.Equal("MojaMapaJnx", tytul)
            Assert.True(productId > 0)
        Finally
            If File.Exists(plik) Then File.Delete(plik)
        End Try
    End Sub

    <Fact>
    Public Sub KafelJnxZapisanyBezZnacznikaSoi()
        'JNX przechowuje JPEG bez FF D8 - czytniki (Garmin, ImageMagick) dopisują znacznik same
        Dim plik = Path.Combine(Path.GetTempPath(), "test_soi_" & Guid.NewGuid().ToString("N") & ".jnx")
        Try
            Dim jpegBytes As Byte()
            Using bmp As New Bitmap(256, 256, PixelFormat.Format24bppRgb), ms As New MemoryStream()
                Using g = Graphics.FromImage(bmp)
                    g.Clear(Color.Coral)
                End Using
                bmp.Save(ms, ImageFormat.Jpeg)
                jpegBytes = ms.ToArray()
            End Using
            Dim p1 As New PoziomJnx(1000)
            p1.Kafle.Add(New KafelJnx(New ProstokatGeo(52.2, 52.1, 21.1, 21.0), jpegBytes))
            ZapisJnx.Zapisz(plik, "Soi", 30, New List(Of PoziomJnx) From {p1})

            Dim dane = File.ReadAllBytes(plik)
            Dim offsetOpisow = BitConverter.ToUInt32(dane, ZapisJnx.RozmiarNaglowka + 4)
            Dim rozmiar = BitConverter.ToInt32(dane, CInt(offsetOpisow) + 20)
            Dim offset = BitConverter.ToUInt32(dane, CInt(offsetOpisow) + 24)
            Assert.Equal(jpegBytes.Length - 2, rozmiar)
            Assert.False(dane(CInt(offset)) = &HFF AndAlso dane(CInt(offset) + 1) = &HD8)

            Dim odczytany = ZapisJnx.OdczytajKafel(plik, 0, 0)
            Assert.Equal(jpegBytes, odczytany)
            Using ms As New MemoryStream(odczytany), obraz = Image.FromStream(ms)
                Assert.Equal(256, obraz.Width)
            End Using
        Finally
            If File.Exists(plik) Then File.Delete(plik)
        End Try
    End Sub

    <Theory>
    <InlineData(False)>
    <InlineData(True)>
    Public Sub EksportDoJnxZSegmentow(przytnij As Boolean)
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_JnxTest_" & Guid.NewGuid().ToString("N")) & Path.DirectorySeparatorChar
        Directory.CreateDirectory(folder)
        Dim plikJnx = folder & "wynik.jnx"
        Try
            ' Utworzenie 4 segmentów testowych
            For w = 1 To 2
                For k = 1 To 2
                    Using bmp As New Bitmap(256, 256, PixelFormat.Format24bppRgb)
                        Using g = Graphics.FromImage(bmp)
                            g.Clear(Color.Navy)
                        End Using
                        bmp.Save(folder & "_" & w.ToString("D2") & "_" & k.ToString("D2") & ".jpg", ImageFormat.Jpeg)
                    End Using
                Next
            Next

            Dim siatka As New Siatka(New Zasieg(487000, 637000, 487512, 637512), 1.0, 256)
            Dim zrodlo As New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "jpg", siatka, przytnijDoObszaru:=przytnij)
            Dim m As New MetadaneMapy With {.Tytul = "Test JNX", .DataPobrania = New Date(2026, 11, 15)}
            Dim zad As New ZadanieEksportu With {
                .Rodzaj = RodzajEksportu.Jnx,
                .Zrodlo = zrodlo,
                .Uklad = UkladWspolrzednych.PL1992,
                .Plik = plikJnx,
                .PoziomMin = 15,
                .PoziomMax = 16,
                .JakoscJpeg = 85,
                .KolejnoscRysowania = 50,
                .Metadane = m,
                .Nazwa = "Test JNX"
            }

            Assert.True(zad.Piramida)
            Assert.False(zad.Png)

            EksportMapy.Eksportuj(zad, Nothing, CancellationToken.None)

            Assert.True(File.Exists(plikJnx))
            ' Plik tymczasowy bazy sqlite musi być usunięty
            Assert.False(File.Exists(plikJnx & ".tmp_tiles"))

            Dim wersja As Integer, liczbaPoziomow As Integer, zOrder As Integer, prodId As Integer, tytul As String = ""
            Dim ok = ZapisJnx.WeryfikujJnx(plikJnx, wersja, liczbaPoziomow, zOrder, prodId, tytul)
            Assert.True(ok)
            Assert.Equal(4, wersja)
            Assert.Equal(2, liczbaPoziomow)
            Assert.Equal(50, zOrder)
            Assert.Equal("Test JNX", tytul)
            If przytnij Then
                Dim poprzedniaMapa = File.ReadAllBytes(plikJnx)
                Assert.ThrowsAny(Of OperationCanceledException)(
                    Sub() EksportMapy.Eksportuj(zad, Nothing, New CancellationToken(True)))
                Assert.Equal(poprzedniaMapa, File.ReadAllBytes(plikJnx))
                Assert.Empty(Directory.GetDirectories(folder))
                Assert.Empty(Directory.GetFiles(folder, "*.tmp"))
            End If
        Finally
            If Directory.Exists(folder) Then
                Try
                    Directory.Delete(folder, True)
                Catch
                End Try
            End If
        End Try
    End Sub

    <Fact>
    Public Sub PlanKmzInteligentnyLicznikKafliKorytarza()
        ' Obszar ok. 11 x 11 km, piksel 1 m -> siatka 11 x 11 kafli (121 kafli w prostokącie).
        ' Bez filtra siatka 121 kafli przekracza limit 100 kafli Garmina i wymusza pomniejszenie.
        Dim obszar As New ProstokatGeo(52.1, 52.0, 21.16, 21.0)
        Dim planBezFiltra As New PlanKmz(obszar, 1.0, 1024, 100)
        Assert.True(planBezFiltra.Pomniejszenie > 1.0)

        ' Z filtrem: korytarz biegnie ukośnie i obejmuje tylko 20 kafli
        Dim licznikWywołań As Integer = 0
        Dim filtrKorytarza As Func(Of ProstokatGeo, Boolean) =
            Function(zasieg)
                licznikWywołań += 1
                ' Symulacja: tylko kafle blisko przekątnej zawierają dane
                Dim srodekSz = (zasieg.Polnoc + zasieg.Poludnie) / 2.0
                Dim srodekDl = (zasieg.Wschod + zasieg.Zachod) / 2.0
                Dim delta = Math.Abs((srodekSz - 52.0) - (srodekDl - 21.0))
                Return delta < 0.04
            End Function

        Dim planZFiltrem As New PlanKmz(obszar, 1.0, 1024, 100, filtrKorytarza)
        ' Ponieważ aktywne kafle mieszczą się w limicie 100, pomniejszenie nie jest potrzebne (1.0)
        Assert.Equal(1.0, planZFiltrem.Pomniejszenie)
        Assert.True(planZFiltrem.LiczbaKafli <= 100)
        Assert.True(planZFiltrem.LiczbaKafli > 0)
    End Sub

    <Fact>
    Public Sub PlanKmz_DuzyObszarZKorytarzem_SzybkoIWLimicie()
        ' MT-007: obszar ok. 110 x 110 km przy pikselu 1 m (ok. 11 000 kafli) z wąskim korytarzem - dawniej pomniejszenie
        ' rosło co 5% i w każdym kroku liczona była cała siatka, co mogło zamrozić program
        Dim obszar As New ProstokatGeo(53.0, 52.0, 22.6, 21.0)
        Dim wywolania As Integer = 0
        Dim filtr As Func(Of ProstokatGeo, Boolean) =
            Function(zasieg)
                wywolania += 1
                Dim srodekSz = (zasieg.Polnoc + zasieg.Poludnie) / 2.0
                Return Math.Abs(srodekSz - 52.5) < 0.01 OrElse (zasieg.Polnoc >= 52.5 AndAlso zasieg.Poludnie <= 52.5)
            End Function
        Dim czas = Diagnostics.Stopwatch.StartNew()
        Dim plan As New PlanKmz(obszar, 1.0, 1024, 100, filtr)
        czas.Stop()
        Assert.True(plan.LiczbaKafli <= 100)
        Assert.True(plan.LiczbaKafli > 0)
        Assert.True(plan.Pomniejszenie < New PlanKmz(obszar, 1.0, 1024, 100).Pomniejszenie)
        Assert.True(czas.ElapsedMilliseconds < 5000, $"plan trwał {czas.ElapsedMilliseconds} ms ({wywolania} wywołań filtra)")
    End Sub

    <Fact>
    Public Sub KmzKolejnoscRysowaniaINakladkaPng()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_KmzTest_" & Guid.NewGuid().ToString("N")) & Path.DirectorySeparatorChar
        Directory.CreateDirectory(folder)
        Dim plikKmz = folder & "nakladka.kmz"
        Try
            ' Utworzenie 4 segmentów PNG z przezroczystością
            For w = 1 To 2
                For k = 1 To 2
                    Using bmp As New Bitmap(256, 256, PixelFormat.Format32bppArgb)
                        Using g = Graphics.FromImage(bmp)
                            g.Clear(Color.Transparent)
                            g.DrawLine(Pens.Red, 0, 0, 256, 256)
                        End Using
                        bmp.Save(folder & "_" & w.ToString("D2") & "_" & k.ToString("D2") & ".png", ImageFormat.Png)
                    End Using
                Next
            Next

            Dim siatka As New Siatka(New Zasieg(487000, 637000, 487512, 637512), 1.0, 256)
            Dim zrodlo As New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka)
            Dim m As New MetadaneMapy With {.Tytul = "Trasa rowerowa", .DataPobrania = New Date(2026, 11, 15)}
            Dim zad As New ZadanieEksportu With {
                .Rodzaj = RodzajEksportu.KmzGarmin,
                .Zrodlo = zrodlo,
                .Uklad = UkladWspolrzednych.PL1992,
                .Plik = plikKmz,
                .MaksKafli = 100,
                .KolejnoscRysowania = 75,
                .Nakladka = True,
                .Metadane = m,
                .Nazwa = "Trasa"
            }

            ' Garmin Custom Maps z Nakladka = True eksportuje kafle PNG
            Assert.True(zad.Png)

            EksportMapy.Eksportuj(zad, Nothing, CancellationToken.None)

            Assert.True(File.Exists(plikKmz))
            Using zip = System.IO.Compression.ZipFile.OpenRead(plikKmz)
                Dim wpisy = zip.Entries.Select(Function(e) e.FullName).ToList()
                Assert.Contains("doc.kml", wpisy)
                ' Sprawdzenie obecności plików png zamiast jpg
                Assert.Contains(wpisy, Function(n) n.EndsWith(".png", StringComparison.OrdinalIgnoreCase))

                ' Sprawdzenie drawOrder w doc.kml
                Using s = zip.GetEntry("doc.kml").Open(), sr As New StreamReader(s)
                    Dim kmlTekst = sr.ReadToEnd()
                    Assert.Contains("<drawOrder>75</drawOrder>", kmlTekst)
                End Using
            End Using
        Finally
            If Directory.Exists(folder) Then
                Try
                    Directory.Delete(folder, True)
                Catch
                End Try
            End If
        End Try
    End Sub


    <Fact>
    Public Sub Jnx_ZapisStrumieniowyDajeTenSamPlikCoZapisZPamieci()
        Dim jpegA = New Byte() {&HFF, &HD8, 1, 2, 3, 4}
        Dim jpegB = New Byte() {&HFF, &HD8, 9, 8, 7}
        Dim zasA As New ProstokatGeo(52.1, 52.0, 21.1, 21.0)
        Dim zasB As New ProstokatGeo(52.2, 52.1, 21.1, 21.0)
        Dim wPamieci As New PoziomJnx(1000)
        wPamieci.Kafle.Add(New KafelJnx(zasA, jpegA))
        wPamieci.Kafle.Add(New KafelJnx(zasB, jpegB))
        Dim strumien As New PoziomJnx(1000)
        strumien.Kafle.Add(New KafelJnx With {.Zasieg = zasA, .DlugoscZapisu = jpegA.Length - 2})
        strumien.Kafle.Add(New KafelJnx With {.Zasieg = zasB, .DlugoscZapisu = jpegB.Length - 2})
        Dim p1 = Path.GetTempFileName(), p2 = Path.GetTempFileName()
        Try
            ZapisJnx.Zapisz(p1, "Test", 30, New List(Of PoziomJnx) From {wPamieci})
            ZapisJnx.Zapisz(p2, "Test", 30, New List(Of PoziomJnx) From {strumien}, {jpegA, jpegB})
            Assert.Equal(File.ReadAllBytes(p1), File.ReadAllBytes(p2))
            Assert.Equal(jpegB, ZapisJnx.OdczytajKafel(p2, 0, 1))
        Finally
            File.Delete(p1) : File.Delete(p2)
        End Try
    End Sub

    <Fact>
    Public Sub BuforJnx_ZachowujeKolejnoscIWymiaryOrazSprzataPoAnulowaniu()
        Dim folder = Directory.CreateTempSubdirectory("MapoTero-jnx-").FullName
        Dim plik = Path.Combine(folder, "mapa.jnx")
        Dim zasieg As New ProstokatGeo(52.1, 52.0, 21.1, 21.0)
        Dim jpegA As Byte() = {&HFF, &HD8, 1, 2}
        Dim jpegB As Byte() = {&HFF, &HD8, 3, 4, 5}
        Try
            Using bufor As New BuforKafliJnx(plik, 52.0)
                bufor.Dodaj(15, zasieg, jpegA, 42, 64)
                bufor.Dodaj(16, zasieg, jpegB)
                bufor.Zapisz(plik, "Mapa", 30, CancellationToken.None)
            End Using
            Assert.Equal(plik, Assert.Single(Directory.GetFiles(folder)))
            Assert.Equal(jpegA, ZapisJnx.OdczytajKafel(plik, 0, 0))
            Assert.Equal(jpegB, ZapisJnx.OdczytajKafel(plik, 1, 0))
            Dim wzor = Path.Combine(folder, "wzor.jnx")
            Dim poziomA As New PoziomJnx(ZapisJnx.SkalaDlaPoziomu(15, 52.0))
            Dim poziomB As New PoziomJnx(ZapisJnx.SkalaDlaPoziomu(16, 52.0))
            poziomA.Kafle.Add(New KafelJnx(zasieg, jpegA, 42, 64))
            poziomB.Kafle.Add(New KafelJnx(zasieg, jpegB))
            ZapisJnx.Zapisz(wzor, "Mapa", 30, {poziomA, poziomB})
            Assert.Equal(File.ReadAllBytes(wzor), File.ReadAllBytes(plik))

            Using bufor As New BuforKafliJnx(plik, 52.0)
                bufor.Dodaj(15, zasieg, jpegB)
                Assert.ThrowsAny(Of OperationCanceledException)(Sub() bufor.Zapisz(plik, "Mapa", 30, New CancellationToken(True)))
            End Using
            Assert.Equal(2, Directory.GetFiles(folder).Length)
            Assert.Equal(File.ReadAllBytes(wzor), File.ReadAllBytes(plik))
        Finally
            Directory.Delete(folder, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub Jnx_PlikPonad4GBOdrzucanyPrzedZapisem()
        Dim poziom As New PoziomJnx(1000)
        For i = 1 To 3
            poziom.Kafle.Add(New KafelJnx With {.Zasieg = New ProstokatGeo(52.1, 52.0, 21.1, 21.0), .DlugoscZapisu = 1500000000})
        Next
        Dim sciezka = Path.Combine(Path.GetTempPath(), "mt_" & Guid.NewGuid().ToString("N") & ".jnx")
        Dim ex = Assert.Throws(Of InvalidOperationException)(
            Sub() ZapisJnx.Zapisz(sciezka, "Test", 30, New List(Of PoziomJnx) From {poziom}, Enumerable.Empty(Of Byte())()))
        Assert.Contains("4 GB", ex.Message)
        Assert.False(File.Exists(sciezka))
    End Sub
End Class

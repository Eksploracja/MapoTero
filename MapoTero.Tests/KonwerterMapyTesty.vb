Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.Data.SQLite
Imports System.Drawing
Imports System.IO
Imports System.Threading
Imports MapoTero.Core
Imports Xunit

Public Class KonwerterMapyTesty

    <Fact>
    Public Sub RozpoznajWejscie_PojedynczyOzi_WieleOzi_GeoTiff_Puste()
        Dim folderTmp = Path.Combine(Path.GetTempPath(), "MapoTero_KonwerterTest_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folderTmp)
        Try
            Dim szukajMap As Func(Of String, List(Of String)) =
                Function(f) Directory.GetFiles(f, "*.map").OrderBy(Function(x) x).ToList()
            Dim szukajTif As Func(Of String, List(Of String)) =
                Function(f) Directory.GetFiles(f, "*.tif").OrderBy(Function(x) x).ToList()

            ' Puste wejście
            Dim brak = OpcjeKonwerteraMapy.RozpoznajWejscie({folderTmp}, szukajMap, szukajTif)
            Assert.Equal(TypZrodlaKonwertera.Brak, brak.Typ)
            Assert.Empty(brak.Pliki)

            ' Pojedynczy GeoTIFF + ostrzeżenie przy wielu GeoTIFF
            Dim tif1 = Path.Combine(folderTmp, "arkusz1.tif")
            Dim tif2 = Path.Combine(folderTmp, "arkusz2.tif")
            File.WriteAllBytes(tif1, {0})
            File.WriteAllBytes(tif2, {0})

            Dim jedenTif = OpcjeKonwerteraMapy.RozpoznajWejscie({tif1}, szukajMap, szukajTif)
            Assert.Equal(TypZrodlaKonwertera.GeoTiff, jedenTif.Typ)
            Assert.Equal({tif1}, jedenTif.Pliki)
            Assert.Equal("", jedenTif.KomunikatBledu)

            Dim wieleTif = OpcjeKonwerteraMapy.RozpoznajWejscie({tif1, tif2}, szukajMap, szukajTif)
            Assert.Equal(TypZrodlaKonwertera.GeoTiff, wieleTif.Typ)
            Assert.Equal({tif1}, wieleTif.Pliki)
            Assert.Contains("Tryb hurtowy obsługuje pliki .map", wieleTif.KomunikatBledu)

            ' Pojedynczy .map ma pierwszeństwo przed towarzyszącym .tif w tym samym folderze
            Dim map1 = Path.Combine(folderTmp, "skan1.map")
            File.WriteAllText(map1, "OziExplorer Map Data File")
            Dim jedenMap = OpcjeKonwerteraMapy.RozpoznajWejscie({folderTmp}, szukajMap, szukajTif)
            Assert.Equal(TypZrodlaKonwertera.OziPojedynczy, jedenMap.Typ)
            Assert.Equal({map1}, jedenMap.Pliki)

            ' Wiele plików .map daje tryb wsadowy
            Dim map2 = Path.Combine(folderTmp, "skan2.map")
            File.WriteAllText(map2, "OziExplorer Map Data File")
            Dim wieleMap = OpcjeKonwerteraMapy.RozpoznajWejscie({folderTmp}, szukajMap, szukajTif)
            Assert.Equal(TypZrodlaKonwertera.OziWsadowy, wieleMap.Typ)
            Assert.Equal(2, wieleMap.Pliki.Count)
        Finally
            Try
                Directory.Delete(folderTmp, True)
            Catch
            End Try
        End Try
    End Sub

    <Fact>
    Public Sub DomyslnyZakresZoomGeoTiff_PoprawneGranice()
        Dim standard = OpcjeKonwerteraMapy.DomyslnyZakresZoomGeoTiff(2.4)
        Assert.InRange(standard.ZoomDo, 1, 20)
        Assert.Equal(Math.Max(1, standard.ZoomDo - 4), standard.ZoomOd)

        Dim ekstremalnyMaly = OpcjeKonwerteraMapy.DomyslnyZakresZoomGeoTiff(0.0001)
        Assert.Equal((12, 16), ekstremalnyMaly)

        Dim bardzoMalyZoom = OpcjeKonwerteraMapy.DomyslnyZakresZoomGeoTiff(20000.0)
        Assert.True(bardzoMalyZoom.ZoomOd >= 1 AndAlso bardzoMalyZoom.ZoomOd <= bardzoMalyZoom.ZoomDo)
    End Sub

    <Fact>
    Public Sub OpcjeWidocznosci_ZgodneZFormatemIZrodlem()
        Assert.True(OpcjeKonwerteraMapy.CzyPokazacZakresZoom(RodzajEksportu.MBTiles, TypZrodlaKonwertera.GeoTiff))
        Assert.False(OpcjeKonwerteraMapy.CzyPokazacZakresZoom(RodzajEksportu.Kmz, TypZrodlaKonwertera.GeoTiff))
        Assert.False(OpcjeKonwerteraMapy.CzyPokazacZakresZoom(RodzajEksportu.MBTiles, TypZrodlaKonwertera.OziPojedynczy))

        Assert.True(OpcjeKonwerteraMapy.CzyPokazacPodzialKmz(RodzajEksportu.Kmz))
        Assert.False(OpcjeKonwerteraMapy.CzyPokazacPodzialKmz(RodzajEksportu.Jnx))

        Assert.True(OpcjeKonwerteraMapy.CzyPokazacKolejnoscGarmin(RodzajEksportu.Jnx))
        Assert.True(OpcjeKonwerteraMapy.CzyPokazacKolejnoscGarmin(RodzajEksportu.Kmz))
        Assert.False(OpcjeKonwerteraMapy.CzyPokazacKolejnoscGarmin(RodzajEksportu.MBTiles))

        Assert.True(OpcjeKonwerteraMapy.CzyMoznaWyslacNaUrzadzenie(RodzajEksportu.MBTiles))
        Assert.False(OpcjeKonwerteraMapy.CzyMoznaWyslacNaUrzadzenie(RodzajEksportu.OruxMaps))
        Assert.Equal(".gpkg", OpcjeKonwerteraMapy.RozszerzenieWyjsciowe(RodzajEksportu.GeoPackage))
    End Sub

    <Fact>
    Public Sub KonwertujPlikGeoTiff_ZKorektaObrazuIPobierzProbke()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_GeoTiffMip_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim plikTif = Path.Combine(folder, "mapa.tif")
            Const Bok As Integer = 32
            Dim zasieg As New Zasieg(500000, 500000, 500160, 500160)
            Using zapis = ZapisRastra.Utworz(FormatArkusza.GeoTiff, plikTif, Bok, Bok, 90,
                                             UkladWspolrzednych.PL1992, zasieg, przezroczystosc:=False, piramidy:=False)
                Dim rgb(Bok * Bok * 3 - 1) As Byte
                For y = 0 To Bok - 1
                    For x = 0 To Bok - 1
                        Dim idx = (y * Bok + x) * 3
                        rgb(idx) = CByte(40 + x * 4)
                        rgb(idx + 1) = CByte(80 + y * 3)
                        rgb(idx + 2) = 110
                    Next
                Next
                zapis.ZapiszWiersze(rgb, Bok)
                zapis.Zakoncz()
            End Using

            Using probka = Global.MapoTero.KonwerterGeoTiff.PobierzProbkeGeoTiff(plikTif, 24)
                Assert.NotNull(probka)
                Assert.Equal(24, probka.Width)
                Assert.Equal(24, probka.Height)
            End Using

            Dim bezKorekty = Path.Combine(folder, "bez.mbtiles")
            Dim zKorekta = Path.Combine(folder, "mip.mbtiles")
            Dim opcjeMip As New OpcjeKorekcjiMip()
            opcjeMip.UstawWgProfilu(ProfilKorektyRastra.GarminMip)

            Global.MapoTero.KonwerterGeoTiff.KonwertujPlikGeoTiff(
                plikTif, bezKorekty, RodzajEksportu.MBTiles, 2180, 15, 15, 90, False, Nothing, CancellationToken.None, Nothing, 50)
            Global.MapoTero.KonwerterGeoTiff.KonwertujPlikGeoTiff(
                plikTif, zKorekta, RodzajEksportu.MBTiles, 2180, 15, 15, 90, False, Nothing, CancellationToken.None, opcjeMip, 50)

            Assert.True(File.Exists(bezKorekty))
            Assert.True(File.Exists(zKorekta))

            Dim kafelBez = PobierzPierwszyKafel(bezKorekty)
            Dim kafelMip = PobierzPierwszyKafel(zKorekta)
            Assert.NotNull(kafelBez)
            Assert.NotNull(kafelMip)
            Assert.False(kafelBez.SequenceEqual(kafelMip))
        Finally
            SQLiteConnection.ClearAllPools()
            Try
                Directory.Delete(folder, True)
            Catch
            End Try
        End Try
    End Sub

    <Fact>
    Public Sub KonwertujPlikGeoTiff_Wgs84WysokaRozdzielczosc_IPrzerwanieZachowujePoprzedni()
        ' MT-056: piksel 0,0000008° (ok. 5-9 cm) był odrzucany przez stały próg wyznacznika 1e-12, a przerwana
        ' konwersja kasowała poprzedni plik wynikowy (UsunWynik na starcie)
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_GeoTiffWgs_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim plikTif = Path.Combine(folder, "dron.tif")
            Const Bok As Integer = 32
            Using zapis = ZapisRastra.Utworz(FormatArkusza.GeoTiff, plikTif, Bok, Bok, 90, UkladWspolrzednych.Wgs84,
                                             New Zasieg(52.0, 21.0, 52.0 + Bok * 0.0000008, 21.0 + Bok * 0.0000008),
                                             przezroczystosc:=False, piramidy:=False)
                Dim rgb(Bok * Bok * 3 - 1) As Byte
                For i = 0 To rgb.Length - 1
                    rgb(i) = CByte(60 + (i Mod 120))
                Next
                zapis.ZapiszWiersze(rgb, Bok)
                zapis.Zakoncz()
            End Using

            Dim wynik = Path.Combine(folder, "dron.mbtiles")
            Global.MapoTero.KonwerterGeoTiff.KonwertujPlikGeoTiff(
                plikTif, wynik, RodzajEksportu.MBTiles, 4326, 21, 21, 90, False, Nothing, CancellationToken.None, Nothing, 50)
            Assert.True(File.Exists(wynik))
            Assert.NotNull(PobierzPierwszyKafel(wynik))
            SQLiteConnection.ClearAllPools()

            Dim poprzedni = Path.Combine(folder, "poprzedni.mbtiles")
            File.WriteAllText(poprzedni, "poprzednia-mapa")
            Using cts As New CancellationTokenSource()
                cts.Cancel()
                Assert.ThrowsAny(Of OperationCanceledException)(
                    Sub() Global.MapoTero.KonwerterGeoTiff.KonwertujPlikGeoTiff(
                        plikTif, poprzedni, RodzajEksportu.MBTiles, 4326, 21, 21, 90, False, Nothing, cts.Token, Nothing, 50))
            End Using
            Assert.Equal("poprzednia-mapa", File.ReadAllText(poprzedni))
        Finally
            SQLiteConnection.ClearAllPools()
            Try
                Directory.Delete(folder, True)
            Catch
            End Try
        End Try
    End Sub

    <Fact>
    Public Sub KonwertujPlikGeoTiff_SzerokiArkuszPl1992_ZasiegObejmujeLukGornejKrawedzi()
        ' MT-BUG-021: zasięg z 4 narożników obcinał pas przy górnej krawędzi szerokiego arkusza (krawędź jest łukiem w WGS84)
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_GeoTiffLuk_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim plikTif = Path.Combine(folder, "szeroki.tif")
            Dim obszar As New Zasieg(500000, 300000, 510000, 500000)
            Using zapis = ZapisRastra.Utworz(FormatArkusza.GeoTiff, plikTif, 200, 10, 90, UkladWspolrzednych.PL1992, obszar,
                                             przezroczystosc:=False, piramidy:=False)
                Dim rgb(200 * 10 * 3 - 1) As Byte
                For i = 0 To rgb.Length - 1
                    rgb(i) = 128
                Next
                zapis.ZapiszWiersze(rgb, 10)
                zapis.Zakoncz()
            End Using
            Dim wynik = Path.Combine(folder, "szeroki.mbtiles")
            Global.MapoTero.KonwerterGeoTiff.KonwertujPlikGeoTiff(
                plikTif, wynik, RodzajEksportu.MBTiles, 2180, 8, 8, 90, False, Nothing, CancellationToken.None, Nothing, 50)
            Dim polnoc As Double
            Using conn As New SQLiteConnection($"Data Source={wynik};Version=3;Read Only=True;Pooling=False;")
                conn.Open()
                Using cmd As New SQLiteCommand("SELECT value FROM metadata WHERE name = 'bounds';", conn)
                    polnoc = Double.Parse(CStr(cmd.ExecuteScalar()).Split(","c)(3), Globalization.CultureInfo.InvariantCulture)
                End Using
            End Using
            Dim srodekGory = UkladWspolrzednych.PL1992.DoWgs84(510000, 400000).Szerokosc
            Dim naroznikGory = UkladWspolrzednych.PL1992.DoWgs84(510000, 300000).Szerokosc
            Assert.True(srodekGory > naroznikGory + 0.001, "test wymaga wyraźnego łuku krawędzi")
            Assert.True(polnoc >= srodekGory - 0.000001, $"bounds north {polnoc} < środek górnej krawędzi {srodekGory}")
        Finally
            SQLiteConnection.ClearAllPools()
            Try
                Directory.Delete(folder, True)
            Catch
            End Try
        End Try
    End Sub

    Private Shared Function PobierzPierwszyKafel(plikMbtiles As String) As Byte()
        Using conn As New SQLiteConnection($"Data Source={plikMbtiles};Version=3;Read Only=True;")
            conn.Open()
            Using cmd As New SQLiteCommand("SELECT tile_data FROM tiles LIMIT 1;", conn)
                Return TryCast(cmd.ExecuteScalar(), Byte())
            End Using
        End Using
    End Function

End Class

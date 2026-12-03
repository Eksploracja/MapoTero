Option Strict On
Option Explicit On

Imports System.IO
Imports BitMiracle.LibTiff.Classic
Imports MapoTero.Core
Imports Xunit

Public Class CzytnikGeoTiffTesty

    <Theory>
    <InlineData(1, 500000.0, 400000.0)>
    <InlineData(2, 499998.5, 400001.875)>
    Public Sub GeoreferencjaGeoTiff_ModelTransformationUwzgledniaTypPiksela(typRastra As Integer, wschod As Double, polnoc As Double)
        Dim folder = Directory.CreateTempSubdirectory("mapotero-typ-piksela-")
        Try
            Dim plik = Path.Combine(folder.FullName, "mapa.tif")
            Const tagMacierzy As TiffTag = CType(34264, TiffTag)
            Const tagKluczy As TiffTag = CType(34735, TiffTag)
            Using t = Tiff.Open(plik, "w")
                Dim pola = {
                    New TiffFieldInfo(tagMacierzy, -1, -1, TiffType.DOUBLE, FieldBit.Custom, True, True, "ModelTransformationTag"),
                    New TiffFieldInfo(tagKluczy, -1, -1, TiffType.SHORT, FieldBit.Custom, True, True, "GeoKeyDirectoryTag")}
                t.MergeFieldInfo(pola, pola.Length)
                t.SetField(TiffTag.IMAGEWIDTH, 2)
                t.SetField(TiffTag.IMAGELENGTH, 2)
                t.SetField(TiffTag.BITSPERSAMPLE, 8)
                t.SetField(TiffTag.SAMPLESPERPIXEL, 1)
                t.SetField(TiffTag.ROWSPERSTRIP, 2)
                t.SetField(TiffTag.PHOTOMETRIC, Photometric.MINISBLACK)
                t.SetField(TiffTag.PLANARCONFIG, PlanarConfig.CONTIG)
                Dim macierz As Double() = {2, 1, 0, 500000,
                                           0.25, -4, 0, 400000,
                                           0, 0, 0, 0,
                                           0, 0, 0, 1}
                Assert.True(t.SetField(tagMacierzy, macierz.Length, macierz))
                Dim klucze As Short() = {1, 1, 0, 1, 1025, 0, 1, CShort(typRastra)}
                Assert.True(t.SetField(tagKluczy, klucze.Length, klucze))
                Assert.True(t.WriteScanline(New Byte() {0, 255}, 0))
                Assert.True(t.WriteScanline(New Byte() {0, 255}, 1))
            End Using

            Using czytnik As New CzytnikGeoTiff(plik)
                Dim rog = czytnik.Georeferencja.PikselNaWspolrzedne(0, 0)
                Assert.Equal(wschod, rog.X, 8)
                Assert.Equal(polnoc, rog.Y, 8)
            End Using
        Finally
            folder.Delete(recursive:=True)
        End Try
    End Sub

    <Theory>
    <InlineData(False)>
    <InlineData(True)>
    Public Sub GeoKeys_UkladOdwzorowanyUzytkownika_NieJestBranyZaUkladBazowy(zPrj As Boolean)
        ' MT-BUG-020: ProjectedCSTypeGeoKey = 32767 (układ użytkownika) i GeographicTypeGeoKey = 4326 - raster nie jest w WGS84
        Dim folder = Directory.CreateTempSubdirectory("mapotero-geokeys-")
        Try
            Dim plik = Path.Combine(folder.FullName, "mapa.tif")
            Const tagMacierzy As TiffTag = CType(34264, TiffTag)
            Const tagKluczy As TiffTag = CType(34735, TiffTag)
            Using t = Tiff.Open(plik, "w")
                Dim pola = {
                    New TiffFieldInfo(tagMacierzy, -1, -1, TiffType.DOUBLE, FieldBit.Custom, True, True, "ModelTransformationTag"),
                    New TiffFieldInfo(tagKluczy, -1, -1, TiffType.SHORT, FieldBit.Custom, True, True, "GeoKeyDirectoryTag")}
                t.MergeFieldInfo(pola, pola.Length)
                t.SetField(TiffTag.IMAGEWIDTH, 2)
                t.SetField(TiffTag.IMAGELENGTH, 2)
                t.SetField(TiffTag.BITSPERSAMPLE, 8)
                t.SetField(TiffTag.SAMPLESPERPIXEL, 1)
                t.SetField(TiffTag.ROWSPERSTRIP, 2)
                t.SetField(TiffTag.PHOTOMETRIC, Photometric.MINISBLACK)
                t.SetField(TiffTag.PLANARCONFIG, PlanarConfig.CONTIG)
                Dim macierz As Double() = {1, 0, 0, 500000, 0, -1, 0, 400000, 0, 0, 0, 0, 0, 0, 0, 1}
                Assert.True(t.SetField(tagMacierzy, macierz.Length, macierz))
                Dim klucze As Short() = {1, 1, 0, 3, 1024, 0, 1, 1, 2048, 0, 1, 4326, 3072, 0, 1, 32767}
                Assert.True(t.SetField(tagKluczy, klucze.Length, klucze))
                Assert.True(t.WriteScanline(New Byte() {0, 255}, 0))
                Assert.True(t.WriteScanline(New Byte() {0, 255}, 1))
            End Using
            If zPrj Then File.WriteAllText(Path.ChangeExtension(plik, ".prj"), "PROJCS[""ETRF2000-PL / CS92"",AUTHORITY[""EPSG"",""2180""]]")

            Using czytnik As New CzytnikGeoTiff(plik)
                If zPrj Then
                    Assert.Equal(2180, czytnik.Georeferencja.KodEpsg)
                Else
                    Assert.Null(czytnik.Georeferencja.KodEpsg)
                End If
            End Using
            Assert.Equal(0, NaglowekObrazu.Odczytaj(plik).Epsg)
        Finally
            folder.Delete(recursive:=True)
        End Try
    End Sub

    <Theory>
    <InlineData("PROJCS[""Poland_CS92"",GEOGCS[""GCS_WGS_1984"",DATUM[""D_WGS_1984"",SPHEROID[""WGS_1984"",6378137,298.257223563]],PRIMEM[""Greenwich"",0],UNIT[""Degree"",0.017453292519943295]],PROJECTION[""Transverse_Mercator""],PARAMETER[""latitude_of_origin"",0],PARAMETER[""central_meridian"",19],PARAMETER[""scale_factor"",0.9993],PARAMETER[""false_easting"",500000],PARAMETER[""false_northing"",-5300000],UNIT[""Meter"",1]]", 2180)>
    <InlineData("PROJCS[""ETRF2000-PL / CS92"",AUTHORITY[""EPSG"",""2180""]]", 2180)>
    <InlineData("PROJCS[""ETRF2000-PL / CS2000 zone 5"",AUTHORITY[""EPSG"",""2176""]]", 2176)>
    <InlineData("PROJCS[""ETRF2000-PL / CS2000 zone 7"",AUTHORITY[""EPSG"",""2178""]]", 2178)>
    <InlineData("PROJCS[""WGS 84 / UTM zone 33N"",AUTHORITY[""EPSG"",""32633""]]", 32633)>
    <InlineData("PROJCS[""WGS 84 / Pseudo-Mercator"",AUTHORITY[""EPSG"",""3857""]]", 3857)>
    Public Sub RozpoznajEpsgZPlikuPrj_RozpoznajeKody(wkt As String, oczekiwanyEpsg As Integer)
        Dim epsg As Integer? = CzytnikGeoTiff.RozpoznajEpsgZPlikuPrj(wkt)
        Assert.True(epsg.HasValue)
        Assert.Equal(oczekiwanyEpsg, epsg.Value)
    End Sub

    <Fact>
    Public Sub RozpoznajEpsgZPlikuPrj_RozpoznajeParametryCentralMeridian()
        ' Esri WKT bez tagu AUTHORITY dla strefy 6 (południk 18, false easting 6 500 000)
        Dim wkt As String = "PROJCS[""NieznanaNazwa"",PARAMETER[""Central_Meridian"", 18.0],PARAMETER[""False_Easting"", 6500000.0]]"
        Dim epsg As Integer? = CzytnikGeoTiff.RozpoznajEpsgZPlikuPrj(wkt)
        Assert.True(epsg.HasValue)
        Assert.Equal(2177, epsg.Value)
    End Sub

    <Theory>
    <InlineData(False)>
    <InlineData(True)>
    Public Sub WorldFile_WldWStopniachObokPrjPl1992_NieJestUzywany(zTfw As Boolean)
        ' MT-015: .wld zapisany przez MapoTero ma współrzędne WGS84; dla rastra w PL-1992 nie może dać georeferencji
        Dim folder = Directory.CreateTempSubdirectory("mapotero-wld-")
        Try
            Dim plik = Path.Combine(folder.FullName, "arkusz.tif")
            Using t = Tiff.Open(plik, "w")
                t.SetField(TiffTag.IMAGEWIDTH, 2)
                t.SetField(TiffTag.IMAGELENGTH, 2)
                t.SetField(TiffTag.BITSPERSAMPLE, 8)
                t.SetField(TiffTag.SAMPLESPERPIXEL, 1)
                t.SetField(TiffTag.ROWSPERSTRIP, 2)
                t.SetField(TiffTag.PHOTOMETRIC, Photometric.MINISBLACK)
                t.SetField(TiffTag.PLANARCONFIG, PlanarConfig.CONTIG)
                Assert.True(t.WriteScanline(New Byte() {0, 255}, 0))
                Assert.True(t.WriteScanline(New Byte() {0, 255}, 1))
            End Using
            File.WriteAllText(Path.Combine(folder.FullName, "arkusz.prj"), UkladWspolrzednych.PL1992.Wkt)
            File.WriteAllLines(Path.Combine(folder.FullName, "arkusz.wld"), {"0.00001", "0", "0", "-0.00001", "21.000005", "52.199995"})
            If zTfw Then
                File.WriteAllLines(Path.Combine(folder.FullName, "arkusz.tfw"), {"1", "0", "0", "-1", "500000.5", "400001.5"})
                Using czytnik As New CzytnikGeoTiff(plik)
                    Dim rog = czytnik.Georeferencja.PikselNaWspolrzedne(0, 0)
                    Assert.Equal(500000.0, rog.X, 6)
                    Assert.Equal(400002.0, rog.Y, 6)
                End Using
            Else
                Assert.Throws(Of InvalidDataException)(Sub()
                                                          Using czytnik As New CzytnikGeoTiff(plik)
                                                          End Using
                                                      End Sub)
            End If
        Finally
            folder.Delete(recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub RozpoznajEpsgZPlikuPrj_Pl1992ZParametrowBezNazwy()
        ' MT-013: nazwa układu nieznana programowi, rozpoznanie wyłącznie po parametrach (False_Northing = -5 300 000)
        Dim wkt As String = "PROJCS[""Uklad1992"",PROJECTION[""Transverse_Mercator""],PARAMETER[""Central_Meridian"",19],PARAMETER[""False_Easting"",500000],PARAMETER[""False_Northing"",-5300000]]"
        Assert.Equal(2180, CzytnikGeoTiff.RozpoznajEpsgZPlikuPrj(wkt))
    End Sub

    <Fact>
    Public Sub RozpoznajEpsgZPlikuPrj_Cm19BezPrzesunieciaPolnocnego_NieJestPl1992()
        ' MT-013: dawniej układ z CM 19, FE 500000 i FN 0 był błędnie uznawany za EPSG:2180
        Dim wkt As String = "PROJCS[""Nieznany"",PROJECTION[""Transverse_Mercator""],PARAMETER[""Central_Meridian"",19],PARAMETER[""False_Easting"",500000],PARAMETER[""False_Northing"",0]]"
        Assert.Null(CzytnikGeoTiff.RozpoznajEpsgZPlikuPrj(wkt))
    End Sub

    <Fact>
    Public Sub GeoreferencjaGeoTiff_PikselNaWspolrzedne_LiczyPoprawnie()
        Dim geo As New GeoreferencjaGeoTiff() With {
            .A = 0.5,
            .B = 0.0,
            .C = 500000.0,
            .D = 0.0,
            .E = -0.5,
            .F = 400000.0
        }

        Dim wsp = geo.PikselNaWspolrzedne(100.0, 200.0)
        Assert.Equal(500050.0, wsp.X)
        Assert.Equal(399900.0, wsp.Y)
    End Sub

End Class

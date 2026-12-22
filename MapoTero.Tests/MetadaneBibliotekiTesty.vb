'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Data.SQLite
Imports System.IO
Imports BitMiracle.LibTiff.Classic
Imports MapoTero.Core
Imports Xunit

Public Class MetadaneBibliotekiTesty

    Private Shared Function UtworzFolderTymczasowy() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_MetaTest_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    Private Shared Sub UtworzTestowyTiff(sciezka As String, Optional czyFloatNmt As Boolean = False)
        Using tif = Tiff.Open(sciezka, "w")
            tif.SetField(TiffTag.IMAGEWIDTH, 4)
            tif.SetField(TiffTag.IMAGELENGTH, 4)
            tif.SetField(TiffTag.SAMPLESPERPIXEL, 1)
            tif.SetField(TiffTag.BITSPERSAMPLE, If(czyFloatNmt, 32, 8))
            tif.SetField(TiffTag.SAMPLEFORMAT, If(czyFloatNmt, CInt(SampleFormat.IEEEFP), CInt(SampleFormat.UINT)))
            tif.SetField(TiffTag.PHOTOMETRIC, Photometric.MINISBLACK)
            tif.SetField(TiffTag.ROWSPERSTRIP, 4)
            Dim bufor(If(czyFloatNmt, 15, 3)) As Byte
            For r = 0 To 3
                tif.WriteScanline(bufor, r)
            Next
        End Using
    End Sub

    Private Shared Sub UtworzTestowyMbtiles(sciezka As String, Optional bounds As String = Nothing)
        Dim csb As New SQLiteConnectionStringBuilder With {.DataSource = sciezka, .Pooling = False}
        Using p As New SQLiteConnection(csb.ToString())
            p.Open()
            Using k As New SQLiteCommand(
                "CREATE TABLE metadata (name TEXT, value TEXT);" &
                "CREATE TABLE tiles (zoom_level INTEGER, tile_column INTEGER, tile_row INTEGER, tile_data BLOB);" &
                "INSERT INTO metadata VALUES ('format', 'png');" &
                "INSERT INTO tiles VALUES (12, 2280, 2710, X'89504E47');" &
                "INSERT INTO tiles VALUES (14, 9120, 10840, X'89504E47');", p)
                k.ExecuteNonQuery()
            End Using
            If bounds IsNot Nothing Then
                Using k As New SQLiteCommand("INSERT INTO metadata VALUES ('bounds', @b);", p)
                    k.Parameters.AddWithValue("@b", bounds)
                    k.ExecuteNonQuery()
                End Using
            End If
        End Using
    End Sub

    <Fact>
    Public Sub UkladWspolrzednych_SprobujZKodu_NieZwracaDomyslnegoPL1992DlaNieznanegoEpsg()
        Assert.NotNull(UkladWspolrzednych.SprobujZKodu(2180))
        Assert.NotNull(UkladWspolrzednych.SprobujZKodu(32610))
        Assert.NotNull(UkladWspolrzednych.SprobujZKodu(4258))
        Assert.Null(UkladWspolrzednych.SprobujZKodu(3035))
        Assert.Null(UkladWspolrzednych.SprobujZKodu(99999))
    End Sub

    <Fact>
    Public Sub OdczytajGeoTiff_NiePrzypisujePL1992PrzyNieobsługiwanymEpsgZPlikuPrj()
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim tif = Path.Combine(root, "europa.tif")
            UtworzTestowyTiff(tif)
            File.WriteAllLines(Path.Combine(root, "europa.tfw"), {"10.0", "0.0", "0.0", "-10.0", "4000000.0", "3000000.0"})
            File.WriteAllText(Path.Combine(root, "europa.prj"),
                              "PROJCS[""ETRS89_LAEA_Europe"",GEOGCS[""GCS_ETRS_1989""],PROJECTION[""Lambert_Azimuthal_Equal_Area""],AUTHORITY[""EPSG"",""3035""]]")

            Dim meta = MetadaneBiblioteki.OdczytajGeoTiff(tif)

            Assert.False(meta.CzyBladOdczytu)
            Assert.Equal(3035, meta.KodEpsg)
            Assert.False(meta.CzyCrsObslugiwany)
            Assert.Equal(ZrodloZasieguBiblioteki.Nieznany, meta.ZrodloZasiegu)
            Assert.False(meta.ZasiegWgs84.Poprawny)
            Assert.Contains("3035", meta.Uwaga)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub OdczytajGeoTiff_WyliczaZasiegWgs84DlaPL1992IOznaczaNmtBezWyjatku()
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim tif = Path.Combine(root, "sleza.tif")
            UtworzTestowyTiff(tif)
            File.WriteAllLines(Path.Combine(root, "sleza.tfw"), {"10.0", "0.0", "0.0", "-10.0", "338000.0", "335000.0"})
            File.WriteAllText(Path.Combine(root, "sleza.prj"),
                              "PROJCS[""ETRF2000-PL / CS92"",GEOGCS[""ETRF2000-PL""],PROJECTION[""Transverse_Mercator""],AUTHORITY[""EPSG"",""2180""]]")

            Dim meta = MetadaneBiblioteki.OdczytajGeoTiff(tif)
            Assert.True(meta.CzyCrsObslugiwany)
            Assert.Equal(2180, meta.KodEpsg)
            Assert.Equal(ZrodloZasieguBiblioteki.MetadanePliku, meta.ZrodloZasiegu)
            Assert.True(meta.ZasiegWgs84.Poprawny)
            Assert.InRange(meta.ZasiegWgs84.Poludnie, 50.0, 52.0)
            Assert.InRange(meta.ZasiegWgs84.Zachod, 16.0, 18.0)

            Dim nmt = Path.Combine(root, "nmt.tif")
            UtworzTestowyTiff(nmt, czyFloatNmt:=True)
            Dim metaNmt = MetadaneBiblioteki.OdczytajGeoTiff(nmt)
            Assert.False(metaNmt.CzyBladOdczytu)
            Assert.True(metaNmt.CzyWysokosciowyNmt)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub OdczytajMbtiles_RozrozniaZasiegZMetadanychIZKafli()
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim zBounds = Path.Combine(root, "z_bounds.mbtiles")
            UtworzTestowyMbtiles(zBounds, "16.5,50.8,16.8,51.0")
            Dim m1 = MetadaneBiblioteki.OdczytajMbtiles(zBounds)
            Assert.Equal(ZrodloZasieguBiblioteki.MetadanePliku, m1.ZrodloZasiegu)
            Assert.Equal(12, m1.ZoomMin)
            Assert.Equal(14, m1.ZoomMax)

            Dim bezBounds = Path.Combine(root, "bez_bounds.mbtiles")
            UtworzTestowyMbtiles(bezBounds, Nothing)
            Dim m2 = MetadaneBiblioteki.OdczytajMbtiles(bezBounds)
            Assert.Equal(ZrodloZasieguBiblioteki.OszacowanyZKafli, m2.ZrodloZasiegu)
            Assert.True(m2.ZasiegWgs84.Poprawny)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub OdczytajSesje_ZObszarJsonNiePrzyjmujePelnegoProstokata()
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim conf = New KonfiguracjaSesji With {
                .Folder = root & Path.DirectorySeparatorChar,
                .XDol = "330000",
                .YLewy = "335000",
                .XGora = "335000",
                .YPrawy = "340000",
                .UkladEpsg = 2180,
                .DataPobrania = "2026-12-15"
            }
            conf.Zapisz(Path.Combine(root, "conf.txt"), NarzedziaTekstu.KodowanieSystemowe())
            File.WriteAllText(Path.Combine(root, "obszar.json"), "{""typ"":""wielobok""}")

            Dim meta = MetadaneBiblioteki.OdczytajSesje(root)
            Assert.True(meta.CzyPosiadaDodatkowaGeometrie)
            Assert.Equal(ZrodloZasieguBiblioteki.Nieznany, meta.ZrodloZasiegu)
            Assert.Contains("geometri", meta.Uwaga, StringComparison.OrdinalIgnoreCase)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    ''' <summary>PD-06: conf.txt przechowuje tekst pól, więc starsza sesja może mieć przecinek dziesiętny.</summary>
    <Fact>
    Public Sub OdczytajSesje_PrzecinekDziesietnyWConfTxt_DajeZasieg()
        Dim folder = Directory.CreateTempSubdirectory("MapoTero_przecinek_").FullName
        Try
            Dim conf As New KonfiguracjaSesji With {
                .UkladEpsg = 4326, .XDol = "52,1", .XGora = "52,2", .YLewy = "19,3", .YPrawy = "19,5",
                .RozmiarPiksela = "0,0001", .BokSegmentuPx = "500"}
            conf.Zapisz(Path.Combine(folder, "conf.txt"), NarzedziaTekstu.KodowanieSystemowe())
            Dim meta = MetadaneBiblioteki.OdczytajSesje(folder)
            Assert.False(meta.CzyBladOdczytu)
            Assert.Equal(ZrodloZasieguBiblioteki.ObszarPlanowanySesji, meta.ZrodloZasiegu)
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

End Class

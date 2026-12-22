'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Data.SQLite
Imports System.IO
Imports System.Threading
Imports BitMiracle.LibTiff.Classic
Imports MapoTero.Core
Imports Xunit

''' <summary>Przegląd kodu 2026-12, paczka 5: indeks biblioteki po częściowym skanie, blokadach plików i zmianach z drugiej kopii programu.</summary>
Public Class BibliotekaIndeksPrzegladTesty
    Implements IDisposable

    Private ReadOnly _root As String = Path.Combine(Path.GetTempPath(), "MapoTero_BibPrzeglad_" & Guid.NewGuid().ToString("N"))
    Private ReadOnly _mapy As String
    Private ReadOnly _konf As String
    Private ReadOnly _indeks As IndeksBiblioteki

    Public Sub New()
        _mapy = Path.Combine(_root, "Mapy")
        _konf = Path.Combine(_root, "Konf")
        Directory.CreateDirectory(_mapy)
        _indeks = New IndeksBiblioteki(_konf, Path.Combine(_root, "Indeks"))
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        SQLiteConnection.ClearAllPools()
        If Directory.Exists(_root) Then Directory.Delete(_root, recursive:=True)
    End Sub

    Private Shared Sub UtworzMbtiles(sciezka As String)
        Directory.CreateDirectory(Path.GetDirectoryName(sciezka))
        Dim csb As New SQLiteConnectionStringBuilder With {.DataSource = sciezka, .Pooling = False}
        Using p As New SQLiteConnection(csb.ToString())
            p.Open()
            Using k As New SQLiteCommand(
                "CREATE TABLE metadata (name TEXT, value TEXT);" &
                "CREATE TABLE tiles (zoom_level INTEGER, tile_column INTEGER, tile_row INTEGER, tile_data BLOB);" &
                "INSERT INTO metadata VALUES ('format', 'png');" &
                "INSERT INTO metadata VALUES ('bounds', '16.6,50.8,16.8,50.9');" &
                "INSERT INTO tiles VALUES (12, 2280, 2710, X'89504E47');", p)
                k.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Shared Sub UtworzTiff(sciezka As String)
        Using tif = Tiff.Open(sciezka, "w")
            tif.SetField(TiffTag.IMAGEWIDTH, 4)
            tif.SetField(TiffTag.IMAGELENGTH, 4)
            tif.SetField(TiffTag.SAMPLESPERPIXEL, 1)
            tif.SetField(TiffTag.BITSPERSAMPLE, 8)
            tif.SetField(TiffTag.PHOTOMETRIC, Photometric.MINISBLACK)
            tif.SetField(TiffTag.ROWSPERSTRIP, 4)
            For r = 0 To 3
                tif.WriteScanline(New Byte(3) {}, r)
            Next
        End Using
    End Sub

    Private Shared Function Skanuj(folder As String) As RaportSkanowaniaMap
        Return New SkanerZasobowMap().SkanujSynchronicznie(New OpcjeSkanowaniaMap With {.SciezkiKorzeni = {folder}})
    End Function

    Private Shared Function Lokalizacja(folder As String) As LokalizacjaBiblioteki
        Return New ZarzadcaLokalizacji().UtworzLokalizacje(folder)
    End Function

    <Fact>
    Public Sub CzesciowySkan_ZachowujeWpisyZPominietychFolderow()
        UtworzMbtiles(Path.Combine(_mapy, "zostaje", "sleza.mbtiles"))
        UtworzMbtiles(Path.Combine(_mapy, "usunieta.mbtiles"))
        Dim lok = Lokalizacja(_mapy)
        _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))
        Assert.Equal(2, _indeks.PobierzOpracowania().Count)

        'Folder „zostaje” chwilowo bez dostępu, a druga mapa naprawdę usunięta.
        Dim pusty = Skanuj(_konf)
        Dim czesciowy As New RaportSkanowaniaMap With {
            .WynikCzesciowy = True, .LiczbaPominietychFolderow = 1,
            .PominieteLokalizacje = {Path.Combine(_mapy, "zostaje")},
            .RozmiaryKategorii = pusty.RozmiaryKategorii}
        _indeks.ZapiszRaportSkanowania(lok, czesciowy)

        Dim rekord = Assert.Single(_indeks.PobierzOpracowania())
        Assert.Equal("sleza", rekord.Nazwa)
        Assert.True(rekord.ZasiegWgs84.Poprawny)
    End Sub

    <Fact>
    Public Sub OdlaczonyFolderGlowny_ZachowujeWpisy()
        UtworzMbtiles(Path.Combine(_mapy, "sleza.mbtiles"))
        Dim lok = Lokalizacja(_mapy)
        _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))

        Directory.Move(_mapy, _mapy & "_odlaczony")
        _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))

        Assert.Single(_indeks.PobierzOpracowania())
    End Sub

    <Fact>
    Public Sub PlikZablokowanyPrzyPierwszymSkanie_JestCzytanyPrzyNastepnym()
        Dim plik = Path.Combine(_mapy, "sleza.mbtiles")
        UtworzMbtiles(plik)
        Dim lok = Lokalizacja(_mapy)
        Using New FileStream(plik, FileMode.Open, FileAccess.ReadWrite, FileShare.None)
            _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))
        End Using
        Assert.False(_indeks.PobierzOpracowania().Single().ZasiegWgs84.Poprawny)

        _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))

        Dim rekord = _indeks.PobierzOpracowania().Single()
        Assert.True(rekord.ZasiegWgs84.Poprawny)
        Assert.Equal("", rekord.Uwaga)
    End Sub

    <Fact>
    Public Sub PlikTylkoWChmurze_NieJestOtwieranyDoCzasuPobrania()
        Dim plik = Path.Combine(_mapy, "sleza.mbtiles")
        UtworzMbtiles(plik)
        Dim lok = Lokalizacja(_mapy)
        File.SetAttributes(plik, FileAttributes.Offline)
        Dim wynik = _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))
        Assert.Equal(0, wynik.LiczbaOdczytowMetadanych)
        Dim rekord = _indeks.PobierzOpracowania().Single()
        Assert.Equal("MBTiles", rekord.Format)
        Assert.Contains("chmurze", rekord.Uwaga)

        File.SetAttributes(plik, FileAttributes.Normal)
        _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))
        Assert.True(_indeks.PobierzOpracowania().Single().ZasiegWgs84.Poprawny)
    End Sub

    <Fact>
    Public Sub DodanyStarszyPlikPrj_UniewazniaZapamietanyZasieg()
        Dim tif = Path.Combine(_mapy, "sleza.tif")
        UtworzTiff(tif)
        File.WriteAllLines(Path.Combine(_mapy, "sleza.tfw"), {"10.0", "0.0", "0.0", "-10.0", "338000.0", "335000.0"})
        Dim lok = Lokalizacja(_mapy)
        _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))
        Assert.False(_indeks.PobierzOpracowania().Single().ZasiegWgs84.Poprawny)

        'Explorer zachowuje datę kopiowanego pliku, więc nowy .prj bywa starszy od rastra.
        Dim prj = Path.Combine(_mapy, "sleza.prj")
        File.WriteAllText(prj, "PROJCS[""ETRF2000-PL / CS92"",GEOGCS[""ETRF2000-PL""],PROJECTION[""Transverse_Mercator""],AUTHORITY[""EPSG"",""2180""]]")
        File.SetLastWriteTimeUtc(prj, New DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc))
        Dim wynik = _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))

        Assert.Equal(1, wynik.LiczbaOdczytowMetadanych)
        Assert.True(_indeks.PobierzOpracowania().Single().ZasiegWgs84.Poprawny)
        Assert.Equal(0, _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy)).LiczbaOdczytowMetadanych)
    End Sub

    <Fact>
    Public Sub PrzerwanieOdczytuMetadanych_ZostawiaPoprzedniIndeks()
        UtworzMbtiles(Path.Combine(_mapy, "stara.mbtiles"))
        Dim lok = Lokalizacja(_mapy)
        _indeks.ZapiszRaportSkanowania(lok, Skanuj(_mapy))
        UtworzMbtiles(Path.Combine(_mapy, "nowa.mbtiles"))
        Dim raport = Skanuj(_mapy)

        Using cts As New CancellationTokenSource()
            cts.Cancel()
            Assert.True(_indeks.ZapiszRaportSkanowania(lok, raport, ct:=cts.Token).PominietoZPowoduAnulowania)
        End Using

        Assert.Equal("stara", _indeks.PobierzOpracowania().Single().Nazwa)
    End Sub

    <Fact>
    Public Sub UszkodzonaListaFolderow_ZostajeWKopii()
        Directory.CreateDirectory(_konf)
        File.WriteAllText(Path.Combine(_konf, "lokalizacje.json"), "[{""IdLokalizacji"":""a1"", ""OstatniaSciezka"":")
        Assert.Empty(_indeks.WczytajLokalizacje())
        _indeks.ZapiszLokalizacje({Lokalizacja(_mapy)})

        Dim kopia = Assert.Single(Directory.GetFiles(_konf, "lokalizacje.uszkodzony-*.json"))
        Assert.Contains("a1", File.ReadAllText(kopia))
    End Sub

    <Fact>
    Public Sub ZablokowanaListaFolderow_NieJestTraktowanaJakPusta()
        _indeks.ZapiszLokalizacje({Lokalizacja(_mapy)})
        Using New FileStream(Path.Combine(_konf, "lokalizacje.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None)
            Assert.ThrowsAny(Of IOException)(Function() _indeks.WczytajLokalizacje())
        End Using
        Assert.Single(_indeks.WczytajLokalizacje())
    End Sub

    <Fact>
    Public Sub DrugaKopiaProgramu_NieCofaZmianListyFolderow()
        Dim folderB = Path.Combine(_root, "B"), folderC = Path.Combine(_root, "C")
        Directory.CreateDirectory(folderB)
        Directory.CreateDirectory(folderC)
        _indeks.ZapiszLokalizacje({Lokalizacja(_mapy), Lokalizacja(folderB)})
        Dim druga As New IndeksBiblioteki(_konf, Path.Combine(_root, "Indeks"))
        Dim listaDrugiej = druga.WczytajLokalizacje()

        'Pierwsza kopia odłącza B i dodaje C, a druga kończy wcześniej zaczęty skan.
        _indeks.UsunLokalizacjeZListy(listaDrugiej(1).IdLokalizacji)
        _indeks.DodajLokalizacje(Lokalizacja(folderC))
        Dim czas = New DateTime(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc)
        listaDrugiej(0).OstatniSkanUtc = czas
        druga.AktualizujStanLokalizacji(listaDrugiej)

        Dim wynik = _indeks.WczytajLokalizacje()
        Assert.Equal({_mapy, folderC}, wynik.Select(Function(l) l.OstatniaSciezka).ToArray())
        Assert.Equal(czas, wynik(0).OstatniSkanUtc)
    End Sub

    <Fact>
    Public Sub WpisyFolderuSpozaListy_SaUsuwaneZIndeksu()
        UtworzMbtiles(Path.Combine(_mapy, "sleza.mbtiles"))
        Dim stara = Lokalizacja(_mapy), nowa = Lokalizacja(_mapy)
        _indeks.ZapiszRaportSkanowania(stara, Skanuj(_mapy))
        _indeks.ZapiszRaportSkanowania(nowa, Skanuj(_mapy))

        _indeks.UsunWpisySpozaListy({nowa})

        Assert.Equal(nowa.IdLokalizacji, _indeks.PobierzOpracowania().Single().IdLokalizacji)
    End Sub

    <Fact>
    Public Sub FolderWewnatrzInnegoFolderu_NieDublujeMapNaLiscie()
        UtworzMbtiles(Path.Combine(_mapy, "Sudety", "sleza.mbtiles"))
        UtworzMbtiles(Path.Combine(_mapy, "tatry.mbtiles"))
        Dim zewnetrzna = Lokalizacja(_mapy), wewnetrzna = Lokalizacja(Path.Combine(_mapy, "Sudety"))
        Dim raport = Skanuj(_mapy)
        _indeks.ZapiszRaportSkanowania(zewnetrzna, raport)
        _indeks.ZapiszRaportSkanowania(wewnetrzna, raport)
        Dim rekordy = _indeks.PobierzOpracowania()
        Assert.Equal(3, rekordy.Count)

        Dim bez = IndeksBiblioteki.BezPowtorzen(rekordy)
        Assert.Equal({"sleza", "tatry"}, bez.Select(Function(r) r.Nazwa).OrderBy(Function(n) n).ToArray())
    End Sub

    <Fact>
    Public Sub GeoTiffZWspolrzednymiPozaSwiatem_NieMaZasiegu()
        Dim tif = Path.Combine(_mapy, "zle.tif")
        UtworzTiff(tif)
        File.WriteAllLines(Path.Combine(_mapy, "zle.tfw"), {"10.0", "0.0", "0.0", "-10.0", "338000.0", "335000.0"})
        File.WriteAllText(Path.Combine(_mapy, "zle.prj"), "GEOGCS[""WGS 84"",DATUM[""WGS_1984""],AUTHORITY[""EPSG"",""4326""]]")

        Dim meta = MetadaneBiblioteki.OdczytajGeoTiff(tif)

        Assert.Equal(4326, meta.KodEpsg)
        Assert.False(meta.ZasiegWgs84.Poprawny)
        Assert.Contains("poza zakresem", meta.Uwaga)
    End Sub

    <Fact>
    Public Sub Miniatura_PowstajePozaWatkiemWywolujacym()
        Dim plik = Path.Combine(_mapy, "sleza.mbtiles")
        UtworzMbtiles(plik)
        Using p As New SQLiteConnection(New SQLiteConnectionStringBuilder With {.DataSource = plik, .Pooling = False}.ToString())
            p.Open()
            Using k As New SQLiteCommand("BEGIN EXCLUSIVE;", p)
                k.ExecuteNonQuery()
            End Using
            'Zajęty plik wymusza co najmniej sekundę czekania na odczyt.
            Using m As New MiniaturyBiblioteki(Path.Combine(_root, "miniatury"))
                Dim zadanie = m.PobierzLubUtworzAsync(New RekordOpracowaniaBiblioteki With {
                    .IdOpracowania = "x", .Format = "MBTiles", .PelnaSciezka = plik})
                Dim gotoweOdRazu = zadanie.IsCompleted
                Assert.Null(zadanie.GetAwaiter().GetResult())
                Assert.False(gotoweOdRazu)
            End Using
        End Using
    End Sub

End Class

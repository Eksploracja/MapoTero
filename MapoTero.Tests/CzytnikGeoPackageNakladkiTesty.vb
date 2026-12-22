'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Data.SQLite
Imports System.IO
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

''' <summary>Odczyt warstw GeoPackage jako nakładek wektorowych (atrybuty, WGS84, dobór kolumny etykiet).</summary>
Public Class CzytnikGeoPackageNakladkiTesty

    Private Shared Function Bajty(maly As Boolean, typ As UInteger, ParamArray dane() As Double) As Byte()
        Dim l As New List(Of Byte)
        l.Add(1)
        l.AddRange(BitConverter.GetBytes(typ))
        For Each d In dane
            l.AddRange(BitConverter.GetBytes(d))
        Next
        Return l.ToArray()
    End Function

    Private Shared Function BlobGp(wkb() As Byte, srs As Integer) As Byte()
        Dim l As New List(Of Byte) From {AscW("G"c), AscW("P"c), 0, &H1}
        l.AddRange(BitConverter.GetBytes(srs))
        l.AddRange(wkb)
        Return l.ToArray()
    End Function

    Private Shared Function PoligonWkb(ParamArray xy() As Double) As Byte()
        Dim l As New List(Of Byte)
        l.Add(1)
        l.AddRange(BitConverter.GetBytes(3UI))
        l.AddRange(BitConverter.GetBytes(1UI))
        l.AddRange(BitConverter.GetBytes(CUInt(xy.Length \ 2)))
        For Each d In xy
            l.AddRange(BitConverter.GetBytes(d))
        Next
        Return l.ToArray()
    End Function

    Private Shared Sub Sql(p As SQLiteConnection, tekst As String)
        Using k As New SQLiteCommand(tekst, p)
            k.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Sub Wstaw(p As SQLiteConnection, tekst As String, ParamArray wartosci() As Object)
        Using k As New SQLiteCommand(tekst, p)
            For i = 0 To wartosci.Length - 1
                k.Parameters.AddWithValue("@" & i, wartosci(i))
            Next
            k.ExecuteNonQuery()
        End Using
    End Sub

    ''' <summary>dzialki: EPSG:2180 (srs 2180) z kolumną nr_dzialki; poi: EPSG:4326 z kolumną nazwa.</summary>
    Private Shared Function UtworzPlik(folder As String, dzialka As Double()) As String
        Dim plik = Path.Combine(folder, "nakladki.gpkg")
        Using p As New SQLiteConnection("Data Source=" & plik & ";Version=3;Pooling=False;")
            p.Open()
            Sql(p, "CREATE TABLE gpkg_spatial_ref_sys (srs_name TEXT, srs_id INTEGER PRIMARY KEY, organization TEXT, organization_coordsys_id INTEGER, definition TEXT)")
            Sql(p, "CREATE TABLE gpkg_contents (table_name TEXT PRIMARY KEY, data_type TEXT, identifier TEXT, srs_id INTEGER)")
            Sql(p, "CREATE TABLE gpkg_geometry_columns (table_name TEXT, column_name TEXT, geometry_type_name TEXT, srs_id INTEGER, z INTEGER, m INTEGER)")
            Sql(p, "INSERT INTO gpkg_spatial_ref_sys VALUES ('PL-1992', 2180, 'EPSG', 2180, ''), ('WGS 84', 4326, 'EPSG', 4326, '')")
            Sql(p, "INSERT INTO gpkg_contents VALUES ('dzialki','features','Działki',2180), ('poi','features','Punkty POI',4326)")
            Sql(p, "INSERT INTO gpkg_geometry_columns VALUES ('dzialki','geom','POLYGON',2180,0,0), ('poi','geom','POINT',4326,0,0)")
            Sql(p, "CREATE TABLE dzialki (fid INTEGER PRIMARY KEY, geom POLYGON, nr_dzialki TEXT, powierzchnia REAL, zdjecie BLOB, nic TEXT)")
            Sql(p, "CREATE TABLE poi (fid INTEGER PRIMARY KEY, geom POINT, nazwa TEXT, wysokosc INTEGER)")
            Wstaw(p, "INSERT INTO dzialki (geom, nr_dzialki, powierzchnia, zdjecie, nic) VALUES (@0, @1, @2, @3, NULL)",
                  BlobGp(PoligonWkb(dzialka), 2180), "12/4", 1234.5, New Byte() {1, 2, 3})
            Wstaw(p, "INSERT INTO poi (geom, nazwa, wysokosc) VALUES (@0, @1, @2)",
                  BlobGp(Bajty(True, 1, 17.33, 50.47), 4326), "Źródło", 250)
        End Using
        Return plik
    End Function

    <Fact>
    Public Sub Nakladka_Dzialki_Epsg2180_KolumnaEtykiet_IWgs84()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_gpkgn_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim a = UkladWspolrzednych.PL1992.ZWgs84(New PunktGeo(50.470, 17.330))
            Dim b = UkladWspolrzednych.PL1992.ZWgs84(New PunktGeo(50.471, 17.332))
            ' WKB: x = wschód (Y), y = północ (X)
            Dim plik = UtworzPlik(folder, {a.Y, a.X, b.Y, a.X, b.Y, b.X, a.Y, b.X, a.Y, a.X})

            Dim warstwy = CzytnikGeoPackage.Warstwy(plik)
            Dim dzialki = warstwy.Single(Function(x) x.Tabela = "dzialki")
            Dim poi = warstwy.Single(Function(x) x.Tabela = "poi")
            Assert.False(dzialki.MozePunkty)
            Assert.True(poi.MozePunkty)

            Dim kol = CzytnikGeoPackage.KolumnyAtrybutow(plik, "dzialki")
            Assert.Equal({"fid", "nr_dzialki", "powierzchnia", "nic"}, kol.ToArray())

            Dim w = CzytnikGeoPackage.WczytajJakoNakladke(plik, dzialki)
            Assert.Single(w.Poligony)
            Assert.Equal("nr_dzialki", w.Styl.KolumnaEtykiety)
            Assert.Equal("12/4", w.Poligony(0).Etykieta)
            Assert.Equal("1234.5", w.Poligony(0).Atrybuty("powierzchnia"))
            Assert.False(w.Poligony(0).Atrybuty.ContainsKey("zdjecie"))
            Assert.Equal(50.470, w.Poligony(0).Aabb.MinPolnoc, 4)
            Assert.Equal(17.332, w.Poligony(0).Aabb.MaxWschod, 4)
            Assert.InRange(w.Poligony(0).PunktEtykiety.Szerokosc, 50.4704, 50.4706)
            Assert.NotNull(w.Aabb)
            Assert.Equal("dzialki", w.NazwaWarstwyGpkg)
            Assert.Equal(plik, w.SciezkaPliku)
        Finally
            SQLiteConnection.ClearAllPools()
            GC.Collect()
            GC.WaitForPendingFinalizers()
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub Nakladka_Punkty_Epsg4326_EtykietaNazwa()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_gpkgn_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim plik = UtworzPlik(folder, {0, 0, 1, 0, 1, 1, 0, 0})
            Dim poi = CzytnikGeoPackage.Warstwy(plik).Single(Function(x) x.Tabela = "poi")
            Assert.Equal({"fid", "nazwa", "wysokosc"}, CzytnikGeoPackage.KolumnyAtrybutow(plik, "poi").ToArray())
            Dim w = CzytnikGeoPackage.WczytajJakoNakladke(plik, poi)
            Assert.Single(w.Punkty)
            Assert.Equal("nazwa", w.Styl.KolumnaEtykiety)
            Assert.Equal("Źródło", w.Punkty(0).Etykieta)
            Assert.Equal("250", w.Punkty(0).Atrybuty("wysokosc"))
            Assert.Equal(50.47, w.Punkty(0).Pozycja.Szerokosc, 6)
            Assert.Equal(17.33, w.Punkty(0).Pozycja.Dlugosc, 6)
            Assert.Contains("nazwa", w.DostepneKolumny)
        Finally
            SQLiteConnection.ClearAllPools()
            GC.Collect()
            GC.WaitForPendingFinalizers()
            Directory.Delete(folder, True)
        End Try
    End Sub

    ''' <summary>Data w atrybucie zostaje taka jak w pliku, a zapis nie do odczytania nie blokuje całej warstwy.</summary>
    <Fact>
    Public Sub Nakladka_KolumnyDat_TekstZPliku_IBledneDatyNieBlokujaWarstwy()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_gpkgn_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim plik = UtworzPlik(folder, {0, 0, 1, 0, 1, 1, 0, 0})
            Using p As New SQLiteConnection("Data Source=" & plik & ";Version=3;Pooling=False;")
                p.Open()
                Sql(p, "ALTER TABLE poi ADD COLUMN pomiar DATE")
                Sql(p, "ALTER TABLE poi ADD COLUMN czynny BOOLEAN")
                Sql(p, "UPDATE poi SET pomiar = '2024-05-06', czynny = 1")
                For Each zapisDaty In {"'brak danych'", "''", "20240506"}
                    Sql(p, "INSERT INTO poi (geom, nazwa, wysokosc, pomiar) SELECT geom, 'inny', 1, " & zapisDaty & " FROM poi WHERE fid = 1")
                Next
            End Using
            Dim poi = CzytnikGeoPackage.Warstwy(plik).Single(Function(x) x.Tabela = "poi")
            Dim w = CzytnikGeoPackage.WczytajJakoNakladke(plik, poi)
            Assert.Equal({"2024-05-06", "brak danych", "", "20240506"}, w.Punkty.Select(Function(x) x.Atrybuty("pomiar")).ToArray())
            Assert.Equal("True", w.Punkty(0).Atrybuty("czynny"))
        Finally
            SQLiteConnection.ClearAllPools()
            GC.Collect()
            GC.WaitForPendingFinalizers()
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub Nakladka_NieobslugiwanyUklad_RzucaCzytelnyWyjatek()
        Dim w As New WarstwaGeoPackage With {.Tabela = "x", .Kolumna = "geom", .Epsg = 4230}
        Dim ex = Assert.Throws(Of NotSupportedException)(Function() CzytnikGeoPackage.WczytajJakoNakladke("nieistnieje.gpkg", w))
        Assert.Contains("4230", ex.Message)
    End Sub

End Class

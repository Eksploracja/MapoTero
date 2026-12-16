'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Data.SQLite
Imports System.IO
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

Public Class IndeksBibliotekiTesty

    Private Shared Function UtworzFolderTymczasowy() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_IndeksTest_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    Private Shared Sub UtworzTestowyMbtiles(sciezka As String, bounds As String)
        Dim csb As New SQLiteConnectionStringBuilder With {.DataSource = sciezka, .Pooling = False}
        Using p As New SQLiteConnection(csb.ToString())
            p.Open()
            Using k As New SQLiteCommand(
                "CREATE TABLE metadata (name TEXT, value TEXT);" &
                "CREATE TABLE tiles (zoom_level INTEGER, tile_column INTEGER, tile_row INTEGER, tile_data BLOB);" &
                "INSERT INTO metadata VALUES ('format', 'png');" &
                "INSERT INTO metadata VALUES ('bounds', @b);" &
                "INSERT INTO tiles VALUES (12, 2280, 2710, X'89504E47');", p)
                k.Parameters.AddWithValue("@b", bounds)
                k.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    <Fact>
    Public Async Function DrugiSkanPomijaOdczytMetadanychAPrzerwanyNieUsuwaWpisow() As Task
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim folderMap = Path.Combine(root, "Mapy")
            Dim folderKonf = Path.Combine(root, "KonfigBiblioteki")
            Dim folderIndeks = Path.Combine(root, "IndeksCache")
            Directory.CreateDirectory(folderMap)
            UtworzTestowyMbtiles(Path.Combine(folderMap, "sleza.mbtiles"), "16.6,50.8,16.8,50.9")

            Dim lok = New ZarzadcaLokalizacji().UtworzLokalizacje(folderMap)
            Dim indeks = New IndeksBiblioteki(folderKonf, folderIndeks)
            indeks.ZapiszLokalizacje({lok})

            Dim skaner = New SkanerZasobowMap()
            Dim raport1 = Await skaner.SkanujAsync(New OpcjeSkanowaniaMap With {.SciezkiKorzeni = {folderMap}})
            Dim wynik1 = indeks.ZapiszRaportSkanowania(lok, raport1)
            Assert.Equal(1, wynik1.LiczbaZapisanychOpracowan)
            Assert.Equal(1, wynik1.LiczbaOdczytowMetadanych)

            ' Drugi skan bez zmian na dysku – brak ponownego kosztownego odczytu metadanych.
            Dim raport2 = Await skaner.SkanujAsync(New OpcjeSkanowaniaMap With {.SciezkiKorzeni = {folderMap}})
            Dim wynik2 = indeks.ZapiszRaportSkanowania(lok, raport2)
            Assert.Equal(1, wynik2.LiczbaZapisanychOpracowan)
            Assert.Equal(0, wynik2.LiczbaOdczytowMetadanych)

            ' Przerwany skan nie może wyczyścić istniejących wpisów.
            Dim raportAnulowany = New RaportSkanowaniaMap With {
                .Anulowano = True,
                .RozmiaryKategorii = raport2.RozmiaryKategorii
            }
            Dim wynikAnul = indeks.ZapiszRaportSkanowania(lok, raportAnulowany)
            Assert.True(wynikAnul.PominietoZPowoduAnulowania)

            Dim pozycje = indeks.PobierzOpracowania()
            Assert.Single(pozycje)
            Assert.Equal("sleza", pozycje(0).Nazwa)
        Finally
            GC.Collect()
            GC.WaitForPendingFinalizers()
            SQLiteConnection.ClearAllPools()
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Function

    <Fact>
    Public Async Function UszkodzenieBazyOdbudowujeIndeksBezUtratyLokalizacji() As Task
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim folderMap = Path.Combine(root, "Mapy")
            Dim folderKonf = Path.Combine(root, "KonfigBiblioteki")
            Dim folderIndeks = Path.Combine(root, "IndeksCache")
            Directory.CreateDirectory(folderMap)
            UtworzTestowyMbtiles(Path.Combine(folderMap, "sudety.mbtiles"), "16.0,50.2,16.5,50.5")

            Dim lok = New ZarzadcaLokalizacji().UtworzLokalizacje(folderMap)
            Dim indeks = New IndeksBiblioteki(folderKonf, folderIndeks)
            indeks.ZapiszLokalizacje({lok})

            Dim raport = Await New SkanerZasobowMap().SkanujAsync(New OpcjeSkanowaniaMap With {.SciezkiKorzeni = {folderMap}})
            indeks.ZapiszRaportSkanowania(lok, raport)

            ' Symulacja uszkodzenia pliku bazy danych.
            SQLiteConnection.ClearAllPools()
            File.WriteAllText(indeks.SciezkaBazy, "USZKODZONY_PLIK_SQLITE")

            indeks.ZapewnijBaze()
            Assert.Empty(indeks.PobierzOpracowania())

            ' Trwała lista lokalizacji nadal istnieje i pozwala na odbudowę indeksu.
            Dim wczytaneLok = indeks.WczytajLokalizacje()
            Assert.Single(wczytaneLok)
            Assert.Equal(lok.IdLokalizacji, wczytaneLok(0).IdLokalizacji)
        Finally
            GC.Collect()
            GC.WaitForPendingFinalizers()
            SQLiteConnection.ClearAllPools()
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Function

    <Fact>
    Public Async Function FiltrObwiedniIOdlaczenieDyskuDzialajaPrawidlowo() As Task
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim folderMap = Path.Combine(root, "Mapy")
            Dim folderKonf = Path.Combine(root, "KonfigBiblioteki")
            Dim folderIndeks = Path.Combine(root, "IndeksCache")
            Directory.CreateDirectory(folderMap)
            UtworzTestowyMbtiles(Path.Combine(folderMap, "sleza.mbtiles"), "16.6,50.8,16.8,50.9")
            UtworzTestowyMbtiles(Path.Combine(folderMap, "tatry.mbtiles"), "19.8,49.1,20.2,49.3")

            Dim lok = New ZarzadcaLokalizacji().UtworzLokalizacje(folderMap)
            Dim indeks = New IndeksBiblioteki(folderKonf, folderIndeks)
            Dim raport = Await New SkanerZasobowMap().SkanujAsync(New OpcjeSkanowaniaMap With {.SciezkiKorzeni = {folderMap}})
            indeks.ZapiszRaportSkanowania(lok, raport)

            Dim tylkoSleza = indeks.PobierzOpracowania(New ProstokatGeo(51.0, 50.7, 17.0, 16.5))
            Assert.Single(tylkoSleza)
            Assert.Equal("sleza", tylkoSleza(0).Nazwa)

            lok.Stan = StanLokalizacji.Odlaczona
            indeks.OznaczStanLokalizacji(lok)
            Dim wszystkie = indeks.PobierzOpracowania()
            Assert.Equal(2, wszystkie.Count)
            Assert.All(wszystkie, Sub(o) Assert.Equal(StanLokalizacji.Odlaczona, o.StanDostepnosci))
        Finally
            GC.Collect()
            GC.WaitForPendingFinalizers()
            SQLiteConnection.ClearAllPools()
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Function

End Class

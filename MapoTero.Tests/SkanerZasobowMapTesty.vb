'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

Public Class SkanerZasobowMapTesty

    Private Shared Function UtworzFolderTymczasowy() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_SkanerTest_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    Private Shared Sub ZapiszPlikORozmiarze(sciezka As String, bajty As Integer)
        Directory.CreateDirectory(Path.GetDirectoryName(sciezka))
        File.WriteAllBytes(sciezka, New Byte(bajty - 1) {})
    End Sub

    <Fact>
    Public Async Function SkanujAsync_TestRegresyjny3A_BezPodwojnegoLiczeniaZagniezdzonychKorzeni() As Task
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim folderSesji = Path.Combine(root, "Sleza")
            Directory.CreateDirectory(folderSesji)

            ' Zapis poprawnego conf.txt przez KonfiguracjaSesji.
            Dim conf = New KonfiguracjaSesji With {
                .Folder = folderSesji & Path.DirectorySeparatorChar,
                .RodzajMapy = "Ortofotomapa",
                .Numeracja = "NrWiersza_NrKolumny",
                .Format = "image/jpeg"
            }
            Dim sciezkaConf = Path.Combine(folderSesji, "conf.txt")
            conf.Zapisz(sciezkaConf, NarzedziaTekstu.KodowanieSystemowe())
            Dim rozmiarConf = New FileInfo(sciezkaConf).Length

            ' Cztery segmenty po 100 kB = 400 kB.
            ZapiszPlikORozmiarze(Path.Combine(folderSesji, "Sleza_01_01.jpg"), 100 * 1024)
            ZapiszPlikORozmiarze(Path.Combine(folderSesji, "Sleza_01_02.jpg"), 100 * 1024)
            ZapiszPlikORozmiarze(Path.Combine(folderSesji, "Sleza_02_01.jpg"), 100 * 1024)
            ZapiszPlikORozmiarze(Path.Combine(folderSesji, "Sleza_02_02.jpg"), 100 * 1024)

            ' Georeferencja jednego segmentu.
            Dim sciezkaJgw = Path.Combine(folderSesji, "Sleza_01_01.jgw")
            ZapiszPlikORozmiarze(sciezkaJgw, 128)

            ' Kafle pomocnicze 200 kB.
            ZapiszPlikORozmiarze(Path.Combine(folderSesji, "_kafle_wmts", "15", "10_20.png"), 200 * 1024)

            ' Gotowa mapa MBTiles 600 kB.
            ZapiszPlikORozmiarze(Path.Combine(root, "Sleza_gotowa.mbtiles"), 600 * 1024)

            ' Prywatny dokument użytkownika 50 kB.
            ZapiszPlikORozmiarze(Path.Combine(root, "opis_trasy.pdf.txt"), 50 * 1024)

            Dim skaner As New SkanerZasobowMap()
            Dim opcje As New OpcjeSkanowaniaMap With {
                .SciezkiKorzeni = {root, folderSesji}
            }

            Dim raport1 = Await skaner.SkanujAsync(opcje)
            Dim raport2 = Await skaner.SkanujAsync(opcje)

            Dim oczekiwaneDaneMapowe = CLng(1200) * 1024
            Dim oczekiwaneKonfigIGeo = rozmiarConf + 128L
            Dim oczekiwanePozostale = CLng(50) * 1024

            Assert.False(raport1.WynikCzesciowy)
            Assert.Equal(oczekiwaneDaneMapowe, raport1.RozmiarDanychMapowychBajty)
            Assert.Equal(oczekiwaneKonfigIGeo, raport1.RozmiarKonfiguracjiIGeoreferencjiBajty)
            Assert.Equal(oczekiwanePozostale, raport1.RozmiarPozostalychBajty)
            Assert.Single(raport1.Sesje)
            Assert.Equal(1, raport1.LiczbaGotowychMap)
            Assert.Equal(4, raport1.Sesje(0).LiczbaSegmentow)

            ' Powtórny skan musi dać identyczny wynik.
            Assert.Equal(raport1.RozmiarDanychMapowychBajty, raport2.RozmiarDanychMapowychBajty)
            Assert.Equal(raport1.RozmiarKonfiguracjiIGeoreferencjiBajty, raport2.RozmiarKonfiguracjiIGeoreferencjiBajty)
            Assert.Equal(raport1.RozmiarPozostalychBajty, raport2.RozmiarPozostalychBajty)
            Assert.Equal(raport1.Pliki.Count, raport2.Pliki.Count)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Function

    <Fact>
    Public Async Function SkanujAsync_PomijaNieistniejacyKorzenIRaportujeWynikCzesciowy() As Task
        Dim root = UtworzFolderTymczasowy()
        Try
            ZapiszPlikORozmiarze(Path.Combine(root, "test.mbtiles"), 4096)
            Dim nieistniejacy = Path.Combine(Path.GetTempPath(), "MapoTero_Nieistniejacy_" & Guid.NewGuid().ToString("N"))

            Dim skaner As New SkanerZasobowMap()
            Dim raport = Await skaner.SkanujAsync(New OpcjeSkanowaniaMap With {
                .SciezkiKorzeni = {nieistniejacy, root}
            })

            Assert.True(raport.WynikCzesciowy)
            Assert.Equal(1, raport.LiczbaPominietychFolderow)
            Assert.Equal(4096L, raport.RozmiarDanychMapowychBajty)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Function

    <Fact>
    Public Async Function SkanujAsync_ObslugujeAnulowanieTokenem() As Task
        Dim root = UtworzFolderTymczasowy()
        Try
            For i = 1 To 20
                ZapiszPlikORozmiarze(Path.Combine(root, $"plik_{i}.mbtiles"), 1024)
            Next

            Using cts As New CancellationTokenSource()
                cts.Cancel()
                Dim skaner As New SkanerZasobowMap()
                Await Assert.ThrowsAnyAsync(Of OperationCanceledException)(
                    Function() skaner.SkanujAsync(New OpcjeSkanowaniaMap With {.SciezkiKorzeni = {root}}, ct:=cts.Token))
            End Using
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Function

End Class

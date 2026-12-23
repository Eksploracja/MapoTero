'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.IO
Imports System.Linq
Imports MapoTero.Core
Imports Xunit

Public Class KolejkaPodstawyTesty

    Private Shared Function NowyFolder() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_KolejkaTesty_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    Private Shared Sub UsunFolder(sciezka As String)
        If Directory.Exists(sciezka) Then
            Try
                Directory.Delete(sciezka, recursive:=True)
            Catch
            End Try
        End If
    End Sub

    Private Shared Function UtworzPoprawneZadanie() As DefinicjaZadaniaKolejki
        Dim z As New DefinicjaZadaniaKolejki With {
            .Nazwa = "Góry Sowie – Ortofotomapa",
            .RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj,
            .FolderSesji = "D:\Sesje\GorySowie"
        }
        z.Obszar = New ParametryObszaruKolejki With {
            .KodEpsg = 2180,
            .XDol = 300000,
            .XGora = 302000,
            .YLewy = 320000,
            .YPrawy = 322000,
            .PikselMetry = 0.25,
            .BokSegmentuPiksele = 2000
        }
        z.Warstwy.Add(New WarstwaZadaniaKolejki With {
            .Zbior = "Ortofotomapa",
            .Nazwa = "Ortofotomapa standardowa",
            .Adres = "https://example.invalid/wms",
            .Krycie = 100
        })
        z.Eksport = New ParametryEksportuKolejki With {
            .Rodzaj = RodzajEksportu.MBTiles,
            .TrybWykonania = RodzajWykonaniaEksportu.Standardowy,
            .NazwaMapy = "Góry Sowie",
            .PlikDocelowy = "D:\Mapy\Gory_Sowie.mbtiles",
            .PoziomMin = 11,
            .PoziomMax = 16,
            .JakoscJpeg = 90,
            .PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
        }
        Return z
    End Function

    <Fact>
    Public Sub WymianaPlikowMapy_TylkoNowePliki_ChroniIstniejacyPlikIKonfliktPakietu()
        Dim folder = NowyFolder()
        Try
            Dim roboczy = Path.Combine(folder, "roboczy")
            Dim kopie = Path.Combine(folder, "kopie")
            Directory.CreateDirectory(roboczy)

            Dim plik1 = Path.Combine(roboczy, "mapa.tif")
            Dim plik2 = Path.Combine(roboczy, "mapa.prj")
            File.WriteAllText(plik1, "nowy tif")
            File.WriteAllText(plik2, "nowy prj")

            Dim docelowy2 = Path.Combine(folder, "mapa.prj")
            File.WriteAllText(docelowy2, "stary prj")

            Assert.Throws(Of WyjatekKonfliktuWyniku)(
                Sub() WymianaPlikowMapy.Zatwierdz({plik1, plik2}, folder, kopie, polityka:=PolitykaZapisuWyniku.TylkoNowePliki))

            Assert.False(File.Exists(Path.Combine(folder, "mapa.tif")))
            Assert.Equal("stary prj", File.ReadAllText(docelowy2))
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    ''' <summary>Wspólny .prj zostaje też wtedy, gdy zatwierdzanie drugiego arkusza się nie powiedzie.</summary>
    <Theory>
    <InlineData(False)>
    <InlineData(True)>
    Public Sub WymianaPlikowMapy_TylkoNowePliki_DopuszczaTylkoTakiSamPrj(konfliktMapy As Boolean)
        Dim folder = NowyFolder()
        Try
            Dim roboczy = Path.Combine(folder, "roboczy")
            Directory.CreateDirectory(roboczy)
            Dim pliki = {"mapa.png", "mapa.prj", "mapa.pngw"}.Select(Function(n) Path.Combine(roboczy, n)).ToArray()
            For Each p In pliki
                File.WriteAllText(p, "treść")
            Next
            Dim prj = Path.Combine(folder, "mapa.prj")
            File.WriteAllText(prj, "treść")
            If konfliktMapy Then File.WriteAllText(Path.Combine(folder, "mapa.pngw"), "treść")
            Dim zatwierdz = Sub() WymianaPlikowMapy.Zatwierdz(pliki, folder, Path.Combine(folder, "kopie"), polityka:=PolitykaZapisuWyniku.TylkoNowePliki)
            If konfliktMapy Then
                Assert.Throws(Of WyjatekKonfliktuWyniku)(zatwierdz)
            Else
                zatwierdz()
            End If
            Assert.Equal(Not konfliktMapy, File.Exists(Path.Combine(folder, "mapa.png")))
            Assert.Equal("treść", File.ReadAllText(prj))
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub WymianaPlikowMapy_TylkoNowePliki_NieUsuwaPlikowZDodatkowaListaUsuwanych()
        Dim folder = NowyFolder()
        Try
            Dim roboczy = Path.Combine(folder, "roboczy")
            Dim kopie = Path.Combine(folder, "kopie")
            Directory.CreateDirectory(roboczy)

            Dim plik = Path.Combine(roboczy, "nowa.mbtiles")
            File.WriteAllText(plik, "nowe dane")
            Dim staryTom = Path.Combine(folder, "stary_tom.kmz")
            File.WriteAllText(staryTom, "stary tom")

            Assert.Throws(Of WyjatekKonfliktuWyniku)(
                Sub() WymianaPlikowMapy.Zatwierdz({plik}, folder, kopie, usuwane:={staryTom}, polityka:=PolitykaZapisuWyniku.TylkoNowePliki))

            Assert.True(File.Exists(staryTom))
            Assert.False(File.Exists(Path.Combine(folder, "nowa.mbtiles")))
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub WymianaPlikowMapy_TylkoNowePliki_ZapisujePoprawnieGdyBrakKonfliktu()
        Dim folder = NowyFolder()
        Try
            Dim roboczy = Path.Combine(folder, "roboczy")
            Dim kopie = Path.Combine(folder, "kopie")
            Directory.CreateDirectory(roboczy)

            Dim plik = Path.Combine(roboczy, "mapa.mbtiles")
            File.WriteAllText(plik, "kafle")

            WymianaPlikowMapy.Zatwierdz({plik}, folder, kopie, polityka:=PolitykaZapisuWyniku.TylkoNowePliki)

            Assert.Equal("kafle", File.ReadAllText(Path.Combine(folder, "mapa.mbtiles")))
            Assert.False(File.Exists(plik))
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub BlokadyZasobow_RozpoznajeBrakFolderuZajetoscINiedostepnyWolumin()
        Dim folder = NowyFolder()
        Try
            Dim nieistniejacy = Path.Combine(folder, "brak")
            Dim wynikBraku = BlokadyZasobow.SprobujUzyskacSzczegolowo(nieistniejacy, TrybBlokadyZasobu.Wylaczny)
            Assert.False(wynikBraku.CzySukces)
            Assert.Equal(StanUzyskaniaBlokady.BrakFolderu, wynikBraku.Stan)

            Using pierwsza = BlokadyZasobow.SprobujUzyskacSzczegolowo(folder, TrybBlokadyZasobu.Wylaczny)
                Assert.True(pierwsza.CzySukces)
                Assert.Equal(StanUzyskaniaBlokady.Uzyskano, pierwsza.Stan)

                Dim druga = BlokadyZasobow.SprobujUzyskacSzczegolowo(folder, TrybBlokadyZasobu.Wylaczny)
                Assert.False(druga.CzySukces)
                Assert.Equal(StanUzyskaniaBlokady.ZasobZajety, druga.Stan)
            End Using

            Dim wolnaLitera = Enumerable.Range(Asc("D"c), 23) _
                .Select(Function(kod) Chr(kod) & ":\") _
                .FirstOrDefault(Function(d) Not Directory.Exists(d))
            If wolnaLitera IsNot Nothing Then
                Dim wynikWoluminu = BlokadyZasobow.SprobujUzyskacSzczegolowo(Path.Combine(wolnaLitera, "Mapy"), TrybBlokadyZasobu.Wylaczny)
                Assert.Equal(StanUzyskaniaBlokady.NiedostepnyWolumin, wynikWoluminu.Stan)
            End If
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub BlokadyZasobow_SprobujUzyskacWiele_ZwalniaPobraneGdyDrugiZasobNieIstnieje()
        Dim folder = NowyFolder()
        Try
            Dim folderA = Path.Combine(folder, "A")
            Dim folderB = Path.Combine(folder, "B_brak")
            Directory.CreateDirectory(folderA)

            Dim wynik = BlokadyZasobow.SprobujUzyskacWiele({
                (folderA, TrybBlokadyZasobu.Wspoldzielony),
                (folderA, TrybBlokadyZasobu.Wylaczny),
                (folderB, TrybBlokadyZasobu.Wylaczny)
            })

            Assert.False(wynik.CzySukces)
            Assert.Equal(StanUzyskaniaBlokady.BrakFolderu, wynik.Stan)

            ' Blokada na folderA musi zostać zwolniona po niepowodzeniu na folderB.
            Using ponowna = BlokadyZasobow.SprobujUzyskacSzczegolowo(folderA, TrybBlokadyZasobu.Wylaczny)
                Assert.True(ponowna.CzySukces)
            End Using
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub DefinicjaZadaniaKolejki_KopiaIJsonSaNiezalezneOdPozniejszychZmian()
        Dim oryginal = UtworzPoprawneZadanie()
        oryginal.Eksport.Korekcja.Wlaczona = True
        oryginal.Eksport.Korekcja.Gamma = 1.25

        Dim kopia = oryginal.Kopia()
        Dim json = oryginal.DoJson()
        Dim zJson = DefinicjaZadaniaKolejki.ZJson(json)

        ' Symulacja zmiany ustawień w Form1 po dodaniu zadania do kolejki.
        oryginal.Obszar.KodEpsg = 2177
        oryginal.Obszar.PikselMetry = 1.0
        oryginal.Warstwy(0).Nazwa = "LiDAR"
        oryginal.Warstwy.Add(New WarstwaZadaniaKolejki With {.Nazwa = "Dodatkowa"})
        oryginal.Eksport.JakoscJpeg = 60
        oryginal.Eksport.Korekcja.Gamma = 0.8
        oryginal.FolderSesji = "D:\Sesje\Inna"

        Assert.Equal(2180, kopia.Obszar.KodEpsg)
        Assert.Equal(0.25, kopia.Obszar.PikselMetry)
        Assert.Single(kopia.Warstwy)
        Assert.Equal("Ortofotomapa standardowa", kopia.Warstwy(0).Nazwa)
        Assert.Equal(90, kopia.Eksport.JakoscJpeg)
        Assert.Equal(1.25, kopia.Eksport.Korekcja.Gamma)
        Assert.Equal("D:\Sesje\GorySowie", kopia.FolderSesji)

        Assert.Equal(2180, zJson.Obszar.KodEpsg)
        Assert.Equal("Ortofotomapa standardowa", zJson.Warstwy(0).Nazwa)
        Assert.Equal(90, zJson.Eksport.JakoscJpeg)
        Assert.Equal(1.25, zJson.Eksport.Korekcja.Gamma)
    End Sub

    <Fact>
    Public Sub WalidacjaZadaniaKolejki_OdrzucaNieobslugiwaneOpcjeWPierwszymWydaniu()
        Dim zadanie = UtworzPoprawneZadanie()
        Assert.True(WalidacjaZadaniaKolejki.Waliduj(zadanie, tylkoWydaniePierwsze:=True).CzyPoprawne)

        zadanie.Pobieranie.Odswiez = True
        zadanie.Eksport.Rodzaj = RodzajEksportu.GeoTiff
        zadanie.Eksport.PolitykaZapisu = PolitykaZapisuWyniku.ZastapIstniejace

        Dim wynikV1 = WalidacjaZadaniaKolejki.Waliduj(zadanie, tylkoWydaniePierwsze:=True)
        Assert.False(wynikV1.CzyPoprawne)
        Assert.Equal(3, wynikV1.Bledy.Count)

        Dim wynikV2 = WalidacjaZadaniaKolejki.Waliduj(zadanie, tylkoWydaniePierwsze:=False)
        Assert.True(wynikV2.CzyPoprawne)
    End Sub

    <Fact>
    Public Sub OpisOperacji_KazdaOperacjaMaPolskaNazwe()
        For Each rodzaj In [Enum].GetValues(Of RodzajOperacjiKolejki)()
            Dim opis = RegulyStanuKolejki.OpisOperacji(rodzaj)
            Assert.NotEqual(rodzaj.ToString(), opis)
            Assert.Contains(" ", opis)
        Next
        Assert.Equal("Pobierz i wyeksportuj", RegulyStanuKolejki.OpisOperacji(RodzajOperacjiKolejki.PobierzIEksportuj))
    End Sub

    ''' <summary>Dawniej okno pokazywało „Kolejka gotowa.” także po samych błędach.</summary>
    <Fact>
    Public Sub OpisSpoczynku_BledyMajaPierwszenstwoPrzedPowodzeniem()
        Assert.Equal("Kolejka jest pusta.", RegulyStanuKolejki.OpisSpoczynku({}))
        Assert.Equal("Kolejka jest pusta.", RegulyStanuKolejki.OpisSpoczynku(Nothing))
        Assert.StartsWith("Zadania z błędem lub do decyzji: 2.", RegulyStanuKolejki.OpisSpoczynku(
            {StanZadaniaKolejki.Gotowe, StanZadaniaKolejki.Blad, StanZadaniaKolejki.WymagaDecyzji, StanZadaniaKolejki.Oczekuje}))
        Assert.Equal("Zadania czekające na uruchomienie: 1.", RegulyStanuKolejki.OpisSpoczynku(
            {StanZadaniaKolejki.Oczekuje, StanZadaniaKolejki.Wstrzymane, StanZadaniaKolejki.Gotowe}))
        Assert.Equal("Zadania wstrzymane: 1.", RegulyStanuKolejki.OpisSpoczynku({StanZadaniaKolejki.Wstrzymane, StanZadaniaKolejki.Gotowe}))
        Assert.Equal("Wszystkie zadania są zakończone.", RegulyStanuKolejki.OpisSpoczynku(
            {StanZadaniaKolejki.Gotowe, StanZadaniaKolejki.GotoweZOstrzezeniem, StanZadaniaKolejki.Anulowane}))
        Assert.Contains("inna uruchomiona kopia", RegulyStanuKolejki.OpisSpoczynku({StanZadaniaKolejki.Pobieranie, StanZadaniaKolejki.Blad}))
    End Sub

    <Fact>
    Public Sub RegulyStanuKolejki_PoRestarcieNieZwracajaStanuAktywnego()
        Assert.Equal(StanZadaniaKolejki.Wstrzymane, RegulyStanuKolejki.StanPoRestarcie(StanZadaniaKolejki.Pobieranie))
        Assert.Equal(StanZadaniaKolejki.Wstrzymane, RegulyStanuKolejki.StanPoRestarcie(StanZadaniaKolejki.Eksport))
        Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, RegulyStanuKolejki.StanPoRestarcie(StanZadaniaKolejki.Zatwierdzanie))
        Assert.Equal(StanZadaniaKolejki.Oczekuje, RegulyStanuKolejki.StanPoRestarcie(StanZadaniaKolejki.Oczekuje))
        Assert.True(RegulyStanuKolejki.CzyMoznaPrzejsc(StanZadaniaKolejki.Oczekuje, StanZadaniaKolejki.Sprawdzanie))
        Assert.False(RegulyStanuKolejki.CzyMoznaPrzejsc(StanZadaniaKolejki.Gotowe, StanZadaniaKolejki.Oczekuje))
    End Sub

End Class

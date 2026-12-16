'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Data.SQLite
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

Public Class SerieMapTesty

    Private Shared Function NowyFolder() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_SerieTesty_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    Private Shared Sub UsunFolder(sciezka As String)
        If Not Directory.Exists(sciezka) Then Return
        Try
            Directory.Delete(sciezka, recursive:=True)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            SQLiteConnection.ClearAllPools()
            GC.Collect()
            GC.WaitForPendingFinalizers()
            Try
                Directory.Delete(sciezka, recursive:=True)
            Catch
            End Try
        End Try
    End Sub

    Private Shared Sub UtworzSesje2x2(folderSesji As String, kolor As Color)
        Directory.CreateDirectory(folderSesji)
        For w = 1 To 2
            For k = 1 To 2
                Using bmp As New Bitmap(256, 256, PixelFormat.Format24bppRgb)
                    Using g = Graphics.FromImage(bmp)
                        g.Clear(kolor)
                    End Using
                    bmp.Save(Path.Combine(folderSesji, $"_{w:D2}_{k:D2}.jpg"), ImageFormat.Jpeg)
                End Using
            Next
        Next
    End Sub

    Private Shared Function PrzykladowyObszar(nazwa As String) As PozycjaObszaruSerii
        Return New PozycjaObszaruSerii With {
            .Nazwa = nazwa,
            .Obszar = New ParametryObszaruKolejki With {
                .KodEpsg = 2180,
                .XDol = 487000,
                .XGora = 487512,
                .YLewy = 637000,
                .YPrawy = 637512,
                .PikselMetry = 1.0,
                .BokSegmentuPiksele = 256,
                .NumeracjaTekst = "y_x"
            }
        }
    End Function

    Private Shared Function PrzykladowyStyl(nazwa As String, piksel As Double, rodzaj As RodzajEksportu) As PozycjaStyluSerii
        Dim s As New PozycjaStyluSerii With {
            .Nazwa = nazwa,
            .SkalaOpis = $"{piksel:0.##}m",
            .PikselMetry = piksel
        }
        s.Warstwy.Add(New WarstwaZadaniaKolejki With {
            .Zbior = "Orto",
            .Nazwa = nazwa,
            .Adres = "https://example.invalid/wms",
            .Krycie = 100
        })
        s.Eksport.Rodzaj = rodzaj
        s.Eksport.PoziomMin = 15
        s.Eksport.PoziomMax = 16
        Return s
    End Function

    <Fact>
    Public Sub PlanSeriiMap_BudujWieleStylowDlaObszaru_TworzyOsobneSesjeIKopieGeometrii()
        Dim folder = NowyFolder()
        Try
            Dim obszar = PrzykladowyObszar("Góry Sowie")
            Dim s1 = PrzykladowyStyl("Ortofotomapa", 0.5, RodzajEksportu.MBTiles)
            Dim s2 = PrzykladowyStyl("LiDAR", 1.0, RodzajEksportu.GeoTiff)

            Dim zadania = PlanSeriiMap.BudujWieleStylowDlaObszaru(
                obszar,
                {s1, s2},
                Path.Combine(folder, "sesje"),
                Path.Combine(folder, "wyniki"))

            ' Późniejsza mutacja źródła nie może zmienić utworzonych zadań.
            obszar.Obszar.XDol = 999999
            s1.Warstwy(0).Nazwa = "Zmieniona"

            Assert.Equal(2, zadania.Count)
            Assert.NotEqual(zadania(0).FolderSesji, zadania(1).FolderSesji)
            Assert.EndsWith(".mbtiles", zadania(0).Eksport.PlikDocelowy, StringComparison.OrdinalIgnoreCase)
            Assert.EndsWith(".tif", zadania(1).Eksport.PlikDocelowy, StringComparison.OrdinalIgnoreCase)
            Assert.Equal(487000, zadania(0).Obszar.XDol)
            Assert.Equal("Ortofotomapa", zadania(0).Warstwy(0).Nazwa)
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub PlanSeriiMap_BudujJedenStylDlaWieluObszarow_RozwiazujeKolizjeNazw()
        Dim folder = NowyFolder()
        Try
            Dim styl = PrzykladowyStyl("Turystyczna", 1.0, RodzajEksportu.MBTiles)
            Dim zadania = PlanSeriiMap.BudujJedenStylDlaWieluObszarow(
                styl,
                {PrzykladowyObszar("Ślęża"), PrzykladowyObszar("Ślęża")},
                Path.Combine(folder, "sesje"),
                Path.Combine(folder, "wyniki"))

            Assert.Equal(2, zadania.Count)
            Assert.NotEqual(zadania(0).Eksport.PlikDocelowy, zadania(1).Eksport.PlikDocelowy)
            Assert.Contains("_02.mbtiles", zadania(1).Eksport.PlikDocelowy, StringComparison.OrdinalIgnoreCase)
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub ZaleznosciZadan_WykrywaCykleIBlokujePrzesunieciePrzedRodzica()
        Dim z1 As New DefinicjaZadaniaKolejki With {.Id = "1", .Nazwa = "Pobieranie"}
        Dim z2 As New DefinicjaZadaniaKolejki With {.Id = "2", .Nazwa = "Eksport MBTiles", .IdZadaniaNadrzednego = "1"}
        Dim z3 As New DefinicjaZadaniaKolejki With {.Id = "3", .Nazwa = "Eksport GeoTIFF", .IdZadaniaNadrzednego = "1"}

        Assert.True(ZaleznosciZadan.CzyTworzyCykl({z1, z2, z3}, "1", "2"))
        Assert.False(ZaleznosciZadan.CzyTworzyCykl({z1, z2, z3}, "3", "1"))

        Dim lista As New List(Of DefinicjaZadaniaKolejki) From {z1, z2, z3}
        Assert.False(ZaleznosciZadan.CzyMoznaPrzesunac(lista, "2", 0))
        Assert.False(ZaleznosciZadan.CzyMoznaPrzesunac(lista, "1", 1))
        Assert.True(ZaleznosciZadan.CzyMoznaPrzesunac(lista, "3", 1))
    End Sub

    <Fact>
    Public Async Function WykonawcaKolejki_JednoPobranieWieleFormatow_WykonujeNiezalezneEksporty() As Task
        Dim folder = NowyFolder()
        Try
            Dim sesja = Path.Combine(folder, "sesja_wspolna")
            Dim folderWyniku = Path.Combine(folder, "wynik")
            Directory.CreateDirectory(folderWyniku)

            Dim obszar = PrzykladowyObszar("Kalenica")
            Dim styl = PrzykladowyStyl("Orto", 1.0, RodzajEksportu.MBTiles)
            Dim fmtMbtiles As New ParametryEksportuKolejki With {
                .Rodzaj = RodzajEksportu.MBTiles,
                .PoziomMin = 15,
                .PoziomMax = 16,
                .JakoscJpeg = 85
            }
            Dim fmtGeoTiff As New ParametryEksportuKolejki With {
                .Rodzaj = RodzajEksportu.GeoTiff
            }

            Dim zadania = PlanSeriiMap.BudujJednoPobranieWieleFormatow(
                obszar, styl, {fmtMbtiles, fmtGeoTiff}, sesja, folderWyniku)

            ' Symulujemy kolizję na pierwszym eksporcie (MBTiles) – drugi (GeoTiff) ma się mimo to wykonać.
            File.WriteAllText(zadania(1).Eksport.PlikDocelowy, "istniejacy")

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            For Each z In zadania
                magazyn.Dodaj(z)
            Next

            Dim licznikPobran = 0
            Dim wykonawca As New WykonawcaKolejki(
                magazyn,
                wykonajPobieranie:=Function(def, postep, ct)
                                       licznikPobran += 1
                                       UtworzSesje2x2(def.FolderSesji, Color.DarkSlateBlue)
                                       Return Task.FromResult(New WynikPobierania With {.Wszystkie = 4})
                                   End Function)

            Dim podsumowanie = Await wykonawca.UruchomAsync()
            Assert.Equal(1, licznikPobran)
            Assert.Equal(2, podsumowanie.Gotowe) ' Pobieranie + GeoTiff
            Assert.Equal(1, podsumowanie.WymagajaDecyzji) ' Kolizja MBTiles
            Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(zadania(0).Id).Stan)
            Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, magazyn.Pobierz(zadania(1).Id).Stan)
            Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(zadania(2).Id).Stan)
            Assert.True(File.Exists(zadania(2).Eksport.PlikDocelowy))
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Async Function WykonawcaKolejki_BladPobieraniaBlokujeZalezneEksportyStanemWymagaDecyzji() As Task
        Dim folder = NowyFolder()
        Try
            Dim obszar = PrzykladowyObszar("Radunia")
            Dim styl = PrzykladowyStyl("Orto", 1.0, RodzajEksportu.MBTiles)
            Dim zadania = PlanSeriiMap.BudujJednoPobranieWieleFormatow(
                obszar,
                styl,
                {New ParametryEksportuKolejki With {.Rodzaj = RodzajEksportu.MBTiles, .PoziomMin = 15, .PoziomMax = 16}},
                Path.Combine(folder, "sesja"),
                Path.Combine(folder, "wynik"))

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            For Each z In zadania
                magazyn.Dodaj(z)
            Next

            Dim wykonawca As New WykonawcaKolejki(
                magazyn,
                wykonajPobieranie:=Function(def, postep, ct)
                                       Return Task.FromResult(New WynikPobierania With {.Wszystkie = 4, .Nieudane = 2, .PierwszyBlad = "HTTP 503"})
                                   End Function)

            Dim podsumowanie = Await wykonawca.UruchomAsync()
            Assert.Equal(1, podsumowanie.Bledy)
            Assert.Equal(1, podsumowanie.WymagajaDecyzji)
            Assert.Equal(StanZadaniaKolejki.Blad, magazyn.Pobierz(zadania(0).Id).Stan)
            Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, magazyn.Pobierz(zadania(1).Id).Stan)
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Async Function WykonawcaKolejki_WieloskalowyMbtiles_TworzyPoprawnyPlikIChroniPrzedNadpisaniem() As Task
        Dim folder = NowyFolder()
        Try
            Dim sesja15 = Path.Combine(folder, "skala15")
            Dim sesja16 = Path.Combine(folder, "skala16")
            UtworzSesje2x2(sesja15, Color.DarkRed)
            UtworzSesje2x2(sesja16, Color.DarkGreen)

            Dim plikWyniku = Path.Combine(folder, "wynik", "wieloskalowy.mbtiles")
            Dim zad As New DefinicjaZadaniaKolejki With {
                .Nazwa = "Wieloskalowy MBTiles",
                .RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje,
                .FolderSesji = sesja16
            }
            zad.Obszar = PrzykladowyObszar("Sowa").Obszar
            zad.Eksport = New ParametryEksportuKolejki With {
                .Rodzaj = RodzajEksportu.MBTiles,
                .TrybWykonania = RodzajWykonaniaEksportu.KompilacjaMbtiles,
                .NazwaMapy = "Wieloskalowa Sowa",
                .PlikDocelowy = plikWyniku,
                .PoziomMin = 15,
                .PoziomMax = 16,
                .PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
            }
            zad.StopnieSkali.Add(New StopienSkaliKolejki With {
                .NazwaStopnia = "Przegląd",
                .FolderSesji = sesja15,
                .PikselMetry = 1.0,
                .PoziomMin = 15,
                .PoziomMax = 15
            })
            zad.StopnieSkali.Add(New StopienSkaliKolejki With {
                .NazwaStopnia = "Szczegół",
                .FolderSesji = sesja16,
                .PikselMetry = 1.0,
                .PoziomMin = 16,
                .PoziomMax = 16
            })

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            magazyn.Dodaj(zad)

            Dim wykonawca As New WykonawcaKolejki(magazyn)
            Dim podsumowanie = Await wykonawca.UruchomAsync()

            Assert.Equal(1, podsumowanie.Gotowe)
            Assert.True(File.Exists(plikWyniku))
            Dim info As New CzytnikMbtiles(plikWyniku)
            Assert.Contains(15, info.Poziomy)
            Assert.Contains(16, info.Poziomy)

            ' Ponowne dodanie na tę samą ścieżkę nie może nadpisać pliku.
            Dim zad2 = zad.Kopia()
            zad2.Id = Guid.NewGuid().ToString("N")
            zad2.Stan = StanZadaniaKolejki.Oczekuje
            magazyn.Dodaj(zad2)
            Dim podsumowanie2 = Await wykonawca.UruchomAsync()
            Assert.Equal(1, podsumowanie2.WymagajaDecyzji)
            Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, magazyn.Pobierz(zad2.Id).Stan)
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Sub PrzygotowanieZadania_WieloskalowyJnx_BudujeZrodlaPoziomow()
        Dim zad As New DefinicjaZadaniaKolejki With {
            .Nazwa = "Wieloskalowy JNX",
            .RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje,
            .FolderSesji = "D:\Sesje\S16"
        }
        zad.Obszar = PrzykladowyObszar("Sowa").Obszar
        zad.Eksport = New ParametryEksportuKolejki With {
            .Rodzaj = RodzajEksportu.Jnx,
            .TrybWykonania = RodzajWykonaniaEksportu.WieloskalowyZeZrodelPoziomow,
            .PlikDocelowy = "D:\Mapy\sowa.jnx",
            .PoziomMin = 14,
            .PoziomMax = 16
        }
        zad.StopnieSkali.Add(New StopienSkaliKolejki With {.FolderSesji = "D:\Sesje\S14", .PikselMetry = 2.0, .PoziomMin = 14, .PoziomMax = 14})
        zad.StopnieSkali.Add(New StopienSkaliKolejki With {.FolderSesji = "D:\Sesje\S16", .PikselMetry = 0.5, .PoziomMin = 15, .PoziomMax = 16})

        Dim eksport = PrzygotowanieZadania.UtworzZadanieEksportu(zad)
        Assert.Equal(2, eksport.ZrodlaPoziomow.Count)
        Assert.Equal(14, eksport.ZrodlaPoziomow(0).PoziomMin)
        Assert.Equal(16, eksport.ZrodlaPoziomow(1).PoziomMax)
    End Sub

    <Fact>
    Public Sub ZapisanaSeriaMap_ZapisujeIOdczytujeBezDanychLokalnychINadpisywania()
        Dim folder = NowyFolder()
        Try
            Dim styl = PrzykladowyStyl("Eksploracja", 0.5, RodzajEksportu.MBTiles)
            styl.Eksport.PlikDocelowy = "C:\Stare\lokalne.mbtiles"
            styl.Eksport.PolitykaZapisu = PolitykaZapisuWyniku.ZastapIstniejace

            Dim seria As New ZapisanaSeriaMap With {
                .Nazwa = "Eksploracja historyczna",
                .TrybSerii = "WieleStylow",
                .Style = New List(Of PozycjaStyluSerii) From {styl}
            }
            Dim plik = Path.Combine(folder, "eksploracja" & ZapisanaSeriaMap.RozszerzeniePliku)
            seria.ZapiszDoPliku(plik)

            Dim odczyt = ZapisanaSeriaMap.WczytajZPliku(plik)
            Assert.Equal("Eksploracja historyczna", odczyt.Nazwa)
            Assert.Single(odczyt.Style)
            Assert.Equal("", odczyt.Style(0).Eksport.PlikDocelowy)
            Assert.Equal(PolitykaZapisuWyniku.TylkoNowePliki, odczyt.Style(0).Eksport.PolitykaZapisu)
        Finally
            UsunFolder(folder)
        End Try
    End Sub

End Class

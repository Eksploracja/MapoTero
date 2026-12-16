'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

''' <summary>Testy regresyjne dla poprawek wykrytych podczas audytu zmian z 2026-12-15.</summary>
Public Class AudytPoprawkiTesty

    <Fact>
    Public Sub TaSamaSiatka_ZgodnoscWstecznaBezIdentyfikatoraPlanu()
        Dim nowa As New KonfiguracjaSesji With {
            .XDol = "487000", .XGora = "488000", .YLewy = "637000", .YPrawy = "638000",
            .BokSegmentuPx = "1000", .RozmiarPiksela = "1", .UkladEpsg = 2180,
            .RodzajMapy = "Orto", .LiczbaWarstw = 1, .IdentyfikatorPlanu = "abc123"
        }
        nowa.Warstwy(0) = "Raster"
        Dim stara As New KonfiguracjaSesji With {
            .XDol = "487000", .XGora = "488000", .YLewy = "637000", .YPrawy = "638000",
            .BokSegmentuPx = "1000", .RozmiarPiksela = "1", .UkladEpsg = 2180,
            .RodzajMapy = "Orto", .LiczbaWarstw = 1, .IdentyfikatorPlanu = ""
        }
        stara.Warstwy(0) = "Raster"

        Assert.True(nowa.TaSamaSiatka(stara))
        Assert.True(stara.TaSamaSiatka(nowa))

        stara.IdentyfikatorPlanu = "inny_hash"
        Assert.False(nowa.TaSamaSiatka(stara))
    End Sub

    <Fact>
    Public Sub SzkicObszaru_ZdegenerowanyTrojkatJestNiepoprawny()
        Dim s As New SzkicObszaru(TypSzkicuObszaru.Wielobok)
        s.DodajPunkt(New PunktGeo(52.0, 20.0))
        s.DodajPunkt(New PunktGeo(52.1, 20.1))
        s.DodajPunkt(New PunktGeo(52.2, 20.2)) ' współliniowe
        Assert.True(s.Zakoncz())
        Assert.Equal(StanSzkicuObszaru.Niepoprawny, s.Stan)
    End Sub

    <Fact>
    Public Sub GeometriaSesji_ZJsonOdrzucaNiepoprawnyPromienIWspolrzedne()
        Dim zlyPromien = "{""wersja"":1,""rodzaj"":""Kolo"",""ukladEpsg"":4326,""srodekWgs84"":[52.0,20.0],""promienMetry"":-10}"
        Assert.Throws(Of InvalidDataException)(Sub() GeometriaSesji.ZJson(zlyPromien))

        Dim zleWsp = "{""wersja"":1,""rodzaj"":""Kolo"",""ukladEpsg"":4326,""srodekWgs84"":[120.0,20.0],""promienMetry"":500}"
        Assert.Throws(Of InvalidDataException)(Sub() GeometriaSesji.ZJson(zleWsp))
    End Sub

    <Fact>
    Public Async Function DiagnostykaWarstwy_Wgs84UzywaStopniIObslugujeBom() As Task
        Dim otrzymanyUrl As String = ""
        Dim xmlException = ChrW(&HFEFF) & "<?xml version=""1.0""?><ServiceExceptionReport><ServiceException>Invalid layer</ServiceException></ServiceExceptionReport>"
        Dim klient As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct)
                If url.Contains("GetMap", StringComparison.OrdinalIgnoreCase) Then
                    otrzymanyUrl = url
                    Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {
                        .KodHttp = 200, .ContentType = "text/xml", .Bajty = Encoding.UTF8.GetBytes(xmlException)})
                End If
                Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = 404})
            End Function

        Dim par As New ParametryDiagnostykiWarstwy With {
            .NazwaWarstwy = "test",
            .Plik = New PlikWarstw With {.Adres = "https://example.test/wms?SERVICE=WMS&VERSION=1.3.0", .Typ = TypUslugiMapowej.Wms},
            .Uklad = UkladWspolrzednych.WGS84,
            .PunktTestowy = New PunktXY(52.0, 20.0),
            .RozmiarPiksela = 0.00005
        }
        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(par, CancellationToken.None, klient)

        Assert.Contains("BBOX=", otrzymanyUrl, StringComparison.OrdinalIgnoreCase)
        ' 0.00005 * 128 = 0.0064 stopnia — nie 12.8 stopnia jak przy Math.Max(0.1, ...)
        Assert.Contains("51.9936", otrzymanyUrl)
        Assert.Contains("Invalid layer", wynik.Komunikat)
    End Function

    <Fact>
    Public Sub NazwyWynikowSerii_ChroniPrzedZarezerwowanymiNazwamiWindows()
        Assert.NotEqual("CON", NazwyWynikowSerii.BezpiecznaNazwa("CON"), StringComparer.OrdinalIgnoreCase)
        Assert.NotEqual("NUL", NazwyWynikowSerii.BezpiecznaNazwa("nul"), StringComparer.OrdinalIgnoreCase)
        Assert.NotEqual("COM1", NazwyWynikowSerii.BezpiecznaNazwa("COM1"), StringComparer.OrdinalIgnoreCase)
        Assert.True(NazwyWynikowSerii.BezpiecznaNazwa(New String("A"c, 200)).Length <= 80)
    End Sub

    <Fact>
    Public Sub RaportKolejki_PobierzSegmentyNiePokazujePlikuEksportu()
        Dim z As New DefinicjaZadaniaKolejki With {
            .Nazwa = "Samo pobieranie",
            .RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty,
            .Stan = StanZadaniaKolejki.Gotowe
        }
        z.Eksport.PlikDocelowy = "C:\Mapy\nieistniejacy.mbtiles"
        Dim raport = GeneratorRaportuKolejki.Zbuduj({z}, New Dictionary(Of String, Long)(), TimeSpan.FromSeconds(2))
        Assert.Single(raport.Pozycje)
        Assert.Equal("", raport.Pozycje(0).NazwaPlikuWyniku)
    End Sub

    <Fact>
    Public Async Function WykonawcaKolejki_PoBledzieBlokadyNieZostajeZablokowany() As Task
        Dim kat = Path.Combine(Path.GetTempPath(), "MapoTero_Test_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(kat)
        Try
            Dim magazyn As New MagazynKolejki(Path.Combine(kat, "kolejka.sqlite"))
            Dim wykonawca As New WykonawcaKolejki(magazyn)

            Using obcaBlokada = BlokadyZasobow.SprobujUzyskacSzczegolowo(kat, TrybBlokadyZasobu.Wylaczny)
                Assert.True(obcaBlokada.CzySukces)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() wykonawca.UruchomAsync())
            End Using

            ' Po zwolnieniu obcej blokady wykonawca musi dać się uruchomić ponownie (nie może zostać _pracuje = True).
            Assert.False(wykonawca.CzyPracuje)
            Dim podsumowanie = Await wykonawca.UruchomAsync()
            Assert.Equal(0, podsumowanie.WykonaneZadania)
            Assert.False(wykonawca.CzyPracuje)
        Finally
            Try
                Directory.Delete(kat, recursive:=True)
            Catch
            End Try
        End Try
    End Function

    <Fact>
    Public Sub IndeksBiblioteki_UsunLokalizacjeUsuwaOpracowania()
        Dim kat = Path.Combine(Path.GetTempPath(), "MapoTero_BibTest_" & Guid.NewGuid().ToString("N"))
        Dim dane = Path.Combine(kat, "dane")
        Directory.CreateDirectory(dane)
        Try
            Dim indeks As New IndeksBiblioteki(kat, kat)
            Dim lok As New LokalizacjaBiblioteki With {.IdLokalizacji = "lok-1", .OstatniaSciezka = dane, .Stan = StanLokalizacji.Dostepna}
            indeks.ZapiszLokalizacje({lok})

            Dim plikMapy = Path.Combine(dane, "test.mbtiles")
            File.WriteAllBytes(plikMapy, {1, 2, 3, 4})
            Dim raport As New RaportSkanowaniaMap With {
                .Pliki = {New WpisZeskanowanegoPliku With {
                    .PelnaSciezka = plikMapy,
                    .RozmiarBajty = 4,
                    .OstatniaModyfikacjaUtc = DateTime.UtcNow,
                    .Klasyfikacja = New WynikKlasyfikacjiPliku With {
                        .Kategoria = KategoriaPlikuMapy.GotoweOpracowanie,
                        .KategoriaZajetosci = KategoriaZajetosciDysku.GotoweMapy,
                        .CzyDaneMapowe = True
                    }
                }}
            }
            indeks.ZapiszRaportSkanowania(lok, raport)
            Assert.Single(indeks.PobierzOpracowania())

            indeks.UsunLokalizacje(lok.IdLokalizacji)
            Assert.Empty(indeks.PobierzOpracowania())
        Finally
            Try
                Directory.Delete(kat, recursive:=True)
            Catch
            End Try
        End Try
    End Sub

    <Fact>
    Public Sub WymianaPlikowMapy_BrakPlikuNaLiscieUsuwanychNiePrzerywaZatwierdzenia()
        Dim kat = Path.Combine(Path.GetTempPath(), "MapoTero_WymTest_" & Guid.NewGuid().ToString("N"))
        Dim roboczy = Path.Combine(kat, "rob")
        Dim cel = Path.Combine(kat, "cel")
        Dim kopie = Path.Combine(kat, "kop")
        Directory.CreateDirectory(roboczy)
        Directory.CreateDirectory(cel)
        Directory.CreateDirectory(kopie)
        Try
            Dim plik = Path.Combine(roboczy, "mapa.mbtiles")
            File.WriteAllText(plik, "dane")
            WymianaPlikowMapy.Zatwierdz({plik}, cel, kopie, {Path.Combine(cel, "nieistniejacy.wal")}, PolitykaZapisuWyniku.TylkoNowePliki)
            Assert.True(File.Exists(Path.Combine(cel, "mapa.mbtiles")))
        Finally
            Try
                Directory.Delete(kat, recursive:=True)
            Catch
            End Try
        End Try
    End Sub

    <Fact>
    Public Sub PrzygotowanieZadania_PrzenosiMetadanePlikWarstwIPlanObszaru()
        Dim srodek = UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(500000, 500000))
        Dim kolo = ObszarPobierania.ZKola(srodek, 1000.0, "Kolo")
        Dim z = kolo.ZasiegWUkladzie(UkladWspolrzednych.PL1992)

        Dim def As New DefinicjaZadaniaKolejki With {
            .Nazwa = "Test XYZ",
            .FolderSesji = "C:\Temp\sesja_test",
            .Obszar = New ParametryObszaruKolejki With {
                .KodEpsg = 2180, .XDol = z.XDol, .XGora = z.XGora, .YLewy = z.YLewy, .YPrawy = z.YPrawy,
                .PikselMetry = 1.0, .BokSegmentuPiksele = 500,
                .GeometriaObszaru = GeometriaSesji.DoJson(kolo)
            }
        }
        def.Warstwy.Add(New WarstwaZadaniaKolejki With {
            .Zbior = "OSM", .Nazwa = "OSM", .Adres = "https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png",
            .TypUslugi = TypUslugiMapowej.Xyz, .Subdomeny = "a,b,c", .ZMin = 1, .ZMax = 18,
            .Referer = "https://mapotero.test", .OdstepMs = 250, .MaksWatkow = 2, .IgnorujSsl = True
        })

        Dim zp = PrzygotowanieZadania.UtworzZadaniePobierania(def)
        Assert.True(zp.ZapisujStanSegmentow)
        Assert.NotNull(zp.PlanObszaru)
        Assert.NotNull(zp.PominSegment)
        Dim pw = zp.ZrodlaMap("OSM")
        Assert.Equal(TypUslugiMapowej.Xyz, pw.Typ)
        Assert.Equal({"a", "b", "c"}, pw.Subdomeny)
        Assert.Equal("https://mapotero.test", pw.Referer)
        Assert.Equal(250, pw.OdstepMs)
        Assert.Equal(2, pw.MaksWatkow)
        Assert.True(pw.IgnorujSsl)
    End Sub

End Class

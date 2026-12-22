Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Threading.Tasks
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

''' <summary>
''' Testy weryfikujące domknięcie rozszerzeń Etapów II, III i IV:
''' wieloczęściowe szkice i otwory, punkty buforowe, CAD z obszar.json, metadane i kompletność w bibliotece,
''' IdOperacji powiązań, kontrolę miejsca w kolejce, eksport CAD/Atlas z kolejki oraz --seria w CLI.
''' </summary>
Public Class DomkniecieEtapowTesty

    Private Shared Function UtworzSesjeSyntetyczna(folder As String, Optional zObszarem As ObszarPobierania = Nothing, Optional pominSegment2 As Boolean = False) As KonfiguracjaSesji
        Directory.CreateDirectory(folder)
        Dim siatka As New Siatka(New Zasieg(500000, 500000, 500200, 500200), 1.0, 100)
        Dim conf As New KonfiguracjaSesji With {
            .Folder = folder,
            .RodzajMapy = "Test",
            .AdresSerwera = "http://127.0.0.1/wms",
            .XDol = "500000", .YLewy = "500000", .XGora = "500200", .YPrawy = "500200",
            .RozmiarPiksela = "1", .BokSegmentuPx = "100",
            .UkladEpsg = 2180,
            .LiczbaWarstw = 1,
            .Prefiks = "seg_",
            .Format = "png",
            .Numeracja = "y_x",
            .DataPobrania = "2026-12-16"
        }
        conf.Warstwy(0) = "warstwa"
        If zObszarem IsNot Nothing Then
            Dim plan = PlanSegmentowObszaru.Utworz(zObszarem, siatka, UkladWspolrzednych.PL1992)
            conf.IdentyfikatorPlanu = plan.IdentyfikatorPlanu
            If zObszarem.Rodzaj <> RodzajObszaruPobierania.Prostokat AndAlso zObszarem.Rodzaj <> RodzajObszaruPobierania.Korytarz Then
                conf.WymaganaGeometria = GeometriaSesji.NazwaPlikuObszaru
            End If
            GeometriaSesji.ZapiszPareSesjiAtomowo(folder, conf, NarzedziaTekstu.KodowanieSystemowe(), zObszarem)
        Else
            conf.Zapisz(Path.Combine(folder, "conf.txt"), NarzedziaTekstu.KodowanieSystemowe())
        End If

        For w = 1 To siatka.LiczbaWierszy
            For k = 1 To siatka.LiczbaKolumn
                If pominSegment2 AndAlso w = 1 AndAlso k = 2 Then Continue For
                Dim sc = Path.Combine(folder, siatka.NazwaSegmentu("seg_", StylNumeracji.WierszKolumna, w, k) & ".png")
                Using bmp As New Bitmap(100, 100, PixelFormat.Format24bppRgb)
                    Using g = Graphics.FromImage(bmp)
                        g.Clear(Color.FromArgb(40 * w, 40 * k, 180))
                    End Using
                    bmp.Save(sc, ImageFormat.Png)
                End Using
            Next
        Next
        Return conf
    End Function

    <Fact>
    Public Sub SzkicObszaru_PunktyWieleCzesciIOtwor_WalidujeIBudujeObszar()
        ' 2E.1 Punkty buforowe
        Dim szkicPkt As New SzkicObszaru(TypSzkicuObszaru.Punkty, 300.0) With {.Nazwa = "Punkty test"}
        szkicPkt.DodajPunkt(New PunktGeo(52.1, 21.1))
        szkicPkt.DodajPunkt(New PunktGeo(52.2, 21.2))
        Assert.Equal(StanSzkicuObszaru.Poprawny, szkicPkt.Stan)
        Dim obsPkt = szkicPkt.BudujObszar()
        Assert.Equal(RodzajObszaruPobierania.Punkty, obsPkt.Rodzaj)
        Assert.Equal(2, obsPkt.PunktyWgs84.Count)
        Dim odtwPkt = SzkicObszaru.ZObszaru(obsPkt)
        Assert.NotNull(odtwPkt)
        Assert.Equal(TypSzkicuObszaru.Punkty, odtwPkt.Typ)
        Assert.Equal(2, odtwPkt.Punkty.Count)

        ' 2E.2 Wiele wieloboków + 2E.3 Wykluczenie (otwór)
        Dim szkic As New SzkicObszaru(TypSzkicuObszaru.Wielobok) With {.Nazwa = "Wieloczęściowy"}
        szkic.DodajPunkt(New PunktGeo(52.0, 21.0))
        szkic.DodajPunkt(New PunktGeo(52.0, 21.1))
        szkic.DodajPunkt(New PunktGeo(52.1, 21.1))
        szkic.DodajPunkt(New PunktGeo(52.1, 21.0))
        Assert.True(szkic.Zakoncz())
        Assert.Equal(StanSzkicuObszaru.Poprawny, szkic.Stan)

        ' Otwór poprawny (wewnątrz)
        Assert.True(szkic.RozpocznijNowyOtwor())
        szkic.DodajPunkt(New PunktGeo(52.02, 21.02))
        szkic.DodajPunkt(New PunktGeo(52.02, 21.08))
        szkic.DodajPunkt(New PunktGeo(52.08, 21.08))
        szkic.DodajPunkt(New PunktGeo(52.08, 21.02))
        Assert.True(szkic.Zakoncz())
        Assert.Equal(StanSzkicuObszaru.Poprawny, szkic.Stan)

        ' Druga część wieloboku
        Assert.True(szkic.RozpocznijNowaCzesc())
        szkic.DodajPunkt(New PunktGeo(52.2, 21.2))
        szkic.DodajPunkt(New PunktGeo(52.2, 21.3))
        szkic.DodajPunkt(New PunktGeo(52.3, 21.2))
        Assert.True(szkic.Zakoncz())
        Assert.Equal(StanSzkicuObszaru.Poprawny, szkic.Stan)

        Dim obszar = szkic.BudujObszar()
        Assert.Equal(2, obszar.Poligon.Wielokaty.Count)
        Assert.Equal(1, obszar.Poligon.Wielokaty(0).Dziury.Count)
        Dim odtw = SzkicObszaru.ZObszaru(obszar)
        Assert.NotNull(odtw)
        Assert.Equal(2, odtw.CzesciWieloboku.Count)
        Assert.Equal(1, odtw.CzesciWieloboku(0).Otwory.Count)

        ' Otwór wychodzący poza pierścień zewnętrzny -> Niepoprawny
        Dim zly As New SzkicObszaru(TypSzkicuObszaru.Wielobok)
        zly.DodajPunkt(New PunktGeo(52.0, 21.0))
        zly.DodajPunkt(New PunktGeo(52.0, 21.1))
        zly.DodajPunkt(New PunktGeo(52.1, 21.1))
        zly.DodajPunkt(New PunktGeo(52.1, 21.0))
        zly.Zakoncz()
        zly.RozpocznijNowyOtwor()
        zly.DodajPunkt(New PunktGeo(52.05, 21.05))
        zly.DodajPunkt(New PunktGeo(52.05, 21.25))
        zly.DodajPunkt(New PunktGeo(52.15, 21.25))
        zly.Zakoncz()
        Assert.Equal(StanSzkicuObszaru.Niepoprawny, zly.Stan)
    End Sub

    <Fact>
    Public Sub EksportCad_ZSesji_SzanujeObszarJsonIPomijaSegmentySpozaObrysu()
        Dim root = Path.Combine(Path.GetTempPath(), "mapotero_cad_obszar_" & Guid.NewGuid().ToString("N"))
        Try
            ' Poligon obejmujący tylko lewy dolny segment (500000..500100, 500000..500100)
            Dim u = UkladWspolrzednych.PL1992
            Dim p1 = u.DoWgs84(New PunktXY(500010, 500010))
            Dim p2 = u.DoWgs84(New PunktXY(500010, 500090))
            Dim p3 = u.DoWgs84(New PunktXY(500090, 500090))
            Dim p4 = u.DoWgs84(New PunktXY(500090, 500010))
            Dim pierscien = New PierscienPoligonu({
                New Punkt2D(p1.Dlugosc, p1.Szerokosc),
                New Punkt2D(p2.Dlugosc, p2.Szerokosc),
                New Punkt2D(p3.Dlugosc, p3.Szerokosc),
                New Punkt2D(p4.Dlugosc, p4.Szerokosc)
            })
            Dim obszar = ObszarPobierania.ZPoligonu(New ZestawPoligonow({New Wielokat(pierscien, Nothing)}) With {.WykrytyUklad = RodzinaUkladuPoligonu.Wgs84}, "Narożnik")
            Dim conf = UtworzSesjeSyntetyczna(root, obszar)

            Dim zad = EksportCad.ZSesji(root & Path.DirectorySeparatorChar, conf, StylNumeracji.WierszKolumna, wstawSegmenty:=True)
            Assert.Equal(1, zad.Rastry.Count)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub MetadaneIIndeksBiblioteki_ParsujaObszarJsonIKontrolujaKompletnosc()
        Dim root = Path.Combine(Path.GetTempPath(), "mapotero_bib_domkn_" & Guid.NewGuid().ToString("N"))
        Dim sesjaOk = Path.Combine(root, "sesja_ok")
        Dim sesjaBrak = Path.Combine(root, "sesja_brak")
        Dim baza = Path.Combine(root, "bib.sqlite")
        Try
            Dim kolo = ObszarPobierania.ZKola(UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(500100, 500100)), 80.0, "Koło test")
            UtworzSesjeSyntetyczna(sesjaOk, kolo, pominSegment2:=False)
            UtworzSesjeSyntetyczna(sesjaBrak, Nothing, pominSegment2:=True)

            Dim meta = MetadaneBiblioteki.OdczytajSesje(sesjaOk)
            Assert.True(meta.CzyPosiadaDodatkowaGeometrie)
            Assert.Equal(ZrodloZasieguBiblioteki.ObszarPlanowanySesji, meta.ZrodloZasiegu)
            Assert.True(meta.ZasiegWgs84.Poprawny)
            Assert.Equal("", meta.Uwaga)

            Dim lok = New LokalizacjaBiblioteki With {.IdLokalizacji = "l1", .OstatniaSciezka = root, .Stan = StanLokalizacji.Dostepna}
            Dim indeks As New IndeksBiblioteki(root, Path.Combine(root, "cache"))
            Dim raportSkan = (New SkanerZasobowMap()).SkanujAsync(New OpcjeSkanowaniaMap With {.SciezkiKorzeni = {root}}).GetAwaiter().GetResult()
            indeks.ZapiszRaportSkanowania(lok, raportSkan)
            Dim rekordy = indeks.PobierzOpracowania()
            Dim rOk = rekordy.FirstOrDefault(Function(r) r.Nazwa = "sesja_ok")
            Dim rBrak = rekordy.FirstOrDefault(Function(r) r.Nazwa = "sesja_brak")
            Assert.NotNull(rOk)
            Assert.NotNull(rBrak)
            Assert.Equal(StanKompletnosciOpracowania.Poprawna, rOk.StanKompletnosci)
            Assert.Equal(StanKompletnosciOpracowania.Niepelna, rBrak.StanKompletnosci)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Async Function WykonawcaKolejki_KontrolaMiejscaOrazCadIAtlasPdf() As Task
        Dim root = Path.Combine(Path.GetTempPath(), "mapotero_kol_domkn_" & Guid.NewGuid().ToString("N"))
        Dim sesja = Path.Combine(root, "sesja")
        Dim wyniki = Path.Combine(root, "wyniki")
        Dim baza = Path.Combine(root, "kolejka.sqlite")
        Try
            UtworzSesjeSyntetyczna(sesja)
            Directory.CreateDirectory(wyniki)
            Dim mag As New MagazynKolejki(baza)

            ' 1. Brak wolnego miejsca -> WymagaDecyzji
            Dim zMiejsce As New DefinicjaZadaniaKolejki With {
                .Nazwa = "Brak miejsca",
                .RodzajOperacji = RodzajOperacjiKolejki.EksportujCad,
                .FolderSesji = sesja
            }
            zMiejsce.Eksport.PlikDocelowy = Path.Combine(wyniki, "brak_miejsca.dxf")
            mag.Dodaj(zMiejsce)

            Dim wykBrak As New WykonawcaKolejki(mag) With {.DostawcaWolnegoMiejsca = Function(k) 100L}
            Dim podBrak = Await wykBrak.UruchomAsync()
            Assert.Equal(1, podBrak.WymagajaDecyzji)
            Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, mag.Pobierz(zMiejsce.Id).Stan)

            ' 2. Eksport CAD oraz Atlas PDF z kolejki (4E.2)
            Dim mag2 As New MagazynKolejki(Path.Combine(root, "kolejka2.sqlite"))
            Dim zCad As New DefinicjaZadaniaKolejki With {
                .Nazwa = "CAD z kolejki",
                .RodzajOperacji = RodzajOperacjiKolejki.EksportujCad,
                .FolderSesji = sesja
            }
            zCad.Eksport.PlikDocelowy = Path.Combine(wyniki, "mapa_kol.dxf")
            mag2.Dodaj(zCad)

            Dim zAtlas As New DefinicjaZadaniaKolejki With {
                .Nazwa = "Atlas z kolejki",
                .RodzajOperacji = RodzajOperacjiKolejki.EksportujAtlasPdf,
                .FolderSesji = sesja
            }
            zAtlas.Eksport.PlikDocelowy = Path.Combine(wyniki, "atlas_kol.pdf")
            mag2.Dodaj(zAtlas)

            Dim wyk2 As New WykonawcaKolejki(mag2) With {.DostawcaWolnegoMiejsca = Function(k) 10L * 1024 * 1024 * 1024}
            Dim pod2 = Await wyk2.UruchomAsync()
            Assert.Equal(2, pod2.Gotowe)
            Assert.True(File.Exists(Path.Combine(wyniki, "mapa_kol.dxf")))
            Assert.True(File.Exists(Path.Combine(wyniki, "atlas_kol.pdf")))
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Function

    <Fact>
    Public Sub SilnikCli_SeriaMap_ParsujeIWykonaBezPobierania()
        Dim root = Path.Combine(Path.GetTempPath(), "mapotero_cli_seria_" & Guid.NewGuid().ToString("N"))
        Dim sesja = Path.Combine(root, "sesja")
        Dim wyjscie = Path.Combine(root, "wyjscie")
        Dim plikSerii = Path.Combine(root, "test" & ZapisanaSeriaMap.RozszerzeniePliku)
        Try
            UtworzSesjeSyntetyczna(sesja)
            Directory.CreateDirectory(wyjscie)

            Dim seria As New ZapisanaSeriaMap With {
                .Nazwa = "SeriaCLI",
                .TrybSerii = "WieleStylow"
            }
            Dim styl As New PozycjaStyluSerii With {
                .Nazwa = "Podklad",
                .SkalaOpis = "1m",
                .PikselMetry = 1.0
            }
            styl.Eksport.Rodzaj = RodzajEksportu.MBTiles
            styl.Eksport.PoziomMin = 14
            styl.Eksport.PoziomMax = 14
            seria.Style.Add(styl)
            seria.ZapiszDoPliku(plikSerii)

            Dim args = {"--seria", plikSerii, "--sesja", sesja, "--wyjscie", wyjscie, "--bez-pobierania", "--cicho"}
            Assert.True(SilnikCli.CzyTrybCli(args))
            Dim opcje As OpcjeCli = Nothing
            Dim blad = ""
            Assert.True(SilnikCli.ParsujArgumenty(args, opcje, blad))
            Assert.Equal(plikSerii, opcje.SciezkaSerii)

            Dim kod = SilnikCli.Uruchom(args, Nothing)
            Assert.Equal(KodWyjsciaCli.Sukces, kod)
            Assert.NotEmpty(Directory.GetFiles(wyjscie, "*.mbtiles"))

            'ponowne uruchomienie: bez --nadpisz istniejąca mapa zostaje, a nowa dostaje kolejny numer
            Dim mapa = Directory.GetFiles(wyjscie, "*.mbtiles").Single()
            File.WriteAllText(mapa, "stara mapa")
            Assert.Equal(KodWyjsciaCli.Sukces, SilnikCli.Uruchom(args, Nothing))
            Assert.Equal("stara mapa", File.ReadAllText(mapa))
            File.Delete(Directory.GetFiles(wyjscie, "*.mbtiles").Single(Function(p) p <> mapa))

            'z --nadpisz mapa powstaje od nowa w tym samym pliku
            Assert.Equal(KodWyjsciaCli.Sukces, SilnikCli.Uruchom(args.Append("--nadpisz").ToArray(), Nothing))
            Assert.Contains(14, New CzytnikMbtiles(mapa).Poziomy)
            Assert.Equal({mapa}, Directory.GetFiles(wyjscie, "*.mbtiles"))
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

End Class

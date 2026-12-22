Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports System.Text
Imports MapoTero.Core
Imports Xunit

Public Class GeometriaSesjiTesty

    Private Shared Function UtworzFolderTymczasowy() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_Geometria_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    Private Shared Function UtworzTrojkatG7() As ObszarPobierania
        Dim wlk As New Wielokat(New PierscienPoligonu({
            New Punkt2D(400050, 300050),
            New Punkt2D(402950, 300050),
            New Punkt2D(401500, 302950)
        }), Nothing)
        Dim zestaw As New ZestawPoligonow({wlk}) With {.WykrytyUklad = RodzinaUkladuPoligonu.Pl1992}
        Return ObszarPobierania.ZPoligonu(zestaw, "G7")
    End Function

    <Fact>
    Public Sub ZapisIOdczytObszarJson_OdtwarzaTenSamPlanIOtwory()
        Dim folder = UtworzFolderTymczasowy()
        Try
            Dim uklad = UkladWspolrzednych.Pl1992
            Dim obrys As New PierscienPoligonu({
                New Punkt2D(400100, 300100),
                New Punkt2D(402900, 300100),
                New Punkt2D(402900, 302900),
                New Punkt2D(400100, 302900)
            })
            Dim otwor As New PierscienPoligonu({
                New Punkt2D(400950, 300950),
                New Punkt2D(402050, 300950),
                New Punkt2D(402050, 302050),
                New Punkt2D(400950, 302050)
            })
            Dim zestaw As New ZestawPoligonow({New Wielokat(obrys, {otwor})}) With {.WykrytyUklad = RodzinaUkladuPoligonu.Pl1992}
            Dim obszar = ObszarPobierania.ZPoligonu(zestaw, "Las z jeziorem")

            GeometriaSesji.ZapiszWFolderze(folder, obszar)
            Dim wczytany = GeometriaSesji.WczytajZFolderu(folder)

            Assert.NotNull(wczytany)
            Assert.Equal(RodzajObszaruPobierania.Poligon, wczytany.Rodzaj)
            Assert.Equal("Las z jeziorem", wczytany.Nazwa)

            Dim siatka As New Siatka(obszar.ZasiegWUkladzie(uklad), rozmiarPiksela:=1.0, bokSegmentuPx:=1000)
            Dim planPrzed = PlanSegmentowObszaru.Utworz(obszar, siatka, uklad)
            Dim planPo = PlanSegmentowObszaru.Utworz(wczytany, siatka, uklad)

            Assert.Equal(planPrzed.IdentyfikatorPlanu, planPo.IdentyfikatorPlanu)
            Assert.Equal(
                planPrzed.WymienSegmentyDoPobrania().Select(Function(s) s.NumerKolejny).ToArray(),
                planPo.WymienSegmentyDoPobrania().Select(Function(s) s.NumerKolejny).ToArray())
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub WeryfikacjaSesji_BrakPlikuLubUszkodzonyJson_BlokujeStart()
        Dim folder = UtworzFolderTymczasowy()
        Try
            Dim uklad = UkladWspolrzednych.Pl1992
            Dim obszar = UtworzTrojkatG7()
            Dim siatka As New Siatka(obszar.ZasiegWUkladzie(uklad), rozmiarPiksela:=1.0, bokSegmentuPx:=1000)
            Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, uklad)

            Dim conf As New KonfiguracjaSesji With {
                .XDol = "300050", .YLewy = "400050", .XGora = "302950", .YPrawy = "402950",
                .BokSegmentuPx = "1000", .RozmiarPiksela = "1",
                .WymaganaGeometria = GeometriaSesji.NazwaPlikuObszaru,
                .IdentyfikatorPlanu = plan.IdentyfikatorPlanu
            }

            ' 1. Brak pliku obszar.json mimo wymagania w conf.txt
            Dim brak = GeometriaSesji.WeryfikujSesje(folder, conf, siatka, uklad)
            Assert.False(brak.Poprawny)
            Assert.Equal(StatusWeryfikacjiObszaru.BrakPlikuGeometrii, brak.Status)

            ' 2. Uszkodzony JSON
            File.WriteAllText(Path.Combine(folder, GeometriaSesji.NazwaPlikuObszaru), "{ uszkodzony", Encoding.UTF8)
            Dim uszkodzony = GeometriaSesji.WeryfikujSesje(folder, conf, siatka, uklad)
            Assert.False(uszkodzony.Poprawny)
            Assert.Equal(StatusWeryfikacjiObszaru.UszkodzonaGeometria, uszkodzony.Status)

            ' 3. Podmieniony inny wielobok przy tym samym XY i liczbie segmentów -> ZmienionyPlan
            Dim odwrocony = ObszarPobierania.ZPoligonu(New ZestawPoligonow({
                New Wielokat(New PierscienPoligonu({
                    New Punkt2D(400050, 302950),
                    New Punkt2D(402950, 302950),
                    New Punkt2D(401500, 300050)
                }), Nothing)
            }) With {.WykrytyUklad = RodzinaUkladuPoligonu.Pl1992}, "Odwrocony")
            GeometriaSesji.ZapiszWFolderze(folder, odwrocony)
            Dim zmieniony = GeometriaSesji.WeryfikujSesje(folder, conf, siatka, uklad)
            Assert.False(zmieniony.Poprawny)
            Assert.Equal(StatusWeryfikacjiObszaru.ZmienionyPlan, zmieniony.Status)

            ' 4. Właściwy plik z innym formatowaniem i inną nazwą -> Zgodny
            GeometriaSesji.ZapiszWFolderze(folder, ObszarPobierania.ZPoligonu(obszar.Poligon, "Zmieniona nazwa"))
            Dim zgodny = GeometriaSesji.WeryfikujSesje(folder, conf, siatka, uklad)
            Assert.True(zgodny.Poprawny)
            Assert.Equal(StatusWeryfikacjiObszaru.Zgodny, zgodny.Status)
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub KonfiguracjaSesji_ZapisOdczytIPorownaniePlanow_ZgodneZeStarszymFormatem()
        Dim folder = UtworzFolderTymczasowy()
        Try
            Dim confA As New KonfiguracjaSesji With {
                .Folder = folder, .RodzajMapy = "ortofoto",
                .XDol = "300000", .YLewy = "400000", .XGora = "303000", .YPrawy = "403000",
                .BokSegmentuPx = "1000", .RozmiarPiksela = "1",
                .WymaganaGeometria = GeometriaSesji.NazwaPlikuObszaru,
                .IdentyfikatorPlanu = "plan-a"
            }
            confA.Warstwy(0) = "Raster"
            confA.LiczbaWarstw = 1
            Dim plik = Path.Combine(folder, "conf.txt")
            confA.Zapisz(plik, Encoding.UTF8)

            Dim wczytany = KonfiguracjaSesji.Wczytaj(plik, Encoding.UTF8)
            Assert.Equal(GeometriaSesji.NazwaPlikuObszaru, wczytany.WymaganaGeometria)
            Assert.Equal("plan-a", wczytany.IdentyfikatorPlanu)
            Assert.True(confA.TaSamaSiatka(wczytany))

            Dim confB = KonfiguracjaSesji.Wczytaj(plik, Encoding.UTF8)
            confB.IdentyfikatorPlanu = "plan-b"
            Assert.False(confA.TaSamaSiatka(confB))

            ' Starsza sesja (puste pola geometrii) pozostaje zgodna sama ze sobą
            Dim stary1 As New KonfiguracjaSesji With {
                .RodzajMapy = "ortofoto", .XDol = "300000", .YLewy = "400000", .XGora = "303000", .YPrawy = "403000",
                .BokSegmentuPx = "1000", .RozmiarPiksela = "1", .LiczbaWarstw = 1
            }
            stary1.Warstwy(0) = "Raster"
            Dim stary2 As New KonfiguracjaSesji With {
                .RodzajMapy = "ortofoto", .XDol = "300000", .YLewy = "400000", .XGora = "303000", .YPrawy = "403000",
                .BokSegmentuPx = "1000", .RozmiarPiksela = "1", .LiczbaWarstw = 1
            }
            stary2.Warstwy(0) = "Raster"
            Assert.True(stary1.TaSamaSiatka(stary2))
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub StanSegmentowSesji_UniewazniaPusteWarstwyIRaportPoZmianiePlanu()
        Dim folder = UtworzFolderTymczasowy()
        Try
            Dim siatka As New Siatka(New Zasieg(300000, 400000, 303000, 403000), rozmiarPiksela:=1.0, bokSegmentuPx:=1000)
            File.WriteAllText(Path.Combine(folder, "conf.txt"), "test")
            File.WriteAllText(Path.Combine(folder, "error.txt"), "err")
            Dim czasBazowy = Date.UtcNow.AddMinutes(-5)
            File.SetLastWriteTimeUtc(Path.Combine(folder, "conf.txt"), czasBazowy)
            File.SetLastWriteTimeUtc(Path.Combine(folder, "error.txt"), czasBazowy)

            Dim stan As New StanSegmentowSesji With {
                .Wszystkie = 7,
                .BrakObrazu = 1,
                .IdentyfikatorPlanu = "plan-1",
                .Problemy = New List(Of ProblemSegmentuSesji) From {
                    New ProblemSegmentuSesji With {.Wiersz = 1, .Kolumna = 2, .Nazwa = "_01_02.jpg", .BrakObrazu = True}
                },
                .PusteWarstwy = New List(Of PustaWarstwaSegmentu) From {
                    New PustaWarstwaSegmentu With {.Wiersz = 2, .Kolumna = 2, .Warstwa = "podklad"}
                }
            }
            stan.Zapisz(folder)

            ' Zgodny plan -> dane są wczytywane
            Assert.NotNull(StanSegmentowSesji.Wczytaj(folder, siatka, "plan-1"))
            Assert.Single(StanSegmentowSesji.WczytajPusteWarstwy(folder, siatka, "plan-1"))

            ' Inny identyfikator planu -> stan i puste warstwy są unieważnione
            Assert.Null(StanSegmentowSesji.Wczytaj(folder, siatka, "plan-2"))
            Assert.Empty(StanSegmentowSesji.WczytajPusteWarstwy(folder, siatka, "plan-2"))

            ' Nowszy plik obszar.json -> StanSegmentowSesji.Wczytaj zwraca Nothing
            Dim plikObszaru = Path.Combine(folder, GeometriaSesji.NazwaPlikuObszaru)
            File.WriteAllText(plikObszaru, "{}")
            File.SetLastWriteTimeUtc(plikObszaru, Date.UtcNow.AddMinutes(1))
            Assert.Null(StanSegmentowSesji.Wczytaj(folder, siatka, "plan-1"))
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Sub

    ''' <summary>PD-01: zaokrąglenie punktów trasy przy zapisie przesuwało granicę pasa i sesja po wczytaniu miała inny plan.</summary>
    <Fact>
    Public Sub KorytarzZapisanyWSesji_ZachowujePlanPoOdczycie()
        Dim folder = UtworzFolderTymczasowy()
        Try
            Dim uklad = UkladWspolrzednych.PL1992
            'punkt z większą dokładnością niż 7 miejsc po przecinku (rysowany myszą albo ze śladu GPX)
            Dim punkt As New PunktGeo(52.10000004, 19.20000004)
            Dim dokladny = uklad.ZWgs84(punkt)
            Dim zaokraglony = uklad.ZWgs84(New PunktGeo(52.1, 19.2))
            'granica drugiej kolumny leży między końcem pasa punktu dokładnego i zaokrąglonego
            Dim granica = (dokladny.Y + zaokraglony.Y) / 2 + 1000
            Dim ci = Globalization.CultureInfo.InvariantCulture
            Dim conf As New KonfiguracjaSesji With {
                .Folder = folder, .RozmiarPiksela = "1", .BokSegmentuPx = "500", .UkladEpsg = 2180,
                .XDol = (dokladny.X - 250).ToString("R", ci), .XGora = (dokladny.X + 249).ToString("R", ci),
                .YLewy = (granica - 500).ToString("R", ci), .YPrawy = (granica + 499).ToString("R", ci)}
            Dim siatka = conf.SiatkaSesji()
            Dim trasa As New Korytarz With {.SzerokoscMetry = 1000, .Nazwa = "Ślad"}
            trasa.DodajLinie({punkt})
            Dim obszar = ObszarPobierania.ZKorytarza(trasa)
            Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, uklad)
            Assert.Equal(2L, plan.LiczbaWybranychSegmentow)
            conf.IdentyfikatorPlanu = plan.IdentyfikatorPlanu

            GeometriaSesji.ZapiszPareSesjiAtomowo(folder, conf, Encoding.UTF8, obszar)
            trasa.Zapisz(Path.Combine(folder, Korytarz.NazwaPliku))

            Dim wynik = GeometriaSesji.WeryfikujSesje(folder, conf, siatka, uklad)
            Assert.Equal(StatusWeryfikacjiObszaru.Zgodny, wynik.Status)
            Assert.Equal(plan.IdentyfikatorPlanu, wynik.Plan.IdentyfikatorPlanu)
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    ''' <summary>PD-03: starsza sesja (bez identyfikatora planu) z nieczytelnym korytarz.txt była uznawana za prostokątną.</summary>
    <Theory>
    <InlineData("")>
    <InlineData("uszkodzony plik")>
    <InlineData("MapoTero korytarz trasy" & vbCrLf & "szerokosc_m=500" & vbCrLf & "linia")>
    Public Sub WeryfikacjaStarejSesji_NieczytelnyKorytarz_BlokujeStart(tresc As String)
        Dim folder = UtworzFolderTymczasowy()
        Try
            Dim conf As New KonfiguracjaSesji With {
                .RozmiarPiksela = "1", .BokSegmentuPx = "500", .UkladEpsg = 2180,
                .XDol = "300000", .XGora = "302000", .YLewy = "400000", .YPrawy = "402000"}
            Dim siatka = conf.SiatkaSesji()
            Dim plik = Path.Combine(folder, Korytarz.NazwaPliku)
            File.WriteAllText(plik, tresc)

            Assert.Equal(StatusWeryfikacjiObszaru.UszkodzonaGeometria,
                         GeometriaSesji.WeryfikujSesje(folder, conf, siatka, UkladWspolrzednych.PL1992).Status)

            'sesja zapisana jako prostokątna: pozostawiony plik trasy niczego nie zmienia
            conf.IdentyfikatorPlanu = PlanSegmentowObszaru.Utworz(
                ObszarPobierania.ZProstokata(siatka.Obszar, UkladWspolrzednych.PL1992), siatka, UkladWspolrzednych.PL1992).IdentyfikatorPlanu
            Assert.True(GeometriaSesji.WeryfikujSesje(folder, conf, siatka, UkladWspolrzednych.PL1992).Poprawny)

            conf.IdentyfikatorPlanu = ""
            File.Delete(plik)
            Assert.True(GeometriaSesji.WeryfikujSesje(folder, conf, siatka, UkladWspolrzednych.PL1992).Poprawny)
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    ''' <summary>PD-04: nieznany kod układu w obszar.json oznaczał po cichu WGS84 (poligon) albo PL-1992 (prostokąt).</summary>
    <Fact>
    Public Sub OdczytObszaru_NieznanyUklad_ZglaszaBlad()
        Dim poligon = GeometriaSesji.DoJson(UtworzTrojkatG7())
        Assert.Contains("""ukladEpsg"": 2180", poligon)
        Assert.Throws(Of InvalidDataException)(Function() GeometriaSesji.ZJson(poligon.Replace("""ukladEpsg"": 2180", """ukladEpsg"": 3035")))

        Dim prostokat = GeometriaSesji.DoJson(ObszarPobierania.ZProstokata(New Zasieg(300000, 400000, 301000, 401000), UkladWspolrzednych.PL1992))
        Assert.Throws(Of InvalidDataException)(Function() GeometriaSesji.ZJson(prostokat.Replace("""ukladEpsg"": 2180", """ukladEpsg"": 3035")))
        Assert.Equal(2180, GeometriaSesji.ZJson(prostokat).UkladZrodlowy.Epsg)
    End Sub

End Class

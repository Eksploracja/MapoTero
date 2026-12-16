Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Text
Imports System.Threading
Imports MapoTero.Core
Imports Xunit

Public Class PlanAtlasuTesty
    <Fact>
    Public Sub SiatkaArkusza_OgraniczaGestoscJednakowymKrokiemObuOsi()
        Dim arkusz = ArkuszAtlasu.DoSkorowidza(New Zasieg(0, 0, 30, 1000), kat:=0)
        Dim przeciecia As New List(Of PunktXY)
        Using obraz As New Bitmap(1000, 30), g = Graphics.FromImage(obraz)
            SiatkaAtlasu.Rysuj(g, arkusz, New Rectangle(0, 0, obraz.Width, obraz.Height), 5, True,
                             Function(p)
                                 przeciecia.Add(p)
                                 Return New PointF(CSng(p.Y), CSng(30 - p.X))
                             End Function, 150, tylkoLinie:=True)
        End Using
        Assert.Contains(przeciecia, Function(p) p.X = 15 AndAlso p.Y = 0)
        Assert.Contains(przeciecia, Function(p) p.X = 0 AndAlso p.Y = 15)
        Assert.DoesNotContain(przeciecia, Function(p) p.X = 5 OrElse p.Y = 5)
    End Sub

    <Theory>
    <InlineData(500706.7, 4)>
    <InlineData(500706.701, 5)>
    Public Sub ArkuszeNaStykuNieTworzaDodatkowejKolumny(prawyBrzeg As Double, liczbaArkuszy As Integer)
        Dim obszar As New Zasieg(400000, 500000, 400100, prawyBrzeg)
        Dim plan As New PlanAtlasu(210, 297, 1000, obszar, siatka:=True, zakladkaProcent:=10)
        Assert.Equal(liczbaArkuszy, plan.Arkusze.Count)
        Assert.Equal(0, plan.Arkusze.Last().Wiersz)
        Assert.True(plan.Arkusze.Last().Zasieg.YPrawy >= obszar.YPrawy - 0.000001)
    End Sub

    <Fact>
    Public Sub ArkuszePokrywajaObszarNaStykLubZZakladka()
        Dim obszar As New Zasieg(400000, 500000, 405500, 506000)
        Dim bezZakladki As New PlanAtlasu(148, 210, 25000, obszar)
        Assert.Equal(bezZakladki.Arkusze(0).Zasieg.YPrawy, bezZakladki.Arkusze(1).Zasieg.YLewy, 6)
        Assert.Equal(bezZakladki.Arkusze(0).Zasieg.XDol, bezZakladki.Arkusze(2).Zasieg.XGora, 6)
        Dim plan As New PlanAtlasu(148, 210, 25000, obszar, zakladkaProcent:=10)
        Assert.Equal(4, plan.Arkusze.Count)
        Dim pierwszy = plan.Arkusze(0).Zasieg
        Dim drugi = plan.Arkusze(1).Zasieg
        Assert.Equal(3450, pierwszy.Szerokosc, 6)
        Assert.Equal(345, pierwszy.YPrawy - drugi.YLewy, 6)
        Assert.True(pierwszy.YLewy <= obszar.YLewy AndAlso drugi.YPrawy >= obszar.YPrawy)
        Assert.True(pierwszy.XGora >= obszar.XGora AndAlso plan.Arkusze(2).Zasieg.XDol <= obszar.XDol)
    End Sub

    <Fact>
    Public Sub ZmiennaZakladkaDzialaDlaObszaruIProstejTrasy()
        Dim obszar As New Zasieg(400000, 500000, 412000, 506000)
        Dim pole As New PlanAtlasu(148, 210, 25000, obszar, zakladkaProcent:=20)
        Assert.Equal(690, pole.Arkusze(0).Zasieg.YPrawy - pole.Arkusze(1).Zasieg.YLewy, 6)
        Dim linie As New List(Of List(Of PunktXY)) From {
            New List(Of PunktXY) From {New PunktXY(400000, 501000), New PunktXY(412000, 501000)}}
        Dim trasa As New PlanAtlasu(148, 210, 25000, obszar, linie, zakladkaProcent:=20)
        Assert.Equal(3, trasa.Arkusze.Count)
        Assert.Equal(1000, trasa.Arkusze(0).Zasieg.XGora - trasa.Arkusze(1).Zasieg.XDol, 6)
        Assert.Equal(1000, trasa.Arkusze(1).Zasieg.XGora - trasa.Arkusze(2).Zasieg.XDol, 6)
    End Sub

    <Fact>
    Public Sub SkalaAutomatycznaUwzgledniaFormatIPrzebiegTrasy()
        Dim maly As New Zasieg(400000, 500000, 400500, 500400)
        Dim duzy As New Zasieg(400000, 500000, 407000, 505000)
        Assert.Equal(1000, PlanAtlasu.SugerowanaSkala(210, 297, maly, Nothing, False, False, False, 0))
        Dim skalaPion = PlanAtlasu.SugerowanaSkala(210, 297, duzy, Nothing, False, False, False, 0)
        Dim skalaPoziom = PlanAtlasu.SugerowanaSkala(297, 210, duzy, Nothing, False, False, False, 0)
        Assert.Equal(15000, skalaPion)
        Assert.Equal(25000, skalaPoziom)
        Assert.True(New PlanAtlasu(210, 297, skalaPion, duzy).Arkusze.Count > 1)
        Dim trasy As New List(Of List(Of PunktXY)) From {
            New List(Of PunktXY) From {New PunktXY(400000, 500000), New PunktXY(400100, 500000)},
            New List(Of PunktXY) From {New PunktXY(406900, 505000), New PunktXY(407000, 505000)}}
        Assert.Equal(1000, PlanAtlasu.SugerowanaSkala(210, 297, duzy, trasy, False, False, False, 0))
    End Sub

    <Theory>
    <InlineData(52.0, 17.9, 32633)>
    <InlineData(52.0, 18.0, 32634)>
    <InlineData(53.0, 24.0, 32635)>
    <InlineData(60.0, 4.0, 32632)>
    <InlineData(76.0, 20.0, 32633)>
    <InlineData(-33.0, 153.0, 32756)>
    Public Sub SugerowanaStrefaUtmWynikaZPolozenia(lat As Double, lon As Double, epsg As Integer)
        Dim uklad = UkladWspolrzednych.SugerujUtm(New PunktGeo(lat, lon))
        Assert.Equal(epsg, uklad.Epsg)
        If epsg = 32756 Then
            Assert.Equal("56S", uklad.OznaczenieStrefyUtm())
            Dim p = uklad.ZWgs84(lat, lon)
            Assert.Equal(500000.0, p.Y, 3)
            Assert.InRange(p.X, 6000000, 7000000)
        End If
    End Sub

    <Fact>
    Public Sub KolizjaEtykietPozostawiaJednaEtykieteIOdstep()
        Dim kandydaci = {
            New SiatkaAtlasu.EtykietaRamki With {.Tekst = "N 500 000", .Pole = New RectangleF(32, 10, 30, 10), .OdSrodkaKrawedzi = 5},
            New SiatkaAtlasu.EtykietaRamki With {.Tekst = "E 500 000", .Pole = New RectangleF(30, 10, 30, 10), .OdSrodkaKrawedzi = 7, .ZgodnaOs = True},
            New SiatkaAtlasu.EtykietaRamki With {.Tekst = "E 501 000", .Pole = New RectangleF(61, 10, 30, 10), .OdSrodkaKrawedzi = 14, .ZgodnaOs = True},
            New SiatkaAtlasu.EtykietaRamki With {.Tekst = "N 502 000", .Pole = New RectangleF(110, 10, 30, 10), .OdSrodkaKrawedzi = 5}}
        Dim wynik = SiatkaAtlasu.WybierzEtykiety(kandydaci, New RectangleF(0, 0, 150, 150), 2)
        Assert.Equal({"E 500 000", "N 502 000"}, wynik.Select(Function(e) e.Tekst))
    End Sub

    <Fact>
    Public Sub DwaOddaloneOdcinkiNieTworzaPosrednichArkuszy()
        Dim linie As New List(Of List(Of PunktXY)) From {
            New List(Of PunktXY) From {New PunktXY(400001, 599999), New PunktXY(400100, 599980)},
            New List(Of PunktXY) From {New PunktXY(400100, 500020), New PunktXY(400001, 500001)}}
        Dim plan As New PlanAtlasu(210, 148, 25000, New Zasieg(400000, 500000, 400101, 600000), linie)
        Assert.Equal(2, plan.Arkusze.Count)
        Assert.True(plan.Arkusze(0).Zasieg.Srodek.Y > plan.Arkusze(1).Zasieg.Srodek.Y)
        Assert.NotEqual(plan.Arkusze(0).Odcinek, plan.Arkusze(1).Odcinek)
    End Sub

    <Fact>
    Public Sub KretaTrasaJestPokrytaObroconymiArkuszamiBezPrzerwy()
        Dim trasa As New List(Of PunktXY) From {
            New PunktXY(401000, 501000), New PunktXY(404200, 504000),
            New PunktXY(406000, 503100), New PunktXY(408000, 505800)}
        Dim plan As New PlanAtlasu(148, 210, 25000, New Zasieg(401000, 501000, 408000, 505800),
                                   New List(Of List(Of PunktXY)) From {trasa})
        Assert.True(plan.Arkusze.Count > 1)
        Assert.True(plan.Arkusze.Any(Function(a) Math.Abs(a.Kat) > 0.1))
        Dim wspolna = False
        For i = 1 To trasa.Count - 1
            Dim a = trasa(i - 1), b = trasa(i)
            For j = 0 To 100
                Dim t = j / 100.0
                Dim p As New PunktXY(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t)
                Dim liczba = plan.Arkusze.Where(Function(arkusz) Zawiera(arkusz, p)).Count()
                Assert.True(liczba > 0, $"Brak pokrycia punktu {p.X}, {p.Y}")
                wspolna = wspolna OrElse liczba > 1
            Next
        Next
        Assert.True(wspolna)
    End Sub

    Private Shared Function Zawiera(arkusz As ArkuszAtlasu, punkt As PunktXY) As Boolean
        Dim p = arkusz.NaArkusz(punkt)
        Dim z = arkusz.Zasieg
        Return p.X >= z.XDol - 0.000001 AndAlso p.X <= z.XGora + 0.000001 AndAlso
               p.Y >= z.YLewy - 0.000001 AndAlso p.Y <= z.YPrawy + 0.000001
    End Function

    <Fact>
    Public Sub DomyslneSkaleOrazOrientacjaIOstrzezenieDzialajaPoprawnie()
        Assert.Equal({1000, 2000, 2500, 5000, 10000, 15000, 25000, 50000, 100000}, PlanAtlasu.Skale)
        Dim szeroki As New Zasieg(400000, 500000, 401500, 506000)
        Dim wysoki As New Zasieg(400000, 500000, 406000, 501500)
        Assert.True(PlanAtlasu.SugerujOrientacjePozioma(210, 297, 0, szeroki, Nothing, False, False, False, 0))
        Assert.False(PlanAtlasu.SugerujOrientacjePozioma(210, 297, 0, wysoki, Nothing, False, False, False, 0))
        Assert.True(PlanAtlasu.SugerujOrientacjePozioma(210, 297, 10000, szeroki, Nothing, False, False, True, 10))
        Assert.False(PlanAtlasu.SugerujOrientacjePozioma(210, 297, 10000, wysoki, Nothing, False, False, True, 10))

        Dim zSiatka As New PlanAtlasu(210, 297, 25000, szeroki, siatka:=True)
        Assert.Equal(PlanAtlasu.MarginesSiatkiMm, zSiatka.MarginesStronyMm)
        Dim bezSiatki As New PlanAtlasu(210, 297, 25000, szeroki, siatka:=False, tytul:="Mój atlas")
        Assert.Equal(PlanAtlasu.MarginesMm, bezSiatki.MarginesStronyMm)
        Assert.Equal("Mój atlas", bezSiatki.Tytul)

        Assert.NotEqual("", PlanAtlasu.OstrzezenieRozdzielczosci(2.0, 1000, 300))
        Assert.Equal("", PlanAtlasu.OstrzezenieRozdzielczosci(0.25, 25000, 150))
        Assert.Equal("Atlas_moja_trasa.pdf", PlanAtlasu.DomyslnaNazwaPliku("sesja1", "moja_trasa.gpx"))
        Assert.Equal("Atlas_sesja_1.pdf", PlanAtlasu.DomyslnaNazwaPliku("sesja:1", ""))
        Assert.Equal("Atlas.pdf", PlanAtlasu.DomyslnaNazwaPliku("", ""))

        Dim zOprawa As New PlanAtlasu(210, 297, 25000, szeroki, siatka:=True, krokSiatkiMetry:=100, marginesOprawyMm:=25)
        Assert.Equal(100, zOprawa.KrokSiatki)
        Assert.Equal(PlanAtlasu.MarginesSiatkiMm + 25, zOprawa.LewyMarginesMm)
        Assert.Equal(25, zOprawa.MarginesOprawyMm)
        Assert.Throws(Of ArgumentOutOfRangeException)(Function() New PlanAtlasu(210, 297, 25000, szeroki, marginesOprawyMm:=PlanAtlasu.MaksMarginesOprawyMm + 1))
        Assert.NotEqual("", PlanAtlasu.OstrzezenieGestosciSiatki(zOprawa))
        Assert.Equal("", PlanAtlasu.OstrzezenieGestosciSiatki(zSiatka))
        Assert.Contains("km", zOprawa.OpisWymiaruArkusza())

        Dim zPominieciem As New PlanAtlasu(148, 210, 25000, New Zasieg(400000, 500000, 405500, 506000),
                                          czyPokryty:=Function(a) a.Kolumna = 0)
        Assert.Equal(2, zPominieciem.PominietePuste)
        Assert.Equal({1, 2}, zPominieciem.Arkusze.Select(Function(a) a.Numer))

        Dim siatka4 As New PlanAtlasu(148, 210, 25000, New Zasieg(400000, 500000, 405500, 506000))
        Assert.Equal("↓3  →2", siatka4.OpisSasiadow(siatka4.Arkusze(0)))
        Assert.Equal("↑2  ←3", siatka4.OpisSasiadow(siatka4.Arkusze(3)))

        Assert.Equal({1, 2, 3, 4}, PlanAtlasu.ParsujZakresArkuszy("", 4))
        Assert.Equal({1, 3, 4}, PlanAtlasu.ParsujZakresArkuszy("4, 1, 3–4", 4))
        Assert.Throws(Of ArgumentException)(Sub() PlanAtlasu.ParsujZakresArkuszy("0-2", 4))
        Assert.Throws(Of ArgumentException)(Sub() PlanAtlasu.ParsujZakresArkuszy("4-2", 4))
        Assert.Throws(Of ArgumentException)(Sub() PlanAtlasu.ParsujZakresArkuszy("1, 5", 4))

        Dim bezPrzesuniecia As New PlanAtlasu(210, 297, 25000, szeroki)
        Dim zPrzesunieciem As New PlanAtlasu(210, 297, 25000, szeroki, przesuniecieMapyX:=200, przesuniecieMapyY:=350)
        Assert.Equal(200, bezPrzesuniecia.Arkusze(0).Zasieg.XGora - zPrzesunieciem.Arkusze(0).Zasieg.XGora, 6)
        Assert.Equal(350, bezPrzesuniecia.Arkusze(0).Zasieg.YLewy - zPrzesunieciem.Arkusze(0).Zasieg.YLewy, 6)

        Dim a2 As New PlanAtlasu(420, 594, 25000, szeroki)
        Dim a1 As New PlanAtlasu(594, 841, 25000, szeroki)
        Dim wlasny As New PlanAtlasu(300, 300, 10000, szeroki)
        Assert.True(a1.Arkusze(0).Zasieg.Szerokosc > a2.Arkusze(0).Zasieg.Szerokosc)
        Assert.Equal(2900, wlasny.Arkusze(0).Zasieg.Szerokosc, 6)

        Assert.Equal("C:\dane\download", PlanAtlasu.DomyslnyFolderZapisu("C:\dane\download\sesja1\", "C:\fallback"))
        Assert.Equal("C:\fallback", PlanAtlasu.DomyslnyFolderZapisu("", "C:\fallback"))

        Dim uDomyslne As New MapoTero.UstawieniaProgramu()
        Assert.True(uDomyslne.AtlasSkorowidz)
        Assert.True(uDomyslne.AtlasAutoobrotSkorowidza)
        Assert.False(uDomyslne.AtlasRamka)
        Assert.Equal(10, uDomyslne.AtlasMarginesOprawyMm)
        Assert.False(uDomyslne.AtlasWypelnijPuste)
    End Sub

    <Fact>
    Public Sub SkorowidzObracaSieO90StopniGdyLepiejWypelniaKartke()
        Dim dwiePoziome As New PlanAtlasu(297, 210, 10000, New Zasieg(400000, 500000, 403500, 502500))
        Assert.Equal(2, dwiePoziome.Arkusze.Count)
        Dim rozmiar As New Size(1000, 707)
        Dim obrysyAuto = AtlasPdf.ObrysySkorowidzaNaObrazie(dwiePoziome, rozmiar)
        Dim minX = obrysyAuto.Obrysy.SelectMany(Function(o) o).Min(Function(p) p.X)
        Dim maxX = obrysyAuto.Obrysy.SelectMany(Function(o) o).Max(Function(p) p.X)
        Dim minY = obrysyAuto.Obrysy.SelectMany(Function(o) o).Min(Function(p) p.Y)
        Dim maxY = obrysyAuto.Obrysy.SelectMany(Function(o) o).Max(Function(p) p.Y)
        Assert.True((maxX - minX) > (maxY - minY))
        Assert.Equal(1, AtlasPdf.ArkuszWPunkcieSkorowidza(dwiePoziome, rozmiar, New PointF(minX + 30, (minY + maxY) / 2.0F)))
        Assert.Equal(2, AtlasPdf.ArkuszWPunkcieSkorowidza(dwiePoziome, rozmiar, New PointF(maxX - 30, (minY + maxY) / 2.0F)))
        Dim d = AtlasPdf.PrzeliczPrzesuniecieSkorowidza(dwiePoziome, rozmiar, 20, -10)
        Assert.True(d.DeltaX < 0 AndAlso d.DeltaY > 0)

        Dim bezObrotu As New PlanAtlasu(297, 210, 10000, New Zasieg(400000, 500000, 403500, 502500), autoobrotSkorowidza:=False)
        Dim obrysyProsto = AtlasPdf.ObrysySkorowidzaNaObrazie(bezObrotu, rozmiar)
        Dim pMinX = obrysyProsto.Obrysy.SelectMany(Function(o) o).Min(Function(p) p.X)
        Dim pMaxX = obrysyProsto.Obrysy.SelectMany(Function(o) o).Max(Function(p) p.X)
        Dim pMinY = obrysyProsto.Obrysy.SelectMany(Function(o) o).Min(Function(p) p.Y)
        Dim pMaxY = obrysyProsto.Obrysy.SelectMany(Function(o) o).Max(Function(p) p.Y)
        Assert.True((pMaxY - pMinY) > (pMaxX - pMinX))
    End Sub

    <Fact>
    Public Sub UstawieniaAtlasuZapisujaSieIOdczytuja()
        Dim plik = Path.Combine(Path.GetTempPath(), $"mapotero_ust_{Guid.NewGuid():N}.txt")
        Try
            Dim u As New MapoTero.UstawieniaProgramu() With {
                .AtlasFormat = 4,
                .AtlasPapierSzerMm = 320,
                .AtlasPapierWysMm = 450,
                .AtlasOrientacja = 1,
                .AtlasDpi = 300,
                .AtlasFormatZapisu = 2,
                .AtlasSkorowidz = False,
                .AtlasAutoobrotSkorowidza = False,
                .AtlasRamka = True,
                .AtlasOpisy = True,
                .AtlasPodzialka = True,
                .AtlasZakladka = True,
                .AtlasZakladkaProcent = 15,
                .AtlasMarginesOprawy = True,
                .AtlasMarginesOprawyMm = 18,
                .AtlasPominPuste = False,
                .AtlasWypelnijPuste = True,
                .AtlasUkladSiatki = 7,
                .AtlasFormaSiatki = 1,
                .AtlasKrokSiatki = 3,
                .AtlasOtworzPoZapisie = True
            }
            u.Zapisz(plik)
            Dim wczytane As New MapoTero.UstawieniaProgramu()
            wczytane.Wczytaj(plik)
            Assert.Equal(4, wczytane.AtlasFormat)
            Assert.Equal(320, wczytane.AtlasPapierSzerMm)
            Assert.Equal(450, wczytane.AtlasPapierWysMm)
            Assert.Equal(1, wczytane.AtlasOrientacja)
            Assert.Equal(300, wczytane.AtlasDpi)
            Assert.Equal(2, wczytane.AtlasFormatZapisu)
            Assert.False(wczytane.AtlasSkorowidz)
            Assert.False(wczytane.AtlasAutoobrotSkorowidza)
            Assert.True(wczytane.AtlasRamka)
            Assert.True(wczytane.AtlasOpisy)
            Assert.True(wczytane.AtlasPodzialka)
            Assert.True(wczytane.AtlasZakladka)
            Assert.Equal(15, wczytane.AtlasZakladkaProcent)
            Assert.True(wczytane.AtlasMarginesOprawy)
            Assert.Equal(18, wczytane.AtlasMarginesOprawyMm)
            Assert.False(wczytane.AtlasPominPuste)
            Assert.True(wczytane.AtlasWypelnijPuste)
            Assert.Equal(7, wczytane.AtlasUkladSiatki)
            Assert.Equal(1, wczytane.AtlasFormaSiatki)
            Assert.Equal(3, wczytane.AtlasKrokSiatki)
            Assert.True(wczytane.AtlasOtworzPoZapisie)

            wczytane.PrzywrocDomyslne()
            Assert.Equal(1, wczytane.AtlasFormat)
            Assert.True(wczytane.AtlasSkorowidz)
            Assert.True(wczytane.AtlasAutoobrotSkorowidza)
            Assert.False(wczytane.AtlasRamka)
            Assert.False(wczytane.AtlasMarginesOprawy)
            Assert.Equal(10, wczytane.AtlasMarginesOprawyMm)
            Assert.True(wczytane.AtlasPominPuste)
            Assert.False(wczytane.AtlasWypelnijPuste)
        Finally
            If File.Exists(plik) Then File.Delete(plik)
        End Try
    End Sub

    <Fact>
    Public Sub ZapisPdfZawieraSkorowidzIArkuszWOdpowiednimFormacie()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-atlas-").FullName
        Try
            Dim z As New Zasieg(400000, 500000, 402500, 502500)
            Dim siatka As New Siatka(New Zasieg(397250, 497250, 405250, 505250), 80, 100)
            Using mapa As New Bitmap(100, 100)
                Using g = Graphics.FromImage(mapa)
                    g.Clear(Color.Honeydew)
                    g.FillEllipse(Brushes.CornflowerBlue, 5, 7, 53, 69)
                    g.FillEllipse(Brushes.ForestGreen, 66, 44, 25, 45)
                End Using
                mapa.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim uklad = UkladWspolrzednych.PL1992
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", siatka), .Uklad = uklad}
            Assert.True(zadanie.Zrodlo.PokrywaZasieg(z))
            Assert.False(zadanie.Zrodlo.PokrywaZasieg(New Zasieg(420000, 520000, 421000, 521000)))
            Dim plan As New PlanAtlasu(210, 297, 25000, z)
            Assert.Equal(5000.0, plan.Arkusze(0).Zasieg.Szerokosc)
            Assert.Equal(7175.0, plan.Arkusze(0).Zasieg.Wysokosc)
            Using zwykly = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 1)
                Dim odcienie As New OpcjeKorekcjiMip With {
                    .Wlaczona = True, .Gamma = 1, .Kontrast = 1, .Nasycenie = 0, .Wyostrzanie = 0}
                zadanie.Nakladki.Add(New WarstwaEksportu With {
                    .Zrodlo = zadanie.Zrodlo, .Uklad = uklad, .Krycie = 0.5, .Korekta = odcienie})
                Using zmieszany = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 1)
                    Dim x = zwykly.Width \ 3, y = zwykly.Height \ 3
                    Dim przed = zwykly.GetPixel(x, y), po = zmieszany.GetPixel(x, y)
                    Assert.True(przed.B > przed.R)
                    Assert.InRange(CInt(po.B) - po.R, 1, CInt(przed.B) - przed.R - 1)
                End Using
                zadanie.Nakladki.Clear()
            End Using
            Dim wynik = Path.Combine(folder, "atlas.pdf")
            AtlasPdf.Zapisz(wynik, zadanie, plan, uklad, Nothing, Nothing, CancellationToken.None)
            Dim pdf = Encoding.ASCII.GetString(File.ReadAllBytes(wynik))
            Assert.StartsWith("%PDF-1.7", pdf)
            Assert.Contains("/Count 1", pdf)
            Assert.Contains("/MediaBox [0 0 595.27559 841.88976]", pdf)
            Dim probka = Environment.GetEnvironmentVariable("MAPOTERO_TEST_PDF")
            If Not String.IsNullOrEmpty(probka) Then File.Copy(wynik, probka, overwrite:=True)
            Dim zDodatkami As New PlanAtlasu(210, 297, 25000, z, opisy:=True, podzialka:=True, siatka:=True, tytul:="Testowy atlas")
            Assert.Equal(1000, zDodatkami.KrokSiatki)
            Dim zPl2000 = uklad.PrzeliczZasieg(UkladWspolrzednych.PL2000Strefa6, z)
            Dim zRamka As New PlanAtlasu(210, 297, 25000, zPl2000, siatka:=True, pelnaSiatka:=False)
            Using bezSiatki85 = AtlasPdf.Podglad(zadanie, zRamka, UkladWspolrzednych.PL2000Strefa6, Nothing, 1)
                Assert.False(zRamka.PelnaSiatka)
                Assert.True(bezSiatki85.Height > bezSiatki85.Width)
            End Using
            Dim zCzystaRamka As New PlanAtlasu(210, 297, 25000, z, ramka:=True)
            Assert.True(zCzystaRamka.Ramka)
            Using zCzystaRamkaImg = AtlasPdf.Podglad(zadanie, zCzystaRamka, uklad, Nothing, 1)
                Dim xKrawedzi = Enumerable.Range(0, zCzystaRamkaImg.Width \ 3).
                    FirstOrDefault(Function(x) zCzystaRamkaImg.GetPixel(x, zCzystaRamkaImg.Height \ 2).R < 150)
                Assert.True(xKrawedzi > 0)
            End Using
            Using skorowidz = AtlasPdf.Podglad(zadanie, zDodatkami, uklad, Nothing, 0),
                  arkusz = AtlasPdf.Podglad(zadanie, zDodatkami, uklad, Nothing, 1)
                Assert.Equal(skorowidz.Size, arkusz.Size)
                Assert.True(arkusz.Height > arkusz.Width)
                Assert.Equal(1, AtlasPdf.ArkuszWPunkcieSkorowidza(zDodatkami, skorowidz.Size, New PointF(skorowidz.Width / 2.0F, skorowidz.Height / 2.0F)))
                Assert.Equal(0, AtlasPdf.ArkuszWPunkcieSkorowidza(zDodatkami, skorowidz.Size, New PointF(1, 1)))
                Dim d = AtlasPdf.PrzeliczPrzesuniecieSkorowidza(zDodatkami, skorowidz.Size, 20, -10)
                Assert.True(d.DeltaY > 0 AndAlso d.DeltaX > 0)
                Dim obrysy = AtlasPdf.ObrysySkorowidzaNaObrazie(zDodatkami, skorowidz.Size)
                Assert.Equal(zDodatkami.Arkusze.Count, obrysy.Obrysy.Count)
            End Using
            Assert.True(zDodatkami.Arkusze(0).Zasieg.Wysokosc < plan.Arkusze(0).Zasieg.Wysokosc)
            AtlasPdf.Zapisz(wynik, zadanie, zRamka, UkladWspolrzednych.PL2000Strefa6, Nothing, Nothing, CancellationToken.None, zeSkorowidzem:=True, dpi:=300)
            Dim pdf300 = Encoding.ASCII.GetString(File.ReadAllBytes(wynik))
            Assert.Contains("/Count 2", pdf300)
            Assert.Contains("/Width 2480", pdf300)

            Dim folderJpg = Path.Combine(folder, "obrazy_jpg")
            Dim plikiJpg = AtlasPdf.ZapiszObrazy(folderJpg, "MojaMapa", FormatZapisuAtlasu.Jpeg, zadanie, zDodatkami, uklad, Nothing,
                                                 Nothing, CancellationToken.None, zeSkorowidzem:=True, dpi:=150, wybraneArkusze:={1})
            Assert.Equal(2, plikiJpg.Count)
            Assert.EndsWith("MojaMapa_00_skorowidz.jpg", plikiJpg(0))
            Assert.EndsWith("MojaMapa_01.jpg", plikiJpg(1))
            Dim jpgBajty = File.ReadAllBytes(plikiJpg(1))
            Assert.Equal(&HFF, jpgBajty(0))
            Assert.Equal(&HD8, jpgBajty(1))
            Using obrazJpg = Image.FromFile(plikiJpg(1))
                Assert.InRange(obrazJpg.HorizontalResolution, 149.9F, 150.1F)
                Assert.InRange(obrazJpg.VerticalResolution, 149.9F, 150.1F)
            End Using

            Dim folderPng = Path.Combine(folder, "obrazy_png")
            Dim plikiPng = AtlasPdf.ZapiszObrazy(folderPng, "MojaMapa", FormatZapisuAtlasu.Png, zadanie, zDodatkami, uklad, Nothing,
                                                 Nothing, CancellationToken.None, zeSkorowidzem:=False, dpi:=150, wybraneArkusze:={1})
            Assert.Single(plikiPng)
            Assert.EndsWith("MojaMapa_01.png", plikiPng(0))
            Dim pngBajty = File.ReadAllBytes(plikiPng(0))
            Assert.Equal(New Byte() {&H89, &H50, &H4E, &H47}, pngBajty.Take(4).ToArray())
            Using obrazPng = Image.FromFile(plikiPng(0))
                Assert.InRange(obrazPng.HorizontalResolution, 149.9F, 150.1F)
                Assert.InRange(obrazPng.VerticalResolution, 149.9F, 150.1F)
            End Using
            Dim trasaPl As New List(Of List(Of PunktXY)) From {
                New List(Of PunktXY) From {New PunktXY(400200, 500200), New PunktXY(402200, 502100)}}
            Dim planTrasy As New PlanAtlasu(148, 210, 10000, z, trasaPl, opisy:=True, podzialka:=True, siatka:=True, pelnaSiatka:=False, tytul:="Szlak")
            Using podgladTrasy = AtlasPdf.Podglad(zadanie, planTrasy, uklad, trasaPl, 1)
                Assert.True(podgladTrasy.Height > podgladTrasy.Width)
            End Using
            If Not String.IsNullOrEmpty(probka) Then
                File.Copy(wynik, Path.ChangeExtension(probka, ".opcje.pdf"), overwrite:=True)
                Dim trasa As New List(Of List(Of PunktXY)) From {
                    New List(Of PunktXY) From {New PunktXY(399000, 498500), New PunktXY(402100, 500000),
                                              New PunktXY(402800, 503700), New PunktXY(404100, 504200)}}
                Dim obrocony As New PlanAtlasu(148, 210, 25000, z, trasa, siatka:=True, pelnaSiatka:=False)
                AtlasPdf.Zapisz(Path.ChangeExtension(probka, ".trasa.pdf"), zadanie, obrocony, uklad, trasa,
                               Nothing, CancellationToken.None, zeSkorowidzem:=True)
            End If
        Finally
            Directory.Delete(folder, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub SiatkaRozszerzonaIUzupelnienieWypelniajaPusteBrzegiArkusza()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-uzup-").FullName
        Try
            Dim obszarOrig As New Zasieg(401000, 501000, 403000, 503000)
            Dim siatkaOrig As New Siatka(obszarOrig, 10, 100)
            Assert.Equal(2, siatkaOrig.LiczbaWierszy)
            Assert.Equal(2, siatkaOrig.LiczbaKolumn)
            For w = 1 To 2
                For k = 1 To 2
                    Using bmp As New Bitmap(100, 100)
                        Using g = Graphics.FromImage(bmp)
                            g.Clear(Color.FromArgb(20, 160, 40))
                        End Using
                        bmp.Save(Path.Combine(folder, siatkaOrig.NazwaSegmentu("_", StylNumeracji.WierszKolumna, w, k) & ".png"), ImageFormat.Png)
                    End Using
                Next
            Next

            Dim plan As New PlanAtlasu(210, 297, 25000, obszarOrig)
            Assert.Single(plan.Arkusze)
            Dim zrodlo As New ZrodloSegmentow(folder & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", siatkaOrig)
            Dim uklad = UkladWspolrzednych.PL1992

            Dim roz = PlanAtlasu.SiatkaRozszerzona(siatkaOrig, plan.ObwiedniaArkuszy())
            Assert.True(roz.DodaneGora >= 1)
            Assert.True(roz.DodaneLewo >= 1)
            Dim segOryg11 = siatkaOrig.Segment(1, 1)
            Dim segPrzes11 = roz.Siatka.Segment(1 + roz.DodaneGora, 1 + roz.DodaneLewo)
            Assert.Equal(segOryg11.XDol, segPrzes11.XDol, 6)
            Assert.Equal(segOryg11.YLewy, segPrzes11.YLewy, 6)
            Assert.Equal(segOryg11.XGora, segPrzes11.XGora, 6)
            Assert.Equal(segOryg11.YPrawy, segPrzes11.YPrawy, 6)

            Dim doUzup = AtlasPdf.PlanUzupelnienia(plan, uklad, zrodlo, uklad)
            Assert.Equal(roz.Siatka.LiczbaSegmentow - 4, doUzup.DoPobrania.Count)

            Dim folderDop = Path.Combine(folder, "_atlas_dopelnienie")
            Directory.CreateDirectory(folderDop)
            For w = 1 To doUzup.Siatka.LiczbaWierszy
                For k = 1 To doUzup.Siatka.LiczbaKolumn
                    If Not doUzup.DoPobrania.Contains(doUzup.Siatka.NumerKolejny(w, k) - 1) Then Continue For
                    Using bmp As New Bitmap(100, 100)
                        Using g = Graphics.FromImage(bmp)
                            g.Clear(Color.FromArgb(30, 80, 210))
                        End Using
                        bmp.Save(Path.Combine(folderDop, doUzup.Siatka.NazwaSegmentu("_", StylNumeracji.WierszKolumna, w, k) & ".png"), ImageFormat.Png)
                    End Using
                Next
            Next

            ' Arkusz poza pierwotną sesją powinien przejść filtr „Pomiń puste” po dołączeniu uzupełnienia.
            Dim narozny = doUzup.Siatka.Segment(1, 1).Srodek
            Dim arkuszPozaSesja = ArkuszAtlasu.DoSkorowidza(New Zasieg(narozny.X - 10, narozny.Y - 10, narozny.X + 10, narozny.Y + 10), kat:=0)
            Dim warstwy = {(Zrodlo:=zrodlo, Uklad:=uklad)}
            Assert.False(AtlasPdf.CzyArkuszPokryty(arkuszPozaSesja, uklad, warstwy))
            zrodlo.Uzupelnienie = New ZrodloSegmentow(folderDop & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", doUzup.Siatka)
            Assert.True(AtlasPdf.CzyArkuszPokryty(arkuszPozaSesja, uklad, warstwy))
            Dim poUzup = AtlasPdf.PlanUzupelnienia(plan, uklad, zrodlo, uklad)
            Assert.Empty(poUzup.DoPobrania)

            Dim zadanie As New ZadanieEksportu With {.Zrodlo = zrodlo, .Uklad = uklad}
            Using arkusz = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 1)
                Dim srodek = arkusz.GetPixel(arkusz.Width \ 2, arkusz.Height \ 2)
                Dim brzeg = arkusz.GetPixel(CInt(arkusz.Width * 0.12), CInt(arkusz.Height * 0.12))
                Assert.True(srodek.G > srodek.B)
                Assert.True(brzeg.B > brzeg.R AndAlso brzeg.B > brzeg.G)
            End Using

            Dim przesunieta = PlanAtlasu.SiatkaRozszerzona(doUzup.Siatka, New Zasieg(
                doUzup.Siatka.ZasiegSiatki.XDol - 500, doUzup.Siatka.ZasiegSiatki.YLewy - 500,
                doUzup.Siatka.ZasiegSiatki.XGora + 500, doUzup.Siatka.ZasiegSiatki.YPrawy + 500))
            Assert.Equal(1, przesunieta.DodaneGora)
            Assert.Equal(1, przesunieta.DodaneLewo)
            Dim conf As New KonfiguracjaSesji With {
                .Format = "image/png", .Prefiks = "_", .BokSegmentuPx = "100", .RozmiarPiksela = "10"}
            AtlasPdf.ZapiszSiatkeUzupelnienia(folderDop, doUzup.Siatka, przesunieta.Siatka, conf, Encoding.UTF8, CancellationToken.None)
            Assert.False(File.Exists(Path.Combine(folderDop, "_01_01.png")))
            Assert.True(File.Exists(Path.Combine(folderDop, "_02_02.png")))
        Finally
            Directory.Delete(folder, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub MigracjaUzupelnienia_CofaSiatkePoBlokadzieKonfiguracjiIPozwalaWznowic()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-siatka-atlasu-").FullName
        Try
            Dim stara As New Siatka(New Zasieg(401000, 501000, 403000, 502000), 10, 100)
            Dim nowa As New Siatka(New Zasieg(401000, 501000, 404000, 502000), 10, 100)
            Dim conf As New KonfiguracjaSesji With {
                .Format = "image/png", .Prefiks = "_", .BokSegmentuPx = "100", .RozmiarPiksela = "10"}
            AtlasPdf.ZapiszSiatkeUzupelnienia(folder, Nothing, stara, conf, Encoding.UTF8, CancellationToken.None)
            Dim sciezkaConf = Path.Combine(folder, "conf.txt")
            Dim pierwszy = Path.Combine(folder, "_01_01.png")
            Dim drugi = Path.Combine(folder, "_02_01.png")
            Dim trzeci = Path.Combine(folder, "_03_01.png")
            File.WriteAllText(pierwszy, "północny segment")
            File.WriteAllText(drugi, "południowy segment")

            ' Podmiana konfiguracji zaczyna się po podmianie zachodzących na siebie nazw segmentów.
            Using blokada = File.Open(sciezkaConf, FileMode.Open, FileAccess.Read, FileShare.Read)
                Assert.ThrowsAny(Of IOException)(
                    Sub() AtlasPdf.ZapiszSiatkeUzupelnienia(folder, stara, nowa, conf, Encoding.UTF8, CancellationToken.None))
            End Using

            Dim poBledzie = KonfiguracjaSesji.Wczytaj(sciezkaConf, Encoding.UTF8).SiatkaSesji()
            Assert.Equal(stara.ZasiegSiatki.XGora, poBledzie.ZasiegSiatki.XGora)
            Assert.Equal("północny segment", File.ReadAllText(pierwszy))
            Assert.Equal("południowy segment", File.ReadAllText(drugi))
            Assert.False(File.Exists(trzeci))
            Assert.Empty(Directory.EnumerateDirectories(folder))

            Using anulowanie As New CancellationTokenSource()
                anulowanie.Cancel()
                Assert.ThrowsAny(Of OperationCanceledException)(
                    Sub() AtlasPdf.ZapiszSiatkeUzupelnienia(folder, poBledzie, nowa, conf, Encoding.UTF8, anulowanie.Token))
            End Using
            Dim poAnulowaniu = KonfiguracjaSesji.Wczytaj(sciezkaConf, Encoding.UTF8).SiatkaSesji()
            Assert.Equal(stara.ZasiegSiatki.XGora, poAnulowaniu.ZasiegSiatki.XGora)

            AtlasPdf.ZapiszSiatkeUzupelnienia(folder, poAnulowaniu, nowa, conf, Encoding.UTF8, CancellationToken.None)
            Dim poPonownymOtwarciu = KonfiguracjaSesji.Wczytaj(sciezkaConf, Encoding.UTF8).SiatkaSesji()
            Assert.Equal(nowa.ZasiegSiatki.XGora, poPonownymOtwarciu.ZasiegSiatki.XGora)
            Assert.False(File.Exists(pierwszy))
            Assert.Equal("północny segment", File.ReadAllText(drugi))
            Assert.Equal("południowy segment", File.ReadAllText(trzeci))
            Assert.Empty(Directory.EnumerateDirectories(folder))
        Finally
            Directory.Delete(folder, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub Ustawienia_AtlasOtworzPoZapisie_DomyslnieWlaczony()
        Dim u As New MapoTero.UstawieniaProgramu()
        Assert.True(u.AtlasOtworzPoZapisie)
        u.AtlasOtworzPoZapisie = False
        u.PrzywrocDomyslne()
        Assert.True(u.AtlasOtworzPoZapisie)
    End Sub

    <Theory>
    <InlineData(TrybMieszania.Zwykly)>
    <InlineData(TrybMieszania.Mnozenie)>
    Public Sub AtlasPdf_SladTrasyJestRysowanyNadSiatkaKilometrowaNiezaleznieOdMieszania(tryb As TrybMieszania)
        Dim folder = Directory.CreateTempSubdirectory("mapotero-atlas-zorder-").FullName
        Try
            Dim z As New Zasieg(400000, 500000, 402000, 502000)
            Dim siatka As New Siatka(New Zasieg(398000, 498000, 404000, 504000), 60, 100)
            Using mapa As New Bitmap(100, 100), g = Graphics.FromImage(mapa)
                g.Clear(Color.White)
                mapa.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim uklad = UkladWspolrzednych.PL1992
            Dim plan As New PlanAtlasu(210, 297, 25000, z, siatka:=True, krokSiatkiMetry:=1000, pelnaSiatka:=True)
            Dim trasa As New List(Of List(Of PunktXY)) From {
                New List(Of PunktXY) From {New PunktXY(401000, 499000), New PunktXY(401000, 503000)}}
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = uklad,
                .SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {
                    .TrybMieszania = tryb, .KolorLinii = Color.FromArgb(255, Color.Blue), .GruboscLiniiPx = 4.0F}}
            ' W punkcie przecięcia (401000, 501000) linia trasy (czerwona) leży nad niebieską linią siatki
            Using img = AtlasPdf.Podglad(zadanie, plan, uklad, trasa, 1, dpiPodgladu:=120)
                Dim srodekX = img.Width \ 2
                Dim czerwonyPiks = Enumerable.Range(img.Height \ 3, img.Height \ 3).
                    Select(Function(y) img.GetPixel(srodekX, y)).
                    Any(Function(c) c.R > 180 AndAlso c.B < 80)
                Assert.True(czerwonyPiks, "Ślad trasy został przykryty przez siatkę kilometrową.")
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub AtlasPdf_UwzgledniaNiestandardowyKolorIBrakOpisowSiatki()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-atlas-stylkm-").FullName
        Try
            Dim z As New Zasieg(400000, 500000, 402000, 502000)
            Dim siatka As New Siatka(New Zasieg(398000, 498000, 404000, 504000), 60, 100)
            Using mapa As New Bitmap(100, 100), g = Graphics.FromImage(mapa)
                g.Clear(Color.White)
                mapa.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim uklad = UkladWspolrzednych.PL1992
            Dim plan As New PlanAtlasu(210, 297, 25000, z, siatka:=True, krokSiatkiMetry:=1000, pelnaSiatka:=True)
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = uklad,
                .SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {
                    .KolorLinii = Color.FromArgb(255, Color.Crimson), .GruboscLiniiPx = 2.0F, .Opisy = OpisySiatkiArkusza.Brak}}
            Using img = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 1, dpiPodgladu:=120)
                Dim maCzerwonaLinie = Enumerable.Range(50, img.Width - 100).
                    Any(Function(x) img.GetPixel(x, img.Height \ 2).R > 180 AndAlso img.GetPixel(x, img.Height \ 2).G < 80)
                Assert.True(maCzerwonaLinie)
                ' Górny margines poza ramką mapy (y = 8..18) nie ma opisów tekstowych
                Dim maTekstNaGorze = Enumerable.Range(img.Width \ 4, img.Width \ 2).
                    Any(Function(x) Enumerable.Range(5, 12).Any(Function(y) img.GetPixel(x, y).R < 100))
                Assert.False(maTekstNaGorze)
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub AtlasPdf_ZebraIGeograficznaSiatkaWgs84_RenderujePoprawnie()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-atlas-zebra-wgs84-").FullName
        Try
            Dim z As New Zasieg(400000, 500000, 402000, 502000)
            Dim siatka As New Siatka(New Zasieg(398000, 498000, 404000, 504000), 60, 100)
            Using mapa As New Bitmap(100, 100), g = Graphics.FromImage(mapa)
                g.Clear(Color.White)
                mapa.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim uklad = UkladWspolrzednych.PL1992
            Dim plan As New PlanAtlasu(210, 297, 25000, z, siatka:=True, pelnaSiatka:=True)
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = uklad,
                .SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {
                    .UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna,
                    .KrokSekundy = 60,
                    .StylRamki = StylRamkiSiatki.NaprzemiennaZebra,
                    .KolorLinii = Color.FromArgb(255, Color.DarkRed),
                    .GruboscLiniiPx = 2.0F}}
            Using img = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 1, dpiPodgladu:=120)
                ' Wewnątrz mapy powinny pojawić się czerwone linie równoleżników/południków WGS84
                Dim maCzerwoneLinie = Enumerable.Range(100, img.Height - 200).Any(Function(y) _
                    Enumerable.Range(100, img.Width - 200).Any(Function(x) img.GetPixel(x, y).R > 120 AndAlso img.GetPixel(x, y).G < 60))
                Assert.True(maCzerwoneLinie)
                ' Przy lewym marginesie mapy zebra powinna narysować ciemne elementy ramki poza mapą
                Dim marginesPx = CInt(Math.Round(PlanAtlasu.MarginesSiatkiMm * 120.0 / 25.4))
                Dim yZebra = marginesPx - 3
                Dim maSegmentyZebry = Enumerable.Range(marginesPx + 10, img.Width - 2 * marginesPx - 20).
                    Any(Function(x) img.GetPixel(x, yZebra).R < 60)
                Assert.True(maSegmentyZebry)
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub AtlasPdf_Zapisz_TworzyPoprawnyGeoPdfZPoprawnaTabelaXref()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-atlas-geopdf-").FullName
        Try
            Dim z As New Zasieg(400000, 500000, 405000, 505000)
            Dim siatka As New Siatka(New Zasieg(395000, 495000, 410000, 510000), 150, 100)
            Using mapa As New Bitmap(100, 100), g = Graphics.FromImage(mapa)
                g.Clear(Color.White)
                mapa.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using

            Dim uklad = UkladWspolrzednych.PL1992
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = uklad
            }

            ' 1. Pojedynczy arkusz
            Dim plan1 As New PlanAtlasu(210, 297, 25000, New Zasieg(400000, 500000, 402000, 502000))
            Dim pdf1 = Path.Combine(folder, "atlas1.pdf")
            AtlasPdf.Zapisz(pdf1, zadanie, plan1, uklad, Nothing, Nothing, CancellationToken.None, zeSkorowidzem:=False, dpi:=72)
            Dim tekst1 = SprawdzPoprawnoscGeoPdf(pdf1, oczekiwaneStrony:=1, epsg:=2180)
            Assert.Contains("/Name (Arkusz 1)", tekst1)

            ' 2. Wiele arkuszy + skorowidz + trasa skośna (arkusze obrócone)
            Dim trasa As New List(Of List(Of PunktXY)) From {
                New List(Of PunktXY) From {New PunktXY(400500, 500500), New PunktXY(404500, 504500)}
            }
            Dim planWiele As New PlanAtlasu(100, 100, 25000, z, trasa)
            Assert.True(planWiele.Arkusze.Count >= 2)
            Dim pdfWiele = Path.Combine(folder, "atlas_wiele.pdf")
            AtlasPdf.Zapisz(pdfWiele, zadanie, planWiele, uklad, trasa, Nothing, CancellationToken.None, zeSkorowidzem:=True, dpi:=72)
            Dim tekstWiele = SprawdzPoprawnoscGeoPdf(pdfWiele, oczekiwaneStrony:=planWiele.Arkusze.Count + 1, epsg:=2180)
            Assert.Contains("/Name (Skorowidz)", tekstWiele)
            Assert.Contains("/Name (Arkusz 1)", tekstWiele)
            Assert.Contains("/Name (Arkusz 2)", tekstWiele)
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    Friend Shared Function SprawdzPoprawnoscGeoPdf(sciezkaPdf As String, oczekiwaneStrony As Integer, epsg As Integer) As String
        Dim bajty = File.ReadAllBytes(sciezkaPdf)
        Dim tekst = Encoding.Latin1.GetString(bajty)
        Assert.StartsWith("%PDF-1.7", tekst)
        Assert.Contains("/Extensions << /ADBE << /BaseVersion /1.7 /ExtensionLevel 3 >> >>", tekst)
        Assert.Contains($"/Type /Pages /Count {oczekiwaneStrony}", tekst)
        Assert.Contains("/VP [", tekst)
        Assert.Contains("/Type /Viewport", tekst)
        Assert.Contains("/Type /Measure", tekst)
        Assert.Contains("/Subtype /GEO", tekst)
        Assert.Contains("/LPTS [0 0 0 1 1 1 1 0]", tekst)
        Assert.Contains("/GPTS [", tekst)
        Assert.Contains("/GCS ", tekst)
        Assert.Contains($"/EPSG {epsg}", tekst)

        ' Walidacja startxref i offsetów w tabeli xref
        Dim mStart = System.Text.RegularExpressions.Regex.Match(tekst, "startxref\r?\n(\d+)\r?\n%%EOF")
        Assert.True(mStart.Success, "Brak sekcji startxref w PDF.")
        Dim startXref = Integer.Parse(mStart.Groups(1).Value, Globalization.CultureInfo.InvariantCulture)
        Assert.True(startXref > 0 AndAlso startXref < bajty.Length)

        Dim sekcjaXref = tekst.Substring(startXref)
        Assert.StartsWith("xref", sekcjaXref)
        Dim linie = sekcjaXref.Split({vbCrLf, vbLf}, StringSplitOptions.RemoveEmptyEntries)
        Dim naglowek = linie(1).Split(" "c)
        Dim liczbaObiektow = Integer.Parse(naglowek(1), Globalization.CultureInfo.InvariantCulture)
        Assert.True(liczbaObiektow > 3)

        For i = 1 To liczbaObiektow - 1
            Dim wpis = linie(2 + i)
            Dim czesci = wpis.Split(" "c, StringSplitOptions.RemoveEmptyEntries)
            Assert.Equal("n", czesci(2))
            Dim offset = Integer.Parse(czesci(0), Globalization.CultureInfo.InvariantCulture)
            Dim oczekiwanyPoczatek = $"{i} 0 obj"
            Dim faktyczny = Encoding.ASCII.GetString(bajty, offset, oczekiwanyPoczatek.Length)
            Assert.Equal(oczekiwanyPoczatek, faktyczny)
        Next

        Return tekst
    End Function
End Class

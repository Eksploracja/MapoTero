Option Strict On
Option Explicit On
Option Infer On

Imports System.Linq
Imports MapoTero.Core
Imports Xunit

Public Class PlanSegmentowObszaruTesty

    Private Shared Function UtworzZestawTrojkata(p1 As Punkt2D, p2 As Punkt2D, p3 As Punkt2D,
                                                 Optional rodzina As RodzinaUkladuPoligonu = RodzinaUkladuPoligonu.Pl1992) As ZestawPoligonow
        Dim wlk As New Wielokat(New PierscienPoligonu({p1, p2, p3}), Nothing)
        Return New ZestawPoligonow({wlk}) With {.WykrytyUklad = rodzina}
    End Function

    <Fact>
    Public Sub PrzypadekG7_TrojkatNaSiatce3x3_DokladneNumerySegmentowIOszczednosc()
        Dim uklad = UkladWspolrzednych.Pl1992
        ' Trójkąt: podstawa na dole (X=300050, Y=400050..402950), wierzchołek na górze w środku (X=302950, Y=401500)
        ' Na siatce 3x3 o boku 1000 m (X: 300000..303000, Y: 400000..403000) rogi górne (1,1) i (1,3) leżą poza trójkątem.
        Dim trojkat = UtworzZestawTrojkata(
            New Punkt2D(400050, 300050),
            New Punkt2D(402950, 300050),
            New Punkt2D(401500, 302950))
        Dim obszar = ObszarPobierania.ZPoligonu(trojkat, "G7")
        Dim zasieg = obszar.ZasiegWUkladzie(uklad)
        Dim siatka As New Siatka(zasieg, rozmiarPiksela:=1.0, bokSegmentuPx:=1000)

        Assert.Equal(3, siatka.LiczbaWierszy)
        Assert.Equal(3, siatka.LiczbaKolumn)

        Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, uklad)

        ' Górny rząd (w=1): tylko środkowa kolumna (1,2) -> numer 2
        ' Środkowy rząd (w=2): wszystkie 3 kolumny (2,1),(2,2),(2,3) -> numery 4,5,6
        ' Dolny rząd (w=3): wszystkie 3 kolumny (3,1),(3,2),(3,3) -> numery 7,8,9
        Dim oczekiwane = {2, 4, 5, 6, 7, 8, 9}
        Dim zPlanu = plan.WymienSegmentyDoPobrania().Select(Function(s) s.NumerKolejny).ToArray()

        Assert.Equal(oczekiwane, zPlanu)
        Assert.Equal(9L, plan.LiczbaWszystkichSegmentow)
        Assert.Equal(7L, plan.LiczbaWybranychSegmentow)
        Assert.False(plan.CzyNalezyDoObszaru(1, 1))
        Assert.False(plan.CzyNalezyDoObszaru(1, 3))
        Assert.True(plan.CzyNalezyDoObszaru(1, 2))
        Assert.Equal(2L, plan.LiczbaPominietychSegmentow)
        Assert.InRange(plan.OszczednoscProcent, 22.0, 22.3)

        ' Zgodność z FiltremPominieciaSegmentow
        Dim filtr = plan.FiltrPominieciaSegmentow()
        Assert.NotNull(filtr)
        For w = 1 To 3
            For k = 1 To 3
                Dim czyWybrany = oczekiwane.Contains(siatka.NumerKolejny(w, k))
                Assert.Equal(Not czyWybrany, filtr(w, k))
            Next
        Next
    End Sub

    <Fact>
    Public Sub DwaRozneTrojkatyOTejSamejObwiedni_RozneNumeryIRoznyIdentyfikatorPlanu()
        Dim uklad = UkladWspolrzednych.Pl1992
        Dim siatka As New Siatka(New Zasieg(300000, 400000, 303000, 403000), rozmiarPiksela:=1.0, bokSegmentuPx:=1000)

        ' Trójkąt A: podstawa na dole, wierzchołek na górze (pomija 1,1 i 1,3 -> 7 segmentów)
        Dim trojkatA = UtworzZestawTrojkata(
            New Punkt2D(400050, 300050),
            New Punkt2D(402950, 300050),
            New Punkt2D(401500, 302950))
        ' Trójkąt B: podstawa na górze, wierzchołek na dole (pomija 3,1 i 3,3 -> 7 segmentów)
        Dim trojkatB = UtworzZestawTrojkata(
            New Punkt2D(400050, 302950),
            New Punkt2D(402950, 302950),
            New Punkt2D(401500, 300050))

        Dim planA = PlanSegmentowObszaru.Utworz(ObszarPobierania.ZPoligonu(trojkatA, "A"), siatka, uklad)
        Dim planB = PlanSegmentowObszaru.Utworz(ObszarPobierania.ZPoligonu(trojkatB, "B"), siatka, uklad)

        Assert.Equal(planA.LiczbaWybranychSegmentow, planB.LiczbaWybranychSegmentow)
        Dim numeryA = planA.WymienSegmentyDoPobrania().Select(Function(s) s.NumerKolejny).ToArray()
        Dim numeryB = planB.WymienSegmentyDoPobrania().Select(Function(s) s.NumerKolejny).ToArray()
        Assert.NotEqual(numeryA, numeryB)
        Assert.NotEqual(planA.IdentyfikatorPlanu, planB.IdentyfikatorPlanu)

        ' Zmiana samej nazwy obszaru nie może zmieniać identyfikatora planu
        Dim planARenamed = PlanSegmentowObszaru.Utworz(ObszarPobierania.ZPoligonu(trojkatA, "Inna nazwa"), siatka, uklad)
        Assert.Equal(planA.IdentyfikatorPlanu, planARenamed.IdentyfikatorPlanu)
    End Sub

    <Fact>
    Public Sub ProstokatOTychSamychXYCoPoligon_PobieraPelnaSiatkeBezStarejMaski()
        Dim uklad = UkladWspolrzednych.Pl1992
        Dim zasieg As New Zasieg(300000, 400000, 303000, 403000)
        Dim siatka As New Siatka(zasieg, rozmiarPiksela:=1.0, bokSegmentuPx:=1000)

        Dim prostokat = ObszarPobierania.ZProstokata(zasieg, uklad)
        Dim planProstokat = PlanSegmentowObszaru.Utworz(prostokat, siatka, uklad)

        Assert.Null(planProstokat.FiltrPominieciaSegmentow())
        Assert.Equal(9L, planProstokat.LiczbaWybranychSegmentow)
        Assert.Equal(0.0, planProstokat.OszczednoscProcent)
        Assert.Equal(Enumerable.Range(1, 9).ToArray(),
                     planProstokat.WymienSegmentyDoPobrania().Select(Function(s) s.NumerKolejny).ToArray())
    End Sub

    <Fact>
    Public Sub PoligonZDziura_PomijaSegmentWewnatrzOtworu()
        Dim uklad = UkladWspolrzednych.Pl1992
        Dim obrys As New PierscienPoligonu({
            New Punkt2D(400100, 300100),
            New Punkt2D(402900, 300100),
            New Punkt2D(402900, 302900),
            New Punkt2D(400100, 302900)
        })
        ' Otwór obejmuje w całości środkowy segment (2,2): X:301000..302000, Y:401000..402000
        Dim otwor As New PierscienPoligonu({
            New Punkt2D(400950, 300950),
            New Punkt2D(402050, 300950),
            New Punkt2D(402050, 302050),
            New Punkt2D(400950, 302050)
        })
        Dim wlk As New Wielokat(obrys, {otwor})
        Dim zestaw As New ZestawPoligonow({wlk}) With {.WykrytyUklad = RodzinaUkladuPoligonu.Pl1992}

        Dim siatka As New Siatka(New Zasieg(300000, 400000, 303000, 403000), rozmiarPiksela:=1.0, bokSegmentuPx:=1000)
        Dim plan = PlanSegmentowObszaru.Utworz(ObszarPobierania.ZPoligonu(zestaw), siatka, uklad)

        Assert.False(plan.CzyNalezyDoObszaru(2, 2))
        Assert.Equal(8L, plan.LiczbaWybranychSegmentow)
        Assert.DoesNotContain(5, plan.WymienSegmentyDoPobrania().Select(Function(s) s.NumerKolejny))
    End Sub

    <Fact>
    Public Sub PolaczFiltry_ZwracaCzescWspolnaPlanuIAtlasu()
        Dim uklad = UkladWspolrzednych.Pl1992
        Dim trojkat = UtworzZestawTrojkata(
            New Punkt2D(400050, 300050),
            New Punkt2D(402950, 300050),
            New Punkt2D(401500, 302950))
        Dim siatka As New Siatka(New Zasieg(300000, 400000, 303000, 403000), rozmiarPiksela:=1.0, bokSegmentuPx:=1000)
        Dim plan = PlanSegmentowObszaru.Utworz(ObszarPobierania.ZPoligonu(trojkat), siatka, uklad)

        ' Dodatkowy filtr (np. Atlas PDF) chce tylko wiersz 1 i 2 (pomija wiersz 3)
        Dim filtrAtlasu As Func(Of Integer, Integer, Boolean) = Function(w, k) w = 3
        Dim polaczony = plan.PolaczFiltry(filtrAtlasu)

        ' Segment (1,1) pominięty przez plan; (3,2) pominięty przez atlas; (1,2) oraz (2,1..3) pobrane
        Assert.True(polaczony(1, 1))
        Assert.True(polaczony(3, 2))
        Assert.False(polaczony(1, 2))
        Assert.False(polaczony(2, 1))
    End Sub

    <Fact>
    Public Sub Korytarz_PlanZgodnyZMetodaSegmentyKorytarza()
        Dim uklad = UkladWspolrzednych.Pl1992
        Dim korytarz As New Korytarz With {.SzerokoscMetry = 300, .Nazwa = "Testowy"}
        korytarz.DodajLinie({New PunktGeo(50.86, 16.7), New PunktGeo(50.88, 16.74)})

        Dim obszar = ObszarPobierania.ZKorytarza(korytarz)
        Dim siatka As New Siatka(obszar.ZasiegWUkladzie(uklad), rozmiarPiksela:=1.0, bokSegmentuPx:=500)
        Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, uklad)

        Dim oczekiwane = korytarz.Segmenty(siatka, uklad).OrderBy(Function(x) x).Select(Function(x) x + 1).ToArray()
        Dim zPlanu = plan.WymienSegmentyDoPobrania().Select(Function(s) s.NumerKolejny).ToArray()

        Assert.Equal(oczekiwane, zPlanu)
        Assert.Equal(CLng(oczekiwane.Length), plan.LiczbaWybranychSegmentow)
    End Sub

    <Fact>
    Public Sub DuzyObszarProstokatny_LiczySegmentyNaLongBezPrzepelnienia()
        Dim uklad = UkladWspolrzednych.Pl1992
        ' 100 000 x 100 000 segmentów -> 10^10 > Integer.MaxValue
        Dim siatka As New Siatka(New Zasieg(0, 0, 10000000, 10000000), rozmiarPiksela:=0.1, bokSegmentuPx:=1000)
        Dim plan = PlanSegmentowObszaru.Utworz(ObszarPobierania.ZProstokata(siatka.Obszar, uklad), siatka, uklad)

        Assert.Equal(10000000000L, plan.LiczbaWszystkichSegmentow)
        Assert.Equal(10000000000L, plan.LiczbaWybranychSegmentow)
        Assert.Equal(0L, plan.LiczbaPominietychSegmentow)
    End Sub

    <Fact>
    Public Sub AdapterWspolrzednych_ZachowujeKonwencjeGeodezyjna()
        Dim geo As New PunktGeo(50.86, 16.71)
        Dim p2d = ObszarPobierania.GeoDoPunktu2D(geo)
        Assert.Equal(16.71, p2d.Wschod)
        Assert.Equal(50.86, p2d.Polnoc)
        Assert.Equal(geo.Szerokosc, ObszarPobierania.Punkt2DDoGeo(p2d).Szerokosc)
        Assert.Equal(geo.Dlugosc, ObszarPobierania.Punkt2DDoGeo(p2d).Dlugosc)

        Dim xy As New PunktXY(350000, 420000)
        Dim p2dXy = ObszarPobierania.XyDoPunktu2D(xy)
        Assert.Equal(420000.0, p2dXy.Wschod)
        Assert.Equal(350000.0, p2dXy.Polnoc)
        Assert.Equal(xy.X, ObszarPobierania.Punkt2DDoXy(p2dXy).X)
        Assert.Equal(xy.Y, ObszarPobierania.Punkt2DDoXy(p2dXy).Y)
    End Sub

    ''' <summary>PD-05: obwiednia z samych narożników pomijała wygięcie boku prostokąta w innym układzie (tu ponad 3 km).</summary>
    <Fact>
    Public Sub ZasiegProstokataWInnymUkladzie_ObejmujeSrodkiBokow()
        Dim obszar = ObszarPobierania.ZProstokata(New Zasieg(52, 16, 53, 22), UkladWspolrzednych.Wgs84)
        Dim zasieg = obszar.ZasiegWUkladzie(UkladWspolrzednych.PL1992)
        Dim srodekDolu = UkladWspolrzednych.PL1992.ZWgs84(52, 19)
        Assert.True(zasieg.XDol <= srodekDolu.X, $"{zasieg.XDol} > {srodekDolu.X}")
    End Sub

End Class

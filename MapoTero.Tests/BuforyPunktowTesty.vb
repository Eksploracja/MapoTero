Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core
Imports Xunit

Public Class BuforyPunktowTesty

    <Fact>
    Public Sub KoloOdfiltrowujeNaroznikiSiatki()
        Dim srodek = UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(500000, 500000))
        Dim kolo = ObszarPobierania.ZKola(srodek, 1200.0, "Ślęża")
        Dim z = kolo.ZasiegWUkladzie(UkladWspolrzednych.PL1992)
        Dim siatka = New Siatka(z, 1.0, 200)

        Dim plan = PlanSegmentowObszaru.Utworz(kolo, siatka, UkladWspolrzednych.PL1992)

        Assert.True(plan.LiczbaWybranychSegmentow > 0)
        Assert.True(plan.LiczbaWybranychSegmentow < plan.LiczbaWszystkichSegmentow)

        Dim json = GeometriaSesji.DoJson(kolo)
        Dim odczyt = GeometriaSesji.ZJson(json)
        Assert.Equal(RodzajObszaruPobierania.Kolo, odczyt.Rodzaj)
        Assert.Equal(1200.0, odczyt.PromienMetry)
    End Sub

    <Fact>
    Public Sub OddalonePunktyNieTworzaLacznikowIDeduplikujaNakladajaceKola()
        Dim p1 = UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(500000, 500000))
        Dim p2 = UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(500100, 500100)) ' nakłada się z p1
        Dim p3 = UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(505000, 505000)) ' 5 km dalej

        Dim obszar = ObszarPobierania.ZPunktow({p1, p2, p3}, 600.0, "Punkty GPX")
        Dim siatka = New Siatka(New Zasieg(499000, 499000, 506000, 506000), 1.0, 1000)

        Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, UkladWspolrzednych.PL1992)
        Dim indeksy = plan.WymienSegmentyDoPobrania().Select(Function(s) s.NumerKolejny).ToList()

        Assert.Equal(indeksy.Distinct().Count(), indeksy.Count)
        ' Środek między p1 a p3 nie może być wybrany (brak łącznika)
        Assert.False(plan.CzyNalezyDoObszaru(4, 4))

        Dim json = GeometriaSesji.DoJson(obszar)
        Dim odczyt = GeometriaSesji.ZJson(json)
        Assert.Equal(RodzajObszaruPobierania.Punkty, odczyt.Rodzaj)
        Assert.Equal(3, odczyt.PunktyWgs84.Count)
    End Sub

End Class

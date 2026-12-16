Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core
Imports Xunit

Public Class SzkicObszaruTesty

    <Fact>
    Public Sub WielobokMaTrzyStanyWykrywaSamoprzecieciaIObslugujeCofanie()
        Dim s As New SzkicObszaru(TypSzkicuObszaru.Wielobok)
        Assert.Equal(StanSzkicuObszaru.Nieukonczony, s.Stan)

        ' Rysujemy klepsydrę (samoprzecięcie po zamknięciu)
        s.DodajPunkt(New PunktGeo(52.0, 20.0))
        s.DodajPunkt(New PunktGeo(52.1, 20.1))
        s.DodajPunkt(New PunktGeo(52.1, 20.0))
        s.DodajPunkt(New PunktGeo(52.0, 20.1))
        Assert.True(s.Zakoncz())
        Assert.Equal(StanSzkicuObszaru.Niepoprawny, s.Stan)
        Assert.NotEmpty(s.PrzecinajaceBoki())

        ' Przesunięcie wierzchołka naprawia wielobok do prostego kwadratu
        s.PrzesunWierzcholek(1, New PunktGeo(52.0, 20.1))
        s.PrzesunWierzcholek(3, New PunktGeo(52.1, 20.0))
        ' Dla (52.0,20.0)->(52.0,20.1)->(52.1,20.0)->(52.1,20.1) nadal jest krzyż, więc ustawmy obieg zgodny:
        s.PrzesunWierzcholek(2, New PunktGeo(52.1, 20.1))
        s.PrzesunWierzcholek(3, New PunktGeo(52.1, 20.0))
        Assert.Equal(StanSzkicuObszaru.Poprawny, s.Stan)
        Assert.Empty(s.PrzecinajaceBoki())

        Dim obszar = s.BudujObszar()
        Assert.Equal(RodzajObszaruPobierania.Poligon, obszar.Rodzaj)
        Assert.True(obszar.Poprawny)

        ' Cofnięcie przywraca poprzedni stan, a usunięcie dwóch wierzchołków wraca do stanu Nieukonczony
        Assert.True(s.Cofnij())
        Assert.True(s.UsunWierzcholek(0))
        Assert.True(s.UsunWierzcholek(0))
        Assert.Equal(StanSzkicuObszaru.Nieukonczony, s.Stan)
    End Sub

    <Fact>
    Public Sub SzkicZObszaruOdtwarzaProstyWielobokIKolo()
        Dim p = New PierscienPoligonu({
            New Punkt2D(20.0, 52.0),
            New Punkt2D(20.1, 52.0),
            New Punkt2D(20.1, 52.1),
            New Punkt2D(20.0, 52.1)
        })
        Dim z = New ZestawPoligonow({New Wielokat(p, Nothing)}) With {.WykrytyUklad = RodzinaUkladuPoligonu.Wgs84}
        Dim obszarPoli = ObszarPobierania.ZPoligonu(z, "Las")

        Dim szkicPoli = SzkicObszaru.ZObszaru(obszarPoli)
        Assert.NotNull(szkicPoli)
        Assert.Equal(StanSzkicuObszaru.Poprawny, szkicPoli.Stan)
        Assert.Equal(4, szkicPoli.Punkty.Count)

        Dim szkicKola As New SzkicObszaru(TypSzkicuObszaru.Kolo, 1500.0)
        szkicKola.DodajPunkt(New PunktGeo(51.1, 17.0))
        Assert.Equal(StanSzkicuObszaru.Poprawny, szkicKola.Stan)
        Dim kolo = szkicKola.BudujObszar()
        Assert.Equal(RodzajObszaruPobierania.Kolo, kolo.Rodzaj)
        Assert.Equal(1500.0, kolo.PromienMetry)
    End Sub

End Class

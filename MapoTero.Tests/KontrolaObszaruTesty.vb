Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core
Imports Xunit

''' <summary>Zabezpieczenia przed ogromnymi zadaniami (ręczne testy 2026-12-11: B7, J21/B3).</summary>
Public Class KontrolaObszaruTesty

    <Fact>
    Public Sub ZwyklyZasiegPl1992JestPoprawny()
        Assert.Equal("", KontrolaObszaru.BladZasieguUkladu(New Zasieg(339000, 341000, 339500.5, 341500), False))
    End Sub

    <Fact>
    Public Sub DopisaneCyfryWXSaOdrzucane()
        ' przypadek z testu J21: do starej wartości dopisano nową
        Dim blad = KontrolaObszaru.BladZasieguUkladu(New Zasieg(339000, 341000, 339990339500.5, 341500), False)
        Assert.Contains("poza zakresem", blad)
    End Sub

    <Fact>
    Public Sub ZbytDlugiBokJestOdrzucany()
        Dim blad = KontrolaObszaru.BladZasieguUkladu(New Zasieg(0, 5000000, 3000000, 5100000), False)
        Assert.Contains("km", blad)
    End Sub

    <Fact>
    Public Sub WspolrzedneGeograficzneSprawdzaneWStopniach()
        Assert.Equal("", KontrolaObszaru.BladZasieguUkladu(New Zasieg(50, 19, 51, 20), True))
        Assert.NotEqual("", KontrolaObszaru.BladZasieguUkladu(New Zasieg(50, 19, 95, 20), True))
        Assert.NotEqual("", KontrolaObszaru.BladZasieguUkladu(New Zasieg(50, 19, 51, 200), True))
    End Sub

    <Fact>
    Public Sub DuzePobieranieWymagaPotwierdzenia()
        Assert.False(KontrolaObszaru.WymagaPotwierdzenia(48))
        Assert.False(KontrolaObszaru.WymagaPotwierdzenia(KontrolaObszaru.ProgPotwierdzeniaSegmentow))
        Assert.True(KontrolaObszaru.WymagaPotwierdzenia(360000))
        Assert.Contains("360", KontrolaObszaru.PytanieODuzePobieranie(360000))
    End Sub

End Class

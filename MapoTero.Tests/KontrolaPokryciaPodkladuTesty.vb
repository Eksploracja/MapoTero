Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class KontrolaPokryciaPodkladuTesty

    <Fact>
    Public Sub Podklad_PrzezroczystoscINakladkaNieUdajaDanych()
        Dim warstwa As New WarstwaWybrana With {.Adres = "historia", .Nazwa = "arkusz"}
        Dim kontrola As New KontrolaPokryciaPodkladu({warstwa}, New Zasieg(0, 0, 2, 1))
        Dim grupa As New GrupaZapytania With {.Adres = warstwa.Adres}
        grupa.Warstwy.Add(warstwa.Nazwa)
        Dim segment As New Zasieg(0, 0, 2, 2)

        ' Prawa kolumna wystaje poza zaznaczenie, a czarny piksel bez alfa jest przezroczysty.
        Assert.False(kontrola.ZawieraDane(grupa, {0, -1, 0, -1}, segment, 2))
        Assert.False(kontrola.ZawieraDane(grupa, {&H200FF00, 0, &H1FFFFFF, 0}, segment, 2))
        Assert.True(kontrola.ZawieraDane(grupa, {-1, 0, 0, 0}, segment, 2))
        grupa.Adres = "cieniowanie"
        Assert.False(kontrola.ZawieraDane(grupa, {-1, -1, -1, -1}, segment, 2))
    End Sub

    <Fact>
    Public Sub Podklad_BrakPotwierdzaTylkoKompletSegmentowTakzePoPonowieniu()
        Dim kontrola As New KontrolaPokryciaPodkladu({New WarstwaWybrana With {.Adres = "historia", .Nazwa = "arkusz"}},
                                                     New Zasieg(0, 0, 2, 2))
        Dim zadanie As New ZadaniePobierania With {.KontrolaPodkladu = kontrola}
        Dim ponowienie = PobieranieSegmentow.KopiaDoUzupelnienia(zadanie, 1, 30, 2, 1)

        kontrola.ZapiszWynik("seg_1.png", False)
        Assert.False(kontrola.PotwierdzonoBrak(2))
        ponowienie.KontrolaPodkladu.ZapiszWynik("seg_2.png", False)
        Assert.True(kontrola.PotwierdzonoBrak(2))
        ponowienie.KontrolaPodkladu.ZapiszWynik("seg_2.png", True)
        Assert.False(kontrola.PotwierdzonoBrak(2))
    End Sub

End Class

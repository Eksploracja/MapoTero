'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports MapoTero.Core
Imports Xunit

Public Class OdnosnikWarstwyTesty

    <Fact>
    Public Sub TenSamRozrozniaTypIWielkoscLiterWarstwyAleNieZbioru()
        Dim a = New OdnosnikWarstwy("Orto_GUGiK", "Raster", TypUslugiMapowej.Wms, "Orto")
        Dim b = New OdnosnikWarstwy("orto_gugik", "Raster", TypUslugiMapowej.Wms, "Orto inny alias")
        Dim c = New OdnosnikWarstwy("Orto_GUGiK", "raster", TypUslugiMapowej.Wms, "Orto")
        Dim d = New OdnosnikWarstwy("Orto_GUGiK", "Raster", TypUslugiMapowej.Wmts, "Orto")

        Assert.True(a.TenSam(b))
        Assert.Equal(a.GetHashCode(), b.GetHashCode())
        Assert.False(a.TenSam(c))
        Assert.False(a.TenSam(d))
    End Sub

    <Fact>
    Public Sub IndeksRozrozniaDwaZbioryOTejSamejNazwieWarstwy()
        Dim p1 As New PlikWarstw With {.Adres = "https://serwer1.example/wms", .Typ = TypUslugiMapowej.Wms}
        p1.Warstwy.Add(New WarstwaMapy With {.Nazwa = "Raster", .Tytul = "Orto 1"})

        Dim p2 As New PlikWarstw With {.Adres = "https://serwer2.example/wms", .Typ = TypUslugiMapowej.Wms}
        p2.Warstwy.Add(New WarstwaMapy With {.Nazwa = "Raster", .Tytul = "Orto 2"})

        Dim indeks As New IndeksWarstwZbiorow()
        indeks.DodajZbior("zbior_a", p1)
        indeks.DodajZbior("zbior_b", p2)

        Dim d1 = indeks.Dopasuj(New OdnosnikWarstwy("zbior_a", "Raster", TypUslugiMapowej.Wms))
        Dim d2 = indeks.Dopasuj(New OdnosnikWarstwy("zbior_b", "Raster", TypUslugiMapowej.Wms))

        Assert.True(d1.Dostepna)
        Assert.True(d2.Dostepna)
        Assert.Equal("https://serwer1.example/wms", d1.Plik.Adres)
        Assert.Equal("https://serwer2.example/wms", d2.Plik.Adres)
        Assert.Equal("Orto 1", d1.EtykietaWyswietlana)
        Assert.Equal("Orto 2", d2.EtykietaWyswietlana)
    End Sub

    <Fact>
    Public Sub IndeksOznaczaZmianeTypuLubBrakWarstwyJakoNiedostepna()
        Dim p As New PlikWarstw With {.Adres = "https://nowy-adres.example/wms", .Typ = TypUslugiMapowej.Wms}
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "orto", .Tytul = "Nowa etykieta"})

        Dim indeks As New IndeksWarstwZbiorow()
        indeks.DodajZbior("moj_serwer", p)

        ' Zmiana samego adresu przy tym samym zbiorze, warstwie i typie zachowuje dopasowanie
        Dim ok = indeks.Dopasuj(New OdnosnikWarstwy("moj_serwer", "orto", TypUslugiMapowej.Wms, "Stara etykieta"))
        Assert.True(ok.Dostepna)
        Assert.Equal("https://nowy-adres.example/wms", ok.Plik.Adres)

        ' Zmiana typu usługi daje status niedostępnej
        Dim zlyTyp = indeks.Dopasuj(New OdnosnikWarstwy("moj_serwer", "orto", TypUslugiMapowej.Wmts, "Stara etykieta"))
        Assert.False(zlyTyp.Dostepna)

        ' Brak definicji zbioru lub warstwy daje status niedostępnej
        Dim brakZbioru = indeks.Dopasuj(New OdnosnikWarstwy("nieistniejacy", "orto", TypUslugiMapowej.Wms, "Stara etykieta"))
        Assert.False(brakZbioru.Dostepna)
        Assert.Equal("Stara etykieta", brakZbioru.EtykietaWyswietlana)
    End Sub

    <Fact>
    Public Sub IndeksStosujeAliasZKataloguJakoEtykieteWyswietlana()
        Dim p As New PlikWarstw With {.Adres = "https://serwer.example/wms", .Typ = TypUslugiMapowej.Wms}
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "Raster", .Tytul = "Surowa nazwa"})

        Dim indeks As New IndeksWarstwZbiorow()
        indeks.DodajZbior("orto_gugik", p)

        Dim dopas = indeks.Dopasuj(New OdnosnikWarstwy("orto_gugik", "Raster", TypUslugiMapowej.Wms, "Stary alias"),
                                   etykietaZKatalogu:="Ortofotomapa standardowa")

        Assert.True(dopas.Dostepna)
        Assert.Equal("Ortofotomapa standardowa", dopas.EtykietaWyswietlana)
    End Sub

End Class

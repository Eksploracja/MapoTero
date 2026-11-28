'Copyright (C) <2026>  pajakt
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System
Imports System.Text
Imports MapoTero.Core
Imports Xunit

Public Class DetektorSegmentowTesty

    <Fact>
    Public Sub CzyPustyBialy_KafelCzystoBialy_ZwracaTrue()
        ' Kafel 100x100 czysto biały
        Dim piksele(9999) As Integer
        Dim bialy = &HFF000000 Or (&HFF << 16) Or (&HFF << 8) Or &HFF
        For i = 0 To piksele.Length - 1
            piksele(i) = bialy
        Next

        Assert.True(DetektorSegmentow.CzyPustyBialy(piksele))
    End Sub

    <Fact>
    Public Sub CzyPustyBialy_KafelBialyZCienkaLiniaDzialki_ZwracaFalse()
        ' Kafel 100x100 biały z cienką czarną linią granicy działki (np. 10 pikseli na 10000)
        Dim piksele(9999) As Integer
        Dim bialy = &HFF000000 Or (&HFF << 16) Or (&HFF << 8) Or &HFF
        For i = 0 To piksele.Length - 1
            piksele(i) = bialy
        Next

        ' Cienka granica działki - 10 pikseli o kolorze brązowym/czarnym
        Dim czarny = &HFF000000
        For i = 500 To 509
            piksele(i) = czarny
        Next

        ' Detektor ma natychmiast rozpoznać, że kafel ma treść!
        Assert.False(DetektorSegmentow.CzyPustyBialy(piksele))
    End Sub

    <Fact>
    Public Sub MonitorKafliXyz_PowtarzajacaSiePlansza_WykrywaBlokade()
        Dim monitor As New MonitorKafliXyz With {.ProgPowtorzen = 3}

        ' Symulujemy pobranie planszy błędu z serwera (np. obrazek 100 bajtów "Access Blocked")
        Dim planszaBledu = Encoding.UTF8.GetBytes("BLOCKED_TILE_WATERMARK_PNG_SIMULATION_BYTES")
        Dim normalnyKafel1 = Encoding.UTF8.GetBytes("TILE_COORD_10_20_MAP_CONTENT_A")
        Dim normalnyKafel2 = Encoding.UTF8.GetBytes("TILE_COORD_10_21_MAP_CONTENT_B")

        Dim powtorzenia As Integer = 0
        ' Kafel 1 - normalny
        Assert.False(monitor.ZarejestrujISprawdzCzyBlokada(normalnyKafel1, 10, 20, 15, powtorzenia))
        Assert.Equal(1, powtorzenia)

        ' Kafel 2 - normalny
        Assert.False(monitor.ZarejestrujISprawdzCzyBlokada(normalnyKafel2, 10, 21, 15, powtorzenia))
        Assert.Equal(1, powtorzenia)

        ' Kafel 3 - plansza błędu pod współrzędną (15, 30)
        Assert.False(monitor.ZarejestrujISprawdzCzyBlokada(planszaBledu, 15, 30, 15, powtorzenia))
        Assert.Equal(1, powtorzenia)

        ' Kafel 4 - ta sama plansza pod współrzędną (15, 31) -> 2. powtórzenie
        Assert.False(monitor.ZarejestrujISprawdzCzyBlokada(planszaBledu, 15, 31, 15, powtorzenia))
        Assert.Equal(2, powtorzenia)

        ' Kafel 5 - ta sama plansza pod współrzędną (15, 32) -> 3. powtórzenie (osiągnięcie progu!)
        Assert.True(monitor.ZarejestrujISprawdzCzyBlokada(planszaBledu, 15, 32, 15, powtorzenia))
        Assert.Equal(3, powtorzenia)
    End Sub

    <Fact>
    Public Sub OcenObrazPodgladu_BladLubBrakPikseli_ZwracaBlad()
        Dim w As New WarstwaWybrana With {.Nazwa = "Raster_25_1965", .Adres = "https://serwer/wms"}

        Dim wynikBledu = DetektorSegmentow.OcenObrazPodgladu(w, Nothing, "HTTP 500")
        Assert.Equal(StanPodgladuWarstwy.Blad, wynikBledu.Stan)
        Assert.Equal("HTTP 500", wynikBledu.Komunikat)

        Dim wynikBraku = DetektorSegmentow.OcenObrazPodgladu(w, Array.Empty(Of Integer)(), "")
        Assert.Equal(StanPodgladuWarstwy.Blad, wynikBraku.Stan)
        Assert.NotEmpty(wynikBraku.Komunikat)
    End Sub

    <Fact>
    Public Sub OcenObrazPodgladu_BialyPodklad_ZwracaPustyObraz_ATrescLubNakladka_ZwracaPoprawny()
        Dim biale(99) As Integer
        Array.Fill(biale, &HFFFFFFFF)

        Dim podklad As New WarstwaWybrana With {.Nazwa = "Raster_25_1965", .Zbior = "topo_1965", .Adres = "https://serwer/wms"}
        Dim ocenaPustego = DetektorSegmentow.OcenObrazPodgladu(podklad, biale, "")
        Assert.Equal(StanPodgladuWarstwy.PustyObraz, ocenaPustego.Stan)
        Assert.Contains("pusty", ocenaPustego.Komunikat)

        ' Nakładka z biało/przezroczystym wycinkiem nie powinna być oznaczana jako pusty błąd serwera
        Dim nakladkaFlaga As New WarstwaWybrana With {.Nazwa = "szlaki", .Adres = "https://serwer/wms", .Nakladka = True}
        Assert.Equal(StanPodgladuWarstwy.Poprawny, DetektorSegmentow.OcenObrazPodgladu(nakladkaFlaga, biale, "").Stan)

        Dim nakladkaKatalog As New WarstwaWybrana With {.Nazwa = "dzialki", .Zbior = "dzialki_ewid_EGIB", .Adres = "https://serwer/wms"}
        Assert.Equal(StanPodgladuWarstwy.Poprawny, DetektorSegmentow.OcenObrazPodgladu(nakladkaKatalog, biale, "").Stan)

        ' Podkład z rzeczywistą treścią zwraca stan Poprawny
        Dim zTrescia = CType(biale.Clone(), Integer())
        For i = 0 To 9
            zTrescia(i) = &HFF102030
        Next
        Assert.Equal(StanPodgladuWarstwy.Poprawny, DetektorSegmentow.OcenObrazPodgladu(podklad, zTrescia, "").Stan)
    End Sub

    <Fact>
    Public Sub RejestrStanuPodgladuWarstw_KolorujeDrzewoIDeduplikujeKomunikaty()
        Dim rejestr As New RejestrStanuPodgladuWarstw()
        Dim adres = "https://serwer.test/wms"
        Dim nazwa = "warstwa1"

        ' Poprawna warstwa jest zielona w drzewie tylko wtedy, gdy ma zaznaczony haczyk
        Assert.False(rejestr.Zarejestruj(adres, nazwa, New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.Poprawny)))
        Assert.Equal(StanPodgladuWarstwy.Poprawny, rejestr.StanDlaDrzewa(adres, nazwa, zaznaczona:=True).Stan)
        Assert.Equal(StanPodgladuWarstwy.Nieznany, rejestr.StanDlaDrzewa(adres, nazwa, zaznaczona:=False).Stan)

        ' Pierwszy błąd powinien trafić do dziennika komunikatów, powtórzenie tego samego błędu już nie
        Assert.True(rejestr.Zarejestruj(adres, nazwa, New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.Blad, "timeout")))
        Assert.False(rejestr.Zarejestruj(adres, nazwa, New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.Blad, "timeout")))
        ' Po zdjęciu haczyka błąd w katalogu pozostaje widoczny
        Assert.Equal(StanPodgladuWarstwy.Blad, rejestr.StanDlaDrzewa(adres, nazwa, zaznaczona:=False).Stan)

        ' Po odzyskaniu łączności warstwa wraca do stanu Poprawny, a kolejny błąd w przyszłości znów się zaloguje
        Assert.False(rejestr.Zarejestruj(adres, nazwa, New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.Poprawny)))
        Assert.Equal(StanPodgladuWarstwy.Poprawny, rejestr.Pobierz(adres, nazwa).Stan)
        Assert.True(rejestr.Zarejestruj(adres, nazwa, New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.Blad, "timeout")))
    End Sub

End Class

'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports MapoTero.Core
Imports Xunit

Public Class SzablonyMapTesty

    <Fact>
    Public Sub Kreator_DopasowujeBokSegmentuDoObszaruIZachowujePiksel()
        Dim obszar As New Zasieg(500000, 500000, 500070, 500100)
        Assert.Equal(64, ZarzadcaSzablonow.BokSegmentuKreatora(obszar, 60))
        Assert.Equal(400, ZarzadcaSzablonow.BokSegmentuKreatora(obszar, 0.25))
        Assert.Equal(1024, ZarzadcaSzablonow.BokSegmentuKreatora(obszar, 0.05))
    End Sub

    <Fact>
    Public Sub ZmianyWygladu_ZachowujaRozniceMiedzySkalami()
        Dim przed As New ZestawWarstw()
        przed.Dodaj("cien", 65, "test", "NMT")
        Dim po = przed.Kopia()
        po(0).Krycie = 45
        po(0).TrybMieszania = TrybMieszania.Mnozenie
        Assert.True(przed.TaSamaKompozycja(po))
        Dim zmiany As New ZestawWarstw.ZmianyWygladu()
        zmiany.Zapisz(przed, po)
        Dim przegladowa As New ZestawWarstw()
        przegladowa.Dodaj("cien", 45, "test", "NMT")
        zmiany.Zastosuj(przegladowa)
        Assert.Equal(25, przegladowa(0).Krycie)
        Assert.Equal(TrybMieszania.Mnozenie, przegladowa(0).TrybMieszania)
    End Sub

    <Fact>
    Public Sub ZarzadcaSzablonow_PobierzDomyslne_ZwracaGotoweSzablony()
        Dim szablony = ZarzadcaSzablonow.PobierzDomyslne()
        Assert.NotNull(szablony)
        Assert.True(szablony.Count >= 5, "Powinno być co najmniej 5 predefiniowanych szablonów.")

        For Each s In szablony
            Assert.False(String.IsNullOrWhiteSpace(s.Id), "Szablon musi mieć Id.")
            Assert.False(String.IsNullOrWhiteSpace(s.Nazwa), "Szablon musi mieć nazwę.")
            Assert.False(String.IsNullOrWhiteSpace(s.Opis), "Szablon musi mieć opis.")
            Assert.True(s.DomyslnyPiksel > 0, "Rozmiar piksela musi być większy od 0.")
        Next
    End Sub

    <Fact>
    Public Sub ZarzadcaSzablonow_PobierzDlaCelu_FiltrujeZgodnieZPrzeznaczeniem()
        Dim dlaGarmina = ZarzadcaSzablonow.PobierzDlaCelu(CelMapy.OdbiornikGarmin)
        Assert.Contains(dlaGarmina, Function(s) s.Id = "piesza_gory")
        Assert.Contains(dlaGarmina, Function(s) s.Id = "rower_mtb")

        Dim dlaCad = ZarzadcaSzablonow.PobierzDlaCelu(CelMapy.ProjektCadGis)
        Assert.Contains(dlaCad, Function(s) s.Id = "dzialka_kataster")
        Assert.Contains(dlaCad, Function(s) s.Id = "dziedzictwo")
    End Sub

    <Fact>
    Public Sub ZarzadcaSzablonow_ZastosujSzablon_PoprawnieWypelniaZestawWarstw()
        Dim sPiesza = ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory")
        Assert.NotNull(sPiesza)

        Dim zestaw As New ZestawWarstw()
        Dim zrodla As New Dictionary(Of String, PlikWarstw)()
        zrodla("TOPO_WMTS") = New PlikWarstw With {.Adres = "https://mapy.geoportal.gov.pl/wss/service/WMTS/guest/wmts/TOPO", .Typ = TypUslugiMapowej.Wmts}
        zrodla("numer_mod_terenu_cieniowanie_WMTS") = New PlikWarstw With {.Adres = "https://mapy.geoportal.gov.pl/wss/service/PZGIK/NMT/GRID1/WMTS/ShadedRelief", .Typ = TypUslugiMapowej.Wmts}
        zrodla("Waymarked_Trails") = New PlikWarstw With {.Adres = "https://tile.waymarkedtrails.org/hiking/{z}/{x}/{y}.png", .Typ = TypUslugiMapowej.Xyz}

        ZarzadcaSzablonow.ZastosujSzablon(sPiesza, zestaw, zrodla)

        Assert.Equal(3, zestaw.Liczba)
        Assert.Equal("MAPA TOPOGRAFICZNA", zestaw(0).Nazwa)
        Assert.Equal(100, zestaw(0).Krycie)

        Assert.Equal("ISOK_Cien", zestaw(1).Nazwa)
        Assert.Equal(50, zestaw(1).Krycie)
        Assert.Equal(TrybMieszania.RzezbaTerenu, zestaw(1).TrybMieszania)
        Assert.True(zestaw(1).Nakladka)

        Assert.Equal("hiking", zestaw(2).Nazwa)
        Assert.Equal(100, zestaw(2).Krycie)
        Assert.True(zestaw(2).Nakladka)
    End Sub

    <Fact>
    Public Sub ZarzadcaSzablonow_SzacujParametry_ZwracaDokladneSzacunki()
        ' Obszar 10 km x 10 km w PL-1992
        Dim zasieg As New Zasieg(500000, 600000, 510000, 610000)
        ' Piksel 1 m, bok segmentu 1000 px -> siatka 10 x 10 = 100 segmentów
        Dim szacunek = ZarzadcaSzablonow.SzacujParametry(zasieg, 1.0, 1000)

        Assert.Equal(100, szacunek.LiczbaSegmentow)
        Assert.True(szacunek.SzacowanyRozmiarMb > 0)
        Assert.True(szacunek.SzacowanyCzasSekundy > 0)
        Assert.Equal(0, szacunek.PoziomOstrzezenia) ' do 120 segmentów = zielony (bezpieczny)
        Assert.Contains("s", szacunek.SformatowanyCzas())
        Assert.Contains("MB", szacunek.SformatowanyRozmiar())
    End Sub

    <Fact>
    Public Sub ZarzadcaSzablonow_DopasujFormatDocelowy_WybieraWlasciwyFormat()
        ' Wariant zawsze decyduje o formacie (dawniej ignorowany dla telefonu, wydruku i CAD)
        Assert.Equal(RodzajEksportu.MBTiles, ZarzadcaSzablonow.DopasujFormatDocelowy(CelMapy.TelefonTablet, wielopoziomowy:=True))
        Assert.Equal(RodzajEksportu.SQLiteDB, ZarzadcaSzablonow.DopasujFormatDocelowy(CelMapy.TelefonTablet, wielopoziomowy:=False))

        ' Garmin: KMZ niezależnie od liczby kafli - bez cichej zamiany na JNX powyżej 100 kafli
        Assert.Equal(RodzajEksportu.KmzGarmin, ZarzadcaSzablonow.DopasujFormatDocelowy(CelMapy.OdbiornikGarmin, wielopoziomowy:=False))
        Assert.Equal(RodzajEksportu.Jnx, ZarzadcaSzablonow.DopasujFormatDocelowy(CelMapy.OdbiornikGarmin, wielopoziomowy:=True))

        ' CAD / Druk: GeoTIFF albo MBTiles
        Assert.Equal(RodzajEksportu.GeoTiff, ZarzadcaSzablonow.DopasujFormatDocelowy(CelMapy.ProjektCadGis, wielopoziomowy:=False))
        Assert.Equal(RodzajEksportu.GeoTiff, ZarzadcaSzablonow.DopasujFormatDocelowy(CelMapy.WydrukKomputer, wielopoziomowy:=False))
        Assert.Equal(RodzajEksportu.MBTiles, ZarzadcaSzablonow.DopasujFormatDocelowy(CelMapy.WydrukKomputer, wielopoziomowy:=True))
    End Sub

    <Fact>
    Public Sub ZarzadcaSzablonow_RozszerzenieDlaRodzaju_ZwracaPoprawneRozszerzenia()
        Assert.Equal(".mbtiles", ZarzadcaSzablonow.RozszerzenieDlaRodzaju(RodzajEksportu.MBTiles))
        Assert.Equal(".kmz", ZarzadcaSzablonow.RozszerzenieDlaRodzaju(RodzajEksportu.KmzGarmin))
        Assert.Equal(".jnx", ZarzadcaSzablonow.RozszerzenieDlaRodzaju(RodzajEksportu.Jnx))
        Assert.Equal(".tif", ZarzadcaSzablonow.RozszerzenieDlaRodzaju(RodzajEksportu.GeoTiff))
    End Sub

    <Fact>
    Public Sub ZarzadcaSzablonow_SzacujParametry_DlaKorytarzaIWieluFormatow()
        Dim zasieg As New Zasieg(500000, 600000, 510000, 610000)
        Dim uklad = UkladWspolrzednych.PL1992

        ' Utwórz prosty korytarz ukośny przez obszar
        Dim p1 = uklad.DoWgs84(500000, 600000)
        Dim p2 = uklad.DoWgs84(510000, 610000)
        Dim k As New Korytarz()
        k.DodajLinie({p1, p2})
        k.SzerokoscMetry = 500

        ' Pełny prostokąt: 10 x 10 = 100 segmentów
        Dim szacunekKorytarza = ZarzadcaSzablonow.SzacujParametry(zasieg, 1.0, 1000, k, uklad, RodzajEksportu.MBTiles, True)

        Assert.True(szacunekKorytarza.CzyKorytarz)
        Assert.Equal(100, szacunekKorytarza.LiczbaSegmentowPelnych)
        Assert.True(szacunekKorytarza.LiczbaSegmentow < 100, "Korytarz powinien mieć mniej segmentów niż pełny prostokąt.")
        Assert.True(szacunekKorytarza.OszczednoscProcent > 0, "Oszczędność powinna być dodatnia.")
        Assert.True(szacunekKorytarza.SzacowanyRozmiarMbMin > 0)
        Assert.True(szacunekKorytarza.SzacowanyRozmiarMbMax >= szacunekKorytarza.SzacowanyRozmiarMbMin)
        Assert.Contains("~", szacunekKorytarza.SformatowanyPrzedzialRozmiaru())

        ' KMZ dla Garmina
        Dim szacunekKmz = ZarzadcaSzablonow.SzacujParametry(zasieg, 1.0, 1000, Nothing, uklad, RodzajEksportu.KmzGarmin, False)
        Assert.False(szacunekKmz.CzyKorytarz)
        Assert.Equal(100, szacunekKmz.LiczbaSegmentow)
        Assert.Contains("~", szacunekKmz.SformatowanyPrzedzialRozmiaru())
    End Sub

    <Fact>
    Public Sub ZalecanyZakresPowiekszen_ZaleznyOdPiksela()
        ' 0,25 m w Polsce - poziom 19 (dawniej stałe 10-16), 4 m - poziom 15
        Assert.Equal(19, ZarzadcaSzablonow.ZalecanyZakresPowiekszen(0.25, 52).Item2)
        Assert.Equal(15, ZarzadcaSzablonow.ZalecanyZakresPowiekszen(4.0, 52).Item2)
        Dim z = ZarzadcaSzablonow.ZalecanyZakresPowiekszen(1.0, 50)
        Assert.True(z.Item1 < z.Item2)
    End Sub

    <Fact>
    Public Sub ZnajdzWarstweCieniowania_PomijaPodklad()
        Dim zestaw As New ZestawWarstw()
        zestaw.Dodaj("HipsoCien")
        zestaw.Dodaj("szczyty", nakladka:=True)
        Assert.Null(ZarzadcaSzablonow.ZnajdzWarstweCieniowania(zestaw))
        zestaw.Dodaj("ISOK_Cien", krycie:=40, nakladka:=True)
        Assert.Equal("ISOK_Cien", ZarzadcaSzablonow.ZnajdzWarstweCieniowania(zestaw).Nazwa)
    End Sub

    Private Shared ReadOnly FolderWarstwTestow As String =
        IO.Path.GetFullPath(IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "warstwy"))

    <Fact>
    Public Sub Szablony_WarstwyIstniejaWZbiorachMap()
        For Each s In ZarzadcaSzablonow.PobierzDomyslne()
            For Each w In s.Warstwy.Concat(s.StopnieSkali.SelectMany(Function(st) st.Warstwy))
                Dim plik = IO.Path.Combine(FolderWarstwTestow, w.Zbior & ".txt")
                Assert.True(IO.File.Exists(plik), s.Id & ": brak zbioru " & w.Zbior)
                Assert.NotNull(PlikWarstw.Wczytaj(plik).Znajdz(w.Warstwa))
            Next
            ' Punkt próbki podglądu w Polsce
            Assert.InRange(s.ProbkaLat, 49.0, 54.9)
            Assert.InRange(s.ProbkaLon, 14.1, 24.2)
        Next
    End Sub

    <Fact>
    Public Sub Szablony_PikselNieMniejszyNizPrzydatny()
        Dim zrodla As New Dictionary(Of String, PlikWarstw)(StringComparer.OrdinalIgnoreCase)
        For Each s In ZarzadcaSzablonow.PobierzDomyslne()
            If s.Warstwy.Count = 0 Then Continue For
            For Each w In s.Warstwy
                If Not zrodla.ContainsKey(w.Zbior) Then zrodla(w.Zbior) = PlikWarstw.Wczytaj(IO.Path.Combine(FolderWarstwTestow, w.Zbior & ".txt"))
            Next
            Dim zestaw = s.UtworzZestaw(zrodla)
            Assert.True(s.DomyslnyPiksel >= ZarzadcaSzablonow.NajmniejszyPrzydatnyPiksel(zestaw) - 0.0001, s.Id)
        Next
    End Sub

    <Fact>
    Public Sub Szacunek_Garmin_KmzPonadLimit_WymagaPotwierdzenia()
        Dim zasieg As New Zasieg(500000, 600000, 520000, 620000)
        Dim s = ZarzadcaSzablonow.SzacujParametry(zasieg, 1.0, 1000, Nothing, UkladWspolrzednych.PL1992, RodzajEksportu.KmzGarmin, False)
        Assert.True(s.LiczbaSegmentow > ZarzadcaSzablonow.LimitKafliGarmin)
        Assert.True(s.WymagaPotwierdzenia)
        Assert.Contains("JNX", s.Ostrzezenie)
    End Sub

    <Fact>
    Public Sub Szacunek_CzasRosnieZLiczbaZrodel()
        Dim zasieg As New Zasieg(500000, 600000, 510000, 610000)
        Dim jedno = ZarzadcaSzablonow.SzacujParametry(zasieg, 1.0, 1000, liczbaZrodel:=1)
        Dim trzy = ZarzadcaSzablonow.SzacujParametry(zasieg, 1.0, 1000, liczbaZrodel:=3)
        Assert.True(trzy.SzacowanyCzasSekundy > jedno.SzacowanyCzasSekundy)
    End Sub

    <Fact>
    Public Sub Odmiana_PolskieFormyLiczebnika()
        Assert.Equal("segment", ZarzadcaSzablonow.Odmiana(1, "segment", "segmenty", "segmentów"))
        Assert.Equal("segmenty", ZarzadcaSzablonow.Odmiana(3, "segment", "segmenty", "segmentów"))
        Assert.Equal("segmentów", ZarzadcaSzablonow.Odmiana(12, "segment", "segmenty", "segmentów"))
        Assert.Equal("segmenty", ZarzadcaSzablonow.Odmiana(22, "segment", "segmenty", "segmentów"))
        Assert.Equal("segmentów", ZarzadcaSzablonow.Odmiana(25, "segment", "segmenty", "segmentów"))
    End Sub

    <Fact>
    Public Sub PlanStopni_TopoPrzelaczaSkalePoPoziomach()
        ' TOPO na 50° N: 2 m (1:10 000), 2,65 m (1:25 000), 6,6 m (1:50 000), 13,2 m (1:100 000), 26,5 m (pośrednia),
        ' 66 m (przeglądowa) - każdy poziom pokazuje wydanie mapy w jego własnej rozdzielczości, nie pomniejszone 2 razy
        Dim plan = ZarzadcaSzablonow.PlanStopni(ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory"), 2.0, 50.0)
        Assert.Equal({"1:10 000", "1:25 000", "1:50 000", "1:100 000", "pośrednia", "przeglądowa"}, plan.Select(Function(ps) ps.Stopien.Opis).ToArray())
        Assert.Equal({16, 15, 14, 13, 12, 8}, plan.Select(Function(ps) ps.PoziomMin).ToArray())
        Assert.Equal({16, 15, 14, 13, 12, 11}, plan.Select(Function(ps) ps.PoziomMax).ToArray())
        ' poziomy ciągłe, bez luk i nakładania
        For i = 1 To plan.Count - 1
            Assert.Equal(plan(i - 1).PoziomMin - 1, plan(i).PoziomMax)
        Next
    End Sub

    <Fact>
    Public Sub PlanStopni_PikselUzytkownikaPomijaZbyteczneStopnie()
        ' Piksel 8 m: stopnie 2,65 m i 6,6 m nie są mniej dokładne - zostaje 8 m, 13,2 m, 26,5 m i 66 m
        Dim plan = ZarzadcaSzablonow.PlanStopni(ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory"), 8.0, 50.0)
        Assert.Equal(8.0, plan(0).Piksel)
        Assert.DoesNotContain(plan, Function(ps) ps.Piksel = 6.6 OrElse ps.Piksel = 2.65)
        Assert.Equal({8.0, 13.2, 26.5, 66.0}, plan.Select(Function(ps) ps.Piksel).ToArray())
        Assert.Empty(ZarzadcaSzablonow.PlanStopni(ZarzadcaSzablonow.ZnajdzSzablon("dzialka_kataster"), 0.25, 50.0))
    End Sub

    <Fact>
    Public Sub StopienDlaPiksela_WybieraNajblizszaSkale()
        Dim s = ZarzadcaSzablonow.ZnajdzSzablon("historia_wig")
        Assert.True(s.Wieloskalowy)
        Assert.Equal("1:25 000", s.StopienDlaPiksela(1.5).Opis)
        Assert.Equal("1:100 000", s.StopienDlaPiksela(6.0).Opis)
        Assert.Equal("1:300 000", s.StopienDlaPiksela(40.0).Opis)
        ' W 1:25 000 pod mapą szczegółową leży 1:100 000 (wypełnia miejsca bez arkuszy 1:25 000)
        Assert.Equal("wig100k_2180", s.StopienDlaPiksela(2.0).Warstwy(0).Warstwa)
    End Sub

    <Fact>
    Public Sub PlanStopni_MalyObszarPomijaDalszeOddalenie_ZachowujeSzczegoly()
        Dim styl = ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory")
        Const szerokoscGeo As Double = 49.244
        Dim pelny = ZarzadcaSzablonow.PlanStopni(styl, 2.0, szerokoscGeo, True, 100000)
        Dim tatry = ZarzadcaSzablonow.PlanStopni(styl, 2.0, szerokoscGeo, True, 4800)
        Assert.Equal(8, pelny.Min(Function(s) s.PoziomMin))
        Assert.Equal(11, tatry.Min(Function(s) s.PoziomMin))
        Assert.Equal(17, tatry.Max(Function(s) s.PoziomMax))
        Assert.True(tatry.First().Stopien.Opcjonalny)
        Assert.Empty(ZarzadcaSzablonow.LukiPlanu(tatry))

        Dim maly = ZarzadcaSzablonow.PlanStopni(styl, 2.0, szerokoscGeo, False, 120)
        Dim szczegoly = Assert.Single(maly)
        Assert.Equal(16, szczegoly.PoziomMin)
        Assert.Equal(16, szczegoly.PoziomMax)
    End Sub

    <Fact>
    Public Sub SzacujWieloskalowo_SumujeStopnie()
        Dim zasieg As New Zasieg(500000, 600000, 510000, 610000)
        Dim plan = ZarzadcaSzablonow.PlanStopni(ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory"), 2.0, 52.0)
        Dim jedno = ZarzadcaSzablonow.SzacujParametry(zasieg, 2.0)
        Dim wiele = ZarzadcaSzablonow.SzacujWieloskalowo(plan, zasieg)
        Assert.True(wiele.LiczbaSegmentow > jedno.LiczbaSegmentow)
        ' 10 × 10 km: 2 m = 25 segmentów, 2,65 m = 16, każdy dalszy stopień 1-4 (stopień 1:25 000 przy 2,65 m dodaje
        ' ok. 57% pikseli mapy 2 m, a segmenty zaokrąglają się w górę)
        Assert.True(wiele.LiczbaSegmentow < jedno.LiczbaSegmentow * 2, "stopnie mniej dokładne to mniejszy dodatek niż sama mapa 2 m")
    End Sub

    <Fact>
    Public Sub TrybRzezbyTerenu_PlaskiTerenBezZmianCienCiemniejszy()
        Dim plaski = (255 << 24) Or (180 << 16) Or (180 << 8) Or 180
        Dim cien = (255 << 24) Or (60 << 16) Or (60 << 8) Or 60
        Dim mapa = (255 << 24) Or (200 << 16) Or (230 << 8) Or 150
        Dim cel = {mapa, mapa}
        NakladanieWarstw.Naloz(cel, {plaski, cien}, 100, TrybMieszania.RzezbaTerenu)
        Assert.Equal(mapa, cel(0))
        Assert.True(((cel(1) >> 8) And &HFF) < 100, "stok w cieniu wyraźnie ciemniejszy")
        ' Mnożenie dla porównania przyciemnia także płaski teren (szara zasłona)
        Dim celMn = {mapa}
        NakladanieWarstw.Naloz(celMn, {plaski}, 100, TrybMieszania.Mnozenie)
        Assert.True(((celMn(0) >> 8) And &HFF) < 180)
    End Sub

    <Fact>
    Public Sub TrybRzezbyTerenu_ZapisIOdczyt()
        Assert.Equal(TrybMieszania.RzezbaTerenu, TrybMieszaniaRozszerzenia.ZTekstu(TrybMieszaniaRozszerzenia.NazwaWyswietlana(TrybMieszania.RzezbaTerenu)))
        Assert.Equal(TrybMieszania.RzezbaTerenu, ZestawWarstw.TrybyMieszaniaZTekstu("0;6", 2)(1))
        Assert.Contains("7 Rzeźba terenu", TrybMieszaniaRozszerzenia.WszystkieNazwy)
    End Sub

    <Fact>
    Public Sub Szablony_BezPlastycznejRzezbyIZDziedzictwem()
        Assert.Null(ZarzadcaSzablonow.ZnajdzSzablon("rzezba_terenu"))
        Assert.Null(ZarzadcaSzablonow.ZnajdzSzablon("las_eksploracja"))
        Dim d = ZarzadcaSzablonow.ZnajdzSzablon("dziedzictwo")
        Assert.Equal("Zabytki i archeologia (NID)", d.Nazwa)
        ' cieniowanie na dole, mapa topograficzna przez mnożenie, na wierzchu zabytki NID (bez warstwy z szarym tłem)
        Assert.Equal("ISOK_Cien", d.Warstwy(0).Warstwa)
        Assert.Equal(TrybMieszania.Mnozenie, d.Warstwy(1).TrybMieszania)
        Assert.True(d.Warstwy(1).Krycie < 100)
        Assert.DoesNotContain(d.Warstwy, Function(w) w.Warstwa = "Immovable_Monuments")
        Assert.True(d.Warstwy.Skip(2).All(Function(w) w.Zbior.StartsWith("zabytki")))
    End Sub

    <Fact>
    Public Sub Wig_MesstischblattPodWig25k()
        Dim st = ZarzadcaSzablonow.ZnajdzSzablon("historia_wig").StopnieSkali(0)
        Dim nazwy = st.Warstwy.Select(Function(w) w.Warstwa).ToList()
        Assert.True(nazwy.IndexOf("wig100k_2180") < nazwy.IndexOf("m25k_2180"))
        Assert.True(nazwy.IndexOf("m25k_2180") < nazwy.IndexOf("wig25k_2180"))
        Assert.False(String.IsNullOrEmpty(ZarzadcaSzablonow.ZnajdzSzablon("historia_wig").UwagaPokrycia))
        Assert.False(String.IsNullOrEmpty(ZarzadcaSzablonow.ZnajdzSzablon("historia_niemieckie").UwagaPokrycia))
    End Sub

    <Fact>
    Public Sub Gory_ZCieniowaniem()
        Dim s = ZarzadcaSzablonow.ZnajdzSzablon("gory_poziomice")
        Assert.Contains(s.Warstwy, Function(w) w.Warstwa = "ISOK_Cien" AndAlso w.TrybMieszania = TrybMieszania.RzezbaTerenu AndAlso w.Krycie = 35)
        Assert.DoesNotContain(s.StopnieSkali(1).Warstwy, Function(w) w.Warstwa = "ISOK_Cien")
    End Sub

    <Fact>
    Public Sub StyleGotowe_SkaleIKryciaZProbek_2026_12()
        ' docs-ai/audyt/10-style-kreatora.md: piksele stopni = poziomy serwerów, krycie cieniowania dobrane na próbkach
        Dim krycieCienia = Function(st As StopienSkali) st.Warstwy.Where(Function(w) w.Warstwa = "ISOK_Cien").Select(Function(w) w.Krycie).DefaultIfEmpty(0).First()
        Dim piesza = ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory")
        Assert.Equal("Szlaki piesze (GUGiK)", piesza.Nazwa)
        Assert.Equal({50, 50, 45, 30, 30, 0}, piesza.StopnieGlowne.Select(krycieCienia).ToArray())
        Assert.Equal({2.0, 2.65, 6.6, 13.2, 26.5, 66.0}, piesza.StopnieGlowne.Select(Function(st) st.Piksel).ToArray())

        Dim gory = ZarzadcaSzablonow.ZnajdzSzablon("gory_poziomice")
        Assert.Equal("Góry i pogranicze", gory.Nazwa)
        Assert.Equal({2.0, 5.5, 24.0}, gory.StopnieGlowne.Select(Function(st) st.Piksel).ToArray())

        Dim rower = ZarzadcaSzablonow.ZnajdzSzablon("rower_mtb")
        Assert.Equal(2.65, rower.DomyslnyPiksel)
        Assert.Equal("1:25 000", rower.StopnieGlowne(0).Opis)
        Assert.Equal({2.65, 6.6, 13.2, 26.5, 66.0}, rower.StopnieGlowne.Select(Function(st) st.Piksel).ToArray())
        Assert.Equal({45, 35, 0, 0, 0}, rower.StopnieGlowne.Select(krycieCienia).ToArray())

        For Each id In {"historia_wig", "historia_niemieckie"}
            Assert.Equal(25.0, ZarzadcaSzablonow.ZnajdzSzablon(id).StopnieGlowne.Last().Piksel)
        Next
        ' KdR ma własne kreskowanie rzeźby - cieniowanie tylko na Messtischblatt 1:25 000
        Assert.Equal({50, 0, 0}, ZarzadcaSzablonow.ZnajdzSzablon("historia_niemieckie").StopnieGlowne.Select(krycieCienia).ToArray())

        Assert.Equal("Historia", ZarzadcaSzablonow.ZnajdzSzablon("dziedzictwo").Kategoria)
        Assert.Equal("Podkład CAD z działkami", ZarzadcaSzablonow.ZnajdzSzablon("cad_dzialka").Nazwa)
    End Sub

    <Fact>
    Public Sub RegulacjeSzablonu_SuwakiCieniowaniaISzlakow()
        Dim piesza = ZarzadcaSzablonow.RegulacjeSzablonu(ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory")).Select(Function(kv) kv.Key).ToList()
        Assert.Equal({RodzajRegulacji.Cieniowanie, RodzajRegulacji.Szlaki}, piesza.ToArray())
        Dim dz = ZarzadcaSzablonow.RegulacjeSzablonu(ZarzadcaSzablonow.ZnajdzSzablon("dziedzictwo")).Select(Function(kv) kv.Key).ToList()
        Assert.Equal({RodzajRegulacji.MapaTopograficzna, RodzajRegulacji.Zabytki}, dz.ToArray())
        ' Każdy szablon z cieniowaniem albo szlakami ma odpowiedni suwak
        For Each s In ZarzadcaSzablonow.PobierzDomyslne()
            Dim reg = ZarzadcaSzablonow.RegulacjeSzablonu(s).Select(Function(kv) kv.Key).ToList()
            If s.Warstwy.Skip(1).Any(Function(w) w.Warstwa = "ISOK_Cien") Then Assert.Contains(RodzajRegulacji.Cieniowanie, reg)
            If s.Warstwy.Any(Function(w) w.Zbior = "Waymarked_Trails") Then Assert.Contains(RodzajRegulacji.Szlaki, reg)
        Next
    End Sub

    <Fact>
    Public Sub ZastosujRegulacje_ProporcjonalnieDoBazowego()
        Dim s = ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory")
        Dim st100k = s.StopnieSkali.First(Function(st) st.Opis = "1:100 000")
        Dim zestaw As New ZestawWarstw()
        For Each w In st100k.Warstwy
            zestaw.Dodaj(w.Warstwa, w.Krycie)
        Next
        Dim wartosci As New Dictionary(Of RodzajRegulacji, Integer) From {{RodzajRegulacji.Cieniowanie, 25}}
        Dim bazowe As New Dictionary(Of RodzajRegulacji, Integer) From {{RodzajRegulacji.Cieniowanie, 50}}
        ZarzadcaSzablonow.ZastosujRegulacje(st100k.Warstwy, zestaw, wartosci, bazowe)
        Assert.Equal(100, zestaw(0).Krycie)
        Assert.Equal(15, zestaw(1).Krycie) ' połowa domyślnego krycia stopnia 1:100 000
    End Sub

    <Fact>
    Public Sub SprawdzPlan_WykrywaNakladanieILuki()
        Dim s = ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory")
        Dim plan = ZarzadcaSzablonow.PlanStopni(s, 2.0, 50.0)
        Assert.Equal("", ZarzadcaSzablonow.SprawdzPlan(plan))
        Assert.Empty(ZarzadcaSzablonow.LukiPlanu(plan))
        plan(1).PoziomMax = plan(0).PoziomMin
        Assert.Contains("nakładają", ZarzadcaSzablonow.SprawdzPlan(plan))
        plan(1).PoziomMax = plan(1).PoziomMin
        ' bez skali 1:25 000 jej poziom zostaje pusty
        Dim luka = plan(1).PoziomMin
        plan.RemoveAt(1)
        Assert.Equal("", ZarzadcaSzablonow.SprawdzPlan(plan))
        Assert.Equal({luka}, ZarzadcaSzablonow.LukiPlanu(plan).ToArray())
        plan(0).Warstwy = New List(Of WarstwaSzablonu)()
        Assert.Contains("warstwę", ZarzadcaSzablonow.SprawdzPlan(plan))
        Assert.Contains("co najmniej jedną skalę", ZarzadcaSzablonow.SprawdzPlan(New List(Of PlanStopnia)()))
    End Sub

    <Fact>
    Public Sub OpcjeKorekcji_ResetujDajeObrazBezZmian()
        Dim o As New OpcjeKorekcjiMip()
        o.UstawWgProfilu(ProfilKorektyRastra.GarminMip)
        o.Resetuj()
        Assert.False(o.Wlaczona)
        Assert.Equal(ProfilKorektyRastra.Brak, o.Profil)
        Assert.Equal(1.0, o.Gamma)
        Assert.Equal(1.0, o.Kontrast)
        Assert.Equal(1.0, o.Nasycenie)
        Assert.Equal(0.0, o.Wyostrzanie)
    End Sub

    <Fact>
    Public Sub Dziedzictwo_MapaTopo30IGrupyZabytkow()
        Dim d = ZarzadcaSzablonow.ZnajdzSzablon("dziedzictwo")
        Assert.Equal({70, 70, 70, 70}, d.Warstwy.Where(Function(w) w.Zbior.StartsWith("zabytki_")).Select(Function(w) w.Krycie).ToArray())
        Assert.Equal(30, d.Warstwy.First(Function(w) w.Zbior = "TOPO_WMTS").Krycie)
        Assert.Equal({"Zabytki nieruchome", "Zabytki archeologiczne"}, d.GrupyWarstw().ToArray())
        Dim bezArcheo = SzablonMapy.BezGrup(d.Warstwy, New HashSet(Of String) From {"Zabytki archeologiczne"})
        Assert.Equal(4, bezArcheo.Count)
        Assert.DoesNotContain(bezArcheo, Function(w) w.Grupa = "Zabytki archeologiczne")
        ' zabytki nieruchome: ewidencja (usługa ZEN) pod rejestrem, obie w jednej grupie
        Dim nazwy = d.Warstwy.Select(Function(w) w.Zbior).ToList()
        Dim iEwidencja = nazwy.IndexOf("zabytki_ewidencja_nieruchomych_NID")
        Assert.True(iEwidencja >= 0 AndAlso iEwidencja < nazwy.IndexOf("zabytki_zasiegi_NID"))
        Assert.Equal("Zabytki nieruchome", d.Warstwy(iEwidencja).Grupa)
        Dim bezNieruchomych = SzablonMapy.BezGrup(d.Warstwy, New HashSet(Of String) From {"Zabytki nieruchome"})
        Assert.DoesNotContain(bezNieruchomych, Function(w) w.Zbior = "zabytki_ewidencja_nieruchomych_NID" OrElse w.Zbior = "zabytki_zasiegi_NID")
    End Sub

    <Fact>
    Public Sub ProjektCad_ZawszeArkuszNigdyMbtiles_ISugerujeProfilCad()
        Assert.Equal(RodzajEksportu.GeoTiff, ZarzadcaSzablonow.DopasujFormatDocelowy(CelMapy.ProjektCad, wielopoziomowy:=False))
        Assert.Equal(RodzajEksportu.GeoTiff, ZarzadcaSzablonow.DopasujFormatDocelowy(CelMapy.ProjektCad, wielopoziomowy:=True))
        Dim sCad = ZarzadcaSzablonow.ZnajdzSzablon("cad_dzialka")
        Assert.NotNull(sCad)
        Assert.Contains("DXF", sCad.Opis)
        Dim styl As New StylKreatora()
        styl.Wybierz(sCad)
        Assert.Equal(ProfilKorektyRastra.PodkladCadStonowany, styl.ProfilSugerowany(CelMapy.ProjektCad))
    End Sub

    <Fact>
    Public Sub DomyslnyStyl_ToMapaTopograficznaGugikWmts()
        For Each cel In {CelMapy.TelefonTablet, CelMapy.OdbiornikGarmin, CelMapy.WydrukKomputer, CelMapy.ProjektCadGis}
            Dim lista = ZarzadcaSzablonow.PobierzDlaCelu(cel)
            Assert.NotEmpty(lista)
            Assert.Equal("topo_gugik", lista(0).Id)
        Next
        Dim topo = ZarzadcaSzablonow.ZnajdzSzablon("topo_gugik")
        Assert.NotNull(topo)
        Assert.Single(topo.Warstwy)
        Assert.Equal("TOPO_WMTS", topo.Warstwy(0).Zbior)
        Assert.Equal("MAPA TOPOGRAFICZNA", topo.Warstwy(0).Warstwa)
        Assert.True(topo.Wieloskalowy)
        ' piksele poziomów WMTS TOPO: 1:25 000 przy 2,65 m, 1:50 000 przy 6,6 m, 1:100 000 przy 13,2 m, pośrednia, przeglądowa
        Assert.Equal({2.0, 2.65, 6.6, 13.2, 26.5, 66.0}, topo.StopnieGlowne.Select(Function(st) st.Piksel).ToArray())
    End Sub

    <Fact>
    Public Sub CzyZawieraAutomatyczneWmtsTopo_RozpoznajeTopograficznyWmts()
        Dim zTopo As New ZestawWarstw()
        zTopo.Dodaj("MAPA TOPOGRAFICZNA", 100, "https://mapy.geoportal.gov.pl/wss/service/WMTS/guest/wmts/TOPO", "TOPO_WMTS", 2.0, TypUslugiMapowej.Wmts)
        Assert.True(ZarzadcaSzablonow.CzyZawieraAutomatyczneWmtsTopo(zTopo))

        Dim zWms As New ZestawWarstw()
        zWms.Dodaj("Raster_10_1992", 100, "https://mapy.geoportal.gov.pl/wss/service/img/guest/TOPO_SERIA/MapServer/WMSServer", "skany_map_topograficznych", 1.0, TypUslugiMapowej.Wms)
        Assert.False(ZarzadcaSzablonow.CzyZawieraAutomatyczneWmtsTopo(zWms))
        Assert.False(ZarzadcaSzablonow.CzyZawieraAutomatyczneWmtsTopo(Nothing))
    End Sub

    <Fact>
    Public Sub GotoweStyle_MajaKrotkiOpisWiersza()
        ' Pełna lista warstw w wierszu listy stylów była ucinana - opis wiersza musi zmieścić się w dwóch liniach
        For Each s In ZarzadcaSzablonow.PobierzDomyslne()
            Assert.False(String.IsNullOrWhiteSpace(s.OpisKrotki), s.Id)
            Assert.True(s.OpisWiersza().Length <= 64, s.Id & ": " & s.OpisWiersza())
        Next
    End Sub

    <Fact>
    Public Sub StylBezKrotkiegoOpisu_SkladaOpisZeSkroconychNazwWarstw()
        Dim s As New SzablonMapy With {.Nazwa = "Mój"}
        s.DodajStopien("1:10 000", 2.0,
                       New WarstwaSzablonu("TOPO_WMTS", "MAPA TOPOGRAFICZNA", 100, False, TrybMieszania.Zwykly, "Mapa topograficzna GUGiK"),
                       New WarstwaSzablonu("c", "ISOK_Cien", 50, True, TrybMieszania.RzezbaTerenu, "Cieniowanie rzeźby terenu"),
                       New WarstwaSzablonu("z", "Z", 100, True, TrybMieszania.Zwykly, "Zabytki nieruchome (zasięgi)"))
        s.DodajStopien("1:25 000", 2.65, New WarstwaSzablonu("TOPO_WMTS", "MAPA TOPOGRAFICZNA", 100, False, TrybMieszania.Zwykly, "Mapa topograficzna GUGiK"))
        Assert.Equal("2 skale · Mapa GUGiK, cieniowanie, Zabytki nieruchome", s.OpisWiersza())
        Assert.Contains("Warstwy: Mapa topograficzna GUGiK + Cieniowanie rzeźby terenu", s.OpisPodpowiedzi())
    End Sub

End Class

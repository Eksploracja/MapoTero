Imports MapoTero.Core
Imports Xunit

Public Class DoborCieniowaniaTesty

    Private Const Bialy As Integer = &HFFFFFFFF
    Private Const Zielony As Integer = &HFF9BC86E
    Private Const Przezroczysty As Integer = 0

    Private Shared Function Probka(biale As Integer, barwne As Integer, Optional przezroczyste As Integer = 0) As Integer()
        Dim lista As New List(Of Integer)
        lista.AddRange(Enumerable.Repeat(Bialy, biale))
        lista.AddRange(Enumerable.Repeat(Zielony, barwne))
        lista.AddRange(Enumerable.Repeat(Przezroczysty, przezroczyste))
        Return lista.ToArray()
    End Function

    <Fact>
    Public Sub UdzialBieli_LiczyTylkoKryjacePiksele()
        Assert.Equal(40.0, DoborCieniowania.UdzialBieli(Probka(40, 60)).Value, 3)
        ' przezroczyste piksele nie wchodzą do mianownika
        Assert.Equal(50.0, DoborCieniowania.UdzialBieli(Probka(30, 30, 40)).Value, 3)
        ' próbka w większości przezroczysta (poza zasięgiem mapy) nic nie mówi o podkładzie
        Assert.Null(DoborCieniowania.UdzialBieli(Probka(10, 10, 80)))
        Assert.Null(DoborCieniowania.UdzialBieli(Nothing))
        ' jasny kremowy papier (nasycenie >= 25) nie jest bielą
        Assert.Equal(0.0, DoborCieniowania.UdzialBieli({&HFFFFF0C8, &HFFFFF0C8}).Value, 3)
    End Sub

    <Fact>
    Public Sub TrybDlaPodkladu_MnozenieNaBialymPapierzeRzezbaNaBarwnym()
        Dim skan As New WarstwaWybrana With {.Zbior = "skany_map_topograficznych", .Nazwa = "Raster_10_1965"}
        Dim topo As New WarstwaWybrana With {.Zbior = "TOPO_WMTS", .Nazwa = "MAPA TOPOGRAFICZNA"}
        Assert.Equal(TrybMieszania.Mnozenie, DoborCieniowania.TrybDlaPodkladu(topo, 45.0))
        Assert.Equal(TrybMieszania.RzezbaTerenu, DoborCieniowania.TrybDlaPodkladu(skan, 12.0))
        ' bez próbki decyduje znana charakterystyka mapy
        Assert.Equal(TrybMieszania.Mnozenie, DoborCieniowania.TrybDlaPodkladu(skan, Nothing))
        Assert.Equal(TrybMieszania.RzezbaTerenu, DoborCieniowania.TrybDlaPodkladu(topo, Nothing))
        Assert.Equal(TrybMieszania.RzezbaTerenu, DoborCieniowania.TrybDlaPodkladu(Nothing, Nothing))
    End Sub

    <Fact>
    Public Sub UlozAutomatycznie_DobieraTrybCieniowaniaWgPodkladu()
        Dim z As New ZestawWarstw()
        z.Dodaj("ISOK_Cien", adres:="https://cien.example/wmts", zbior:="numer_mod_terenu_cieniowanie_WMTS")
        z.Dodaj("Raster_10_1965", adres:="https://topo.example/wms", zbior:="skany_map_topograficznych")

        ' biały skan 1965 bez próbki - mnożenie 70%
        Assert.True(z.UlozAutomatycznie())
        Assert.Equal({"Raster_10_1965", "ISOK_Cien"}, z.Nazwy())
        Assert.Equal(TrybMieszania.Mnozenie, z(1).TrybMieszania)
        Assert.Equal(70, z(1).Krycie)

        ' próbka pokazuje teren leśny (mało bieli) - domyślne ustawienia dobierane ponownie
        Assert.True(z.UlozAutomatycznie(Function(w) 10.0))
        Assert.Equal(TrybMieszania.RzezbaTerenu, z(1).TrybMieszania)
        Assert.False(z.UlozAutomatycznie(Function(w) 10.0))

        ' ręcznie ustawione krycie zostaje bez zmian
        z(1).Krycie = 55
        Assert.False(z.UlozAutomatycznie(Function(w) 80.0))
        Assert.Equal(TrybMieszania.RzezbaTerenu, z(1).TrybMieszania)
    End Sub

    <Fact>
    Public Sub CzyBialaMapa_TopoTylkoNaPoziomie10k()
        Assert.True(DoborCieniowania.CzyBialaMapa("TOPO_WMTS", "MAPA TOPOGRAFICZNA", 2.0))
        Assert.False(DoborCieniowania.CzyBialaMapa("TOPO_WMTS", "MAPA TOPOGRAFICZNA", 2.65))
        Assert.False(DoborCieniowania.CzyBialaMapa("TOPO_WMTS", "MAPA TOPOGRAFICZNA"))
        Assert.True(DoborCieniowania.CzyBialaMapa("skany_map_topograficznych", "Raster_10_1965"))
        Assert.False(DoborCieniowania.CzyBialaMapa("skany_map_topograficznych", "Raster_10_1992"))
    End Sub

    <Fact>
    Public Sub DobierzWStylu_PrzelaczaNaMnozenieZZachowaniemSilyRzezby()
        Dim z As New ZestawWarstw()
        z.Dodaj("MAPA TOPOGRAFICZNA", adres:="https://topo.example/wmts", zbior:="TOPO_WMTS")
        z.Dodaj("ISOK_Cien", krycie:=50, adres:="https://cien.example/wmts", zbior:="numer_mod_terenu_cieniowanie_WMTS", trybMieszania:=TrybMieszania.RzezbaTerenu)

        ' 1:25 000 - mapa barwna, bez zmian
        Assert.False(DoborCieniowania.DobierzWStylu(z, 2.65))
        Assert.Equal(TrybMieszania.RzezbaTerenu, z(1).TrybMieszania)

        ' próbka pokazała teren leśny na 1:10 000 - bez zmian
        Assert.False(DoborCieniowania.DobierzWStylu(z, 2.0, Function(w, p) 5.0))

        ' 1:10 000 bez próbki (skan 1965) - mnożenie, krycie 50 / 0,71 = 71
        Assert.True(DoborCieniowania.DobierzWStylu(z, 2.0))
        Assert.Equal(TrybMieszania.Mnozenie, z(1).TrybMieszania)
        Assert.Equal(71, z(1).Krycie)
        ' cieniowanie w mnożeniu nie jest zmieniane ponownie
        Assert.False(DoborCieniowania.DobierzWStylu(z, 2.0))
    End Sub

    <Fact>
    Public Sub PrzezroczystoscKreatora_TylkoDlaPrzezroczystegoLubHistorycznegoSpodu()
        Dim topo As New ZestawWarstw()
        topo.Dodaj("MAPA TOPOGRAFICZNA", adres:="https://topo.example/wmts", zbior:="TOPO_WMTS")
        topo.Dodaj("ISOK_Cien", krycie:=50, adres:="https://cien.example/wmts", zbior:="numer_mod_terenu_cieniowanie_WMTS", trybMieszania:=TrybMieszania.RzezbaTerenu)
        Assert.False(StylKreatora.PrzezroczystoscKreatora(topo))

        Dim hist As New ZestawWarstw()
        hist.Dodaj("kdr_2180", adres:="https://hist.example/wms", zbior:=ZarzadcaSzablonow.ZbiorMapHistorycznych)
        Assert.True(StylKreatora.PrzezroczystoscKreatora(hist))

        Dim nakladki As New ZestawWarstw()
        nakladki.Dodaj("hiking", adres:="https://trails.example/{z}/{x}/{y}.png", typZrodla:=TypUslugiMapowej.Xyz, nakladka:=True)
        Assert.True(StylKreatora.PrzezroczystoscKreatora(nakladki))
    End Sub

    <Fact>
    Public Sub PodkladPod_PomijaNakladkiICieniowanie()
        Dim z As New ZestawWarstw()
        z.Dodaj("ORTOFOTOMAPA", adres:="https://orto.example/wmts", zbior:="ortofotomapa_WMTS")
        z.Dodaj("ISOK_Cien", adres:="https://cien.example/wmts", zbior:="numer_mod_terenu_cieniowanie_WMTS")
        z.Dodaj("dzialki", adres:="https://egib.example/wms", zbior:="dzialki_ewid_EGIB")
        Assert.Equal("ORTOFOTOMAPA", DoborCieniowania.PodkladPod(z.Warstwy, z.Liczba).Nazwa)
        Assert.Equal("ORTOFOTOMAPA", DoborCieniowania.PodkladPod(z.Warstwy, 1).Nazwa)
        Assert.Null(DoborCieniowania.PodkladPod(z.Warstwy, 0))
    End Sub

End Class

Imports MapoTero.Core
Imports Xunit

Public Class KontrolaKanapkiTesty

    Private Const Bok As Integer = 30
    Private Const Bialy As Integer = &HFFFFFFFF
    Private Const Czarny As Integer = &HFF000000
    Private Const Fiolet As Integer = &HFF9020C0

    ' Mapa na białym papierze: czarne linie co 5. kolumnę (albo co 5. wiersz - druga mapa).
    Private Shared Function Mapa(Optional wiersze As Boolean = False) As Integer()
        Dim a(Bok * Bok - 1) As Integer
        For y = 0 To Bok - 1
            For x = 0 To Bok - 1
                a(y * Bok + x) = If(If(wiersze, y, x) Mod 5 = 0, Czarny, Bialy)
            Next
        Next
        Return a
    End Function

    ' Zdjęcie: ciemna zieleń w szachownicę dwóch odcieni.
    Private Shared Function Orto() As Integer()
        Dim a(Bok * Bok - 1) As Integer
        For y = 0 To Bok - 1
            For x = 0 To Bok - 1
                a(y * Bok + x) = If((x + y) Mod 2 = 0, &HFF2E5A1E, &HFF4A7A30)
            Next
        Next
        Return a
    End Function

    ' Nakładka: fioletowa linia w 9. wierszu (pomiar bierze co 3. wiersz), reszta przezroczysta.
    Private Shared Function Szlak() As Integer()
        Dim a(Bok * Bok - 1) As Integer
        For x = 0 To Bok - 1 : a(9 * Bok + x) = Fiolet : Next
        Return a
    End Function

    ' Kopia z przezroczystą lewą połową (luki - poza zasięgiem mapy).
    Private Shared Function ZLukami(px As Integer()) As Integer()
        Dim a = CType(px.Clone(), Integer())
        For y = 0 To Bok - 1
            For x = 0 To Bok \ 2 - 1 : a(y * Bok + x) = 0 : Next
        Next
        Return a
    End Function

    Private Class Kanapka
        Public ReadOnly Zestaw As New ZestawWarstw()
        Public ReadOnly Probki As New Dictionary(Of WarstwaWybrana, Integer())

        Public Function Dodaj(zbior As String, px As Integer(), Optional krycie As Integer = 100,
                              Optional tryb As TrybMieszania = TrybMieszania.Zwykly, Optional nakladka As Boolean = False) As WarstwaWybrana
            Zestaw.Dodaj(zbior & "_w", krycie, "https://serwer/" & zbior, zbior, nakladka:=nakladka, trybMieszania:=tryb)
            Dim w = Zestaw(Zestaw.Liczba - 1)
            If px IsNot Nothing Then Probki(w) = px
            Return w
        End Function

        Public Function Piksele(w As WarstwaWybrana) As Integer()
            Dim px As Integer() = Nothing
            Probki.TryGetValue(w, px)
            Return px
        End Function
    End Class

    <Fact>
    Public Sub Zmierz_PodkladPodDrugimPodkladem100JestNiewidoczny()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Mapa())
        k.Dodaj("mapaB", Mapa(wiersze:=True))
        Dim p = KontrolaKanapki.Zmierz(k.Zestaw.Warstwy, AddressOf k.Piksele)
        Assert.Equal(0.0, p(0).Widocznosc, 3)
        Assert.True(p(0).NaWierzchu > 0.3)
        ' górna mapa zmienia piksele, w których różni się od dolnej (32% próbki: linie jednej mapy na papierze drugiej)
        Assert.True(p(1).Widocznosc > 0.3)

        ' w trybie Mnożenie obie mapy są widoczne
        k.Zestaw.UstawTrybMieszania(1, TrybMieszania.Mnozenie)
        p = KontrolaKanapki.Zmierz(k.Zestaw.Warstwy, AddressOf k.Piksele)
        Assert.True(p(0).Widocznosc > 0.1)
        Assert.Equal("", k.Zestaw.OstrzezenieKolejnosci(Nothing, AddressOf k.Piksele))
    End Sub

    <Fact>
    Public Sub Zmierz_BrakProbkiKtorejsWarstwy_ZwracaNothing()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Mapa())
        k.Dodaj("mapaB", Nothing)
        Assert.Null(KontrolaKanapki.Zmierz(k.Zestaw.Warstwy, AddressOf k.Piksele))
        ' bez pomiaru zostaje reguła dla ról warstw
        Assert.Contains("całkowicie zasłania", k.Zestaw.OstrzezenieKolejnosci())
    End Sub

    <Fact>
    Public Sub OstrzezenieKolejnosci_ZPomiarem_PodkladZLukamiNieZaslania()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Mapa())
        k.Dodaj("mapaB", ZLukami(Mapa(wiersze:=True)))
        ' reguła bez próbek ostrzega, pomiar widzi dolną mapę w lukach górnej
        Assert.Contains("całkowicie zasłania", k.Zestaw.OstrzezenieKolejnosci())
        Assert.Equal("", k.Zestaw.OstrzezenieKolejnosci(Nothing, AddressOf k.Piksele))
        Assert.False(k.Zestaw.UlozAutomatycznie(Nothing, AddressOf k.Piksele))
        Assert.Equal(TrybMieszania.Zwykly, k.Zestaw(1).TrybMieszania)
    End Sub

    <Fact>
    Public Sub OstrzezenieKolejnosci_ZPomiarem_ZaslonietaWarstwaINakladka()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Mapa())
        Dim nakl = k.Dodaj("szlaki", Szlak(), nakladka:=True)
        k.Dodaj("mapaB", Mapa(wiersze:=True))
        Assert.Contains(KontrolaKanapki.Problemy(k.Zestaw.Warstwy, Nothing, AddressOf k.Piksele), Function(p) p.Opis.Contains("nakładka"))
        Assert.Same(nakl, k.Zestaw.ZnajdzPrzykrytaNakladke(AddressOf k.Piksele))

        ' nakładka leży w lukach górnej mapy - pomiar wie, że jest widoczna, reguła bez próbek nie
        Dim k2 As New Kanapka()
        k2.Dodaj("mapaA", Mapa())
        k2.Dodaj("szlaki", Szlak(), nakladka:=True)
        Dim gora = ZLukami(Mapa(wiersze:=True))
        For x = 0 To Bok - 1 : gora(9 * Bok + x) = 0 : Next
        k2.Dodaj("mapaB", gora)
        Assert.Null(k2.Zestaw.ZnajdzPrzykrytaNakladke(AddressOf k2.Piksele))
        Assert.NotNull(k2.Zestaw.ZnajdzPrzykrytaNakladke())
    End Sub

    <Fact>
    Public Sub Problemy_TrybBezEfektu_JasniejNadJasnaMapa()
        Dim k As New Kanapka()
        k.Dodaj("papier", Enumerable.Repeat(Bialy, Bok * Bok).ToArray())
        k.Dodaj("ortofotomapa", Orto(), tryb:=TrybMieszania.Jasniej)
        Dim opis = k.Zestaw.OstrzezenieKolejnosci(Nothing, AddressOf k.Piksele)
        Assert.Contains("prawie nie zmienia obrazu", opis)
        Assert.Contains("Jaśniej", opis)
    End Sub

    <Fact>
    Public Sub Problemy_EkranNaBialymPapierze()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Mapa())
        k.Dodaj("szlaki", Szlak(), tryb:=TrybMieszania.Ekran, nakladka:=True)
        Dim problemy = KontrolaKanapki.Problemy(k.Zestaw.Warstwy, Nothing, AddressOf k.Piksele)
        Assert.Contains(problemy, Function(p) p.Opis.Contains("znika na białym papierze"))
        ' bez próbki nie wiadomo, czy podkład jest biały
        Assert.DoesNotContain(KontrolaKanapki.Problemy(k.Zestaw.Warstwy), Function(p) p.Opis.Contains("białym papierze"))
    End Sub

    <Fact>
    Public Sub Problemy_TylkoWLukach()
        ' pod warstwą bez luk - nigdy nie widać
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Mapa(), tryb:=TrybMieszania.UzupelnijLuki)
        k.Dodaj("mapaB", Mapa(wiersze:=True))
        Assert.Contains("nie ma luk", k.Zestaw.OstrzezenieKolejnosci(Nothing, AddressOf k.Piksele))
        ' pod warstwą z lukami - działa
        Dim k2 As New Kanapka()
        k2.Dodaj("mapaA", Mapa(), tryb:=TrybMieszania.UzupelnijLuki)
        k2.Dodaj("mapaB", ZLukami(Mapa(wiersze:=True)))
        Assert.Equal("", k2.Zestaw.OstrzezenieKolejnosci(Nothing, AddressOf k2.Piksele))
        ' na wierzchu - działa jak Zwykły (reguła, także bez próbek)
        Dim k3 As New Kanapka()
        k3.Dodaj("mapaA", Nothing)
        k3.Dodaj("mapaB", Nothing, tryb:=TrybMieszania.UzupelnijLuki)
        Assert.Contains(KontrolaKanapki.Problemy(k3.Zestaw.Warstwy), Function(p) p.Opis.Contains("na wierzchu w trybie Tylko w lukach"))
        ' z próbkami ta przyczyna jest podana przed zasłonięciem niższej warstwy
        Dim k4 As New Kanapka()
        k4.Dodaj("mapaA", Mapa())
        k4.Dodaj("mapaB", Mapa(wiersze:=True), tryb:=TrybMieszania.UzupelnijLuki)
        Assert.Contains("na wierzchu w trybie Tylko w lukach", k4.Zestaw.OstrzezenieKolejnosci(Nothing, AddressOf k4.Piksele))
    End Sub

    <Fact>
    Public Sub Problemy_RegulyKryciaICieniowania()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Nothing, krycie:=50)
        k.Dodaj("numer_mod_terenu_cieniowanie_WMTS", Nothing, 70, TrybMieszania.RzezbaTerenu)
        k.Dodaj("slowacja_dmr_wms", Nothing, 70, TrybMieszania.RzezbaTerenu)
        k.Dodaj("szlaki", Nothing, krycie:=10, nakladka:=True)
        Dim opisy = KontrolaKanapki.Problemy(k.Zestaw.Warstwy).Select(Function(p) p.Opis).ToList()
        Assert.Contains(opisy, Function(o) o.Contains("krycie 10%"))
        Assert.Contains(opisy, Function(o) o.Contains("najniższa warstwa") AndAlso o.Contains("50%"))
        Assert.Contains(opisy, Function(o) o.Contains("2 cieniowania"))
    End Sub

    <Fact>
    Public Sub UlozAutomatycznie_WyzszyPodkladZaslaniajacyNizszyDostajeTrybZPomiaru()
        ' dwie mapy z papierem - Mnożenie 100%
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Mapa())
        k.Dodaj("mapaB", Mapa(wiersze:=True))
        Assert.True(k.Zestaw.UlozAutomatycznie(Nothing, AddressOf k.Piksele))
        Assert.Equal(TrybMieszania.Mnozenie, k.Zestaw(1).TrybMieszania)
        Assert.Equal(100, k.Zestaw(1).Krycie)
        Assert.Equal("", k.Zestaw.OstrzezenieKolejnosci(Nothing, AddressOf k.Piksele))

        ' mapa nad ortofotomapą - Nakładka 100%
        Dim k2 As New Kanapka()
        k2.Dodaj("ortofotomapa_WMTS", Orto())
        k2.Dodaj("mapaB", Mapa())
        Assert.True(k2.Zestaw.UlozAutomatycznie(Nothing, AddressOf k2.Piksele))
        Assert.Equal(TrybMieszania.Nakladka, k2.Zestaw(1).TrybMieszania)

        ' ortofotomapa nad mapą - Mnożenie 70%
        Dim k3 As New Kanapka()
        k3.Dodaj("mapaB", Mapa())
        k3.Dodaj("ortofotomapa_WMTS", Orto())
        Assert.True(k3.Zestaw.UlozAutomatycznie(Nothing, AddressOf k3.Piksele))
        Assert.Equal(TrybMieszania.Mnozenie, k3.Zestaw(1).TrybMieszania)
        Assert.Equal(70, k3.Zestaw(1).Krycie)

        ' krycie wybrane przez użytkownika zostaje, a problem opisuje ostrzeżenie
        Dim k4 As New Kanapka()
        k4.Dodaj("mapaA", Mapa())
        k4.Dodaj("mapaB", Mapa(wiersze:=True), krycie:=95)
        k4.Zestaw.UlozAutomatycznie(Nothing, AddressOf k4.Piksele)
        Assert.Equal(TrybMieszania.Zwykly, k4.Zestaw(1).TrybMieszania)
        Assert.Equal(95, k4.Zestaw(1).Krycie)

        ' bez próbek kolejność i tryby podkładów zostają (nie wiadomo, czy wyższy ma luki)
        Dim k5 As New Kanapka()
        k5.Dodaj("mapaA", Nothing)
        k5.Dodaj("mapaB", Nothing)
        Assert.False(k5.Zestaw.UlozAutomatycznie())
    End Sub

    <Fact>
    Public Sub UlozAutomatycznie_NajnizszaWarstwaZawszeZwykla()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Nothing, tryb:=TrybMieszania.Ekran)
        k.Dodaj("szlaki", Nothing, nakladka:=True)
        Assert.True(k.Zestaw.UlozAutomatycznie())
        Assert.Equal(TrybMieszania.Zwykly, k.Zestaw(0).TrybMieszania)

        ' hipsometria bez podkładu traci krycie nadane przez program, „Tylko w lukach” zostaje
        Dim k2 As New Kanapka()
        k2.Dodaj("numer_mod_terenu_hipsometria_WMTS", Nothing, 50, TrybMieszania.Mnozenie)
        k2.Dodaj("szlaki", Nothing, nakladka:=True)
        Assert.True(k2.Zestaw.UlozAutomatycznie())
        Assert.Equal(100, k2.Zestaw(0).Krycie)
        Assert.Equal(TrybMieszania.Zwykly, k2.Zestaw(0).TrybMieszania)

        Dim k3 As New Kanapka()
        k3.Dodaj("mapaA", Nothing, tryb:=TrybMieszania.UzupelnijLuki)
        k3.Dodaj("mapaB", Nothing)
        Assert.False(k3.Zestaw.UlozAutomatycznie())
        Assert.Equal(TrybMieszania.UzupelnijLuki, k3.Zestaw(0).TrybMieszania)
    End Sub

    <Fact>
    Public Sub Problemy_DwieMapyWTrybieEkran()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Nothing)
        k.Dodaj("mapaB", Nothing, tryb:=TrybMieszania.Ekran)
        Assert.Contains(KontrolaKanapki.Problemy(k.Zestaw.Warstwy), Function(p) p.Opis.Contains("rozjaśnia siebie i mapę pod nią"))
    End Sub

    <Fact>
    Public Sub UlozAutomatycznie_NieZmieniaHipsometriiNadWarstwaTylkoWLukach()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Nothing, tryb:=TrybMieszania.UzupelnijLuki)
        k.Dodaj("numer_mod_terenu_hipsometria_WMTS", Nothing)
        Assert.False(k.Zestaw.UlozAutomatycznie())
        Assert.Equal(100, k.Zestaw(1).Krycie)
        Assert.Equal(TrybMieszania.Zwykly, k.Zestaw(1).TrybMieszania)
    End Sub

    <Fact>
    Public Sub UlozAutomatycznie_TrybHipsometriiWgPodkladu()
        Dim k As New Kanapka()
        k.Dodaj("mapaA", Nothing)
        k.Dodaj("numer_mod_terenu_hipsometria_WMTS", Nothing)
        Assert.True(k.Zestaw.UlozAutomatycznie(Function(w) 10.0))
        Assert.Equal(TrybMieszania.Nakladka, k.Zestaw(1).TrybMieszania)
        Assert.Equal(KontrolaKanapki.KrycieHipsometrii, k.Zestaw(1).Krycie)
        ' po zmianie podkładu na biały papier domyślny tryb jest dobierany ponownie
        Assert.True(k.Zestaw.UlozAutomatycznie(Function(w) 60.0))
        Assert.Equal(TrybMieszania.Mnozenie, k.Zestaw(1).TrybMieszania)
        ' bez próbki: ortofotomapa - Nakładka, inna mapa - Mnożenie jak dawniej
        Assert.Equal(TrybMieszania.Nakladka, KontrolaKanapki.TrybHipsometrii(New WarstwaWybrana With {.Zbior = "ortofotomapa_WMTS"}, Nothing))
        Assert.Equal(TrybMieszania.Mnozenie, KontrolaKanapki.TrybHipsometrii(New WarstwaWybrana With {.Zbior = "TOPO_WMTS"}, Nothing))
        ' tryb wybrany przez użytkownika zostaje
        k.Zestaw.UstawTrybMieszania(1, TrybMieszania.Ciemniej)
        Assert.False(k.Zestaw.UlozAutomatycznie(Function(w) 10.0))
    End Sub

    <Fact>
    Public Sub CzyOrtofotomapa_RozpoznajePoPoczatkuSlowa()
        Assert.True(KontrolaKanapki.CzyOrtofotomapa(New WarstwaWybrana With {.Zbior = "ortofotomapa_TrueOrtho"}))
        Assert.True(KontrolaKanapki.CzyOrtofotomapa(New WarstwaWybrana With {.Zbior = "czechy_orto_wms"}))
        Assert.False(KontrolaKanapki.CzyOrtofotomapa(New WarstwaWybrana With {.Zbior = "obiekty_sportowe"}))
    End Sub

    <Fact>
    Public Sub Zloz_TrybNajnizszejWarstwyNieMaZnaczenia()
        Dim w0 As New WarstwaWybrana With {.TrybMieszania = TrybMieszania.Ekran}
        Dim w1 As New WarstwaWybrana With {.TrybMieszania = TrybMieszania.Zwykly}
        Dim wynik = KontrolaKanapki.Zloz({w0}, {Mapa()}, {0})
        Assert.Equal(Mapa(), wynik)
        Assert.Equal(Mapa(), KontrolaKanapki.Zloz({w1}, {Mapa()}, {0}))
    End Sub
End Class

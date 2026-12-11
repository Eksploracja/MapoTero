''' <summary>
''' Domyślny tryb mieszania cieniowania rzeźby terenu zależnie od podkładu, na którym leży.
''' Badanie z 2026-12-10 (22 podkłady w 10 miejscach, cieniowanie ISOK): „Rzeźba terenu” nie może rozjaśnić białego
''' papieru (jasność 255), więc na mapie z przewagą bieli pokazuje tylko cienie - ostre, prawie czarne plamy
''' na jasnym tle (skany 1:10 000 i 1:25 000 z 1965 r., TOPO 1:10 000 na terenie rolniczym). Mnożenie przyciemnia
''' też płaski teren, więc stoki oświetlone są jaśniejsze od płaskich i rzeźba jest dwustronna i łagodniejsza.
''' Na mapach barwnych (lasy, wypełnienia, ortofotomapa) mnożenie szarzy barwy (nasycenie 0,74 zamiast 0,89
''' podkładu), więc tam zostaje „Rzeźba terenu”. O wyborze decyduje udział białego papieru w próbce podkładu
''' (ta sama mapa ma go od 1% w górach po 87% na nizinie); próg 30% rozdziela próbki, w których mnożenie wyglądało lepiej.
''' </summary>
Public NotInheritable Class DoborCieniowania

    Private Sub New()
    End Sub

    ''' <summary>Domyślne krycie cieniowania nałożonego na podkład.</summary>
    Public Const KrycieCieniowania As Integer = 70

    ''' <summary>Udział białego papieru (procent nieprzezroczystych pikseli), od którego cieniowanie dostaje mnożenie.</summary>
    Public Const ProgBieli As Double = 30.0

    ' Piksel „białego papieru”: jasny (L >= 240) i prawie bez barwy (max - min składowych < 25).
    Private Const JasnoscBieli As Double = 240.0
    Private Const NasycenieBieli As Integer = 25

    ' Mniej nieprzezroczystych pikseli w próbce - podkład poza zasięgiem, pomiar nie mówi nic o mapie.
    Private Const MinimalnePokrycie As Double = 0.3

    ''' <summary>
    ''' Udział białego papieru w próbce podkładu (procent nieprzezroczystych pikseli ARGB) albo Nothing,
    ''' gdy próbki brak lub jest w większości przezroczysta.
    ''' </summary>
    Public Shared Function UdzialBieli(piksele As Integer()) As Double?
        If piksele Is Nothing OrElse piksele.Length = 0 Then Return Nothing
        Dim kryjace As Integer = 0, biale As Integer = 0
        For Each p In piksele
            If ((p >> 24) And &HFF) < 128 Then Continue For
            kryjace += 1
            Dim r = (p >> 16) And &HFF, g = (p >> 8) And &HFF, b = p And &HFF
            Dim jasnosc = 0.299 * r + 0.587 * g + 0.114 * b
            Dim nasycenie = Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b))
            If jasnosc >= JasnoscBieli AndAlso nasycenie < NasycenieBieli Then biale += 1
        Next
        If kryjace < MinimalnePokrycie * piksele.Length Then Return Nothing
        Return 100.0 * biale / kryjace
    End Function

    ''' <summary>
    ''' Najgrubszy piksel [m], przy którym TOPO GUGiK podaje jeszcze mapę 1:10 000 (poziom 1,32 m; od 2,65 m jest 1:25 000).
    ''' </summary>
    Public Const PikselTopo10k As Double = 2.3

    ''' <summary>
    ''' Mapy, które w badaniu miały przewagę białego papieru w większości miejsc - tryb, gdy próbki podkładu jeszcze nie ma.
    ''' TOPO GUGiK na poziomie 1:10 000 to w dużej części skan mapy 1:10 000 z 1965 r. (biel ≥ 30% w 6 z 10 miejsc),
    ''' na poziomach 1:25 000 i drobniejszych - mapa barwna. <paramref name="piksel"/> = 0 - skala nieznana.
    ''' </summary>
    Public Shared Function CzyBialaMapa(zbior As String, warstwa As String, Optional piksel As Double = 0) As Boolean
        Dim z = If(zbior, ""), n = If(warstwa, "")
        If z.Equals("TOPO_WMTS", StringComparison.OrdinalIgnoreCase) Then Return piksel > 0 AndAlso piksel <= PikselTopo10k
        If Not z.Equals("skany_map_topograficznych", StringComparison.OrdinalIgnoreCase) Then Return False
        Return n.Equals("Raster_10_1965", StringComparison.OrdinalIgnoreCase) OrElse
               n.Equals("Raster_25_1965", StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>
    ''' Tryb mieszania cieniowania nad podkładem: mnożenie na mapie z przewagą białego papieru, w pozostałych
    ''' przypadkach „Rzeźba terenu”. <paramref name="udzialBieli"/> pochodzi z próbki podkładu (Nothing - brak próbki,
    ''' wtedy decyduje znana charakterystyka mapy przy pikselu <paramref name="piksel"/>).
    ''' </summary>
    Public Shared Function TrybDlaPodkladu(podklad As WarstwaWybrana, udzialBieli As Double?, Optional piksel As Double = 0) As TrybMieszania
        Dim biala As Boolean
        If udzialBieli.HasValue Then
            biala = udzialBieli.Value >= ProgBieli
        Else
            biala = podklad IsNot Nothing AndAlso CzyBialaMapa(podklad.Zbior, podklad.Nazwa, piksel)
        End If
        Return If(biala, TrybMieszania.Mnozenie, TrybMieszania.RzezbaTerenu)
    End Function

    ' Mnożenie przy kryciu k daje taką rzeźbę jak „Rzeźba terenu” przy kryciu 0,71·k (180/255 - jasność płaskiego terenu ISOK).
    Private Const RzezbaWMnozeniu As Double = 180.0 / 255.0

    ''' <summary>
    ''' Styl kreatora: cieniowanie w trybie „Rzeźba terenu” leżące na białej mapie przełącza na mnożenie. Krycie rośnie
    ''' o 1/0,71, więc siła rzeźby ustawiona w stylu i suwakiem zostaje, a dochodzi przyciemnienie płaskiego terenu
    ''' (styl 50% daje mnożenie 70%). <paramref name="udzialBieli"/>: (podkład, piksel) - udział bieli w próbce podkładu
    ''' albo Nothing. Zwraca True, gdy coś zmieniono.
    ''' </summary>
    Public Shared Function DobierzWStylu(zestaw As ZestawWarstw, piksel As Double,
                                         Optional udzialBieli As Func(Of WarstwaWybrana, Double, Double?) = Nothing) As Boolean
        If zestaw Is Nothing Then Return False
        Dim zmieniono = False
        For i = 1 To zestaw.Liczba - 1
            Dim w = zestaw(i)
            If w.TrybMieszania <> TrybMieszania.RzezbaTerenu OrElse ZestawWarstw.RozpoznajRole(w) <> RolaWarstwy.Cieniowanie Then Continue For
            Dim podklad = PodkladPod(zestaw.Warstwy, i)
            If podklad Is Nothing Then Continue For
            Dim udzial As Double? = If(udzialBieli Is Nothing, Nothing, udzialBieli(podklad, piksel))
            If TrybDlaPodkladu(podklad, udzial, piksel) <> TrybMieszania.Mnozenie Then Continue For
            w.TrybMieszania = TrybMieszania.Mnozenie
            w.Krycie = Math.Min(100, CInt(Math.Round(w.Krycie / RzezbaWMnozeniu, MidpointRounding.AwayFromZero)))
            zmieniono = True
        Next
        Return zmieniono
    End Function

    ''' <summary>
    ''' Podkład, na którym leży warstwa o pozycji <paramref name="indeks"/>: najbliższa warstwa poniżej o roli podkładu
    ''' (Nothing, gdy jej brak). Dla <paramref name="indeks"/> = liczba warstw - najwyższy podkład zestawu.
    ''' </summary>
    Public Shared Function PodkladPod(warstwy As IReadOnlyList(Of WarstwaWybrana), indeks As Integer) As WarstwaWybrana
        If warstwy Is Nothing Then Return Nothing
        For i = Math.Min(indeks, warstwy.Count) - 1 To 0 Step -1
            If ZestawWarstw.RozpoznajRole(warstwy(i)) = RolaWarstwy.Podklad Then Return warstwy(i)
        Next
        Return Nothing
    End Function

    ''' <summary>Czy cieniowanie ma ustawienia, które program nadaje domyślnie (można je dobrać ponownie bez utraty wyboru użytkownika).</summary>
    Public Shared Function CzyUstawieniaDomyslne(w As WarstwaWybrana) As Boolean
        If w Is Nothing Then Return False
        If w.TrybMieszania = TrybMieszania.Zwykly Then Return w.Krycie = ZestawWarstw.PelneKrycie
        Return w.Krycie = KrycieCieniowania AndAlso
               (w.TrybMieszania = TrybMieszania.RzezbaTerenu OrElse w.TrybMieszania = TrybMieszania.Mnozenie)
    End Function

End Class

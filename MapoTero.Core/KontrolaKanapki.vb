Imports System.Linq

''' <summary>Problem z kryciem, trybem mieszania lub kolejnością warstwy w kanapce.</summary>
Public Class ProblemKanapki
    ''' <summary>Warstwa, której dotyczy problem.</summary>
    Public Property Warstwa As WarstwaWybrana
    ''' <summary>Opis dla użytkownika (z nazwą warstwy).</summary>
    Public Property Opis As String = ""
    ''' <summary>Czy wynika z pomiaru na próbkach podglądu (False - z reguł dla ról warstw).</summary>
    Public Property ZPomiaru As Boolean
End Class

''' <summary>
''' Kontrola krycia i trybów mieszania kanapki warstw. Badanie z 2026-12-10 (10 miejsc, próbki 400 px, wyniki
''' w prywatnym projekcie MapoTero.Probki): dla każdej warstwy mierzona jest widoczność - odsetek pikseli pokrytych
''' warstwą, w których wynik zmienia się o co najmniej <see cref="ProgZmiany"/> poziomów po jej usunięciu.
''' Warstwa zasłonięta przez wyższe miała widoczność dokładnie 0 (podkład pod drugim podkładem 100% Zwykły,
''' „Tylko w lukach” pod warstwą bez luk), widoczne warstwy - co najmniej 0,44 (cieniowanie na płaskim terenie 0,03).
''' Ta sama warstwa położona na wierzchu pokazuje, czy jej krycie i tryb w ogóle zmieniają obraz
''' (ortofotomapa w trybie Jaśniej nad mapą: 0,06; cieniowanie 5%: 0,00).
''' Bez próbek podglądu kontrola korzysta z reguł dla ról warstw.
''' </summary>
Public NotInheritable Class KontrolaKanapki

    Private Sub New()
    End Sub

    ''' <summary>Najmniejsza zmiana składowej RGB piksela [0-255], którą uznaje się za widoczną.</summary>
    Public Const ProgZmiany As Integer = 6
    ''' <summary>Widoczność poniżej tej wartości przy widocznej warstwie na wierzchu - warstwa zasłonięta przez wyższe.</summary>
    Public Const ProgZasloniecia As Double = 0.02
    ''' <summary>Widoczność warstwy położonej na wierzchu poniżej tej wartości - krycie lub tryb nie zmieniają obrazu.</summary>
    Public Const ProgBrakuEfektu As Double = 0.1
    ''' <summary>Krycie [%], przy którym treść warstwy ma już tylko ułamek kontrastu (zmierzone: kontrast ≈ krycie).</summary>
    Public Const NiskieKrycie As Integer = 10
    ' Co który piksel w wierszu i kolumnie brany jest do pomiaru (próbka 400 px -> 134 x 134 px): pomiar przy każdej
    ' zmianie suwaka musi być szybki, a wynik na rzadszej siatce różnił się w badaniu o mniej niż 0,01.
    Private Const Krok As Integer = 3
    ' Piksel o mniejszej nieprzezroczystości nie należy do treści warstwy (tło PNG, poza zasięgiem).
    Private Const MinAlfa As Integer = 16

    ''' <summary>Widoczność warstw zmierzona na próbkach (indeks jak w kanapce).</summary>
    Public Structure PomiarWarstwy
        ''' <summary>Widoczność warstwy na swoim miejscu (0-1).</summary>
        Public Widocznosc As Double
        ''' <summary>Widoczność tej samej warstwy położonej na wierzchu (0-1).</summary>
        Public NaWierzchu As Double
        ''' <summary>Czy warstwa ma jakąkolwiek treść w próbce (piksele nieprzezroczyste).</summary>
        Public MaTresc As Boolean
    End Structure

    ''' <summary>
    ''' Składa piksele warstw tak jak pobieranie segmentu (start od przezroczystego tła, „Tylko w lukach” pod zwykłą
    ''' warstwą tylko pod jej lukami, tryb najniższej warstwy bez znaczenia) i spłaszcza wynik na białe tło.
    ''' <paramref name="kolejnosc"/> - indeksy warstw od spodu (pominięte warstwy po prostu się w niej nie pojawiają).
    ''' </summary>
    Public Shared Function Zloz(warstwy As IReadOnlyList(Of WarstwaWybrana), piksele As IReadOnlyList(Of Integer()),
                                kolejnosc As IReadOnlyList(Of Integer)) As Integer()
        Dim n As Integer = piksele(0).Length
        Dim wynik(n - 1) As Integer
        Dim j As Integer = 0
        While j < kolejnosc.Count
            Dim i = kolejnosc(j)
            If warstwy(i).TrybMieszania = TrybMieszania.UzupelnijLuki AndAlso j + 1 < kolejnosc.Count AndAlso
               warstwy(kolejnosc(j + 1)).TrybMieszania <> TrybMieszania.UzupelnijLuki Then
                Dim g = kolejnosc(j + 1)
                If LukiWarstwy.MaLuki(piksele(g)) Then NakladanieWarstw.Naloz(wynik, piksele(i), warstwy(i).Krycie, TrybMieszania.Zwykly)
                NakladanieWarstw.Naloz(wynik, piksele(g), warstwy(g).Krycie, warstwy(g).TrybMieszania)
                j += 2
                Continue While
            End If
            NakladanieWarstw.Naloz(wynik, piksele(i), warstwy(i).Krycie, warstwy(i).TrybMieszania)
            j += 1
        End While
        Dim bialy(n - 1) As Integer
        For i = 0 To n - 1 : bialy(i) = -1 : Next
        NakladanieWarstw.Naloz(bialy, wynik, ZestawWarstw.PelneKrycie)
        Return bialy
    End Function

    ''' <summary>
    ''' Odsetek pikseli treści warstwy (alfa >= 16), w których obraz <paramref name="z"/> różni się od obrazu
    ''' <paramref name="bez"/> (bez tej warstwy) o co najmniej <see cref="ProgZmiany"/> na którejś składowej RGB.
    ''' </summary>
    Public Shared Function Widocznosc(warstwa As Integer(), z As Integer(), bez As Integer()) As Double
        Dim n As Integer = 0, widoczne As Integer = 0
        For i = 0 To warstwa.Length - 1
            If ((warstwa(i) >> 24) And &HFF) < MinAlfa Then Continue For
            n += 1
            Dim p = z(i), q = bez(i)
            If Math.Abs(((p >> 16) And &HFF) - ((q >> 16) And &HFF)) >= ProgZmiany OrElse
               Math.Abs(((p >> 8) And &HFF) - ((q >> 8) And &HFF)) >= ProgZmiany OrElse
               Math.Abs((p And &HFF) - (q And &HFF)) >= ProgZmiany Then widoczne += 1
        Next
        Return If(n = 0, 0, widoczne / CDbl(n))
    End Function

    ''' <summary>
    ''' Widoczność każdej warstwy na jej miejscu i na wierzchu kanapki. Nothing, gdy którejś warstwie brakuje próbki
    ''' albo próbki mają różne rozmiary (pomiar wymaga wszystkich warstw tego samego miejsca).
    ''' </summary>
    Public Shared Function Zmierz(warstwy As IReadOnlyList(Of WarstwaWybrana), piksele As Func(Of WarstwaWybrana, Integer())) As PomiarWarstwy()
        If warstwy Is Nothing OrElse warstwy.Count = 0 OrElse piksele Is Nothing Then Return Nothing
        Dim pelne As New List(Of Integer())
        For Each w In warstwy
            Dim px = piksele(w)
            If px Is Nothing OrElse px.Length = 0 OrElse (pelne.Count > 0 AndAlso px.Length <> pelne(0).Length) Then Return Nothing
            pelne.Add(px)
        Next
        Dim px0 = Rzadziej(pelne)
        Dim wszystkie = Enumerable.Range(0, warstwy.Count).ToList()
        Dim wynik = Zloz(warstwy, px0, wszystkie)
        Dim pomiary(warstwy.Count - 1) As PomiarWarstwy
        For k = 0 To warstwy.Count - 1
            Dim kk = k
            Dim bezK = wszystkie.Where(Function(i) i <> kk).ToList()
            Dim obrazBez = If(bezK.Count = 0, Bialy(px0(0).Length), Zloz(warstwy, px0, bezK))
            pomiary(k).MaTresc = px0(k).Any(Function(p) ((p >> 24) And &HFF) >= MinAlfa)
            pomiary(k).Widocznosc = Widocznosc(px0(k), wynik, obrazBez)
            If k = warstwy.Count - 1 Then
                pomiary(k).NaWierzchu = pomiary(k).Widocznosc
            Else
                ' na wierzchu „Tylko w lukach” działa jak Zwykły, więc mierzymy ją jako zwykłą warstwę
                Dim kopie = warstwy.Select(Function(w) w).ToList()
                If kopie(k).TrybMieszania = TrybMieszania.UzupelnijLuki Then
                    kopie(k) = kopie(k).Kopia()
                    kopie(k).TrybMieszania = TrybMieszania.Zwykly
                End If
                pomiary(k).NaWierzchu = Widocznosc(px0(k), Zloz(kopie, px0, bezK.Concat({k}).ToList()), obrazBez)
            End If
        Next
        Return pomiary
    End Function

    Private Shared Function Bialy(n As Integer) As Integer()
        Dim b(n - 1) As Integer
        For i = 0 To n - 1 : b(i) = -1 : Next
        Return b
    End Function

    ' Rzadsza siatka pikseli kwadratowej próbki (co Krok-ty piksel w obu kierunkach); próbka niekwadratowa - co Krok-ty piksel.
    Private Shared Function Rzadziej(piksele As List(Of Integer())) As List(Of Integer())
        Dim n = piksele(0).Length
        Dim bok = CInt(Math.Round(Math.Sqrt(n)))
        Dim indeksy As New List(Of Integer)
        If bok * bok = n Then
            For y = 0 To bok - 1 Step Krok
                For x = 0 To bok - 1 Step Krok
                    indeksy.Add(y * bok + x)
                Next
            Next
        Else
            For i = 0 To n - 1 Step Krok : indeksy.Add(i) : Next
        End If
        Return piksele.Select(Function(a) indeksy.Select(Function(i) a(i)).ToArray()).ToList()
    End Function

    ''' <summary>
    ''' Problemy kanapki: z pomiaru na próbkach (gdy <paramref name="piksele"/> podaje próbki wszystkich warstw) i z reguł
    ''' dla ról warstw; z próbek liczony jest też udział białego papieru podkładu (tryby Ekran i Jaśniej).
    ''' </summary>
    Public Shared Function Problemy(warstwy As IReadOnlyList(Of WarstwaWybrana),
                                    Optional nazwa As Func(Of WarstwaWybrana, String) = Nothing,
                                    Optional piksele As Func(Of WarstwaWybrana, Integer()) = Nothing) As List(Of ProblemKanapki)
        Dim lista As New List(Of ProblemKanapki)
        If warstwy Is Nothing OrElse warstwy.Count = 0 Then Return lista
        Dim dajNazwe = If(nazwa, Function(w As WarstwaWybrana) w.Nazwa)
        Dim dodaj = Sub(w As WarstwaWybrana, opis As String, zPomiaru As Boolean)
                        If Not lista.Any(Function(p) Object.ReferenceEquals(p.Warstwa, w)) Then
                            lista.Add(New ProblemKanapki With {.Warstwa = w, .Opis = opis, .ZPomiaru = zPomiaru})
                        End If
                    End Sub
        Dim pomiary = If(warstwy.Count > 1, Zmierz(warstwy, piksele), Nothing)

        ' „Tylko w lukach” na wierzchu - przyczyna zasłonięcia niższych warstw, więc przed wynikiem pomiaru
        Dim wierzch = warstwy(warstwy.Count - 1)
        If warstwy.Count > 1 AndAlso wierzch.TrybMieszania = TrybMieszania.UzupelnijLuki Then
            dodaj(wierzch, "Uwaga: warstwa """ & dajNazwe(wierzch) & """ jest na wierzchu w trybie Tylko w lukach - nie ma czego uzupełniać i zasłania warstwy poniżej jak tryb Zwykły.", False)
        End If

        If pomiary IsNot Nothing Then
            For k = 0 To warstwy.Count - 2
                Dim w = warstwy(k)
                If Not pomiary(k).MaTresc OrElse pomiary(k).NaWierzchu < 0.2 OrElse pomiary(k).Widocznosc >= ProgZasloniecia Then Continue For
                If w.TrybMieszania = TrybMieszania.UzupelnijLuki Then
                    dodaj(w, "Uwaga: warstwa """ & dajNazwe(w) & """ (Tylko w lukach) nie jest widoczna - warstwa nad nią nie ma luk w miejscu podglądu.", True)
                ElseIf RozpoznajRole(w) = RolaWarstwy.Nakladka Then
                    dodaj(w, "Uwaga: nakładka """ & dajNazwe(w) & """ jest całkowicie zasłonięta przez warstwy nad nią (użyj ""Ułóż automatycznie"").", True)
                Else
                    dodaj(w, "Uwaga: warstwa """ & dajNazwe(w) & """ jest całkowicie zasłonięta przez warstwy nad nią (zmień tryb mieszania lub krycie wyższej warstwy albo użyj ""Ułóż automatycznie"").", True)
                End If
            Next
            For k = 1 To warstwy.Count - 1
                Dim w = warstwy(k)
                If Not pomiary(k).MaTresc OrElse pomiary(k).NaWierzchu >= ProgBrakuEfektu Then Continue For
                ' cieniowanie na płaskim terenie prawie nie zmienia obrazu i to nie jest błąd ustawień
                If RozpoznajRole(w) = RolaWarstwy.Cieniowanie AndAlso w.Krycie > NiskieKrycie Then Continue For
                dodaj(w, "Uwaga: warstwa """ & dajNazwe(w) & """ (" & OpisUstawien(w) & ") prawie nie zmienia obrazu w miejscu podglądu.", True)
            Next
        End If

        ' reguły dla ról warstw - także bez próbek
        For k = 1 To warstwy.Count - 1
            Dim w = warstwy(k)
            If w.Krycie <= NiskieKrycie Then
                dodaj(w, "Uwaga: warstwa """ & dajNazwe(w) & """ ma krycie " & w.Krycie & "% - jej treść ma tylko tyle kontrastu i jest ledwo widoczna.", False)
            End If
        Next
        Dim podklad0 = warstwy(0)
        If podklad0.Krycie < ZestawWarstw.PelneKrycie AndAlso podklad0.TrybMieszania <> TrybMieszania.UzupelnijLuki Then
            dodaj(podklad0, "Uwaga: najniższa warstwa """ & dajNazwe(podklad0) & """ ma krycie " & podklad0.Krycie & "% - pod nią nic nie ma, więc mapa będzie wyblakła albo półprzezroczysta.", False)
        End If
        Dim cieniowania = warstwy.Where(Function(w) RozpoznajRole(w) = RolaWarstwy.Cieniowanie).ToList()
        If cieniowania.Count >= 2 Then
            dodaj(cieniowania(1), "Uwaga: wybrano " & cieniowania.Count & " cieniowania rzeźby (""" & dajNazwe(cieniowania(0)) & """, """ & dajNazwe(cieniowania(1)) & """) - cienie nakładają się i mapa ciemnieje; zostaw jedno.", False)
        End If
        If piksele IsNot Nothing Then
            For k = 1 To warstwy.Count - 1
                Dim w = warstwy(k)
                If w.TrybMieszania <> TrybMieszania.Ekran AndAlso w.TrybMieszania <> TrybMieszania.Jasniej Then Continue For
                Dim podklad = DoborCieniowania.PodkladPod(warstwy, k)
                If podklad Is Nothing Then Continue For
                Dim biel = DoborCieniowania.UdzialBieli(piksele(podklad))
                If biel.HasValue AndAlso biel.Value >= DoborCieniowania.ProgBieli Then
                    dodaj(w, "Uwaga: warstwa """ & dajNazwe(w) & """ w trybie " & TrybMieszaniaRozszerzenia.NazwaWyswietlana(w.TrybMieszania).Substring(2) &
                             " znika na białym papierze podkładu """ & dajNazwe(podklad) & """ (użyj trybu Zwykły lub Mnożenie).", False)
                End If
            Next
        End If
        ' dwie mapy w trybie Ekran lub Jaśniej: zmierzone zachowanie kontrastu obu map 0,27-0,38 (Mnożenie 0,63-0,87)
        For k = 1 To warstwy.Count - 1
            Dim w = warstwy(k)
            If (w.TrybMieszania <> TrybMieszania.Ekran AndAlso w.TrybMieszania <> TrybMieszania.Jasniej) OrElse
               RozpoznajRole(w) <> RolaWarstwy.Podklad OrElse DoborCieniowania.PodkladPod(warstwy, k) Is Nothing Then Continue For
            dodaj(w, "Uwaga: mapa """ & dajNazwe(w) & """ w trybie " & TrybMieszaniaRozszerzenia.NazwaWyswietlana(w.TrybMieszania).Substring(2) &
                     " rozjaśnia siebie i mapę pod nią - obie tracą ok. 2/3 kontrastu (lepiej Mnożenie).", False)
        Next
        Return lista
    End Function

    Private Shared Function RozpoznajRole(w As WarstwaWybrana) As RolaWarstwy
        Return ZestawWarstw.RozpoznajRole(w)
    End Function

    Private Shared Function OpisUstawien(w As WarstwaWybrana) As String
        Return TrybMieszaniaRozszerzenia.NazwaWyswietlana(w.TrybMieszania).Substring(2) & ", " & w.Krycie & "%"
    End Function

    ''' <summary>
    ''' Tryb mieszania dla wyższego z dwóch podkładów, który w trybie Zwykły 100% zasłania niższy. Pomiar na parach
    ''' podkładów (zachowanie kontrastu treści dolnej/górnej): dwie mapy z papierem - Mnożenie 100% (0,63-0,83 obu),
    ''' mapa nad ortofotomapą - Nakładka 100% (orto 0,95-0,98, mapa 0,65-0,70; mnożenie zostawiało mapie 0,36-0,38),
    ''' ortofotomapa nad mapą - Mnożenie 70% (0,55/0,60; w Nakładce ortofotomapa znikała: 0,12-0,27).
    ''' </summary>
    Public Shared Function TrybWyzszegoPodkladu(dolny As WarstwaWybrana, gorny As WarstwaWybrana) As (Tryb As TrybMieszania, Krycie As Integer)
        Dim dolOrto = CzyOrtofotomapa(dolny), goraOrto = CzyOrtofotomapa(gorny)
        If dolOrto AndAlso Not goraOrto Then Return (TrybMieszania.Nakladka, ZestawWarstw.PelneKrycie)
        If goraOrto AndAlso Not dolOrto Then Return (TrybMieszania.Mnozenie, 70)
        Return (TrybMieszania.Mnozenie, ZestawWarstw.PelneKrycie)
    End Function

    ''' <summary>Domyślne krycie hipsometrii nałożonej na podkład.</summary>
    Public Const KrycieHipsometrii As Integer = 50

    ''' <summary>
    ''' Tryb mieszania hipsometrii nad podkładem. Pomiar (hipsometria 50% w 10 miejscach): Mnożenie przyciemniało podkład
    ''' o 25-51 poziomów jasności i zostawiało jego treści 0,71-0,86 kontrastu (ortofotomapie 0,79), Nakładka zachowywała
    ''' 0,87-0,99 (ortofotomapie 0,98) przy podobnej widoczności barw wysokości. Na białym papierze Nakładka nie barwi
    ''' bieli (widoczność hipsometrii 0,33-0,59 przy udziale bieli 40-66%), więc tam zostaje Mnożenie - ten sam próg
    ''' bieli co dla cieniowania (<see cref="DoborCieniowania.ProgBieli"/>). Bez próbki: ortofotomapa - Nakładka,
    ''' pozostałe mapy - Mnożenie jak w starszych wersjach.
    ''' </summary>
    Public Shared Function TrybHipsometrii(podklad As WarstwaWybrana, udzialBieli As Double?) As TrybMieszania
        If udzialBieli.HasValue Then Return If(udzialBieli.Value >= DoborCieniowania.ProgBieli, TrybMieszania.Mnozenie, TrybMieszania.Nakladka)
        Return If(CzyOrtofotomapa(podklad), TrybMieszania.Nakladka, TrybMieszania.Mnozenie)
    End Function

    ''' <summary>Czy warstwa jest zdjęciem (ortofotomapą) - rozpoznawane po nazwie zbioru map lub warstwy.</summary>
    Public Shared Function CzyOrtofotomapa(w As WarstwaWybrana) As Boolean
        If w Is Nothing Then Return False
        Dim t = (If(w.Zbior, "") & " " & If(w.Nazwa, "")).ToLowerInvariant()
        ' „orto” tylko na początku słowa - nie w np. „sportowe”
        Return t.Contains("ortho") OrElse Text.RegularExpressions.Regex.IsMatch(t, "(^|[^a-ząćęłńóśźż])orto")
    End Function

End Class

'Copyright (C) <2015>  pajakt

'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.

'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Globalization
Imports System.Linq

''' <summary>
''' Warstwa wybrana do pobrania: nazwa na serwerze, źródło (zbiór map i adres serwera WMS / usługi WMTS - warstwy
''' jednej kanapki mogą pochodzić z różnych serwerów) i krycie (procent, 100 - warstwa nieprzezroczysta).
''' </summary>
Public Class WarstwaWybrana
    Public Property Nazwa As String = ""
    ''' <summary>Nazwa zbioru map (pliku w folderze warstwy), z którego wybrano warstwę.</summary>
    Public Property Zbior As String = ""
    ''' <summary>Adres serwera WMS lub usługi WMTS z pliku zbioru map.</summary>
    Public Property Adres As String = ""
    Public Property Krycie As Integer = ZestawWarstw.PelneKrycie
    ''' <summary>Zalecany rozmiar piksela z pliku zbioru map [m]; 0 - nieznany.</summary>
    Public Property ZalecanyPiksel As Double
    ''' <summary>Typ usługi ze zbioru map (Nieznana - wykrywany z adresu).</summary>
    Public Property TypZrodla As TypUslugiMapowej = TypUslugiMapowej.Nieznana
    ''' <summary>Czy warstwa jest przezroczystą nakładką (np. szlaki turystyczne).</summary>
    Public Property Nakladka As Boolean
    ''' <summary>Czy pomijać błędy certyfikatu SSL przy pobieraniu tej warstwy.</summary>
    Public Property IgnorujSsl As Boolean
    ''' <summary>Tryb mieszania warstwy z warstwami leżącymi poniżej (domyślnie Zwykły).</summary>
    Public Property TrybMieszania As TrybMieszania = TrybMieszania.Zwykly
    ''' <summary>Maksymalny bezpieczny bok segmentu w pikselach (0 - brak ograniczenia).</summary>
    Public Property MaksRozmiarSegmentu As Integer = 0

    Public ReadOnly Property EfektywnyTyp As TypUslugiMapowej
        Get
            Return KafleXyz.WybierzTyp(Adres, TypZrodla)
        End Get
    End Property

    Public ReadOnly Property CzyKafelkowa As Boolean
        Get
            Return KafleXyz.CzyKafelkowy(EfektywnyTyp)
        End Get
    End Property

    Public ReadOnly Property CzyWmts As Boolean
        Get
            Return EfektywnyTyp = TypUslugiMapowej.Wmts
        End Get
    End Property

    Public Function Kopia() As WarstwaWybrana
        Return New WarstwaWybrana With {
            .Nazwa = Nazwa, .Zbior = Zbior, .Adres = Adres, .Krycie = Krycie,
            .ZalecanyPiksel = ZalecanyPiksel, .TypZrodla = TypZrodla, .Nakladka = Nakladka,
            .IgnorujSsl = IgnorujSsl, .TrybMieszania = TrybMieszania, .MaksRozmiarSegmentu = MaksRozmiarSegmentu}
    End Function

    ''' <summary>Ta sama warstwa tego samego serwera.</summary>
    Public Function TaSama(adres As String, nazwa As String) As Boolean
        Return String.Equals(Me.Nazwa, nazwa, StringComparison.Ordinal) AndAlso
               String.Equals(Me.Adres, adres, StringComparison.OrdinalIgnoreCase)
    End Function
End Class

''' <summary>
''' Warstwy pobierane razem z jednego serwera (WMS - jednym zapytaniem, serwer składa je sam; WMTS/XYZ/TMS - z kafli tej
''' samej usługi) i krycie, z jakim wynik jest nakładany na niższe grupy.
''' </summary>
Public Class GrupaZapytania
    Public ReadOnly Property Warstwy As New List(Of String)
    Public Property Krycie As Integer = ZestawWarstw.PelneKrycie
    ''' <summary>Tryb mieszania grupy z warstwami leżącymi poniżej (domyślnie Zwykły).</summary>
    Public Property TrybMieszania As TrybMieszania = TrybMieszania.Zwykly
    Public Property Adres As String = ""
    Public Property TypZrodla As TypUslugiMapowej = TypUslugiMapowej.Nieznana
    Public Property Nakladka As Boolean
    Public Property IgnorujSsl As Boolean
    ''' <summary>
    ''' Najniższa kartograficzna rola warstw grupy (podkład przed cieniowaniem, hipsometrią i nakładką).
    ''' Pobieranie sprawdza na tej podstawie, czy warstwa nie wróciła pusta (<see cref="PustaWarstwa"/>).
    ''' </summary>
    Public Property Rola As RolaWarstwy = RolaWarstwy.Podklad

    ''' <summary>Czy grupa jest warstwą uzupełniającą (tryb „Tylko w lukach” - pobierana tylko pod lukami grupy nad nią).</summary>
    Public ReadOnly Property Uzupelniajaca As Boolean
        Get
            Return TrybMieszania = TrybMieszania.UzupelnijLuki
        End Get
    End Property

    Public ReadOnly Property EfektywnyTyp As TypUslugiMapowej
        Get
            Return KafleXyz.WybierzTyp(Adres, TypZrodla)
        End Get
    End Property

    Public ReadOnly Property CzyKafelkowa As Boolean
        Get
            Return KafleXyz.CzyKafelkowy(EfektywnyTyp)
        End Get
    End Property

    Public ReadOnly Property CzyWmts As Boolean
        Get
            Return EfektywnyTyp = TypUslugiMapowej.Wmts
        End Get
    End Property

    ''' <summary>
    ''' Czy grupa o indeksie <paramref name="indeks"/> jest uzupełnieniem luk grupy leżącej nad nią: tryb „Tylko w lukach”,
    ''' a nad nią zwykła (nieuzupełniająca) grupa. Na wierzchu kanapki tryb nie ma czego uzupełniać i działa jak Zwykły.
    ''' </summary>
    Public Shared Function CzyUzupelnienie(grupy As IList(Of GrupaZapytania), indeks As Integer) As Boolean
        Return grupy IsNot Nothing AndAlso indeks >= 0 AndAlso indeks + 1 < grupy.Count AndAlso
               grupy(indeks).Uzupelniajaca AndAlso Not grupy(indeks + 1).Uzupelniajaca
    End Function
End Class

''' <summary>Wykrywanie luk (miejsc bez danych) w obrazie warstwy - dla trybu „Tylko w lukach”.</summary>
Public NotInheritable Class LukiWarstwy

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Czy obraz warstwy ma luki: piksele całkowicie lub częściowo przezroczyste (obszar poza zasięgiem danych
    ''' w PNG z przezroczystym tłem, puste kafle HTTP 404/204). Brak obrazu oznacza lukę na całym segmencie.
    ''' Białe lub czarne wypełnienie nieprzezroczystego obrazu nie jest luką - białe są też drogi i pola na mapie.
    ''' </summary>
    Public Shared Function MaLuki(piksele() As Integer) As Boolean
        If piksele Is Nothing OrElse piksele.Length = 0 Then Return True
        For Each p In piksele
            If (p >> 24 And &HFF) < 255 Then Return True
        Next
        Return False
    End Function

    ''' <summary>Udział pikseli luk w obrazie (0-1); brak obrazu - 1.</summary>
    Public Shared Function UdzialLuk(piksele() As Integer) As Double
        If piksele Is Nothing OrElse piksele.Length = 0 Then Return 1.0
        Dim n As Integer = 0
        For Each p In piksele
            If (p >> 24 And &HFF) < 255 Then n += 1
        Next
        Return n / CDbl(piksele.Length)
    End Function
End Class

''' <summary>Wynik dodawania warstwy do zestawu.</summary>
Public Enum WynikDodania
    Dodano
    JuzWybrana
    BrakMiejsca
End Enum

''' <summary>Rola warstwy w kanapce kartograficznej (od podkładu na spodzie do nakładek na wierzchu).</summary>
Public Enum RolaWarstwy
    Podklad = 0
    Cieniowanie = 1
    Hipsometria = 2
    Nakladka = 3
End Enum

''' <summary>
''' „Kanapka” wybranych warstw: kolejność nakładania (pierwsza - podkład na spodzie), źródło i krycie każdej warstwy.
''' Najwyżej 12 warstw - tyle miejsc ma plik conf.txt.
''' </summary>
Public Class ZestawWarstw

    Public Const MaksLiczba As Integer = 12
    Public Const PelneKrycie As Integer = 100
    Public Const MinKrycie As Integer = 5
    ''' <summary>Separator wartości kolejnych warstw w polach conf.txt (nie występuje w adresach i nazwach zbiorów).</summary>
    Public Const Separator As Char = "|"c

    Private ReadOnly _warstwy As New List(Of WarstwaWybrana)

    ''' <summary>Warstwy w kolejności nakładania (indeks 0 - podkład).</summary>
    Public ReadOnly Property Warstwy As IReadOnlyList(Of WarstwaWybrana)
        Get
            Return _warstwy
        End Get
    End Property

    Public ReadOnly Property Liczba As Integer
        Get
            Return _warstwy.Count
        End Get
    End Property

    Default Public ReadOnly Property Element(indeks As Integer) As WarstwaWybrana
        Get
            Return _warstwy(indeks)
        End Get
    End Property

    Public Function Nazwy() As List(Of String)
        Return _warstwy.Select(Function(w) w.Nazwa).ToList()
    End Function

    Public Function Krycia() As List(Of Integer)
        Return _warstwy.Select(Function(w) w.Krycie).ToList()
    End Function

    Public Function Adresy() As List(Of String)
        Return _warstwy.Select(Function(w) w.Adres).ToList()
    End Function

    Public Function Zbiory() As List(Of String)
        Return _warstwy.Select(Function(w) w.Zbior).ToList()
    End Function

    ''' <summary>Czy warstwy pochodzą z więcej niż jednego serwera.</summary>
    Public ReadOnly Property WieleZrodel As Boolean
        Get
            Return _warstwy.Select(Function(w) w.Adres.ToLowerInvariant()).Distinct().Count() > 1
        End Get
    End Property

    Public Function Kopia() As ZestawWarstw
        Dim z As New ZestawWarstw()
        For Each w In _warstwy
            z._warstwy.Add(w.Kopia())
        Next
        Return z
    End Function

    Public Function Zawiera(adres As String, nazwa As String) As Boolean
        Return _warstwy.Any(Function(w) w.TaSama(adres, nazwa))
    End Function

    Public Function TaSamaKompozycja(inny As ZestawWarstw) As Boolean
        If inny Is Nothing OrElse Liczba <> inny.Liczba Then Return False
        For i = 0 To Liczba - 1
            If Not KluczWarstwy(Me(i)).Equals(KluczWarstwy(inny(i))) Then Return False
        Next
        Return True
    End Function

    Private Shared Function KluczWarstwy(w As WarstwaWybrana) As (String, String, String)
        Return (w.Zbior, w.Adres, w.Nazwa)
    End Function

    ''' <summary>Zmiany wyglądu warstw współdzielonych przez stopnie skali, z zachowaniem ich domyślnego krycia.</summary>
    Public NotInheritable Class ZmianyWygladu
        Private ReadOnly _krycie As New Dictionary(Of (String, String, String), Integer)
        Private ReadOnly _ostatniaBaza As New Dictionary(Of (String, String, String), Integer)
        Private ReadOnly _tryby As New Dictionary(Of (String, String, String), TrybMieszania)
        Private ReadOnly _suwakPrzyZmianie As New Dictionary(Of (String, String, String), Integer)

        ''' <summary>
        ''' Zapisuje różnicę krycia warstwy z grupy regulowanej suwakiem. <paramref name="suwak"/> - wartość suwaka, przy której
        ''' różnica obowiązuje; po jego przesunięciu różnica zmienia się proporcjonalnie, więc suwak na 0% ukrywa całą grupę.
        ''' </summary>
        Public Sub UstawRozniceKrycia(w As WarstwaWybrana, roznica As Integer, suwak As Integer)
            Dim klucz = KluczWarstwy(w)
            _krycie(klucz) = Math.Clamp(roznica, -PelneKrycie, PelneKrycie)
            _suwakPrzyZmianie(klucz) = suwak
        End Sub

        ''' <summary>Tryb mieszania ustawiony przez użytkownika albo Nothing.</summary>
        Public Function TrybWarstwy(w As WarstwaWybrana) As TrybMieszania?
            Dim tryb As TrybMieszania
            If _tryby.TryGetValue(KluczWarstwy(w), tryb) Then Return tryb
            Return Nothing
        End Function

        Public Sub Zapisz(przed As ZestawWarstw, po As ZestawWarstw)
            For i = 0 To przed.Liczba - 1
                Dim klucz = KluczWarstwy(przed(i))
                If przed(i).Krycie <> po(i).Krycie Then
                    Dim delta As Integer
                    _krycie.TryGetValue(klucz, delta)
                    Dim baza As Integer
                    Dim nowyDelta As Integer
                    If _ostatniaBaza.TryGetValue(klucz, baza) AndAlso przed(i).Krycie = Math.Clamp(baza + delta, 0, PelneKrycie) Then
                        nowyDelta = po(i).Krycie - baza
                    Else
                        If przed(i).Krycie = PelneKrycie AndAlso po(i).Krycie < PelneKrycie AndAlso delta > 0 Then
                            delta = 0
                        ElseIf przed(i).Krycie = 0 AndAlso po(i).Krycie > 0 AndAlso delta < 0 Then
                            delta = 0
                        End If
                        nowyDelta = delta + po(i).Krycie - przed(i).Krycie
                    End If
                    _krycie(klucz) = Math.Clamp(nowyDelta, -PelneKrycie, PelneKrycie)
                End If
                If przed(i).TrybMieszania <> po(i).TrybMieszania Then _tryby(klucz) = po(i).TrybMieszania
            Next
        End Sub

        ''' <param name="suwak">Bieżąca wartość suwaka dla warstwy o podanym indeksie (Nothing - warstwa bez suwaka).</param>
        Public Sub Zastosuj(zestaw As ZestawWarstw, Optional suwak As Func(Of Integer, Integer?) = Nothing)
            For i = 0 To zestaw.Liczba - 1
                Dim w = zestaw(i)
                Dim klucz = KluczWarstwy(w)
                Dim delta As Integer
                Dim tryb As TrybMieszania
                _ostatniaBaza(klucz) = w.Krycie
                If _krycie.TryGetValue(klucz, delta) Then
                    Dim suwakZmiany As Integer
                    Dim suwakTeraz As Integer? = If(suwak Is Nothing, Nothing, suwak(i))
                    If suwakTeraz.HasValue AndAlso _suwakPrzyZmianie.TryGetValue(klucz, suwakZmiany) AndAlso suwakZmiany > 0 Then
                        delta = CInt(Math.Round(delta * suwakTeraz.Value / CDbl(suwakZmiany), MidpointRounding.AwayFromZero))
                    End If
                    w.Krycie = Math.Clamp(w.Krycie + delta, 0, PelneKrycie)
                End If
                If _tryby.TryGetValue(klucz, tryb) Then w.TrybMieszania = tryb
            Next
        End Sub
    End Class

    Public Function Dodaj(nazwa As String, Optional krycie As Integer = PelneKrycie, Optional adres As String = "",
                          Optional zbior As String = "", Optional zalecanyPiksel As Double = 0,
                          Optional typZrodla As TypUslugiMapowej = TypUslugiMapowej.Nieznana,
                          Optional nakladka As Boolean = False,
                          Optional umiescPodNakladkami As Boolean = False,
                          Optional ignorujSsl As Boolean = False,
                          Optional trybMieszania As TrybMieszania = TrybMieszania.Zwykly,
                          Optional maksRozmiarSegmentu As Integer = 0) As WynikDodania
        If String.IsNullOrEmpty(nazwa) Then Return WynikDodania.JuzWybrana
        'ta sama warstwa dwa razy - serwer narysowałby ją podwójnie, a pomyłkowe kliknięcie trudno było cofnąć
        If Zawiera(If(adres, ""), nazwa) Then Return WynikDodania.JuzWybrana
        If _warstwy.Count >= MaksLiczba Then Return WynikDodania.BrakMiejsca
        Dim nowa As New WarstwaWybrana With {
            .Nazwa = nazwa,
            .Adres = If(adres, ""),
            .Zbior = If(zbior, ""),
            .Krycie = PoprawneKrycie(krycie),
            .ZalecanyPiksel = If(zalecanyPiksel > 0 AndAlso Not Double.IsInfinity(zalecanyPiksel), zalecanyPiksel, 0),
            .TypZrodla = typZrodla,
            .Nakladka = nakladka,
            .IgnorujSsl = ignorujSsl,
            .TrybMieszania = trybMieszania,
            .MaksRozmiarSegmentu = Math.Max(0, maksRozmiarSegmentu)
        }
        If umiescPodNakladkami AndAlso RozpoznajRole(nowa) = RolaWarstwy.Podklad AndAlso _warstwy.Count > 0 Then
            'podkład dodany po wybraniu nakładki lub cieniowania wsuwany jest pod nie, żeby nie zakrył ich sobą
            Dim indeksWstawienia As Integer = _warstwy.Count
            While indeksWstawienia > 0 AndAlso RozpoznajRole(_warstwy(indeksWstawienia - 1)) <> RolaWarstwy.Podklad
                indeksWstawienia -= 1
            End While
            _warstwy.Insert(indeksWstawienia, nowa)
        Else
            _warstwy.Add(nowa)
        End If
        Return WynikDodania.Dodano
    End Function

    Private Shared ReadOnly ZbioryNakladek As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        "Waymarked_Trails",
        "dzialki_ewid_EGIB",
        "uzbrojenie_terenu_KIUT",
        "rejestr_granic_jednostki_teryt",
        "rejestr_granic_punkty_adresowe",
        "rejestr_nazw_geograficznych",
        "osnowy_geodezyjne",
        "szczyty",
        "obszary_chronione_GDOS",
        "zabytki_NID",
        "zabytki_archeo_NID",
        "zabytki_pomniki_historii_NID",
        "zabytki_unesco_NID",
        "zabytki_groby_wojenne_NID",
        "zabytki_ewidencja_nieruchomych_NID",
        "zabytki_ewidencja_archeo_NID",
        "zabytki_zasiegi_NID",
        "Lasy_Panstwowe_Turystyka",
        "Lasy_Panstwowe_Dojazdy_Ppoz",
        "Lasy_Panstwowe_Ochronnosc",
        "Lasy_Panstwowe_Lowiectwo",
        "litwa_inspire_wms"
    }

    ''' <summary>Rozpoznaje kartograficzną rolę warstwy (podkład, czyste cieniowanie, hipsometria, nakładka).</summary>
    Public Shared Function RozpoznajRole(w As WarstwaWybrana) As RolaWarstwy
        If w Is Nothing Then Return RolaWarstwy.Podklad
        Return RozpoznajRole(w.Zbior, w.Nazwa, w.Nakladka)
    End Function

    ''' <summary>Rozpoznaje kartograficzną rolę warstwy na podstawie nazwy zbioru, nazwy technicznej i flagi nakładki.</summary>
    Public Shared Function RozpoznajRole(zbior As String, nazwa As String, Optional nakladka As Boolean = False) As RolaWarstwy
        Dim z = If(zbior, "").Trim()
        Dim n = If(nazwa, "").Trim()
        Dim zl = z.ToLowerInvariant()
        Dim nl = n.ToLowerInvariant()

        If zl = "numer_mod_terenu_cieniowanie_wmts" OrElse zl = "slowacja_dmr_wms" OrElse
           zl = "niemcy_brandenburgia_dgm_wms" OrElse
           (zl = "niemcy_saksonia_hoehe_wms" AndAlso nl = "relief_standard") OrElse
           nl = "isok_cien" OrElse nl = "dgmshade" OrElse nl = "relief_standard" Then
            Return RolaWarstwy.Cieniowanie
        End If

        If zl = "numer_mod_terenu_hipsometria_wmts" OrElse nl = "hipsometria" Then
            Return RolaWarstwy.Hipsometria
        End If

        If nakladka OrElse ZbioryNakladek.Contains(z) Then
            Return RolaWarstwy.Nakladka
        End If

        If zl = "baltyk_batymetria_wms" AndAlso (nl = "emodnet:contours" OrElse nl = "coastlines") Then
            Return RolaWarstwy.Nakladka
        End If

        ' Heurystyka dla serwerów dodanych ręcznie przez użytkownika: wyklucza pełne mapy z wbudowanym cieniowaniem
        ' (np. OpenTopoMap, BDOOCieniowanie, HipsoCien), które nie powinny dostawać trybu Rzeźba terenu i 70%.
        Dim polaczone = zl & " " & nl
        Dim maZlozonaMape = polaczone.Contains("topo") OrElse polaczone.Contains("bdoo") OrElse
                            polaczone.Contains("hipso") OrElse polaczone.Contains("hypso") OrElse
                            polaczone.Contains("ogolnogeograf") OrElse polaczone.Contains("ogólnogeograf")
        If Not maZlozonaMape AndAlso (polaczone.Contains("cieniow") OrElse polaczone.Contains("hillshade") OrElse
                                      polaczone.Contains("shaded") OrElse polaczone.Contains("relief")) Then
            Return RolaWarstwy.Cieniowanie
        End If
        If Not maZlozonaMape AndAlso (polaczone.Contains("hipsometr") OrElse polaczone.Contains("hypsometr")) Then
            Return RolaWarstwy.Hipsometria
        End If

        Return RolaWarstwy.Podklad
    End Function

    ''' <summary>Czy warstwa jest czystym cieniowaniem rzeźby terenu (nadającym się do trybu Rzeźba terenu).</summary>
    Public Shared Function CzyWarstwaCieniowania(zbior As String, nazwa As String) As Boolean
        Return RozpoznajRole(zbior, nazwa, False) = RolaWarstwy.Cieniowanie
    End Function

    ''' <summary>
    ''' Czy wynik ma przezroczyste tło: tylko wtedy, gdy przezroczysta jest najniższa warstwa (same nakładki, nakładka
    ''' albo krycie poniżej 100% na spodzie). Warstwy wyżej (np. cieniowanie 70%) program nakłada w pamięci na pełny
    ''' podkład, więc nie wymagają pobierania podkładu z przezroczystym tłem - serwer TOPO_SERIA oddaje wtedy część
    ''' pikseli skanu jako NoData i w mapie powstają półprzezroczyste dziury.
    ''' </summary>
    Public Function CzyPrzezroczystyPodklad() As Boolean
        Return CzySameNakladki() OrElse (_warstwy.Count > 0 AndAlso (_warstwy(0).Krycie < PelneKrycie OrElse _warstwy(0).Nakladka))
    End Function

    ''' <summary>Czy wszystkie wybrane warstwy są przezroczystymi nakładkami (brak podkładu pod spodem).</summary>
    Public Function CzySameNakladki() As Boolean
        Return _warstwy.Count > 0 AndAlso _warstwy.All(Function(w) w.Nakladka)
    End Function

    ''' <summary>
    ''' Zwraca pierwszą nakładkę zasłoniętą przez warstwy nad nią albo Nothing. Z próbkami podglądu wszystkich warstw
    ''' (<paramref name="piksele"/>) decyduje pomiar widoczności (<see cref="KontrolaKanapki"/>), bez nich - reguła:
    ''' nad nakładką leży pełnokryjąca warstwa w trybie Zwykłym.
    ''' </summary>
    Public Function ZnajdzPrzykrytaNakladke(Optional piksele As Func(Of WarstwaWybrana, Integer()) = Nothing) As WarstwaWybrana
        Dim pomiary = If(_warstwy.Count > 1, KontrolaKanapki.Zmierz(_warstwy, piksele), Nothing)
        If pomiary IsNot Nothing Then
            For i = 0 To _warstwy.Count - 2
                If _warstwy(i).Nakladka AndAlso pomiary(i).MaTresc AndAlso pomiary(i).NaWierzchu >= 0.2 AndAlso
                   pomiary(i).Widocznosc < KontrolaKanapki.ProgZasloniecia Then Return _warstwy(i)
            Next
            Return Nothing
        End If
        For i = 0 To _warstwy.Count - 2
            If Not _warstwy(i).Nakladka Then Continue For
            For j = i + 1 To _warstwy.Count - 1
                If Not _warstwy(j).Nakladka AndAlso _warstwy(j).Krycie >= PelneKrycie AndAlso _warstwy(j).TrybMieszania = TrybMieszania.Zwykly Then
                    Return _warstwy(i)
                End If
            Next
        Next
        Return Nothing
    End Function

    ''' <summary>
    ''' Zwraca czytelne ostrzeżenie o problemie z kolejnością, kryciem lub trybem mieszania warstw (np. zasłonięta
    ''' nakładka, drugi pełnokryjący podkład, warstwa niewidoczna przez tryb mieszania), albo pusty tekst.
    ''' Z próbkami podglądu wszystkich warstw (<paramref name="piksele"/>) zasłonięcie wynika z pomiaru
    ''' (<see cref="KontrolaKanapki"/>) - podkład z lukami nie zasłania warstw pod lukami; bez próbek - z reguł dla ról warstw.
    ''' </summary>
    Public Function OstrzezenieKolejnosci(Optional nazwaWarstwy As Func(Of WarstwaWybrana, String) = Nothing,
                                          Optional piksele As Func(Of WarstwaWybrana, Integer()) = Nothing) As String
        If _warstwy.Count = 0 Then Return ""
        Dim dajNazwe = If(nazwaWarstwy, Function(w As WarstwaWybrana) w.Nazwa)
        Dim zPomiarem As Boolean = _warstwy.Count > 1 AndAlso piksele IsNot Nothing AndAlso _warstwy.All(Function(w) piksele(w) IsNot Nothing)
        Dim problemy = KontrolaKanapki.Problemy(_warstwy, dajNazwe, If(zPomiarem, piksele, Nothing))
        If zPomiarem Then Return If(problemy.Count > 0, problemy(0).Opis, "")
        Dim zRegul = OstrzezenieZRegul(dajNazwe)
        If zRegul <> "" Then Return zRegul
        Return If(problemy.Count > 0, problemy(0).Opis, "")
    End Function

    ' Zasłonięcie bez próbek: warstwa nie-podkład pod pełnokryjącym podkładem w trybie Zwykłym, drugi taki podkład.
    Private Function OstrzezenieZRegul(dajNazwe As Func(Of WarstwaWybrana, String)) As String
        If _warstwy.Count < 2 Then Return ""

        For i = 0 To _warstwy.Count - 2
            Dim rolaI = RozpoznajRole(_warstwy(i))
            If rolaI = RolaWarstwy.Podklad Then Continue For
            For j = i + 1 To _warstwy.Count - 1
                If RozpoznajRole(_warstwy(j)) = RolaWarstwy.Podklad AndAlso
                   _warstwy(j).Krycie >= PelneKrycie AndAlso
                   _warstwy(j).TrybMieszania = TrybMieszania.Zwykly Then
                    If rolaI = RolaWarstwy.Nakladka Then
                        Return "Uwaga: nakładka """ & dajNazwe(_warstwy(i)) & """ leży pod pełnokryjącym podkładem i może zostać zasłonięta."
                    End If
                    Return "Uwaga: warstwa """ & dajNazwe(_warstwy(i)) & """ leży pod pełnokryjącym podkładem i może zostać zasłonięta (użyj ""Ułóż automatycznie"")."
                End If
            Next
        Next

        For j = 1 To _warstwy.Count - 1
            If RozpoznajRole(_warstwy(j)) = RolaWarstwy.Podklad AndAlso
               _warstwy(j).Krycie >= PelneKrycie AndAlso
               _warstwy(j).TrybMieszania = TrybMieszania.Zwykly Then
                Return "Uwaga: podkład """ & dajNazwe(_warstwy(j)) & """ (100%, Zwykły) całkowicie zasłania warstwy leżące poniżej."
            End If
        Next

        Return ""
    End Function

    ''' <summary>
    ''' Porządkuje kanapkę według ról kartograficznych (podkłady → cieniowanie → hipsometria → nakładki)
    ''' z zachowaniem kolejności względnej w grupach. Dla cieniowania i hipsometrii nad innymi warstwami
    ''' ustawia domyślny tryb mieszania i krycie (tylko gdy miały wartości domyślne). Tryb cieniowania zależy od
    ''' podkładu pod nim: <paramref name="udzialBieli"/> podaje udział białego papieru w próbce podkładu
    ''' (<see cref="DoborCieniowania"/>), tak samo tryb hipsometrii. Z próbkami podglądu (<paramref name="piksele"/>) wyższy
    ''' podkład 100% Zwykły, który zasłania niższy, dostaje tryb zachowujący obie mapy. Tryb najniższej warstwy wraca
    ''' do Zwykłego. Zwraca True, jeśli kolejność, krycie lub tryb mieszania uległy zmianie.
    ''' </summary>
    Public Function UlozAutomatycznie(Optional udzialBieli As Func(Of WarstwaWybrana, Double?) = Nothing,
                                      Optional piksele As Func(Of WarstwaWybrana, Integer()) = Nothing) As Boolean
        If _warstwy.Count <= 1 Then Return False
        If udzialBieli Is Nothing AndAlso piksele IsNot Nothing Then udzialBieli = Function(w) DoborCieniowania.UdzialBieli(piksele(w))

        Dim podklady As New List(Of WarstwaWybrana)()
        Dim cieniowania As New List(Of WarstwaWybrana)()
        Dim hipsometrie As New List(Of WarstwaWybrana)()
        Dim nakladki As New List(Of WarstwaWybrana)()

        For Each w In _warstwy
            Select Case RozpoznajRole(w)
                Case RolaWarstwy.Cieniowanie : cieniowania.Add(w)
                Case RolaWarstwy.Hipsometria : hipsometrie.Add(w)
                Case RolaWarstwy.Nakladka : nakladki.Add(w)
                Case Else : podklady.Add(w)
            End Select
        Next

        Dim nowaLista As New List(Of WarstwaWybrana)(_warstwy.Count)
        nowaLista.AddRange(podklady)
        nowaLista.AddRange(cieniowania)
        nowaLista.AddRange(hipsometrie)
        nowaLista.AddRange(nakladki)

        Dim zmieniono As Boolean = False
        For i = 0 To _warstwy.Count - 1
            If Not Object.ReferenceEquals(_warstwy(i), nowaLista(i)) Then
                zmieniono = True
                Exit For
            End If
        Next

        For i = 1 To nowaLista.Count - 1
            Dim w = nowaLista(i)
            ' nad warstwą „Tylko w lukach” warstwa jest podkładem tej pary (uzupełnienie tylko pod jej lukami), więc
            ' krycie i tryb cieniowania lub hipsometrii zrobiłyby z niej półprzezroczysty obraz bez uzupełnienia
            If nowaLista(i - 1).TrybMieszania = TrybMieszania.UzupelnijLuki Then Continue For
            Select Case RozpoznajRole(w)
                Case RolaWarstwy.Cieniowanie
                    ' tryb zależny od podkładu (DoborCieniowania); ustawienia wybrane przez użytkownika zostają
                    If DoborCieniowania.CzyUstawieniaDomyslne(w) Then
                        Dim podklad = DoborCieniowania.PodkladPod(nowaLista, i)
                        Dim tryb = DoborCieniowania.TrybDlaPodkladu(podklad, If(podklad Is Nothing OrElse udzialBieli Is Nothing, Nothing, udzialBieli(podklad)))
                        If w.TrybMieszania <> tryb OrElse w.Krycie <> DoborCieniowania.KrycieCieniowania Then
                            w.TrybMieszania = tryb
                            w.Krycie = DoborCieniowania.KrycieCieniowania
                            zmieniono = True
                        End If
                    End If
                Case RolaWarstwy.Hipsometria
                    ' tryb zależny od podkładu (KontrolaKanapki.TrybHipsometrii); tryb i krycie wybrane przez użytkownika zostają
                    Dim domyslnyTryb = w.TrybMieszania = TrybMieszania.Zwykly OrElse
                        (w.Krycie = KontrolaKanapki.KrycieHipsometrii AndAlso (w.TrybMieszania = TrybMieszania.Mnozenie OrElse w.TrybMieszania = TrybMieszania.Nakladka))
                    If domyslnyTryb Then
                        Dim podklad = DoborCieniowania.PodkladPod(nowaLista, i)
                        Dim tryb = KontrolaKanapki.TrybHipsometrii(podklad, If(podklad Is Nothing OrElse udzialBieli Is Nothing, Nothing, udzialBieli(podklad)))
                        If w.TrybMieszania <> tryb Then
                            w.TrybMieszania = tryb
                            zmieniono = True
                        End If
                    End If
                    If w.Krycie = PelneKrycie Then
                        w.Krycie = KontrolaKanapki.KrycieHipsometrii
                        zmieniono = True
                    End If
            End Select
        Next

        ' Najniższa warstwa: przy pobieraniu leży na przezroczystym tle, więc jej tryb mieszania nie ma znaczenia (a podgląd
        ' i mikser pokazują ją jako Zwykły). Krycie nadane przez program cieniowaniu lub hipsometrii, które zostały bez
        ' podkładu, robiło z mapy półprzezroczysty, wyblakły obraz (zmierzone: jasność +75 przy 50%).
        Dim dol = nowaLista(0)
        If dol.TrybMieszania <> TrybMieszania.Zwykly AndAlso dol.TrybMieszania <> TrybMieszania.UzupelnijLuki Then
            Dim rolaDol = RozpoznajRole(dol)
            Dim kryciePrzezProgram = (rolaDol = RolaWarstwy.Cieniowanie AndAlso DoborCieniowania.CzyUstawieniaDomyslne(dol)) OrElse
                                     (rolaDol = RolaWarstwy.Hipsometria AndAlso dol.Krycie = KontrolaKanapki.KrycieHipsometrii)
            If kryciePrzezProgram Then dol.Krycie = PelneKrycie
            dol.TrybMieszania = TrybMieszania.Zwykly
            zmieniono = True
        End If

        ' Wyższy podkład 100% w trybie Zwykłym (ustawienia domyślne), który w pomiarze na próbkach całkowicie zasłania
        ' podkład pod nim, dostaje tryb mieszania zachowujący obie mapy (KontrolaKanapki.TrybWyzszegoPodkladu).
        If piksele IsNot Nothing Then
            For j = 1 To nowaLista.Count - 1
                Dim gorny = nowaLista(j)
                If RozpoznajRole(gorny) <> RolaWarstwy.Podklad OrElse gorny.Krycie <> PelneKrycie OrElse gorny.TrybMieszania <> TrybMieszania.Zwykly Then Continue For
                Dim dolny = DoborCieniowania.PodkladPod(nowaLista, j)
                If dolny Is Nothing OrElse dolny.TrybMieszania = TrybMieszania.UzupelnijLuki Then Continue For
                Dim pomiary = KontrolaKanapki.Zmierz(nowaLista.Take(j + 1).ToList(), piksele)
                If pomiary Is Nothing Then Continue For
                Dim p = pomiary(nowaLista.IndexOf(dolny))
                If p.MaTresc AndAlso p.NaWierzchu >= 0.2 AndAlso p.Widocznosc < KontrolaKanapki.ProgZasloniecia Then
                    Dim nowe = KontrolaKanapki.TrybWyzszegoPodkladu(dolny, gorny)
                    gorny.TrybMieszania = nowe.Tryb
                    gorny.Krycie = nowe.Krycie
                    zmieniono = True
                End If
            Next
        End If

        If zmieniono Then
            _warstwy.Clear()
            _warstwy.AddRange(nowaLista)
        End If
        Return zmieniono
    End Function

    Public Sub Usun(indeks As Integer)
        If indeks >= 0 AndAlso indeks < _warstwy.Count Then _warstwy.RemoveAt(indeks)
    End Sub

    Public Sub Wyczysc()
        _warstwy.Clear()
    End Sub

    ''' <summary>Przenosi warstwę na inną pozycję (indeksy w kolejności nakładania). Zwraca nową pozycję warstwy.</summary>
    Public Function Przenies(zIndeksu As Integer, naIndeks As Integer) As Integer
        If zIndeksu < 0 OrElse zIndeksu >= _warstwy.Count Then Return zIndeksu
        naIndeks = Math.Max(0, Math.Min(_warstwy.Count - 1, naIndeks))
        If naIndeks = zIndeksu Then Return zIndeksu
        Dim w = _warstwy(zIndeksu)
        _warstwy.RemoveAt(zIndeksu)
        _warstwy.Insert(naIndeks, w)
        Return naIndeks
    End Function

    ''' <summary>
    ''' Warstwa o najmniejszym zalecanym rozmiarze piksela (najdokładniejsza) - wg niej dobierany jest piksel sesji, żeby
    ''' żadna warstwa kanapki nie traciła szczegółów (mniej dokładne są przeskalowane). Nothing - żadna warstwa nie ma
    ''' zalecanego rozmiaru. Przy równych wartościach - niższa warstwa.
    ''' </summary>
    Public Function NajdokladniejszaWarstwa() As WarstwaWybrana
        Return _warstwy.Where(Function(w) w.ZalecanyPiksel > 0).OrderBy(Function(w) w.ZalecanyPiksel).FirstOrDefault()
    End Function

    ''' <summary>Warstwa o największym zalecanym rozmiarze piksela (Nothing - brak zalecanych rozmiarów).</summary>
    Public Function NajmniejDokladnaWarstwa() As WarstwaWybrana
        Return _warstwy.Where(Function(w) w.ZalecanyPiksel > 0).OrderByDescending(Function(w) w.ZalecanyPiksel).FirstOrDefault()
    End Function

    ''' <summary>
    ''' Wyznacza bezpieczny maksymalny bok segmentu w pikselach dla aktywnego zestawu warstw.
    ''' Obliczany jako Min() z limitów warstw (odrzucając limity &lt;= 0). Jeśli żadna warstwa nie ma limitu, zwraca domyślny bok.
    ''' </summary>
    Public Function BezpiecznyBokSegmentu(domyslnyBok As Integer) As Integer
        Dim limity = _warstwy.Select(Function(w) w.MaksRozmiarSegmentu).Where(Function(lim) lim > 0).ToList()
        If limity.Count = 0 Then Return domyslnyBok
        Return Math.Min(domyslnyBok, limity.Min())
    End Function

    Public Sub UstawKrycie(indeks As Integer, krycie As Integer)
        If indeks >= 0 AndAlso indeks < _warstwy.Count Then _warstwy(indeks).Krycie = PoprawneKrycie(krycie)
    End Sub

    Public Sub UstawTrybMieszania(indeks As Integer, tryb As TrybMieszania)
        If indeks >= 0 AndAlso indeks < _warstwy.Count Then _warstwy(indeks).TrybMieszania = tryb
    End Sub

    Public Shared Function PoprawneKrycie(krycie As Integer) As Integer
        Return Math.Max(MinKrycie, Math.Min(PelneKrycie, krycie))
    End Function

    ''' <summary>
    ''' Grupy warstw pobieranych razem dla jednego segmentu. Sąsiednie warstwy tego samego serwera o pełnym kryciu
    ''' i zwykłym trybie mieszania pobierane są razem (WMS - jednym zapytaniem, serwer nakłada je sam), a osobno:
    ''' każda warstwa o kryciu mniejszym niż 100%, z innym trybem mieszania i każda zmiana serwera.
    ''' </summary>
    Public Function GrupyZapytan() As List(Of GrupaZapytania)
        Dim grupy As New List(Of GrupaZapytania)
        Dim biezaca As GrupaZapytania = Nothing
        For Each w In _warstwy
            If w.Krycie >= PelneKrycie AndAlso w.TrybMieszania = TrybMieszania.Zwykly AndAlso
               biezaca IsNot Nothing AndAlso biezaca.Krycie >= PelneKrycie AndAlso biezaca.TrybMieszania = TrybMieszania.Zwykly AndAlso
               String.Equals(biezaca.Adres, w.Adres, StringComparison.OrdinalIgnoreCase) AndAlso
               biezaca.EfektywnyTyp = w.EfektywnyTyp AndAlso
               biezaca.IgnorujSsl = w.IgnorujSsl Then
                biezaca.Warstwy.Add(w.Nazwa)
                biezaca.Rola = CType(Math.Min(CInt(biezaca.Rola), CInt(RozpoznajRole(w))), RolaWarstwy)
            Else
                biezaca = New GrupaZapytania With {
                    .Krycie = w.Krycie,
                    .TrybMieszania = w.TrybMieszania,
                    .Adres = w.Adres,
                    .TypZrodla = w.TypZrodla,
                    .Nakladka = w.Nakladka,
                    .IgnorujSsl = w.IgnorujSsl,
                    .Rola = RozpoznajRole(w)
                }
                biezaca.Warstwy.Add(w.Nazwa)
                grupy.Add(biezaca)
            End If
        Next
        Return grupy
    End Function

    ''' <summary>Krycie warstw w polu conf.txt, np. "100;60;100"; same pełne krycia - pusty tekst.</summary>
    Public Function TekstKrycia() As String
        If Not _warstwy.Any(Function(w) w.Krycie < PelneKrycie) Then Return ""
        Return String.Join(";", _warstwy.Select(Function(w) w.Krycie.ToString(CultureInfo.InvariantCulture)))
    End Function

    ''' <summary>Tryby mieszania warstw w polu conf.txt, np. "0;1;0"; same zwykłe - pusty tekst.</summary>
    Public Function TekstTrybowMieszania() As String
        If Not _warstwy.Any(Function(w) w.TrybMieszania <> TrybMieszania.Zwykly) Then Return ""
        Return String.Join(";", _warstwy.Select(Function(w) CInt(w.TrybMieszania).ToString(CultureInfo.InvariantCulture)))
    End Function

    ''' <summary>Krycie kolejnych warstw z pola conf.txt; brakujące lub nieczytelne wartości - pełne krycie.</summary>
    Public Shared Function KryciaZTekstu(tekst As String, liczba As Integer) As List(Of Integer)
        Dim wynik As New List(Of Integer)
        Dim czesci = If(tekst, "").Split(";"c)
        For i = 0 To liczba - 1
            Dim k As Integer = PelneKrycie
            If i < czesci.Length Then
                Dim v As Integer
                If Integer.TryParse(czesci(i).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, v) Then k = PoprawneKrycie(v)
            End If
            wynik.Add(k)
        Next
        Return wynik
    End Function

    ''' <summary>Tryby mieszania kolejnych warstw z pola conf.txt; brakujące lub nieczytelne - tryb zwykły.</summary>
    Public Shared Function TrybyMieszaniaZTekstu(tekst As String, liczba As Integer) As List(Of TrybMieszania)
        Dim wynik As New List(Of TrybMieszania)
        Dim czesci = If(tekst, "").Split(";"c)
        For i = 0 To liczba - 1
            Dim t As TrybMieszania = TrybMieszania.Zwykly
            If i < czesci.Length AndAlso Not String.IsNullOrWhiteSpace(czesci(i)) Then
                Dim v As Integer
                If Integer.TryParse(czesci(i).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, v) AndAlso
                   [Enum].IsDefined(GetType(TrybMieszania), v) Then
                    t = CType(v, TrybMieszania)
                Else
                    t = TrybMieszaniaRozszerzenia.ZTekstu(czesci(i))
                End If
            End If
            wynik.Add(t)
        Next
        Return wynik
    End Function

    ''' <summary>Wartości kolejnych warstw połączone separatorem (pole conf.txt adresów lub zbiorów).</summary>
    Public Shared Function Polacz(wartosci As IEnumerable(Of String)) As String
        Return String.Join(Separator.ToString(), wartosci.Select(Function(w) If(w, "")))
    End Function

    ''' <summary>
    ''' Wartości kolejnych warstw z pola conf.txt; brakujące (pole puste - pliki starszych wersji, albo krótsze) -
    ''' wartość domyślna (adres serwera lub zbiór całej sesji).
    ''' </summary>
    Public Shared Function Rozdziel(tekst As String, liczba As Integer, domyslna As String) As List(Of String)
        Dim czesci = If(String.IsNullOrEmpty(tekst), New String() {}, tekst.Split(Separator))
        Dim wynik As New List(Of String)
        For i = 0 To liczba - 1
            wynik.Add(If(i < czesci.Length AndAlso czesci(i).Trim() <> "", czesci(i).Trim(), If(domyslna, "")))
        Next
        Return wynik
    End Function

    ''' <summary>Zestaw z nazw warstw i pól conf.txt (krycie, adresy, zbiory i tryby mieszania warstw).</summary>
    Public Shared Function ZNazw(nazwy As IEnumerable(Of String), Optional tekstKrycia As String = "",
                                 Optional adresy As IList(Of String) = Nothing, Optional zbiory As IList(Of String) = Nothing,
                                 Optional tekstTrybow As String = "") As ZestawWarstw
        Dim z As New ZestawWarstw()
        Dim lista = nazwy.Where(Function(n) Not String.IsNullOrEmpty(n)).ToList()
        Dim krycia = KryciaZTekstu(tekstKrycia, lista.Count)
        Dim tryby = TrybyMieszaniaZTekstu(tekstTrybow, lista.Count)
        For i = 0 To lista.Count - 1
            z.Dodaj(lista(i), krycia(i),
                    If(adresy IsNot Nothing AndAlso i < adresy.Count, adresy(i), ""),
                    If(zbiory IsNot Nothing AndAlso i < zbiory.Count, zbiory(i), ""),
                    trybMieszania:=tryby(i))
        Next
        Return z
    End Function

    ''' <summary>
    ''' Uzupełnia brakujący adres serwera (i zbiór) warstw z wczytanych zbiorów map. conf.txt z wersji 3.11 i starszych
    ''' nie ma wierszy z adresem, więc warstwa była czerwona, a podgląd kończył się angielskim wyjątkiem o złym URI
    ''' (ręczne testy H5/B1). Najpierw szuka w zbiorze warstwy, potem we wszystkich zbiorach. Zwraca liczbę uzupełnionych.
    ''' </summary>
    Public Function UzupelnijBrakujaceAdresy(zbiory As IEnumerable(Of KeyValuePair(Of String, PlikWarstw))) As Integer
        Dim lista = zbiory.Where(Function(p) p.Value IsNot Nothing).ToList()
        Dim uzupelnione = 0
        For Each w In Warstwy
            If Not String.IsNullOrWhiteSpace(w.Adres) Then Continue For
            Dim kandydaci = lista.Where(Function(p) String.Equals(p.Key, w.Zbior, StringComparison.OrdinalIgnoreCase)).
                                  Concat(lista)
            For Each p In kandydaci
                If p.Value.Znajdz(w.Nazwa) Is Nothing OrElse String.IsNullOrWhiteSpace(p.Value.Adres) Then Continue For
                w.Adres = p.Value.Adres
                w.Zbior = p.Key
                uzupelnione += 1
                Exit For
            Next
        Next
        Return uzupelnione
    End Function

End Class

''' <summary>Nakładanie warstw rastrowych z kryciem i trybami mieszania (piksele ARGB 32-bit, Format32bppArgb).</summary>
Public NotInheritable Class NakladanieWarstw

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Nakłada <paramref name="warstwa"/> na <paramref name="cel"/> z kryciem w procentach i wybranym trybem mieszania.
    ''' Przezroczystość pikseli warstwy (np. tło PNG) jest uwzględniana razem z kryciem.
    ''' </summary>
    Public Shared Sub Naloz(cel() As Integer, warstwa() As Integer, krycie As Integer, Optional tryb As TrybMieszania = TrybMieszania.Zwykly)
        If cel Is Nothing OrElse warstwa Is Nothing Then Exit Sub
        Dim k As Double = Math.Max(0, Math.Min(100, krycie)) / 100.0
        Dim n As Integer = Math.Min(cel.Length, warstwa.Length)
        'warstwa uzupełniająca luki leży pod warstwą z lukami, więc nakłada się ją zwykle
        If tryb = TrybMieszania.UzupelnijLuki Then tryb = TrybMieszania.Zwykly
        If tryb = TrybMieszania.Zwykly Then
            For i = 0 To n - 1
                Dim s As Integer = warstwa(i)
                Dim sa As Double = ((s >> 24) And &HFF) / 255.0 * k
                If sa <= 0 Then Continue For
                Dim d As Integer = cel(i)
                Dim da As Double = ((d >> 24) And &HFF) / 255.0
                Dim oa As Double = sa + da * (1 - sa)
                Dim r As Double = (((s >> 16) And &HFF) * sa + ((d >> 16) And &HFF) * da * (1 - sa)) / oa
                Dim g As Double = (((s >> 8) And &HFF) * sa + ((d >> 8) And &HFF) * da * (1 - sa)) / oa
                Dim b As Double = ((s And &HFF) * sa + (d And &HFF) * da * (1 - sa)) / oa
                cel(i) = (Bajt(oa * 255) << 24) Or (Bajt(r) << 16) Or (Bajt(g) << 8) Or Bajt(b)
            Next
        Else
            For i = 0 To n - 1
                Dim s As Integer = warstwa(i)
                Dim sa As Double = ((s >> 24) And &HFF) / 255.0 * k
                If sa <= 0 Then Continue For
                Dim d As Integer = cel(i)
                Dim da As Double = ((d >> 24) And &HFF) / 255.0
                If da <= 0 Then
                    cel(i) = (Bajt(sa * 255) << 24) Or (s And &HFFFFFF)
                    Continue For
                End If

                Dim br As Double = ((d >> 16) And &HFF) / 255.0
                Dim bg As Double = ((d >> 8) And &HFF) / 255.0
                Dim bb As Double = (d And &HFF) / 255.0
                Dim lr As Double = ((s >> 16) And &HFF) / 255.0
                Dim lg As Double = ((s >> 8) And &HFF) / 255.0
                Dim lb As Double = (s And &HFF) / 255.0

                Dim mr As Double, mg As Double, mb As Double
                Select Case tryb
                    Case TrybMieszania.Mnozenie
                        ' 2 Mnożenie: Cb * Cs
                        mr = br * lr
                        mg = bg * lg
                        mb = bb * lb
                    Case TrybMieszania.Ciemniej
                        ' 3 Ciemniej: min(Cb, Cs)
                        mr = Math.Min(br, lr)
                        mg = Math.Min(bg, lg)
                        mb = Math.Min(bb, lb)
                    Case TrybMieszania.Jasniej
                        ' 4 Jaśniej: max(Cb, Cs)
                        mr = Math.Max(br, lr)
                        mg = Math.Max(bg, lg)
                        mb = Math.Max(bb, lb)
                    Case TrybMieszania.Ekran
                        ' 5 Ekran: 1 - (1-Cb)*(1-Cs)
                        mr = 1.0 - (1.0 - br) * (1.0 - lr)
                        mg = 1.0 - (1.0 - bg) * (1.0 - lg)
                        mb = 1.0 - (1.0 - bb) * (1.0 - lb)
                    Case TrybMieszania.Nakladka
                        ' 6 Nakładka: mnożenie dla ciemnych, ekran dla jasnych
                        mr = If(br < 0.5, 2.0 * br * lr, 1.0 - 2.0 * (1.0 - br) * (1.0 - lr))
                        mg = If(bg < 0.5, 2.0 * bg * lg, 1.0 - 2.0 * (1.0 - bg) * (1.0 - lg))
                        mb = If(bb < 0.5, 2.0 * bb * lb, 1.0 - 2.0 * (1.0 - bb) * (1.0 - lb))
                    Case TrybMieszania.RzezbaTerenu
                        ' 7 Rzeźba terenu: Cb * (jasność cieniowania / jasność płaskiego terenu)
                        Dim f = TrybMieszaniaRozszerzenia.WspolczynnikRzezby((lr + lg + lb) / 3.0)
                        mr = Math.Min(1.0, br * f)
                        mg = Math.Min(1.0, bg * f)
                        mb = Math.Min(1.0, bb * f)
                    Case Else
                        mr = lr
                        mg = lg
                        mb = lb
                End Select

                Dim oa As Double = sa + da * (1.0 - sa)
                Dim wr As Double = sa * (1.0 - da) * lr + sa * da * mr + (1.0 - sa) * da * br
                Dim wg As Double = sa * (1.0 - da) * lg + sa * da * mg + (1.0 - sa) * da * bg
                Dim wb As Double = sa * (1.0 - da) * lb + sa * da * mb + (1.0 - sa) * da * bb
                Dim r As Double = wr / oa * 255.0
                Dim g As Double = wg / oa * 255.0
                Dim b As Double = wb / oa * 255.0
                cel(i) = (Bajt(oa * 255) << 24) Or (Bajt(r) << 16) Or (Bajt(g) << 8) Or Bajt(b)
            Next
        End If
    End Sub

    Private Shared Function Bajt(v As Double) As Integer
        Return Math.Max(0, Math.Min(255, CInt(Math.Round(v))))
    End Function

End Class

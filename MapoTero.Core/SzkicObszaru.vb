Option Strict On
Option Explicit On
Option Infer On

''' <summary>Rodzaj rysowanego szkicu obszaru pobierania.</summary>
Public Enum TypSzkicuObszaru
    Wielobok = 0
    Korytarz = 1
    Kolo = 2
    Punkty = 3
End Enum

''' <summary>Trzy stany walidacji szkicu w trakcie rysowania i edycji wierzchołków.</summary>
Public Enum StanSzkicuObszaru
    Nieukonczony = 0
    Poprawny = 1
    Niepoprawny = 2
End Enum

''' <summary>Pojedyncza część wieloboku w szkicu (pierścień zewnętrzny i opcjonalne otwory/wykluczenia).</summary>
Public NotInheritable Class CzescWielobokuSzkicu
    Public ReadOnly Property Zewnetrzny As New List(Of PunktGeo)()
    Public ReadOnly Property Otwory As New List(Of List(Of PunktGeo))()

    Public Function Kopia() As CzescWielobokuSzkicu
        Dim k As New CzescWielobokuSzkicu()
        k.Zewnetrzny.AddRange(Zewnetrzny)
        For Each o In Otwory
            k.Otwory.Add(New List(Of PunktGeo)(o))
        Next
        Return k
    End Function
End Class

''' <summary>
''' Model szkicu obszaru pobierania w Core: przechowuje punkty w WGS84, obsługuje historię cofania,
''' przesuwanie/usuwanie/wstawianie wierzchołków, wiele wieloboków, otwory (wykluczenia), punkty z buforem
''' oraz wykrywanie samoprzecięć i błędnych otworów.
''' </summary>
Public NotInheritable Class SzkicObszaru

    Private NotInheritable Class MigawkaSzkicu
        Public ReadOnly Czesci As List(Of CzescWielobokuSzkicu)
        Public ReadOnly IndeksCzesci As Integer
        Public ReadOnly IndeksOtworu As Integer
        Public ReadOnly Zakonczony As Boolean
        Public ReadOnly PromienMetry As Double

        Public Sub New(czesci As IEnumerable(Of CzescWielobokuSzkicu), indeksCzesci As Integer, indeksOtworu As Integer,
                       zakonczony As Boolean, promienMetry As Double)
            Me.Czesci = czesci.Select(Function(c) c.Kopia()).ToList()
            Me.IndeksCzesci = indeksCzesci
            Me.IndeksOtworu = indeksOtworu
            Me.Zakonczony = zakonczony
            Me.PromienMetry = promienMetry
        End Sub
    End Class

    Private ReadOnly _czesci As New List(Of CzescWielobokuSzkicu)()
    Private ReadOnly _historia As New Stack(Of MigawkaSzkicu)()
    Private _indeksCzesci As Integer = 0
    Private _indeksOtworu As Integer = -1
    Private _zakonczony As Boolean
    Private _promienMetry As Double = 500.0

    Public ReadOnly Property Typ As TypSzkicuObszaru
    Public Property Nazwa As String = ""

    Public Sub New(typ As TypSzkicuObszaru, Optional promienMetry As Double = 500.0)
        Me.Typ = typ
        If Double.IsFinite(promienMetry) AndAlso promienMetry > 0 Then
            _promienMetry = promienMetry
        End If
        _czesci.Add(New CzescWielobokuSzkicu())
    End Sub

    Private ReadOnly Property AktywnePunkty As List(Of PunktGeo)
        Get
            Dim cz = _czesci(_indeksCzesci)
            If _indeksOtworu >= 0 AndAlso _indeksOtworu < cz.Otwory.Count Then
                Return cz.Otwory(_indeksOtworu)
            End If
            Return cz.Zewnetrzny
        End Get
    End Property

    Public ReadOnly Property Punkty As IReadOnlyList(Of PunktGeo)
        Get
            Return AktywnePunkty
        End Get
    End Property

    Public ReadOnly Property CzesciWieloboku As IReadOnlyList(Of CzescWielobokuSzkicu)
        Get
            Return _czesci
        End Get
    End Property

    Public ReadOnly Property IndeksAktywnejCzesci As Integer
        Get
            Return _indeksCzesci
        End Get
    End Property

    Public ReadOnly Property IndeksAktywnegoOtworu As Integer
        Get
            Return _indeksOtworu
        End Get
    End Property

    Public ReadOnly Property CzyEdycjaOtworu As Boolean
        Get
            Return Typ = TypSzkicuObszaru.Wielobok AndAlso _indeksOtworu >= 0
        End Get
    End Property

    Public ReadOnly Property Zakonczony As Boolean
        Get
            Return _zakonczony
        End Get
    End Property

    Public Property PromienMetry As Double
        Get
            Return _promienMetry
        End Get
        Set(value As Double)
            If Double.IsFinite(value) AndAlso value > 0 AndAlso Math.Abs(value - _promienMetry) > 0.0001 Then
                ZapiszMigawke()
                _promienMetry = value
            End If
        End Set
    End Property

    Public ReadOnly Property CzyMoznaCofnac As Boolean
        Get
            Return _historia.Count > 0
        End Get
    End Property

    Public ReadOnly Property Stan As StanSzkicuObszaru
        Get
            Select Case Typ
                Case TypSzkicuObszaru.Wielobok
                    If Not _zakonczony OrElse AktywnePunkty.Count < 3 Then Return StanSzkicuObszaru.Nieukonczony
                    For Each cz In _czesci
                        If cz.Zewnetrzny.Count < 3 Then Return StanSzkicuObszaru.Nieukonczony
                        If CzyZdegenerowanyPierscien(cz.Zewnetrzny) Then Return StanSzkicuObszaru.Niepoprawny
                        If PrzecinajaceBokiPierscienia(cz.Zewnetrzny, True).Count > 0 Then Return StanSzkicuObszaru.Niepoprawny
                        For idxOtw = 0 To cz.Otwory.Count - 1
                            Dim otwor = cz.Otwory(idxOtw)
                            If otwor.Count < 3 Then Return StanSzkicuObszaru.Nieukonczony
                            If CzyZdegenerowanyPierscien(otwor) Then Return StanSzkicuObszaru.Niepoprawny
                            If PrzecinajaceBokiPierscienia(otwor, True).Count > 0 Then Return StanSzkicuObszaru.Niepoprawny
                            If Not CzyOtworPoprawnyWewnatrz(cz.Zewnetrzny, otwor) Then Return StanSzkicuObszaru.Niepoprawny
                            For idxOtw2 = idxOtw + 1 To cz.Otwory.Count - 1
                                If CzyPierscieniePrzecinajaSie(otwor, cz.Otwory(idxOtw2)) Then Return StanSzkicuObszaru.Niepoprawny
                            Next
                        Next
                    Next
                    Return StanSzkicuObszaru.Poprawny

                Case TypSzkicuObszaru.Korytarz
                    If AktywnePunkty.Count < 2 OrElse Not _zakonczony Then Return StanSzkicuObszaru.Nieukonczony
                    Return If(_promienMetry > 0, StanSzkicuObszaru.Poprawny, StanSzkicuObszaru.Niepoprawny)

                Case TypSzkicuObszaru.Kolo
                    If AktywnePunkty.Count < 1 Then Return StanSzkicuObszaru.Nieukonczony
                    Return If(_promienMetry > 0, StanSzkicuObszaru.Poprawny, StanSzkicuObszaru.Niepoprawny)

                Case TypSzkicuObszaru.Punkty
                    If AktywnePunkty.Count < 1 Then Return StanSzkicuObszaru.Nieukonczony
                    Return If(_promienMetry > 0, StanSzkicuObszaru.Poprawny, StanSzkicuObszaru.Niepoprawny)

                Case Else
                    Return StanSzkicuObszaru.Nieukonczony
            End Select
        End Get
    End Property

    Public Sub DodajPunkt(punkt As PunktGeo)
        ZapiszMigawke()
        If Typ = TypSzkicuObszaru.Kolo Then
            AktywnePunkty.Clear()
            AktywnePunkty.Add(punkt)
            _zakonczony = True
            Return
        End If
        AktywnePunkty.Add(punkt)
        If Typ = TypSzkicuObszaru.Punkty Then
            _zakonczony = True
        End If
    End Sub

    Public Sub PrzesunWierzcholek(indeks As Integer, nowyPunkt As PunktGeo, Optional zapiszHistorie As Boolean = True)
        Dim pts = AktywnePunkty
        If indeks < 0 OrElse indeks >= pts.Count Then Return
        If zapiszHistorie Then ZapiszMigawke()
        pts(indeks) = nowyPunkt
    End Sub

    Public Function UsunWierzcholek(indeks As Integer) As Boolean
        Dim pts = AktywnePunkty
        If indeks < 0 OrElse indeks >= pts.Count Then Return False
        ZapiszMigawke()
        pts.RemoveAt(indeks)
        If Typ = TypSzkicuObszaru.Wielobok AndAlso pts.Count < 3 Then _zakonczony = False
        If Typ = TypSzkicuObszaru.Korytarz AndAlso pts.Count < 2 Then _zakonczony = False
        If (Typ = TypSzkicuObszaru.Kolo OrElse Typ = TypSzkicuObszaru.Punkty) AndAlso pts.Count = 0 Then _zakonczony = False
        Return True
    End Function

    Public Function WstawWierzcholek(indeksPo As Integer, punkt As PunktGeo) As Boolean
        If Typ = TypSzkicuObszaru.Kolo OrElse AktywnePunkty.Count = 0 Then Return False
        Dim pts = AktywnePunkty
        Dim docelowy = Math.Max(0, Math.Min(pts.Count, indeksPo + 1))
        ZapiszMigawke()
        pts.Insert(docelowy, punkt)
        Return True
    End Function

    ''' <summary>Dodaje kolejną część (wielobok) do wieloczęściowego szkicu (etap 2E.2).</summary>
    Public Function RozpocznijNowaCzesc() As Boolean
        If Typ <> TypSzkicuObszaru.Wielobok Then Return False
        If AktywnePunkty.Count < 3 Then Return False
        ZapiszMigawke()
        _czesci.Add(New CzescWielobokuSzkicu())
        _indeksCzesci = _czesci.Count - 1
        _indeksOtworu = -1
        _zakonczony = False
        Return True
    End Function

    ''' <summary>Dodaje otwór (wykluczenie) w aktywnej części wieloboku (etap 2E.3).</summary>
    Public Function RozpocznijNowyOtwor() As Boolean
        If Typ <> TypSzkicuObszaru.Wielobok Then Return False
        Dim cz = _czesci(_indeksCzesci)
        If cz.Zewnetrzny.Count < 3 OrElse AktywnePunkty.Count < 3 Then Return False
        ZapiszMigawke()
        cz.Otwory.Add(New List(Of PunktGeo)())
        _indeksOtworu = cz.Otwory.Count - 1
        _zakonczony = False
        Return True
    End Function

    ''' <summary>Przełącza aktywną część lub otwór w wieloczęściowym szkicu.</summary>
    Public Function WybierzCzesc(indeksCzesci As Integer, Optional indeksOtworu As Integer = -1) As Boolean
        If Typ <> TypSzkicuObszaru.Wielobok Then Return False
        If indeksCzesci < 0 OrElse indeksCzesci >= _czesci.Count Then Return False
        Dim cz = _czesci(indeksCzesci)
        If indeksOtworu < -1 OrElse indeksOtworu >= cz.Otwory.Count Then Return False
        ZapiszMigawke()
        _indeksCzesci = indeksCzesci
        _indeksOtworu = indeksOtworu
        _zakonczony = AktywnePunkty.Count >= 3
        Return True
    End Function

    ''' <summary>Usuwa aktywny otwór albo aktywną część wieloboku (gdy istnieje więcej niż jedna część).</summary>
    Public Function UsunAktywnyPierscien() As Boolean
        If Typ <> TypSzkicuObszaru.Wielobok Then Return False
        Dim cz = _czesci(_indeksCzesci)
        If _indeksOtworu >= 0 AndAlso _indeksOtworu < cz.Otwory.Count Then
            ZapiszMigawke()
            cz.Otwory.RemoveAt(_indeksOtworu)
            _indeksOtworu = -1
            _zakonczony = cz.Zewnetrzny.Count >= 3
            Return True
        End If
        If _czesci.Count > 1 Then
            ZapiszMigawke()
            _czesci.RemoveAt(_indeksCzesci)
            _indeksCzesci = Math.Max(0, Math.Min(_czesci.Count - 1, _indeksCzesci))
            _indeksOtworu = -1
            _zakonczony = _czesci(_indeksCzesci).Zewnetrzny.Count >= 3
            Return True
        End If
        Return False
    End Function

    Public Function Zakoncz() As Boolean
        Select Case Typ
            Case TypSzkicuObszaru.Wielobok
                If AktywnePunkty.Count < 3 Then Return False
            Case TypSzkicuObszaru.Korytarz
                If AktywnePunkty.Count < 2 Then Return False
            Case TypSzkicuObszaru.Kolo, TypSzkicuObszaru.Punkty
                If AktywnePunkty.Count < 1 Then Return False
        End Select
        If Not _zakonczony Then
            ZapiszMigawke()
            _zakonczony = True
        End If
        Return True
    End Function

    Public Function Cofnij() As Boolean
        If _historia.Count = 0 Then Return False
        Dim m = _historia.Pop()
        _czesci.Clear()
        _czesci.AddRange(m.Czesci)
        _indeksCzesci = Math.Max(0, Math.Min(_czesci.Count - 1, m.IndeksCzesci))
        Dim cz = _czesci(_indeksCzesci)
        _indeksOtworu = If(m.IndeksOtworu >= 0 AndAlso m.IndeksOtworu < cz.Otwory.Count, m.IndeksOtworu, -1)
        _zakonczony = m.Zakonczony
        _promienMetry = m.PromienMetry
        Return True
    End Function

    ''' <summary>
    ''' Zwraca posortowane indeksy boków aktywnego pierścienia (0..N-1), które przecinają się z innym nieprzyległym bokiem.
    ''' </summary>
    Public Function PrzecinajaceBoki() As IReadOnlyList(Of Integer)
        If Typ <> TypSzkicuObszaru.Wielobok Then Return New List(Of Integer)()
        Return PrzecinajaceBokiPierscienia(AktywnePunkty, _zakonczony)
    End Function

    Public Function BudujObszar() As ObszarPobierania
        If Stan <> StanSzkicuObszaru.Poprawny Then
            Throw New InvalidOperationException("Szkic obszaru nie jest poprawny lub nie został ukończony.")
        End If
        Select Case Typ
            Case TypSzkicuObszaru.Wielobok
                Dim wielokaty As New List(Of Wielokat)(_czesci.Count)
                For Each cz In _czesci
                    Dim zew = New PierscienPoligonu(cz.Zewnetrzny.Select(Function(p) ObszarPobierania.GeoDoPunktu2D(p)).ToArray())
                    Dim dziury As New List(Of PierscienPoligonu)(cz.Otwory.Count)
                    For Each otwor In cz.Otwory
                        dziury.Add(New PierscienPoligonu(otwor.Select(Function(p) ObszarPobierania.GeoDoPunktu2D(p)).ToArray()))
                    Next
                    wielokaty.Add(New Wielokat(zew, If(dziury.Count > 0, dziury, Nothing)))
                Next
                Dim zestaw = New ZestawPoligonow(wielokaty) With {.WykrytyUklad = RodzinaUkladuPoligonu.Wgs84}
                Return ObszarPobierania.ZPoligonu(zestaw, Nazwa)

            Case TypSzkicuObszaru.Korytarz
                Dim kor As New Korytarz With {
                    .Nazwa = If(String.IsNullOrWhiteSpace(Nazwa), "Rysowana trasa", Nazwa),
                    .SzerokoscMetry = _promienMetry
                }
                kor.DodajLinie(AktywnePunkty.ToList())
                Return ObszarPobierania.ZKorytarza(kor, kor.Nazwa)

            Case TypSzkicuObszaru.Kolo
                Return ObszarPobierania.ZKola(AktywnePunkty(0), _promienMetry, Nazwa)

            Case TypSzkicuObszaru.Punkty
                Return ObszarPobierania.ZPunktow(AktywnePunkty, _promienMetry, Nazwa)

            Case Else
                Throw New InvalidOperationException("Nieobsługiwany typ szkicu.")
        End Select
    End Function

    Public Shared Function ZObszaru(obszar As ObszarPobierania) As SzkicObszaru
        If obszar Is Nothing OrElse Not obszar.Poprawny Then Return Nothing
        Select Case obszar.Rodzaj
            Case RodzajObszaruPobierania.Poligon
                If obszar.Poligon Is Nothing OrElse obszar.Poligon.Wielokaty.Count = 0 Then Return Nothing
                Dim szkic As New SzkicObszaru(TypSzkicuObszaru.Wielobok) With {.Nazwa = obszar.Nazwa}
                szkic._czesci.Clear()
                Dim rodzina = obszar.Poligon.WykrytyUklad
                For Each wlk In obszar.Poligon.Wielokaty
                    Dim cz As New CzescWielobokuSzkicu()
                    DodajPierscienDoListy(wlk.ObrysZewnetrzny.Wierzcholki, rodzina, cz.Zewnetrzny)
                    If wlk.Dziury IsNot Nothing Then
                        For Each d In wlk.Dziury
                            Dim otwor As New List(Of PunktGeo)()
                            DodajPierscienDoListy(d.Wierzcholki, rodzina, otwor)
                            If otwor.Count >= 3 Then cz.Otwory.Add(otwor)
                        Next
                    End If
                    If cz.Zewnetrzny.Count >= 3 Then szkic._czesci.Add(cz)
                Next
                If szkic._czesci.Count = 0 Then Return Nothing
                szkic._indeksCzesci = 0
                szkic._indeksOtworu = -1
                szkic._zakonczony = szkic._czesci(0).Zewnetrzny.Count >= 3
                Return szkic

            Case RodzajObszaruPobierania.Korytarz
                If obszar.Korytarz Is Nothing OrElse obszar.Korytarz.Linie.Count <> 1 Then Return Nothing
                Dim szkic As New SzkicObszaru(TypSzkicuObszaru.Korytarz, obszar.Korytarz.SzerokoscMetry) With {.Nazwa = obszar.Nazwa}
                szkic.AktywnePunkty.AddRange(obszar.Korytarz.Linie(0))
                szkic._zakonczony = szkic.AktywnePunkty.Count >= 2
                Return szkic

            Case RodzajObszaruPobierania.Kolo
                If Not obszar.SrodekKola.HasValue Then Return Nothing
                Dim szkic As New SzkicObszaru(TypSzkicuObszaru.Kolo, obszar.PromienMetry) With {.Nazwa = obszar.Nazwa}
                szkic.AktywnePunkty.Add(obszar.SrodekKola.Value)
                szkic._zakonczony = True
                Return szkic

            Case RodzajObszaruPobierania.Punkty
                If obszar.PunktyWgs84 Is Nothing OrElse obszar.PunktyWgs84.Count = 0 Then Return Nothing
                Dim szkic As New SzkicObszaru(TypSzkicuObszaru.Punkty, obszar.PromienMetry) With {.Nazwa = obszar.Nazwa}
                szkic.AktywnePunkty.AddRange(obszar.PunktyWgs84)
                szkic._zakonczony = True
                Return szkic

            Case Else
                Return Nothing
        End Select
    End Function

    Private Shared Sub DodajPierscienDoListy(wierzcholki As Punkt2D(), rodzina As RodzinaUkladuPoligonu, cel As List(Of PunktGeo))
        Dim limit = wierzcholki.Length
        If limit > 1 AndAlso
           Math.Abs(wierzcholki(0).Wschod - wierzcholki(limit - 1).Wschod) < 0.000000001 AndAlso
           Math.Abs(wierzcholki(0).Polnoc - wierzcholki(limit - 1).Polnoc) < 0.000000001 Then
            limit -= 1
        End If
        For i = 0 To limit - 1
            cel.Add(ObszarPobierania.PoligonDoWgs84(rodzina, wierzcholki(i)))
        Next
    End Sub

    Private Sub ZapiszMigawke()
        _historia.Push(New MigawkaSzkicu(_czesci, _indeksCzesci, _indeksOtworu, _zakonczony, _promienMetry))
    End Sub

    Private Shared Function PrzecinajaceBokiPierscienia(punkty As IReadOnlyList(Of PunktGeo), zakonczony As Boolean) As IReadOnlyList(Of Integer)
        Dim wynik As New SortedSet(Of Integer)()
        If punkty.Count < 4 Then Return wynik.ToList()
        Dim n = punkty.Count
        Dim liczbaBokow = If(zakonczony, n, n - 1)
        For i = 0 To liczbaBokow - 1
            Dim a1 = punkty(i)
            Dim a2 = punkty((i + 1) Mod n)
            For j = i + 2 To liczbaBokow - 1
                If zakonczony AndAlso i = 0 AndAlso j = liczbaBokow - 1 Then Continue For
                Dim b1 = punkty(j)
                Dim b2 = punkty((j + 1) Mod n)
                If CzyOdcinkiPrzecinaja(a1, a2, b1, b2) Then
                    wynik.Add(i)
                    wynik.Add(j)
                End If
            Next
        Next
        Return wynik.ToList()
    End Function

    Private Shared Function CzyOtworPoprawnyWewnatrz(zewnetrzny As IReadOnlyList(Of PunktGeo), otwor As IReadOnlyList(Of PunktGeo)) As Boolean
        If CzyPierscieniePrzecinajaSie(zewnetrzny, otwor) Then Return False
        For Each p In otwor
            If Not PunktWewnatrzPierscienia(p, zewnetrzny) Then Return False
        Next
        Return True
    End Function

    Private Shared Function CzyPierscieniePrzecinajaSie(a As IReadOnlyList(Of PunktGeo), b As IReadOnlyList(Of PunktGeo)) As Boolean
        For i = 0 To a.Count - 1
            Dim a1 = a(i)
            Dim a2 = a((i + 1) Mod a.Count)
            For j = 0 To b.Count - 1
                Dim b1 = b(j)
                Dim b2 = b((j + 1) Mod b.Count)
                If CzyOdcinkiPrzecinaja(a1, a2, b1, b2) Then Return True
            Next
        Next
        Return False
    End Function

    Private Shared Function PunktWewnatrzPierscienia(p As PunktGeo, pierscien As IReadOnlyList(Of PunktGeo)) As Boolean
        Dim wewnatrz = False
        Dim j = pierscien.Count - 1
        For i = 0 To pierscien.Count - 1
            Dim pi = pierscien(i)
            Dim pj = pierscien(j)
            If ((pi.Szerokosc > p.Szerokosc) <> (pj.Szerokosc > p.Szerokosc)) AndAlso
               (p.Dlugosc < (pj.Dlugosc - pi.Dlugosc) * (p.Szerokosc - pi.Szerokosc) / (pj.Szerokosc - pi.Szerokosc) + pi.Dlugosc) Then
                wewnatrz = Not wewnatrz
            End If
            j = i
        Next
        Return wewnatrz
    End Function

    Private Shared Function CzyOdcinkiPrzecinaja(a1 As PunktGeo, a2 As PunktGeo, b1 As PunktGeo, b2 As PunktGeo) As Boolean
        Dim d1 = IloczynWektorowy(b1, b2, a1)
        Dim d2 = IloczynWektorowy(b1, b2, a2)
        Dim d3 = IloczynWektorowy(a1, a2, b1)
        Dim d4 = IloczynWektorowy(a1, a2, b2)

        If ((d1 > 0 AndAlso d2 < 0) OrElse (d1 < 0 AndAlso d2 > 0)) AndAlso
           ((d3 > 0 AndAlso d4 < 0) OrElse (d3 < 0 AndAlso d4 > 0)) Then
            Return True
        End If
        Const eps As Double = 0.000000000001
        If Math.Abs(d1) <= eps AndAlso NaOdcinku(b1, b2, a1) Then Return True
        If Math.Abs(d2) <= eps AndAlso NaOdcinku(b1, b2, a2) Then Return True
        If Math.Abs(d3) <= eps AndAlso NaOdcinku(a1, a2, b1) Then Return True
        If Math.Abs(d4) <= eps AndAlso NaOdcinku(a1, a2, b2) Then Return True
        Return False
    End Function

    Private Shared Function IloczynWektorowy(p As PunktGeo, q As PunktGeo, r As PunktGeo) As Double
        Return (q.Dlugosc - p.Dlugosc) * (r.Szerokosc - p.Szerokosc) - (q.Szerokosc - p.Szerokosc) * (r.Dlugosc - p.Dlugosc)
    End Function

    Private Shared Function CzyZdegenerowanyPierscien(punkty As IReadOnlyList(Of PunktGeo)) As Boolean
        Dim n = punkty.Count
        If n < 3 Then Return True
        Const eps As Double = 0.0000000001
        Dim x0 = punkty(0).Dlugosc
        Dim y0 = punkty(0).Szerokosc
        Dim podwojnePole As Double = 0
        For i = 0 To n - 1
            Dim a = punkty(i)
            Dim b = punkty((i + 1) Mod n)
            If Math.Abs(a.Szerokosc - b.Szerokosc) <= eps AndAlso Math.Abs(a.Dlugosc - b.Dlugosc) <= eps Then
                Return True
            End If
            podwojnePole += ((a.Dlugosc - x0) * (b.Szerokosc - y0)) - ((b.Dlugosc - x0) * (a.Szerokosc - y0))
        Next
        Return Math.Abs(podwojnePole) <= 1.0E-12
    End Function

    Private Shared Function NaOdcinku(p As PunktGeo, q As PunktGeo, r As PunktGeo) As Boolean
        Return r.Dlugosc >= Math.Min(p.Dlugosc, q.Dlugosc) - 0.0000000001 AndAlso
               r.Dlugosc <= Math.Max(p.Dlugosc, q.Dlugosc) + 0.0000000001 AndAlso
               r.Szerokosc >= Math.Min(p.Szerokosc, q.Szerokosc) - 0.0000000001 AndAlso
               r.Szerokosc <= Math.Max(p.Szerokosc, q.Szerokosc) + 0.0000000001
    End Function

End Class

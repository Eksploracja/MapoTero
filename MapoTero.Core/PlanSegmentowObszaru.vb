Option Strict On
Option Explicit On
Option Infer On

Imports System.Globalization
Imports System.Security.Cryptography
Imports System.Text

''' <summary>Współrzędne i indeksy pojedynczego segmentu w siatce (wiersze i kolumny od 1).</summary>
Public Structure PozycjaSegmentu
    Public ReadOnly Wiersz As Integer
    Public ReadOnly Kolumna As Integer
    Public ReadOnly NumerKolejny As Integer
    Public ReadOnly IndeksZero As Integer

    Public Sub New(wiersz As Integer, kolumna As Integer, numerKolejny As Integer)
        Me.Wiersz = wiersz
        Me.Kolumna = kolumna
        Me.NumerKolejny = numerKolejny
        Me.IndeksZero = numerKolejny - 1
    End Sub
End Structure

''' <summary>
''' Wspólny plan segmentów dla konkretnego obszaru, siatki, układu współrzędnych i opcjonalnego stopnia skali.
''' Zapewnia identyczny zbiór numerów segmentów dla podglądu, licznika, pobierania, wznowienia i eksportu,
''' a dla obszarów nieprostokątnych omija iterację po pustej przestrzeni między odległymi częściami.
''' </summary>
Public NotInheritable Class PlanSegmentowObszaru

    Public Const WersjaRegulWyboru As Integer = 1

    Public ReadOnly Property Obszar As ObszarPobierania
    Public ReadOnly Property Siatka As Siatka
    Public ReadOnly Property Uklad As UkladWspolrzednych
    Public ReadOnly Property PoziomSkali As Integer?
    Public ReadOnly Property LiczbaWszystkichSegmentow As Long
    Public ReadOnly Property LiczbaWybranychSegmentow As Long
    Public ReadOnly Property IdentyfikatorPlanu As String

    Private ReadOnly _poligonWUkladzie As ZestawPoligonow
    Private ReadOnly _wybraneIndeksyPosortowane As Integer()
    Private ReadOnly _wybraneIndeksyZbior As HashSet(Of Integer)

    Private Sub New(obszar As ObszarPobierania,
                    siatka As Siatka,
                    uklad As UkladWspolrzednych,
                    poziomSkali As Integer?,
                    poligonWUkladzie As ZestawPoligonow,
                    wybraneIndeksyPosortowane As Integer(),
                    wybraneIndeksyZbior As HashSet(Of Integer),
                    liczbaWybranych As Long)
        Me.Obszar = obszar
        Me.Siatka = siatka
        Me.Uklad = uklad
        Me.PoziomSkali = poziomSkali
        Me.LiczbaWszystkichSegmentow = siatka.LiczbaSegmentow
        Me.LiczbaWybranychSegmentow = liczbaWybranych
        _poligonWUkladzie = poligonWUkladzie
        _wybraneIndeksyPosortowane = wybraneIndeksyPosortowane
        _wybraneIndeksyZbior = wybraneIndeksyZbior
        Me.IdentyfikatorPlanu = ObliczIdentyfikatorPlanu()
    End Sub

    ''' <summary>Buduje plan segmentów dla zadanego obszaru, siatki i układu.</summary>
    Public Shared Function Utworz(obszar As ObszarPobierania,
                                  siatka As Siatka,
                                  uklad As UkladWspolrzednych,
                                  Optional poziomSkali As Integer? = Nothing) As PlanSegmentowObszaru
        If obszar Is Nothing Then Throw New ArgumentNullException(NameOf(obszar))
        If siatka Is Nothing Then Throw New ArgumentNullException(NameOf(siatka))
        If uklad Is Nothing Then Throw New ArgumentNullException(NameOf(uklad))

        If Not siatka.Poprawna OrElse Not obszar.Poprawny Then
            Return New PlanSegmentowObszaru(obszar, siatka, uklad, poziomSkali, Nothing, Array.Empty(Of Integer)(), New HashSet(Of Integer)(), 0)
        End If

        Select Case obszar.Rodzaj
            Case RodzajObszaruPobierania.Prostokat
                ' Dla prostokąta nie alokujemy tablicy ani zbioru indeksów – cała siatka jest wybrana.
                Return New PlanSegmentowObszaru(obszar, siatka, uklad, poziomSkali, Nothing, Nothing, Nothing, siatka.LiczbaSegmentow)
        End Select

        ' Dla obszarów nieprostokątnych numerujemy segmenty jako Integer — zbyt duża siatka dałaby OverflowException.
        If siatka.ZbytDuza Then
            Return New PlanSegmentowObszaru(obszar, siatka, uklad, poziomSkali, Nothing, Array.Empty(Of Integer)(), New HashSet(Of Integer)(), 0)
        End If

        Select Case obszar.Rodzaj

            Case RodzajObszaruPobierania.Poligon
                Dim rodzina = obszar.Poligon.WykrytyUklad
                Dim wUkladzie = obszar.Poligon.PrzeliczWspolrzedne(
                    Function(p)
                        Dim geo = ObszarPobierania.PoligonDoWgs84(rodzina, p)
                        Dim xy = uklad.ZWgs84(geo)
                        Return ObszarPobierania.XyDoPunktu2D(xy)
                    End Function)
                Dim zbior As New HashSet(Of Integer)()
                For Each wlk In wUkladzie.Wielokaty
                    Dim aabb = wlk.ObrysZewnetrzny.Aabb
                    Dim kOd As Integer = Math.Max(1, IndeksKolumny(siatka, aabb.MinWschod) - 1)
                    Dim kDo As Integer = Math.Min(siatka.LiczbaKolumn, IndeksKolumny(siatka, aabb.MaxWschod) + 1)
                    Dim wOd As Integer = Math.Max(1, IndeksWiersza(siatka, aabb.MaxPolnoc) - 1)
                    Dim wDo As Integer = Math.Min(siatka.LiczbaWierszy, IndeksWiersza(siatka, aabb.MinPolnoc) + 1)
                    For w As Integer = wOd To wDo
                        For k As Integer = kOd To kDo
                            Dim s = siatka.Segment(w, k)
                            If wUkladzie.CzySegmentPrzecina(New ZakresAABB(s.YLewy, s.XDol, s.YPrawy, s.XGora)) Then
                                zbior.Add(siatka.NumerKolejny(w, k) - 1)
                            End If
                        Next
                    Next
                Next
                Dim posortowane = zbior.ToArray()
                Array.Sort(posortowane)
                Return New PlanSegmentowObszaru(obszar, siatka, uklad, poziomSkali, wUkladzie, posortowane, zbior, posortowane.Length)

            Case RodzajObszaruPobierania.Korytarz
                Dim zbior = obszar.Korytarz.Segmenty(siatka, uklad)
                Dim posortowane = zbior.ToArray()
                Array.Sort(posortowane)
                Return New PlanSegmentowObszaru(obszar, siatka, uklad, poziomSkali, Nothing, posortowane, zbior, posortowane.Length)

            Case RodzajObszaruPobierania.Kolo, RodzajObszaruPobierania.Punkty
                Dim punkty As IReadOnlyList(Of PunktGeo) = If(obszar.Rodzaj = RodzajObszaruPobierania.Kolo AndAlso obszar.SrodekKola.HasValue,
                                                              New PunktGeo() {obszar.SrodekKola.Value},
                                                              obszar.PunktyWgs84)
                Dim zbior As New HashSet(Of Integer)()
                For Each pkt In punkty
                    Dim aabb = ObszarPobierania.ObwiedniaPojedynczegoBufora(pkt, obszar.PromienMetry, uklad)
                    Dim kOd As Integer = Math.Max(1, IndeksKolumny(siatka, aabb.YLewy) - 1)
                    Dim kDo As Integer = Math.Min(siatka.LiczbaKolumn, IndeksKolumny(siatka, aabb.YPrawy) + 1)
                    Dim wOd As Integer = Math.Max(1, IndeksWiersza(siatka, aabb.XGora) - 1)
                    Dim wDo As Integer = Math.Min(siatka.LiczbaWierszy, IndeksWiersza(siatka, aabb.XDol) + 1)
                    For w As Integer = wOd To wDo
                        For k As Integer = kOd To kDo
                            Dim s = siatka.Segment(w, k)
                            If ObszarPobierania.CzySegmentPrzecinaBufor(s, pkt, obszar.PromienMetry, uklad) Then
                                zbior.Add(siatka.NumerKolejny(w, k) - 1)
                            End If
                        Next
                    Next
                Next
                Dim posortowane = zbior.ToArray()
                Array.Sort(posortowane)
                Return New PlanSegmentowObszaru(obszar, siatka, uklad, poziomSkali, Nothing, posortowane, zbior, posortowane.Length)

            Case Else
                Return New PlanSegmentowObszaru(obszar, siatka, uklad, poziomSkali, Nothing, Array.Empty(Of Integer)(), New HashSet(Of Integer)(), 0)
        End Select
    End Function

    Public ReadOnly Property CzyPusty As Boolean
        Get
            Return LiczbaWybranychSegmentow <= 0
        End Get
    End Property

    Public ReadOnly Property LiczbaPominietychSegmentow As Long
        Get
            Return Math.Max(0L, LiczbaWszystkichSegmentow - LiczbaWybranychSegmentow)
        End Get
    End Property

    Public ReadOnly Property OszczednoscProcent As Double
        Get
            If LiczbaWszystkichSegmentow <= 0 Then Return 0.0
            Return Math.Max(0.0, (LiczbaWszystkichSegmentow - LiczbaWybranychSegmentow) * 100.0 / LiczbaWszystkichSegmentow)
        End Get
    End Property

    ''' <summary>Sprawdza, czy segment o podanym wierszu i kolumnie (od 1) należy do planu obszaru.</summary>
    Public Function CzyNalezyDoObszaru(wiersz As Integer, kolumna As Integer) As Boolean
        If Not Siatka.Poprawna OrElse Not Obszar.Poprawny Then Return False
        If wiersz < 1 OrElse wiersz > Siatka.LiczbaWierszy OrElse kolumna < 1 OrElse kolumna > Siatka.LiczbaKolumn Then Return False
        If Obszar.Rodzaj = RodzajObszaruPobierania.Prostokat Then Return True
        If _wybraneIndeksyZbior Is Nothing Then Return False
        Return _wybraneIndeksyZbior.Contains(Siatka.NumerKolejny(wiersz, kolumna) - 1)
    End Function

    ''' <summary>
    ''' Zwraca filtr pominięcia zgodny z ZadaniePobierania.PominSegment (True = pomiń segment).
    ''' Dla prostokąta zwraca Nothing.
    ''' </summary>
    Public Function FiltrPominieciaSegmentow() As Func(Of Integer, Integer, Boolean)
        If Obszar.Rodzaj = RodzajObszaruPobierania.Prostokat Then Return Nothing
        Return Function(w, k) Not CzyNalezyDoObszaru(w, k)
    End Function

    ''' <summary>
    ''' Łączy filtr planu obszaru z dodatkowym filtrem (np. arkuszy Atlasu PDF lub ponawiania błędów)
    ''' jako część wspólną obszarów do pobrania.
    ''' </summary>
    Public Function PolaczFiltry(dodatkowyFiltrPominiecia As Func(Of Integer, Integer, Boolean)) As Func(Of Integer, Integer, Boolean)
        Dim filtrPlanu = FiltrPominieciaSegmentow()
        If filtrPlanu Is Nothing Then Return dodatkowyFiltrPominiecia
        If dodatkowyFiltrPominiecia Is Nothing Then Return filtrPlanu
        Return Function(w, k) filtrPlanu(w, k) OrElse dodatkowyFiltrPominiecia(w, k)
    End Function

    ''' <summary>
    ''' Zwraca wyłącznie segmenty należące do obszaru w kolejności wierszy (od góry) i kolumn (od lewej).
    ''' Omija iterację po pustych polach dla obszarów nieprostokątnych.
    ''' </summary>
    Public Iterator Function WymienSegmentyDoPobrania() As IEnumerable(Of PozycjaSegmentu)
        If Not Siatka.Poprawna OrElse Not Obszar.Poprawny OrElse LiczbaWybranychSegmentow <= 0 Then Return

        If Obszar.Rodzaj = RodzajObszaruPobierania.Prostokat Then
            For w As Integer = 1 To Siatka.LiczbaWierszy
                For k As Integer = 1 To Siatka.LiczbaKolumn
                    Yield New PozycjaSegmentu(w, k, Siatka.NumerKolejny(w, k))
                Next
            Next
            Return
        End If

        If _wybraneIndeksyPosortowane Is Nothing Then Return
        Dim kolumny = Siatka.LiczbaKolumn
        For Each indeksZero In _wybraneIndeksyPosortowane
            Dim w = indeksZero \ kolumny + 1
            Dim k = indeksZero Mod kolumny + 1
            Yield New PozycjaSegmentu(w, k, indeksZero + 1)
        Next
    End Function

    Private Shared Function IndeksKolumny(siatka As Siatka, y As Double) As Integer
        Dim d = Math.Floor((y - siatka.Obszar.YLewy) / siatka.BokSegmentu) + 1.0
        If Not Double.IsFinite(d) OrElse d <= 1.0 Then Return 1
        If d >= siatka.LiczbaKolumn Then Return siatka.LiczbaKolumn
        Return CInt(d)
    End Function

    Private Shared Function IndeksWiersza(siatka As Siatka, x As Double) As Integer
        ' Wiersz 1 jest najbardziej na północ (góra siatki).
        Dim odDolu = Math.Floor((x - siatka.Obszar.XDol) / siatka.BokSegmentu)
        Dim d = siatka.LiczbaWierszy - odDolu
        If Not Double.IsFinite(d) OrElse d <= 1.0 Then Return 1
        If d >= siatka.LiczbaWierszy Then Return siatka.LiczbaWierszy
        Return CInt(d)
    End Function

    Private Function ObliczIdentyfikatorPlanu() As String
        Dim ci = CultureInfo.InvariantCulture
        Using sha = SHA256.Create()
            Using ms As New IO.MemoryStream()
                Using bw As New IO.BinaryWriter(ms, Encoding.UTF8, leaveOpen:=True)
                    bw.Write(WersjaRegulWyboru)
                    bw.Write(Uklad.Epsg)
                    bw.Write(If(PoziomSkali.HasValue, PoziomSkali.Value, -1))
                    bw.Write(Siatka.Obszar.XDol.ToString("R", ci))
                    bw.Write(Siatka.Obszar.YLewy.ToString("R", ci))
                    bw.Write(Siatka.BokSegmentu.ToString("R", ci))
                    bw.Write(Siatka.LiczbaWierszy)
                    bw.Write(Siatka.LiczbaKolumn)
                    bw.Write(LiczbaWybranychSegmentow)
                    Dim czyPelna = (LiczbaWybranychSegmentow > 0 AndAlso LiczbaWybranychSegmentow = LiczbaWszystkichSegmentow)
                    bw.Write(czyPelna)
                    If Not czyPelna AndAlso _wybraneIndeksyPosortowane IsNot Nothing Then
                        For Each idx In _wybraneIndeksyPosortowane
                            bw.Write(idx)
                        Next
                    End If
                End Using
                ms.Position = 0
                Dim hash = sha.ComputeHash(ms)
                Dim sb As New StringBuilder(hash.Length * 2)
                For Each b In hash
                    sb.Append(b.ToString("x2", ci))
                Next
                Return sb.ToString()
            End Using
        End Using
    End Function

End Class

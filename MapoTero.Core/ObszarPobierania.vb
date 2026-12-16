Option Strict On
Option Explicit On
Option Infer On

''' <summary>Rodzaj aktywnego obszaru pobierania.</summary>
Public Enum RodzajObszaruPobierania
    Prostokat = 0
    Poligon = 1
    Korytarz = 2
    Kolo = 3
    Punkty = 4
End Enum

''' <summary>
''' Wspólny model obszaru pobierania w Core: przechowuje geometrię źródłową oraz ujednolica
''' konwersję współrzędnych między układem geograficznym (szerokość/długość), kartezjańskim
''' (wschód/północ) i geodezyjnym (X północny, Y wschodni).
''' </summary>
Public NotInheritable Class ObszarPobierania

    Public ReadOnly Property Rodzaj As RodzajObszaruPobierania
    Public ReadOnly Property Nazwa As String
    Public ReadOnly Property ZasiegZrodlowy As Zasieg?
    Public ReadOnly Property UkladZrodlowy As UkladWspolrzednych
    Public ReadOnly Property Poligon As ZestawPoligonow
    Public ReadOnly Property Korytarz As Korytarz
    Public ReadOnly Property SrodekKola As PunktGeo?
    Public ReadOnly Property PromienMetry As Double
    Public ReadOnly Property PunktyWgs84 As IReadOnlyList(Of PunktGeo)

    Private Sub New(rodzaj As RodzajObszaruPobierania,
                    nazwa As String,
                    zasiegZrodlowy As Zasieg?,
                    ukladZrodlowy As UkladWspolrzednych,
                    poligon As ZestawPoligonow,
                    korytarz As Korytarz,
                    Optional srodekKola As PunktGeo? = Nothing,
                    Optional promienMetry As Double = 0.0,
                    Optional punktyWgs84 As IReadOnlyList(Of PunktGeo) = Nothing)
        Me.Rodzaj = rodzaj
        Me.Nazwa = If(nazwa, "")
        Me.ZasiegZrodlowy = zasiegZrodlowy
        Me.UkladZrodlowy = ukladZrodlowy
        Me.Poligon = poligon
        Me.Korytarz = korytarz
        Me.SrodekKola = srodekKola
        Me.PromienMetry = promienMetry
        Me.PunktyWgs84 = If(punktyWgs84, Array.Empty(Of PunktGeo)())
    End Sub

    Public ReadOnly Property Poprawny As Boolean
        Get
            Select Case Rodzaj
                Case RodzajObszaruPobierania.Prostokat
                    Return ZasiegZrodlowy.HasValue AndAlso ZasiegZrodlowy.Value.Poprawny
                Case RodzajObszaruPobierania.Poligon
                    Return Poligon IsNot Nothing AndAlso Poligon.Wielokaty.Count > 0
                Case RodzajObszaruPobierania.Korytarz
                    Return Korytarz IsNot Nothing AndAlso Korytarz.Poprawny
                Case RodzajObszaruPobierania.Kolo
                    Return SrodekKola.HasValue AndAlso Double.IsFinite(PromienMetry) AndAlso PromienMetry > 0
                Case RodzajObszaruPobierania.Punkty
                    Return PunktyWgs84 IsNot Nothing AndAlso PunktyWgs84.Count > 0 AndAlso Double.IsFinite(PromienMetry) AndAlso PromienMetry > 0
                Case Else
                    Return False
            End Select
        End Get
    End Property

    ''' <summary>Tworzy prostokątny obszar pobierania.</summary>
    Public Shared Function ZProstokata(zasieg As Zasieg,
                                       Optional uklad As UkladWspolrzednych = Nothing,
                                       Optional nazwa As String = "") As ObszarPobierania
        Return New ObszarPobierania(RodzajObszaruPobierania.Prostokat, nazwa, zasieg, uklad, Nothing, Nothing)
    End Function

    ''' <summary>Tworzy obszar z zestawu poligonów (obsługa wielu części i otworów).</summary>
    Public Shared Function ZPoligonu(poligon As ZestawPoligonow, Optional nazwa As String = "") As ObszarPobierania
        If poligon Is Nothing Then Throw New ArgumentNullException(NameOf(poligon))
        Return New ObszarPobierania(RodzajObszaruPobierania.Poligon, nazwa, Nothing, Nothing, poligon, Nothing)
    End Function

    ''' <summary>Tworzy obszar wzdłuż trasy (korytarz).</summary>
    Public Shared Function ZKorytarza(korytarz As Korytarz, Optional nazwa As String = "") As ObszarPobierania
        If korytarz Is Nothing Then Throw New ArgumentNullException(NameOf(korytarz))
        Dim nazwaObszaru = If(String.IsNullOrEmpty(nazwa), korytarz.Nazwa, nazwa)
        Return New ObszarPobierania(RodzajObszaruPobierania.Korytarz, nazwaObszaru, Nothing, Nothing, Nothing, korytarz)
    End Function

    ''' <summary>Tworzy kołowy obszar pobierania o środku w WGS84 i promieniu w metrach.</summary>
    Public Shared Function ZKola(srodekWgs84 As PunktGeo, promienMetry As Double, Optional nazwa As String = "") As ObszarPobierania
        Return New ObszarPobierania(RodzajObszaruPobierania.Kolo, nazwa, Nothing, Nothing, Nothing, Nothing, srodekWgs84, promienMetry)
    End Function

    ''' <summary>Tworzy obszar niezależnych buforów wokół punktów (np. waypointów GPX).</summary>
    Public Shared Function ZPunktow(punktyWgs84 As IEnumerable(Of PunktGeo), promienMetry As Double, Optional nazwa As String = "") As ObszarPobierania
        If punktyWgs84 Is Nothing Then Throw New ArgumentNullException(NameOf(punktyWgs84))
        Return New ObszarPobierania(RodzajObszaruPobierania.Punkty, nazwa, Nothing, Nothing, Nothing, Nothing, Nothing, promienMetry, punktyWgs84.ToList())
    End Function

    ''' <summary>Wyznacza prostokątną obwiednię obszaru w zadanym układzie współrzędnych.</summary>
    Public Function ZasiegWUkladzie(uklad As UkladWspolrzednych) As Zasieg
        If uklad Is Nothing Then Throw New ArgumentNullException(NameOf(uklad))
        Select Case Rodzaj
            Case RodzajObszaruPobierania.Prostokat
                If Not ZasiegZrodlowy.HasValue Then Return New Zasieg()
                Dim z = ZasiegZrodlowy.Value
                If UkladZrodlowy Is Nothing OrElse UkladZrodlowy.Epsg = uklad.Epsg Then Return z
                Return PrzeliczZasieg(z, UkladZrodlowy, uklad)

            Case RodzajObszaruPobierania.Poligon
                If Poligon Is Nothing OrElse Poligon.Wielokaty.Count = 0 Then Return New Zasieg()
                Return Poligon.ZasiegWUkladzie(uklad)

            Case RodzajObszaruPobierania.Korytarz
                If Korytarz Is Nothing OrElse Not Korytarz.Poprawny Then Return New Zasieg()
                Return Korytarz.Zasieg(uklad)

            Case RodzajObszaruPobierania.Kolo
                If Not SrodekKola.HasValue OrElse PromienMetry <= 0 Then Return New Zasieg()
                Return ObwiedniaBuforowWgs84({SrodekKola.Value}, PromienMetry, uklad)

            Case RodzajObszaruPobierania.Punkty
                If PunktyWgs84 Is Nothing OrElse PunktyWgs84.Count = 0 OrElse PromienMetry <= 0 Then Return New Zasieg()
                Return ObwiedniaBuforowWgs84(PunktyWgs84, PromienMetry, uklad)

            Case Else
                Return New Zasieg()
        End Select
    End Function

    ''' <summary>Jeden adapter współrzędnych: PunktGeo (szerokość, długość) → Punkt2D (wschód, północ).</summary>
    Public Shared Function GeoDoPunktu2D(g As PunktGeo) As Punkt2D
        Return New Punkt2D(g.Dlugosc, g.Szerokosc)
    End Function

    ''' <summary>Jeden adapter współrzędnych: Punkt2D (wschód, północ) → PunktGeo (szerokość, długość).</summary>
    Public Shared Function Punkt2DDoGeo(p As Punkt2D) As PunktGeo
        Return New PunktGeo(p.Polnoc, p.Wschod)
    End Function

    ''' <summary>Jeden adapter współrzędnych: geodezyjne PunktXY (X północ, Y wschód) → Punkt2D (wschód, północ).</summary>
    Public Shared Function XyDoPunktu2D(xy As PunktXY) As Punkt2D
        Return New Punkt2D(xy.Y, xy.X)
    End Function

    ''' <summary>Jeden adapter współrzędnych: Punkt2D (wschód, północ) → geodezyjne PunktXY (X północ, Y wschód).</summary>
    Public Shared Function Punkt2DDoXy(p As Punkt2D) As PunktXY
        Return New PunktXY(p.Polnoc, p.Wschod)
    End Function

    ''' <summary>Przelicza punkt z układu źródłowego poligonu do WGS84.</summary>
    Public Shared Function PoligonDoWgs84(rodzina As RodzinaUkladuPoligonu, p As Punkt2D) As PunktGeo
        Dim wgs = ZestawPoligonow.PunktDoWgs84(rodzina, p)
        Return Punkt2DDoGeo(wgs)
    End Function

    Private Shared Function PrzeliczZasieg(z As Zasieg, zrodlo As UkladWspolrzednych, cel As UkladWspolrzednych) As Zasieg
        Dim narozniki = {
            z.LewyDolny,
            z.PrawyDolny,
            z.PrawyGorny,
            z.LewyGorny
        }
        Dim xMin = Double.PositiveInfinity
        Dim xMax = Double.NegativeInfinity
        Dim yMin = Double.PositiveInfinity
        Dim yMax = Double.NegativeInfinity
        For Each n In narozniki
            Dim geo = zrodlo.DoWgs84(n)
            Dim p = cel.ZWgs84(geo)
            If p.X < xMin Then xMin = p.X
            If p.X > xMax Then xMax = p.X
            If p.Y < yMin Then yMin = p.Y
            If p.Y > yMax Then yMax = p.Y
        Next
        Return New Zasieg(xMin, yMin, xMax, yMax)
    End Function

    Friend Shared Function ObwiedniaPojedynczegoBufora(srodek As PunktGeo, promienMetry As Double, uklad As UkladWspolrzednych) As Zasieg
        Dim xy = uklad.ZWgs84(srodek)
        If Not uklad.Geograficzny Then
            Return New Zasieg(xy.X - promienMetry, xy.Y - promienMetry, xy.X + promienMetry, xy.Y + promienMetry)
        End If
        Dim dLat = (promienMetry / 6371000.0) * (180.0 / Math.PI)
        Dim cosLat = Math.Max(0.05, Math.Cos(srodek.Szerokosc * Math.PI / 180.0))
        Dim dLon = dLat / cosLat
        Return New Zasieg(xy.X - dLat, xy.Y - dLon, xy.X + dLat, xy.Y + dLon)
    End Function

    Friend Shared Function ObwiedniaBuforowWgs84(punkty As IEnumerable(Of PunktGeo), promienMetry As Double, uklad As UkladWspolrzednych) As Zasieg
        Dim xMin = Double.PositiveInfinity
        Dim xMax = Double.NegativeInfinity
        Dim yMin = Double.PositiveInfinity
        Dim yMax = Double.NegativeInfinity
        Dim jest = False
        For Each p In punkty
            Dim b = ObwiedniaPojedynczegoBufora(p, promienMetry, uklad)
            If b.XDol < xMin Then xMin = b.XDol
            If b.XGora > xMax Then xMax = b.XGora
            If b.YLewy < yMin Then yMin = b.YLewy
            If b.YPrawy > yMax Then yMax = b.YPrawy
            jest = True
        Next
        If Not jest Then Return New Zasieg()
        Return New Zasieg(xMin, yMin, xMax, yMax)
    End Function

    Friend Shared Function CzySegmentPrzecinaBufor(seg As Zasieg, srodekWgs84 As PunktGeo, promienMetry As Double, uklad As UkladWspolrzednych) As Boolean
        Dim xy = uklad.ZWgs84(srodekWgs84)
        Dim najX = Math.Max(seg.XDol, Math.Min(xy.X, seg.XGora))
        Dim najY = Math.Max(seg.YLewy, Math.Min(xy.Y, seg.YPrawy))
        If Not uklad.Geograficzny Then
            Dim dx = xy.X - najX
            Dim dy = xy.Y - najY
            Return dx * dx + dy * dy <= promienMetry * promienMetry
        End If
        Dim najGeo = uklad.DoWgs84(New PunktXY(najX, najY))
        Return OdlegloscMetry(srodekWgs84, najGeo) <= promienMetry
    End Function

    Friend Shared Function OdlegloscMetry(a As PunktGeo, b As PunktGeo) As Double
        Const r As Double = 6371000.0
        Dim dLat = (b.Szerokosc - a.Szerokosc) * Math.PI / 180.0
        Dim dLon = (b.Dlugosc - a.Dlugosc) * Math.PI / 180.0
        Dim lat1 = a.Szerokosc * Math.PI / 180.0
        Dim lat2 = b.Szerokosc * Math.PI / 180.0
        Dim s1 = Math.Sin(dLat / 2.0)
        Dim s2 = Math.Sin(dLon / 2.0)
        Dim h = s1 * s1 + Math.Cos(lat1) * Math.Cos(lat2) * s2 * s2
        Return 2.0 * r * Math.Asin(Math.Min(1.0, Math.Sqrt(h)))
    End Function

End Class

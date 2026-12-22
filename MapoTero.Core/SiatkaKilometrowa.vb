Imports System.Collections.Generic
Imports System.Globalization

Public Enum StylRamkiSiatki
    CienkaLinia = 0
    NaprzemiennaZebra = 1
End Enum

''' <summary>
''' Typ układu siatki kilometrowej nanoszonej wyłącznie na scalone arkusze do druku / GeoTIFF.
''' </summary>
Public Enum UkladSiatkiWydruku
    Puwg1992 = 2180
    Pl2000Auto = SiatkaKilometrowa.KodPl2000Auto
    UtmAuto = SiatkaKilometrowa.KodUtmAuto
    Utm33N = 32633
    Utm34N = 32634
    Utm35N = 32635
    Pl2000Strefa5 = 2176
    Pl2000Strefa6 = 2177
    Pl2000Strefa7 = 2178
    Pl2000Strefa8 = 2179
    Wgs84Geograficzna = SiatkaKilometrowa.KodWgs84
End Enum

''' <summary>Krawędzie arkusza z opisami współrzędnych siatki kilometrowej.</summary>
Public Enum OpisySiatkiArkusza
    GoraILewa
    WszystkieKrawedzie
    Brak
End Enum

''' <summary>Wspólne reguły układów, kroków i formatowania dla siatek kilometrowych w Atlasie, Eksporcie i Kreatorze.</summary>
Public Module SiatkaKilometrowa
    Public Const KodPl2000Auto As Integer = 2000
    Public Const KodUtmAuto As Integer = 32600
    Public Const KodWgs84 As Integer = 4326
    Public Const MaksLiniiNaOs As Integer = 120

    Public ReadOnly KrokiMetry As IReadOnlyList(Of Integer) =
        Array.AsReadOnly({50, 100, 250, 500, 1000, 2000, 5000, 10000})

    Public ReadOnly KrokiSekundy As IReadOnlyList(Of Integer) =
        Array.AsReadOnly({15, 30, 60, 120, 300, 600, 900, 1800, 3600})

    Public Function CzyGeograficzny(kodUkladu As Integer) As Boolean
        Return kodUkladu = KodWgs84
    End Function

    Public Function OgraniczGestoscKroku(krok As Integer, rozpietoscM As Double) As Integer
        If krok <= 0 Then Return 1000
        If rozpietoscM > 0 AndAlso rozpietoscM / krok > MaksLiniiNaOs Then
            Return Math.Max(krok, CInt(Math.Ceiling(rozpietoscM / (krok * 80.0))) * krok)
        End If
        Return krok
    End Function

    Public Function DobierzKrokKatowySekundy(rozpietoscStopnie As Double) As Integer
        If rozpietoscStopnie <= 0 OrElse Not Double.IsFinite(rozpietoscStopnie) Then Return 60
        Dim docelowy = rozpietoscStopnie / 6.0
        For Each k In KrokiSekundy
            If k / 3600.0 >= docelowy Then Return k
        Next
        Return 3600
    End Function

    Public Function OgraniczGestoscKrokuKatowego(krokSekundy As Integer, rozpietoscStopnie As Double) As Integer
        If krokSekundy <= 0 Then Return 60
        If rozpietoscStopnie > 0 AndAlso (rozpietoscStopnie * 3600.0) / krokSekundy > MaksLiniiNaOs Then
            Return Math.Max(krokSekundy, CInt(Math.Ceiling((rozpietoscStopnie * 3600.0) / (krokSekundy * 80.0))) * krokSekundy)
        End If
        Return krokSekundy
    End Function

    Public Function FormatujKrokKatowy(sekundy As Integer) As String
        If sekundy <= 0 Then Return "auto"
        If sekundy < 60 Then Return String.Format(CultureInfo.InvariantCulture, "{0}″", sekundy)
        If sekundy < 3600 Then
            If sekundy Mod 60 = 0 Then Return String.Format(CultureInfo.InvariantCulture, "{0}′", sekundy \ 60)
            Return String.Format(CultureInfo.InvariantCulture, "{0}′{1:00}″", sekundy \ 60, sekundy Mod 60)
        End If
        If sekundy Mod 3600 = 0 Then Return String.Format(CultureInfo.InvariantCulture, "{0}°", sekundy \ 3600)
        ' krok 15″ x 241 = 3615″ pokazywany był jako „1°00′” (MT-BUG-005)
        If sekundy Mod 60 <> 0 Then
            Return String.Format(CultureInfo.InvariantCulture, "{0}°{1:00}′{2:00}″", sekundy \ 3600, (sekundy Mod 3600) \ 60, sekundy Mod 60)
        End If
        Return String.Format(CultureInfo.InvariantCulture, "{0}°{1:00}′", sekundy \ 3600, (sekundy Mod 3600) \ 60)
    End Function

    Public Function FormatujWspolrzednaGeo(stopnie As Double, wschod As Boolean, Optional pokazSekundy As Boolean = False) As String
        Dim kier = If(wschod, If(stopnie < 0, "W", "E"), If(stopnie < 0, "S", "N"))
        Dim sek = CLng(Math.Round(Math.Abs(stopnie) * 3600.0))
        Dim d = sek \ 3600
        Dim m = (sek Mod 3600) \ 60
        Dim s = sek Mod 60
        If s > 0 OrElse pokazSekundy Then
            Return String.Format(CultureInfo.InvariantCulture, "{0}°{1:00}′{2:00}″{3}", d, m, s, kier)
        End If
        If m > 0 Then
            Return String.Format(CultureInfo.InvariantCulture, "{0}°{1:00}′{2}", d, m, kier)
        End If
        Return String.Format(CultureInfo.InvariantCulture, "{0}°{1}", d, kier)
    End Function

    Public Function DobierzPodzialkeMetry(szerokoscMapyM As Double) As Double
        If szerokoscMapyM <= 0 OrElse Not Double.IsFinite(szerokoscMapyM) Then Return 10
        ' 1, 2, 5 m: mapy węższe niż 40 m dostawały odcinek 10 m, dłuższy niż 1/4 mapy (MT-040)
        Dim kandydaci As Double() = {1, 2, 5, 10, 20, 50, 100, 200, 250, 500, 1000, 2000, 5000, 10000, 20000, 50000, 100000}
        Dim wynik As Double = kandydaci(0)
        Dim limit = szerokoscMapyM * 0.25
        For Each k In kandydaci
            If k <= limit Then wynik = k
        Next
        Return wynik
    End Function

    Public Function RozwiazUklad(kodUkladu As Integer, ukladMapy As UkladWspolrzednych, srodekWgs84 As PunktGeo) As UkladWspolrzednych
        Select Case kodUkladu
            Case KodPl2000Auto
                Return UkladWspolrzednych.SugerujStrefaPl2000(srodekWgs84.Dlugosc)
            Case KodUtmAuto
                Return If(UkladWspolrzednych.SugerujUtm(srodekWgs84), UkladWspolrzednych.PL1992)
            Case KodWgs84
                Return UkladWspolrzednych.Wgs84
            Case 0
                Return If(ukladMapy IsNot Nothing AndAlso Not ukladMapy.Geograficzny, ukladMapy, UkladWspolrzednych.PL1992)
            Case Else
                Dim u = UkladWspolrzednych.ZKodu(kodUkladu)
                Return If(u.Geograficzny, UkladWspolrzednych.PL1992, u)
        End Select
    End Function

    Public Function FormatujKrok(metry As Integer) As String
        If metry <= 0 Then Return "auto"
        If metry >= 1000 Then Return String.Format(CultureInfo.InvariantCulture, "{0:0.##} km", metry / 1000.0)
        Return String.Format(CultureInfo.InvariantCulture, "{0} m", metry)
    End Function

    Public Function SkrotUkladu(kodUkladu As Integer, Optional rozwiazany As UkladWspolrzednych = Nothing) As String
        Select Case kodUkladu
            Case KodPl2000Auto
                If rozwiazany IsNot Nothing AndAlso rozwiazany.Epsg >= 2176 AndAlso rozwiazany.Epsg <= 2179 Then
                    Return $"PL-2000 str. {rozwiazany.Epsg - 2171}"
                End If
                Return "PL-2000 auto"
            Case KodUtmAuto
                If rozwiazany IsNot Nothing Then
                    Dim utm = rozwiazany.OznaczenieStrefyUtm()
                    If utm <> "" Then Return $"UTM {utm}"
                End If
                Return "UTM auto"
            Case KodWgs84
                Return "WGS84"
            Case 2180
                Return "PL-1992"
            Case 2176 To 2179
                Return $"PL-2000 str. {kodUkladu - 2171}"
            Case 32633 To 32635
                Return $"UTM {kodUkladu - 32600}N"
            Case Else
                Dim u = If(rozwiazany, UkladWspolrzednych.ZKodu(kodUkladu))
                If u.Epsg = 2180 Then Return "PL-1992"
                If u.Epsg >= 2176 AndAlso u.Epsg <= 2179 Then Return $"PL-2000 str. {u.Epsg - 2171}"
                Dim strefa = u.OznaczenieStrefyUtm()
                If strefa <> "" Then Return $"UTM {strefa}"
                Return u.Nazwa
        End Select
    End Function
End Module

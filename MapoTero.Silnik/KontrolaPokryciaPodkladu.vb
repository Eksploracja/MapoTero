Imports System.Collections.Concurrent
Imports MapoTero.Core

''' <summary>Sprawdza obecność podkładu w pobranych segmentach przed nałożeniem pozostałych warstw.</summary>
Public NotInheritable Class KontrolaPokryciaPodkladu

    ' Poza arkuszami Messtischblatt zdarzają się piksele o alfie 1–2. Nie stanowią widocznego podkładu.
    Private Const MinimalnaAlfaPodkladu As Integer = 16

    Private ReadOnly _warstwy As HashSet(Of (Adres As String, Nazwa As String))
    Private ReadOnly _segmenty As New ConcurrentDictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _obszar As Zasieg
    Private ReadOnly _maska As Func(Of Double, Double, Boolean)

    Public Sub New(warstwy As IEnumerable(Of WarstwaWybrana), obszar As Zasieg,
                   Optional maska As Func(Of Double, Double, Boolean) = Nothing)
        _warstwy = New HashSet(Of (String, String))(warstwy.Select(Function(w) (w.Adres, w.Nazwa)))
        _obszar = obszar
        _maska = maska
    End Sub

    ''' <summary>Czy grupa zawiera warstwę objętą kontrolą (mapę historyczną z możliwymi lukami).</summary>
    Friend Function ObejmujeGrupe(grupa As GrupaZapytania) As Boolean
        Return grupa IsNot Nothing AndAlso grupa.Warstwy.Any(Function(w) _warstwy.Contains((grupa.Adres, w)))
    End Function

    Friend Function ZawieraDane(grupa As GrupaZapytania, piksele As Integer(), segment As Zasieg, bok As Integer) As Boolean
        If piksele Is Nothing OrElse Not grupa.Warstwy.Any(Function(w) _warstwy.Contains((grupa.Adres, w))) Then Return False
        Dim krokX = segment.Wysokosc / bok
        Dim krokY = segment.Szerokosc / bok
        Dim w0 = Math.Max(0, CInt(Math.Floor((segment.XGora - _obszar.XGora) / krokX)))
        Dim w1 = Math.Min(bok, CInt(Math.Ceiling((segment.XGora - _obszar.XDol) / krokX)))
        Dim k0 = Math.Max(0, CInt(Math.Floor((_obszar.YLewy - segment.YLewy) / krokY)))
        Dim k1 = Math.Min(bok, CInt(Math.Ceiling((_obszar.YPrawy - segment.YLewy) / krokY)))
        For w = w0 To w1 - 1
            For k = k0 To k1 - 1
                If (piksele(w * bok + k) >> 24 And &HFF) < MinimalnaAlfaPodkladu Then Continue For
                If _maska Is Nothing OrElse _maska(segment.XGora - (w + 0.5) * krokX, segment.YLewy + (k + 0.5) * krokY) Then
                    Return True
                End If
            Next
        Next
        Return False
    End Function

    Friend Sub ZapiszWynik(plik As String, maDane As Boolean)
        _segmenty(plik) = maDane
    End Sub

    ''' <summary>Brak podkładu jest potwierdzony dopiero wtedy, gdy sprawdzono komplet segmentów.</summary>
    Public Function PotwierdzonoBrak(liczbaSegmentow As Integer) As Boolean
        Return liczbaSegmentow > 0 AndAlso _segmenty.Count = liczbaSegmentow AndAlso Not _segmenty.Values.Contains(True)
    End Function

End Class

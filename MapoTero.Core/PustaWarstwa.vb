Imports System.Text

''' <summary>Segment zapisany z pustą warstwą (podkładem lub cieniowaniem bez danych); wpis w <see cref="StanSegmentowSesji"/>.</summary>
Public Class PustaWarstwaSegmentu
    Public Property Wiersz As Integer
    Public Property Kolumna As Integer
    ''' <summary>Nazwa pliku segmentu.</summary>
    Public Property Nazwa As String = ""
    ''' <summary>Nazwy warstw pustej grupy, rozdzielone przecinkiem.</summary>
    Public Property Warstwa As String = ""
    ''' <summary>Ile razy segment złożono z tą warstwą pustą (także w poprzednich pobraniach sesji).</summary>
    Public Property Proby As Integer
End Class

''' <summary>
''' Wykrywanie warstwy, która wróciła z serwera pusta. Serwer TOPO_SERIA Geoportalu losowo zwraca poprawny, ale pusty
''' obraz (biały albo przezroczysty) dla obszaru, który ma dane - to samo zapytanie powtórzone później daje pełną mapę.
''' Dlatego pusty podkład lub pustą warstwę cieniowania pobieranie ponawia, zamiast przyjmować ją jako brak danych.
''' </summary>
Public NotInheritable Class PustaWarstwa
    Private Sub New()
    End Sub

    ''' <summary>Piksel o mniejszej alfie nie stanowi widocznych danych (jak w KontrolaPokryciaPodkladu).</summary>
    Public Const MinimalnaAlfa As Integer = 16
    ''' <summary>Warstwa z mniejszym udziałem pikseli z danymi jest uznawana za pustą.</summary>
    Public Const ProgUdzialuDanych As Double = 0.01
    ''' <summary>Domyślne przerwy przed kolejnymi rundami ponawiania pustych warstw [s].</summary>
    Public Shared ReadOnly DomyslnePrzerwySekundy As Integer() = {30, 120, 300}

    ''' <summary>
    ''' Udział pikseli z danymi: alfa co najmniej <see cref="MinimalnaAlfa"/> i barwa inna niż czysta biel.
    ''' Biel jest pomijana także w obrazie z przezroczystością, bo serwer potrafi zignorować TRANSPARENT=TRUE
    ''' i odesłać pusty, biały kadr.
    ''' </summary>
    Public Shared Function UdzialDanych(piksele As Integer()) As Double
        If piksele Is Nothing OrElse piksele.Length = 0 Then Return 0
        Dim dane As Integer = 0
        For Each c In piksele
            If ((c >> 24) And &HFF) >= MinimalnaAlfa AndAlso (c And &HFFFFFF) <> &HFFFFFF Then dane += 1
        Next
        Return dane / piksele.Length
    End Function

    Public Shared Function CzyPusta(piksele As Integer()) As Boolean
        Return UdzialDanych(piksele) < ProgUdzialuDanych
    End Function

    ''' <summary>
    ''' Czy sprawdzać, czy grupa <paramref name="indeks"/> nie wróciła pusta. Sprawdzane są: cieniowanie i hipsometria,
    ''' podkład na spodzie oraz podkład częściowo przezroczysty lub z innym trybem mieszania. Nakładki (szlaki, działki,
    ''' zabytki) mogą być puste, a pełny podkład nad innymi warstwami działa jak nakładka. Pomijane są też warstwy
    ''' kafelkowe (kafle są w buforze, więc ponowienie dałoby ten sam obraz) i para „Tylko w lukach” (luki są w niej celowe).
    ''' </summary>
    Public Shared Function CzySprawdzac(grupy As IList(Of GrupaZapytania), indeks As Integer) As Boolean
        If grupy Is Nothing OrElse indeks < 0 OrElse indeks >= grupy.Count Then Return False
        Dim g = grupy(indeks)
        If g.CzyKafelkowa OrElse g.Uzupelniajaca OrElse g.Nakladka OrElse g.Krycie <= 0 Then Return False
        If GrupaZapytania.CzyUzupelnienie(grupy, indeks - 1) Then Return False
        Select Case g.Rola
            Case RolaWarstwy.Cieniowanie, RolaWarstwy.Hipsometria
                Return True
            Case RolaWarstwy.Podklad
                Return indeks = 0 OrElse g.Krycie < ZestawWarstw.PelneKrycie OrElse g.TrybMieszania <> TrybMieszania.Zwykly
        End Select
        Return False
    End Function

    ''' <summary>
    ''' Przerwy rund ponawiania z tekstu ustawień, np. "30; 120; 300". Pusty tekst - bez rund. Najwyżej 10 rund
    ''' po 0–3600 s; nieczytelne części są pomijane.
    ''' </summary>
    Public Shared Function PrzerwyZTekstu(tekst As String) As Integer()
        Dim wynik As New List(Of Integer)
        For Each czesc In If(tekst, "").Split({";"c, ","c, " "c}, StringSplitOptions.RemoveEmptyEntries)
            Dim v As Integer
            If Integer.TryParse(czesc.Trim(), Globalization.NumberStyles.Integer, Globalization.CultureInfo.InvariantCulture, v) Then
                wynik.Add(Math.Clamp(v, 0, 3600))
            End If
            If wynik.Count = 10 Then Exit For
        Next
        Return wynik.ToArray()
    End Function

    ''' <summary>
    ''' Walidacja pola przerw ponawiania pustych warstw w oknie Ustawienia. Pusty tekst jest poprawny (wyłącza rundy).
    ''' Zwraca komunikat błędu albo pusty łańcuch, gdy wpis jest poprawny.
    ''' </summary>
    Public Shared Function BladTekstuPrzerw(tekst As String) As String
        If String.IsNullOrWhiteSpace(tekst) Then Return ""
        Dim czesci = tekst.Split({";"c, ","c, " "c}, StringSplitOptions.RemoveEmptyEntries)
        If czesci.Length > 10 Then
            Return "Można podać najwyżej 10 przerw ponawiania pustych warstw (np. 30; 120; 300)."
        End If
        For Each czesc In czesci
            Dim v As Integer
            If Not Integer.TryParse(czesc.Trim(), Globalization.NumberStyles.Integer, Globalization.CultureInfo.InvariantCulture, v) OrElse v < 0 OrElse v > 3600 Then
                Return $"Niepoprawna wartość „{czesc}" & ChrW(&H201D) & " w przerwach ponawiania pustych warstw. Wpisz liczby całkowite od 0 do 3600 (sekundy), np. 30; 120; 300, albo zostaw pole puste."
            End If
        Next
        Return ""
    End Function

    ''' <summary>Tekst przerw do ustawień i pola okna, np. "30; 120; 300".</summary>
    Public Shared Function TekstPrzerw(przerwy As IEnumerable(Of Integer)) As String
        If przerwy Is Nothing Then Return ""
        Return String.Join("; ", przerwy.Select(Function(p) p.ToString(Globalization.CultureInfo.InvariantCulture)))
    End Function

    ''' <summary>Opis dla użytkownika: warstwy i liczba segmentów, w których pozostały puste.</summary>
    Public Shared Function Opis(lista As IEnumerable(Of PustaWarstwaSegmentu)) As String
        If lista Is Nothing Then Return ""
        Dim sb As New StringBuilder()
        For Each grupa In lista.GroupBy(Function(p) p.Warstwa, StringComparer.OrdinalIgnoreCase).OrderByDescending(Function(gr) gr.Count())
            Dim n = grupa.Count()
            If sb.Length > 0 Then sb.AppendLine()
            sb.Append("• warstwa „").Append(grupa.Key).Append(ChrW(&H201D) & ": ").Append(n).Append(" ").Append(Odmiana(n, "segment", "segmenty", "segmentów"))
        Next
        Return sb.ToString()
    End Function
End Class

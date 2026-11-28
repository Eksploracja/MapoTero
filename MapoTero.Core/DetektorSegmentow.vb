'Copyright (C) <2026>  pajakt
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.
'
'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.
'
'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System
Imports System.Collections.Generic
Imports System.Security.Cryptography
Imports System.Text

''' <summary>
''' Narzędzia do analizy pobranych segmentów i kafelków:
''' - detekcja „fałszywych sukcesów” (czysto białych lub pustych segmentów zwracanych z kodem HTTP 200),
''' - monitor powtarzających się plansz błędów, znaków wodnych lub blokad na serwerach kafelkowych XYZ/TMS.
''' </summary>
Public NotInheritable Class DetektorSegmentow

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Sprawdza, czy segment rastrowy składa się niemal wyłącznie z czystej bieli (lub bieli z marginesem szumu JPEG).
    ''' Dla map ortofoto lub cieniowania NMT jednolita biel oznacza błąd generowania widoku przez węzeł serwera.
    ''' Dla map ewidencyjnych nawet cienka linia (ułamek procenta pikseli) powoduje natychmiastowe zwrócenie False.
    ''' </summary>
    ''' <param name="piksele">Tablica pikseli Format32bppArgb (ARGB).</param>
    ''' <param name="progBieli">Minimalna wartość składowych R, G, B uznawana za biel (domyślnie 250).</param>
    ''' <param name="maksProcentNieBialych">Maksymalny dopuszczalny ułamek pikseli nie-białych (np. 0.001 = 0.1%), powyżej którego kadr ma treść.</param>
    Public Shared Function CzyPustyBialy(piksele As Integer(), Optional progBieli As Byte = 250, Optional maksProcentNieBialych As Double = 0.0005) As Boolean
        If piksele Is Nothing OrElse piksele.Length = 0 Then Return True

        Dim limitNieBialych As Integer = Math.Max(1, CInt(Math.Ceiling(piksele.Length * maksProcentNieBialych)))
        Dim licznikNieBialych As Integer = 0

        For i = 0 To piksele.Length - 1
            Dim c As Integer = piksele(i)
            Dim a As Integer = (c >> 24) And &HFF
            If a = 0 Then
                ' Piksel przezroczysty - w warstwach nieprzezroczystych nie występuje;
                ' w warstwach z przezroczystością pustka to norma.
                Continue For
            End If

            Dim r As Integer = (c >> 16) And &HFF
            Dim g As Integer = (c >> 8) And &HFF
            Dim b As Integer = c And &HFF

            If r < progBieli OrElse g < progBieli OrElse b < progBieli Then
                licznikNieBialych += 1
                ' Wczesne wyjście - jeśli znaleźliśmy choć kilkanaście pikseli o kolorze innym niż biel, kadr ma treść!
                If licznikNieBialych >= limitNieBialych Then Return False
            End If
        Next

        Return True
    End Function

    ''' <summary>
    ''' Ocenia wynik pobrania próbki podglądu dla pojedynczej warstwy:
    ''' rozróżnia błąd połączenia/serwera, pusty biały obraz na warstwie podkładowej oraz poprawny obraz.
    ''' Przezroczyste nakładki z pustym wycinkiem uznawane są za poprawne.
    ''' </summary>
    Public Shared Function OcenObrazPodgladu(warstwa As WarstwaWybrana, piksele As Integer(), blad As String) As InfoStanuPodgladuWarstwy
        If Not String.IsNullOrWhiteSpace(blad) Then
            Return New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.Blad, blad.Trim())
        End If
        If piksele Is Nothing OrElse piksele.Length = 0 Then
            Return New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.Blad, "serwer zwrócił pustą odpowiedź zamiast obrazu")
        End If
        Dim rola = ZestawWarstw.RozpoznajRole(warstwa)
        If rola <> RolaWarstwy.Nakladka AndAlso CzyPustyBialy(piksele) Then
            Return New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.PustyObraz, "serwer zwrócił pusty biały obraz (brak treści mapy)")
        End If
        Return New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.Poprawny, "")
    End Function

    ''' <summary>
    ''' Oblicza szybki skrót SHA-256 z bufora bajtów (np. pobranego pliku JPEG lub PNG).
    ''' </summary>
    Public Shared Function SkrotSha256(dane As Byte()) As String
        If dane Is Nothing OrElse dane.Length = 0 Then Return ""
        Using sha = SHA256.Create()
            Dim hash = sha.ComputeHash(dane)
            Dim sb As New StringBuilder(hash.Length * 2)
            For Each b In hash
                sb.Append(b.ToString("x2"))
            Next
            Return sb.ToString()
        End Using
    End Function

End Class

''' <summary>Wynik weryfikacji warstwy w podglądzie na żywo.</summary>
Public Enum StanPodgladuWarstwy
    Nieznany = 0
    Poprawny = 1
    PustyObraz = 2
    Blad = 3
End Enum

''' <summary>Szczegóły ostatniej próby pobrania podglądu warstwy.</summary>
Public NotInheritable Class InfoStanuPodgladuWarstwy
    Public Shared ReadOnly Nieznany As New InfoStanuPodgladuWarstwy(StanPodgladuWarstwy.Nieznany, "")

    Public ReadOnly Property Stan As StanPodgladuWarstwy
    Public ReadOnly Property Komunikat As String

    Public Sub New(stan As StanPodgladuWarstwy, Optional komunikat As String = "")
        Me.Stan = stan
        Me.Komunikat = If(komunikat, "")
    End Sub
End Class

''' <summary>
''' Pamięta w obrębie sesji wyniki komunikacji podglądu dla poszczególnych warstw (adres|nazwa)
''' oraz pilnuje, aby ten sam błąd lub ostrzeżenie nie dublowały się w dzienniku komunikatów.
''' </summary>
Public NotInheritable Class RejestrStanuPodgladuWarstw

    Private ReadOnly _stany As New Dictionary(Of String, InfoStanuPodgladuWarstwy)(StringComparer.Ordinal)
    Private ReadOnly _zgloszoneOstrzezenia As New Dictionary(Of String, String)(StringComparer.Ordinal)

    Public Shared Function KluczWarstwy(adres As String, nazwa As String) As String
        Return If(adres, "").Trim().ToLowerInvariant() & "|" & If(nazwa, "").Trim()
    End Function

    ''' <summary>
    ''' Zapisuje stan warstwy i zwraca True, jeśli powstał nowy błąd albo ostrzeżenie pustego obrazu,
    ''' którego jeszcze nie zapisano w dzienniku komunikatów od ostatniego poprawnego odczytu.
    ''' </summary>
    Public Function Zarejestruj(adres As String, nazwa As String, info As InfoStanuPodgladuWarstwy) As Boolean
        Dim klucz = KluczWarstwy(adres, nazwa)
        If info Is Nothing OrElse info.Stan = StanPodgladuWarstwy.Nieznany Then
            Return False
        End If
        _stany(klucz) = info
        If info.Stan = StanPodgladuWarstwy.Poprawny Then
            _zgloszoneOstrzezenia.Remove(klucz)
            Return False
        End If
        Dim podpis = CInt(info.Stan).ToString() & "|" & info.Komunikat
        Dim poprzedni As String = Nothing
        If _zgloszoneOstrzezenia.TryGetValue(klucz, poprzedni) AndAlso String.Equals(poprzedni, podpis, StringComparison.Ordinal) Then
            Return False
        End If
        _zgloszoneOstrzezenia(klucz) = podpis
        Return True
    End Function

    ''' <summary>Ostatni znany stan warstwy (do listy wybranych warstw).</summary>
    Public Function Pobierz(adres As String, nazwa As String) As InfoStanuPodgladuWarstwy
        Dim info As InfoStanuPodgladuWarstwy = Nothing
        If _stany.TryGetValue(KluczWarstwy(adres, nazwa), info) Then Return info
        Return InfoStanuPodgladuWarstwy.Nieznany
    End Function

    ''' <summary>
    ''' Stan warstwy do kolorowania katalogu warstw: błędy i puste obrazy pozostają widoczne także po zdjęciu haczyka,
    ''' natomiast zielony stan poprawności dotyczy wyłącznie warstwy aktualnie zaznaczonej.
    ''' </summary>
    Public Function StanDlaDrzewa(adres As String, nazwa As String, zaznaczona As Boolean) As InfoStanuPodgladuWarstwy
        Dim info = Pobierz(adres, nazwa)
        If info.Stan = StanPodgladuWarstwy.Poprawny AndAlso Not zaznaczona Then
            Return InfoStanuPodgladuWarstwy.Nieznany
        End If
        Return info
    End Function

    Public Sub Usun(adres As String, nazwa As String)
        Dim klucz = KluczWarstwy(adres, nazwa)
        _stany.Remove(klucz)
        _zgloszoneOstrzezenia.Remove(klucz)
    End Sub

    Public Sub UsunDlaZestawu(zestaw As ZestawWarstw)
        If zestaw Is Nothing Then Exit Sub
        For Each w In zestaw.Warstwy
            Usun(w.Adres, w.Nazwa)
        Next
    End Sub

    Public Sub Wyczysc()
        _stany.Clear()
        _zgloszoneOstrzezenia.Clear()
    End Sub

End Class

''' <summary>
''' Śledzi powtarzalność identycznych kafelków w ramach sesji pobierania z serwerów XYZ/TMS.
''' Pozwala wykryć serwowanie plansz blokad („Access Blocked”, „API Key Required”, brak kafelka)
''' pod różnymi współrzędnymi geograficznymi bez przerywania pobierania dla naturalnego oceanu.
''' </summary>
Public Class MonitorKafliXyz

    Private ReadOnly _wystapienia As New Dictionary(Of String, HashSet(Of Long))(StringComparer.Ordinal)
    Private ReadOnly _blokada As New Object()

    ''' <summary>Liczba powtórzeń tego samego kafelka w różnych współrzędnych uznawana za planszę blokady/błędu.</summary>
    Public Property ProgPowtorzen As Integer = 3

    ''' <summary>Czyści zarejestrowane sumy kontrolne kafli.</summary>
    Public Sub Wyczysc()
        SyncLock _blokada
            _wystapienia.Clear()
        End SyncLock
    End Sub

    ''' <summary>
    ''' Rejestruje pobrany kafel. Zwraca True, jeśli ten sam niepusty kafel powtórzył się w różnych współrzędnych
    ''' osiągając próg podejrzenia planszy blokady/błędu.
    ''' </summary>
    Public Function ZarejestrujISprawdzCzyBlokada(dane As Byte(), kafelX As Integer, kafelY As Integer, zoom As Integer, ByRef liczbaPowtorzen As Integer) As Boolean
        liczbaPowtorzen = 0
        If dane Is Nothing OrElse dane.Length = 0 Then Return False

        Dim hasz = DetektorSegmentow.SkrotSha256(dane)
        If String.IsNullOrEmpty(hasz) Then Return False

        Dim kluczWspolrzednych As Long = (CLng(zoom) << 48) Or (CLng(kafelX And &HFFFFFF) << 24) Or CLng(kafelY And &HFFFFFF)

        SyncLock _blokada
            Dim zbiór As HashSet(Of Long) = Nothing
            If Not _wystapienia.TryGetValue(hasz, zbiór) Then
                zbiór = New HashSet(Of Long)()
                _wystapienia(hasz) = zbiór
            End If

            zbiór.Add(kluczWspolrzednych)
            liczbaPowtorzen = zbiór.Count

            Return liczbaPowtorzen >= ProgPowtorzen
        End SyncLock
    End Function

End Class

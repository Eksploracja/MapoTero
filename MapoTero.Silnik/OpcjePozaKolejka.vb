Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core

''' <summary>
''' Ustawienia okna eksportu, których zadanie kolejki nie przechowuje. Kolejka pomijała je bez słowa: mapa z nakładkami
''' i siatką powstawała bez nich, a arkusz PNG, JPEG lub PDF dostawał zawartość GeoTIFF pod innym rozszerzeniem.
''' </summary>
Public Module OpcjePozaKolejka

    ''' <summary>Powód, dla którego eksportu nie można dodać do kolejki (wynik byłby błędny); pusty tekst - można.</summary>
    Public Function PowodOdmowy(z As ZadanieEksportu, sesjaTrekBuddy As Boolean) As String
        If z Is Nothing Then Throw New ArgumentNullException(NameOf(z))
        If sesjaTrekBuddy Then Return "Kolejka nie obsługuje sesji pobranych w dawnym trybie TrekBuddy. Zapisz mapę przyciskiem eksportu."
        If z.Rodzaj = RodzajEksportu.GeoTiff AndAlso z.FormatArkusza <> FormatArkusza.GeoTiff AndAlso z.FormatArkusza <> FormatArkusza.GeoTiffJpeg Then
            Return "Kolejka zapisuje arkusz tylko jako GeoTIFF. Wybierz format GeoTIFF albo zapisz arkusz przyciskiem eksportu."
        End If
        Return ""
    End Function

    ''' <summary>Włączone opcje eksportu, bez których kolejka zapisze mapę (nazwy do pytania w oknie).</summary>
    Public Function Pomijane(z As ZadanieEksportu) As List(Of String)
        If z Is Nothing Then Throw New ArgumentNullException(NameOf(z))
        Dim lista As New List(Of String)
        If z.Nakladki.Count > 0 Then lista.Add("nakładki z innych sesji (" & z.Nakladki.Count & ")")
        If z.NakladkiWektorowe IsNot Nothing AndAlso z.NakladkiWektorowe.MaAktywne Then lista.Add("nakładki wektorowe")
        If z.SiatkaKilometrowa IsNot Nothing Then lista.Add("siatka kilometrowa")
        If z.SiatkaHeksagonalna IsNot Nothing Then lista.Add("siatka heksagonalna")
        If z.Zrodlo IsNot Nothing AndAlso z.Zrodlo.BialePrzezroczyste Then lista.Add("białe tło jako przezroczyste")
        Dim domyslne As New ZadanieEksportu()
        Select Case z.Rodzaj
            Case RodzajEksportu.KmzGarmin
                If z.PodzialNaTomy Then lista.Add("podział na tomy KMZ")
                If z.MaksKafli <> domyslne.MaksKafli Then lista.Add("limit kafli (" & z.MaksKafli & ")")
                If z.KolejnoscRysowania <> domyslne.KolejnoscRysowania Then lista.Add("kolejność rysowania w odbiorniku Garmin")
            Case RodzajEksportu.Jnx
                If z.KolejnoscRysowania <> domyslne.KolejnoscRysowania Then lista.Add("kolejność rysowania w odbiorniku Garmin")
            Case RodzajEksportu.GeoTiff
                If z.FormatArkusza <> domyslne.FormatArkusza Then lista.Add("kompresja bezstratna GeoTIFF")
                If z.PiramidyGeoTiff <> domyslne.PiramidyGeoTiff Then lista.Add("GeoTIFF bez piramid")
                If Not String.IsNullOrEmpty(z.PlikSladuWydruku) Then lista.Add("ślad na arkuszu")
                Dim g = z.Georeferencja
                If g IsNot Nothing AndAlso (g.Map OrElse g.Tab OrElse g.Kml OrElse Not g.WorldFile) Then lista.Add("wybrane pliki georeferencji")
        End Select
        Return lista
    End Function

End Module

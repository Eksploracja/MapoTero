Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core

''' <summary>
''' Eksporty, których kolejka nie wykona tak samo jak okno eksportu. Wszystkie ustawienia okna zapisuje już
''' <see cref="PrzygotowanieZadania.UtworzParametryEksportu"/>, więc zostaje tylko odmowa dla sesji z dawnego trybu TrekBuddy.
''' </summary>
Public Module OpcjePozaKolejka

    ''' <summary>Powód, dla którego eksportu nie można dodać do kolejki (wynik byłby błędny); pusty tekst - można.</summary>
    Public Function PowodOdmowy(z As ZadanieEksportu, sesjaTrekBuddy As Boolean) As String
        If z Is Nothing Then Throw New ArgumentNullException(NameOf(z))
        If sesjaTrekBuddy Then Return "Kolejka nie obsługuje sesji pobranych w dawnym trybie TrekBuddy. Zapisz mapę przyciskiem eksportu."
        Dim nakladka = z.Nakladki.FirstOrDefault(Function(w) w.Zrodlo IsNot Nothing AndAlso w.Zrodlo.ZFolderuTrekBuddy)
        If nakladka IsNot Nothing Then
            Return $"Nakładka „{nakladka.Opis}”” pochodzi z sesji pobranej w dawnym trybie TrekBuddy, którego kolejka nie obsługuje. " &
                   "Zapisz mapę przyciskiem eksportu."
        End If
        Return ""
    End Function

    ''' <summary>Włączone opcje eksportu, bez których kolejka zapisze mapę (nazwy do pytania w oknie).</summary>
    Public Function Pomijane(z As ZadanieEksportu) As List(Of String)
        If z Is Nothing Then Throw New ArgumentNullException(NameOf(z))
        Return New List(Of String)
    End Function

End Module

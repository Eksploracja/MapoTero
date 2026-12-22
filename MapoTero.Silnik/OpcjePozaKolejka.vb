Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core

''' <summary>
''' Ustawienia okna eksportu, których zadanie kolejki jeszcze nie przechowuje (siatki i nakładki). Kolejka pomijała je bez słowa,
''' więc okno pyta o zgodę przed dodaniem zadania. Opcję usuwaj stąd dopiero wtedy, gdy zapisuje ją
''' <see cref="PrzygotowanieZadania.UtworzParametryEksportu"/>.
''' </summary>
Public Module OpcjePozaKolejka

    ''' <summary>Powód, dla którego eksportu nie można dodać do kolejki (wynik byłby błędny); pusty tekst - można.</summary>
    Public Function PowodOdmowy(z As ZadanieEksportu, sesjaTrekBuddy As Boolean) As String
        If z Is Nothing Then Throw New ArgumentNullException(NameOf(z))
        If sesjaTrekBuddy Then Return "Kolejka nie obsługuje sesji pobranych w dawnym trybie TrekBuddy. Zapisz mapę przyciskiem eksportu."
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
        Return lista
    End Function

End Module

Imports System.IO
Imports System.Text.Json

''' <summary>Problem odnotowany po ostatnim pobraniu. Położenie jest zapisane w siatce sesji.</summary>
Public Class ProblemSegmentuSesji
    Public Property Wiersz As Integer
    Public Property Kolumna As Integer
    Public Property Nazwa As String = ""
    Public Property BrakObrazu As Boolean
    Public Property PoprzedniObraz As Boolean
    Public Property Przyczyna As String = ""
End Class

Public Class StanSegmentowSesji
    Public Const NazwaPliku As String = "stan_segmentow.json"
    Public Const MaksymalnaLiczbaLokalizacji As Integer = 50000

    Public Property Wszystkie As Integer
    Public Property BrakObrazu As Integer
    Public Property ZObrazemIProblemem As Integer
    Public Property PoprzednieObrazy As Integer
    Public Property PierwszaPrzyczyna As String = ""
    ''' <summary>Opcjonalny identyfikator planu segmentów, dla którego zapisano stan i puste warstwy.</summary>
    Public Property IdentyfikatorPlanu As String = ""
    Public Property Problemy As New List(Of ProblemSegmentuSesji)
    ''' <summary>
    ''' Segmenty zapisane z pustym podkładem lub cieniowaniem (<see cref="PustaWarstwa"/>). Kolejne pobieranie sesji
    ''' (wznowienie, „Ponów pobieranie”) składa je od nowa, a scalanie i eksport pytają, czy ponowić.
    ''' </summary>
    Public Property PusteWarstwy As New List(Of PustaWarstwaSegmentu)

    Public Sub Zapisz(folder As String)
        ZapisAtomowy.Bajty(Path.Combine(folder, NazwaPliku), JsonSerializer.SerializeToUtf8Bytes(Me))
    End Sub

    ''' <summary>
    ''' Segmenty z pustą warstwą z ostatniego pobrania sesji. Plik stanu może nie mieć wykazu błędów (error.txt):
    ''' segment z pustą warstwą jest zapisany, więc nie jest brakujący. Odczyt pomija wpisy spoza siatki.
    ''' </summary>
    Public Shared Function WczytajPusteWarstwy(folder As String, siatka As Siatka, Optional identyfikatorPlanu As String = Nothing) As List(Of PustaWarstwaSegmentu)
        Dim wynik As New List(Of PustaWarstwaSegmentu)
        If String.IsNullOrEmpty(folder) OrElse siatka Is Nothing Then Return wynik
        Dim plik = Path.Combine(folder, NazwaPliku)
        If Not File.Exists(plik) Then Return wynik
        Try
            Using strumien = File.OpenRead(plik)
                Dim stan = JsonSerializer.Deserialize(Of StanSegmentowSesji)(strumien)
                If stan?.PusteWarstwy Is Nothing Then Return wynik
                If Not String.IsNullOrEmpty(identyfikatorPlanu) AndAlso Not String.IsNullOrEmpty(stan.IdentyfikatorPlanu) AndAlso
                   Not String.Equals(identyfikatorPlanu, stan.IdentyfikatorPlanu, StringComparison.OrdinalIgnoreCase) Then
                    Return wynik
                End If
                wynik.AddRange(stan.PusteWarstwy.Where(Function(p) p IsNot Nothing AndAlso p.Wiersz >= 1 AndAlso p.Wiersz <= siatka.LiczbaWierszy AndAlso
                                                                    p.Kolumna >= 1 AndAlso p.Kolumna <= siatka.LiczbaKolumn))
            End Using
        Catch ex As IOException
        Catch ex As UnauthorizedAccessException
        Catch ex As JsonException
        End Try
        Return wynik
    End Function

    Public Shared Function Wczytaj(folder As String, siatka As Siatka, Optional identyfikatorPlanu As String = Nothing) As StanSegmentowSesji
        Dim plik As New FileInfo(Path.Combine(folder, NazwaPliku))
        Dim bledy As New FileInfo(Path.Combine(folder, "error.txt"))
        Dim sciezkaObszaru = Path.Combine(folder, GeometriaSesji.NazwaPlikuObszaru)
        'Nowsze ustawienia, korytarz, obszar.json lub lista błędów oznaczają, że raport nie opisuje już tej sesji.
        If Not plik.Exists OrElse Not bledy.Exists OrElse plik.LastWriteTimeUtc < bledy.LastWriteTimeUtc OrElse
           plik.LastWriteTimeUtc < File.GetLastWriteTimeUtc(Path.Combine(folder, "conf.txt")) OrElse
           plik.LastWriteTimeUtc < File.GetLastWriteTimeUtc(Path.Combine(folder, Korytarz.NazwaPliku)) OrElse
           (File.Exists(sciezkaObszaru) AndAlso plik.LastWriteTimeUtc < File.GetLastWriteTimeUtc(sciezkaObszaru)) Then Return Nothing

        Using strumien = plik.OpenRead()
            Dim stan = JsonSerializer.Deserialize(Of StanSegmentowSesji)(strumien)
            If stan Is Nothing OrElse stan.Problemy Is Nothing OrElse
               (Not String.IsNullOrEmpty(identyfikatorPlanu) AndAlso Not String.IsNullOrEmpty(stan.IdentyfikatorPlanu) AndAlso
                Not String.Equals(identyfikatorPlanu, stan.IdentyfikatorPlanu, StringComparison.OrdinalIgnoreCase)) OrElse
               stan.Wszystkie <= 0 OrElse stan.Wszystkie > siatka.LiczbaSegmentow OrElse
               stan.BrakObrazu < 0 OrElse stan.ZObrazemIProblemem < 0 OrElse stan.PoprzednieObrazy < 0 OrElse
               stan.PoprzednieObrazy > stan.ZObrazemIProblemem OrElse CLng(stan.BrakObrazu) + stan.ZObrazemIProblemem > stan.Wszystkie OrElse
               stan.Problemy.Count > MaksymalnaLiczbaLokalizacji OrElse
               stan.Problemy.Any(Function(p) p Is Nothing OrElse p.Wiersz < 1 OrElse p.Wiersz > siatka.LiczbaWierszy OrElse
                                                          p.Kolumna < 1 OrElse p.Kolumna > siatka.LiczbaKolumn) Then Return Nothing
            Return stan
        End Using
    End Function
End Class

''' <summary>Grupuje położenia w siatce. Małe węzły można rysować jako grupy bez przeliczania wszystkich punktów.</summary>
Public NotInheritable Class ObszarProblemowSegmentow
    Public ReadOnly Property PierwszyWiersz As Integer
    Public ReadOnly Property OstatniWiersz As Integer
    Public ReadOnly Property PierwszaKolumna As Integer
    Public ReadOnly Property OstatniaKolumna As Integer
    Public ReadOnly Property Liczba As Integer
    Public ReadOnly Property Braki As Integer
    Public ReadOnly Property Dzieci As ObszarProblemowSegmentow()
    Public ReadOnly Property Problemy As List(Of ProblemSegmentuSesji)

    Public Sub New(elementy As List(Of ProblemSegmentuSesji))
        Liczba = elementy.Count
        Braki = Enumerable.Count(elementy, Function(p) p.BrakObrazu)
        PierwszyWiersz = elementy.Min(Function(p) p.Wiersz)
        OstatniWiersz = elementy.Max(Function(p) p.Wiersz)
        PierwszaKolumna = elementy.Min(Function(p) p.Kolumna)
        OstatniaKolumna = elementy.Max(Function(p) p.Kolumna)
        If Liczba <= 12 OrElse (PierwszyWiersz = OstatniWiersz AndAlso PierwszaKolumna = OstatniaKolumna) Then
            Problemy = elementy
            Return
        End If

        Dim srodekWierszy = PierwszyWiersz + (OstatniWiersz - PierwszyWiersz) \ 2
        Dim srodekKolumn = PierwszaKolumna + (OstatniaKolumna - PierwszaKolumna) \ 2
        Dzieci = elementy.GroupBy(Function(p) (p.Wiersz > srodekWierszy, p.Kolumna > srodekKolumn)).
            Select(Function(grupa) New ObszarProblemowSegmentow(grupa.ToList())).ToArray()
    End Sub

    Public Function Zasieg(siatka As Siatka) As Zasieg
        Dim pierwszy = siatka.Segment(PierwszyWiersz, PierwszaKolumna)
        Dim ostatni = siatka.Segment(OstatniWiersz, OstatniaKolumna)
        Return New Zasieg(Math.Min(pierwszy.XDol, ostatni.XDol), pierwszy.YLewy,
                          Math.Max(pierwszy.XGora, ostatni.XGora), ostatni.YPrawy)
    End Function
End Class

Imports System.Globalization
Imports System.IO
Imports System.Net.Http
Imports System.Text
Imports System.Text.Json
Imports System.Threading.Tasks

''' <summary>Sprawdza numer ostatniego pełnego wydania i ogranicza liczbę zapytań także po restarcie programu.</summary>
Public NotInheritable Class AktualizacjeProgramu
    Private Const AdresApi As String = "https://api.github.com/repos/Eksploracja/MapoTero/releases/latest"
    Private Shared ReadOnly Odstep As TimeSpan = TimeSpan.FromDays(1)

    Private Sub New()
    End Sub

    ''' <summary>Zwraca tag pełnego wydania, jeśli jego numer jest wyższy od uruchomionej wersji.</summary>
    Public Shared Async Function SprawdzAsync(klient As HttpClient, plik As String, biezaca As Version,
                                              userAgent As String, teraz As DateTimeOffset) As Task(Of String)
        Directory.CreateDirectory(Path.GetDirectoryName(plik))
        'Oddzielna blokada pozwala atomowo zastąpić plik stanu. Kilka uruchomionych kopii dzieli jedną próbę.
        Using blokada As New FileStream(plik & ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)
            Dim stan = If(File.Exists(plik), File.ReadAllLines(plik), Array.Empty(Of String)())
            Dim tag = If(stan.Length > 1, stan(1), "")
            Dim ostatniaProba As DateTimeOffset
            If stan.Length > 0 AndAlso DateTimeOffset.TryParseExact(stan(0), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, ostatniaProba) AndAlso
               teraz - ostatniaProba < Odstep Then Return NowszyTag(tag, biezaca)

            'Zapis przed wysłaniem żądania ogranicza też ponawianie po awarii sieci lub zamknięciu programu.
            Dim czas = teraz.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)
            ZapisAtomowy.Tekst(plik, czas & vbLf & tag, Encoding.UTF8)
            Dim pobrany = Await PobierzTagAsync(klient, userAgent).ConfigureAwait(False)
            If pobrany IsNot Nothing Then
                tag = pobrany
                ZapisAtomowy.Tekst(plik, czas & vbLf & tag, Encoding.UTF8)
            End If
            Return NowszyTag(tag, biezaca)
        End Using
    End Function

    Private Shared Async Function PobierzTagAsync(klient As HttpClient, userAgent As String) As Task(Of String)
        Try
            Using zapytanie As New HttpRequestMessage(HttpMethod.Get, AdresApi)
                zapytanie.Headers.UserAgent.ParseAdd(userAgent)
                zapytanie.Headers.Accept.ParseAdd("application/vnd.github+json")
                Using odpowiedz = Await klient.SendAsync(zapytanie).ConfigureAwait(False)
                    If Not odpowiedz.IsSuccessStatusCode Then Return Nothing
                    Using strumien = Await odpowiedz.Content.ReadAsStreamAsync().ConfigureAwait(False)
                        Using dokument = Await JsonDocument.ParseAsync(strumien).ConfigureAwait(False)
                            Dim wydanie = dokument.RootElement
                            Dim tag As JsonElement, draft As JsonElement, prerelease As JsonElement
                            If wydanie.ValueKind <> JsonValueKind.Object OrElse
                               Not wydanie.TryGetProperty("draft", draft) OrElse draft.ValueKind <> JsonValueKind.False OrElse
                               Not wydanie.TryGetProperty("prerelease", prerelease) OrElse prerelease.ValueKind <> JsonValueKind.False OrElse
                               Not wydanie.TryGetProperty("tag_name", tag) OrElse tag.ValueKind <> JsonValueKind.String Then Return Nothing

                            Dim tekst = tag.GetString()
                            Return If(NumerTagu(tekst) IsNot Nothing, tekst, Nothing)
                        End Using
                    End Using
                End Using
            End Using
        Catch ex As HttpRequestException
            Return Nothing
        Catch ex As OperationCanceledException
            Return Nothing
        Catch ex As JsonException
            Return Nothing
        End Try
    End Function

    Private Shared Function NowszyTag(tag As String, biezaca As Version) As String
        Dim numer = NumerTagu(tag)
        Dim numerBiezacej = NumerTagu(WersjaProgramu.Formatuj(biezaca))
        Return If(numer IsNot Nothing AndAlso numerBiezacej IsNot Nothing AndAlso numer > numerBiezacej, tag, Nothing)
    End Function

    Private Shared Function NumerTagu(tag As String) As Version
        If String.IsNullOrEmpty(tag) Then Return Nothing
        Dim tekst = If(tag.StartsWith("v", StringComparison.OrdinalIgnoreCase), tag.Substring(1), tag)
        Dim numer As Version = Nothing
        If Not tekst.All(Function(znak) Char.IsAsciiDigit(znak) OrElse znak = "."c) OrElse
           Not Version.TryParse(tekst, numer) Then Return Nothing
        Return Version.Parse(WersjaProgramu.Formatuj(numer))
    End Function
End Class

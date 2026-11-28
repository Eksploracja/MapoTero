Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

Public Class AktualizacjeProgramuTesty
    Private Shared ReadOnly Teraz As New DateTimeOffset(2026, 11, 28, 12, 0, 0, TimeSpan.Zero)
    Private Shared ReadOnly Biezaca As New Version(3, 19, 0, 0)

    <Theory>
    <InlineData("v3.20", False, False, "v3.20")>
    <InlineData("v3.100", False, False, "v3.100")>
    <InlineData("v3.19.1", False, False, "v3.19.1")>
    <InlineData("v3.19", False, False, Nothing)>
    <InlineData("v3.19.0.0", False, False, Nothing)>
    <InlineData("v3.9", False, False, Nothing)>
    <InlineData("v3.20-rc1", False, False, Nothing)>
    <InlineData("v3.20", False, True, Nothing)>
    <InlineData("v3.20", True, False, Nothing)>
    Public Async Function PowiadamiaTylkoOWyzszymNumerzePelnegoWydania(tag As String, draft As Boolean,
                                                                     prerelease As Boolean, oczekiwany As String) As Task
        Dim katalog = Directory.CreateTempSubdirectory("MapoTero-wydanie-")
        Try
            Dim obsluga As New SerwerWydan With {.Odpowiedz = JsonWydania(tag, draft, prerelease)}
            Using klient As New HttpClient(obsluga)
                Dim wynik = Await AktualizacjeProgramu.SprawdzAsync(klient, Path.Combine(katalog.FullName, "stan.txt"), Biezaca, "MapoTero/3.19", Teraz)
                Assert.Equal(oczekiwany, wynik)
                Assert.Equal(1, obsluga.Zapytania)
            End Using
        Finally
            katalog.Delete(True)
        End Try
    End Function

    <Fact>
    Public Async Function PamietaSprawdzenieIPowiadomieniePrzyKolejnychUruchomieniach() As Task
        Dim katalog = Directory.CreateTempSubdirectory("MapoTero-wydanie-")
        Try
            Dim plik = Path.Combine(katalog.FullName, "stan.txt")
            Dim obsluga As New SerwerWydan With {.Odpowiedz = JsonWydania("v3.20")}
            Using klient As New HttpClient(obsluga)
                Assert.Equal("v3.20", Await AktualizacjeProgramu.SprawdzAsync(klient, plik, Biezaca, "MapoTero/3.19", Teraz))
            End Using

            Dim kolejnaObsluga As New SerwerWydan With {.Odpowiedz = JsonWydania("v3.20")}
            Using klient As New HttpClient(kolejnaObsluga)
                Assert.Equal("v3.20", Await AktualizacjeProgramu.SprawdzAsync(klient, plik, Biezaca, "MapoTero/3.19", Teraz.AddHours(23)))
                Assert.Null(Await AktualizacjeProgramu.SprawdzAsync(klient, plik, New Version(3, 20), "MapoTero/3.20", Teraz.AddHours(23)))
                Assert.Equal(0, kolejnaObsluga.Zapytania)

                Assert.Null(Await AktualizacjeProgramu.SprawdzAsync(klient, plik, New Version(3, 20), "MapoTero/3.20", Teraz.AddHours(24)))
                Assert.Equal(1, kolejnaObsluga.Zapytania)
            End Using
        Finally
            katalog.Delete(True)
        End Try
    End Function

    <Fact>
    Public Async Function AwariaSieciTezPodlegaOgraniczeniuDobowemu() As Task
        Dim katalog = Directory.CreateTempSubdirectory("MapoTero-wydanie-")
        Try
            Dim plik = Path.Combine(katalog.FullName, "stan.txt")
            Dim obsluga As New SerwerWydan With {.Awaria = True}
            Using klient As New HttpClient(obsluga)
                Assert.Null(Await AktualizacjeProgramu.SprawdzAsync(klient, plik, Biezaca, "MapoTero/3.19", Teraz))
                Assert.Null(Await AktualizacjeProgramu.SprawdzAsync(klient, plik, Biezaca, "MapoTero/3.19", Teraz.AddHours(1)))
                Assert.Equal(1, obsluga.Zapytania)
            End Using
        Finally
            katalog.Delete(True)
        End Try
    End Function

    Private Shared Function JsonWydania(tag As String, Optional draft As Boolean = False, Optional prerelease As Boolean = False) As String
        Return System.Text.Json.JsonSerializer.Serialize(New With {.tag_name = tag, .draft = draft, .prerelease = prerelease})
    End Function

    Private NotInheritable Class SerwerWydan
        Inherits HttpMessageHandler

        Public Property Odpowiedz As String = ""
        Public Property Awaria As Boolean
        Public Property Zapytania As Integer

        Protected Overrides Function SendAsync(request As HttpRequestMessage, cancellationToken As CancellationToken) As Task(Of HttpResponseMessage)
            Zapytania += 1
            Assert.Equal("https://api.github.com/repos/Eksploracja/MapoTero/releases/latest", request.RequestUri.AbsoluteUri)
            Assert.NotEmpty(request.Headers.UserAgent)
            If Awaria Then Return Task.FromException(Of HttpResponseMessage)(New HttpRequestException("Brak połączenia"))
            Return Task.FromResult(New HttpResponseMessage(HttpStatusCode.OK) With {.Content = New StringContent(Odpowiedz)})
        End Function
    End Class
End Class

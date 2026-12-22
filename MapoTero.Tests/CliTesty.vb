Option Strict On
Option Explicit On

Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class CliTesty

    <Theory>
    <InlineData(New String() {"--sesja", "c:\test\conf.txt"}, True)>
    <InlineData(New String() {"-s", "c:\test\conf.txt"}, True)>
    <InlineData(New String() {"--pomoc"}, True)>
    <InlineData(New String() {"-h"}, True)>
    <InlineData(New String() {"--help"}, True)>
    <InlineData(New String() {"--inna-flaga"}, False)>
    <InlineData(New String() {}, False)>
    Public Sub CzyTrybCli_RozpoznajeFlagi(args As String(), oczekiwany As Boolean)
        Dim wynik = SilnikCli.CzyTrybCli(args)
        Assert.Equal(oczekiwany, wynik)
    End Sub

    <Fact>
    Public Sub ParsujArgumenty_KompletneParametry_UstawiaWlasciwosci()
        Dim args As String() = {
            "--sesja", "c:\dane\conf.txt",
            "--eksport", "kmz",
            "--wyjscie", "c:\out\mapa.kmz",
            "--poligon", "c:\dane\granica.kml",
            "--bez-pobierania",
            "--nadpisz",
            "--cicho"
        }

        Dim opcje As OpcjeCli = Nothing
        Dim blad As String = String.Empty
        Dim sukces = SilnikCli.ParsujArgumenty(args, opcje, blad)

        Assert.True(sukces)
        Assert.NotNull(opcje)
        Assert.Equal("c:\dane\conf.txt", opcje.SciezkaSesji)
        Assert.Equal("kmz", opcje.FormatEksportu)
        Assert.Equal("c:\out\mapa.kmz", opcje.SciezkaWyjsciowa)
        Assert.Equal("c:\dane\granica.kml", opcje.SciezkaPoligonu)
        Assert.True(opcje.TylkoEksport)
        Assert.True(opcje.NadpiszIstniejacy)
        Assert.True(opcje.TrybCichy)
    End Sub

    <Fact>
    Public Sub ParsujArgumenty_FlagiSiatek_UstawiaWlasciwosci()
        Dim args As String() = {"--sesja", "c:\dane\conf.txt", "--eksport", "geotiff", "--siatka-km", "--siatka-heks"}
        Dim opcje As OpcjeCli = Nothing
        Dim blad As String = String.Empty
        Dim sukces = SilnikCli.ParsujArgumenty(args, opcje, blad)

        Assert.True(sukces)
        Assert.True(opcje.SiatkaKilometrowa)
        Assert.True(opcje.SiatkaHeksagonalna)
    End Sub

    <Fact>
    Public Sub ParsujArgumenty_BrakSesji_ZwracaBlad()
        Dim args As String() = {"--eksport", "mbtiles"}
        Dim opcje As OpcjeCli = Nothing
        Dim blad As String = String.Empty

        Dim sukces = SilnikCli.ParsujArgumenty(args, opcje, blad)
        Assert.False(sukces)
        Assert.Contains("Wymagany jest parametr --sesja", blad)
    End Sub

    <Fact>
    Public Sub ParsujArgumenty_NieznanaFlaga_ZwracaBlad()
        Dim args As String() = {"--sesja", "c:\conf.txt", "--nieznany"}
        Dim opcje As OpcjeCli = Nothing
        Dim blad As String = String.Empty

        Dim sukces = SilnikCli.ParsujArgumenty(args, opcje, blad)
        Assert.False(sukces)
        Assert.Contains("Nieznany parametr", blad)
    End Sub

    <Fact>
    Public Sub ParsujArgumenty_FlagaPomocy_UstawiaPokazPomoc()
        Dim args As String() = {"--help"}
        Dim opcje As OpcjeCli = Nothing
        Dim blad As String = String.Empty

        Dim sukces = SilnikCli.ParsujArgumenty(args, opcje, blad)
        Assert.True(sukces)
        Assert.True(opcje.PokazPomoc)
    End Sub

    <Fact>
    Public Sub PostepCli_LiczProcent_PoprawneWartosci()
        Dim p1 As New PostepCli With {.Wykonano = 50, .Razem = 100}
        Assert.Equal(50.0, p1.Procent)

        Dim p2 As New PostepCli With {.Wykonano = 0, .Razem = 0}
        Assert.Equal(0.0, p2.Procent)

        Dim p3 As New PostepCli With {.Wykonano = 150, .Razem = 100}
        Assert.Equal(100.0, p3.Procent)
    End Sub

    <Fact>
    Public Sub Uruchom_FlagaPomocy_ZwracaSukces()
        Dim wykonawca As New MockWykonawcaSesji()
        Dim wynik = SilnikCli.Uruchom(New String() {"--pomoc"}, wykonawca)
        Assert.Equal(KodWyjsciaCli.Sukces, wynik)
    End Sub

    <Fact>
    Public Sub Uruchom_NieistniejacyPlikSesji_ZwracaBrakPlikuSesji()
        Dim wykonawca As New MockWykonawcaSesji()
        Dim wynik = SilnikCli.Uruchom(New String() {"--sesja", "c:\nie_ma_takiego_pliku_xyz_123.txt"}, wykonawca)
        Assert.Equal(KodWyjsciaCli.BrakPlikuSesji, wynik)
    End Sub

    <Fact>
    Public Sub Uruchom_PrawidlowaSesja_WywolujePobieranieIEksport()
        Dim tempFile As String = Path.Combine(Path.GetTempPath(), "sesja_" & Guid.NewGuid().ToString("N") & ".txt")
        Try
            File.WriteAllText(tempFile, "test")
            Dim wykonawca As New MockWykonawcaSesji()
            Dim args As String() = {"--sesja", tempFile, "--eksport", "geotiff", "--cicho"}
            Dim wynik = SilnikCli.Uruchom(args, wykonawca)

            Assert.Equal(KodWyjsciaCli.Sukces, wynik)
            Assert.True(wykonawca.CzyPobrano)
            Assert.True(wykonawca.CzyWyeksportowano)
        Finally
            If File.Exists(tempFile) Then File.Delete(tempFile)
        End Try
    End Sub

    Private Shared Function SesjaJednegoSegmentu(zbior As String) As KonfiguracjaSesji
        Dim conf As New KonfiguracjaSesji With {.RodzajMapy = zbior, .LiczbaWarstw = 1, .Format = "png",
            .Prefiks = "_", .BokSegmentuPx = "16", .RozmiarPiksela = "1", .XDol = "500000", .YLewy = "500000",
            .XGora = "500016", .YPrawy = "500016", .Numeracja = "1_2_3"}
        conf.Warstwy(0) = "mapa"
        Return conf
    End Function

    <Fact>
    Public Async Function StaraSesjaCli_CzytaAdresZPrywatnegoZbioru() As Task
        Dim folder = Directory.CreateTempSubdirectory("MapoTero_stara_sesja_").FullName
        Dim staryProgram = Program.FolderProgramu
        Dim stareDane = Program.FolderDanych
        Try
            Program.FolderProgramu = folder
            Program.FolderDanych = folder
            Dim conf = SesjaJednegoSegmentu("Mapa prywatna")
            For Each kat In {Program.FolderWarstwProgramu, Program.FolderWarstwDanych}
                Directory.CreateDirectory(kat)
                Dim definicja As New PlikWarstw With {.Adres = "https://przyklad.invalid/" & Path.GetFileName(kat) & "?layers="}
                definicja.Zapisz(Path.Combine(kat, conf.RodzajMapy & ".txt"))
            Next
            conf.Zapisz(Path.Combine(folder, "conf.txt"), NarzedziaTekstu.KodowanieSystemowe())
            'Gotowy segment: CLI odtwarza zapytanie w koordynaty.txt bez połączenia z siecią.
            File.WriteAllBytes(Path.Combine(folder, "_1.png"), New Byte() {1})
            Dim adapter As New AdapterSesjiCli()
            Await adapter.PobierzSesjeAsync(New OpcjeCli With {.SciezkaSesji = folder}, Nothing, CancellationToken.None)
            Dim koordynaty = File.ReadAllText(Path.Combine(folder, "koordynaty.txt"), NarzedziaTekstu.KodowanieSystemowe())
            Assert.Contains("przyklad.invalid/warstwy_wlasne?", koordynaty)
            Dim sesja As New SesjaEksportu With {.Konfiguracja = conf}
            Assert.Contains("przyklad.invalid/warstwy_wlasne?", sesja.AdresSerwera)
        Finally
            Program.FolderProgramu = staryProgram
            Program.FolderDanych = stareDane
            Directory.Delete(folder, True)
        End Try
    End Function

    <Fact>
    Public Sub ZrodloBezPlikuZbioru_RozpoznajeWmtsZAdresuSesji()
        Dim conf = SesjaJednegoSegmentu("Test WMTS " & Guid.NewGuid().ToString("N"))
        conf.AdresSerwera = "https://przyklad.invalid/wmts?service=WMTS"
        Dim zrodla = AdapterSesjiCli.PrzygotujZrodloMap(conf)
        Assert.Equal(TypUslugiMapowej.Wmts, zrodla(conf.RodzajMapy).EfektywnyTyp)
    End Sub

    <Fact>
    Public Async Function PrzerwaniePobieraniaCli_ZglaszaAnulowanie() As Task
        Dim folder = Directory.CreateTempSubdirectory("MapoTero_przerwij_").FullName
        Try
            Dim conf = SesjaJednegoSegmentu("Mapa")
            conf.AdresSerwera = "https://przyklad.invalid/wms?layers="
            conf.Zapisz(Path.Combine(folder, "conf.txt"), NarzedziaTekstu.KodowanieSystemowe())
            Dim adapter As New AdapterSesjiCli()
            Await Assert.ThrowsAnyAsync(Of OperationCanceledException)(
                Function() adapter.PobierzSesjeAsync(New OpcjeCli With {.SciezkaSesji = folder}, Nothing, New CancellationToken(True)))
        Finally
            Directory.Delete(folder, True)
        End Try
    End Function

    <Fact>
    Public Sub SprawdzenieZapisu_NieNaruszaIstniejacegoPliku()
        Dim folder = Directory.CreateTempSubdirectory("MapoTero_proba_zapisu_").FullName
        Dim staryProgram = Program.FolderProgramu
        Dim stareDane = Program.FolderDanych
        Try
            Program.FolderProgramu = folder
            Program.FolderDanych = folder
            Directory.CreateDirectory(Program.FolderWarstwDanych)
            For Each kat In {folder, Program.FolderWarstwDanych}
                File.WriteAllText(Path.Combine(kat, "zapis_test.tmp"), "zachowaj")
            Next
            Assert.Equal(folder, Program.UstalFolderDanych(folder))
            Assert.Equal(Program.FolderWarstwDanych, Program.FolderZapisuWarstw())
            For Each kat In {folder, Program.FolderWarstwDanych}
                Assert.Equal("zachowaj", File.ReadAllText(Assert.Single(Directory.GetFiles(kat))))
            Next
        Finally
            Program.FolderProgramu = staryProgram
            Program.FolderDanych = stareDane
            Directory.Delete(folder, True)
        End Try
    End Sub

    Private Class MockWykonawcaSesji
        Implements IWykonawcaSesjiCli

        Public Property CzyPobrano As Boolean = False
        Public Property CzyWyeksportowano As Boolean = False

        Public Function PobierzSesjeAsync(opcje As OpcjeCli, postep As IProgress(Of PostepCli), ct As CancellationToken) As Task Implements IWykonawcaSesjiCli.PobierzSesjeAsync
            CzyPobrano = True
            postep.Report(New PostepCli With {.Etap = "Pobieranie", .Wykonano = 1, .Razem = 1, .Komunikat = "OK"})
            Return Task.CompletedTask
        End Function

        Public Function EksportujSesjeAsync(opcje As OpcjeCli, postep As IProgress(Of PostepCli), ct As CancellationToken) As Task(Of String) Implements IWykonawcaSesjiCli.EksportujSesjeAsync
            CzyWyeksportowano = True
            postep.Report(New PostepCli With {.Etap = "Eksport", .Wykonano = 1, .Razem = 1, .Komunikat = "OK"})
            Return Task.FromResult("wynik.tif")
        End Function
    End Class

    ''' <summary>PD-02: poligon w układzie metrowym był przeliczany na WGS84 dwa razy, więc plan eksportu wychodził pusty.</summary>
    <Fact>
    Public Async Function EksportCliZPoligonemPl1992_SprawdzaSegmentyPoligonu() As Task
        Dim folder = Directory.CreateTempSubdirectory("MapoTero_poligon_").FullName
        Try
            Dim conf = SesjaJednegoSegmentu("Mapa")
            conf.Zapisz(Path.Combine(folder, "conf.txt"), NarzedziaTekstu.KodowanieSystemowe())
            Dim poligon = Path.Combine(folder, "obszar.geojson")
            File.WriteAllText(poligon,
                "{""type"":""Polygon"",""crs"":{""type"":""name"",""properties"":{""name"":""EPSG:2180""}}," &
                """coordinates"":[[[500002,500002],[500014,500002],[500014,500014],[500002,500014],[500002,500002]]]}")
            Dim adapter As New AdapterSesjiCli()
            'folder nie ma pobranego segmentu, a poligon go obejmuje
            Dim blad = Await Assert.ThrowsAnyAsync(Of Exception)(
                Function() adapter.EksportujSesjeAsync(New OpcjeCli With {
                    .SciezkaSesji = folder, .SciezkaPoligonu = poligon, .FormatEksportu = "kmz",
                    .SciezkaWyjsciowa = Path.Combine(folder, "wynik.kmz")}, Nothing, CancellationToken.None))
            Assert.Contains("Brakuje 1 segment", blad.Message)
        Finally
            Directory.Delete(folder, True)
        End Try
    End Function

End Class

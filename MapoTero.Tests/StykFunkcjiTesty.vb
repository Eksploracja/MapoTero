Option Strict On
Option Explicit On
Option Infer On

Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports MapoTero.Silnik
Imports Xunit

''' <summary>Styk nowych funkcji ze starszym kodem (paczka 7 przeglądu kodu, 2026-12-22).</summary>
Public Class StykFunkcjiTesty

    Private Shared Function NowyFolder() As String
        Dim f = Path.Combine(Path.GetTempPath(), "MapoTero_Styk_" & Guid.NewGuid().ToString("N")) & Path.DirectorySeparatorChar
        Directory.CreateDirectory(f)
        Return f
    End Function

    Private Shared Sub Usun(folder As String)
        Try
            Directory.Delete(folder, True)
        Catch ex As IOException
        Catch ex As UnauthorizedAccessException
        End Try
    End Sub

    Private Shared Function SiatkaTestowa() As Siatka
        Return New Siatka(New Zasieg(500000, 300000, 500200, 300200), 1.0, 100)
    End Function

    ''' <summary>Eksport małej mapy KMZ do wskazanego folderu - zapis przechodzi przez folder roboczy.</summary>
    Private Shared Sub EksportujMape(sesja As String, wyniki As String)
        Dim siatka = SiatkaTestowa()
        Using bmp As New Bitmap(100, 100)
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.Green)
            End Using
            For w = 1 To 2
                For k = 1 To 2
                    bmp.Save(Path.Combine(sesja, siatka.NazwaSegmentu("_", StylNumeracji.WierszKolumna, w, k) & ".png"), ImageFormat.Png)
                Next
            Next
        End Using
        Dim plik = Path.Combine(wyniki, "mapa.kmz")
        Dim z As New ZadanieEksportu With {
            .Rodzaj = RodzajEksportu.KmzGarmin, .Uklad = UkladWspolrzednych.PL1992, .Plik = plik, .Nazwa = "mapa",
            .Zrodlo = New ZrodloSegmentow(sesja, "_", StylNumeracji.WierszKolumna, "png", siatka)}
        EksportMapy.EksportujBezpiecznie(z, Nothing, CancellationToken.None)
        Assert.True(File.Exists(plik))
    End Sub

    Private Shared Function FolderRoboczy(wyniki As String, przedrostek As String, zBlokada As Boolean) As String
        Dim f = Path.Combine(wyniki, przedrostek & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(f)
        File.WriteAllText(Path.Combine(f, "czesc.kmz"), "niedokończona mapa")
        If zBlokada Then
            Directory.CreateDirectory(Path.Combine(f, ".blokada"))
            File.WriteAllText(Path.Combine(f, ".blokada", "uzywany.lock"), "")
        End If
        Return f
    End Function

    Private Shared Sub Postarz(folder As String, dni As Integer)
        Dim data = DateTime.UtcNow.AddDays(-dni)
        For Each plik In Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
            File.SetCreationTimeUtc(plik, data)
            File.SetLastWriteTimeUtc(plik, data)
        Next
        Directory.SetCreationTimeUtc(folder, data)
        Directory.SetLastWriteTimeUtc(folder, data)
    End Sub

    <Theory>
    <InlineData(".mapotero-")>
    <InlineData(".mapotero-cad-")>
    <InlineData(".mapotero-atlas-")>
    <InlineData(".siatka-")>
    Public Sub Eksport_UsuwaPorzuconeFolderyRobocze(przedrostek As String)
        Dim sesja = NowyFolder(), wyniki = NowyFolder()
        Try
            Dim zWolnaBlokada = FolderRoboczy(wyniki, przedrostek, zBlokada:=True)
            Dim zDawnejWersji = FolderRoboczy(wyniki, przedrostek, zBlokada:=False)
            Postarz(zDawnejWersji, 10)

            EksportujMape(sesja, wyniki)

            Assert.False(Directory.Exists(zWolnaBlokada))
            Assert.False(Directory.Exists(zDawnejWersji))
            Assert.Equal("mapa.kmz", Path.GetFileName(Assert.Single(Directory.GetFileSystemEntries(wyniki))))
        Finally
            Usun(sesja)
            Usun(wyniki)
        End Try
    End Sub

    <Fact>
    Public Sub Eksport_ZostawiaUzywaneICudzeFoldery()
        Dim sesja = NowyFolder(), wyniki = NowyFolder()
        Try
            Dim uzywany = FolderRoboczy(wyniki, ".mapotero-", zBlokada:=True)
            Dim swiezy = FolderRoboczy(wyniki, ".mapotero-", zBlokada:=False)
            Dim zKopiami = FolderRoboczy(wyniki, ".mapotero-", zBlokada:=True)
            Directory.CreateDirectory(Path.Combine(zKopiami, "kopie"))
            File.WriteAllText(Path.Combine(zKopiami, "kopie", "mapa.kmz"), "jedyna poprzednia mapa")
            Dim obcy = Path.Combine(wyniki, ".mapotero-moje-notatki")
            Directory.CreateDirectory(obcy)
            Dim dluzszaNazwa = FolderRoboczy(wyniki, ".mapotero-", zBlokada:=True) & "-kopia"
            Directory.CreateDirectory(dluzszaNazwa)
            Postarz(obcy, 100)
            Postarz(dluzszaNazwa, 100)

            Using New FileStream(Path.Combine(uzywany, ".blokada", "uzywany.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None)
                Postarz(swiezy, 1)
                EksportujMape(sesja, wyniki)
            End Using

            Assert.True(File.Exists(Path.Combine(uzywany, "czesc.kmz")))
            Assert.True(File.Exists(Path.Combine(swiezy, "czesc.kmz")))
            Assert.Equal("jedyna poprzednia mapa", File.ReadAllText(Path.Combine(zKopiami, "kopie", "mapa.kmz")))
            Assert.True(Directory.Exists(obcy))
            Assert.True(Directory.Exists(dluzszaNazwa))
        Finally
            Usun(sesja)
            Usun(wyniki)
        End Try
    End Sub

    <Fact>
    Public Sub PodkatalogStanu_ZajetyStaryFolderJestUzywanyDalej()
        Dim folder = NowyFolder()
        Dim poprzedni = MapoTero.Program.FolderDanych
        Try
            Dim stary = Path.Combine(folder, "kolejka")
            Directory.CreateDirectory(stary)
            MapoTero.Program.FolderDanych = folder
            Using New FileStream(Path.Combine(stary, "kolejka.sqlite"), FileMode.Create, FileAccess.ReadWrite, FileShare.None)
                Assert.Equal(stary, MapoTero.Program.PodkatalogStanu("kolejka"))
                Assert.False(Directory.Exists(Path.Combine(folder, "dane", "kolejka")))
            End Using
            'otwarta baza pamięta swoją ścieżkę, więc do końca pracy programu folder się nie zmienia
            Assert.Equal(stary, MapoTero.Program.PodkatalogStanu("kolejka"))
            Assert.True(File.Exists(Path.Combine(stary, "kolejka.sqlite")))
        Finally
            MapoTero.Program.FolderDanych = poprzedni
            Usun(folder)
        End Try
    End Sub

    <Fact>
    Public Async Function Pobieranie_BladPrzedPierwszymSegmentemZachowujeWykazPustychWarstw() As Task
        Dim folder = NowyFolder()
        Try
            Dim siatka = SiatkaTestowa()
            Call New StanSegmentowSesji With {
                .Wszystkie = 4,
                .PusteWarstwy = New List(Of PustaWarstwaSegmentu) From {
                    New PustaWarstwaSegmentu With {.Wiersz = 1, .Kolumna = 2, .Warstwa = "podklad"}}}.Zapisz(folder)
            'port 9 lokalnego komputera: żadne zapytanie nie wychodzi na zewnątrz
            Dim adres = "http://127.0.0.1:9/wms?request=GetMap&version=1.3.0&CRS=EPSG:2180&layers="
            Dim z As New ZadaniePobierania With {
                .AdresSerwera = adres, .Warstwy = New List(Of String) From {"podklad"}, .Krycia = New List(Of Integer) From {100},
                .Adresy = New List(Of String) From {adres}, .Uklad = UkladWspolrzednych.PL1992, .Siatka = siatka, .Format = "png",
                .Prefiks = "_", .Numeracja = StylNumeracji.WierszKolumna, .Folder = folder, .IloscProb = 1, .LiczbaWatkow = 1,
                .LimitCzasuSekundy = 5}

            Using New FileStream(Path.Combine(folder, "koordynaty.txt"), FileMode.Create, FileAccess.ReadWrite, FileShare.None)
                Await Assert.ThrowsAnyAsync(Of IOException)(Function() PobieranieSegmentow.PobierzAsync(z, Nothing, CancellationToken.None))
            End Using

            Dim wpis = Assert.Single(StanSegmentowSesji.WczytajPusteWarstwy(folder, siatka))
            Assert.Equal(2, wpis.Kolumna)
        Finally
            Usun(folder)
        End Try
    End Function

    <Fact>
    Public Sub Kompletnosc_SesjaTrekBuddyMaSegmentyWFolderzeMapy()
        Dim folder = NowyFolder()
        Try
            Dim siatka = SiatkaTestowa()
            Dim folderSet = Path.Combine(folder, "topo_mapa", "set")
            Directory.CreateDirectory(folderSet)
            For w = 1 To 2
                For k = 1 To 2
                    If w = 2 AndAlso k = 2 Then Continue For
                    File.WriteAllBytes(Path.Combine(folderSet, siatka.NazwaSegmentuTrekBuddy("topo", w, k) & ".png"), New Byte() {1})
                Next
            Next

            Dim raport = KontrolaKompletnosciSesji.Sprawdz(folder, siatka, UkladWspolrzednych.PL1992, "png", "topo",
                                                           StylNumeracji.WierszKolumna, trekBuddy:=True)

            Assert.Equal(3L, raport.Pobrane)
            Assert.Equal(1L, raport.Brakujace)
        Finally
            Usun(folder)
        End Try
    End Sub

End Class

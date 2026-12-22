Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports MapoTero.Core
Imports MapoTero.Silnik
Imports Xunit

Public Class OpcjePozaKolejkaTesty

    Private Shared Function ZNotatka() As ZestawNakladekWektorowych
        Dim notatki As New WarstwaWektorowa With {.JestNotatkami = True}
        notatki.Punkty.Add(New PunktWektorowy(New PunktGeo(52, 19), "a", "b", IkonaPoi.Notatka, Nothing, Nothing))
        Dim zestaw As New ZestawNakladekWektorowych()
        zestaw.Warstwy.Add(notatki)
        Return zestaw
    End Function

    <Fact>
    Public Sub DomyslnyEksport_NiczegoNiePomija()
        For Each rodzaj In [Enum].GetValues(Of RodzajEksportu)()
            Dim z As New ZadanieEksportu With {.Rodzaj = rodzaj}
            Assert.Empty(OpcjePozaKolejka.Pomijane(z))
            Assert.Equal("", OpcjePozaKolejka.PowodOdmowy(z, sesjaTrekBuddy:=False))
        Next
    End Sub

    <Fact>
    Public Sub NakladkaZSesjiTrekBuddy_JestOdrzucana()
        Dim siatka As New Siatka(New Zasieg(0, 0, 100, 100), 1, 100)
        For Each trekBuddy In {False, True}
            Dim z As New ZadanieEksportu()
            z.Nakladki.Add(New WarstwaEksportu With {.Opis = "Szlaki", .Zrodlo = New ZrodloSegmentow(
                "C:\brak", "_", StylNumeracji.WierszKolumna, "png", siatka, folderTrekBuddy:=If(trekBuddy, "C:\brak\set", Nothing))})
            Dim powod = OpcjePozaKolejka.PowodOdmowy(z, sesjaTrekBuddy:=False)
            Assert.Equal(trekBuddy, powod.Contains("Szlaki"))
            Assert.Equal(trekBuddy, powod <> "")
        Next
    End Sub

    <Fact>
    Public Sub OpcjeZapisywaneWZadaniu_NieSaPomijaneAniOdrzucane()
        For Each rodzaj In [Enum].GetValues(Of RodzajEksportu)()
            For Each fa In [Enum].GetValues(Of FormatArkusza)()
                Dim z As New ZadanieEksportu With {
                    .Rodzaj = rodzaj, .FormatArkusza = fa, .PodzialNaTomy = True, .MaksKafli = 500, .KolejnoscRysowania = 75,
                    .NakladkiWektorowe = ZNotatka(), .PiramidyGeoTiff = False, .PlikSladuWydruku = "slad.gpx",
                    .SiatkaKilometrowa = New ParametrySiatkiKilometrowej(),
                    .SiatkaHeksagonalna = New NakladkaHeksagonalna(UkladWspolrzednych.PL1992, New SiatkaHeksagonalna(New PunktXY(0, 0), 500, False), True,
                                                                   Drawing.Color.Red, 50),
                    .Georeferencja = New OpcjeGeoreferencji With {.Map = True, .Kml = True}}
                z.Nakladki.Add(New WarstwaEksportu With {.Krycie = 0.5})
                Assert.Empty(OpcjePozaKolejka.Pomijane(z))
                Assert.Equal("", OpcjePozaKolejka.PowodOdmowy(z, sesjaTrekBuddy:=False))
            Next
        Next
    End Sub

    <Fact>
    Public Sub SesjaTrekBuddy_JestOdrzucana()
        Assert.NotEqual("", OpcjePozaKolejka.PowodOdmowy(New ZadanieEksportu(), sesjaTrekBuddy:=True))
    End Sub

    <Fact>
    Public Sub FolderRoboczy_NieusunieteKopieZostajaTylkoBezZatwierdzenia()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_Roboczy_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim nieudany As String, udany As String
            Using f As New FolderRoboczyEksportu(folder)
                nieudany = f.Sciezka
                Directory.CreateDirectory(f.Kopie)
                File.WriteAllText(Path.Combine(f.Kopie, "mapa.dxf"), "poprzedni plik")
            End Using
            Using f As New FolderRoboczyEksportu(folder, FolderRoboczyEksportu.PrzedrostekCad)
                udany = f.Sciezka
                Directory.CreateDirectory(f.Kopie)
                File.WriteAllText(Path.Combine(f.Kopie, "mapa.dxf"), "poprzedni plik")
                f.OznaczJakoZatwierdzony()
            End Using
            Assert.True(File.Exists(Path.Combine(nieudany, "kopie", "mapa.dxf")))
            Assert.False(Directory.Exists(udany))
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

End Class

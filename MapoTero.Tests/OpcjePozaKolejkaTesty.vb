Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports MapoTero.Core
Imports MapoTero.Silnik
Imports Xunit

Public Class OpcjePozaKolejkaTesty

    <Fact>
    Public Sub DomyslnyEksport_NiczegoNiePomija()
        For Each rodzaj In [Enum].GetValues(Of RodzajEksportu)()
            Dim z As New ZadanieEksportu With {.Rodzaj = rodzaj}
            Assert.Empty(OpcjePozaKolejka.Pomijane(z))
            Assert.Equal("", OpcjePozaKolejka.PowodOdmowy(z, sesjaTrekBuddy:=False))
        Next
    End Sub

    <Fact>
    Public Sub WlaczoneOpcje_SaWymienione()
        Dim z As New ZadanieEksportu With {
            .Rodzaj = RodzajEksportu.KmzGarmin, .PodzialNaTomy = True, .MaksKafli = 500, .KolejnoscRysowania = 75,
            .SiatkaKilometrowa = New ParametrySiatkiKilometrowej()}
        Dim lista = OpcjePozaKolejka.Pomijane(z)
        Assert.Equal(4, lista.Count)
        Assert.Contains("siatka kilometrowa", lista)
        Assert.Contains("limit kafli (500)", lista)
        'te same wartości nie mają znaczenia dla MBTiles
        z.Rodzaj = RodzajEksportu.MBTiles
        Assert.Equal({"siatka kilometrowa"}, OpcjePozaKolejka.Pomijane(z))
    End Sub

    <Theory>
    <InlineData(FormatArkusza.GeoTiff, False)>
    <InlineData(FormatArkusza.GeoTiffJpeg, False)>
    <InlineData(FormatArkusza.Jpeg, True)>
    <InlineData(FormatArkusza.Png, True)>
    <InlineData(FormatArkusza.GeoPdf, True)>
    Public Sub ArkuszInnyNizGeoTiff_JestOdrzucany(format As FormatArkusza, odmowa As Boolean)
        Dim z As New ZadanieEksportu With {.Rodzaj = RodzajEksportu.GeoTiff, .FormatArkusza = format}
        Assert.Equal(odmowa, OpcjePozaKolejka.PowodOdmowy(z, sesjaTrekBuddy:=False) <> "")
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

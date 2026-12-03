Option Strict On
Option Explicit On

Imports System.IO
Imports MapoTero.Core
Imports Xunit

''' <summary>Poprawki z weryfikacji raportu „błędy w programie” (paczki C i F): przycinanie śladu, krok siatki,
''' kalibracja Ozi, odczyt conf.txt, układy ETRS89 w GeoPackage.</summary>
Public Class RaportGoogleDrobneTesty

    <Fact>
    Public Sub PrzytnijLamana_LamanaWewnatrzObrazu_NieJestDzielona()
        ' MT-BUG-002: 1000 + 1.0 * (0.3 - 1000) = 0.2999999999999545, a porównanie dokładne dzieliło ślad
        Dim punkty As New List(Of (X As Double, Y As Double)) From {(1000.0, 5.0), (0.3, 7.0), (500.0, 9.0)}
        Dim czesci = PrzycinanieOdcinkow.PrzytnijLamana(punkty, 0, 0, 2000, 20)
        Assert.Single(czesci)
        Assert.Equal(3, czesci(0).Count)
        Assert.Equal(0.3, czesci(0)(1).X)
        Assert.Empty(PrzycinanieOdcinkow.PrzytnijLamana(punkty, 0, 0, Double.NaN, 20))
    End Sub

    <Fact>
    Public Sub FormatujKrokKatowy_PokazujeSekundyPowyzejStopnia()
        ' MT-BUG-005
        Assert.Equal("1°00′15″", SiatkaKilometrowa.FormatujKrokKatowy(3615))
        Assert.Equal("1°30′", SiatkaKilometrowa.FormatujKrokKatowy(5400))
        Assert.Equal("2°", SiatkaKilometrowa.FormatujKrokKatowy(7200))
    End Sub

    <Fact>
    Public Sub CzytnikPlikuVb_PustyWierszZeSpacjami_NiePrzesuwaPol()
        ' MT-BUG-038
        Dim r As New CzytnikPlikuVb("""a""" & vbCrLf & "   " & vbCrLf & """b"",12" & vbCrLf)
        Assert.Equal("a", r.Nastepne())
        Assert.Equal("b", r.Nastepne())
        Assert.Equal("12", r.Nastepne())
        Assert.True(r.KoniecPliku)
    End Sub

    <Fact>
    Public Sub GeoPackage_Etrs89_TakJakWgs84IUtm()
        ' MT-BUG-023
        Assert.True(GeometriaWektorowa.ObslugiwanyUklad(4258))
        Assert.True(GeometriaWektorowa.ObslugiwanyUklad(25834))
        Dim p As New Punkt2D(500000, 5800000)
        Dim a = GeometriaWektorowa.DoWgs84(25834, p), b = GeometriaWektorowa.DoWgs84(32634, p)
        Assert.Equal(b.Wschod, a.Wschod, 9)
        Assert.Equal(b.Polnoc, a.Polnoc, 9)
        Assert.False(GeometriaWektorowa.ObslugiwanyUklad(3035))
    End Sub

    <Fact>
    Public Sub KalibracjaOzi_SamaNazwaObrazu_SzukanaObokPlikuMap()
        ' MT-BUG-029: plik o tej samej nazwie w bieżącym folderze programu był brany zamiast obrazu obok pliku .map
        Dim folderMapy = Directory.CreateTempSubdirectory("mt-ozi-map-")
        Dim folderBiezacy = Directory.CreateTempSubdirectory("mt-ozi-cwd-")
        Dim poprzedni = Directory.GetCurrentDirectory()
        Try
            File.WriteAllBytes(Path.Combine(folderMapy.FullName, "mapa.png"), {0})
            File.WriteAllBytes(Path.Combine(folderBiezacy.FullName, "mapa.png"), {0})
            Dim plikMap = Path.Combine(folderMapy.FullName, "mapa.map")
            File.WriteAllLines(plikMap, {
                "OziExplorer Map Data File Version 2.2", "Mapa", "mapa.png", "1 ,Map Code,", "WGS 84,WGS 84,   0.0000,   0.0000,WGS 84",
                "Reserved 1", "Reserved 2", "Magnetic Variation,,,E", "Map Projection,Latitude/Longitude,PolyCal,No,AutoCalOnly,No,BSBUseWPX,No",
                "Point01,xy,    0,    0,in, deg,  50, 03.8515,N,  19, 20.1562,E, grid,   ,           ,           ,N",
                "Point02,xy,  256,    0,in, deg,  50, 03.8515,N,  19, 21.4746,E, grid,   ,           ,           ,N",
                "Point03,xy,  256,  256,in, deg,  50, 03.0051,N,  19, 21.4746,E, grid,   ,           ,           ,N",
                "Point04,xy,    0,  256,in, deg,  50, 03.0051,N,  19, 20.1562,E, grid,   ,           ,           ,N",
                "IWH,Map Image Width/Height,256,256"})
            Directory.SetCurrentDirectory(folderBiezacy.FullName)
            Dim ozi = PlikKalibracjiOzi.Wczytaj(plikMap)
            Assert.Equal(Path.Combine(folderMapy.FullName, "mapa.png"), ozi.PlikObrazu)
        Finally
            Directory.SetCurrentDirectory(poprzedni)
            folderMapy.Delete(True)
            folderBiezacy.Delete(True)
        End Try
    End Sub

End Class

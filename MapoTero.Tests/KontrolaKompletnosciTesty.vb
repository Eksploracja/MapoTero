Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports System.Linq
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class KontrolaKompletnosciTesty

    Private Shared Function UtworzFolderTymczasowy() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_Kompletnosc_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    <Fact>
    Public Sub Sprawdz_RozrozniaPobraneBrakujaceWykluczoneIProblemWarstwy()
        Dim folder = UtworzFolderTymczasowy()
        Try
            Dim uklad = UkladWspolrzednych.Pl1992
            ' Trójkąt G7 na siatce 3x3: wymagane 7 pól (2, 4, 5, 6, 7, 8, 9); wykluczone: (1,1) i (1,3)
            Dim wlk As New Wielokat(New PierscienPoligonu({
                New Punkt2D(400050, 300050),
                New Punkt2D(402950, 300050),
                New Punkt2D(401500, 302950)
            }), Nothing)
            Dim obszar = ObszarPobierania.ZPoligonu(New ZestawPoligonow({wlk}) With {.WykrytyUklad = RodzinaUkladuPoligonu.Pl1992}, "G7")
            GeometriaSesji.ZapiszWFolderze(folder, obszar)

            Dim siatka As New Siatka(obszar.ZasiegWUkladzie(uklad), rozmiarPiksela:=1.0, bokSegmentuPx:=1000)
            Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, uklad)

            ' Zapisujemy 6 z 7 wymaganych plików (brakuje _03_03.jpg), oraz dodatkowo stary plik _01_01.jpg spoza obrysu
            For Each poz In plan.WymienSegmentyDoPobrania()
                If poz.Wiersz = 3 AndAlso poz.Kolumna = 3 Then Continue For
                File.WriteAllBytes(Path.Combine(folder, siatka.NazwaSegmentu("_", StylNumeracji.WierszKolumna, poz.Wiersz, poz.Kolumna) & ".jpg"), New Byte() {1, 2, 3})
            Next
            File.WriteAllBytes(Path.Combine(folder, "_01_01.jpg"), New Byte() {9, 9, 9})

            ' Puste warstwy: (2,2) w planie i (1,1) poza planem
            Dim stan As New StanSegmentowSesji With {
                .Wszystkie = 7,
                .IdentyfikatorPlanu = plan.IdentyfikatorPlanu,
                .PusteWarstwy = New List(Of PustaWarstwaSegmentu) From {
                    New PustaWarstwaSegmentu With {.Wiersz = 2, .Kolumna = 2, .Warstwa = "podklad"},
                    New PustaWarstwaSegmentu With {.Wiersz = 1, .Kolumna = 1, .Warstwa = "podklad"}
                }
            }
            stan.Zapisz(folder)

            Dim raport = KontrolaKompletnosciSesji.Sprawdz(folder, siatka, uklad, "jpeg", "_", StylNumeracji.WierszKolumna)

            Assert.Equal(9L, raport.PelnaSiatka)
            Assert.Equal(2L, raport.PozaObrysem)
            Assert.Equal(7L, raport.Wymagane)
            Assert.Equal(6L, raport.Pobrane)
            Assert.Equal(1L, raport.Brakujace)
            Assert.Single(raport.NazwyBrakujacych)
            Assert.Equal("_03_03.jpg", raport.NazwyBrakujacych(0))
            Assert.Equal(1L, raport.ZProblememWarstwy)
            Assert.Single(raport.PusteWarstwy)
            Assert.Equal(2, raport.PusteWarstwy(0).Wiersz)
            Assert.False(raport.CzyKompletna)
            Assert.Equal(StanSegmentuWPlanie.Wykluczony, KontrolaKompletnosciSesji.OkreslStanSegmentu(plan, 1, 1, True, True))
            Assert.Equal(StanSegmentuWPlanie.Brakujacy, KontrolaKompletnosciSesji.OkreslStanSegmentu(plan, 3, 3, False, False))
            Assert.Equal(StanSegmentuWPlanie.ProblemWarstwy, KontrolaKompletnosciSesji.OkreslStanSegmentu(plan, 2, 2, True, True))
            Assert.Equal(StanSegmentuWPlanie.Pobrany, KontrolaKompletnosciSesji.OkreslStanSegmentu(plan, 1, 2, True, False))
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub EksportArkusza_ZPlanemObszaru_PomijaPolaSpozaObrysuBezFalszywychBrakow()
        Dim folder = UtworzFolderTymczasowy()
        Try
            Dim uklad = UkladWspolrzednych.Pl1992
            Dim wlk As New Wielokat(New PierscienPoligonu({
                New Punkt2D(400050, 300050),
                New Punkt2D(402950, 300050),
                New Punkt2D(401500, 302950)
            }), Nothing)
            Dim obszar = ObszarPobierania.ZPoligonu(New ZestawPoligonow({wlk}) With {.WykrytyUklad = RodzinaUkladuPoligonu.Pl1992}, "G7")
            Dim siatka As New Siatka(obszar.ZasiegWUkladzie(uklad), rozmiarPiksela:=100.0, bokSegmentuPx:=10)
            Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, uklad)

            ' Zapisujemy komplet 7 segmentów planu jako małe PNG 10x10; pola (1,1) i (1,3) nie istnieją na dysku
            For Each poz In plan.WymienSegmentyDoPobrania()
                Using bmp As New System.Drawing.Bitmap(10, 10)
                    Using g = System.Drawing.Graphics.FromImage(bmp)
                        g.Clear(System.Drawing.Color.ForestGreen)
                    End Using
                    Dim nazwa = siatka.NazwaSegmentu("_", StylNumeracji.WierszKolumna, poz.Wiersz, poz.Kolumna) & ".png"
                    bmp.Save(Path.Combine(folder, nazwa), System.Drawing.Imaging.ImageFormat.Png)
                End Using
            Next

            Dim wynikPlik = Path.Combine(folder, "wynik.tif")
            Dim z As New ZadanieEksportu With {
                .Rodzaj = RodzajEksportu.GeoTiff,
                .FormatArkusza = FormatArkusza.GeoTiffJpeg,
                .Uklad = uklad,
                .Plik = wynikPlik,
                .PlanObszaru = plan,
                .Zrodlo = New ZrodloSegmentow(folder & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Georeferencja = New OpcjeGeoreferencji()
            }

            EksportMapy.Eksportuj(z, Nothing, Threading.CancellationToken.None)

            Assert.True(File.Exists(wynikPlik))
            Assert.Empty(z.BrakujaceSegmenty)
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, True)
        End Try
    End Sub

End Class

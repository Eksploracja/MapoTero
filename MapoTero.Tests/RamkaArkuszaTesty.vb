Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Globalization
Imports System.IO
Imports System.Threading
Imports BitMiracle.LibTiff.Classic
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class RamkaArkuszaTesty
    <Theory>
    <InlineData(UkladSiatkiWydruku.UtmAuto, "UTM 34N")>
    <InlineData(UkladSiatkiWydruku.Pl2000Auto, "PL-2000 str. 7")>
    Public Sub StopkaRedakcyjna_PodajeRozwiazanyUkladSiatki(uklad As UkladSiatkiWydruku, oczekiwany As String)
        ' MT-037: arkusz PL-1992 w Warszawie, siatka „auto” - dawniej stopka pokazywała „UTM -30420N” i „PL-2000 auto”
        Dim arkusz As New ZakresArkusza With {.SzerokoscPx = 2000, .WysokoscPx = 2000, .RozmiarPikselaM = 1,
                                             .LewyEastingM = 636000, .GornyNorthingM = 488000}
        Dim parametry As New ParametrySiatkiKilometrowej With {.UkladSiatki = uklad, .KrokMetry = 500,
                                                              .StopkaRedakcyjna = True, .BialyMarginesMm = 6}
        Dim ramka As New RamkaArkusza(arkusz, parametry, RamkaArkusza.MarginesPiksele(6), 300, ukladArkusza:=UkladWspolrzednych.PL1992)
        Assert.StartsWith(oczekiwany & " ", ramka.PodtytulStopki)
    End Sub

    <Fact>
    Public Sub KrokSiatkiWInnymUkladzie_NieZawyzonyPrzezZapas()
        ' MT-042: zakres siatki UTM na arkuszu PL-1992 jest poszerzony o krok z każdej strony; dobór kroku z tej
        ' szerokości dawał 1000 m zamiast 500 m dla obszaru 3,8 km
        Dim zasieg As New Zasieg(486000, 636000, 489800, 639800)
        Dim parametry As New ParametrySiatkiKilometrowej With {.UkladSiatki = UkladSiatkiWydruku.UtmAuto}
        Dim geometria = RendererNakladekWydruku.PrzygotujSiatkeKilometrowa(UkladWspolrzednych.PL1992, zasieg, parametry)
        Dim szerokosc = RendererNakladekWydruku.SzerokoscSiatkiBezZapasu(geometria.Zakres, parametry)
        Assert.InRange(szerokosc, 3700.0, 3950.0)
        Assert.Equal(500, RendererNakladekWydruku.DobierzKrokSiatki(New ZakresArkusza(), szerokosc))
    End Sub
    <Fact>
    Public Sub OpisyMieszczaSieNaCzterechMarginesachPozaKreskami()
        Const m As Integer = 71
        Dim arkusz As New ZakresArkusza With {.SzerokoscPx = 700, .WysokoscPx = 520, .RozmiarPikselaM = 1,
                                             .LewyEastingM = 500000, .GornyNorthingM = 600000}
        Dim parametry As New ParametrySiatkiKilometrowej With {.KrokMetry = 100, .Opisy = OpisySiatkiArkusza.WszystkieKrawedzie}
        Dim ramka As New RamkaArkusza(arkusz, parametry, m, 300)
        Using obraz As New Bitmap(arkusz.SzerokoscPx + 2 * m, arkusz.WysokoscPx + 2 * m), g = Graphics.FromImage(obraz)
            g.Clear(Color.White)
            ramka.Rysuj(g, New Rectangle(Point.Empty, obraz.Size))
            g.Flush()
            Assert.True(MaTekst(obraz, New Rectangle(180, 4, 420, 49)))
            Assert.True(MaTekst(obraz, New Rectangle(180, obraz.Height - 53, 420, 49)))
            Assert.True(MaTekst(obraz, New Rectangle(4, 140, 49, 360)))
            Assert.True(MaTekst(obraz, New Rectangle(obraz.Width - 53, 140, 49, 360)))
        End Using
    End Sub

    Private Shared Function MaTekst(obraz As Bitmap, obszar As Rectangle) As Boolean
        For y = obszar.Top To obszar.Bottom - 1
            For x = obszar.Left To obszar.Right - 1
                If obraz.GetPixel(x, y).R < 128 Then Return True
            Next
        Next
        Return False
    End Function
    <Theory>
    <InlineData(FormatArkusza.Png, False, False)>
    <InlineData(FormatArkusza.Png, True, True)>
    <InlineData(FormatArkusza.Jpeg, True, False)>
    <InlineData(FormatArkusza.GeoTiff, True, False)>
    <InlineData(FormatArkusza.GeoTiffJpeg, True, False)>
    Public Sub RamkaZachowujeRozdzielczoscMapyIGeoreferencje(format As FormatArkusza, tylkoRamka As Boolean, korekta As Boolean)
        Dim folder = Directory.CreateTempSubdirectory("mapotero-ramka-").FullName
        Try
            Dim zasieg As New Zasieg(600000, 500000, 600080, 500120)
            Dim siatka As New Siatka(zasieg, 2, 64)
            Dim kolorMapy = Color.SeaGreen
            Using segment As New Bitmap(64, 64), g = Graphics.FromImage(segment)
                g.Clear(kolorMapy)
                segment.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using

            Dim plik = Path.Combine(folder, "arkusz." & ZapisRastra.Rozszerzenie(format))
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka, przytnijDoObszaru:=True),
                .Uklad = UkladWspolrzednych.PL1992, .Rodzaj = RodzajEksportu.GeoTiff, .FormatArkusza = format,
                .Plik = plik, .Georeferencja = New OpcjeGeoreferencji With {.WorldFile = True},
                .KorekcjaMip = New OpcjeKorekcjiMip With {.Wlaczona = korekta},
                .SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {.BialyMarginesMm = 6, .TylkoRamka = tylkoRamka, .KrokMetry = 20}}
            Dim kolorOczekiwany = kolorMapy.ToArgb()
            If format = FormatArkusza.Png AndAlso korekta Then
                Dim ustawienia = zadanie.SiatkaKilometrowa
                zadanie.Plik = Path.Combine(folder, "bez-ramki.png")
                zadanie.SiatkaKilometrowa = Nothing
                EksportMapy.EksportujBezpiecznie(zadanie, Nothing, CancellationToken.None)
                Using wzorzec As New Bitmap(zadanie.Plik)
                    kolorOczekiwany = wzorzec.GetPixel(13, 13).ToArgb()
                End Using
                zadanie.Plik = plik
                zadanie.SiatkaKilometrowa = ustawienia
            End If
            EksportMapy.EksportujBezpiecznie(zadanie, Nothing, CancellationToken.None)

            Const margines As Integer = 71
            Dim worldFile = Path.ChangeExtension(plik, "." & Georeferencja.RozszerzenieWorldFile(ZapisRastra.Rozszerzenie(format)))
            Dim geo = File.ReadAllLines(worldFile).Select(Function(s) Double.Parse(s, CultureInfo.InvariantCulture)).ToArray()
            Assert.Equal(2.0, geo(0), 8)
            Assert.Equal(-2.0, geo(3), 8)
            Assert.Equal(500001.0, geo(4) + margines * geo(0), 8)
            Assert.Equal(600079.0, geo(5) + margines * geo(3), 8)

            If format = FormatArkusza.GeoTiff OrElse format = FormatArkusza.GeoTiffJpeg Then
                Using t = Tiff.Open(plik, "r")
                    Assert.Equal(60 + 2 * margines, t.GetField(TiffTag.IMAGEWIDTH)(0).ToInt())
                    Assert.Equal(40 + 2 * margines, t.GetField(TiffTag.IMAGELENGTH)(0).ToInt())
                    Assert.Equal(300.0F, t.GetField(TiffTag.XRESOLUTION)(0).ToFloat())
                    Dim skala = t.GetField(CType(33550, TiffTag))(1).ToDoubleArray()
                    Dim kotwica = t.GetField(CType(33922, TiffTag))(1).ToDoubleArray()
                    Assert.Equal(2.0, skala(0), 8)
                    Assert.Equal(2.0, skala(1), 8)
                    Assert.Equal(zasieg.YLewy, kotwica(3) + margines * skala(0), 8)
                    Assert.Equal(zasieg.XGora, kotwica(4) - margines * skala(1), 8)
                End Using
            Else
                Using obraz As New Bitmap(plik)
                    Assert.Equal(60 + 2 * margines, obraz.Width)
                    Assert.Equal(40 + 2 * margines, obraz.Height)
                    Assert.InRange(obraz.HorizontalResolution, 299.9F, 300.1F)
                    Dim tlo = obraz.GetPixel(0, 0)
                    Assert.InRange(CInt(tlo.R), 250, 255)
                    Assert.InRange(CInt(tlo.G), 250, 255)
                    Assert.InRange(CInt(tlo.B), 250, 255)
                    If format = FormatArkusza.Png Then
                        Dim pozaLinia = obraz.GetPixel(margines + 13, margines + 13)
                        Assert.Equal(kolorOczekiwany, pozaLinia.ToArgb())
                        Assert.Equal(tylkoRamka, pozaLinia.ToArgb() = obraz.GetPixel(margines + 10, margines + 13).ToArgb())
                    End If
                End Using
            End If
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub RamkaZebra_RysujeNaprzemienneSegmentyZCienkaObwodka()
        Const m As Integer = 71
        Dim arkusz As New ZakresArkusza With {.SzerokoscPx = 600, .WysokoscPx = 400, .RozmiarPikselaM = 1,
                                             .LewyEastingM = 500000, .GornyNorthingM = 600000}
        Dim parametry As New ParametrySiatkiKilometrowej With {
            .KrokMetry = 200,
            .BialyMarginesMm = 6,
            .StylRamki = StylRamkiSiatki.NaprzemiennaZebra,
            .Opisy = OpisySiatkiArkusza.Brak}
        Dim ramka As New RamkaArkusza(arkusz, parametry, m, 300)
        Using obraz As New Bitmap(arkusz.SzerokoscPx + 2 * m, arkusz.WysokoscPx + 2 * m), g = Graphics.FromImage(obraz)
            g.Clear(Color.White)
            ramka.Rysuj(g, New Rectangle(Point.Empty, obraz.Size))
            g.Flush()

            ' Środek paska zebry tuż nad górną krawędzią mapy
            Dim ySrodekPasa = m - 8
            Dim c1 = obraz.GetPixel(m + 100, ySrodekPasa)
            Dim c2 = obraz.GetPixel(m + 300, ySrodekPasa)
            Dim c3 = obraz.GetPixel(m + 500, ySrodekPasa)
            Dim maCiemnyIBialyNaprzemiennie = (c1.R < 80 AndAlso c2.R > 240 AndAlso c3.R < 80) OrElse
                                              (c1.R > 240 AndAlso c2.R < 80 AndAlso c3.R > 240)
            Assert.True(maCiemnyIBialyNaprzemiennie, "Oczekiwano naprzemiennych czarnych i białych segmentów ramki co oczko siatki.")

            ' Zewnętrzna obwódka wzdłuż białego segmentu musi mieć ciemne piksele, żeby biel nie zlewała się z tłem
            Dim xBialy = If(c1.R > 240, m + 100, m + 300)
            Dim maObwodke = Enumerable.Range(m - 25, 25).Any(Function(y) obraz.GetPixel(xBialy, y).R < 100)
            Assert.True(maObwodke, "Biały segment zebry powinien mieć cienką czarną obwódkę.")
        End Using
    End Sub

    <Fact>
    Public Sub StopkaRedakcyjna_DodajeDolnyMarginesZPodzialkaIGeoreferencja()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-stopka-").FullName
        Try
            Dim zasieg As New Zasieg(600000, 500000, 600128, 500128)
            Dim siatka As New Siatka(zasieg, 2, 64)
            Using segment As New Bitmap(64, 64), g = Graphics.FromImage(segment)
                g.Clear(Color.LightYellow)
                segment.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using

            Dim plik = Path.Combine(folder, "arkusz.png")
            Dim parametry As New ParametrySiatkiKilometrowej With {
                .BialyMarginesMm = 6,
                .KrokMetry = 50,
                .StopkaRedakcyjna = True,
                .TytulStopki = "Arkusz testowy"}
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = UkladWspolrzednych.PL1992, .Rodzaj = RodzajEksportu.GeoTiff, .FormatArkusza = FormatArkusza.Png,
                .Plik = plik, .Georeferencja = New OpcjeGeoreferencji With {.WorldFile = True},
                .SiatkaKilometrowa = parametry}

            EksportMapy.EksportujBezpiecznie(zadanie, Nothing, CancellationToken.None)

            Dim margines = RamkaArkusza.MarginesPiksele(6)
            Dim marginesDol = RamkaArkusza.MarginesDolnyPiksele(parametry)
            Assert.True(marginesDol > margines)

            Using obraz As New Bitmap(plik)
                Assert.Equal(64 + 2 * margines, obraz.Width)
                Assert.Equal(64 + margines + marginesDol, obraz.Height)
                ' W pasie stopki (poniżej dolnego marginesu ramki) powinna znaleźć się zawartość redakcyjna (linia, podziałka, napisy)
                Dim yStartStopki = 64 + margines
                Dim maStopke = Enumerable.Range(yStartStopki, marginesDol - margines).Any(Function(y) _
                    Enumerable.Range(margines, 64).Any(Function(x) obraz.GetPixel(x, y).R < 230))
                Assert.True(maStopke, "Stopka redakcyjna nie została narysowana w dolnym marginesie.")
            End Using

            Dim worldFile = Path.ChangeExtension(plik, ".pngw")
            Dim geo = File.ReadAllLines(worldFile).Select(Function(s) Double.Parse(s, CultureInfo.InvariantCulture)).ToArray()
            Assert.Equal(500001.0, geo(4) + margines * geo(0), 8)
            Assert.Equal(600127.0, geo(5) + margines * geo(3), 8)
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub
End Class

Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.IO.Compression
Imports System.Threading
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class SiatkaHeksagonalnaTesty
    <Theory>
    <InlineData(False)>
    <InlineData(True)>
    Public Sub SzescSasiadowMaTenSamRozstawIOkresloneWspolneBoki(wierzcholekUGory As Boolean)
        Dim siatka As New SiatkaHeksagonalna(New PunktXY(487000, 637000), 500, wierzcholekUGory)
        For Each indeks In {0, -1, 100}
            Dim srodek = siatka.Srodek(indeks, indeks)
            Dim sasiedzi As New List(Of PunktXY)
            For w = indeks - 1 To indeks + 1
                For k = indeks - 1 To indeks + 1
                    Dim p = siatka.Srodek(k, w)
                    Dim odleglosc = Math.Sqrt((p.X - srodek.X) ^ 2 + (p.Y - srodek.Y) ^ 2)
                    If Math.Abs(odleglosc - 500) < 0.000001 Then sasiedzi.Add(p)
                Next
            Next
            Assert.Equal(6, sasiedzi.Count)
            For Each p In sasiedzi
                Dim wspolne = Enumerable.Range(0, 6).Select(Function(i) siatka.Naroznik(srodek, i)).
                    Count(Function(a) Enumerable.Range(0, 6).Select(Function(i) siatka.Naroznik(p, i)).
                                      Any(Function(b) Math.Abs(a.X - b.X) < 0.000001 AndAlso Math.Abs(a.Y - b.Y) < 0.000001))
                Assert.Equal(2, wspolne)
            Next
        Next
    End Sub

    <Fact>
    Public Sub ZmianaKadruZachowujeEtykieteIOdleglePolaMajaRozneNumery()
        Dim siatka As New SiatkaHeksagonalna(New PunktXY(487000, 637000), 500, False)
        Dim punkt = siatka.Srodek(100, 101)
        For Each margines In {1, 1000}
            Dim zakres = siatka.ZakresIndeksow(New Zasieg(punkt.X - margines, punkt.Y - margines,
                                                       punkt.X + margines, punkt.Y + margines))
            Assert.InRange(100, zakres.Lewa, zakres.Prawa)
            Assert.InRange(101, zakres.Gora, zakres.Dol)
        Next
        Assert.Equal("01-01", SiatkaHeksagonalna.Etykieta(0, 0))
        Assert.Equal("101-102", SiatkaHeksagonalna.Etykieta(100, 101))
        Assert.NotEqual(SiatkaHeksagonalna.Etykieta(100, 1), SiatkaHeksagonalna.Etykieta(0, 1001))
    End Sub

    <Theory>
    <InlineData(TrybMieszania.Zwykly, 200, 50, 160)>
    <InlineData(TrybMieszania.Mnozenie, 78, 24, 88)>
    <InlineData(TrybMieszania.Ciemniej, 100, 50, 140)>
    <InlineData(TrybMieszania.Jasniej, 200, 120, 160)>
    Public Sub MieszanieNakladkiZachowujeTloIStosujeTrybDoLinii(tryb As TrybMieszania, r As Integer, g As Integer, b As Integer)
        Using mapa As New Bitmap(32, 20)
            Dim tlo = Color.FromArgb(100, 120, 140)
            Using grafika = Graphics.FromImage(mapa)
                grafika.Clear(tlo)
            End Using
            Using pedzel As New SolidBrush(Color.FromArgb(200, 50, 160))
                RendererNakladekWydruku.NalozZTrybem(mapa, tryb,
                    Sub(grafika, pas) grafika.FillRectangle(pedzel, 4, 4, 24, 12))
            End Using
            Dim wynik = mapa.GetPixel(16, 10)
            Assert.InRange(CInt(wynik.R), r - 1, r + 1)
            Assert.InRange(CInt(wynik.G), g - 1, g + 1)
            Assert.InRange(CInt(wynik.B), b - 1, b + 1)
            Assert.Equal(tlo.ToArgb(), mapa.GetPixel(0, 0).ToArgb())
        End Using
    End Sub

    <Fact>
    Public Sub MieszanieZachowujePolozenieLiniiPoPrzejsciuDoNastepnegoPasa()
        Using mapa As New Bitmap(4096, 520)
            Using g = Graphics.FromImage(mapa)
                g.Clear(Color.Gray)
            End Using
            RendererNakladekWydruku.NalozZTrybem(mapa, TrybMieszania.Jasniej,
                Sub(g, pas)
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None
                    g.FillRectangle(Brushes.White, 20, 510, 4, 4)
                End Sub)
            For y = 510 To 513
                Assert.Equal(Color.White.ToArgb(), mapa.GetPixel(22, y).ToArgb())
            Next
            Assert.Equal(Color.Gray.ToArgb(), mapa.GetPixel(22, 514).ToArgb())
        End Using
    End Sub

    <Theory>
    <InlineData(False)>
    <InlineData(True)>
    Public Sub EksportArkuszaRysujeHeksyNaObuPasach(korekta As Boolean)
        Dim folder = Directory.CreateTempSubdirectory("mapotero-heksy-").FullName
        Try
            Dim zasieg As New Zasieg(487000, 637000, 487128, 637064)
            Dim uklad = UkladWspolrzednych.PL1992
            Dim siatka As New Siatka(zasieg, 1, 64)
            Using segment As New Bitmap(64, 64), g = Graphics.FromImage(segment)
                g.Clear(Color.White)
                segment.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
                segment.Save(Path.Combine(folder, "_02_01.png"), ImageFormat.Png)
            End Using
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = uklad, .Rodzaj = RodzajEksportu.GeoTiff, .FormatArkusza = FormatArkusza.Png,
                .KorekcjaMip = New OpcjeKorekcjiMip With {.Wlaczona = korekta},
                .Plik = Path.Combine(folder, "arkusz.png"),
                .SiatkaHeksagonalna = New NakladkaHeksagonalna(uklad,
                    New SiatkaHeksagonalna(New PunktXY(487100, 637026), 32, False), True, Color.DarkRed, 75, 2.5F, TrybMieszania.Mnozenie)}
            EksportMapy.EksportujBezpiecznie(zadanie, Nothing, CancellationToken.None)
            Using zapis As New Bitmap(zadanie.Plik)
                Assert.Equal(64, zapis.Width)
                Assert.Equal(128, zapis.Height)
                For Each y In {28, 60, 63, 64, 92}
                    Dim pikseleLinii = Enumerable.Range(1, zapis.Width - 2).Select(Function(x) zapis.GetPixel(x, y)).
                        Count(Function(kolor) kolor.R - kolor.G > 40)
                    Assert.True(pikseleLinii >= 3, $"Brak czerwonej linii siatki o zadanej grubości w wierszu {y}.")
                Next
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub ZblizenieWybieraPobranySegmentPrzyPustymSrodku()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-heksy-probka-").FullName
        Try
            Dim zasieg As New Zasieg(400000, 500000, 403000, 503000)
            Dim siatka As New Siatka(zasieg, 10, 100)
            Dim uklad = UkladWspolrzednych.PL1992
            Using mapa As New Bitmap(100, 100), g = Graphics.FromImage(mapa)
                g.Clear(Color.SeaGreen)
                mapa.Save(Path.Combine(folder, "_01_03.png"), ImageFormat.Png)
            End Using
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka), .Uklad = uklad}
            Dim srodek = AtlasPdf.SrodekProbkiSiatki(zadanie, uklad, zasieg)
            Dim oczekiwany = siatka.Segment(1, 3).Srodek
            Assert.Equal(oczekiwany.X, srodek.X)
            Assert.Equal(oczekiwany.Y, srodek.Y)
            Using probka = AtlasPdf.ProbkaPodkladu(zadanie, New Zasieg(srodek.X - 100, srodek.Y - 100, srodek.X + 100, srodek.Y + 100),
                                                  uklad, 40, 40)
                Assert.NotNull(probka)
                Assert.Equal(Color.SeaGreen.ToArgb(), probka.GetPixel(20, 20).ToArgb())
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub PodgladSiatkiKorzystaZPodkladuAtlasuPrzedPobraniemSegmentow()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-heksy-atlas-probka-").FullName
        Try
            Dim zasieg As New Zasieg(400000, 500000, 401000, 501000)
            Dim uklad = UkladWspolrzednych.PL1992
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", New Siatka(zasieg, 10, 100)),
                .Uklad = uklad}
            Assert.Null(AtlasPdf.ProbkaPodkladu(zadanie, zasieg, uklad, 40, 40))
            Using podklad As New Bitmap(100, 100), g = Graphics.FromImage(podklad)
                g.Clear(Color.CornflowerBlue)
                Using probka = AtlasPdf.ProbkaPodkladu(zadanie, zasieg, uklad, 40, 40, (podklad, zasieg, uklad))
                    Assert.NotNull(probka)
                    Assert.Equal(Color.CornflowerBlue.ToArgb(), probka.GetPixel(20, 20).ToArgb())
                End Using
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub PodgladAtlasuRysujeHeksyNaArkuszuAleNieNaSkorowidzu()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-heksy-atlas-").FullName
        Try
            Dim zasieg As New Zasieg(400000, 500000, 402500, 502500)
            Dim siatka As New Siatka(New Zasieg(397250, 497250, 405250, 505250), 80, 100)
            Using mapa As New Bitmap(100, 100), g = Graphics.FromImage(mapa)
                g.Clear(Color.White)
                mapa.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim uklad = UkladWspolrzednych.PL1992
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder & Path.DirectorySeparatorChar, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = uklad}
            Dim plan As New PlanAtlasu(210, 297, 25000, zasieg)
            Using zwykly = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 1),
                  zwyklySkorowidz = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 0)
                zadanie.SiatkaHeksagonalna = New NakladkaHeksagonalna(uklad, New SiatkaHeksagonalna(zasieg.LewyGorny, 500, False), True,
                                                                   Color.FromArgb(35, 35, 35), 75, tryb:=TrybMieszania.Mnozenie)
                Using heksy = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 1),
                      skorowidz = AtlasPdf.Podglad(zadanie, plan, uklad, Nothing, 0)
                    Dim y = heksy.Height \ 2
                    Assert.True(Enumerable.Range(30, heksy.Width - 60).
                        Any(Function(x) heksy.GetPixel(x, y).R < zwykly.GetPixel(x, y).R))
                    Assert.True(Enumerable.Range(0, skorowidz.Width).
                        All(Function(x) skorowidz.GetPixel(x, y) = zwyklySkorowidz.GetPixel(x, y)))
                    Dim pliki = AtlasPdf.ZapiszObrazy(folder, "atlas", FormatZapisuAtlasu.Png, zadanie, plan, uklad,
                                                      Nothing, Nothing, CancellationToken.None, dpi:=90)
                    Using zapis As New Bitmap(Assert.Single(pliki))
                        Assert.Equal(heksy.Size, zapis.Size)
                        Assert.True(Enumerable.Range(0, zapis.Width).
                            All(Function(x) heksy.GetPixel(x, y) = zapis.GetPixel(x, y)))
                    End Using
                End Using
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Theory>
    <InlineData(TrybMieszania.Mnozenie, 40, 40, 40, True)>
    <InlineData(TrybMieszania.Jasniej, 245, 245, 245, False)>
    Public Sub NumeryHeksowPozostajaCzytelnePrzyMnozeniuIJasniej(tryb As TrybMieszania, r As Integer, g As Integer, b As Integer, jasnaLinia As Boolean)
        Dim uklad = UkladWspolrzednych.PL1992
        Dim zasieg As New Zasieg(487000, 637000, 487200, 637200)
        Dim kolor = If(jasnaLinia, Color.White, Color.FromArgb(20, 20, 20))
        Dim nakladka As New NakladkaHeksagonalna(uklad, New SiatkaHeksagonalna(New PunktXY(487100, 637100), 120, False),
                                                True, kolor, 80, 1.5F, tryb)
        Using bmp As New Bitmap(200, 200)
            Using gr = Graphics.FromImage(bmp)
                gr.Clear(Color.FromArgb(r, g, b))
            End Using
            nakladka.Naloz(bmp, uklad,
                           Function(p) New PointF(CSng(p.Y - zasieg.YLewy), CSng(zasieg.XGora - p.X)),
                           Function(x, y) New PunktXY(zasieg.XGora - y, zasieg.YLewy + x))
            ' Środek etykiety pola (0,0) leży w (100, 100 - 120*0.28) = (100, 66)
            Dim wOkolicy As New List(Of Color)
            For dy = 56 To 76
                For dx = 75 To 125
                    wOkolicy.Add(bmp.GetPixel(dx, dy))
                Next
            Next
            If jasnaLinia Then
                Assert.True(wOkolicy.Any(Function(c) c.R > 200 AndAlso c.G > 200 AndAlso c.B > 200), "Jasny numer zniknął na ciemnym tle w trybie Mnożenie.")
            Else
                Assert.True(wOkolicy.Any(Function(c) c.R < 80 AndAlso c.G < 80 AndAlso c.B < 80), "Ciemny numer zniknął na jasnym tle w trybie Jaśniej.")
            End If
        End Using
    End Sub

    <Fact>
    Public Sub DlaUkladu_PrzeliczaKotwicePrzyUkladzieZgodnymZMapa()
        Dim kotwica = New PunktXY(487000, 637000)
        Dim oryginal As New NakladkaHeksagonalna(UkladWspolrzednych.PL1992, New SiatkaHeksagonalna(kotwica, 500, False),
                                                True, Color.Black, 60, ukladZgodnyZMapa:=True)
        Dim wUtm = oryginal.DlaUkladu(UkladWspolrzednych.Utm34N)
        Assert.Equal(32634, wUtm.Uklad.Epsg)
        Dim oczekiwana = UkladWspolrzednych.PL1992.PrzeliczDo(UkladWspolrzednych.Utm34N, kotwica)
        Assert.Equal(oczekiwana.X, wUtm.Siatka.Poczatkowy.X, 4)
        Assert.Equal(oczekiwana.Y, wUtm.Siatka.Poczatkowy.Y, 4)

        Dim staly As New NakladkaHeksagonalna(UkladWspolrzednych.PL1992, New SiatkaHeksagonalna(kotwica, 500, False),
                                             True, Color.Black, 60, ukladZgodnyZMapa:=False)
        Assert.Same(staly, staly.DlaUkladu(UkladWspolrzednych.Utm34N))
    End Sub

    <Fact>
    Public Sub EksportKmz_NakladaSiatkeHeksagonalna()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-kmz-heksy-").FullName
        Try
            Dim zasieg As New Zasieg(487000, 637000, 487200, 637200)
            Dim siatka As New Siatka(zasieg, 2, 100)
            Using seg As New Bitmap(100, 100), g = Graphics.FromImage(seg)
                g.Clear(Color.White)
                seg.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim plikKmz = Path.Combine(folder, "heksy.kmz")
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = UkladWspolrzednych.PL1992, .Rodzaj = RodzajEksportu.Kmz, .KaflePng = True, .Nakladka = True,
                .Plik = plikKmz,
                .SiatkaHeksagonalna = New NakladkaHeksagonalna(UkladWspolrzednych.PL1992,
                    New SiatkaHeksagonalna(New PunktXY(487100, 637100), 80, False), False, Color.DarkGreen, 90, 2.0F)}
            EksportMapy.EksportujBezpiecznie(zadanie, Nothing, CancellationToken.None)
            Assert.True(File.Exists(plikKmz))
            Using arch = ZipFile.OpenRead(plikKmz)
                Dim kafelWpis = arch.Entries.First(Function(e) e.FullName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                Using s = kafelWpis.Open(), kafel As New Bitmap(s)
                    Dim maLinie = Enumerable.Range(0, kafel.Width).Any(Function(x) kafel.GetPixel(x, kafel.Height \ 2).R < 150)
                    Assert.True(maLinie)
                End Using
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub SkalaNumerow_NieZmieniaGrubosciLiniiSiatkiHeksagonalnej()
        Dim uklad = UkladWspolrzednych.PL1992
        Dim zasieg As New Zasieg(487000, 637000, 487200, 637200)
        Dim nakladkaBezNumerow As New NakladkaHeksagonalna(uklad, New SiatkaHeksagonalna(New PunktXY(487100, 637100), 100, False),
                                                           False, Color.DarkRed, 100, 2.0F)
        Dim zliczone1 = PoliczCzerwonePiksele(nakladkaBezNumerow, uklad, zasieg, skalaNumerow:=1.0F)
        Dim zliczone3 = PoliczCzerwonePiksele(nakladkaBezNumerow, uklad, zasieg, skalaNumerow:=3.0F)
        Assert.True(zliczone1 > 0)
        Assert.Equal(zliczone1, zliczone3)

        Dim zNumerami As New NakladkaHeksagonalna(uklad, New SiatkaHeksagonalna(New PunktXY(487100, 637100), 200, False),
                                                  True, Color.DarkRed, 100, 2.0F)
        Using bmp As New Bitmap(600, 600)
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.White)
            End Using
            zNumerami.Naloz(bmp, uklad,
                            Function(p) New PointF(CSng((p.Y - zasieg.YLewy) * 3), CSng((zasieg.XGora - p.X) * 3)),
                            Function(x, y) New PunktXY(zasieg.XGora - y / 3.0, zasieg.YLewy + x / 3.0),
                            skalaStylu:=1.0F, skalaNumerow:=2.0F)
            Dim srodekPikseli = Enumerable.Range(100, 80).Any(Function(y) Enumerable.Range(240, 120).
                Any(Function(x) bmp.GetPixel(x, y).R < 80 AndAlso bmp.GetPixel(x, y).G < 80))
            Assert.True(srodekPikseli)
        End Using
    End Sub

    Private Shared Function PoliczCzerwonePiksele(nakladka As NakladkaHeksagonalna, uklad As UkladWspolrzednych,
                                                 zasieg As Zasieg, skalaNumerow As Single) As Integer
        Using bmp As New Bitmap(200, 200)
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.White)
            End Using
            nakladka.Naloz(bmp, uklad,
                           Function(p) New PointF(CSng(p.Y - zasieg.YLewy), CSng(zasieg.XGora - p.X)),
                           Function(x, y) New PunktXY(zasieg.XGora - y, zasieg.YLewy + x),
                           skalaStylu:=1.0F, skalaNumerow:=skalaNumerow)
            Dim suma = 0
            For y = 0 To bmp.Height - 1
                For x = 0 To bmp.Width - 1
                    Dim c = bmp.GetPixel(x, y)
                    If c.R > 80 AndAlso c.G < 80 Then suma += 1
                Next
            Next
            Return suma
        End Using
    End Function
End Class

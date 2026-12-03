Option Strict On
Option Explicit On

Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.IO.Compression
Imports System.Threading
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class NakladkaWydrukuTesty

    <Theory>
    <InlineData(False)>
    <InlineData(True)>
    Public Sub SladWydruku_CzytaGxTrackTakzeZKmz(kmz As Boolean)
        Dim plik = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") & If(kmz, ".kmz", ".kml"))
        Dim kml = "<kml xmlns='http://www.opengis.net/kml/2.2' xmlns:gx='http://www.google.com/kml/ext/2.2'>" &
                  "<Placemark><gx:Track><gx:coord>20 51 3</gx:coord><gx:coord>21 52 6</gx:coord></gx:Track></Placemark></kml>"
        Try
            If kmz Then
                Using zip = ZipFile.Open(plik, ZipArchiveMode.Create),
                      zapis As New StreamWriter(zip.CreateEntry("doc.kml").Open())
                    zapis.Write(kml)
                End Using
            Else
                File.WriteAllText(plik, kml)
            End If
            Assert.Equal({(20.0, 51.0), (21.0, 52.0)}, Assert.Single(RendererNakladekWydruku.WczytajSegmentySladu(plik)))
        Finally
            File.Delete(plik)
        End Try
    End Sub

    <Fact>
    Public Sub DobierzKrokSiatki_DlaRoznychSzerokosci_ZwracaSensownyKrok()
        ' Arkusz 8000m szerokości: docelowy = 8000 / 8 = 1000m -> krok 1000
        Dim arkusz1 As New ZakresArkusza() With {
            .SzerokoscPx = 4000,
            .WysokoscPx = 3000,
            .RozmiarPikselaM = 2.0,
            .LewyEastingM = 500000.0,
            .GornyNorthingM = 600000.0
        }
        Assert.Equal(1000, RendererNakladekWydruku.DobierzKrokSiatki(arkusz1))

        ' Arkusz 2000m szerokości: docelowy = 2000 / 8 = 250m -> krok 250
        Dim arkusz2 As New ZakresArkusza() With {
            .SzerokoscPx = 2000,
            .WysokoscPx = 2000,
            .RozmiarPikselaM = 1.0,
            .LewyEastingM = 500000.0,
            .GornyNorthingM = 600000.0
        }
        Assert.Equal(250, RendererNakladekWydruku.DobierzKrokSiatki(arkusz2))

        ' Arkusz 50 000m szerokości: docelowy = 50 000 / 8 = 6250m -> krok 10000
        Dim arkusz3 As New ZakresArkusza() With {
            .SzerokoscPx = 5000,
            .WysokoscPx = 5000,
            .RozmiarPikselaM = 10.0,
            .LewyEastingM = 500000.0,
            .GornyNorthingM = 600000.0
        }
        Assert.Equal(10000, RendererNakladekWydruku.DobierzKrokSiatki(arkusz3))
    End Sub

    <Theory>
    <InlineData(500000.0, 1000, False, "500")>
    <InlineData(500500.0, 500, False, "500.5")>
    <InlineData(500000.0, 1000, True, "500 000")>
    <InlineData(450.0, 100, False, "450 m")>
    Public Sub FormatujEtykieteWspolrzednej_FormatyZgodneZTypem(wartosc As Double, krok As Integer, pelneMetry As Boolean, oczekiwany As String)
        Dim wynik As String = RendererNakladekWydruku.FormatujEtykieteWspolrzednej(wartosc, krok, pelneMetry)
        Assert.Equal(oczekiwany, wynik)
    End Sub

    <Fact>
    Public Sub ZakresArkusza_MetryNaPiksel_PrzeliczaNiezaleznieOdRozdzielczosci()
        Dim arkusz As New ZakresArkusza() With {
            .SzerokoscPx = 1000,
            .WysokoscPx = 800,
            .RozmiarPikselaM = 2.0,
            .LewyEastingM = 200000.0,
            .GornyNorthingM = 400000.0
        }

        ' Lewy górny róg
        Dim pLG = arkusz.MetryNaPiksel(200000.0, 400000.0)
        Assert.Equal(0.0F, pLG.X)
        Assert.Equal(0.0F, pLG.Y)

        ' Prawy dolny róg: Easting = 200000 + 1000 * 2 = 202000, Northing = 400000 - 800 * 2 = 398400
        Dim pPD = arkusz.MetryNaPiksel(202000.0, 398400.0)
        Assert.Equal(1000.0F, pPD.X)
        Assert.Equal(800.0F, pPD.Y)
    End Sub

    <Fact>
    Public Sub WczytajSegmentySladu_Gpx_ZwracaSegmentyIZnaczniki()
        Dim tempGpx As String = Path.Combine(Path.GetTempPath(), "test_" & Guid.NewGuid().ToString("N") & ".gpx")
        Try
            Dim xml As String = "<?xml version=""1.0"" encoding=""UTF-8""?>" & vbCrLf &
                "<gpx version=""1.1"" creator=""Test"">" & vbCrLf &
                "  <trk><trkseg>" & vbCrLf &
                "    <trkpt lat=""52.1"" lon=""21.0""></trkpt>" & vbCrLf &
                "    <trkpt lat=""52.2"" lon=""21.1""></trkpt>" & vbCrLf &
                "  </trkseg></trk>" & vbCrLf &
                "</gpx>"
            File.WriteAllText(tempGpx, xml)

            Dim segmenty = RendererNakladekWydruku.WczytajSegmentySladu(tempGpx)
            Assert.Single(segmenty)
            Dim punkty = segmenty(0)
            Assert.Equal(2, punkty.Count)
            Assert.Equal(21.0, punkty(0).Lon)
            Assert.Equal(52.1, punkty(0).Lat)
            Assert.Equal(21.1, punkty(1).Lon)
            Assert.Equal(52.2, punkty(1).Lat)
        Finally
            If File.Exists(tempGpx) Then File.Delete(tempGpx)
        End Try
    End Sub

    <Fact>
    Public Sub WczytajSegmentySladu_Kml_ZwracaSegmenty()
        Dim tempKml As String = Path.Combine(Path.GetTempPath(), "test_" & Guid.NewGuid().ToString("N") & ".kml")
        Try
            Dim xml As String = "<?xml version=""1.0"" encoding=""UTF-8""?>" & vbCrLf &
                "<kml xmlns=""http://www.opengis.net/kml/2.2"">" & vbCrLf &
                "  <Placemark>" & vbCrLf &
                "    <LineString>" & vbCrLf &
                "      <coordinates>19.1,51.1,0 19.2,51.2,0</coordinates>" & vbCrLf &
                "    </LineString>" & vbCrLf &
                "  </Placemark>" & vbCrLf &
                "</kml>"
            File.WriteAllText(tempKml, xml)

            Dim segmenty = RendererNakladekWydruku.WczytajSegmentySladu(tempKml)
            Assert.Single(segmenty)
            Dim punkty = segmenty(0)
            Assert.Equal(2, punkty.Count)
            Assert.Equal(19.1, punkty(0).Lon)
            Assert.Equal(51.1, punkty(0).Lat)
        Finally
            If File.Exists(tempKml) Then File.Delete(tempKml)
        End Try
    End Sub

    <Fact>
    Public Sub RysujSiatkeKilometrowa_NaBitmapie_NieRzucaWyjatkow()
        Using bmp As New Bitmap(500, 500)
            Using g = Graphics.FromImage(bmp)
                Dim arkusz As New ZakresArkusza() With {
                    .SzerokoscPx = 500,
                    .WysokoscPx = 500,
                    .RozmiarPikselaM = 2.0,
                    .LewyEastingM = 500000.0,
                    .GornyNorthingM = 600000.0
                }
                Dim parametry As New ParametrySiatkiKilometrowej() With {
                    .KrokMetry = 200
                }

                RendererNakladekWydruku.RysujSiatkeKilometrowa(g, arkusz, parametry, offsetPasaY:=0)
            End Using
        End Using
    End Sub

    <Fact>
    Public Sub OpisRamkiZachowujeDokladnoscKroku250Metrow()
        Assert.Equal("E 500.25 km", RendererNakladekWydruku.FormatujOpisRamki(500250, True, False))
        Assert.Equal("N 600 250 m", RendererNakladekWydruku.FormatujOpisRamki(600250, False, True))
    End Sub

    <Theory>
    <InlineData(OpisySiatkiArkusza.GoraILewa, True, False)>
    <InlineData(OpisySiatkiArkusza.WszystkieKrawedzie, True, True)>
    <InlineData(OpisySiatkiArkusza.Brak, False, False)>
    Public Sub OpisySiatkiPozostajaNaWybranychKrawedziach(tryb As OpisySiatkiArkusza, goraLewo As Boolean, dolPrawo As Boolean)
        Using obraz As New Bitmap(320, 320), g = Graphics.FromImage(obraz)
            Dim arkusz As New ZakresArkusza With {.SzerokoscPx = 320, .WysokoscPx = 320, .RozmiarPikselaM = 1,
                                                   .LewyEastingM = 500000, .GornyNorthingM = 600000}
            Dim ustawienia As New ParametrySiatkiKilometrowej With {.KrokMetry = 100, .KolorLinii = Color.Transparent, .Opisy = tryb}
            RendererNakladekWydruku.RysujSiatkeKilometrowa(g, arkusz, ustawienia)
            g.Flush()
            Assert.Equal(goraLewo, MaAtrament(obraz, New Rectangle(70, 0, 180, 40)))
            Assert.Equal(goraLewo, MaAtrament(obraz, New Rectangle(0, 70, 90, 180)))
            Assert.Equal(dolPrawo, MaAtrament(obraz, New Rectangle(100, 280, 140, 40)))
            Assert.Equal(dolPrawo, MaAtrament(obraz, New Rectangle(230, 70, 90, 180)))
            Assert.False(MaAtrament(obraz, New Rectangle(100, 50, 120, 220)))
        End Using
    End Sub

    Private Shared Function MaAtrament(obraz As Bitmap, obszar As Rectangle) As Boolean
        For y = obszar.Top To obszar.Bottom - 1
            For x = obszar.Left To obszar.Right - 1
                If obraz.GetPixel(x, y).A > 0 Then Return True
            Next
        Next
        Return False
    End Function

    <Fact>
    Public Sub ZakresArkusza_NiesymetrycznyPiksel_ZachowujeGeometrie()
        Dim arkusz As New ZakresArkusza() With {
            .SzerokoscPx = 1000,
            .WysokoscPx = 500,
            .RozmiarPikselaXM = 2.0,
            .RozmiarPikselaYM = 4.0,
            .LewyEastingM = 200000.0,
            .GornyNorthingM = 400000.0
        }

        Dim pPD = arkusz.MetryNaPiksel(202000.0, 398000.0)
        Assert.Equal(1000.0F, pPD.X)
        Assert.Equal(500.0F, pPD.Y)
    End Sub

    <Fact>
    Public Sub RysujSiatkeKilometrowa_TransformacjaSiatki_DzialaPoprawnie()
        Using bmp As New Bitmap(600, 600)
            Using g = Graphics.FromImage(bmp)
                Dim arkusz As New ZakresArkusza() With {
                    .SzerokoscPx = 600,
                    .WysokoscPx = 600,
                    .RozmiarPikselaXM = 2.0,
                    .RozmiarPikselaYM = 2.0,
                    .LewyEastingM = 500000.0,
                    .GornyNorthingM = 600000.0
                }
                Dim parametry As New ParametrySiatkiKilometrowej() With {
                    .UkladSiatki = UkladSiatkiWydruku.Utm34N,
                    .KrokMetry = 500
                }

                ' Transformacja np. z przesunięciem
                Dim transformacja As Func(Of Double, Double, (E As Double, N As Double)) =
                    Function(e, n) (e + 100.0, n + 200.0)
                Dim zakres = Tuple.Create(499000.0, 502000.0, 599000.0, 602000.0)

                RendererNakladekWydruku.RysujSiatkeKilometrowa(g, arkusz, parametry, offsetPasaY:=0, przeliczZUkSiatkiNaArkusz:=transformacja, zakresMetrowySiatki:=zakres)
            End Using
        End Using
    End Sub

    <Fact>
    Public Sub SiatkaKilometrowa_RozwiazUklad_ObslugujeTrybyAuto()
        Dim szczecin As New PunktGeo(53.4, 14.6)
        Assert.Equal(2176, SiatkaKilometrowa.RozwiazUklad(SiatkaKilometrowa.KodPl2000Auto, UkladWspolrzednych.PL1992, szczecin).Epsg)
        Assert.Equal(32633, SiatkaKilometrowa.RozwiazUklad(SiatkaKilometrowa.KodUtmAuto, UkladWspolrzednych.PL1992, szczecin).Epsg)
        Dim bieszczady As New PunktGeo(49.1, 22.7)
        Assert.Equal(2179, SiatkaKilometrowa.RozwiazUklad(SiatkaKilometrowa.KodPl2000Auto, UkladWspolrzednych.PL1992, bieszczady).Epsg)
        Assert.Equal(32634, SiatkaKilometrowa.RozwiazUklad(SiatkaKilometrowa.KodUtmAuto, UkladWspolrzednych.PL1992, bieszczady).Epsg)
    End Sub

    <Fact>
    Public Sub SiatkaKilometrowa_OgraniczGestoscKroku_ChroniPrzedZbytGestaSiatka()
        Dim krok = SiatkaKilometrowa.OgraniczGestoscKroku(50, 20000)
        Assert.True(krok > 50)
        Assert.True(20000.0 / krok <= SiatkaKilometrowa.MaksLiniiNaOs)
        Assert.Equal(500, SiatkaKilometrowa.OgraniczGestoscKroku(500, 10000))
    End Sub

    <Fact>
    Public Sub DpiOpisowArkusza_SkalujeMiedzy96A300()
        Assert.Equal(96.0, RendererNakladekWydruku.DpiOpisowArkusza(320, 320))
        Assert.Equal(300.0, RendererNakladekWydruku.DpiOpisowArkusza(4000, 3000))
        Assert.InRange(RendererNakladekWydruku.DpiOpisowArkusza(900, 900), 149.0, 151.0)
    End Sub

    <Fact>
    Public Sub EksportGeoTiff_TylkoRamkaBezMarginesu_DodajeDomyslnyMargines()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-ramka-domyslna-").FullName
        Try
            Dim zasieg As New Zasieg(600000, 500000, 600064, 500064)
            Dim siatka As New Siatka(zasieg, 1, 64)
            Using seg As New Bitmap(64, 64), g = Graphics.FromImage(seg)
                g.Clear(Color.White)
                seg.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = UkladWspolrzednych.PL1992, .Rodzaj = RodzajEksportu.GeoTiff, .FormatArkusza = FormatArkusza.Png,
                .Plik = Path.Combine(folder, "arkusz.png"),
                .SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {.TylkoRamka = True, .BialyMarginesMm = 0, .KrokMetry = 20}}
            EksportMapy.EksportujBezpiecznie(zadanie, Nothing, CancellationToken.None)
            Using bmp As New Bitmap(zadanie.Plik)
                Assert.True(bmp.Width > 64 AndAlso bmp.Height > 64)
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub EksportTrekBuddy_IgnorujeSiatkeKilometrowa()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-tb-siatka-").FullName
        Try
            Dim zasieg As New Zasieg(600000, 500000, 600064, 500064)
            Dim siatka As New Siatka(zasieg, 1, 64)
            Using seg As New Bitmap(64, 64), g = Graphics.FromImage(seg)
                g.Clear(Color.White)
                seg.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim plikTar = Path.Combine(folder, "mapa.tar")
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = UkladWspolrzednych.PL1992, .Rodzaj = RodzajEksportu.TrekBuddy,
                .Plik = plikTar,
                .SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {
                    .KrokMetry = 20, .KolorLinii = Color.FromArgb(255, Color.Red), .GruboscLiniiPx = 3.0F}}
            EksportMapy.EksportujBezpiecznie(zadanie, Nothing, CancellationToken.None)
            Assert.True(File.Exists(plikTar))
            Using fs = File.OpenRead(plikTar), br As New BinaryReader(fs)
                ' Odczytaj bloki TAR i sprawdź pierwszy kafel JPEG, że pozostał jednolicie biały (bez czerwonych linii siatki)
                Dim znalezionoKafel = False
                While fs.Position + 512 <= fs.Length
                    Dim naglowek = br.ReadBytes(512)
                    If naglowek.All(Function(b) b = 0) Then Exit While
                    Dim nazwa = System.Text.Encoding.ASCII.GetString(naglowek, 0, 100).TrimEnd(ChrW(0))
                    Dim rozmiarOkt = System.Text.Encoding.ASCII.GetString(naglowek, 124, 12).Trim(ChrW(0), " "c)
                    Dim rozmiar = If(rozmiarOkt = "", 0, Convert.ToInt32(rozmiarOkt, 8))
                    Dim dane = br.ReadBytes(rozmiar)
                    Dim dopelnienie = (512 - (rozmiar Mod 512)) Mod 512
                    If dopelnienie > 0 Then fs.Seek(dopelnienie, SeekOrigin.Current)
                    If nazwa.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) Then
                        znalezionoKafel = True
                        Using ms As New MemoryStream(dane), kafel As New Bitmap(ms)
                            Assert.Equal(MapaTrekBuddy.BokSegmentu, kafel.Width)
                            For x = 0 To 63
                                Assert.True(kafel.GetPixel(x, 32).G > 240)
                            Next
                        End Using
                    End If
                End While
                Assert.True(znalezionoKafel)
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub EksportKmz_NakladaSiatkeKilometrowaBezMarginesuIOpisow()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-kmz-km-").FullName
        Try
            Dim zasieg As New Zasieg(487000, 637000, 487200, 637200)
            Dim siatka As New Siatka(zasieg, 2, 100)
            Using seg As New Bitmap(100, 100), g = Graphics.FromImage(seg)
                g.Clear(Color.White)
                seg.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim plikKmz = Path.Combine(folder, "mapa.kmz")
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = UkladWspolrzednych.PL1992, .Rodzaj = RodzajEksportu.KmzGarmin, .KaflePng = True, .Nakladka = True,
                .Plik = plikKmz,
                .SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {
                    .UkladSiatki = UkladSiatkiWydruku.Puwg1992, .KrokMetry = 100,
                    .TylkoRamka = True, .BialyMarginesMm = 10, .Opisy = OpisySiatkiArkusza.WszystkieKrawedzie,
                    .KolorLinii = Color.FromArgb(255, Color.DarkBlue), .GruboscLiniiPx = 2.0F}}
            EksportMapy.EksportujBezpiecznie(zadanie, Nothing, CancellationToken.None)
            Assert.True(File.Exists(plikKmz))
            Using arch = ZipFile.OpenRead(plikKmz)
                Dim kafelWpis = arch.Entries.First(Function(e) e.FullName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                Using s = kafelWpis.Open(), kafel As New Bitmap(s)
                    Dim maLinie = Enumerable.Range(0, kafel.Width).Any(Function(x) kafel.GetPixel(x, kafel.Height \ 2).R < 100)
                    Assert.True(maLinie)
                End Using
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub SiatkaKilometrowa_GeograficznaIPodzialka_DzialajaPoprawnie()
        Assert.True(SiatkaKilometrowa.CzyGeograficzny(SiatkaKilometrowa.KodWgs84))
        Assert.False(SiatkaKilometrowa.CzyGeograficzny(2180))
        Assert.Equal(4326, SiatkaKilometrowa.RozwiazUklad(SiatkaKilometrowa.KodWgs84, UkladWspolrzednych.PL1992, New PunktGeo(52.0, 19.0)).Epsg)
        Assert.Equal("WGS84", SiatkaKilometrowa.SkrotUkladu(SiatkaKilometrowa.KodWgs84))

        Assert.Equal("30″", SiatkaKilometrowa.FormatujKrokKatowy(30))
        Assert.Equal("5′", SiatkaKilometrowa.FormatujKrokKatowy(300))
        Assert.Equal("1°", SiatkaKilometrowa.FormatujKrokKatowy(3600))
        Assert.Equal("52°30′N", SiatkaKilometrowa.FormatujWspolrzednaGeo(52.5, False))
        Assert.Equal("17°15′00″E", SiatkaKilometrowa.FormatujWspolrzednaGeo(17.25, True, True))

        Dim krokKat = SiatkaKilometrowa.OgraniczGestoscKrokuKatowego(15, 2.0)
        Assert.True(krokKat > 15)
        Assert.True((2.0 * 3600.0) / krokKat <= SiatkaKilometrowa.MaksLiniiNaOs)

        Assert.Equal(1000.0, SiatkaKilometrowa.DobierzPodzialkeMetry(5000.0))
        ' MT-040: odcinek podziałki najwyżej 1/4 szerokości mapy także dla map węższych niż 40 m
        Assert.Equal(5.0, SiatkaKilometrowa.DobierzPodzialkeMetry(20.0))
        Assert.Equal(1.0, SiatkaKilometrowa.DobierzPodzialkeMetry(6.0))
    End Sub

    <Fact>
    Public Sub RysujSiatkeWgs84_NaArkuszuPl1992IKmz_RysujeLinie()
        Dim zasieg As New Zasieg(487000, 637000, 490000, 640000)
        Dim parametry As New ParametrySiatkiKilometrowej With {
            .UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna,
            .KrokSekundy = 60,
            .KolorLinii = Color.FromArgb(255, Color.DarkRed),
            .GruboscLiniiPx = 2.0F,
            .Opisy = OpisySiatkiArkusza.WszystkieKrawedzie}
        Dim geom = RendererNakladekWydruku.PrzygotujSiatkeKilometrowa(UkladWspolrzednych.PL1992, zasieg, parametry)
        Assert.NotNull(geom.Przelicz)
        Assert.NotNull(geom.Zakres)

        Dim arkusz As New ZakresArkusza With {
            .SzerokoscPx = 400, .WysokoscPx = 400,
            .LewyEastingM = zasieg.YLewy, .GornyNorthingM = zasieg.XGora,
            .RozmiarPikselaXM = zasieg.Szerokosc / 400.0, .RozmiarPikselaYM = zasieg.Wysokosc / 400.0}
        Using bmp As New Bitmap(400, 400)
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.White)
            End Using
            RendererNakladekWydruku.NalozSiatkeKilometrowa(bmp, arkusz, parametry, przelicz:=geom.Przelicz, zakres:=geom.Zakres)
            Dim maCzerwonaLinie = Enumerable.Range(0, bmp.Height).Any(Function(y) Enumerable.Range(0, bmp.Width).
                Any(Function(x) bmp.GetPixel(x, y).R > 100 AndAlso bmp.GetPixel(x, y).G < 60))
            Assert.True(maCzerwonaLinie)
        End Using

        Dim folder = Directory.CreateTempSubdirectory("mapotero-kmz-wgs84-").FullName
        Try
            Dim siatka As New Siatka(zasieg, 30, 100)
            Using seg As New Bitmap(100, 100), g = Graphics.FromImage(seg)
                g.Clear(Color.White)
                seg.Save(Path.Combine(folder, "_01_01.png"), ImageFormat.Png)
            End Using
            Dim plikKmz = Path.Combine(folder, "wgs84.kmz")
            Dim zadanie As New ZadanieEksportu With {
                .Zrodlo = New ZrodloSegmentow(folder, "_", StylNumeracji.WierszKolumna, "png", siatka),
                .Uklad = UkladWspolrzednych.PL1992, .Rodzaj = RodzajEksportu.Kmz, .KaflePng = True, .Nakladka = True,
                .Plik = plikKmz,
                .SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {
                    .UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna, .KrokSekundy = 30,
                    .KolorLinii = Color.FromArgb(255, Color.DarkBlue), .GruboscLiniiPx = 2.0F}}
            EksportMapy.EksportujBezpiecznie(zadanie, Nothing, CancellationToken.None)
            Using arch = ZipFile.OpenRead(plikKmz)
                Dim kafelWpis = arch.Entries.First(Function(e) e.FullName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                Using s = kafelWpis.Open(), kafel As New Bitmap(s)
                    Dim maLinie = Enumerable.Range(0, kafel.Height).Any(Function(y) Enumerable.Range(0, kafel.Width).
                        Any(Function(x) kafel.GetPixel(x, y).B > 100 AndAlso kafel.GetPixel(x, y).R < 60))
                    Assert.True(maLinie)
                End Using
            End Using
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

End Class

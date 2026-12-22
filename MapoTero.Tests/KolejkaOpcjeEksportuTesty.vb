Option Strict On
Option Explicit On
Option Infer On

Imports System.Data.SQLite
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Text.Json
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

''' <summary>Opcje okna eksportu zapisane w zadaniu kolejki: zapis, kopia, wersje zapisu i zgodność wyniku z eksportem bez kolejki.</summary>
Public Class KolejkaOpcjeEksportuTesty

    Private Const Wierszy As Integer = 2
    Private Const Kolumn As Integer = 6
    Private Const Bok As Integer = 256

#Region "Pomocnicze"

    Private Shared Sub WFolderze(akcja As Action(Of String))
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_KolejkaOpcje_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            akcja(folder)
        Finally
            SQLiteConnection.ClearAllPools()
            Try
                Directory.Delete(folder, True)
            Catch ex As IOException
            End Try
        End Try
    End Sub

    ''' <summary>Ustawia każdą zapisywalną właściwość na wartość inną niż domyślna, także w obiektach zagnieżdżonych i listach.</summary>
    Private Shared Function Wypelniony(typ As Type) As Object
        Dim o = Activator.CreateInstance(typ)
        For Each p In typ.GetProperties(BindingFlags.Public Or BindingFlags.Instance).Where(Function(x) x.CanRead AndAlso x.CanWrite)
            Dim t = p.PropertyType, stara = p.GetValue(o)
            Dim nowa As Object
            If t Is GetType(String) Then
                nowa = "wartosc_" & p.Name
            ElseIf t Is GetType(Boolean) Then
                nowa = Not CBool(stara)
            ElseIf t Is GetType(Integer) Then
                nowa = CInt(stara) + 1
            ElseIf t Is GetType(Long) Then
                nowa = CLng(stara) + 1L
            ElseIf t Is GetType(Double) Then
                nowa = CDbl(stara) + 0.25
            ElseIf t Is GetType(Single) Then
                nowa = CSng(stara) + 0.25F
            ElseIf t Is GetType(Color) Then
                nowa = Color.FromArgb(120, 10, 20, 30)
            ElseIf t Is GetType(Date?) Then
                nowa = New Date(2019, 8, 7)
            ElseIf t Is GetType(DateTime) Then
                nowa = New DateTime(2020, 2, 3, 4, 5, 6, DateTimeKind.Utc).AddTicks(7)
            ElseIf t Is GetType(Integer?) Then
                nowa = 17
            ElseIf t Is GetType(IkonaPoi?) Then
                nowa = IkonaPoi.Flaga
            ElseIf t.IsEnum Then
                nowa = [Enum].GetValues(t).Cast(Of Object)().First(Function(w) Not w.Equals(stara))
            ElseIf t.IsGenericType AndAlso t.GetGenericTypeDefinition() Is GetType(List(Of )) Then
                Dim lista = DirectCast(Activator.CreateInstance(t), System.Collections.IList)
                Dim element = t.GetGenericArguments()(0)
                lista.Add(If(element Is GetType(String), CObj("element_" & p.Name), Wypelniony(element)))
                nowa = lista
            ElseIf t.IsClass Then
                nowa = Wypelniony(t)
            Else
                Throw New NotSupportedException($"Uzupełnij test o typ {t} (właściwość {typ.Name}.{p.Name}).")
            End If
            p.SetValue(o, nowa)
        Next
        Return o
    End Function

    Private Shared Function Json(o As Object) As String
        Return JsonSerializer.Serialize(o, o.GetType())
    End Function

    ''' <summary>Segmenty PNG z niepowtarzalnym wzorem i białym pasem (do sprawdzenia białego tła).</summary>
    Private Shared Sub UtworzSesje(folder As String)
        Directory.CreateDirectory(folder)
        For w = 1 To Wierszy
            For k = 1 To Kolumn
                Using bmp As New Bitmap(Bok, Bok, PixelFormat.Format24bppRgb)
                    Using g = Graphics.FromImage(bmp)
                        Using pedzel As New Drawing2D.LinearGradientBrush(New Rectangle(0, 0, Bok, Bok), Color.FromArgb(20, 40 * w, 30 * k),
                                                                          Color.FromArgb(40 * k, 200, 90 * w), 35.0F)
                            g.FillRectangle(pedzel, 0, 0, Bok, Bok)
                        End Using
                        g.FillRectangle(Brushes.White, 40, 60, 90, 50)
                    End Using
                    bmp.Save(Path.Combine(folder, $"_{w:D2}_{k:D2}.png"), ImageFormat.Png)
                End Using
            Next
        Next
    End Sub

    Private Shared Function Obszar() As ParametryObszaruKolejki
        Return New ParametryObszaruKolejki With {
            .KodEpsg = 2180, .XDol = 487000, .XGora = 487000 + Wierszy * Bok, .YLewy = 637000, .YPrawy = 637000 + Kolumn * Bok,
            .PikselMetry = 1.0, .BokSegmentuPiksele = Bok, .NumeracjaTekst = "y_x"}
    End Function

    ''' <summary>Zadanie takie, jakie tworzy okno eksportu.</summary>
    Private Shared Function ZadanieOkna(sesja As String, plik As String, rodzaj As RodzajEksportu) As ZadanieEksportu
        Dim siatka = PrzygotowanieZadania.UtworzSiatke(Obszar())
        Return New ZadanieEksportu With {
            .Rodzaj = rodzaj, .Uklad = UkladWspolrzednych.PL1992, .Plik = plik, .Nazwa = "Mapa testowa",
            .Zrodlo = New ZrodloSegmentow(sesja & Path.DirectorySeparatorChar, "_", Siatka.StylZTekstu("y_x"), "png", siatka)}
    End Function

    Private Shared Function ZadanieKolejki(sesja As String, z As ZadanieEksportu) As DefinicjaZadaniaKolejki
        Return New DefinicjaZadaniaKolejki With {
            .Nazwa = "Zadanie", .RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje, .FolderSesji = sesja, .Obszar = Obszar(),
            .Pobieranie = New ParametryPobieraniaKolejki With {.FormatObrazu = "png", .Prefiks = "_"},
            .Eksport = PrzygotowanieZadania.UtworzParametryEksportu(z)}
    End Function

    Private Shared Function WykonajWKolejce(folder As String, def As DefinicjaZadaniaKolejki,
                                            Optional eksport As Func(Of DefinicjaZadaniaKolejki, IProgress(Of Integer), CancellationToken, String()) = Nothing,
                                            Optional pobieranie As Func(Of DefinicjaZadaniaKolejki, IProgress(Of PostepPobierania), CancellationToken, Task(Of WynikPobierania)) = Nothing) As DefinicjaZadaniaKolejki
        Dim magazyn As New MagazynKolejki(Path.Combine(folder, "kolejka_" & Guid.NewGuid().ToString("N") & ".sqlite"))
        magazyn.Dodaj(def)
        Dim wykonawca As New WykonawcaKolejki(magazyn, eksport, pobieranie)
        wykonawca.UruchomAsync().GetAwaiter().GetResult()
        Return magazyn.Pobierz(def.Id)
    End Function

    ''' <summary>Rozmiar i piksele obrazu z kanałem przezroczystości.</summary>
    Private Shared Function Piksele(strumien As Stream) As Integer()
        Using obraz As New Bitmap(strumien)
            Dim dane = obraz.LockBits(New Rectangle(0, 0, obraz.Width, obraz.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb)
            Try
                Dim wynik(obraz.Width * obraz.Height + 1) As Integer
                wynik(0) = obraz.Width : wynik(1) = obraz.Height
                Marshal.Copy(dane.Scan0, wynik, 2, obraz.Width * obraz.Height)
                Return wynik
            Finally
                obraz.UnlockBits(dane)
            End Try
        End Using
    End Function

    Private Shared Function PikselePliku(plik As String) As Integer()
        Using s = File.OpenRead(plik)
            Return Piksele(s)
        End Using
    End Function

    Private Shared Function NazwyPlikow(folder As String) As String()
        'kolejka zostawia w folderze wyniku plik blokady, który nie jest częścią mapy
        Return Directory.GetFiles(folder).Select(Function(p) Path.GetFileName(p)).Where(Function(n) n <> ".mapotero.lock").OrderBy(Function(n) n, StringComparer.Ordinal).ToArray()
    End Function

    Private Shared Function UtworzSlad(folder As String) As String
        Dim uklad = UkladWspolrzednych.PL1992
        Dim a = uklad.DoWgs84(New PunktXY(487050, 637050)), b = uklad.DoWgs84(New PunktXY(487450, 638400))
        Dim punkt = Function(p As PunktGeo) FormattableString.Invariant($"<trkpt lat=""{p.Szerokosc}"" lon=""{p.Dlugosc}""/>")
        Dim plik = Path.Combine(folder, "slad.gpx")
        File.WriteAllText(plik, "<gpx version=""1.1"" xmlns=""http://www.topografix.com/GPX/1/1""><trk><trkseg>" & punkt(a) & punkt(b) & "</trkseg></trk></gpx>")
        Return plik
    End Function

    ''' <summary>Zadanie okna po zapisie do JSON i odczycie z kolejki.</summary>
    Private Shared Function PrzezZapis(z As ZadanieEksportu) As ZadanieEksportu
        Return PrzygotowanieZadania.UtworzZadanieEksportu(DefinicjaZadaniaKolejki.ZJson(ZadanieKolejki("C:\sesja", z).DoJson()))
    End Function

    ''' <summary>Plik GPX z punktem i linią oraz notatka, obie warstwy ze stylem innym niż domyślny.</summary>
    Private Shared Function Nakladki(folder As String) As ZestawNakladekWektorowych
        Dim uklad = UkladWspolrzednych.PL1992
        Dim a = uklad.DoWgs84(New PunktXY(487080, 637060)), b = uklad.DoWgs84(New PunktXY(487400, 638300))
        Dim wsp = Function(p As PunktGeo) FormattableString.Invariant($"lat=""{p.Szerokosc}"" lon=""{p.Dlugosc}""")
        Dim plik = Path.Combine(folder, "nakladka.gpx")
        File.WriteAllText(plik, "<gpx version=""1.1"" xmlns=""http://www.topografix.com/GPX/1/1""><wpt " & wsp(uklad.DoWgs84(New PunktXY(487300, 637250))) &
                          "><name>Punkt A</name></wpt><trk><name>Trasa</name><trkseg><trkpt " & wsp(a) & "/><trkpt " & wsp(b) & "/></trkseg></trk></gpx>")
        Dim zPliku = CzytnikNakladekWektorowych.WczytajZPliku(plik)
        zPliku.Nazwa = "Moja trasa"
        zPliku.Styl.KolorLiniiArgb = &HFF00A0FF
        zPliku.Styl.GruboscLiniiPx = 6.0F
        zPliku.Styl.StylLinii = StylLiniiWektorowej.Przerywana
        zPliku.Styl.DomyslnaIkona = IkonaPoi.Flaga
        zPliku.Styl.RozmiarIkonyPx = 26.0F
        zPliku.Styl.MinZoomEtykiet = 10
        Dim notatki As New WarstwaWektorowa With {.Nazwa = "Notatki", .JestNotatkami = True}
        notatki.Styl.DomyslnaIkona = IkonaPoi.Notatka
        notatki.Styl.MinZoomEtykiet = 10
        notatki.Punkty.Add(New PunktWektorowy(uklad.DoWgs84(New PunktXY(487200, 637900)), "Źródło", "Źródło przy ścieżce", IkonaPoi.Notatka, &HFFE67E22, Nothing))
        notatki.PrzeliczAabb()
        Dim zestaw As New ZestawNakladekWektorowych()
        zestaw.Warstwy.AddRange({zPliku, notatki})
        Return zestaw
    End Function

    ''' <summary>Sesja z conf.txt i segmentami PNG: przezroczyste tło, biały pas i kolorowe koło w każdym segmencie.</summary>
    Private Shared Sub UtworzSesjeNakladki(folder As String, uklad As UkladWspolrzednych, siatka As Siatka, prefiks As String, numeracja As String,
                                           kolor As Color, zbior As String)
        Directory.CreateDirectory(folder)
        Dim ci = Globalization.CultureInfo.InvariantCulture
        Dim conf As New KonfiguracjaSesji With {
            .Folder = folder, .RodzajMapy = zbior, .AdresSerwera = "https://example.invalid/" & zbior, .UkladEpsg = uklad.Epsg,
            .XDol = siatka.Obszar.XDol.ToString("R", ci), .YLewy = siatka.Obszar.YLewy.ToString("R", ci),
            .XGora = siatka.Obszar.XGora.ToString("R", ci), .YPrawy = siatka.Obszar.YPrawy.ToString("R", ci),
            .RozmiarPiksela = siatka.RozmiarPiksela.ToString("R", ci), .BokSegmentuPx = siatka.BokSegmentuPx.ToString(ci),
            .Prefiks = prefiks, .Numeracja = numeracja, .Format = "png", .LiczbaWarstw = 1}
        conf.Warstwy(0) = "Raster"
        conf.Zapisz(Path.Combine(folder, "conf.txt"), NarzedziaTekstu.KodowanieSystemowe())
        For w = 1 To siatka.LiczbaWierszy
            For k = 1 To siatka.LiczbaKolumn
                Using bmp As New Bitmap(siatka.BokSegmentuPx, siatka.BokSegmentuPx, PixelFormat.Format32bppArgb)
                    Using g = Graphics.FromImage(bmp), pedzel As New SolidBrush(kolor)
                        g.FillRectangle(Brushes.White, 0, 20, siatka.BokSegmentuPx, 40)
                        g.FillEllipse(pedzel, 30, 40, 90 + 10 * k, 80 + 10 * w)
                    End Using
                    bmp.Save(Path.Combine(folder, siatka.NazwaSegmentu(prefiks, Siatka.StylZTekstu(numeracja), w, k) & ".png"), ImageFormat.Png)
                End Using
            Next
        Next
    End Sub

    ''' <summary>
    ''' Dwie nakładki odczytane tak jak w oknie eksportu: w układzie mapy z innym pikselem i w PL-2000 z białym tłem. Każda ma
    ''' inne krycie, mieszanie, przedrostek i numerację.
    ''' </summary>
    Private Shared Function NakladkiSesji(folder As String) As List(Of WarstwaEksportu)
        Dim a = Path.Combine(folder, "nakladka_a"), b = Path.Combine(folder, "nakladka_b")
        UtworzSesjeNakladki(a, UkladWspolrzednych.PL1992, New Siatka(New Zasieg(487000, 637100, 487400, 637900), 2.0, 200), "a", "01_02_03",
                            Color.FromArgb(230, 30, 30), "Drogi")
        Dim strefa7 = UkladWspolrzednych.ZKodu(2178)
        Dim rog = UkladWspolrzednych.PL1992.PrzeliczDo(strefa7, New PunktXY(487050, 637700))
        UtworzSesjeNakladki(b, strefa7, New Siatka(New Zasieg(rog.X, rog.Y, rog.X + 400, rog.Y + 600), 1.0, 200), "_", "NrWiersza_NrKolumny",
                            Color.FromArgb(30, 60, 220), "Granice")
        Dim wynik As New List(Of WarstwaEksportu)
        For Each f In {a, b}
            Dim blad As String = ""
            Dim s = SesjaEksportu.Odczytaj(f & Path.DirectorySeparatorChar, blad)
            Assert.True(s IsNot Nothing, blad)
            Assert.Equal(s.Siatka.LiczbaSegmentow, s.Zrodlo.LiczbaSegmentow)
            wynik.Add(New WarstwaEksportu With {.Zrodlo = s.Zrodlo, .Uklad = s.Uklad, .Opis = s.Opis, .AdresSerwera = s.AdresSerwera})
        Next
        wynik(0).Krycie = 0.6
        wynik(0).TrybMieszania = TrybMieszania.Mnozenie
        wynik(1).Krycie = 0.85
        wynik(1).Zrodlo.BialePrzezroczyste = True
        Return wynik
    End Function

    Private Shared Function ZadanieZNakladkamiSesji(folder As String) As ZadanieEksportu
        Dim z = ZadanieOkna(Path.Combine(folder, "sesja"), Path.Combine(folder, "wynik", "mapa.kmz"), RodzajEksportu.KmzGarmin)
        z.Nakladki.AddRange(NakladkiSesji(folder))
        Return z
    End Function

    ''' <summary>Heksy w PL-2000 (inny układ niż mapa) ze wszystkimi parametrami innymi niż domyślne.</summary>
    Private Shared Function Heksy() As NakladkaHeksagonalna
        Dim uklad = UkladWspolrzednych.ZKodu(2178)
        Dim poczatek = UkladWspolrzednych.PL1992.PrzeliczDo(uklad, New PunktXY(487123.25, 637321.5))
        Return New NakladkaHeksagonalna(uklad, New SiatkaHeksagonalna(poczatek, 150.5, True), True, Color.FromArgb(200, 30, 60), 70, 2.5F,
                                        TrybMieszania.Mnozenie, True)
    End Function

    Private Shared Function Opis() As MetadaneMapy
        Dim m As New MetadaneMapy With {.Tytul = "Ortofotomapa Raster", .DataPobrania = New Date(2019, 8, 7)}
        m.Zrodla.AddRange({"Główny Urząd Geodezji i Kartografii (geoportal.gov.pl)", "© autorzy OpenStreetMap"})
        m.Warstwy.AddRange({"Ortofotomapa Raster", "Szlaki"})
        Return m
    End Function

    Private Shared Function PierwszyKafelKmz(plik As String) As Integer()
        Using z = ZipFile.OpenRead(plik)
            Using s = z.Entries.First(Function(e) e.FullName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)).Open(), m As New MemoryStream()
                s.CopyTo(m)
                m.Position = 0
                Return Piksele(m)
            End Using
        End Using
    End Function

    Private Shared Function WszystkieKafleKmz(plik As String) As Integer()
        Dim wynik As New List(Of Integer)
        Using z = ZipFile.OpenRead(plik)
            For Each wpis In z.Entries.Where(Function(e) e.FullName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)).OrderBy(Function(e) e.FullName, StringComparer.Ordinal)
                Using s = wpis.Open(), m As New MemoryStream()
                    s.CopyTo(m)
                    m.Position = 0
                    wynik.AddRange(Piksele(m))
                End Using
            Next
        End Using
        Return wynik.ToArray()
    End Function

    Private Shared Function KafleMbtiles(plik As String) As Integer()
        Dim wynik As New List(Of Integer)
        Using pol As New SQLiteConnection("Data Source=" & plik & ";Read Only=True")
            pol.Open()
            Using cmd = pol.CreateCommand()
                cmd.CommandText = "SELECT zoom_level, tile_column, tile_row, tile_data FROM tiles ORDER BY 1, 2, 3"
                Using r = cmd.ExecuteReader()
                    While r.Read()
                        wynik.AddRange({r.GetInt32(0), r.GetInt32(1), r.GetInt32(2)})
                        Using m As New MemoryStream(DirectCast(r.GetValue(3), Byte()))
                            wynik.AddRange(Piksele(m))
                        End Using
                    End While
                End Using
            End Using
        End Using
        Assert.NotEmpty(wynik)
        Return wynik.ToArray()
    End Function

    ''' <summary>Wiersze zapytania do pliku MBTiles.</summary>
    Private Shared Function Wiersze(plik As String, zapytanie As String) As List(Of String)
        Dim wynik As New List(Of String)
        Using pol As New SQLiteConnection("Data Source=" & plik & ";Read Only=True")
            pol.Open()
            Using cmd = pol.CreateCommand()
                cmd.CommandText = zapytanie
                Using r = cmd.ExecuteReader()
                    While r.Read()
                        wynik.Add(String.Join("|", Enumerable.Range(0, r.FieldCount).Select(
                            Function(i) Convert.ToString(r.GetValue(i), Globalization.CultureInfo.InvariantCulture))))
                    End While
                End Using
            End Using
        End Using
        Return wynik
    End Function

    ''' <summary>Porównuje tomy KMZ: piksele kafli, opis, położenie i kolejność rysowania.</summary>
    Private Shared Sub PorownajKmz(a As String, b As String, tomy As String(), kolejnosc As String)
        For Each tom In tomy
            Using za = ZipFile.OpenRead(Path.Combine(a, tom)), zb = ZipFile.OpenRead(Path.Combine(b, tom))
                Assert.Equal(za.Entries.Select(Function(e) e.FullName), zb.Entries.Select(Function(e) e.FullName))
                For Each wpis In za.Entries
                    Using sa = wpis.Open(), sb = zb.GetEntry(wpis.FullName).Open(), ma As New MemoryStream(), mb As New MemoryStream()
                        sa.CopyTo(ma) : sb.CopyTo(mb)
                        ma.Position = 0 : mb.Position = 0
                        If wpis.FullName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) Then
                            Assert.Equal(Piksele(ma), Piksele(mb))
                        Else
                            Dim ka = XDocument.Load(ma), kb = XDocument.Load(mb)
                            For Each znacznik In {"name", "description", "drawOrder", "north", "south", "east", "west"}
                                Dim lokalny = znacznik
                                Dim wartosci = Function(d As XDocument) d.Descendants().Where(Function(e) e.Name.LocalName = lokalny).Select(Function(e) e.Value).ToArray()
                                Assert.NotEmpty(wartosci(kb))
                                Assert.Equal(wartosci(ka), wartosci(kb))
                            Next
                            Assert.Contains(kb.Descendants(), Function(e) e.Name.LocalName = "drawOrder" AndAlso e.Value = kolejnosc)
                        End If
                    End Using
                Next
            End Using
        Next
    End Sub

    ''' <summary>Eksportuje to samo zadanie wprost i przez kolejkę do osobnych folderów; oba muszą dać te same nazwy plików.</summary>
    Private Shared Sub EksportujObaSposoby(folder As String, sesja As String, nazwa As String, rodzaj As RodzajEksportu, ustaw As Action(Of ZadanieEksportu),
                                           ByRef wprost As String, ByRef zKolejki As String)
        wprost = Path.Combine(folder, "wprost") : zKolejki = Path.Combine(folder, "kolejka")
        Directory.CreateDirectory(wprost) : Directory.CreateDirectory(zKolejki)
        Dim z = ZadanieOkna(sesja, Path.Combine(wprost, nazwa), rodzaj)
        ustaw(z)
        EksportMapy.EksportujBezpiecznie(z, Nothing, CancellationToken.None)
        z.Plik = Path.Combine(zKolejki, nazwa)
        Dim wynik = WykonajWKolejce(folder, ZadanieKolejki(sesja, z))
        Assert.True(wynik.Stan = StanZadaniaKolejki.Gotowe OrElse wynik.Stan = StanZadaniaKolejki.GotoweZOstrzezeniem, wynik.KomunikatStanu)
        Assert.Equal(NazwyPlikow(wprost), NazwyPlikow(zKolejki))
    End Sub

#End Region

#Region "Zapis zadania"

    <Theory>
    <InlineData(GetType(WarstwaZadaniaKolejki))>
    <InlineData(GetType(ParametryObszaruKolejki))>
    <InlineData(GetType(ParametryPobieraniaKolejki))>
    <InlineData(GetType(ParametryEksportuKolejki))>
    <InlineData(GetType(GeoreferencjaKolejki))>
    <InlineData(GetType(OdwolanieDoPlikuKolejki))>
    <InlineData(GetType(SiatkaKilometrowaKolejki))>
    <InlineData(GetType(SiatkaHeksagonalnaKolejki))>
    <InlineData(GetType(MetadaneKolejki))>
    <InlineData(GetType(NakladkaWektorowaKolejki))>
    <InlineData(GetType(PunktNakladkiKolejki))>
    <InlineData(GetType(NakladkaSesjiKolejki))>
    <InlineData(GetType(StylWarstwyWektorowej))>
    <InlineData(GetType(StopienSkaliKolejki))>
    <InlineData(GetType(OpcjeKorekcjiMip))>
    <InlineData(GetType(DefinicjaZadaniaKolejki))>
    Public Sub Kopia_PrzenosiKazdaWlasciwosc(typ As Type)
        Dim oryginal = Wypelniony(typ)
        Dim kopia = typ.GetMethod("Kopia", Type.EmptyTypes).Invoke(oryginal, Nothing)
        Assert.NotSame(oryginal, kopia)
        Assert.Equal(Json(oryginal), Json(kopia))
        For Each p In typ.GetProperties().Where(Function(x) x.PropertyType.IsClass AndAlso x.PropertyType IsNot GetType(String))
            Assert.NotSame(p.GetValue(oryginal), p.GetValue(kopia))
        Next
    End Sub

    <Fact>
    Public Sub Json_ZachowujeKazdaOpcjeInnaNizDomyslna()
        Dim def = DirectCast(Wypelniony(GetType(DefinicjaZadaniaKolejki)), DefinicjaZadaniaKolejki)
        def.WersjaSchematu = DefinicjaZadaniaKolejki.AktualnaWersjaSchematu
        Dim odczyt = DefinicjaZadaniaKolejki.ZJson(def.DoJson())
        Assert.Equal(def.DoJson(), odczyt.DoJson())
        Assert.Equal(def.Eksport.SladArkusza.ZmienionoUtc, odczyt.Eksport.SladArkusza.ZmienionoUtc)
        Assert.Equal(DateTimeKind.Utc, odczyt.Eksport.SladArkusza.ZmienionoUtc.Kind)
    End Sub

    <Fact>
    Public Sub Json_Wersji1_DajeDotychczasoweUstawienia()
        Const wersja1 As String = "{ ""WersjaSchematu"": 1, ""Id"": ""a1"", ""Nazwa"": ""Stare"", ""RodzajOperacji"": ""EksportujSesje"", ""FolderSesji"": ""C:\\sesja"",
            ""Eksport"": { ""Rodzaj"": ""GeoTiff"", ""TrybWykonania"": ""Standardowy"", ""NazwaMapy"": ""Stare"", ""PlikDocelowy"": ""C:\\mapy\\a.tif"",
                           ""PoziomMin"": 11, ""PoziomMax"": 15, ""KaflePng"": true, ""Nakladka"": false, ""JakoscJpeg"": 70,
                           ""PolitykaZapisu"": ""TylkoNowePliki"" } }"
        Dim def = DefinicjaZadaniaKolejki.ZJson(wersja1)
        Assert.Equal(DefinicjaZadaniaKolejki.AktualnaWersjaSchematu, def.WersjaSchematu)
        Assert.Equal(70, def.Eksport.JakoscJpeg)
        def.Obszar = Obszar()
        Dim z = PrzygotowanieZadania.UtworzZadanieEksportu(def)
        Dim domyslne As New ZadanieEksportu()
        Assert.Equal(domyslne.MaksKafli, z.MaksKafli)
        Assert.Equal(domyslne.PodzialNaTomy, z.PodzialNaTomy)
        Assert.Equal(domyslne.KolejnoscRysowania, z.KolejnoscRysowania)
        Assert.Equal(domyslne.FormatArkusza, z.FormatArkusza)
        Assert.Equal(domyslne.PiramidyGeoTiff, z.PiramidyGeoTiff)
        Assert.Equal(Json(domyslne.Georeferencja), Json(z.Georeferencja))
        Assert.Equal("", z.PlikSladuWydruku)
        Assert.False(z.Zrodlo.BialePrzezroczyste)
        Assert.Null(z.SiatkaKilometrowa)
        Assert.Null(z.SiatkaHeksagonalna)
        Assert.Empty(def.Eksport.NakladkiWektorowe)
        Assert.Empty(z.NakladkiWektorowe.Warstwy)
        Assert.Empty(def.Eksport.NakladkiSesji)
        Assert.Empty(z.Nakladki)
        Assert.Empty(DefinicjaZadaniaKolejki.ZJson("{ ""WersjaSchematu"": 2, ""Eksport"": { ""NakladkiSesji"": null } }").Eksport.NakladkiSesji)
    End Sub

    ''' <summary>Serie map, kreator i starsze zadania nie mają metadanych; ich opis nie może się zmienić.</summary>
    <Fact>
    Public Sub ZadanieBezMetadanych_ZachowujeDotychczasowyOpis()
        Dim def As New DefinicjaZadaniaKolejki With {
            .FolderSesji = "C:\sesja", .Obszar = Obszar(), .UtworzonoUtc = New DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc),
            .Eksport = New ParametryEksportuKolejki With {.NazwaMapy = "Seria A", .PlikDocelowy = "C:\mapy\a.mbtiles"}}
        def.Warstwy.Add(New WarstwaZadaniaKolejki With {.Nazwa = "Raster"})
        Dim m = PrzygotowanieZadania.UtworzZadanieEksportu(def).Metadane
        Assert.Equal("Seria A", m.Tytul)
        Assert.Equal("Warstwa: Raster. Data pobrania: 2026-12-20. Mapa utworzona programem MapoTero.", m.Opis)
        Assert.Equal("", m.Atrybucja)
    End Sub

    <Fact>
    Public Sub Json_NowszejWersji_JestOdrzucanyAWKolejceNieczytelny()
        Dim def As New DefinicjaZadaniaKolejki With {.Nazwa = "Z przyszłości", .FolderSesji = "C:\sesja"}
        Dim nowszy = def.DoJson().Replace("""WersjaSchematu"": 2", """WersjaSchematu"": 3")
        Assert.Contains("""WersjaSchematu"": 3", nowszy)
        Assert.Throws(Of InvalidOperationException)(Sub() DefinicjaZadaniaKolejki.ZJson(nowszy))
        WFolderze(
            Sub(folder)
                Dim baza = Path.Combine(folder, "kolejka.sqlite")
                Dim magazyn As New MagazynKolejki(baza)
                magazyn.Dodaj(def)
                Using pol As New SQLiteConnection("Data Source=" & baza)
                    pol.Open()
                    Using cmd = pol.CreateCommand()
                        cmd.CommandText = "UPDATE Zadania SET konfiguracja_json = @j"
                        cmd.Parameters.AddWithValue("@j", nowszy)
                        Assert.Equal(1, cmd.ExecuteNonQuery())
                    End Using
                End Using
                Assert.Equal("Nieczytelne zadanie", Assert.Single(magazyn.PobierzWszystkie()).Nazwa)
            End Sub)
    End Sub

    <Fact>
    Public Sub ZadanieEksportu_OdtwarzaKazdyParametr()
        WFolderze(
            Sub(folder)
                Dim p = DirectCast(Wypelniony(GetType(ParametryEksportuKolejki)), ParametryEksportuKolejki)
                p.PlikDocelowy = Path.Combine(folder, "mapa.sqlitedb")
                p.SladArkusza = OdwolanieDoPlikuKolejki.ZPliku(UtworzSlad(folder))
                p.SiatkaHeksagonalna.KodEpsg = 2178 'wartość z refleksji nie jest kodem żadnego układu
                'trzy rodzaje warstw: plik czytany ponownie, ukryty plik (może nie istnieć) i notatki bez pliku
                Dim ukryta = p.NakladkiWektorowe(0)
                ukryta.Widoczna = False
                ukryta.Punkty.Clear()
                Dim zPliku = ukryta.Kopia(), notatki = DirectCast(Wypelniony(GetType(NakladkaWektorowaKolejki)), NakladkaWektorowaKolejki)
                zPliku.Widoczna = True
                zPliku.Plik = OdwolanieDoPlikuKolejki.ZPliku(p.SladArkusza.Sciezka)
                notatki.Plik = Nothing
                p.NakladkiWektorowe.AddRange({zPliku, notatki})
                'folder, siatka i liczba segmentów muszą odpowiadać plikom na dysku; pozostałe wartości są z refleksji
                Dim nakladka = PrzygotowanieZadania.UtworzParametryEksportu(ZadanieZNakladkamiSesji(folder)).NakladkiSesji(1)
                With p.NakladkiSesji(0)
                    .Folder = nakladka.Folder : .KodEpsg = nakladka.KodEpsg : .NumeracjaTekst = nakladka.NumeracjaTekst
                    .XDol = nakladka.XDol : .YLewy = nakladka.YLewy : .XGora = nakladka.XGora : .YPrawy = nakladka.YPrawy
                    .PikselMetry = nakladka.PikselMetry : .BokSegmentuPiksele = nakladka.BokSegmentuPiksele
                    .Prefiks = nakladka.Prefiks : .Rozszerzenie = nakladka.Rozszerzenie : .LiczbaSegmentow = nakladka.LiczbaSegmentow
                End With
                'te dwa parametry określają sposób wykonania i nie są opcjami okna eksportu
                p.TrybWykonania = RodzajWykonaniaEksportu.Standardowy
                p.PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
                Dim def As New DefinicjaZadaniaKolejki With {.FolderSesji = folder, .Obszar = Obszar(), .Eksport = p}
                Assert.Equal(Json(p), Json(PrzygotowanieZadania.UtworzParametryEksportu(PrzygotowanieZadania.UtworzZadanieEksportu(def))))
            End Sub)
    End Sub

    ''' <summary>Pole dopisane do parametrów siatki w Silniku, a pominięte w zapisie zadania, wróci z wartością domyślną.</summary>
    <Fact>
    Public Sub SiatkaKilometrowa_WracaZKazdymParametremOkna()
        For Each km In {New ParametrySiatkiKilometrowej(), DirectCast(Wypelniony(GetType(ParametrySiatkiKilometrowej)), ParametrySiatkiKilometrowej)}
            Assert.Equal(Json(km), Json(PrzezZapis(New ZadanieEksportu With {.Plik = "C:\mapy\a.png", .SiatkaKilometrowa = km}).SiatkaKilometrowa))
        Next
        Assert.Equal(Json(New SiatkaKilometrowaKolejki()), Json(PrzygotowanieZadania.UtworzParametryEksportu(
            New ZadanieEksportu With {.SiatkaKilometrowa = New ParametrySiatkiKilometrowej()}).SiatkaKilometrowa))
    End Sub

    <Fact>
    Public Sub SiatkaHeksagonalna_WracaZKazdymParametremOkna()
        Dim oryginal = Heksy()
        Dim odczyt = PrzezZapis(New ZadanieEksportu With {.Plik = "C:\mapy\a.png", .SiatkaHeksagonalna = oryginal}).SiatkaHeksagonalna
        Assert.Equal(Json(oryginal), Json(odczyt))
        Assert.Equal(oryginal.Siatka.Poczatkowy, odczyt.Siatka.Poczatkowy)
    End Sub

    <Fact>
    Public Sub SiatkaHeksagonalna_WNieznanymUkladzieNieTrafiaWInneMiejsce()
        Dim def As New DefinicjaZadaniaKolejki With {.FolderSesji = "C:\sesja", .Obszar = Obszar(), .Eksport = New ParametryEksportuKolejki With {
            .PlikDocelowy = "C:\mapy\a.png", .SiatkaHeksagonalna = New SiatkaHeksagonalnaKolejki With {.KodEpsg = 1}}}
        Assert.Throws(Of InvalidOperationException)(Sub() PrzygotowanieZadania.UtworzZadanieEksportu(def))
    End Sub

    <Fact>
    Public Sub ZapisanaSeria_NieZawieraOpisuSesji()
        Dim seria As New ZapisanaSeriaMap()
        seria.Formaty.Add(New ParametryEksportuKolejki With {.Metadane = New MetadaneKolejki With {.Tytul = "opis_sesji"}})
        Assert.DoesNotContain("opis_sesji", seria.DoJson())
    End Sub

    <Fact>
    Public Sub ZapisanaSeria_NieZawieraSciezkiSladu()
        Dim seria As New ZapisanaSeriaMap()
        seria.Formaty.Add(New ParametryEksportuKolejki With {.SladArkusza = New OdwolanieDoPlikuKolejki With {.Sciezka = "C:\prywatne\slad.gpx"}})
        Assert.DoesNotContain("slad.gpx", seria.DoJson())
    End Sub

    <Fact>
    Public Sub ZapisanaSeria_NieZawieraNakladekWektorowych()
        Dim seria As New ZapisanaSeriaMap()
        Dim p As New ParametryEksportuKolejki()
        p.NakladkiWektorowe.Add(New NakladkaWektorowaKolejki With {.Nazwa = "prywatna", .Plik = New OdwolanieDoPlikuKolejki With {.Sciezka = "C:\prywatne\dzialki.gpx"}})
        seria.Formaty.Add(p)
        seria.Style.Add(New PozycjaStyluSerii With {.Eksport = p})
        Dim zapis = seria.DoJson()
        Assert.DoesNotContain("dzialki.gpx", zapis)
        Assert.DoesNotContain("prywatna", zapis)
        Assert.Single(p.NakladkiWektorowe)
    End Sub

    <Fact>
    Public Sub ZapisanaSeria_NieZawieraNakladekSesji()
        Dim seria As New ZapisanaSeriaMap()
        Dim p As New ParametryEksportuKolejki()
        p.NakladkiSesji.Add(New NakladkaSesjiKolejki With {.Folder = "C:\prywatne\dzialki", .Opis = "prywatna"})
        seria.Formaty.Add(p)
        seria.Style.Add(New PozycjaStyluSerii With {.Eksport = p})
        Dim zapis = seria.DoJson()
        Assert.DoesNotContain("dzialki", zapis)
        Assert.DoesNotContain("prywatna", zapis)
        Assert.Single(p.NakladkiSesji)
    End Sub

    <Theory>
    <InlineData(RodzajEksportu.GeoTiff, FormatArkusza.GeoTiffJpeg, ".tif", "GeoTIFF")>
    <InlineData(RodzajEksportu.GeoTiff, FormatArkusza.GeoTiff, ".tif", "GeoTIFF")>
    <InlineData(RodzajEksportu.GeoTiff, FormatArkusza.Png, ".png", "PNG")>
    <InlineData(RodzajEksportu.GeoTiff, FormatArkusza.Jpeg, ".jpg", "JPEG")>
    <InlineData(RodzajEksportu.GeoTiff, FormatArkusza.GeoPdf, ".pdf", "GeoPDF")>
    <InlineData(RodzajEksportu.MBTiles, FormatArkusza.Png, ".mbtiles", "MBTiles")>
    Public Sub RozszerzenieINazwa_WynikajaZFormatuArkusza(rodzaj As RodzajEksportu, format As FormatArkusza, rozszerzenie As String, nazwa As String)
        Dim p As New ParametryEksportuKolejki With {.Rodzaj = rodzaj, .FormatArkusza = format}
        Assert.Equal(rozszerzenie, NazwyWynikowSerii.RozszerzenieDlaFormatu(p))
        Assert.Equal(nazwa, NazwyWynikowSerii.NazwaFormatu(p))
    End Sub

#End Region

#Region "Ten sam wynik co z okna eksportu"

    <Fact>
    Public Sub ArkuszPng_ZeSlademIGeoreferencja_JestTakiSamJakZOkna()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim slad = UtworzSlad(folder)
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, "arkusz.png", RodzajEksportu.GeoTiff,
                    Sub(z)
                        z.FormatArkusza = FormatArkusza.Png
                        z.PlikSladuWydruku = slad
                        z.Georeferencja = New OpcjeGeoreferencji With {.Map = True, .Tab = True, .Kml = True}
                    End Sub, a, b)
                Assert.Equal({"arkusz.kml", "arkusz.map", "arkusz.png", "arkusz.tab"}, NazwyPlikow(b))
                Dim obraz = PikselePliku(Path.Combine(b, "arkusz.png"))
                Assert.Equal(PikselePliku(Path.Combine(a, "arkusz.png")), obraz)
                Assert.Equal(File.ReadAllText(Path.Combine(a, "arkusz.tab")), File.ReadAllText(Path.Combine(b, "arkusz.tab")))
                Assert.Equal(File.ReadAllText(Path.Combine(a, "arkusz.kml")), File.ReadAllText(Path.Combine(b, "arkusz.kml")))

                'ślad rzeczywiście jest na arkuszu
                Dim bezSladu = ZadanieOkna(sesja, Path.Combine(folder, "bez_sladu.png"), RodzajEksportu.GeoTiff)
                bezSladu.FormatArkusza = FormatArkusza.Png
                EksportMapy.EksportujBezpiecznie(bezSladu, Nothing, CancellationToken.None)
                Assert.NotEqual(PikselePliku(bezSladu.Plik), obraz)
            End Sub)
    End Sub

    <Fact>
    Public Sub ArkuszPng_ZSiatkaKilometrowa_JestTakiSamJakZOkna()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, "arkusz.png", RodzajEksportu.GeoTiff,
                    Sub(z)
                        z.FormatArkusza = FormatArkusza.Png
                        z.SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {
                            .UkladSiatki = UkladSiatkiWydruku.Pl2000Strefa7, .KrokMetry = 250, .BialyMarginesMm = 12, .StylRamki = StylRamkiSiatki.NaprzemiennaZebra,
                            .StopkaRedakcyjna = True, .TytulStopki = "Arkusz próbny", .TrybMieszania = TrybMieszania.Mnozenie,
                            .KolorLinii = Color.FromArgb(200, 200, 20, 40), .GruboscLiniiPx = 3.0F, .RozmiarCzcionkiPt = 7.0F,
                            .Opisy = OpisySiatkiArkusza.WszystkieKrawedzie, .OpisujPelneMetry = True, .MarginesEtykietPx = 14}
                    End Sub, a, b)
                Dim obraz = PikselePliku(Path.Combine(b, "arkusz.png"))
                Assert.Equal(PikselePliku(Path.Combine(a, "arkusz.png")), obraz)
                Assert.Equal(File.ReadAllText(Path.Combine(a, "arkusz." & Georeferencja.RozszerzenieWorldFile("png"))), File.ReadAllText(Path.Combine(b, "arkusz." & Georeferencja.RozszerzenieWorldFile("png"))))
                'biały margines powiększa arkusz, więc siatka rzeczywiście została narysowana
                Assert.True(obraz(0) > Kolumn * Bok, obraz(0).ToString())
            End Sub)
    End Sub

    ''' <summary>Każda nakładka z osobna musi być widoczna na mapie, inaczej równość z eksportem z okna niczego nie dowodzi.</summary>
    Private Shared Sub SprawdzWidocznoscNakladek(folder As String, sesja As String, nakladki As ZestawNakladekWektorowych, rodzaj As RodzajEksportu,
                                                 rozszerzenie As String, obraz As Integer(), odczyt As Func(Of String, Integer()))
        For Each pominieta In nakladki.Warstwy
            pominieta.Widoczna = False
            Dim z = ZadanieOkna(sesja, Path.Combine(folder, "bez_" & nakladki.Warstwy.IndexOf(pominieta) & rozszerzenie), rodzaj)
            z.FormatArkusza = FormatArkusza.Png
            z.PoziomMin = 15 : z.PoziomMax = 15
            z.NakladkiWektorowe = nakladki
            EksportMapy.EksportujBezpiecznie(z, Nothing, CancellationToken.None)
            pominieta.Widoczna = True
            Assert.NotEqual(odczyt(z.Plik), obraz)
        Next
    End Sub

    <Fact>
    Public Sub ArkuszPng_ZNakladkaZPlikuINotatka_JestTakiSamJakZOkna()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim nakladki = KolejkaOpcjeEksportuTesty.Nakladki(folder)
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, "arkusz.png", RodzajEksportu.GeoTiff,
                    Sub(z)
                        z.FormatArkusza = FormatArkusza.Png
                        z.NakladkiWektorowe = nakladki
                    End Sub, a, b)
                Dim obraz = PikselePliku(Path.Combine(b, "arkusz.png"))
                Assert.Equal(PikselePliku(Path.Combine(a, "arkusz.png")), obraz)
                SprawdzWidocznoscNakladek(folder, sesja, nakladki, RodzajEksportu.GeoTiff, ".png", obraz, AddressOf PikselePliku)
            End Sub)
    End Sub

    <Fact>
    Public Sub Kmz_ZNakladkaZPlikuINotatka_JestTakiSamJakZOkna()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim nakladki = KolejkaOpcjeEksportuTesty.Nakladki(folder)
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, "mapa.kmz", RodzajEksportu.KmzGarmin,
                    Sub(z)
                        z.NakladkiWektorowe = nakladki
                        z.Metadane = Opis()
                    End Sub, a, b)
                PorownajKmz(a, b, NazwyPlikow(b), "50")
                SprawdzWidocznoscNakladek(folder, sesja, nakladki, RodzajEksportu.KmzGarmin, ".kmz", WszystkieKafleKmz(Path.Combine(b, "mapa.kmz")), AddressOf WszystkieKafleKmz)
            End Sub)
    End Sub

    <Fact>
    Public Sub Mbtiles_ZNakladkaZPlikuINotatka_JestTakiSamJakZOkna()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim nakladki = KolejkaOpcjeEksportuTesty.Nakladki(folder)
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, "mapa.mbtiles", RodzajEksportu.MBTiles,
                    Sub(z)
                        z.PoziomMin = 15 : z.PoziomMax = 15
                        z.NakladkiWektorowe = nakladki
                    End Sub, a, b)
                Dim obraz = KafleMbtiles(Path.Combine(b, "mapa.mbtiles"))
                Assert.Equal(KafleMbtiles(Path.Combine(a, "mapa.mbtiles")), obraz)
                SprawdzWidocznoscNakladek(folder, sesja, nakladki, RodzajEksportu.MBTiles, ".mbtiles", obraz, AddressOf KafleMbtiles)
            End Sub)
    End Sub

    <Theory>
    <InlineData(RodzajEksportu.GeoTiff, "arkusz.png")>
    <InlineData(RodzajEksportu.KmzGarmin, "mapa.kmz")>
    <InlineData(RodzajEksportu.MBTiles, "mapa.mbtiles")>
    Public Sub NakladkiZInnychSesji_DajaTakaSamaMapeJakZOkna(rodzaj As RodzajEksportu, nazwa As String)
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim nakladki = NakladkiSesji(folder)
                Dim ustaw = Sub(z As ZadanieEksportu)
                                z.FormatArkusza = FormatArkusza.Png
                                z.PoziomMin = 15 : z.PoziomMax = 15
                                z.Metadane = Opis()
                            End Sub
                Dim odczyt As Func(Of String, Integer()) = If(rodzaj = RodzajEksportu.GeoTiff, AddressOf PikselePliku,
                    If(rodzaj = RodzajEksportu.MBTiles, New Func(Of String, Integer())(AddressOf KafleMbtiles), AddressOf WszystkieKafleKmz))
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, nazwa, rodzaj,
                    Sub(z)
                        ustaw(z)
                        z.Nakladki.AddRange(nakladki)
                    End Sub, a, b)
                Dim obraz = odczyt(Path.Combine(b, nazwa))
                Assert.Equal(odczyt(Path.Combine(a, nazwa)), obraz)
                If rodzaj = RodzajEksportu.KmzGarmin Then PorownajKmz(a, b, NazwyPlikow(b), "50")

                'każda nakładka, jej mieszanie i białe tło rzeczywiście zmieniają mapę
                Dim warianty = New Action() {
                    Sub() nakladki(0).Krycie = 0, Sub() nakladki(1).Krycie = 0,
                    Sub() nakladki(0).TrybMieszania = TrybMieszania.Zwykly, Sub() nakladki(1).Zrodlo.BialePrzezroczyste = False}
                For i = 0 To warianty.Length - 1
                    nakladki(0).Krycie = 0.6 : nakladki(1).Krycie = 0.85
                    warianty(i)()
                    Dim z = ZadanieOkna(sesja, Path.Combine(folder, $"wariant{i}{Path.GetExtension(nazwa)}"), rodzaj)
                    ustaw(z)
                    z.Nakladki.AddRange(nakladki)
                    EksportMapy.EksportujBezpiecznie(z, Nothing, CancellationToken.None)
                    Assert.NotEqual(odczyt(z.Plik), obraz)
                Next
            End Sub)
    End Sub

    <Fact>
    Public Sub NakladkaGeoPackage_WracaZTejSamejWarstwyPliku()
        WFolderze(
            Sub(folder)
                Dim plik = CzytnikGeoPackageNakladkiTesty.UtworzPlik(folder, {637100, 487100, 637900, 487100, 637900, 487400, 637100, 487100})
                Dim zestaw As New ZestawNakladekWektorowych()
                For Each w In CzytnikGeoPackage.Warstwy(plik)
                    zestaw.Warstwy.Add(CzytnikGeoPackage.WczytajJakoNakladke(plik, w))
                Next
                zestaw.Warstwy(0).Styl.KolumnaEtykiety = "powierzchnia"
                Dim odczyt = PrzezZapis(New ZadanieEksportu With {.Plik = "C:\mapy\a.png", .NakladkiWektorowe = zestaw}).NakladkiWektorowe
                Assert.Equal(2, odczyt.Warstwy.Count)
                Assert.Equal(Json(zestaw), Json(odczyt))
                Assert.Single(odczyt.Warstwy.Single(Function(w) w.NazwaWarstwyGpkg = "dzialki").Poligony)
            End Sub)
    End Sub

    <Fact>
    Public Sub OpisMbtiles_JestTakiSamJakZOkna()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, "mapa.mbtiles", RodzajEksportu.MBTiles,
                    Sub(z)
                        z.PoziomMin = 15 : z.PoziomMax = 15
                        z.Metadane = Opis()
                    End Sub, a, b)
                Const opisy As String = "SELECT name, value FROM metadata ORDER BY name"
                Dim metadane = Wiersze(Path.Combine(b, "mapa.mbtiles"), opisy)
                Assert.Equal(Wiersze(Path.Combine(a, "mapa.mbtiles"), opisy), metadane)
                Assert.Contains(metadane, Function(w) w.Contains("Data pobrania: 2019-08-07") AndAlso w.Contains("Ortofotomapa Raster + Szlaki"))
                Assert.Contains("attribution|" & Opis().Atrybucja, metadane)
            End Sub)
    End Sub

    <Fact>
    Public Sub Kmz_ZHeksamiISiatkaKilometrowa_JestTakiSamJakZOkna()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, "mapa.kmz", RodzajEksportu.KmzGarmin,
                    Sub(z)
                        z.SiatkaHeksagonalna = Heksy()
                        z.SiatkaKilometrowa = New ParametrySiatkiKilometrowej With {
                            .KrokMetry = 250, .KolorLinii = Color.FromArgb(220, 20, 160, 60), .GruboscLiniiPx = 3.0F, .Opisy = OpisySiatkiArkusza.Brak}
                        z.Metadane = Opis()
                    End Sub, a, b)
                PorownajKmz(a, b, NazwyPlikow(b), "50")

                'obie siatki rzeczywiście są na mapie: bez każdej z nich kafle wyglądają inaczej
                For Each bezHeksow In {True, False}
                    Dim z = ZadanieOkna(sesja, Path.Combine(folder, $"bez_{bezHeksow}.kmz"), RodzajEksportu.KmzGarmin)
                    z.SiatkaHeksagonalna = If(bezHeksow, Nothing, Heksy())
                    z.SiatkaKilometrowa = If(bezHeksow, New ParametrySiatkiKilometrowej With {
                        .KrokMetry = 250, .KolorLinii = Color.FromArgb(220, 20, 160, 60), .GruboscLiniiPx = 3.0F, .Opisy = OpisySiatkiArkusza.Brak}, Nothing)
                    EksportMapy.EksportujBezpiecznie(z, Nothing, CancellationToken.None)
                    Assert.NotEqual(PierwszyKafelKmz(z.Plik), PierwszyKafelKmz(Path.Combine(b, "mapa.kmz")))
                Next
            End Sub)
    End Sub

    <Fact>
    Public Sub GeoTiffBezstratny_ZPrzezroczystymTlem_JestTakiSamJakZOkna()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, "arkusz.tif", RodzajEksportu.GeoTiff,
                    Sub(z)
                        z.FormatArkusza = FormatArkusza.GeoTiff
                        z.PiramidyGeoTiff = False
                        z.KaflePng = True
                        z.Zrodlo.BialePrzezroczyste = True
                    End Sub, a, b)
                'bez piramid i z tą samą kompresją pliki mają tę samą długość; piramidy dodałyby kolejne obrazy
                Assert.Equal(New FileInfo(Path.Combine(a, "arkusz.tif")).Length, New FileInfo(Path.Combine(b, "arkusz.tif")).Length)
                Assert.Equal(File.ReadAllText(Path.Combine(a, "arkusz.tfw")), File.ReadAllText(Path.Combine(b, "arkusz.tfw")))
                Dim obraz = PikselePliku(Path.Combine(b, "arkusz.tif"))
                Assert.Equal(PikselePliku(Path.Combine(a, "arkusz.tif")), obraz)
                Assert.Equal(0, (obraz(2 + 80 * Kolumn * Bok + 60) >> 24) And &HFF)
            End Sub)
    End Sub

    <Fact>
    Public Sub KmzZTomami_JestTakiSamJakZOkna()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim a As String = "", b As String = ""
                EksportujObaSposoby(folder, sesja, "mapa.kmz", RodzajEksportu.KmzGarmin,
                    Sub(z)
                        z.PodzialNaTomy = True
                        z.MaksKafli = 1
                        z.KolejnoscRysowania = 75
                        z.Metadane = Opis()
                    End Sub, a, b)
                Dim tomy = NazwyPlikow(b)
                Assert.True(tomy.Length > 1, String.Join(", ", tomy))
                PorownajKmz(a, b, tomy, "75")
            End Sub)
    End Sub

#End Region

#Region "Zmienione pliki i kolizje"

    <Theory>
    <InlineData(True)>
    <InlineData(False)>
    Public Sub ZmienionyLubUsunietySlad_WymagaDecyzjiBezMapy(usuniety As Boolean)
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim z = ZadanieOkna(sesja, Path.Combine(folder, "wynik", "arkusz.png"), RodzajEksportu.GeoTiff)
                z.FormatArkusza = FormatArkusza.Png
                z.PlikSladuWydruku = UtworzSlad(folder)
                Dim def = ZadanieKolejki(sesja, z)
                If usuniety Then
                    File.Delete(z.PlikSladuWydruku)
                Else
                    'sama data wystarczy: treść mogła się zmienić bez zmiany rozmiaru
                    File.SetLastWriteTimeUtc(z.PlikSladuWydruku, def.Eksport.SladArkusza.ZmienionoUtc.AddMinutes(1))
                End If
                Dim wynik = WykonajWKolejce(folder, def)
                Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, wynik.Stan)
                Assert.Contains("slad.gpx", wynik.KomunikatStanu)
                Assert.False(File.Exists(z.Plik))
            End Sub)
    End Sub

    <Theory>
    <InlineData(True)>
    <InlineData(False)>
    Public Sub ZmienionaLubUsunietaNakladka_WymagaDecyzjiBezMapy(usunieta As Boolean)
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim z = ZadanieOkna(sesja, Path.Combine(folder, "wynik", "mapa.kmz"), RodzajEksportu.KmzGarmin)
                z.NakladkiWektorowe = Nakladki(folder)
                Dim plik = z.NakladkiWektorowe.Warstwy(0).SciezkaPliku
                Dim def = ZadanieKolejki(sesja, z)
                If usunieta Then
                    File.Delete(plik)
                Else
                    File.SetLastWriteTimeUtc(plik, def.Eksport.NakladkiWektorowe(0).Plik.ZmienionoUtc.AddMinutes(1))
                End If
                Dim wynik = WykonajWKolejce(folder, def)
                Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, wynik.Stan)
                Assert.Contains("nakladka.gpx", wynik.KomunikatStanu)
                Assert.Contains("Moja trasa", wynik.KomunikatStanu)
                Assert.False(File.Exists(z.Plik))
            End Sub)
    End Sub

    ''' <summary>Ukryta nakładka nie trafia na mapę, więc brak jej pliku nie może zatrzymać zadania.</summary>
    <Fact>
    Public Sub UkrytaNakladkaBezPliku_NieZatrzymujeZadania()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim z = ZadanieOkna(sesja, Path.Combine(folder, "wynik", "mapa.kmz"), RodzajEksportu.KmzGarmin)
                z.NakladkiWektorowe = Nakladki(folder)
                z.NakladkiWektorowe.Warstwy(0).Widoczna = False
                File.Delete(z.NakladkiWektorowe.Warstwy(0).SciezkaPliku)
                Dim wynik = WykonajWKolejce(folder, ZadanieKolejki(sesja, z))
                Assert.True(File.Exists(z.Plik), wynik.KomunikatStanu)
            End Sub)
    End Sub

    ''' <summary>Okno rysuje obiekty z pamięci. Plik zmieniony między wczytaniem a dodaniem do kolejki dałby inną mapę.</summary>
    <Fact>
    Public Sub NakladkaZmienionaPoWczytaniuWOknie_NieTrafiaDoKolejki()
        WFolderze(
            Sub(folder)
                Dim z As New ZadanieEksportu With {.Plik = Path.Combine(folder, "a.png"), .NakladkiWektorowe = Nakladki(folder)}
                Dim plik = z.NakladkiWektorowe.Warstwy(0).SciezkaPliku
                File.AppendAllText(plik, " ")
                Assert.Contains(plik, Assert.Throws(Of IOException)(Sub() PrzygotowanieZadania.UtworzParametryEksportu(z)).Message)
                File.Delete(plik)
                Assert.Throws(Of FileNotFoundException)(Sub() PrzygotowanieZadania.UtworzParametryEksportu(z))
            End Sub)
    End Sub

    Private Shared Sub ZmienFolderNakladki(folder As String, zmiana As String)
        Dim plikConf = Path.Combine(folder, "conf.txt")
        Select Case zmiana
            Case "usuniety folder" : Directory.Delete(folder, True)
            Case "brak conf.txt" : File.Delete(plikConf)
            Case "brak segmentu" : File.Delete(Directory.GetFiles(folder, "*.png")(0))
            Case "inny obszar", "inna skala", "inny uklad"
                Dim conf = KonfiguracjaSesji.Wczytaj(plikConf, NarzedziaTekstu.KodowanieSystemowe())
                If zmiana = "inny obszar" Then conf.XDol = "487010"
                If zmiana = "inna skala" Then conf.RozmiarPiksela = "2.5"
                If zmiana = "inny uklad" Then conf.UkladEpsg = 2177
                conf.Zapisz(plikConf, NarzedziaTekstu.KodowanieSystemowe())
            Case Else : Throw New ArgumentException(zmiana)
        End Select
    End Sub

    <Theory>
    <InlineData("usuniety folder")>
    <InlineData("brak conf.txt")>
    <InlineData("brak segmentu")>
    <InlineData("inny obszar")>
    <InlineData("inna skala")>
    <InlineData("inny uklad")>
    Public Sub ZmienionyFolderNakladkiSesji_WymagaDecyzjiBezMapy(zmiana As String)
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim z = ZadanieZNakladkamiSesji(folder)
                Dim def = ZadanieKolejki(sesja, z)
                ZmienFolderNakladki(Path.Combine(folder, "nakladka_a"), zmiana)
                Dim wynik = WykonajWKolejce(folder, def)
                Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, wynik.Stan)
                Assert.Contains(Path.Combine(folder, "nakladka_a"), wynik.KomunikatStanu)
                Assert.Contains("Drogi Raster", wynik.KomunikatStanu)
                Assert.False(File.Exists(z.Plik))
            End Sub)
    End Sub

    <Theory>
    <InlineData("usuniety folder")>
    <InlineData("inna skala")>
    Public Sub NakladkaSesjiZmienionaPodczasPobierania_WymagaDecyzjiBezMapy(zmiana As String)
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                Dim z = ZadanieZNakladkamiSesji(folder)
                Dim def = ZadanieKolejki(sesja, z)
                def.RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj
                def.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Orto", .Nazwa = "Orto", .Adres = "https://example.invalid/wms"})
                Dim pobrano = False
                Dim wynik = WykonajWKolejce(folder, def, pobieranie:=
                    Function(d, postep, token)
                        pobrano = True
                        UtworzSesje(d.FolderSesji)
                        Dim nakladka = Path.Combine(folder, "nakladka_a")
                        If zmiana = "usuniety folder" Then
                            'blokada współdzielona trzyma otwarty plik w folderze, więc usunąć da się tylko resztę
                            For Each p In Directory.GetFiles(nakladka).Where(Function(x) Not x.EndsWith(".lock", StringComparison.Ordinal))
                                File.Delete(p)
                            Next
                        Else
                            ZmienFolderNakladki(nakladka, zmiana)
                        End If
                        Return Task.FromResult(New WynikPobierania With {.Wszystkie = Wierszy * Kolumn})
                    End Function)
                Assert.True(pobrano, wynik.KomunikatStanu)
                Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, wynik.Stan)
                Assert.Contains(Path.Combine(folder, "nakladka_a"), wynik.KomunikatStanu)
                Assert.False(File.Exists(z.Plik))
            End Sub)
    End Sub

    ''' <summary>Nakładka z kryciem 0 nie trafia na mapę, więc brak jej folderu nie może zatrzymać zadania.</summary>
    <Fact>
    Public Sub NiewidocznaNakladkaSesjiBezFolderu_NieZatrzymujeZadania()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim z = ZadanieZNakladkamiSesji(folder)
                z.Nakladki(0).Krycie = 0
                Dim def = ZadanieKolejki(sesja, z)
                Directory.Delete(Path.Combine(folder, "nakladka_a"), True)
                Dim wynik = WykonajWKolejce(folder, def)
                Assert.True(File.Exists(z.Plik), wynik.KomunikatStanu)
                Assert.False(Directory.Exists(Path.Combine(folder, "nakladka_a")))
            End Sub)
    End Sub

    <Fact>
    Public Sub FolderyNakladekSesji_SaZablokowaneIPowiazaneZWynikiem()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja"), nakladkaA = Path.Combine(folder, "nakladka_a"), nakladkaB = Path.Combine(folder, "nakladka_b")
                UtworzSesje(sesja)
                Dim z = ZadanieZNakladkamiSesji(folder)
                Dim stany As New List(Of Boolean)
                Dim rejestr As New RejestrPowiazanEksportow(Path.Combine(folder, "biblioteka"))
                Dim poprzedni = RejestrPowiazanEksportow.DomyslnyRejestr
                RejestrPowiazanEksportow.DomyslnyRejestr = rejestr
                Try
                    Dim wynik = WykonajWKolejce(folder, ZadanieKolejki(sesja, z), eksport:=
                        Function(d, postep, token)
                            For Each f In {nakladkaA, nakladkaB}
                                For Each tryb In {TrybBlokadyZasobu.Wylaczny, TrybBlokadyZasobu.Wspoldzielony}
                                    Using b = BlokadyZasobow.SprobujUzyskacSzczegolowo(f, tryb)
                                        stany.Add(b.CzySukces)
                                    End Using
                                Next
                            Next
                            File.WriteAllText(d.Eksport.PlikDocelowy, "mapa")
                            Return {d.Eksport.PlikDocelowy}
                        End Function)
                    Assert.Equal(StanZadaniaKolejki.Gotowe, wynik.Stan)
                Finally
                    RejestrPowiazanEksportow.DomyslnyRejestr = poprzedni
                End Try
                'inna operacja może czytać folder nakładki, ale nie może go zmieniać
                Assert.Equal({False, True, False, True}, stany)
                Assert.Equal({nakladkaA, nakladkaB, sesja}.Select(AddressOf ZarzadcaLokalizacji.NormalizujSciezke).OrderBy(Function(s) s, StringComparer.Ordinal),
                             rejestr.PobierzDlaWyniku(z.Plik).FolderySesjiZrodlowych.OrderBy(Function(s) s, StringComparer.Ordinal))
                For Each f In {nakladkaA, nakladkaB}
                    Using b = BlokadyZasobow.SprobujUzyskacSzczegolowo(f, TrybBlokadyZasobu.Wylaczny)
                        Assert.True(b.CzySukces, "Kolejka nie zwolniła blokady: " & f)
                    End Using
                Next
            End Sub)
    End Sub

    <Fact>
    Public Sub SladZmienionyPodczasPobierania_WymagaDecyzjiBezMapy()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                Dim z = ZadanieOkna(sesja, Path.Combine(folder, "wynik", "arkusz.png"), RodzajEksportu.GeoTiff)
                z.FormatArkusza = FormatArkusza.Png
                z.PlikSladuWydruku = UtworzSlad(folder)
                Dim def = ZadanieKolejki(sesja, z)
                def.RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj
                def.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Orto", .Nazwa = "Orto", .Adres = "https://example.invalid/wms"})
                Dim wynik = WykonajWKolejce(folder, def, pobieranie:=
                    Function(d, postep, token)
                        UtworzSesje(d.FolderSesji)
                        File.AppendAllText(z.PlikSladuWydruku, " ")
                        Return Task.FromResult(New WynikPobierania With {.Wszystkie = Wierszy * Kolumn})
                    End Function)
                Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, wynik.Stan)
                Assert.Contains("slad.gpx", wynik.KomunikatStanu)
                Assert.False(File.Exists(z.Plik))
            End Sub)
    End Sub

    <Theory>
    <InlineData(RodzajEksportu.GeoTiff, "mapa.tif", "mapa.tfw")>
    <InlineData(RodzajEksportu.GeoTiff, "mapa.tif", "mapa.prj")>
    <InlineData(RodzajEksportu.GeoTiff, "mapa.tif", "mapa.kml")>
    <InlineData(RodzajEksportu.KmzGarmin, "mapa.kmz", "mapa_tom01_z_03.kmz")>
    Public Sub IstniejacyPlikObokMapy_ZatrzymujeZadaniePrzedEksportem(rodzaj As RodzajEksportu, nazwa As String, istniejacy As String)
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                Dim z = ZadanieOkna(sesja, Path.Combine(folder, nazwa), rodzaj)
                z.PodzialNaTomy = True
                z.Georeferencja = New OpcjeGeoreferencji With {.WorldFile = True, .Kml = True}
                File.WriteAllText(Path.Combine(folder, istniejacy), "plik użytkownika")
                Dim eksportowano = False
                Dim wynik = WykonajWKolejce(folder, ZadanieKolejki(sesja, z), eksport:=
                    Function(d, postep, token)
                        eksportowano = True
                        Return Array.Empty(Of String)()
                    End Function)
                Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, wynik.Stan)
                Assert.Contains(istniejacy, wynik.KomunikatStanu)
                Assert.False(eksportowano)
                Assert.Equal("plik użytkownika", File.ReadAllText(Path.Combine(folder, istniejacy)))
            End Sub)
    End Sub

    ''' <summary>Ta sama mapa jako PNG, JPEG i GeoPDF: wspólny plik .prj nie zatrzymuje kolejnych zadań.</summary>
    <Fact>
    Public Sub ArkuszeWKilkuFormatach_MajaWspolnyPrj()
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja")
                UtworzSesje(sesja)
                For Each para In {(FormatArkusza.Png, "mapa.png"), (FormatArkusza.GeoPdf, "mapa.pdf"), (FormatArkusza.Jpeg, "mapa.jpg")}
                    Dim z = ZadanieOkna(sesja, Path.Combine(folder, "wynik", para.Item2), RodzajEksportu.GeoTiff)
                    z.FormatArkusza = para.Item1
                    Dim wynik = WykonajWKolejce(folder, ZadanieKolejki(sesja, z))
                    Assert.True(StanZadaniaKolejki.Gotowe = wynik.Stan, para.Item2 & ": " & wynik.KomunikatStanu)
                    Assert.True(File.Exists(z.Plik))
                Next
                Assert.True(File.Exists(Path.Combine(folder, "wynik", "mapa.prj")))
            End Sub)
    End Sub

    ''' <summary>Lista nazw sprawdzanych przed eksportem musi odpowiadać plikom, które eksport naprawdę tworzy.</summary>
    <Theory>
    <InlineData(FormatArkusza.GeoTiff)>
    <InlineData(FormatArkusza.Jpeg)>
    <InlineData(FormatArkusza.Png)>
    <InlineData(FormatArkusza.GeoPdf)>
    Public Sub NazwyPlikowGeoreferencji_OdpowiadajaPlikomZEksportu(format As FormatArkusza)
        WFolderze(
            Sub(folder)
                Dim sesja = Path.Combine(folder, "sesja"), wynik = Path.Combine(folder, "wynik")
                UtworzSesje(sesja)
                Directory.CreateDirectory(wynik)
                Dim rozszerzenie = ZapisRastra.Rozszerzenie(format)
                Dim z = ZadanieOkna(sesja, Path.Combine(wynik, "a." & rozszerzenie), RodzajEksportu.GeoTiff)
                z.FormatArkusza = format
                z.Georeferencja = New OpcjeGeoreferencji With {.Map = True, .Gmi = True, .WldPoints = True, .WorldFile = True, .Kml = True, .Tab = True}
                EksportMapy.EksportujBezpiecznie(z, Nothing, CancellationToken.None)
                Dim oczekiwane = ZapisGeoreferencji.NazwyPlikow("a", rozszerzenie, z.Georeferencja).Append("a." & rozszerzenie)
                Assert.Equal(oczekiwane.OrderBy(Function(n) n, StringComparer.Ordinal), NazwyPlikow(wynik))
            End Sub)
    End Sub

#End Region

End Class

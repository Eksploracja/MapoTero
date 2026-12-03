Option Strict On
Option Explicit On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Runtime.InteropServices
Imports MapoTero.Core
Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Xml.Linq

''' <summary>
''' Typ układu siatki kilometrowej nanoszonej wyłącznie na scalone arkusze do druku / GeoTIFF.
''' </summary>
Public Enum UkladSiatkiWydruku
    Puwg1992 = 2180
    Pl2000Auto = SiatkaKilometrowa.KodPl2000Auto
    UtmAuto = SiatkaKilometrowa.KodUtmAuto
    Utm33N = 32633
    Utm34N = 32634
    Utm35N = 32635
    Pl2000Strefa5 = 2176
    Pl2000Strefa6 = 2177
    Pl2000Strefa7 = 2178
    Pl2000Strefa8 = 2179
    Wgs84Geograficzna = SiatkaKilometrowa.KodWgs84
End Enum

''' <summary>
''' Konfiguracja rysowania siatki kilometrowej z opisem współrzędnych na marginesach arkusza.
''' </summary>
Public Enum OpisySiatkiArkusza
    GoraILewa
    WszystkieKrawedzie
    Brak
End Enum

Public NotInheritable Class ParametrySiatkiKilometrowej
    Public Property UkladSiatki As UkladSiatkiWydruku = UkladSiatkiWydruku.Puwg1992
    Public Property KrokMetry As Integer = 1000
    Public Property KrokSekundy As Integer = 0
    Public Property TylkoRamka As Boolean
    Public Property BialyMarginesMm As Double
    Public Property StylRamki As StylRamkiSiatki = StylRamkiSiatki.CienkaLinia
    Public Property StopkaRedakcyjna As Boolean = False
    Public Property TytulStopki As String = ""
    Public Property TrybMieszania As TrybMieszania
    Public Property KolorLinii As Color = Color.FromArgb(165, 25, 65, 130)
    Public Property GruboscLiniiPx As Single = 1.5F
    Public Property RozmiarCzcionkiPt As Single = 9.0F
    Public Property Opisy As OpisySiatkiArkusza = OpisySiatkiArkusza.GoraILewa
    Public Property OpisujPelneMetry As Boolean = False
    Public Property MarginesEtykietPx As Integer = 10

    Public Function Kopia() As ParametrySiatkiKilometrowej
        Return New ParametrySiatkiKilometrowej With {
            .UkladSiatki = UkladSiatki,
            .KrokMetry = KrokMetry,
            .KrokSekundy = KrokSekundy,
            .TylkoRamka = TylkoRamka,
            .BialyMarginesMm = BialyMarginesMm,
            .StylRamki = StylRamki,
            .StopkaRedakcyjna = StopkaRedakcyjna,
            .TytulStopki = TytulStopki,
            .TrybMieszania = TrybMieszania,
            .KolorLinii = KolorLinii,
            .GruboscLiniiPx = GruboscLiniiPx,
            .RozmiarCzcionkiPt = RozmiarCzcionkiPt,
            .Opisy = Opisy,
            .OpisujPelneMetry = OpisujPelneMetry,
            .MarginesEtykietPx = MarginesEtykietPx
        }
    End Function

    Public Shared Function DomyslnaDlaAtlasu() As ParametrySiatkiKilometrowej
        Return New ParametrySiatkiKilometrowej With {
            .UkladSiatki = UkladSiatkiWydruku.Puwg1992,
            .KrokMetry = 0,
            .KrokSekundy = 0,
            .TylkoRamka = True,
            .BialyMarginesMm = 0,
            .StylRamki = StylRamkiSiatki.CienkaLinia,
            .StopkaRedakcyjna = False,
            .TytulStopki = "",
            .TrybMieszania = TrybMieszania.Zwykly,
            .KolorLinii = Color.FromArgb(115, 28, 58, 87),
            .GruboscLiniiPx = 1.0F,
            .RozmiarCzcionkiPt = 6.0F,
            .Opisy = OpisySiatkiArkusza.WszystkieKrawedzie,
            .OpisujPelneMetry = True
        }
    End Function
End Class

''' <summary>
''' Konfiguracja stylu trasy GPX/KML nanoszonej na papierowy arkusz do druku.
''' </summary>
Public NotInheritable Class StylSladuWydruku
    Public Property KolorWypelnienia As Color = Color.FromArgb(225, 215, 25, 40)
    Public Property KolorObwiedni As Color = Color.FromArgb(235, 255, 255, 255)
    Public Property GruboscLiniiPx As Single = 4.0F
    Public Property RysujZnacznikiStartKoniec As Boolean = True
End Class

''' <summary>
''' Opis prostokąta terenowego scalonego arkusza w jednostkach arkusza (lewy-górny narożnik i rozmiar piksela w poziomie/pionie).
''' </summary>
Public NotInheritable Class ZakresArkusza
    Public Property SzerokoscPx As Integer
    Public Property WysokoscPx As Integer
    Public Property LewyEastingM As Double
    Public Property GornyNorthingM As Double
    Public Property RozmiarPikselaXM As Double
    Public Property RozmiarPikselaYM As Double

    Public Property RozmiarPikselaM As Double
        Get
            Return If(RozmiarPikselaXM > 0, RozmiarPikselaXM, RozmiarPikselaYM)
        End Get
        Set(value As Double)
            RozmiarPikselaXM = value
            RozmiarPikselaYM = value
        End Set
    End Property

    Public ReadOnly Property PrawyEastingM As Double
        Get
            Return LewyEastingM + (SzerokoscPx * RozmiarPikselaXM)
        End Get
    End Property

    Public ReadOnly Property DolnyNorthingM As Double
        Get
            Return GornyNorthingM - (WysokoscPx * RozmiarPikselaYM)
        End Get
    End Property

    Public Function MetryNaPiksel(eastingM As Double, northingM As Double) As PointF
        Dim rx As Double = If(RozmiarPikselaXM > 0, RozmiarPikselaXM, 1.0)
        Dim ry As Double = If(RozmiarPikselaYM > 0, RozmiarPikselaYM, rx)
        Dim px As Single = CSng((eastingM - LewyEastingM) / rx)
        Dim py As Single = CSng((GornyNorthingM - northingM) / ry)
        Return New PointF(px, py)
    End Function
End Class

''' <summary>
''' Moduł rysowania wektorowej siatki kilometrowej (PUWG-92 / UTM) oraz opcjonalnego śladu GPX/KML
''' wyłącznie na scalonych arkuszach do druku lub plikach GeoTIFF (.NET 10).
''' Wspiera przesunięcie pionowe (offsetPasaY) dla strumieniowego scalania pasami.
''' </summary>
Public NotInheritable Class RendererNakladekWydruku

    ''' <summary>Nakłada grafikę w pasach, korzystając z tych samych trybów co warstwy rastrowe.</summary>
    Public Shared Sub NalozZTrybem(cel As Bitmap, tryb As TrybMieszania, rysuj As Action(Of Graphics, Rectangle))
        If tryb = TrybMieszania.Zwykly Then
            Using g = Graphics.FromImage(cel)
                rysuj(g, New Rectangle(Point.Empty, cel.Size))
            End Using
            Return
        End If
        Dim szer = cel.Width
        Dim wysokoscPasa = Math.Max(1, (8 * 1024 * 1024) \ (szer * 4))
        Dim tlo(szer - 1) As Integer, linie(szer - 1) As Integer
        For y = 0 To cel.Height - 1 Step wysokoscPasa
            Dim pole As New Rectangle(0, y, szer, Math.Min(wysokoscPasa, cel.Height - y))
            Using nakladka As New Bitmap(szer, pole.Height, PixelFormat.Format32bppArgb)
                If cel.HorizontalResolution > 0 AndAlso cel.VerticalResolution > 0 Then
                    nakladka.SetResolution(cel.HorizontalResolution, cel.VerticalResolution)
                End If
                Using g = Graphics.FromImage(nakladka)
                    g.TranslateTransform(0, -y)
                    g.SmoothingMode = SmoothingMode.AntiAlias
                    rysuj(g, pole)
                End Using
                Dim daneLinii = nakladka.LockBits(New Rectangle(0, 0, szer, pole.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb)
                Try
                    Dim daneCelu = cel.LockBits(pole, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb)
                    Try
                        For i = 0 To pole.Height - 1
                            Marshal.Copy(IntPtr.Add(daneLinii.Scan0, i * daneLinii.Stride), linie, 0, szer)
                            Dim adresTla = IntPtr.Add(daneCelu.Scan0, i * daneCelu.Stride)
                            Marshal.Copy(adresTla, tlo, 0, szer)
                            For x = 0 To szer - 1
                                Dim argb = linie(x)
                                Dim alfa = (argb >> 24) And 255
                                If alfa = 0 Then Continue For
                                tlo(x) = EksportMapy.NalozPikselZTrybem(tlo(x), (argb >> 16) And 255, (argb >> 8) And 255,
                                                                      argb And 255, alfa / 255.0, tryb)
                            Next
                            Marshal.Copy(tlo, 0, adresTla, szer)
                        Next
                    Finally
                        cel.UnlockBits(daneCelu)
                    End Try
                Finally
                    nakladka.UnlockBits(daneLinii)
                End Try
            End Using
        Next
    End Sub

    Public Shared Function DpiOpisowArkusza(szerPx As Integer, wysPx As Integer) As Double
        Return Math.Clamp(Math.Min(szerPx, wysPx) / 6.0, 96.0, RamkaArkusza.DpiZapisu)
    End Function

    ''' <summary>
    ''' Szerokość wschód-zachód zakresu siatki z <see cref="PrzygotujSiatkeKilometrowa"/> bez zapasu, który ta funkcja
    ''' dodaje z każdej strony. Krok siatki dobierany z szerokości z zapasem wychodził o stopień za duży (MT-042).
    ''' </summary>
    Public Shared Function SzerokoscSiatkiBezZapasu(zakres As Tuple(Of Double, Double, Double, Double), parametry As ParametrySiatkiKilometrowej) As Double
        If zakres Is Nothing Then Return 0
        Dim szerE = Math.Abs(zakres.Item2 - zakres.Item1)
        Dim zapas As Double = 0
        If parametry IsNot Nothing AndAlso parametry.KrokMetry > 0 Then
            zapas = parametry.KrokMetry
        Else
            ' zapas = DobierzKrokSiatki(większa rozpiętość bez zapasu) - jedyny krok k spełniający ten warunek
            Dim rozpietosc = Math.Max(szerE, Math.Abs(zakres.Item4 - zakres.Item3))
            For Each k In KrokiSiatki
                If rozpietosc - 2 * k > 0 AndAlso DobierzKrokSiatki(New ZakresArkusza(), rozpietosc - 2 * k) = k Then zapas = k : Exit For
            Next
        End If
        Return Math.Max(0, szerE - 2 * zapas)
    End Function

    Private Shared ReadOnly KrokiSiatki As Integer() = {100, 250, 500, 1000, 2000, 5000, 10000}

    Public Shared Function DobierzKrokSiatki(arkusz As ZakresArkusza, Optional szerokoscM As Double = 0) As Integer
        Dim szerokosc As Double = If(szerokoscM > 0, szerokoscM, arkusz.SzerokoscPx * arkusz.RozmiarPikselaM)
        Dim docelowy As Double = szerokosc / 8.0
        Dim kroki As Integer() = {100, 250, 500, 1000, 2000, 5000, 10000}

        For Each k As Integer In kroki
            If k >= docelowy Then Return k
        Next
        Return 10000
    End Function

    Public Shared Function PrzygotujSiatkeKilometrowa(ukladArkusza As UkladWspolrzednych, zasieg As Zasieg,
                                                      parametry As ParametrySiatkiKilometrowej) As (
        Przelicz As Func(Of Double, Double, (E As Double, N As Double)), Zakres As Tuple(Of Double, Double, Double, Double))
        If parametry Is Nothing Then Return (Nothing, Nothing)
        If parametry.UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna Then
            If ukladArkusza.Geograficzny Then Return (Nothing, Nothing)
            Dim przeliczGeo As Func(Of Double, Double, (E As Double, N As Double)) =
                Function(lon, lat)
                    Dim ark = ukladArkusza.ZWgs84(New PunktGeo(lat, lon))
                    Return (E:=ark.Y, N:=ark.X)
                End Function
            Dim srodek = zasieg.Srodek
            Dim probki = {
                zasieg.LewyGorny, zasieg.PrawyGorny, zasieg.PrawyDolny, zasieg.LewyDolny,
                New PunktXY(srodek.X, zasieg.YLewy), New PunktXY(srodek.X, zasieg.YPrawy),
                New PunktXY(zasieg.XGora, srodek.Y), New PunktXY(zasieg.XDol, srodek.Y)
            }
            Dim wGeo = probki.Select(Function(p) ukladArkusza.DoWgs84(p)).ToArray()
            Dim minLon = wGeo.Min(Function(p) p.Dlugosc), maxLon = wGeo.Max(Function(p) p.Dlugosc)
            Dim minLat = wGeo.Min(Function(p) p.Szerokosc), maxLat = wGeo.Max(Function(p) p.Szerokosc)
            Dim krokSek = If(parametry.KrokSekundy > 0, parametry.KrokSekundy, SiatkaKilometrowa.DobierzKrokKatowySekundy(Math.Max(maxLon - minLon, maxLat - minLat)))
            Dim zapasStopnie = krokSek / 3600.0
            Return (przeliczGeo, Tuple.Create(minLon - zapasStopnie, maxLon + zapasStopnie, minLat - zapasStopnie, maxLat + zapasStopnie))
        End If

        Dim ukladSiatki = SiatkaKilometrowa.RozwiazUklad(CInt(parametry.UkladSiatki), ukladArkusza, ukladArkusza.DoWgs84(zasieg.Srodek))
        If ukladArkusza.Epsg = ukladSiatki.Epsg Then Return (Nothing, Nothing)

        Dim przelicz As Func(Of Double, Double, (E As Double, N As Double)) =
            Function(easting, northing)
                Dim ark = ukladSiatki.PrzeliczDo(ukladArkusza, New PunktXY(northing, easting))
                Return (E:=ark.Y, N:=ark.X)
            End Function
        Dim srodekX = zasieg.Srodek.X
        Dim punkty = {zasieg.LewyGorny, zasieg.PrawyGorny, zasieg.PrawyDolny, zasieg.LewyDolny,
                      New PunktXY(srodekX, zasieg.YLewy), New PunktXY(srodekX, zasieg.YPrawy)}
        Dim wSiatce = punkty.Select(Function(p) ukladArkusza.PrzeliczDo(ukladSiatki, p)).ToArray()
        Dim minE = wSiatce.Min(Function(p) p.Y), maxE = wSiatce.Max(Function(p) p.Y)
        Dim minN = wSiatce.Min(Function(p) p.X), maxN = wSiatce.Max(Function(p) p.X)
        Dim zapas = If(parametry.KrokMetry > 0, parametry.KrokMetry, DobierzKrokSiatki(New ZakresArkusza(), Math.Max(maxE - minE, maxN - minN)))
        Return (przelicz, Tuple.Create(minE - zapas, maxE + zapas, minN - zapas, maxN + zapas))
    End Function

    Public Shared Sub NalozSiatkeKilometrowa(cel As Bitmap, arkusz As ZakresArkusza, parametry As ParametrySiatkiKilometrowej,
                                               Optional offsetPasaY As Integer = 0,
                                               Optional przelicz As Func(Of Double, Double, (E As Double, N As Double)) = Nothing,
                                               Optional zakres As Tuple(Of Double, Double, Double, Double) = Nothing,
                                               Optional rysujOpisy As Boolean = True,
                                               Optional dpiOpisow As Double = 0)
        If parametry.TylkoRamka Then Return
        If parametry.TrybMieszania = TrybMieszania.Zwykly Then
            Using g = Graphics.FromImage(cel)
                RysujSiatkeKilometrowa(g, arkusz, parametry, offsetPasaY, przelicz, zakres, rysujOpisy:=rysujOpisy, dpiOpisow:=dpiOpisow)
            End Using
            Return
        End If

        NalozZTrybem(cel, parametry.TrybMieszania,
            Sub(g, pas) RysujSiatkeKilometrowa(g, arkusz, parametry, offsetPasaY, przelicz, zakres, rysujOpisy:=False, dpiOpisow:=dpiOpisow))
        If rysujOpisy AndAlso parametry.Opisy <> OpisySiatkiArkusza.Brak Then
            Using g = Graphics.FromImage(cel)
                RysujSiatkeKilometrowa(g, arkusz, parametry, offsetPasaY, przelicz, zakres, rysujLinie:=False, dpiOpisow:=dpiOpisow)
            End Using
        End If
    End Sub

    Public Shared Sub RysujSiatkeKilometrowa(
        g As Graphics, arkusz As ZakresArkusza, parametry As ParametrySiatkiKilometrowej,
        Optional offsetPasaY As Integer = 0,
        Optional przeliczZUkSiatkiNaArkusz As Func(Of Double, Double, (E As Double, N As Double)) = Nothing,
        Optional zakresMetrowySiatki As Tuple(Of Double, Double, Double, Double) = Nothing,
        Optional rysujLinie As Boolean = True, Optional rysujOpisy As Boolean = True,
        Optional dpiOpisow As Double = 0)

        Dim czyGeo = (parametry.UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna)
        Dim minE = If(zakresMetrowySiatki?.Item1, arkusz.LewyEastingM)
        Dim maxE = If(zakresMetrowySiatki?.Item2, arkusz.PrawyEastingM)
        Dim minN = If(zakresMetrowySiatki?.Item3, arkusz.DolnyNorthingM)
        Dim maxN = If(zakresMetrowySiatki?.Item4, arkusz.GornyNorthingM)
        Dim krok = 0
        Dim krokSek = 0
        Dim pokazSek = False
        If czyGeo Then
            Dim rozpietoscGeo = Math.Max(maxE - minE, maxN - minN)
            krokSek = If(parametry.KrokSekundy > 0, parametry.KrokSekundy, SiatkaKilometrowa.DobierzKrokKatowySekundy(rozpietoscGeo))
            krokSek = SiatkaKilometrowa.OgraniczGestoscKrokuKatowego(krokSek, rozpietoscGeo)
            pokazSek = (krokSek < 60 OrElse krokSek Mod 60 <> 0)
        Else
            Dim rozpietosc = SzerokoscSiatkiBezZapasu(zakresMetrowySiatki, parametry)
            krok = If(parametry.KrokMetry > 0, parametry.KrokMetry, DobierzKrokSiatki(arkusz, rozpietosc))
            krok = SiatkaKilometrowa.OgraniczGestoscKroku(krok, Math.Max(maxE - minE, maxN - minN))
        End If
        Dim granice As New RectangleF(0, 0, arkusz.SzerokoscPx, arkusz.WysokoscPx)
        Dim etykiety As New List(Of EtykietaArkusza)
        Dim skalaOpisow = If(dpiOpisow > 0, CSng(dpiOpisow / 96.0), 1.0F)
        Dim rozmiarCzcionkiPx = CSng(parametry.RozmiarCzcionkiPt * If(dpiOpisow > 0, dpiOpisow, CDbl(g.DpiY)) / 72.0)
        Dim marginesEtykiet = CInt(Math.Round(parametry.MarginesEtykietPx * skalaOpisow))
        Dim stan = g.Save()
        Try
            g.SmoothingMode = SmoothingMode.AntiAlias
            If offsetPasaY <> 0 Then g.TranslateTransform(0, -CSng(offsetPasaY))
            Using pioro As New Pen(parametry.KolorLinii, parametry.GruboscLiniiPx),
                  czcionka As New Font("Segoe UI", rozmiarCzcionkiPx, FontStyle.Regular, GraphicsUnit.Pixel)
                For Each pionowa In {True, False}
                    Dim poczatek = If(pionowa, minE, minN)
                    Dim koniec = If(pionowa, maxE, maxN)
                    If czyGeo Then
                        Dim idxOd = CLng(Math.Floor(poczatek * 3600.0 / krokSek))
                        Dim idxDo = CLng(Math.Ceiling(koniec * 3600.0 / krokSek))
                        For idx As Long = idxOd To idxDo
                            Dim wartosc = idx * (krokSek / 3600.0)
                            Dim punkty = PunktyLiniiSiatki(arkusz, wartosc, pionowa,
                                                          If(pionowa, minN, minE), If(pionowa, maxN, maxE), przeliczZUkSiatkiNaArkusz)
                            If punkty.Length = 0 Then Continue For
                            If rysujLinie Then g.DrawLines(pioro, punkty)
                            If rysujOpisy AndAlso parametry.Opisy <> OpisySiatkiArkusza.Brak Then
                                Dim etykieta = SiatkaKilometrowa.FormatujWspolrzednaGeo(wartosc, pionowa, pokazSek)
                                Dim rozmiar = g.MeasureString(etykieta, czcionka)
                                DodajEtykiete(etykiety, punkty, granice, pionowa, False, etykieta, rozmiar, marginesEtykiet)
                                If parametry.Opisy = OpisySiatkiArkusza.WszystkieKrawedzie Then
                                    DodajEtykiete(etykiety, punkty, granice, pionowa, True, etykieta, rozmiar, marginesEtykiet)
                                End If
                            End If
                        Next
                    Else
                        For wartosc As Double = Math.Floor(poczatek / krok) * krok To Math.Ceiling(koniec / krok) * krok Step krok
                            Dim punkty = PunktyLiniiSiatki(arkusz, wartosc, pionowa,
                                                          If(pionowa, minN, minE), If(pionowa, maxN, maxE), przeliczZUkSiatkiNaArkusz)
                            If punkty.Length = 0 Then Continue For
                            If rysujLinie Then g.DrawLines(pioro, punkty)
                            If rysujOpisy AndAlso parametry.Opisy <> OpisySiatkiArkusza.Brak Then
                                Dim etykieta = FormatujOpisRamki(wartosc, pionowa, parametry.OpisujPelneMetry)
                                Dim rozmiar = g.MeasureString(etykieta, czcionka)
                                DodajEtykiete(etykiety, punkty, granice, pionowa, False, etykieta, rozmiar, marginesEtykiet)
                                If parametry.Opisy = OpisySiatkiArkusza.WszystkieKrawedzie Then
                                    DodajEtykiete(etykiety, punkty, granice, pionowa, True, etykieta, rozmiar, marginesEtykiet)
                                End If
                            End If
                        Next
                    End If
                Next
                Dim zajete As New List(Of RectangleF)
                For Each etykieta In etykiety.OrderBy(Function(e) e.OdSrodka)
                    ' Wybór jest identyczny w każdym pasie, także gdy w danym pasie widać tylko część tekstu.
                    Dim pole = RectangleF.Inflate(etykieta.Pole, 4 * skalaOpisow, 3 * skalaOpisow)
                    If Not granice.Contains(pole) OrElse zajete.Any(Function(p) p.IntersectsWith(pole)) Then Continue For
                    zajete.Add(pole)
                    RysujEtykieteZObwiednia(g, etykieta.Tekst, czcionka, etykieta.Pole.X, etykieta.Pole.Y, skalaOpisow)
                Next
            End Using
        Finally
            g.Restore(stan)
        End Try
    End Sub

    Friend Shared Function PunktyLiniiSiatki(arkusz As ZakresArkusza, wartosc As Double, pionowa As Boolean,
                                               zakresOd As Double, zakresDo As Double,
                                               przelicz As Func(Of Double, Double, (E As Double, N As Double))) As PointF()
        If przelicz Is Nothing Then
            Dim p = arkusz.MetryNaPiksel(If(pionowa, wartosc, arkusz.LewyEastingM), If(pionowa, arkusz.GornyNorthingM, wartosc))
            If pionowa AndAlso p.X >= 0 AndAlso p.X <= arkusz.SzerokoscPx Then
                Return {p, New PointF(p.X, arkusz.WysokoscPx)}
            End If
            If Not pionowa AndAlso p.Y >= 0 AndAlso p.Y <= arkusz.WysokoscPx Then
                Return {p, New PointF(arkusz.SzerokoscPx, p.Y)}
            End If
            Return Array.Empty(Of PointF)()
        End If
        Const probki As Integer = 32
        Dim punkty(probki) As PointF
        For i = 0 To probki
            Dim t = zakresOd + (zakresDo - zakresOd) * i / probki
            Dim p = If(pionowa, przelicz(wartosc, t), przelicz(t, wartosc))
            punkty(i) = arkusz.MetryNaPiksel(p.E, p.N)
        Next
        Return punkty
    End Function

    Private Structure EtykietaArkusza
        Public Tekst As String
        Public Pole As RectangleF
        Public OdSrodka As Single
    End Structure

    Private Shared Sub DodajEtykiete(etykiety As List(Of EtykietaArkusza), punkty As PointF(), granice As RectangleF,
                                     pionowa As Boolean, przeciwlegla As Boolean, tekst As String, rozmiar As SizeF, margines As Integer)
        Dim krawedz = If(przeciwlegla, If(pionowa, granice.Bottom, granice.Right), 0)
        Dim dlugoscKrawedzi = If(pionowa, granice.Width, granice.Height)
        For i = 1 To punkty.Length - 1
            Dim p = punkty(i - 1), q = punkty(i)
            Dim a = If(pionowa, p.Y, p.X), b = If(pionowa, q.Y, q.X)
            If a = b OrElse krawedz < Math.Min(a, b) OrElse krawedz > Math.Max(a, b) Then Continue For
            Dim t = (krawedz - a) / (b - a)
            Dim miejsce = If(pionowa, p.X + (q.X - p.X) * t, p.Y + (q.Y - p.Y) * t)
            If miejsce < 0 OrElse miejsce > dlugoscKrawedzi Then Continue For
            Dim x = If(pionowa, miejsce - rozmiar.Width / 2, If(przeciwlegla, granice.Right - rozmiar.Width - margines, margines))
            Dim y = If(pionowa, If(przeciwlegla, granice.Bottom - rozmiar.Height - margines, margines), miejsce - rozmiar.Height / 2)
            etykiety.Add(New EtykietaArkusza With {.Tekst = tekst, .Pole = New RectangleF(x, y, rozmiar.Width, rozmiar.Height),
                                                 .OdSrodka = Math.Abs(miejsce - dlugoscKrawedzi / 2)})
            Return
        Next
    End Sub

    Friend Shared Function FormatujOpisRamki(wartoscMetry As Double, pionowa As Boolean, pelneMetry As Boolean) As String
        Dim wspolrzedna = If(pelneMetry,
                             FormatujEtykieteWspolrzednej(wartoscMetry, 0, True) & " m",
                             (wartoscMetry / 1000).ToString("0.###", CultureInfo.InvariantCulture) & " km")
        Return If(pionowa, "E ", "N ") & wspolrzedna
    End Function

    Public Shared Function FormatujEtykieteWspolrzednej(wartoscMetry As Double, krok As Integer, pelneMetry As Boolean) As String
        If pelneMetry Then
            Return String.Format(CultureInfo.InvariantCulture, "{0:N0}", Math.Round(wartoscMetry)).Replace(","c, " "c)
        End If
        If Math.Abs(wartoscMetry) < 1000.0 Then
            Return String.Format(CultureInfo.InvariantCulture, "{0:0} m", Math.Round(wartoscMetry))
        End If
        Dim valKm As Double = wartoscMetry / 1000.0
        If (krok Mod 1000 <> 0) Then
            Return String.Format(CultureInfo.InvariantCulture, "{0:0.#}", valKm)
        End If
        Return String.Format(CultureInfo.InvariantCulture, "{0}", CLng(Math.Round(valKm)))
    End Function

    Public Shared Function WczytajPunktyGpx(sciezkaPliku As String) As List(Of (Lon As Double, Lat As Double))
        Dim segs = WczytajSegmentySladu(sciezkaPliku)
        Return If(segs.Count > 0, segs(0), New List(Of (Lon As Double, Lat As Double))())
    End Function

    Public Shared Function WczytajPunktyKml(sciezkaPliku As String) As List(Of (Lon As Double, Lat As Double))
        Dim segs = WczytajSegmentySladu(sciezkaPliku)
        Return If(segs.Count > 0, segs(0), New List(Of (Lon As Double, Lat As Double))())
    End Function

    Private Shared Sub RysujEtykieteZObwiednia(g As Graphics, tekst As String, czcionka As Font, x As Single, y As Single,
                                               Optional skala As Single = 1.0F)
        Using sciezka As New GraphicsPath(),
              pioroTla As New Pen(Color.FromArgb(230, 255, 255, 255), 3.2F * skala) With {.LineJoin = LineJoin.Round},
              pedzelTekstu As New SolidBrush(Color.FromArgb(235, 18, 45, 95))

            Dim rozmiarEm As Single = If(czcionka.Unit = GraphicsUnit.Pixel, czcionka.Size, g.DpiY * czcionka.SizeInPoints / 72.0F)
            sciezka.AddString(tekst, czcionka.FontFamily, CInt(czcionka.Style), rozmiarEm, New PointF(x, y), StringFormat.GenericDefault)
            g.DrawPath(pioroTla, sciezka)
            g.FillPath(pedzelTekstu, sciezka)
        End Using
    End Sub

    Public Shared Function WczytajSegmentySladu(sciezkaPliku As String) As List(Of List(Of (Lon As Double, Lat As Double)))
        If Not File.Exists(sciezkaPliku) Then
            Throw New FileNotFoundException("Nie znaleziono pliku śladu GPX/KML/KMZ.", sciezkaPliku)
        End If

        Dim wynik As New List(Of List(Of (Lon As Double, Lat As Double)))()
        Dim ext As String = Path.GetExtension(sciezkaPliku).ToLowerInvariant()
        Dim doc As XDocument
        If ext = ".kmz" Then
            Using arch = ZipFile.OpenRead(sciezkaPliku)
                Dim wpis = arch.Entries.FirstOrDefault(Function(e) e.FullName.EndsWith(".kml", StringComparison.OrdinalIgnoreCase))
                If wpis Is Nothing Then Throw New InvalidDataException("Archiwum KMZ nie zawiera pliku .kml ze śladem.")
                Using s = wpis.Open()
                    doc = XDocument.Load(s)
                End Using
            End Using
            ext = ".kml"
        Else
            doc = XDocument.Load(sciezkaPliku)
        End If

        If ext = ".gpx" Then
            For Each seg As XElement In doc.Descendants().Where(Function(e) e.Name.LocalName = "trkseg" OrElse e.Name.LocalName = "rte")
                Dim lista As New List(Of (Lon As Double, Lat As Double))()
                For Each pt As XElement In seg.Elements().Where(Function(e) e.Name.LocalName = "trkpt" OrElse e.Name.LocalName = "rtept")
                    Dim aLat As XAttribute = pt.Attribute("lat")
                    Dim aLon As XAttribute = pt.Attribute("lon")
                    If aLat Is Nothing OrElse aLon Is Nothing Then Continue For

                    Dim lat As Double
                    Dim lon As Double
                    If Double.TryParse(aLat.Value, NumberStyles.Float, CultureInfo.InvariantCulture, lat) AndAlso
                       Double.TryParse(aLon.Value, NumberStyles.Float, CultureInfo.InvariantCulture, lon) Then
                        lista.Add((lon, lat))
                    End If
                Next
                If lista.Count >= 2 Then wynik.Add(lista)
            Next
        ElseIf ext = ".kml" Then
            For Each ls As XElement In doc.Descendants().Where(Function(e) e.Name.LocalName = "LineString" OrElse e.Name.LocalName = "Track")
                If ls.Name.LocalName = "Track" Then
                    Dim slad = Korytarz.WspolrzedneSladuKml(ls).Select(Function(p) (Lon:=p.Dlugosc, Lat:=p.Szerokosc)).ToList()
                    If slad.Count >= 2 Then wynik.Add(slad)
                    Continue For
                End If
                Dim coords As XElement = ls.Elements().FirstOrDefault(Function(e) e.Name.LocalName = "coordinates")
                If coords Is Nothing Then Continue For

                Dim lista As New List(Of (Lon As Double, Lat As Double))()
                Dim tokeny As String() = coords.Value.Split(New Char() {" "c, ControlChars.Tab, ControlChars.Cr, ControlChars.Lf},
                                                            StringSplitOptions.RemoveEmptyEntries)
                For Each t As String In tokeny
                    Dim cz As String() = t.Split(","c)
                    If cz.Length < 2 Then Continue For
                    Dim lon As Double
                    Dim lat As Double
                    If Double.TryParse(cz(0), NumberStyles.Float, CultureInfo.InvariantCulture, lon) AndAlso
                       Double.TryParse(cz(1), NumberStyles.Float, CultureInfo.InvariantCulture, lat) Then
                        lista.Add((lon, lat))
                    End If
                Next
                If lista.Count >= 2 Then wynik.Add(lista)
            Next
        Else
            Throw New NotSupportedException(String.Format("Nieobsługiwany format śladu: {0} (obsługiwane: .gpx, .kml, .kmz).", Path.GetExtension(sciezkaPliku).ToLowerInvariant()))
        End If

        Return wynik
    End Function

    Public Shared Sub RysujSladNaArkuszu(
        g As Graphics,
        segmentyWgs84 As IEnumerable(Of List(Of (Lon As Double, Lat As Double))),
        przeliczWgs84NaPiksel As Func(Of Double, Double, PointF),
        styl As StylSladuWydruku,
        Optional offsetPasaY As Integer = 0)

        Dim stan As GraphicsState = g.Save()
        Try
            g.SmoothingMode = SmoothingMode.AntiAlias
            If offsetPasaY <> 0 Then
                g.TranslateTransform(0.0F, -CSng(offsetPasaY))
            End If

            Using pioroObwiedni As New Pen(styl.KolorObwiedni, styl.GruboscLiniiPx + 3.0F) With {
                      .LineJoin = LineJoin.Round,
                      .StartCap = LineCap.Round,
                      .EndCap = LineCap.Round
                  },
                  pioroWnetrza As New Pen(styl.KolorWypelnienia, styl.GruboscLiniiPx) With {
                      .LineJoin = LineJoin.Round,
                      .StartCap = LineCap.Round,
                      .EndCap = LineCap.Round
                  }

                ' odcinki przycinane do widocznego pasa (z zapasem na grubość linii) - dawniej punkty dalej niż
                ' 100 000 px były odrzucane razem z odcinkami przechodzącymi przez obraz (MT-041)
                Dim granice = g.VisibleClipBounds
                granice.Inflate(styl.GruboscLiniiPx + 16.0F, styl.GruboscLiniiPx + 16.0F)
                For Each seg As List(Of (Lon As Double, Lat As Double)) In segmentyWgs84
                    If seg.Count < 2 Then Continue For
                    Dim punkty = seg.Select(Function(p) przeliczWgs84NaPiksel(p.Lon, p.Lat)).ToList()
                    For Each czesc In PrzytnijLamanaDoObrazu(punkty, granice)
                        g.DrawLines(pioroObwiedni, czesc)
                        g.DrawLines(pioroWnetrza, czesc)
                    Next

                    If styl.RysujZnacznikiStartKoniec Then
                        If granice.Contains(punkty(0)) Then RysujZnacznikPunktu(g, punkty(0), Color.ForestGreen)
                        If granice.Contains(punkty(punkty.Count - 1)) Then RysujZnacznikPunktu(g, punkty(punkty.Count - 1), Color.Crimson)
                    End If
                Next
            End Using
        Finally
            g.Restore(stan)
        End Try
    End Sub

    ''' <summary>Części łamanej w prostokącie (współrzędne pikseli) - bezpieczne dla GDI+ przy punktach daleko poza obrazem.</summary>
    Friend Shared Function PrzytnijLamanaDoObrazu(punkty As IList(Of PointF), granice As RectangleF) As List(Of PointF())
        Dim lista = punkty.Select(Function(p) (X:=CDbl(p.X), Y:=CDbl(p.Y))).ToList()
        Return PrzycinanieOdcinkow.PrzytnijLamana(lista, granice.Left, granice.Top, granice.Right, granice.Bottom).
            Select(Function(c) c.Select(Function(p) New PointF(CSng(p.X), CSng(p.Y))).ToArray()).ToList()
    End Function

    Private Shared Sub RysujZnacznikPunktu(g As Graphics, p As PointF, kolor As Color)
        Const promien As Single = 6.0F
        Using pedzel As New SolidBrush(kolor),
              pioro As New Pen(Color.White, 2.0F)
            g.FillEllipse(pedzel, p.X - promien, p.Y - promien, promien * 2.0F, promien * 2.0F)
            g.DrawEllipse(pioro, p.X - promien, p.Y - promien, promien * 2.0F, promien * 2.0F)
        End Using
    End Sub
End Class

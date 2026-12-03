Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Globalization
Imports System.Runtime.InteropServices
Imports MapoTero.Core

''' <summary>Biały margines z opisami układanymi według reguł Atlasu. Rysowanie i zapis działają pasami.</summary>
Public NotInheritable Class RamkaArkusza
    Public Const DpiZapisu As Integer = 300
    Public Const DomyslnyMarginesMm As Double = 6
    Public Const WysokoscStopkiMm As Double = 10
    Private ReadOnly _mapa As Rectangle
    Private ReadOnly _margines As Integer
    Private ReadOnly _dpi As Double
    Private ReadOnly _rozmiarTekstu As Single
    Private ReadOnly _stylRamki As StylRamkiSiatki
    Private ReadOnly _gruboscZebry As Single
    Private ReadOnly _stopka As Boolean
    Private ReadOnly _tytulStopki As String
    Private ReadOnly _podtytulStopki As String = ""

    ''' <summary>Drugi wiersz stopki redakcyjnej (układ siatki, krok, skala) - do testów.</summary>
    Friend ReadOnly Property PodtytulStopki As String
        Get
            Return _podtytulStopki
        End Get
    End Property
    Private ReadOnly _podzialkaPx As Single
    Private ReadOnly _podzialkaTekst As String = ""
    Private ReadOnly _etykiety As New List(Of SiatkaAtlasu.EtykietaRamki)
    Private ReadOnly _kreski As New List(Of (Poczatek As PointF, Koniec As PointF))
    Private ReadOnly _przecieciaZebry(3) As List(Of (Pozycja As Single, Indeks As Long))

    Public ReadOnly Property MarginesDolny As Integer

    Public Shared Function MarginesPiksele(mm As Double, Optional dpi As Double = DpiZapisu) As Integer
        If Not Double.IsFinite(mm) OrElse mm <= 0 Then Return 0
        Return CInt(Math.Round(Math.Clamp(mm, 4, 20) * dpi / 25.4))
    End Function

    Public Shared Function WysokoscStopkiPiksele(Optional dpi As Double = DpiZapisu) As Integer
        Return CInt(Math.Round(WysokoscStopkiMm * dpi / 25.4))
    End Function

    Public Shared Function MarginesDolnyPiksele(parametry As ParametrySiatkiKilometrowej, Optional dpi As Double = DpiZapisu) As Integer
        Dim marg = MarginesPiksele(If(parametry?.BialyMarginesMm, 0), dpi)
        If marg <= 0 Then Return 0
        If parametry IsNot Nothing AndAlso parametry.StopkaRedakcyjna Then
            Return marg + WysokoscStopkiPiksele(dpi)
        End If
        Return marg
    End Function

    Public Shared Function ZasiegZMarginesem(z As Zasieg, margines As Integer, pikselX As Double, pikselY As Double) As Zasieg
        Return ZasiegZMarginesem(z, margines, margines, pikselX, pikselY)
    End Function

    Public Shared Function ZasiegZMarginesem(z As Zasieg, margines As Integer, marginesDol As Integer, pikselX As Double, pikselY As Double) As Zasieg
        Dim dx = margines * pikselX, dy = margines * pikselY
        Dim dxDol = marginesDol * pikselX
        Return New Zasieg(z.XDol - dxDol, z.YLewy - dy, z.XGora + dx, z.YPrawy + dy)
    End Function

    Public Sub New(arkusz As ZakresArkusza, parametry As ParametrySiatkiKilometrowej, margines As Integer, dpi As Double,
                   Optional przelicz As Func(Of Double, Double, (E As Double, N As Double)) = Nothing,
                   Optional zakres As Tuple(Of Double, Double, Double, Double) = Nothing,
                   Optional ukladArkusza As UkladWspolrzednych = Nothing)
        _mapa = New Rectangle(margines, margines, arkusz.SzerokoscPx, arkusz.WysokoscPx)
        _margines = margines
        _dpi = dpi
        _rozmiarTekstu = CSng(parametry.RozmiarCzcionkiPt * dpi / 72)
        _stylRamki = parametry.StylRamki
        _stopka = parametry.StopkaRedakcyjna
        _tytulStopki = If(parametry.TytulStopki, "").Trim()
        MarginesDolny = If(_stopka, margines + WysokoscStopkiPiksele(dpi), margines)
        For i = 0 To 3
            _przecieciaZebry(i) = New List(Of (Pozycja As Single, Indeks As Long))()
        Next
        _gruboscZebry = If(_stylRamki = StylRamkiSiatki.NaprzemiennaZebra, SiatkaAtlasu.GruboscPasaZebry(margines, dpi), 0.0F)
        Dim czyZebra = (_stylRamki = StylRamkiSiatki.NaprzemiennaZebra AndAlso _gruboscZebry > 0)
        Dim czyGeo = (parametry.UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna)

        Dim minE = If(zakres?.Item1, arkusz.LewyEastingM), maxE = If(zakres?.Item2, arkusz.PrawyEastingM)
        Dim minN = If(zakres?.Item3, arkusz.DolnyNorthingM), maxN = If(zakres?.Item4, arkusz.GornyNorthingM)
        Dim krok = 0
        Dim krokSek = 0
        Dim pokazSek = False
        If czyGeo Then
            Dim rozpietoscGeo = Math.Max(maxE - minE, maxN - minN)
            krokSek = If(parametry.KrokSekundy > 0, parametry.KrokSekundy, SiatkaKilometrowa.DobierzKrokKatowySekundy(rozpietoscGeo))
            krokSek = SiatkaKilometrowa.OgraniczGestoscKrokuKatowego(krokSek, rozpietoscGeo)
            pokazSek = (krokSek < 60 OrElse krokSek Mod 60 <> 0)
        Else
            Dim szerokoscSiatki = RendererNakladekWydruku.SzerokoscSiatkiBezZapasu(zakres, parametry)
            krok = If(parametry.KrokMetry > 0, parametry.KrokMetry, RendererNakladekWydruku.DobierzKrokSiatki(arkusz, szerokoscSiatki))
            krok = SiatkaKilometrowa.OgraniczGestoscKroku(krok, Math.Max(maxE - minE, maxN - minN))
        End If

        If _stopka Then
            Dim szerokoscM = WyznaczSzerokoscMetrowaArkusza(arkusz, ukladArkusza)
            Dim krokTekst = If(czyGeo, SiatkaKilometrowa.FormatujKrokKatowy(krokSek), SiatkaKilometrowa.FormatujKrok(krok))
            ' opis ma podać układ siatki (np. strefę UTM dla środka arkusza), a nie układ arkusza - dawniej przy
            ' siatce „UTM auto” na arkuszu PL-1992 stopka pokazywała „UTM -30420N” (MT-037)
            Dim ukladSiatki = ukladArkusza
            If ukladArkusza IsNot Nothing Then
                Dim srodek As New PunktXY((arkusz.DolnyNorthingM + arkusz.GornyNorthingM) / 2, (arkusz.LewyEastingM + arkusz.PrawyEastingM) / 2)
                ukladSiatki = SiatkaKilometrowa.RozwiazUklad(CInt(parametry.UkladSiatki), ukladArkusza, ukladArkusza.DoWgs84(srodek))
            End If
            Dim ukladTekst = SiatkaKilometrowa.SkrotUkladu(CInt(parametry.UkladSiatki), ukladSiatki)
            Dim skalaD = Math.Round(szerokoscM / Math.Max(0.001, arkusz.SzerokoscPx / dpi * 0.0254))
            Dim skalaMianownik = If(Double.IsFinite(skalaD) AndAlso skalaD <= Integer.MaxValue, CInt(Math.Max(0.0, skalaD)), 0)
            _podtytulStopki = $"{ukladTekst} · siatka {krokTekst}"
            If skalaMianownik >= 100 Then
                _podtytulStopki &= String.Format(CultureInfo.InvariantCulture, " · ok. 1:{0:N0} ({1} DPI)", skalaMianownik, CInt(Math.Round(dpi))).Replace(","c, " "c)
            End If
            Dim podzialkaM = SiatkaKilometrowa.DobierzPodzialkeMetry(szerokoscM)
            Dim mNaPx = szerokoscM / Math.Max(1, arkusz.SzerokoscPx)
            If mNaPx > 0 Then
                _podzialkaPx = CSng(podzialkaM / mNaPx)
                _podzialkaTekst = If(podzialkaM >= 1000, $"{podzialkaM / 1000:0.##} km", $"{CInt(Math.Round(podzialkaM))} m")
            End If
        End If

        If parametry.Opisy = OpisySiatkiArkusza.Brak AndAlso Not czyZebra Then Return

        Dim poleEtykiet = If(czyZebra, Rectangle.Round(RectangleF.Inflate(_mapa, _gruboscZebry, _gruboscZebry)), _mapa)
        Dim dlugoscKreski = CSng(If(czyZebra, 0.9, 1.2) * dpi / 25.4)
        Dim kandydaci As New List(Of SiatkaAtlasu.EtykietaRamki)
        Using probka As New Bitmap(1, 1), g = Graphics.FromImage(probka), czcionka = NowaCzcionka(), format = NowyFormat()
            For Each wschod In {True, False}
                Dim min = If(wschod, minE, minN), max = If(wschod, maxE, maxN)
                If czyGeo Then
                    Dim idxOd = CLng(Math.Floor(min * 3600.0 / krokSek))
                    Dim idxDo = CLng(Math.Ceiling(max * 3600.0 / krokSek))
                    For idx As Long = idxOd To idxDo
                        Dim wspolrzedna = idx * (krokSek / 3600.0)
                        Dim punkty = RendererNakladekWydruku.PunktyLiniiSiatki(arkusz, wspolrzedna, wschod,
                                          If(wschod, minN, minE), If(wschod, maxN, maxE), przelicz)
                        Dim tekst = SiatkaKilometrowa.FormatujWspolrzednaGeo(wspolrzedna, wschod, pokazSek)
                        ZarejestrujPrzeciecia(punkty, wschod, idx, tekst, parametry.Opisy, czyZebra, poleEtykiet,
                                              czcionka, g, format, dlugoscKreski, kandydaci)
                    Next
                Else
                    For wspolrzedna As Double = Math.Ceiling(min / krok) * krok To max Step krok
                        Dim punkty = RendererNakladekWydruku.PunktyLiniiSiatki(arkusz, wspolrzedna, wschod,
                                          If(wschod, minN, minE), If(wschod, maxN, maxE), przelicz)
                        Dim tekst = RendererNakladekWydruku.FormatujOpisRamki(wspolrzedna, wschod, parametry.OpisujPelneMetry)
                        Dim idx = CLng(Math.Round(wspolrzedna / krok))
                        ZarejestrujPrzeciecia(punkty, wschod, idx, tekst, parametry.Opisy, czyZebra, poleEtykiet,
                                              czcionka, g, format, dlugoscKreski, kandydaci)
                    Next
                End If
            Next
        End Using
        Dim granice = RectangleF.Inflate(New RectangleF(0, 0, _mapa.Width + 2 * margines, _mapa.Height + 2 * margines),
                                         CSng(-0.5 * dpi / 25.4), CSng(-0.5 * dpi / 25.4))
        _etykiety = SiatkaAtlasu.WybierzEtykiety(kandydaci, granice, CSng(0.6 * dpi / 25.4))
    End Sub

    Private Sub ZarejestrujPrzeciecia(punkty As PointF(), wschod As Boolean, indeks As Long, tekst As String,
                                      opisy As OpisySiatkiArkusza, czyZebra As Boolean, poleEtykiet As Rectangle,
                                      czcionka As Font, g As Graphics, format As StringFormat, dlugoscKreski As Single,
                                      kandydaci As List(Of SiatkaAtlasu.EtykietaRamki))
        For krawedz = 0 To 3
            Dim punkt = Przeciecie(punkty, _mapa.Size, krawedz)
            If Not punkt.HasValue Then Continue For
            Dim p As New PointF(punkt.Value.X + _mapa.Left, punkt.Value.Y + _mapa.Top)
            If czyZebra AndAlso ((wschod AndAlso (krawedz = 0 OrElse krawedz = 2)) OrElse
                                 (Not wschod AndAlso (krawedz = 1 OrElse krawedz = 3))) Then
                Dim poz = If(krawedz Mod 2 = 1, p.Y, p.X)
                _przecieciaZebry(krawedz).Add((poz, indeks))
            End If
            If opisy = OpisySiatkiArkusza.Brak Then Continue For
            If opisy = OpisySiatkiArkusza.GoraILewa AndAlso (krawedz = 1 OrElse krawedz = 2) Then Continue For
            Dim e = SiatkaAtlasu.UtworzZnak(poleEtykiet, p, krawedz, wschod, tekst, czcionka, g, format, dlugoscKreski)
            _kreski.Add((e.KreskaStart, e.KreskaKoniec))
            kandydaci.Add(e)
        Next
    End Sub

    Private Shared Function WyznaczSzerokoscMetrowaArkusza(arkusz As ZakresArkusza, ukladArkusza As UkladWspolrzednych) As Double
        Dim szerJedn = arkusz.SzerokoscPx * arkusz.RozmiarPikselaXM
        If ukladArkusza IsNot Nothing AndAlso ukladArkusza.Geograficzny Then
            Dim srLat = (arkusz.GornyNorthingM + arkusz.DolnyNorthingM) / 2.0
            Return Math.Max(1.0, szerJedn * 111320.0 * Math.Cos(srLat * Math.PI / 180.0))
        End If
        Return Math.Max(1.0, szerJedn)
    End Function

    Private Shared Function Przeciecie(punkty As PointF(), rozmiar As Size, krawedz As Integer) As PointF?
        Dim pionowa = krawedz Mod 2 = 1
        Dim cel As Single = If(krawedz = 1, rozmiar.Width, If(krawedz = 2, rozmiar.Height, 0))
        Dim limit As Single = If(pionowa, rozmiar.Height, rozmiar.Width)
        For i = 1 To punkty.Length - 1
            Dim p = punkty(i - 1), q = punkty(i)
            Dim a = If(pionowa, p.X, p.Y), b = If(pionowa, q.X, q.Y)
            If a = b OrElse cel < Math.Min(a, b) OrElse cel > Math.Max(a, b) Then Continue For
            Dim t = (cel - a) / (b - a)
            Dim poz = If(pionowa, p.Y + (q.Y - p.Y) * t, p.X + (q.X - p.X) * t)
            If poz >= 0 AndAlso poz <= limit Then Return If(pionowa, New PointF(cel, poz), New PointF(poz, cel))
        Next
        Return Nothing
    End Function

    Private Function NowaCzcionka() As Font
        Return New Font("Segoe UI", _rozmiarTekstu, FontStyle.Regular, GraphicsUnit.Pixel)
    End Function

    Private Shared Function NowyFormat() As StringFormat
        Return New StringFormat(StringFormat.GenericTypographic) With {.Alignment = StringAlignment.Center,
            .LineAlignment = StringAlignment.Near, .FormatFlags = StringFormatFlags.NoWrap Or StringFormatFlags.MeasureTrailingSpaces}
    End Function

    Public Sub Rysuj(g As Graphics, pas As Rectangle)
        g.SmoothingMode = SmoothingMode.AntiAlias
        g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit
        Using pioro As New Pen(Color.FromArgb(39, 62, 81), Math.Max(1, CSng(_dpi / 150))),
              czcionka = NowaCzcionka(), format = NowyFormat()
            If _stylRamki = StylRamkiSiatki.NaprzemiennaZebra AndAlso _gruboscZebry > 0 Then
                SiatkaAtlasu.RysujRamkeZebra(g, _mapa, _przecieciaZebry, _gruboscZebry, _dpi, pas, przesunWewnetrznaO1:=True)
            Else
                ' Ramka leży o piksel poza mapą, której piksele są kopiowane jako ostatnie.
                g.DrawRectangle(pioro, _mapa.Left - 1, _mapa.Top - 1, _mapa.Width + 1, _mapa.Height + 1)
            End If
            For Each kreska In _kreski
                If Math.Max(kreska.Poczatek.Y, kreska.Koniec.Y) + 2 < pas.Top OrElse
                   Math.Min(kreska.Poczatek.Y, kreska.Koniec.Y) - 2 > pas.Bottom Then Continue For
                g.DrawLine(pioro, kreska.Poczatek, kreska.Koniec)
            Next
            For Each etykieta In _etykiety
                If Not RectangleF.Inflate(etykieta.Pole, 2, 2).IntersectsWith(pas) Then Continue For
                SiatkaAtlasu.RysujEtykiete(g, etykieta, czcionka, format)
            Next
            If _stopka Then
                Dim goraStopki = CSng(_mapa.Bottom + _margines)
                Dim wysStopki = CSng(MarginesDolny - _margines)
                If wysStopki > 4 AndAlso pas.Bottom >= goraStopki - 2 Then
                    RysujStopkeRedakcyjna(g, goraStopki, wysStopki)
                End If
            End If
        End Using
    End Sub

    Private Sub RysujStopkeRedakcyjna(g As Graphics, gora As Single, wysokosc As Single)
        Dim px = Function(mm As Double) CSng(mm * _dpi / 25.4)
        Dim xLewo = CSng(_mapa.Left)
        Dim xPrawo = CSng(_mapa.Right)
        Dim yLinii = gora + Math.Min(px(0.8), wysokosc * 0.1F)
        Using liniaPodzialu As New Pen(Color.FromArgb(200, 208, 216), Math.Max(1.0F, px(0.2))),
              czcionkaTytul As New Font("Segoe UI", Math.Max(8.0F, CSng(wysokosc * 0.28)), FontStyle.Bold, GraphicsUnit.Pixel),
              czcionkaOpis As New Font("Segoe UI", Math.Max(7.0F, CSng(wysokosc * 0.21)), FontStyle.Regular, GraphicsUnit.Pixel),
              formatLewo As New StringFormat(StringFormat.GenericTypographic) With {.Trimming = StringTrimming.EllipsisCharacter, .FormatFlags = StringFormatFlags.NoWrap},
              formatSrodek As New StringFormat(StringFormat.GenericTypographic) With {.Alignment = StringAlignment.Center, .FormatFlags = StringFormatFlags.NoWrap},
              pioroSkali As New Pen(Color.FromArgb(32, 40, 48), Math.Max(1.0F, px(0.22))),
              pedzelCiemny As New SolidBrush(Color.FromArgb(32, 40, 48))
            g.DrawLine(liniaPodzialu, xLewo, yLinii, xPrawo, yLinii)

            ' pasek dłuższy niż 35% szerokości mapy jest pomijany - dawniej przycinano go bez zmiany opisu (MT-040)
            Dim szerSkali = If(_mapa.Width >= px(26) AndAlso _podzialkaPx >= 12.0F AndAlso _podzialkaPx <= _mapa.Width * 0.35F,
                               _podzialkaPx, 0.0F)
            Dim xPrawoTekstu = If(szerSkali > 0, xPrawo - szerSkali - px(4), xPrawo)
            Dim szerTekstu = Math.Max(0.0F, xPrawoTekstu - xLewo)
            If szerTekstu > 20.0F Then
                Dim yTresc = yLinii + wysokosc * 0.12F
                If _tytulStopki <> "" Then
                    g.DrawString(_tytulStopki, czcionkaTytul, pedzelCiemny,
                                 New RectangleF(xLewo, yTresc, szerTekstu, wysokosc * 0.42F), formatLewo)
                    g.DrawString(_podtytulStopki, czcionkaOpis, Brushes.DimGray,
                                 New RectangleF(xLewo, yTresc + wysokosc * 0.40F, szerTekstu, wysokosc * 0.35F), formatLewo)
                Else
                    g.DrawString(_podtytulStopki, czcionkaOpis, Brushes.DimGray,
                                 New RectangleF(xLewo, yTresc + wysokosc * 0.22F, szerTekstu, wysokosc * 0.42F), formatLewo)
                End If
            End If

            If szerSkali > 0 Then
                Dim xBar = xPrawo - szerSkali
                Dim barWys = Math.Max(4.0F, CSng(wysokosc * 0.18))
                Dim yBar = yLinii + wysokosc * 0.46F
                Dim segmenty = If(szerSkali >= 40.0F, 4, 2)
                Dim segW = szerSkali / segmenty
                For i = 0 To segmenty - 1
                    Dim rect As New RectangleF(xBar + i * segW, yBar, segW, barWys)
                    g.FillRectangle(If(i Mod 2 = 0, pedzelCiemny, Brushes.White), rect)
                Next
                g.DrawRectangle(pioroSkali, xBar, yBar, szerSkali, barWys)
                For i = 1 To segmenty - 1
                    Dim xDz = xBar + i * segW
                    g.DrawLine(pioroSkali, xDz, yBar, xDz, yBar + barWys)
                Next
                Dim yEtykiet = yLinii + wysokosc * 0.12F
                g.DrawString("0", czcionkaOpis, pedzelCiemny, xBar, yEtykiet, formatSrodek)
                g.DrawString(_podzialkaTekst, czcionkaOpis, pedzelCiemny, xPrawo, yEtykiet, formatSrodek)
            End If
        End Using
    End Sub

    Friend Sub ZapiszPas(zapis As ZapisRastra, daneMapy As Byte(), liczbaWierszy As Integer)
        Dim szer = zapis.Szerokosc, kanaly = zapis.Kanaly
        Dim gorny = zapis.Zapisane
        Dim obszar As New Rectangle(0, gorny, szer, liczbaWierszy)
        Dim dane(szer * liczbaWierszy * kanaly - 1) As Byte
        Using bmp As New Bitmap(szer, liczbaWierszy, PixelFormat.Format32bppArgb)
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.White)
                g.TranslateTransform(0, -gorny)
                Rysuj(g, obszar)
            End Using
            Dim blok = bmp.LockBits(New Rectangle(0, 0, szer, liczbaWierszy), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb)
            Try
                Dim bgra(szer * 4 - 1) As Byte
                For y = 0 To liczbaWierszy - 1
                    Marshal.Copy(IntPtr.Add(blok.Scan0, y * blok.Stride), bgra, 0, bgra.Length)
                    Dim start = y * szer * kanaly
                    If daneMapy Is Nothing Then
                        KopiujMargines(bgra, dane, start, kanaly, 0, szer)
                    Else
                        KopiujMargines(bgra, dane, start, kanaly, 0, _mapa.Left)
                        KopiujMargines(bgra, dane, start, kanaly, _mapa.Right, szer)
                        Buffer.BlockCopy(daneMapy, y * _mapa.Width * kanaly, dane, start + _mapa.Left * kanaly, _mapa.Width * kanaly)
                    End If
                Next
            Finally
                bmp.UnlockBits(blok)
            End Try
        End Using
        zapis.ZapiszWiersze(dane, liczbaWierszy)
    End Sub

    Private Shared Sub KopiujMargines(bgra As Byte(), dane As Byte(), start As Integer, kanaly As Integer, lewy As Integer, prawy As Integer)
        For x = lewy To prawy - 1
            Dim docelowy = start + x * kanaly, zrodlo = x * 4
            dane(docelowy) = bgra(zrodlo + 2)
            dane(docelowy + 1) = bgra(zrodlo + 1)
            dane(docelowy + 2) = bgra(zrodlo)
            If kanaly = 4 Then dane(docelowy + 3) = 255
        Next
    End Sub
End Class

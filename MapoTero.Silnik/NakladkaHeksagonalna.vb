Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports MapoTero.Core

Public NotInheritable Class NakladkaHeksagonalna
    Public ReadOnly Property Uklad As UkladWspolrzednych
    Public ReadOnly Property UkladZgodnyZMapa As Boolean
    Public ReadOnly Property Siatka As SiatkaHeksagonalna
    Public ReadOnly Property Numeracja As Boolean
    Public ReadOnly Property KolorLinii As Color
    Public ReadOnly Property Grubosc As Single
    Public ReadOnly Property TrybMieszania As TrybMieszania
    Public ReadOnly Property Krycie As Integer

    Public Sub New(uklad As UkladWspolrzednych, siatka As SiatkaHeksagonalna, numeracja As Boolean,
                   kolorLinii As Color, krycie As Integer, Optional grubosc As Single = 1,
                   Optional tryb As TrybMieszania = TrybMieszania.Zwykly,
                   Optional ukladZgodnyZMapa As Boolean = False)
        Me.Uklad = uklad
        Me.UkladZgodnyZMapa = ukladZgodnyZMapa
        Me.Siatka = siatka
        Me.Numeracja = numeracja
        Me.KolorLinii = Color.FromArgb(255, kolorLinii)
        Me.Grubosc = Math.Clamp(grubosc, 0.5F, 6.0F)
        TrybMieszania = tryb
        Me.Krycie = Math.Clamp(krycie, 0, 100)
    End Sub

    Public Function DlaUkladu(ukladDocelowy As UkladWspolrzednych) As NakladkaHeksagonalna
        If Not UkladZgodnyZMapa OrElse ukladDocelowy Is Nothing OrElse ukladDocelowy.Geograficzny OrElse
           ukladDocelowy.Epsg = Uklad.Epsg Then
            Return Me
        End If
        Dim nowyPoczatek = Uklad.PrzeliczDo(ukladDocelowy, Siatka.Poczatkowy)
        Return New NakladkaHeksagonalna(ukladDocelowy,
            New SiatkaHeksagonalna(nowyPoczatek, Siatka.Rozstaw, Siatka.WierzcholekUGory),
            Numeracja, KolorLinii, Krycie, Grubosc, TrybMieszania, ukladZgodnyZMapa:=True)
    End Function

    Public Sub Naloz(cel As Bitmap, ukladMapy As UkladWspolrzednych,
                     naObraz As Func(Of PunktXY, PointF), zObrazu As Func(Of Double, Double, PunktXY),
                     Optional skalaStylu As Single = 1, Optional skalaNumerow As Single = 0)
        If TrybMieszania = TrybMieszania.Zwykly Then
            Using g = Graphics.FromImage(cel)
                Rysuj(g, New RectangleF(PointF.Empty, cel.Size), ukladMapy, naObraz, zObrazu, skalaStylu, skalaNumerow:=skalaNumerow)
            End Using
            Return
        End If
        RendererNakladekWydruku.NalozZTrybem(cel, TrybMieszania,
            Sub(g, pole) Rysuj(g, pole, ukladMapy, naObraz, zObrazu, skalaStylu, rysujKrawedzie:=True, rysujNumery:=False, skalaNumerow:=skalaNumerow))
        If Numeracja Then
            Using g = Graphics.FromImage(cel)
                Rysuj(g, New RectangleF(PointF.Empty, cel.Size), ukladMapy, naObraz, zObrazu, skalaStylu, rysujKrawedzie:=False, rysujNumery:=True, skalaNumerow:=skalaNumerow)
            End Using
        End If
    End Sub

    Public Sub Rysuj(g As Graphics, pole As RectangleF, ukladMapy As UkladWspolrzednych,
                     naObraz As Func(Of PunktXY, PointF), zObrazu As Func(Of Double, Double, PunktXY),
                     Optional skalaStylu As Single = 1,
                     Optional rysujKrawedzie As Boolean = True,
                     Optional rysujNumery As Boolean = True,
                     Optional skalaNumerow As Single = 0)
        Dim naSiatke = Function(x As Double, y As Double) ukladMapy.PrzeliczDo(Uklad, zObrazu(x, y))
        Dim brzeg As New List(Of PunktXY)
        For i = 0 To 8
            Dim x = pole.Left + pole.Width * i / 8.0
            Dim y = pole.Top + pole.Height * i / 8.0
            brzeg.Add(naSiatke(x, pole.Top))
            brzeg.Add(naSiatke(x, pole.Bottom))
            brzeg.Add(naSiatke(pole.Left, y))
            brzeg.Add(naSiatke(pole.Right, y))
        Next
        Dim zasieg As New Zasieg(brzeg.Min(Function(p) p.X), brzeg.Min(Function(p) p.Y),
                                  brzeg.Max(Function(p) p.X), brzeg.Max(Function(p) p.Y))
        Dim zakres = Siatka.ZakresIndeksow(zasieg)
        Dim piksel = Function(p As PunktXY) naObraz(Uklad.PrzeliczDo(ukladMapy, p))
        Dim jasna = (0.299 * KolorLinii.R + 0.587 * KolorLinii.G + 0.114 * KolorLinii.B) >= 150
        Dim tekst = If(jasna, Color.White, Color.FromArgb(35, 35, 35))
        Dim skalaTekstu = If(skalaNumerow > 0, skalaNumerow, skalaStylu)
        Dim stan = g.Save()
        Try
            g.SetClip(pole, CombineMode.Intersect)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim odcinki = If(Uklad Is ukladMapy, 1, CInt(Math.Clamp(Math.Ceiling(Siatka.Rozstaw / 10000), 1, 32)))
            Using linia As New Pen(Color.FromArgb(CInt(Krycie * 255 / 100.0), KolorLinii), Grubosc * skalaStylu),
                  obwodka As New Pen(If(Jasna, Color.FromArgb(220, Color.Black), Color.FromArgb(235, Color.White)), 2 * skalaTekstu) With {.LineJoin = LineJoin.Round},
                  pedzel As New SolidBrush(tekst),
                  czcionka As FontFamily = FontFamily.GenericSansSerif,
                  format As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center},
                  krawedzie As New GraphicsPath(),
                  etykiety As New GraphicsPath()
                Dim rozmiarTekstu = 11 * skalaTekstu
                For wiersz = zakres.Gora To zakres.Dol
                    For kolumna = zakres.Lewa To zakres.Prawa
                        Dim srodek = Siatka.Srodek(kolumna, wiersz)
                        If rysujKrawedzie Then
                            Dim poczatek = Siatka.Naroznik(srodek, 0)
                            ' Pozostałe trzy boki są rysowane przez sąsiadów, także przy krawędzi arkusza.
                            krawedzie.StartFigure()
                            For bok = 1 To 3
                                Dim koniec = Siatka.Naroznik(srodek, bok)
                                Dim punkt = piksel(poczatek)
                                For czesc = 1 To odcinki
                                    Dim t = czesc / CDbl(odcinki)
                                    Dim nastepny = piksel(New PunktXY(poczatek.X + (koniec.X - poczatek.X) * t,
                                                                     poczatek.Y + (koniec.Y - poczatek.Y) * t))
                                    krawedzie.AddLine(punkt, nastepny)
                                    punkt = nastepny
                                Next
                                poczatek = koniec
                            Next
                        End If
                        If rysujNumery AndAlso Numeracja Then
                            Dim srodekPx = piksel(srodek)
                            Dim etykietaPx = piksel(Siatka.PoleEtykiety(srodek))
                            Dim wysokosc = Math.Sqrt((srodekPx.X - etykietaPx.X) ^ 2 + (srodekPx.Y - etykietaPx.Y) ^ 2) / 0.28
                            Dim napis = SiatkaHeksagonalna.Etykieta(kolumna, wiersz)
                            If wysokosc >= Math.Max(3 * rozmiarTekstu, napis.Length * rozmiarTekstu * 0.66) Then
                                etykiety.AddString(napis, czcionka, CInt(FontStyle.Regular), rozmiarTekstu, etykietaPx, format)
                            End If
                        End If
                    Next
                Next
                If rysujKrawedzie AndAlso krawedzie.PointCount > 0 Then g.DrawPath(linia, krawedzie)
                If rysujNumery AndAlso etykiety.PointCount > 0 Then
                    g.DrawPath(obwodka, etykiety)
                    g.FillPath(pedzel, etykiety)
                End If
            End Using
        Finally
            g.Restore(stan)
        End Try
    End Sub

    Friend Sub NalozNaPasie(cel As Bitmap, arkusz As ZakresArkusza, ukladMapy As UkladWspolrzednych, poczatekPasa As Integer,
                            Optional skalaStylu As Single = 1, Optional skalaNumerow As Single = 0)
        Naloz(cel, ukladMapy,
              Function(p) New PointF(CSng((p.Y - arkusz.LewyEastingM) / arkusz.RozmiarPikselaXM),
                                     CSng((arkusz.GornyNorthingM - p.X) / arkusz.RozmiarPikselaYM - poczatekPasa)),
              Function(x, y) New PunktXY(arkusz.GornyNorthingM - (poczatekPasa + y) * arkusz.RozmiarPikselaYM,
                                          arkusz.LewyEastingM + x * arkusz.RozmiarPikselaXM),
              skalaStylu, skalaNumerow)
    End Sub

    Friend Sub RysujNaPasie(g As Graphics, pole As Rectangle, arkusz As ZakresArkusza, ukladMapy As UkladWspolrzednych, poczatekPasa As Integer)
        Rysuj(g, pole, ukladMapy,
              Function(p) New PointF(CSng((p.Y - arkusz.LewyEastingM) / arkusz.RozmiarPikselaXM),
                                     CSng((arkusz.GornyNorthingM - p.X) / arkusz.RozmiarPikselaYM - poczatekPasa)),
              Function(x, y) New PunktXY(arkusz.GornyNorthingM - (poczatekPasa + y) * arkusz.RozmiarPikselaYM,
                                          arkusz.LewyEastingM + x * arkusz.RozmiarPikselaXM))
    End Sub
End Class

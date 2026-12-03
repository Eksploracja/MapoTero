Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports MapoTero.Core

Friend Module SiatkaAtlasu
    Friend Structure EtykietaRamki
        Public Pole As RectangleF
        Public Kotwica As PointF
        Public KreskaStart As PointF
        Public KreskaKoniec As PointF
        Public Pion As Boolean
        Public Przesuniecie As Single
        Public Tekst As String
        Public ZgodnaOs As Boolean
        Public OdSrodkaKrawedzi As Single
    End Structure

    Friend Function GruboscPasaZebry(marginesPx As Single, dpi As Double) As Single
        If marginesPx <= 0 Then Return 0
        Dim docelowa = Math.Max(4.0F, CSng(1.4 * dpi / 25.4))
        Dim limit = Math.Max(2.0F, marginesPx * 0.25F)
        Return Math.Max(2.0F, CSng(Math.Round(Math.Min(limit, docelowa))))
    End Function

    Friend Function PrzecieciaKrawedzi(punkty As PointF(), pole As Rectangle) As List(Of (Punkt As PointF, Krawedz As Integer))
        Dim wynik As New List(Of (Punkt As PointF, Krawedz As Integer))
        If punkty Is Nothing OrElse punkty.Length < 2 Then Return wynik
        For krawedz = 0 To 3
            Dim pionowa = (krawedz Mod 2 = 1)
            Dim cel As Single = If(krawedz = 1, pole.Right, If(krawedz = 2, pole.Bottom, If(krawedz = 3, pole.Left, pole.Top)))
            Dim minPoz As Single = If(pionowa, pole.Top, pole.Left)
            Dim maxPoz As Single = If(pionowa, pole.Bottom, pole.Right)
            For i = 1 To punkty.Length - 1
                Dim p = punkty(i - 1), q = punkty(i)
                Dim a = If(pionowa, p.X, p.Y), b = If(pionowa, q.X, q.Y)
                If a = b OrElse cel < Math.Min(a, b) OrElse cel > Math.Max(a, b) Then Continue For
                Dim t = (cel - a) / (b - a)
                Dim poz = If(pionowa, p.Y + (q.Y - p.Y) * t, p.X + (q.X - p.X) * t)
                If poz >= minPoz - 0.5F AndAlso poz <= maxPoz + 0.5F Then
                    Dim pClamped = Math.Clamp(poz, minPoz, maxPoz)
                    wynik.Add((If(pionowa, New PointF(cel, pClamped), New PointF(pClamped, cel)), krawedz))
                    Exit For
                End If
            Next
        Next
        Return wynik
    End Function

    Friend Sub RysujRamkeZebra(g As Graphics, mapa As Rectangle, przeciecia As List(Of (Pozycja As Single, Indeks As Long))(),
                                gruboscPasa As Single, dpi As Double, Optional pas As Rectangle? = Nothing,
                                Optional przesunWewnetrznaO1 As Boolean = False)
        If gruboscPasa <= 0 Then Return
        Dim zew As New RectangleF(mapa.Left - gruboscPasa, mapa.Top - gruboscPasa,
                                  mapa.Width + 2 * gruboscPasa, mapa.Height + 2 * gruboscPasa)
        If pas.HasValue AndAlso Not RectangleF.Inflate(zew, 4, 4).IntersectsWith(pas.Value) Then Return

        Dim gruboscLinii = Math.Max(1.0F, CSng(0.22 * dpi / 25.4))
        Dim granicaZew = If(przesunWewnetrznaO1,
                            New RectangleF(mapa.Left - gruboscPasa - 1, mapa.Top - gruboscPasa - 1,
                                           mapa.Width + 2 * gruboscPasa + 1, mapa.Height + 2 * gruboscPasa + 1),
                            zew)
        Dim granicaWew = If(przesunWewnetrznaO1,
                            New RectangleF(mapa.Left - 1, mapa.Top - 1, mapa.Width + 1, mapa.Height + 1),
                            New RectangleF(mapa.Left, mapa.Top, mapa.Width, mapa.Height))

        Using ciemnyPedzel As New SolidBrush(Color.FromArgb(32, 40, 48)),
              obrysPioro As New Pen(Color.FromArgb(32, 40, 48), gruboscLinii)
            Dim dzielniki As New List(Of (PointF, PointF))

            For krawedz = 0 To 3
                Dim pozioma = (krawedz = 0 OrElse krawedz = 2)
                Dim pocz As Single = If(pozioma, mapa.Left, mapa.Top)
                Dim kon As Single = If(pozioma, mapa.Right, mapa.Bottom)
                Dim surowaLista = If(przeciecia IsNot Nothing AndAlso krawedz < przeciecia.Length AndAlso przeciecia(krawedz) IsNot Nothing,
                                     przeciecia(krawedz),
                                     New List(Of (Pozycja As Single, Indeks As Long))())
                Dim pts As New List(Of (Pozycja As Single, Indeks As Long))
                For Each pt In surowaLista.Where(Function(x) x.Pozycja > pocz + 0.5F AndAlso x.Pozycja < kon - 0.5F).
                                           OrderBy(Function(x) x.Pozycja)
                    If pts.Count = 0 OrElse Math.Abs(pt.Pozycja - pts(pts.Count - 1).Pozycja) > 0.5F Then
                        pts.Add(pt)
                    End If
                Next

                Dim rosnaco = If(pts.Count >= 2, pts(1).Indeks > pts(0).Indeks, pozioma)
                Dim segmenty As New List(Of (Od As Single, DoPoz As Single, Indeks As Long))
                If pts.Count = 0 Then
                    segmenty.Add((pocz, kon, 0L))
                Else
                    Dim idxPocz = If(rosnaco, pts(0).Indeks - 1L, pts(0).Indeks)
                    segmenty.Add((pocz, pts(0).Pozycja, idxPocz))
                    For i = 0 To pts.Count - 1
                        Dim odP = pts(i).Pozycja
                        Dim doP = If(i + 1 < pts.Count, pts(i + 1).Pozycja, kon)
                        Dim idxSeg = If(rosnaco, pts(i).Indeks, pts(i).Indeks - 1L)
                        segmenty.Add((odP, doP, idxSeg))
                        Select Case krawedz
                            Case 0
                                dzielniki.Add((New PointF(odP, granicaZew.Top), New PointF(odP, granicaWew.Top)))
                            Case 1
                                dzielniki.Add((New PointF(granicaWew.Right, odP), New PointF(granicaZew.Right, odP)))
                            Case 2
                                dzielniki.Add((New PointF(odP, granicaWew.Bottom), New PointF(odP, granicaZew.Bottom)))
                            Case 3
                                dzielniki.Add((New PointF(granicaZew.Left, odP), New PointF(granicaWew.Left, odP)))
                        End Select
                    Next
                End If

                For Each seg In segmenty
                    Dim rect As RectangleF
                    Select Case krawedz
                        Case 0
                            rect = New RectangleF(seg.Od, mapa.Top - gruboscPasa, seg.DoPoz - seg.Od, gruboscPasa)
                        Case 1
                            rect = New RectangleF(mapa.Right, seg.Od, gruboscPasa, seg.DoPoz - seg.Od)
                        Case 2
                            rect = New RectangleF(seg.Od, mapa.Bottom, seg.DoPoz - seg.Od, gruboscPasa)
                        Case Else
                            rect = New RectangleF(mapa.Left - gruboscPasa, seg.Od, gruboscPasa, seg.DoPoz - seg.Od)
                    End Select
                    If rect.Width <= 0 OrElse rect.Height <= 0 Then Continue For
                    If pas.HasValue AndAlso Not RectangleF.Inflate(rect, 2, 2).IntersectsWith(pas.Value) Then Continue For
                    Dim ciemny = (Math.Abs(seg.Indeks) Mod 2L = 0L)
                    g.FillRectangle(If(ciemny, ciemnyPedzel, Brushes.White), rect)
                Next
            Next

            Dim naroznikiPasy = {
                New RectangleF(mapa.Left - gruboscPasa, mapa.Top - gruboscPasa, gruboscPasa, gruboscPasa),
                New RectangleF(mapa.Right, mapa.Top - gruboscPasa, gruboscPasa, gruboscPasa),
                New RectangleF(mapa.Right, mapa.Bottom, gruboscPasa, gruboscPasa),
                New RectangleF(mapa.Left - gruboscPasa, mapa.Bottom, gruboscPasa, gruboscPasa)
            }
            For Each r In naroznikiPasy
                If Not pas.HasValue OrElse RectangleF.Inflate(r, 2, 2).IntersectsWith(pas.Value) Then
                    g.FillRectangle(Brushes.White, r)
                End If
            Next

            g.DrawRectangle(obrysPioro, granicaZew.X, granicaZew.Y, granicaZew.Width, granicaZew.Height)
            g.DrawRectangle(obrysPioro, granicaWew.X, granicaWew.Y, granicaWew.Width, granicaWew.Height)

            For Each linia In dzielniki
                If Not pas.HasValue OrElse (Math.Max(linia.Item1.Y, linia.Item2.Y) + 2 >= pas.Value.Top AndAlso
                                            Math.Min(linia.Item1.Y, linia.Item2.Y) - 2 <= pas.Value.Bottom) Then
                    g.DrawLine(obrysPioro, linia.Item1, linia.Item2)
                End If
            Next

            Dim kreskiNarozne = {
                (New PointF(granicaZew.Left, granicaWew.Top), New PointF(granicaWew.Left, granicaWew.Top)),
                (New PointF(granicaWew.Left, granicaZew.Top), New PointF(granicaWew.Left, granicaWew.Top)),
                (New PointF(granicaWew.Right, granicaZew.Top), New PointF(granicaZew.Right, granicaWew.Top)),
                (New PointF(granicaWew.Right, granicaWew.Top), New PointF(granicaWew.Right, granicaWew.Top)),
                (New PointF(granicaWew.Right, granicaWew.Bottom), New PointF(granicaZew.Right, granicaWew.Bottom)),
                (New PointF(granicaWew.Right, granicaWew.Bottom), New PointF(granicaWew.Right, granicaZew.Bottom)),
                (New PointF(granicaZew.Left, granicaWew.Bottom), New PointF(granicaWew.Left, granicaWew.Bottom)),
                (New PointF(granicaWew.Left, granicaWew.Bottom), New PointF(granicaWew.Left, granicaZew.Bottom))
            }
            For Each kn In kreskiNarozne
                If Not pas.HasValue OrElse (Math.Max(kn.Item1.Y, kn.Item2.Y) + 2 >= pas.Value.Top AndAlso
                                            Math.Min(kn.Item1.Y, kn.Item2.Y) - 2 <= pas.Value.Bottom) Then
                    g.DrawLine(obrysPioro, kn.Item1, kn.Item2)
                End If
            Next
        End Using
    End Sub

    Friend Sub Rysuj(g As Graphics, arkusz As ArkuszAtlasu, pole As Rectangle, krok As Integer, pelna As Boolean,
                     doStrony As Func(Of PunktXY, PointF), dpi As Double, Optional tylkoLinie As Boolean = False,
                     Optional styl As ParametrySiatkiKilometrowej = Nothing,
                     Optional ukladArkusza As UkladWspolrzednych = Nothing)
        Dim narozniki = arkusz.Narozniki()
        Dim etykiety As New List(Of EtykietaRamki)
        g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit
        Dim kolorLinii = If(styl IsNot Nothing, styl.KolorLinii, Color.FromArgb(115, 28, 58, 87))
        Dim gruboscLinii = If(styl IsNot Nothing, Math.Max(0.5F, styl.GruboscLiniiPx) * CSng(dpi / 150.0), CSng(dpi / 150.0))
        Dim rozmiarCzcionkiPx = If(styl IsNot Nothing, CSng(styl.RozmiarCzcionkiPt * dpi / 72.0), CSng(2.05 * dpi / 25.4))
        Dim trybOpisow = If(styl IsNot Nothing, styl.Opisy, OpisySiatkiArkusza.WszystkieKrawedzie)
        Dim pelneMetry = If(styl IsNot Nothing, styl.OpisujPelneMetry, True)
        Dim czyZebra = Not tylkoLinie AndAlso styl IsNot Nothing AndAlso styl.StylRamki = StylRamkiSiatki.NaprzemiennaZebra
        Dim gruboscZebry = If(czyZebra, GruboscPasaZebry(CSng(PlanAtlasu.MarginesSiatkiMm * dpi / 25.4), dpi), 0.0F)
        Dim poleEtykiet = If(czyZebra, Rectangle.Round(RectangleF.Inflate(pole, gruboscZebry, gruboscZebry)), pole)
        Dim przecieciaZebry(3) As List(Of (Pozycja As Single, Indeks As Long))
        For i = 0 To 3
            przecieciaZebry(i) = New List(Of (Pozycja As Single, Indeks As Long))()
        Next
        Dim czyGeo = styl IsNot Nothing AndAlso styl.UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna AndAlso ukladArkusza IsNot Nothing

        Using linia As New Pen(kolorLinii, gruboscLinii),
              kreska As New Pen(Color.FromArgb(39, 62, 81), CSng(dpi / 120)),
              czcionka As New Font("Segoe UI", rozmiarCzcionkiPx, FontStyle.Regular, GraphicsUnit.Pixel),
              format As New StringFormat(StringFormat.GenericTypographic) With {
                  .Alignment = StringAlignment.Center,
                  .LineAlignment = StringAlignment.Near,
                  .FormatFlags = StringFormatFlags.NoWrap Or StringFormatFlags.MeasureTrailingSpaces}
            If czyGeo Then
                Dim probkiGeo As New List(Of PunktGeo)
                For i = 0 To 3
                    Dim a = narozniki(i), b = narozniki((i + 1) Mod 4)
                    probkiGeo.Add(ukladArkusza.DoWgs84(a))
                    probkiGeo.Add(ukladArkusza.DoWgs84(New PunktXY((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0)))
                Next
                Dim minLon = probkiGeo.Min(Function(p) p.Dlugosc), maxLon = probkiGeo.Max(Function(p) p.Dlugosc)
                Dim minLat = probkiGeo.Min(Function(p) p.Szerokosc), maxLat = probkiGeo.Max(Function(p) p.Szerokosc)
                Dim rozpietosc = Math.Max(maxLon - minLon, maxLat - minLat)
                Dim krokSek = If(styl.KrokSekundy > 0, styl.KrokSekundy, SiatkaKilometrowa.DobierzKrokKatowySekundy(rozpietosc))
                krokSek = SiatkaKilometrowa.OgraniczGestoscKrokuKatowego(krokSek, rozpietosc)
                Dim zapas = krokSek / 3600.0
                Dim pokazSek = (krokSek < 60 OrElse krokSek Mod 60 <> 0)
                For Each wschod In {True, False}
                    Dim pocz = If(wschod, minLon, minLat) - zapas
                    Dim kon = If(wschod, maxLon, maxLat) + zapas
                    Dim drOd = If(wschod, minLat, minLon) - zapas
                    Dim drDo = If(wschod, maxLat, maxLon) + zapas
                    Dim idxOd = CLng(Math.Floor(pocz * 3600.0 / krokSek))
                    Dim idxDo = CLng(Math.Ceiling(kon * 3600.0 / krokSek))
                    For idx As Long = idxOd To idxDo
                        Dim wsp = idx * (krokSek / 3600.0)
                        Const probekLinii As Integer = 24
                        Dim punkty(probekLinii) As PointF
                        For s = 0 To probekLinii
                            Dim t = drOd + (drDo - drOd) * s / probekLinii
                            Dim geo = If(wschod, New PunktGeo(t, wsp), New PunktGeo(wsp, t))
                            punkty(s) = doStrony(arkusz.NaArkusz(ukladArkusza.ZWgs84(geo)))
                        Next
                        If pelna Then
                            Dim st = g.Save()
                            g.SetClip(pole, CombineMode.Intersect)
                            g.DrawLines(linia, punkty)
                            g.Restore(st)
                        End If
                        If tylkoLinie Then Continue For
                        Dim przeciecia = PrzecieciaKrawedzi(punkty, pole)
                        If przeciecia.Count = 0 Then Continue For
                        For Each pr In przeciecia
                            If czyZebra AndAlso ((wschod AndAlso (pr.Krawedz = 0 OrElse pr.Krawedz = 2)) OrElse
                                                 (Not wschod AndAlso (pr.Krawedz = 1 OrElse pr.Krawedz = 3))) Then
                                Dim poz = If(pr.Krawedz Mod 2 = 1, pr.Punkt.Y, pr.Punkt.X)
                                przecieciaZebry(pr.Krawedz).Add((poz, idx))
                            End If
                            If trybOpisow = OpisySiatkiArkusza.Brak Then Continue For
                            If trybOpisow = OpisySiatkiArkusza.GoraILewa AndAlso (pr.Krawedz = 1 OrElse pr.Krawedz = 2) Then Continue For
                            Dim tekst = SiatkaKilometrowa.FormatujWspolrzednaGeo(wsp, wschod, pokazSek)
                            etykiety.Add(UtworzZnak(poleEtykiet, pr.Punkt, pr.Krawedz, wschod, tekst, czcionka, g,
                                                    format, CSng(1.2 * dpi / 25.4)))
                        Next
                    Next
                Next
            Else
                Dim rozpietosc = Math.Max(narozniki.Max(Function(p) p.X) - narozniki.Min(Function(p) p.X),
                                         narozniki.Max(Function(p) p.Y) - narozniki.Min(Function(p) p.Y))
                Dim krokWspolny = SiatkaKilometrowa.OgraniczGestoscKroku(krok, rozpietosc)
                For Each wschod In {True, False}
                    Dim os As Func(Of PunktXY, Double) = Function(p) If(wschod, p.Y, p.X)
                    Dim min = narozniki.Min(os), max = narozniki.Max(os)
                    For wspolrzedna As Double = Math.Ceiling(min / krokWspolny) * krokWspolny To max Step krokWspolny
                        Dim przeciecia As New List(Of (Punkt As PointF, Krawedz As Integer))
                        For i = 0 To 3
                            Dim a = narozniki(i), b = narozniki((i + 1) Mod 4)
                            Dim aw = os(a), bw = os(b)
                            If Not ((aw <= wspolrzedna AndAlso bw > wspolrzedna) OrElse (bw <= wspolrzedna AndAlso aw > wspolrzedna)) Then Continue For
                            Dim t = (wspolrzedna - aw) / (bw - aw)
                            Dim p As New PunktXY(a.X + t * (b.X - a.X), a.Y + t * (b.Y - a.Y))
                            przeciecia.Add((doStrony(arkusz.NaArkusz(p)), i))
                        Next
                        If przeciecia.Count <> 2 Then Continue For
                        If pelna Then g.DrawLine(linia, przeciecia(0).Punkt, przeciecia(1).Punkt)
                        If tylkoLinie Then Continue For
                        Dim idxKomorki = CLng(Math.Round(wspolrzedna / krokWspolny))
                        For Each pr In przeciecia
                            If czyZebra AndAlso ((wschod AndAlso (pr.Krawedz = 0 OrElse pr.Krawedz = 2)) OrElse
                                                 (Not wschod AndAlso (pr.Krawedz = 1 OrElse pr.Krawedz = 3))) Then
                                Dim poz = If(pr.Krawedz Mod 2 = 1, pr.Punkt.Y, pr.Punkt.X)
                                przecieciaZebry(pr.Krawedz).Add((poz, idxKomorki))
                            End If
                        Next
                        If trybOpisow = OpisySiatkiArkusza.Brak Then Continue For
                        Dim tekst = RendererNakladekWydruku.FormatujEtykieteWspolrzednej(wspolrzedna, krokWspolny, pelneMetry)
                        If Not pelneMetry AndAlso Math.Abs(wspolrzedna) >= 1000.0 Then tekst &= " km"
                        If Math.Abs(Math.Sin(arkusz.Kat)) > 0.00001 Then tekst = If(wschod, "E ", "N ") & tekst
                        For Each p In przeciecia
                            If trybOpisow = OpisySiatkiArkusza.GoraILewa AndAlso (p.Krawedz = 1 OrElse p.Krawedz = 2) Then Continue For
                            etykiety.Add(UtworzZnak(poleEtykiet, p.Punkt, p.Krawedz, wschod, tekst, czcionka, g,
                                                    format, CSng(1.2 * dpi / 25.4)))
                        Next
                    Next
                Next
            End If
            If tylkoLinie Then Return
            If czyZebra Then
                RysujRamkeZebra(g, pole, przecieciaZebry, gruboscZebry, dpi)
            Else
                g.DrawRectangle(kreska, pole)
            End If
            Dim marginesStrony = CSng(1.0 * dpi / 25.4)
            Dim obszarEtykiet = RectangleF.Inflate(g.VisibleClipBounds, -marginesStrony, -marginesStrony)
            For Each etykieta In WybierzEtykiety(etykiety, obszarEtykiet, CSng(0.6 * dpi / 25.4))
                g.DrawLine(kreska, etykieta.KreskaStart, etykieta.KreskaKoniec)
                RysujEtykiete(g, etykieta, czcionka, format)
            Next
        End Using
    End Sub

    Friend Function WybierzEtykiety(kandydaci As IEnumerable(Of EtykietaRamki), strona As RectangleF,
                                   odstep As Single) As List(Of EtykietaRamki)
        Dim wynik As New List(Of EtykietaRamki)
        ' Na poziomych krawędziach pierwszeństwo ma E, na pionowych N. Potem wygrywa etykieta bliżej środka krawędzi.
        For Each etykieta In kandydaci.OrderByDescending(Function(e) e.ZgodnaOs).
            ThenBy(Function(e) e.OdSrodkaKrawedzi).ThenBy(Function(e) e.Tekst, StringComparer.Ordinal)
            If Not strona.Contains(etykieta.Pole) Then Continue For
            Dim pole = etykieta.Pole
            pole.Inflate(odstep, odstep)
            If wynik.Any(Function(e) e.Pole.IntersectsWith(pole)) Then Continue For
            wynik.Add(etykieta)
        Next
        Return wynik
    End Function

    Friend Sub RysujEtykiete(g As Graphics, etykieta As EtykietaRamki, czcionka As Font, format As StringFormat)
        Dim stan = g.Save()
        g.TranslateTransform(etykieta.Kotwica.X, etykieta.Kotwica.Y)
        If etykieta.Pion Then g.RotateTransform(-90)
        g.DrawString(etykieta.Tekst, czcionka, Brushes.Black, 0, etykieta.Przesuniecie, format)
        g.Restore(stan)
    End Sub

    Friend Function UtworzZnak(pole As Rectangle, p As PointF, krawedz As Integer,
                               wschod As Boolean, tekst As String, czcionka As Font,
                               g As Graphics, format As StringFormat, dlugosc As Single) As EtykietaRamki
        Dim pion = krawedz Mod 2 = 1
        Dim x As Single = If(pion, If(krawedz = 1, pole.Right, pole.Left), p.X)
        Dim y As Single = If(pion, p.Y, If(krawedz = 0, pole.Top, pole.Bottom))
        Dim znak = If(krawedz = 0 OrElse krawedz = 3, -1, 1)
        Dim dx As Single = If(pion, znak * dlugosc, 0)
        Dim dy As Single = If(pion, 0, znak * dlugosc)
        Dim rozmiar = g.MeasureString(tekst, czcionka, PointF.Empty, format)
        Dim kotwica As New PointF(x + dx, y + dy)
        Dim przes = If(krawedz = 0 OrElse krawedz = 3, -rozmiar.Height, 0)
        Dim granice = If(pion,
            New RectangleF(kotwica.X + przes, kotwica.Y - rozmiar.Width / 2.0F, rozmiar.Height, rozmiar.Width),
            New RectangleF(kotwica.X - rozmiar.Width / 2.0F, kotwica.Y + przes, rozmiar.Width, rozmiar.Height))
        Dim odSrodka = If(pion, Math.Abs(y - (pole.Top + pole.Bottom) / 2.0F),
                                Math.Abs(x - (pole.Left + pole.Right) / 2.0F))
        Return New EtykietaRamki With {
            .Pole = granice, .Kotwica = kotwica,
            .KreskaStart = New PointF(x, y), .KreskaKoniec = kotwica,
            .Pion = pion, .Tekst = tekst,
            .Przesuniecie = przes, .ZgodnaOs = wschod <> pion, .OdSrodkaKrawedzi = odSrodka}
    End Function
End Module

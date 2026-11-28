Imports System.Drawing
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

    Friend Sub Rysuj(g As Graphics, arkusz As ArkuszAtlasu, pole As Rectangle, krok As Integer, pelna As Boolean,
                     doStrony As Func(Of PunktXY, PointF), dpi As Double)
        Dim narozniki = arkusz.Narozniki()
        Dim etykiety As New List(Of EtykietaRamki)
        g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit
        Using linia As New Pen(Color.FromArgb(115, 28, 58, 87), CSng(dpi / 150)),
              kreska As New Pen(Color.FromArgb(39, 62, 81), CSng(dpi / 120)),
              czcionka As New Font("Segoe UI", CSng(2.05 * dpi / 25.4), FontStyle.Regular, GraphicsUnit.Pixel),
              format As New StringFormat(StringFormat.GenericTypographic) With {
                  .Alignment = StringAlignment.Center,
                  .LineAlignment = StringAlignment.Near,
                  .FormatFlags = StringFormatFlags.NoWrap Or StringFormatFlags.MeasureTrailingSpaces}
            g.DrawRectangle(kreska, pole)
            For Each wschod In {True, False}
                Dim os As Func(Of PunktXY, Double) = Function(p) If(wschod, p.Y, p.X)
                Dim min = narozniki.Min(os), max = narozniki.Max(os)
                Dim krokOsi = krok
                If (max - min) / krok > 120 Then
                    krokOsi = Math.Max(krok, CInt(Math.Ceiling((max - min) / (krok * 80.0))) * krok)
                End If
                For wspolrzedna As Double = Math.Ceiling(min / krokOsi) * krokOsi To max Step krokOsi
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
                    Dim tekst = RendererNakladekWydruku.FormatujEtykieteWspolrzednej(wspolrzedna, krok, True)
                    If Math.Abs(Math.Sin(arkusz.Kat)) > 0.00001 Then tekst = If(wschod, "E ", "N ") & tekst
                    For Each p In przeciecia
                        etykiety.Add(UtworzZnak(pole, p.Punkt, p.Krawedz, wschod, tekst, czcionka, g,
                                                format, CSng(1.2 * dpi / 25.4)))
                    Next
                Next
            Next
            Dim marginesStrony = CSng(1.0 * dpi / 25.4)
            Dim obszarEtykiet = RectangleF.Inflate(g.VisibleClipBounds, -marginesStrony, -marginesStrony)
            For Each etykieta In WybierzEtykiety(etykiety, obszarEtykiet, CSng(0.6 * dpi / 25.4))
                g.DrawLine(kreska, etykieta.KreskaStart, etykieta.KreskaKoniec)
                Dim stan = g.Save()
                g.TranslateTransform(etykieta.Kotwica.X, etykieta.Kotwica.Y)
                If etykieta.Pion Then g.RotateTransform(-90)
                g.DrawString(etykieta.Tekst, czcionka, Brushes.Black, 0, etykieta.Przesuniecie, format)
                g.Restore(stan)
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

    Private Function UtworzZnak(pole As Rectangle, p As PointF, krawedz As Integer,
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

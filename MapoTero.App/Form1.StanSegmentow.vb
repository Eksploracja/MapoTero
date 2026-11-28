Imports System.Threading.Tasks
Imports GMap.NET
Imports MapoTero.Core

Partial Public Class Form1
    Private _lnkProblemySegmentow As LinkLabel
    Private _stanSegmentow As StanSegmentowSesji
    Private _indeksProblemow As ObszarProblemowSegmentow
    Private _pokazProblemy As Boolean
    Private _wersjaWidokuProblemow As Integer
    Private _poczatekKliknieciaProblemu As Point?
    Private _widokProblemow As (Rog As PointLatLng, Zoom As Double, Rozmiar As Size, Dpi As Integer)?
    Private _znakiProblemow As New List(Of ZnakProblemuSegmentu)

    Private NotInheritable Class ZnakProblemuSegmentu
        Public Zasieg As Zasieg
        Public Pole As Rectangle
        Public Obrys As Point()
        Public Problem As ProblemSegmentuSesji
        Public Liczba As Integer
        Public Braki As Integer
    End Class

    Private Sub WyczyscStanSegmentow()
        _wersjaWidokuProblemow += 1
        _stanSegmentow = Nothing
        _indeksProblemow = Nothing
        _widokProblemow = Nothing
        _znakiProblemow.Clear()
        _poczatekKliknieciaProblemu = Nothing
        If _pokazProblemy Then
            _pokazProblemy = False
            mapa.Invalidate()
        End If
        If _lnkProblemySegmentow IsNot Nothing Then _lnkProblemySegmentow.Visible = False
    End Sub

    Private Async Sub PrzygotujStanSegmentow(folder As String, siatka As Siatka, Optional wynik As StanSegmentowSesji = Nothing)
        WyczyscStanSegmentow()
        If Not siatka.Poprawna OrElse String.IsNullOrWhiteSpace(folder) Then Return
        Dim wersja = _wersjaWidokuProblemow
        Try
            Dim dane = Await Task.Run(
                Function()
                    Dim stan = If(wynik, StanSegmentowSesji.Wczytaj(folder, siatka))
                    Dim indeks = If(stan IsNot Nothing AndAlso stan.Problemy.Count > 0, New ObszarProblemowSegmentow(stan.Problemy), Nothing)
                    Return (Stan:=stan, Indeks:=indeks)
                End Function)
            If IsDisposed OrElse Disposing OrElse wersja <> _wersjaWidokuProblemow OrElse
               Not String.Equals(FolderSesji, folder, StringComparison.OrdinalIgnoreCase) Then Return
            _stanSegmentow = dane.Stan
            _indeksProblemow = dane.Indeks
            OdswiezPodpowiedzBelki()
        Catch ex As IO.IOException
            Debug.WriteLine(ex)
        Catch ex As UnauthorizedAccessException
            Debug.WriteLine(ex)
        Catch ex As System.Text.Json.JsonException
            Debug.WriteLine(ex)
        End Try
    End Sub

    Private Sub AktualizujLinkProblemowSegmentow(trwa As Boolean)
        If _lnkProblemySegmentow Is Nothing Then Return
        _lnkProblemySegmentow.Visible = Not trwa AndAlso _indeksProblemow IsNot Nothing
        _lnkProblemySegmentow.Text = If(_pokazProblemy, "Ukryj problemy na mapie", "Pokaż problemy na mapie")
    End Sub

    Private Function PodsumowanieProblemowSegmentow() As String
        Dim stan = _stanSegmentow
        Dim czesci As New List(Of String)
        If stan.BrakObrazu > 0 Then czesci.Add($"Bez obrazu: {stan.BrakObrazu:N0}/{stan.Wszystkie:N0}")
        If stan.PoprzednieObrazy > 0 Then czesci.Add($"Poprzedni obraz: {stan.PoprzednieObrazy:N0}")
        Dim inne = stan.ZObrazemIProblemem - stan.PoprzednieObrazy
        If inne > 0 Then czesci.Add($"Inne problemy: {inne:N0}")
        If _indeksProblemow Is Nothing Then
            If stan.BrakObrazu <> stan.Wszystkie Then czesci.Add("Zbyt wiele lokalizacji do wyświetlenia.")
            If Not String.IsNullOrWhiteSpace(stan.PierwszaPrzyczyna) Then czesci.Add(stan.PierwszaPrzyczyna)
        ElseIf _pokazProblemy Then
            czesci.Add("Czerwony – brak, bursztynowy – obraz dostępny.")
        End If
        Return String.Join(" · ", czesci)
    End Function

    Private Sub PrzelaczProblemySegmentow()
        If _indeksProblemow Is Nothing Then Return
        _pokazProblemy = Not _pokazProblemy
        _widokProblemow = Nothing
        OdswiezPodpowiedzBelki()
        If _pokazProblemy Then PokazObszarNaMapie()
        mapa.Invalidate()
    End Sub

    Private Function PunktyKomorkiProblemu(z As Zasieg) As Point()
        Dim u = Ustawienia.Uklad
        Return {z.LewyGorny, z.PrawyGorny, z.PrawyDolny, z.LewyDolny}.Select(
            Function(n)
                Dim geo = u.DoWgs84(n)
                Dim p = mapa.FromLatLngToLocal(New PointLatLng(geo.Szerokosc, geo.Dlugosc))
                Return New Point(CInt(p.X), CInt(p.Y))
            End Function).ToArray()
    End Function

    Private Shared Function PolePunktowProblemow(punkty As Point()) As Rectangle
        Return Rectangle.FromLTRB(punkty.Min(Function(p) p.X), punkty.Min(Function(p) p.Y),
                                  punkty.Max(Function(p) p.X) + 1, punkty.Max(Function(p) p.Y) + 1)
    End Function

    Private Sub RozmiescProblemySegmentow()
        _znakiProblemow.Clear()
        Dim widok = mapa.ClientRectangle
        If widok.IsEmpty Then Return
        Dim bok = Math.Max(1, Px(40))
        While Math.Ceiling(widok.Width / CDbl(bok)) * Math.Ceiling(widok.Height / CDbl(bok)) > 300
            bok += Math.Max(1, Px(4))
        End While

        Dim pola As New Dictionary(Of Point, ZnakProblemuSegmentu)
        DodajWidoczneProblemy(_indeksProblemow, BiezacaSiatka(), widok, bok, pola)
        _znakiProblemow.AddRange(pola.Values)
    End Sub

    Private Sub DodajWidoczneProblemy(wezel As ObszarProblemowSegmentow, siatka As Siatka, widok As Rectangle, bok As Integer,
                                      pola As Dictionary(Of Point, ZnakProblemuSegmentu))
        Dim zasieg = wezel.Zasieg(siatka)
        Dim pole = PolePunktowProblemow(PunktyKomorkiProblemu(zasieg))
        If Not widok.IntersectsWith(pole) Then Return

        If wezel.Liczba > 1 AndAlso pole.Width <= bok AndAlso pole.Height <= bok Then
            DodajZnakProblemu(zasieg, pole, Nothing, Nothing, wezel.Liczba, wezel.Braki, widok, bok, pola)
        ElseIf wezel.Dzieci IsNot Nothing Then
            For Each dziecko In wezel.Dzieci
                DodajWidoczneProblemy(dziecko, siatka, widok, bok, pola)
            Next
        Else
            For Each problem In wezel.Problemy
                Dim komorka = siatka.Segment(problem.Wiersz, problem.Kolumna)
                Dim obrys = PunktyKomorkiProblemu(komorka)
                Dim poleKomorki = PolePunktowProblemow(obrys)
                If widok.IntersectsWith(poleKomorki) Then
                    DodajZnakProblemu(komorka, poleKomorki, obrys, problem, 1, If(problem.BrakObrazu, 1, 0), widok, bok, pola)
                End If
            Next
        End If
    End Sub

    Private Shared Sub DodajZnakProblemu(zasieg As Zasieg, pole As Rectangle, obrys As Point(), problem As ProblemSegmentuSesji,
                                        liczba As Integer, braki As Integer, widok As Rectangle, bok As Integer,
                                        pola As Dictionary(Of Point, ZnakProblemuSegmentu))
        pole = Rectangle.Intersect(pole, widok)
        Dim komorka As New Point((pole.Left + pole.Width \ 2) \ bok, (pole.Top + pole.Height \ 2) \ bok)
        Dim znak As ZnakProblemuSegmentu = Nothing
        If pola.TryGetValue(komorka, znak) Then
            znak.Liczba += liczba
            znak.Braki += braki
            znak.Problem = Nothing
            znak.Obrys = Nothing
            znak.Pole = Rectangle.Union(znak.Pole, pole)
            znak.Zasieg = New Zasieg(Math.Min(znak.Zasieg.XDol, zasieg.XDol), Math.Min(znak.Zasieg.YLewy, zasieg.YLewy),
                                     Math.Max(znak.Zasieg.XGora, zasieg.XGora), Math.Max(znak.Zasieg.YPrawy, zasieg.YPrawy))
        Else
            pola.Add(komorka, New ZnakProblemuSegmentu With {
                .Zasieg = zasieg, .Pole = pole, .Liczba = liczba, .Braki = braki, .Problem = problem, .Obrys = obrys})
        End If
    End Sub

    Private Sub RysujProblemySegmentow(sender As Object, e As PaintEventArgs)
        If Not _pokazProblemy OrElse _indeksProblemow Is Nothing OrElse _przeciaganyUchwyt IsNot Nothing Then Return

        Dim widok = (Rog:=mapa.FromLocalToLatLng(0, 0), Zoom:=mapa.Zoom, Rozmiar:=mapa.ClientSize, Dpi:=DeviceDpi)
        If Not _widokProblemow.HasValue OrElse Not _widokProblemow.Value.Equals(widok) Then
            RozmiescProblemySegmentow()
            _widokProblemow = widok
        End If

        Dim czerwony = Color.FromArgb(168, 25, 28), bursztynowy = Color.FromArgb(153, 89, 7)
        Using brak As New SolidBrush(czerwony), ostrzezenie As New SolidBrush(bursztynowy),
              pioroBrak As New Pen(czerwony, Px(2)), pioroOstrzezenie As New Pen(bursztynowy, Px(2)),
              pioroTlo As New Pen(Color.White, Px(4)), ramka As New Pen(Color.White, Px(1))
            pioroOstrzezenie.DashStyle = Drawing2D.DashStyle.Dash
            For Each znak In _znakiProblemow
                If CzyRysowacObrys(znak) Then
                    e.Graphics.DrawPolygon(pioroTlo, znak.Obrys)
                    e.Graphics.DrawPolygon(If(znak.Braki > 0, pioroBrak, pioroOstrzezenie), znak.Obrys)
                Else
                    Dim prostokat = PoleKropkiProblemu(znak)
                    e.Graphics.FillEllipse(If(znak.Braki > 0, brak, ostrzezenie), prostokat)
                    e.Graphics.DrawEllipse(ramka, prostokat)
                    If znak.Liczba > 1 Then
                        TextRenderer.DrawText(e.Graphics, znak.Liczba.ToString(), Font, prostokat, Color.White,
                                              TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
                    End If
                End If
            Next
        End Using
    End Sub

    Private Function CzyRysowacObrys(znak As ZnakProblemuSegmentu) As Boolean
        Return znak.Obrys IsNot Nothing AndAlso znak.Pole.Width >= Px(14) AndAlso znak.Pole.Height >= Px(14)
    End Function

    Private Function PoleKropkiProblemu(znak As ZnakProblemuSegmentu) As Rectangle
        Dim szerokosc = If(znak.Liczba > 1, Math.Max(Px(23), TextRenderer.MeasureText(znak.Liczba.ToString(), Font).Width), Px(10))
        Dim wysokosc = Px(If(znak.Liczba > 1, 21, 10))
        Return New Rectangle(znak.Pole.Left + (znak.Pole.Width - szerokosc) \ 2,
                             znak.Pole.Top + (znak.Pole.Height - wysokosc) \ 2, szerokosc, wysokosc)
    End Function

    Private Sub KlikniecieProblemuSegmentu(e As MouseEventArgs)
        Dim poczatek = _poczatekKliknieciaProblemu
        _poczatekKliknieciaProblemu = Nothing
        If Not _pokazProblemy OrElse e.Button <> MouseButtons.Left OrElse Not poczatek.HasValue OrElse
           Math.Abs(e.X - poczatek.Value.X) > Px(4) OrElse Math.Abs(e.Y - poczatek.Value.Y) > Px(4) Then Return

        For Each znak In _znakiProblemow
            Dim pole = If(CzyRysowacObrys(znak), znak.Pole, PoleKropkiProblemu(znak))
            If Not pole.Contains(e.Location) Then Continue For
            Dim opis As String
            If znak.Problem IsNot Nothing Then
                Dim problem = znak.Problem
                Dim status = If(problem.BrakObrazu, "Brak obrazu", If(problem.PoprzedniObraz, "Poprzedni obraz dostępny", "Obraz dostępny"))
                opis = problem.Nazwa & " · " & status & vbCrLf & problem.Przyczyna
            Else
                opis = $"Bez obrazu: {znak.Braki:N0} · Z obrazem i problemem: {znak.Liczba - znak.Braki:N0}"
                Dim z = znak.Zasieg, wersja = _wersjaWidokuProblemow
                'GMap.NET zwalnia przeciąganie dopiero po obsłudze zdarzenia MouseUp.
                BeginInvoke(Sub()
                                If _pokazProblemy AndAlso wersja = _wersjaWidokuProblemow Then PrzyblizGrupeProblemow(z)
                            End Sub)
            End If
            ToolTip1.Show(opis, mapa, e.X + Px(10), e.Y + Px(10), 6500)
            Exit For
        Next
    End Sub

    Private Sub PrzyblizGrupeProblemow(z As Zasieg)
        Dim u = Ustawienia.Uklad
        Dim narozniki = {u.DoWgs84(z.LewyGorny), u.DoWgs84(z.PrawyGorny), u.DoWgs84(z.PrawyDolny), u.DoWgs84(z.LewyDolny)}
        Dim lewa = narozniki.Min(Function(p) p.Dlugosc), prawa = narozniki.Max(Function(p) p.Dlugosc)
        Dim gora = narozniki.Max(Function(p) p.Szerokosc), dol = narozniki.Min(Function(p) p.Szerokosc)
        Dim poprzednie = mapa.Zoom
        mapa.SetZoomToFitRect(RectLatLng.FromLTRB(lewa, gora, prawa, dol))
        If mapa.Zoom <= poprzednie AndAlso poprzednie < mapa.MaxZoom Then
            mapa.Position = New PointLatLng((gora + dol) / 2, (lewa + prawa) / 2)
            mapa.Zoom = Math.Min(mapa.MaxZoom, poprzednie + 1)
        End If
        mapa.Invalidate()
    End Sub
End Class

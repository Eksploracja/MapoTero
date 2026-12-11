'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'Licencja GPL-3.0-or-later.

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports GMap.NET
Imports GMap.NET.MapProviders
Imports GMap.NET.WindowsForms
Imports MapoTero.Core

Partial Public Class FormKreatorMapy
    Private Shared ReadOnly WidokPolski As RectLatLng = RectLatLng.FromLTRB(14, 55, 24.2, 48.9)
    Private _obszarDoPotwierdzenia As Boolean
    Private _obszarZOknaGlownego As Boolean
    Private _wybieramNarozniki As Boolean
    Private _pierwszyNaroznikPodgladu As PointLatLng?
    Private _przyciskGestu As MouseButtons
    Private _kierunekUchwytu As Point
    Private _obrysGranic As Zasieg?
    Private _punktEkranuGranic As Point
    Private _mapaObszaru As MapaOrientacyjnaKreatora
    Private _ostatniKrokMapy As Integer
    Private _ostatniZasiegMapy As Zasieg
    Private _dopasujPoPokazaniuMapy As Boolean
    Private _filtrKolkaMapy As FiltrKolkaMapy

    Private NotInheritable Class FiltrKolkaMapy
        Implements IMessageFilter

        Private Const WM_MOUSEWHEEL As Integer = &H20A
        Private ReadOnly _kreator As FormKreatorMapy

        Public Sub New(kreator As FormKreatorMapy)
            _kreator = kreator
        End Sub

        Private Shared Function SignedLoWord(wartosc As Long) As Integer
            Dim w = CInt(wartosc And &HFFFFL)
            Return If(w >= &H8000, w - &H10000, w)
        End Function

        Public Function PreFilterMessage(ByRef m As Message) As Boolean Implements IMessageFilter.PreFilterMessage
            If m.Msg <> WM_MOUSEWHEEL Then Return False
            Dim mapa = _kreator._mapaObszaru
            If _kreator.IsDisposed OrElse Not _kreator.Visible OrElse mapa Is Nothing OrElse Not mapa.Visible OrElse
               Not mapa.IsHandleCreated OrElse mapa.Focused OrElse
               (_kreator._biezacyKrok <> 2 AndAlso _kreator._biezacyKrok <> 4) OrElse
               _kreator._przyciskGestu <> MouseButtons.None Then Return False

            Dim cel = Control.FromHandle(m.HWnd)
            If cel Is Nothing OrElse cel.FindForm() IsNot _kreator Then Return False
            Dim aktywna = _kreator.ActiveControl
            While TypeOf aktywna Is ContainerControl AndAlso DirectCast(aktywna, ContainerControl).ActiveControl IsNot Nothing
                aktywna = DirectCast(aktywna, ContainerControl).ActiveControl
            End While
            If TypeOf aktywna Is ComboBox AndAlso DirectCast(aktywna, ComboBox).DroppedDown Then Return False

            Dim raw = m.LParam.ToInt64()
            Dim ekranowy As New Point(SignedLoWord(raw), SignedLoWord(raw >> 16))
            Dim naMapie = mapa.PointToClient(ekranowy)
            If Not mapa.ClientRectangle.Contains(naMapie) Then Return False

            Dim delta = SignedLoWord(m.WParam.ToInt64() >> 16)
            If delta = 0 Then Return False
            _kreator.PrzyblizMapePodKursorem(delta, naMapie)
            Return True
        End Function
    End Class

    Private NotInheritable Class MapaOrientacyjnaKreatora
        Inherits GMapControl

        Private ReadOnly _kreator As FormKreatorMapy

        Public Sub New(kreator As FormKreatorMapy)
            _kreator = kreator
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            _kreator.RysujMapeObszaru(e.Graphics)
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            ' GMap.NET zaczyna przesuwać mapę po obsłudze MouseDown, więc przejmujemy tylko gesty zaznaczania.
            If Not _kreator.RozpocznijGestObszaru(e) Then MyBase.OnMouseDown(e)
        End Sub

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            If Not _kreator.PrzesunGestObszaru(e) Then MyBase.OnMouseMove(e)
        End Sub

        Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
            If Not _kreator.ZakonczGestObszaru(e) Then MyBase.OnMouseUp(e)
        End Sub

        Protected Overrides Sub OnMouseWheel(e As MouseEventArgs)
            ' Zoomujemy bezpośrednio względem kursora, żeby zachowanie nie zależało od flagi isMouseOver w GMap.NET.
            _kreator.PrzyblizMapePodKursorem(e.Delta, e.Location)
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            Dim aktywna = _kreator.ActiveControl
            While TypeOf aktywna Is ContainerControl AndAlso DirectCast(aktywna, ContainerControl).ActiveControl IsNot Nothing
                aktywna = DirectCast(aktywna, ContainerControl).ActiveControl
            End While
            If TypeOf aktywna Is TextBoxBase OrElse TypeOf aktywna Is UpDownBase OrElse TypeOf aktywna?.Parent Is UpDownBase OrElse
               TypeOf aktywna Is ComboBox Then Return
            MyBase.OnMouseEnter(e)
        End Sub

        Protected Overrides Sub OnMouseCaptureChanged(e As EventArgs)
            MyBase.OnMouseCaptureChanged(e)
            If Capture OrElse _kreator._przyciskGestu = MouseButtons.None OrElse Not IsHandleCreated Then Return
            ' WinForms może oddać przechwycenie jeszcze przed MouseUp kończącym ten sam gest.
            BeginInvoke(New Action(Sub()
                                       If Not IsDisposed AndAlso Not Capture AndAlso _kreator._przyciskGestu <> MouseButtons.None Then
                                           _kreator.AnulujGestObszaru()
                                       End If
                                   End Sub))
        End Sub
    End Class

    Private Sub PrzygotujMapeObszaru()
        _mapaObszaru = New MapaOrientacyjnaKreatora(Me) With {
            .Name = "mapaObszaru", .AccessibleName = "Mapa orientacyjna OpenStreetMap",
            .TabStop = True, .DragButton = MouseButtons.Left, .CanDragMap = True,
            .MinZoom = 3, .MaxZoom = 19, .Zoom = 5, .ScaleMode = ScaleModes.Integer,
            .Position = New PointLatLng(52, 19.1), .MouseWheelZoomType = MouseWheelZoomType.MousePositionWithoutCenter,
            .EmptyTileColor = StylOkien.TloObszaruPodgladu, .BackColor = StylOkien.TloObszaruPodgladu,
            .ShowCenter = False, .Cursor = Cursors.Hand
        }
        'kreator może otworzyć się przed oknem głównym, więc ustawia folder bufora kafli także sam
        _mapaObszaru.CacheLocation = Program.FolderBuforuKafli()
        If Form1.TrybTestowyBezSieci Then _mapaObszaru.Manager.Mode = AccessMode.CacheOnly
        GMapProvider.UserAgent = Program.UserAgentProgramu
        _mapaObszaru.MapProvider = GMapProviders.OpenStreetMap
        _filtrKolkaMapy = New FiltrKolkaMapy(Me)
        Application.AddMessageFilter(_filtrKolkaMapy)
        AddHandler Disposed, Sub()
                                 If _filtrKolkaMapy IsNot Nothing Then
                                     Application.RemoveMessageFilter(_filtrKolkaMapy)
                                     _filtrKolkaMapy = Nothing
                                 End If
                             End Sub
        AddHandler _mapaObszaru.OnMapZoomChanged, AddressOf OdswiezPrzyciskiMapy
        AddHandler _mapaObszaru.KeyDown, Sub(sender, e)
                                            Select Case e.KeyCode
                                                Case Keys.Add, Keys.Oemplus : ZmienZoomMapy(1)
                                                Case Keys.Subtract, Keys.OemMinus : ZmienZoomMapy(-1)
                                                Case Keys.Home : PokazObszarNaPodgladzie()
                                                Case Else : Return
                                            End Select
                                            e.SuppressKeyPress = True
                                        End Sub
    End Sub

    Private Function AktywnyZasiegMapy() As Zasieg
        If _biezacyKrok = 2 AndAlso rbObszarMapa.Checked AndAlso _obszarDoPotwierdzenia Then Return New Zasieg()
        Return _wybranyZasieg
    End Function

    Private Shared Function NaroznikiMapy(z As Zasieg) As PunktXY()
        Return {z.LewyGorny, z.PrawyGorny, z.PrawyDolny, z.LewyDolny}
    End Function

    Private Function NaroznikiWgs84(z As Zasieg) As PointLatLng()
        Dim uklad = UkladWspolrzednych.PL1992
        If _biezacyKrok = 4 AndAlso _wybranyCel = CelMapy.ProjektCad AndAlso PobierzEfektywnyKorytarz() Is Nothing Then
            uklad = PobierzWybranyUklad()
            z = ZasiegArkuszaCad(uklad, CDbl(numRozmiarPiksela.Value))
        End If
        Return NaroznikiMapy(z).Select(Function(p)
                                          Dim gps = uklad.DoWgs84(p)
                                          Return New PointLatLng(gps.Szerokosc, gps.Dlugosc)
                                      End Function).ToArray()
    End Function

    Private Sub AktualizujPodgladObszaru()
        If _mapaObszaru Is Nothing OrElse (_biezacyKrok <> 2 AndAlso _biezacyKrok <> 4) Then Return
        Dim z = AktywnyZasiegMapy()
        Dim zmianaKroku = _ostatniKrokMapy <> _biezacyKrok
        Dim zmianaZasiegu = Not z.Equals(_ostatniZasiegMapy)
        _ostatniKrokMapy = _biezacyKrok
        _ostatniZasiegMapy = z
        If zmianaKroku OrElse (z.Poprawny AndAlso zmianaZasiegu) OrElse _dopasujPoPokazaniuMapy Then PokazObszarNaPodgladzie()
        btnZoomResetObszar.Text = If(z.Poprawny, "Pokaż cały obszar", "Pokaż Polskę")
        _podpowiedzi.SetToolTip(btnZoomResetObszar, btnZoomResetObszar.Text)
        OdswiezInstrukcjeMapy()
        _mapaObszaru.Invalidate()
        If _biezacyKrok = 2 Then
            OdswiezWyborObszaru()
        Else
            UlozKreator()
        End If
    End Sub

    Private Sub OdswiezInstrukcjeMapy()
        Dim tekst As String
        If _biezacyKrok = 4 Then
            tekst = "Zasięg zapisu"
        ElseIf _przyciskGestu <> MouseButtons.None Then
            tekst = "Puść przycisk, aby zatwierdzić. Esc anuluje."
        ElseIf _wybieramNarozniki Then
            tekst = If(_pierwszyNaroznikPodgladu.HasValue, "Kliknij przeciwległy narożnik.", "Kliknij pierwszy narożnik.") & " Esc anuluje."
        ElseIf UchwytyDostepne() Then
            tekst = "Przeciągnij uchwyty lub prawym, aby zmienić obszar."
        Else
            tekst = "Przeciągnij prawym, aby zaznaczyć. Kółko przybliża."
        End If
        lblStanPodgladuObszar.Text = tekst
        _podpowiedzi.SetToolTip(lblStanPodgladuObszar, tekst)
    End Sub

    Private Sub PokazObszarNaPodgladzie()
        If _przyciskGestu <> MouseButtons.None Then Return
        If Not _mapaObszaru.Visible OrElse _mapaObszaru.ClientSize.Width < 20 OrElse _mapaObszaru.ClientSize.Height < 20 Then
            _dopasujPoPokazaniuMapy = True
            Return
        End If
        Dim z = AktywnyZasiegMapy()
        If Not z.Poprawny Then
            UstawWidokMapy(WidokPolski)
            Return
        End If
        Dim rogi = NaroznikiWgs84(z)
        Dim lewy = rogi.Min(Function(p) p.Lng)
        Dim prawy = rogi.Max(Function(p) p.Lng)
        Dim gora = rogi.Max(Function(p) p.Lat)
        Dim dol = rogi.Min(Function(p) p.Lat)
        Dim marginesX = (prawy - lewy) * 0.1
        Dim marginesY = (gora - dol) * 0.1
        UstawWidokMapy(RectLatLng.FromLTRB(lewy - marginesX, gora + marginesY, prawy + marginesX, dol - marginesY))
    End Sub

    Private Sub UstawWidokMapy(ramka As RectLatLng)
        _mapaObszaru.Position = New PointLatLng(ramka.Lat - ramka.HeightLat / 2, ramka.Lng + ramka.WidthLng / 2)
        _dopasujPoPokazaniuMapy = Not _mapaObszaru.SetZoomToFitRect(ramka)
        OdswiezPrzyciskiMapy()
    End Sub

    Private Sub OdswiezPrzyciskiMapy()
        Dim mozna = _przyciskGestu = MouseButtons.None
        btnZoomMinusObszar.Enabled = mozna AndAlso _mapaObszaru.Zoom > _mapaObszaru.MinZoom
        btnZoomPlusObszar.Enabled = mozna AndAlso _mapaObszaru.Zoom < _mapaObszaru.MaxZoom
        btnZoomResetObszar.Enabled = mozna
    End Sub

    Private Sub ZmienZoomMapy(delta As Integer)
        If _przyciskGestu = MouseButtons.None Then _mapaObszaru.Zoom = Math.Clamp(_mapaObszaru.Zoom + delta, _mapaObszaru.MinZoom, _mapaObszaru.MaxZoom)
    End Sub

    Friend Sub PrzyblizMapePodKursorem(deltaKolka As Integer, punktEkranu As Point)
        If _przyciskGestu <> MouseButtons.None OrElse deltaKolka = 0 Then Return
        Dim krok = If(deltaKolka > 0, 1, -1)
        Dim docelowyZoom = Math.Clamp(_mapaObszaru.Zoom + krok, _mapaObszaru.MinZoom, _mapaObszaru.MaxZoom)
        If docelowyZoom = _mapaObszaru.Zoom Then Return
        Dim celGeo = _mapaObszaru.FromLocalToLatLng(punktEkranu.X, punktEkranu.Y)
        _mapaObszaru.Zoom = docelowyZoom
        Dim przesuniety = _mapaObszaru.FromLatLngToLocal(celGeo)
        Dim dx = CInt(przesuniety.X - punktEkranu.X)
        Dim dy = CInt(przesuniety.Y - punktEkranu.Y)
        If dx <> 0 OrElse dy <> 0 Then
            _mapaObszaru.Position = _mapaObszaru.FromLocalToLatLng(_mapaObszaru.Width \ 2 + dx, _mapaObszaru.Height \ 2 + dy)
        End If
        OdswiezPrzyciskiMapy()
    End Sub

    Private Sub btnZoomPlusObszar_Click(sender As Object, e As EventArgs) Handles btnZoomPlusObszar.Click
        ZmienZoomMapy(1)
    End Sub

    Private Sub btnZoomMinusObszar_Click(sender As Object, e As EventArgs) Handles btnZoomMinusObszar.Click
        ZmienZoomMapy(-1)
    End Sub

    Private Sub btnZoomResetObszar_Click(sender As Object, e As EventArgs) Handles btnZoomResetObszar.Click
        PokazObszarNaPodgladzie()
    End Sub

    Private Function PunktEkranuMapy(wgs As PointLatLng) As Point
        Dim punkt = _mapaObszaru.FromLatLngToLocal(wgs)
        Return New Point(CInt(punkt.X), CInt(punkt.Y))
    End Function

    Private Sub RysujMapeObszaru(g As Graphics)
        If _biezacyKrok <> 2 AndAlso _biezacyKrok <> 4 Then Return
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim wybrany = AktywnyZasiegMapy()
        If wybrany.Poprawny AndAlso Not _obrysGranic.HasValue Then
            Dim trasa = PobierzEfektywnyKorytarz()
            If trasa Is Nothing Then
                RysujProstokatPodgladu(g, wybrany, False)
                If UchwytyDostepne() Then RysujUchwytyPodgladu(g, wybrany)
            Else
                RysujPasTrasyNaMapie(g, trasa)
            End If
        ElseIf _biezacyKrok = 2 AndAlso rbObszarMapa.Checked AndAlso _obszarDoPotwierdzenia AndAlso
               _wybranyZasiegZMapy.Poprawny AndAlso Not _obrysGranic.HasValue Then
            ' Odziedziczony prostokąt czeka na potwierdzenie - pokazujemy jego położenie w Polsce bez kadrowania.
            RysujProstokatOczekujacy(g, _wybranyZasiegZMapy)
        End If
        If _obrysGranic.HasValue Then RysujProstokatPodgladu(g, _obrysGranic.Value, True)
        If _pierwszyNaroznikPodgladu.HasValue Then
            Dim p = PunktEkranuMapy(_pierwszyNaroznikPodgladu.Value)
            Dim r As New Rectangle(p.X - Px(4), p.Y - Px(4), Px(8), Px(8))
            Using linia As New Pen(StylOkien.Akcent, Px(2))
                g.FillEllipse(Brushes.White, r)
                g.DrawEllipse(linia, r)
            End Using
        End If
        If _biezacyKrok = 2 AndAlso _wybieramNarozniki Then
            Dim komunikat = If(_pierwszyNaroznikPodgladu.HasValue,
                               "Kliknij przeciwległy narożnik obszaru (Esc anuluje)",
                               "Kliknij pierwszy narożnik lub przeciągnij lewym przyciskiem (Esc anuluje)")
            Dim rozmiarBanera = TextRenderer.MeasureText(komunikat, _czcionkaNawigacji)
            Dim szerBanera = Math.Min(_mapaObszaru.Width - Px(56), rozmiarBanera.Width + Px(20))
            Dim baner As New Rectangle(Math.Max(Px(8), (_mapaObszaru.Width - szerBanera) \ 2), Px(8), Math.Max(40, szerBanera), Px(26))
            Using tloBanera As New SolidBrush(StylOkien.InfoTlo), ramkaBanera As New Pen(StylOkien.Akcent)
                g.FillRectangle(tloBanera, baner)
                g.DrawRectangle(ramkaBanera, baner)
            End Using
            TextRenderer.DrawText(g, komunikat, _czcionkaNawigacji, baner, StylOkien.TekstNaglowka,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis)
        End If
        ' Atrybucja OSM pozostaje w lewym dolnym rogu kontrolki GMap.NET.
        Dim poleN As New Rectangle(_mapaObszaru.Width - Px(39), Px(10), Px(28), Px(42))
        g.FillRectangle(Brushes.White, poleN)
        TextRenderer.DrawText(g, "N" & vbCrLf & "↑", Font, poleN, Color.FromArgb(30, 40, 35), TextFormatFlags.HorizontalCenter)
        Dim uklad = UkladWspolrzednych.PL1992
        Dim srodek = _mapaObszaru.FromLocalToLatLng(_mapaObszaru.Width \ 2, _mapaObszaru.Height \ 2)
        Dim obok = _mapaObszaru.FromLocalToLatLng(_mapaObszaru.Width \ 2 + 100, _mapaObszaru.Height \ 2)
        Dim a = uklad.ZWgs84(srodek.Lat, srodek.Lng)
        Dim b = uklad.ZWgs84(obok.Lat, obok.Lng)
        RysujPodzialkeKreatora(g, _mapaObszaru, Math.Sqrt((a.X - b.X) ^ 2 + (a.Y - b.Y) ^ 2) / 100)
    End Sub

    Private Sub RysujProstokatPodgladu(g As Graphics, z As Zasieg, roboczy As Boolean)
        Dim punkty = NaroznikiWgs84(z).Select(AddressOf PunktEkranuMapy).ToArray()
        Using wypelnienie As New SolidBrush(Color.FromArgb(If(roboczy, 30, 48), StylOkien.Akcent)),
              kontrast As New Pen(Color.White, Px(4)),
              linia As New Pen(StylOkien.Akcent, Px(2)) With {.DashStyle = If(roboczy, DashStyle.Dash, DashStyle.Solid)}
            g.FillPolygon(wypelnienie, punkty)
            g.DrawPolygon(kontrast, punkty)
            g.DrawPolygon(linia, punkty)
        End Using
    End Sub

    Private Sub RysujProstokatOczekujacy(g As Graphics, z As Zasieg)
        Dim punkty = NaroznikiWgs84(z).Select(AddressOf PunktEkranuMapy).ToArray()
        Using wypelnienie As New SolidBrush(Color.FromArgb(30, StylOkien.TekstPomocniczy)),
              kontrast As New Pen(Color.White, Px(3)),
              linia As New Pen(StylOkien.TekstPomocniczy, Px(2)) With {.DashStyle = DashStyle.Dash}
            g.FillPolygon(wypelnienie, punkty)
            g.DrawPolygon(kontrast, punkty)
            g.DrawPolygon(linia, punkty)
        End Using
    End Sub

    Private Sub RysujUchwytyPodgladu(g As Graphics, z As Zasieg)
        Using linia As New Pen(StylOkien.Akcent, Px(2))
            For Each uchwyt In UchwytyPodgladu(z)
                Dim p = uchwyt.Polozenie
                If uchwyt.Kierunek = Point.Empty Then
                    Dim r As New Rectangle(p.X - Px(7), p.Y - Px(7), Px(14), Px(14))
                    g.FillEllipse(Brushes.White, r)
                    g.DrawEllipse(linia, r)
                    g.DrawLine(linia, p.X - Px(3), p.Y, p.X + Px(3), p.Y)
                    g.DrawLine(linia, p.X, p.Y - Px(3), p.X, p.Y + Px(3))
                Else
                    Dim r As New Rectangle(p.X - Px(5), p.Y - Px(5), Px(10), Px(10))
                    g.FillRectangle(Brushes.White, r)
                    g.DrawRectangle(linia, r)
                End If
            Next
        End Using
    End Sub

    Private Function UchwytyDostepne() As Boolean
        Return _biezacyKrok = 2 AndAlso Not _wybieramNarozniki AndAlso _przyciskGestu = MouseButtons.None AndAlso
               AktywnyZasiegMapy().Poprawny AndAlso PobierzEfektywnyKorytarz() Is Nothing
    End Function

    Private Iterator Function UchwytyPodgladu(z As Zasieg) As IEnumerable(Of (Kierunek As Point, Polozenie As Point))
        Dim srodek = z.Srodek
        Yield (Point.Empty, PunktEkranuPL1992(srodek.X, srodek.Y))
        Dim rogi = NaroznikiWgs84(z).Select(AddressOf PunktEkranuMapy).ToArray()
        ' Przy dużym oddaleniu uchwyty boków nachodziłyby na siebie. Środkowy jest nadal dostępny.
        If (rogi.Max(Function(p) p.X) - rogi.Min(Function(p) p.X) < Px(26)) OrElse
           (rogi.Max(Function(p) p.Y) - rogi.Min(Function(p) p.Y) < Px(26)) Then Return
        For x = -1 To 1
            For y = -1 To 1
                If x = 0 AndAlso y = 0 Then Continue For
                Dim polnoc = If(x < 0, z.XDol, If(x > 0, z.XGora, srodek.X))
                Dim wschod = If(y < 0, z.YLewy, If(y > 0, z.YPrawy, srodek.Y))
                Yield (New Point(x, y), PunktEkranuPL1992(polnoc, wschod))
            Next
        Next
    End Function

    Private Function PunktEkranuPL1992(x As Double, y As Double) As Point
        Dim p = UkladWspolrzednych.PL1992.DoWgs84(x, y)
        Return PunktEkranuMapy(New PointLatLng(p.Szerokosc, p.Dlugosc))
    End Function

    Private Function UchwytPodKursorem(p As Point) As Point?
        If Not UchwytyDostepne() Then Return Nothing
        Dim najlepsza = CDbl(Px(9)) ^ 2
        Dim wynik As Point? = Nothing
        For Each uchwyt In UchwytyPodgladu(AktywnyZasiegMapy())
            Dim odleglosc = CDbl(uchwyt.Polozenie.X - p.X) ^ 2 + CDbl(uchwyt.Polozenie.Y - p.Y) ^ 2
            If odleglosc <= najlepsza Then
                najlepsza = odleglosc
                wynik = uchwyt.Kierunek
            End If
        Next
        Return wynik
    End Function

    Private Shared Function KursorUchwytu(kierunek As Point) As Cursor
        If kierunek = Point.Empty Then Return Cursors.SizeAll
        If kierunek.X = 0 Then Return Cursors.SizeWE
        If kierunek.Y = 0 Then Return Cursors.SizeNS
        Return If(kierunek.X = kierunek.Y, Cursors.SizeNESW, Cursors.SizeNWSE)
    End Function


    Private Sub RysujPasTrasyNaMapie(g As Graphics, trasa As Korytarz)
        Dim rozdzielczosc = _mapaObszaru.MapProvider.Projection?.GetGroundResolution(CInt(_mapaObszaru.Zoom), _mapaObszaru.Position.Lat)
        Dim szerokosc = If(rozdzielczosc.HasValue AndAlso rozdzielczosc.Value > 0,
                          Math.Clamp(2 * trasa.SzerokoscMetry / rozdzielczosc.Value, Px(3), Px(10000)), Px(3))
        Using pas As New Pen(Color.FromArgb(64, StylOkien.Akcent), CSng(szerokosc)) With {
            .StartCap = LineCap.Round, .EndCap = LineCap.Round, .LineJoin = LineJoin.Round},
              slad As New Pen(StylOkien.Akcent, Px(2))
            For Each odcinek In trasa.Linie
                Dim punkty = odcinek.Select(Function(p) PunktEkranuMapy(New PointLatLng(p.Szerokosc, p.Dlugosc))).ToArray()
                If punkty.Length >= 2 Then
                    g.DrawLines(pas, punkty)
                    g.DrawLines(slad, punkty)
                ElseIf punkty.Length = 1 Then
                    Using pedzel As New SolidBrush(pas.Color)
                        g.FillEllipse(pedzel, CSng(punkty(0).X - szerokosc / 2), CSng(punkty(0).Y - szerokosc / 2), CSng(szerokosc), CSng(szerokosc))
                    End Using
                End If
            Next
        End Using
    End Sub

    Private Function NazwaAktywnegoObszaru() As String
        If Not _wybranyZasieg.Poprawny Then Return "Nie wybrano obszaru"
        If rbObszarMiejscowosc.Checked AndAlso _ostatnieMiejsce IsNot Nothing Then Return _ostatnieMiejsce.KrotkaNazwa
        If PobierzEfektywnyKorytarz() IsNot Nothing Then Return _wybranyKorytarz.Nazwa
        If rbObszarMapa.Checked AndAlso _obszarDoPotwierdzenia Then Return "Poprzedni obszar do potwierdzenia"
        Return If(_obszarZOknaGlownego, "Prostokąt z okna głównego", "Zaznaczenie na mapie")
    End Function

    Private Sub OdswiezWyborObszaru()
        If _kartaObszaru Is Nothing OrElse _biezacyKrok <> 2 Then Return
        If _lblPodpowiedzSzukania IsNot Nothing Then _lblPodpowiedzSzukania.Visible = (lstWynikiMiejscowosci.Items.Count = 0)
        cboPromien.Enabled = Not (rbObszarMiejscowosc.Checked AndAlso TypeOf lstWynikiMiejscowosci.SelectedItem Is WynikDzialki)
        Dim czeka = rbObszarMapa.Checked AndAlso _obszarDoPotwierdzenia
        Dim wybrany = AktywnyZasiegMapy().Poprawny
        _kartaObszaru.Text = NazwaAktywnegoObszaru()
        If _wybranyZasieg.Poprawny Then
            _kartaObszaru.Text &= vbCrLf & ObszarKreatora.FormatujWymiary(_wybranyZasieg)
            Dim wgs = ObszarKreatora.FormatujWspolrzedneSkrot(_wybranyZasieg, dwaWiersze:=True)
            If wgs <> "" Then _kartaObszaru.Text &= vbCrLf & wgs
        Else
            _kartaObszaru.Text &= vbCrLf & "Wyszukaj miejsce, narysuj prostokąt lub wczytaj trasę."
        End If
        _kartaObszaru.BackColor = If(wybrany AndAlso Not SystemInformation.HighContrast, TloWyboruKreatora, TloKreatora)
        _panelKartyObszaru.BackColor = _kartaObszaru.BackColor
        _btnPotwierdzObszar.Visible = czeka
        If _kartaInstrukcjiMapy IsNot Nothing Then _kartaInstrukcjiMapy.Invalidate()
        Dim etykietaZazn = If(_wybieramNarozniki, "Anuluj zaznaczanie", "Zaznacz obszar")
        _btnZaznaczObszar.Text = etykietaZazn
        If Not SystemInformation.HighContrast Then
            _btnZaznaczObszar.BackColor = If(_wybieramNarozniki, StylOkien.Akcent, SystemColors.Window)
            _btnZaznaczObszar.ForeColor = If(_wybieramNarozniki, Color.White, StylOkien.TekstGlowny)
            _btnZaznaczObszar.FlatAppearance.MouseOverBackColor = If(_wybieramNarozniki, StylOkien.AkcentHover, StylOkien.TloNaglowka)
            _btnZaznaczObszar.FlatAppearance.MouseDownBackColor = If(_wybieramNarozniki, StylOkien.AkcentDown, TloWyboruKreatora)
        End If
        btnDalej.Enabled = wybrany AndAlso Not _wybieramNarozniki AndAlso _przyciskGestu = MouseButtons.None
        UlozKreator()
    End Sub

    Private Sub PotwierdzObszarZMapy()
        If _wybranyZasiegZMapy.Poprawny Then UstawProstokatKreatora(_wybranyZasiegZMapy, zOknaGlownego:=True)
    End Sub

    Friend Sub UstawProstokatKreatora(z As Zasieg, Optional zOknaGlownego As Boolean = False, Optional zachowajWidok As Boolean = False)
        AnulujWyszukiwanieMiejsc()
        PrzerwijEdycjeGranic()
        _obszarDoPotwierdzenia = False
        _obszarZOknaGlownego = zOknaGlownego
        _wybranyZasiegZMapy = z
        _wybranyZasieg = z
        If zachowajWidok Then
            _ostatniZasiegMapy = z
            _dopasujPoPokazaniuMapy = False
        End If
        If Not rbObszarMapa.Checked Then
            rbObszarMapa.Checked = True
        Else
            AktualizujPodgladObszaru()
        End If
    End Sub

    Private Sub AnulujWyszukiwanieMiejsc()
        _timerWyszukiwania.Stop()
        Dim poprzednie = _ctsWyszukiwania
        _ctsWyszukiwania = Nothing
        poprzednie?.Cancel()
        btnSzukajMiejsca.Enabled = True
    End Sub

    Private Sub PrzelaczWyborNaroznikow()
        If _wybieramNarozniki Then
            PrzerwijEdycjeGranic()
        Else
            _wybieramNarozniki = True
            _mapaObszaru.CanDragMap = False
            _mapaObszaru.Cursor = Cursors.Cross
            _mapaObszaru.Focus()
        End If
        OdswiezInstrukcjeMapy()
        OdswiezWyborObszaru()
        _mapaObszaru.Invalidate()
    End Sub

    Private Sub PrzerwijEdycjeGranic()
        If Not _wybieramNarozniki AndAlso _przyciskGestu = MouseButtons.None Then Return
        _wybieramNarozniki = False
        _pierwszyNaroznikPodgladu = Nothing
        _mapaObszaru.CanDragMap = True
        AnulujGestObszaru()
    End Sub

    Private Sub AnulujGestObszaru()
        _przyciskGestu = MouseButtons.None
        _obrysGranic = Nothing
        _mapaObszaru.Capture = False
        _mapaObszaru.Cursor = If(_wybieramNarozniki, Cursors.Cross, Cursors.Hand)
        _mapaObszaru.Invalidate()
        OdswiezInstrukcjeMapy()
        OdswiezPrzyciskiMapy()
        If _biezacyKrok = 2 Then
            btnDalej.Enabled = AktywnyZasiegMapy().Poprawny AndAlso Not _wybieramNarozniki
        End If
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.Escape AndAlso (_wybieramNarozniki OrElse _przyciskGestu <> MouseButtons.None) Then
            PrzerwijEdycjeGranic()
            OdswiezWyborObszaru()
            Return True
        End If
        If keyData = Keys.Enter AndAlso _biezacyKrok = 2 AndAlso btnDalej.Enabled Then
            Dim aktywna = ActiveControl
            While TypeOf aktywna Is ContainerControl AndAlso DirectCast(aktywna, ContainerControl).ActiveControl IsNot Nothing
                aktywna = DirectCast(aktywna, ContainerControl).ActiveControl
            End While
            Dim naLiscie = TypeOf aktywna Is ComboBox AndAlso DirectCast(aktywna, ComboBox).DroppedDown
            If Not (TypeOf aktywna Is TextBoxBase OrElse TypeOf aktywna Is UpDownBase OrElse TypeOf aktywna?.Parent Is UpDownBase OrElse
                    TypeOf aktywna Is ButtonBase OrElse TypeOf aktywna Is ListBox OrElse naLiscie) Then
                btnDalej.PerformClick()
                Return True
            End If
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Function WspolrzednePodgladu(p As Point) As PointLatLng
        Return _mapaObszaru.FromLocalToLatLng(p.X, p.Y)
    End Function

    Private Shared Function ZasiegProstokataPodgladu(a As PointLatLng, b As PointLatLng) As Zasieg
        If a.Lat = b.Lat OrElse a.Lng = b.Lng Then Return New Zasieg()
        Return EksportMapy.ObszarPunktow(UkladWspolrzednych.PL1992,
                                        {New PunktGeo(a.Lat, a.Lng), New PunktGeo(a.Lat, b.Lng),
                                         New PunktGeo(b.Lat, a.Lng), New PunktGeo(b.Lat, b.Lng)})
    End Function

    Private Function RozpocznijGestObszaru(e As MouseEventArgs) As Boolean
        If _przyciskGestu <> MouseButtons.None Then Return True
        If _biezacyKrok <> 2 Then Return e.Button = MouseButtons.Right
        If e.Button = MouseButtons.Left AndAlso _wybieramNarozniki Then
            _punktEkranuGranic = e.Location
            If Not _pierwszyNaroznikPodgladu.HasValue Then _mapaObszaru.Capture = True
            Return True
        End If

        If e.Button = MouseButtons.Right Then
            If _mapaObszaru.IsDragging Then Return False
            PrzerwijEdycjeGranic()
            OdswiezWyborObszaru()
            _mapaObszaru.Cursor = Cursors.Cross
        ElseIf e.Button = MouseButtons.Left Then
            Dim uchwyt = UchwytPodKursorem(e.Location)
            If Not uchwyt.HasValue Then Return False
            _kierunekUchwytu = uchwyt.Value
            _mapaObszaru.Cursor = KursorUchwytu(_kierunekUchwytu)
        Else
            Return False
        End If
        _punktEkranuGranic = e.Location
        _przyciskGestu = e.Button
        _mapaObszaru.Capture = True
        btnDalej.Enabled = False
        OdswiezInstrukcjeMapy()
        OdswiezPrzyciskiMapy()
        Return True
    End Function

    Private Function PrzesunGestObszaru(e As MouseEventArgs) As Boolean
        If _biezacyKrok <> 2 Then Return False
        If _przyciskGestu <> MouseButtons.None Then
            AktualizujObrysGestu(e.Location)
            Return True
        End If
        If _wybieramNarozniki Then
            If _pierwszyNaroznikPodgladu.HasValue Then
                Dim z = ZasiegProstokataPodgladu(_pierwszyNaroznikPodgladu.Value, WspolrzednePodgladu(e.Location))
                _obrysGranic = If(z.Poprawny, CType(z, Zasieg?), Nothing)
                OdswiezObrysPodgladu()
            ElseIf e.Button = MouseButtons.Left AndAlso
                   Math.Max(Math.Abs(e.X - _punktEkranuGranic.X), Math.Abs(e.Y - _punktEkranuGranic.Y)) >= Px(8) Then
                Dim p = New Point(Math.Clamp(e.X, 0, _mapaObszaru.ClientSize.Width - 1), Math.Clamp(e.Y, 0, _mapaObszaru.ClientSize.Height - 1))
                Dim z = ZasiegProstokataPodgladu(WspolrzednePodgladu(_punktEkranuGranic), WspolrzednePodgladu(p))
                _obrysGranic = If(z.Poprawny, CType(z, Zasieg?), Nothing)
                OdswiezObrysPodgladu()
            End If
            Return True
        End If
        If e.Button = MouseButtons.None Then
            Dim uchwyt = UchwytPodKursorem(e.Location)
            _mapaObszaru.Cursor = If(uchwyt.HasValue, KursorUchwytu(uchwyt.GetValueOrDefault()), Cursors.Hand)
        End If
        Return False
    End Function

    Private Sub AktualizujObrysGestu(p As Point)
        p = New Point(Math.Clamp(p.X, 0, _mapaObszaru.ClientSize.Width - 1), Math.Clamp(p.Y, 0, _mapaObszaru.ClientSize.Height - 1))
        Dim start = WspolrzednePodgladu(_punktEkranuGranic)
        Dim koniec = WspolrzednePodgladu(p)
        Dim z As Zasieg
        If _przyciskGestu = MouseButtons.Right Then
            z = ZasiegProstokataPodgladu(start, koniec)
        Else
            Dim uklad = UkladWspolrzednych.PL1992
            Dim a = uklad.ZWgs84(start.Lat, start.Lng)
            Dim b = uklad.ZWgs84(koniec.Lat, koniec.Lng)
            z = ObszarKreatora.PrzesunUchwyt(_wybranyZasieg, _kierunekUchwytu.X, _kierunekUchwytu.Y, b.X - a.X, b.Y - a.Y)
        End If
        _obrysGranic = If(z.Poprawny, CType(z, Zasieg?), Nothing)
        OdswiezObrysPodgladu()
    End Sub

    Private Sub OdswiezObrysPodgladu()
        ' Rysuj obrys w następnym WM_PAINT, bez czekania na cykl odświeżania kafli GMap.NET.
        DirectCast(_mapaObszaru, Control).Invalidate()
    End Sub

    Private Function ZakonczGestObszaru(e As MouseEventArgs) As Boolean
        If _biezacyKrok <> 2 Then Return e.Button = MouseButtons.Right
        If _przyciskGestu <> MouseButtons.None Then
            If e.Button = _przyciskGestu Then
                AktualizujObrysGestu(e.Location)
                Dim z = _obrysGranic
                Dim przesunieto = Math.Max(Math.Abs(e.X - _punktEkranuGranic.X), Math.Abs(e.Y - _punktEkranuGranic.Y)) >= Px(4)
                If przesunieto AndAlso z.HasValue Then
                    UstawProstokatKreatora(z.Value, zachowajWidok:=(_przyciskGestu = MouseButtons.Left))
                Else
                    AnulujGestObszaru()
                End If
            End If
            Return True
        End If
        If e.Button = MouseButtons.Left AndAlso _wybieramNarozniki Then
            _mapaObszaru.Capture = False
            Dim przesuniecie = Math.Max(Math.Abs(e.X - _punktEkranuGranic.X), Math.Abs(e.Y - _punktEkranuGranic.Y))
            If Not _pierwszyNaroznikPodgladu.HasValue AndAlso przesuniecie >= Px(8) Then
                Dim p = New Point(Math.Clamp(e.X, 0, _mapaObszaru.ClientSize.Width - 1), Math.Clamp(e.Y, 0, _mapaObszaru.ClientSize.Height - 1))
                Dim z = ZasiegProstokataPodgladu(WspolrzednePodgladu(_punktEkranuGranic), WspolrzednePodgladu(p))
                If z.Poprawny Then
                    UstawProstokatKreatora(z)
                Else
                    _obrysGranic = Nothing
                    _mapaObszaru.Invalidate()
                End If
            ElseIf _mapaObszaru.ClientRectangle.Contains(e.Location) AndAlso przesuniecie < Px(8) Then
                PrzyjmijNaroznikPodgladu(WspolrzednePodgladu(e.Location))
            End If
            Return True
        End If
        Return e.Button = MouseButtons.Right
    End Function

    Private Sub PrzyjmijNaroznikPodgladu(p As PointLatLng)
        If Not _pierwszyNaroznikPodgladu.HasValue Then
            _pierwszyNaroznikPodgladu = p
            OdswiezInstrukcjeMapy()
            _mapaObszaru.Invalidate()
            Return
        End If
        Dim z = ZasiegProstokataPodgladu(_pierwszyNaroznikPodgladu.Value, p)
        If z.Poprawny Then UstawProstokatKreatora(z)
    End Sub
End Class

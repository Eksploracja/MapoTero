'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'Licencja GPL-3.0-or-later.

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports GMap.NET
Imports GMap.NET.MapProviders
Imports GMap.NET.WindowsForms
Imports MapoTero.Core

Partial Public Class FormKreatorMapy
    Private Shared ReadOnly PrzykladoweCentrum As PunktXY = UkladWspolrzednych.PL1992.ZWgs84(49.246, 19.864)
    Private Shared ReadOnly PrzykladowyZasieg As New Zasieg(PrzykladoweCentrum.X - 4000, PrzykladoweCentrum.Y - 3000,
                                                          PrzykladoweCentrum.X + 4000, PrzykladoweCentrum.Y + 3000)
    Private _obszarDoPotwierdzenia As Boolean
    Private _obszarPrzykladowy As Boolean
    Private _obszarZOknaGlownego As Boolean
    Private _edytujeGranice As Boolean
    Private _poczatekGranic As PunktXY?
    Private _obrysGranic As Zasieg?
    Private _punktEkranuGranic As Point
    Private _mapaObszaru As MapaOrientacyjnaKreatora
    Private _ostatniKrokMapy As Integer
    Private _ostatniZasiegMapy As Zasieg
    Private _dopasujPoPokazaniuMapy As Boolean

    Private NotInheritable Class MapaOrientacyjnaKreatora
        Inherits GMapControl

        Public Event RysujZaznaczenie As PaintEventHandler

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            RaiseEvent RysujZaznaczenie(Me, e)
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            ' Kółko mapy działa po uzyskaniu fokusu kliknięciem albo klawiszem Tab.
            ' Najechanie na mapę GMap.NET zwykle przenosi fokus z wyszukiwarki.
            If Focused Then MyBase.OnMouseEnter(e)
        End Sub
    End Class

    Private Sub PrzygotujMapeObszaru()
        _mapaObszaru = New MapaOrientacyjnaKreatora With {
            .Name = "mapaObszaru", .AccessibleName = "Mapa orientacyjna OpenStreetMap",
            .TabStop = True, .DragButton = MouseButtons.Left, .CanDragMap = True,
            .MinZoom = 3, .MaxZoom = 19, .Zoom = 12, .ScaleMode = ScaleModes.Integer,
            .Position = New PointLatLng(49.246, 19.864), .MouseWheelZoomType = MouseWheelZoomType.MousePositionAndCenter,
            .EmptyTileColor = Color.FromArgb(238, 241, 239), .BackColor = Color.FromArgb(238, 241, 239),
            .ShowCenter = False, .SelectedAreaFillColor = Color.Transparent, .Cursor = Cursors.Hand
        }
        If Form1.TrybTestowyBezSieci Then _mapaObszaru.Manager.Mode = AccessMode.CacheOnly
        GMapProvider.UserAgent = Program.UserAgentProgramu
        _mapaObszaru.MapProvider = GMapProviders.OpenStreetMap
        AddHandler _mapaObszaru.RysujZaznaczenie, AddressOf MapaObszaru_RysujZaznaczenie
        AddHandler _mapaObszaru.OnMapZoomChanged, AddressOf OdswiezPrzyciskiMapy
        AddHandler _mapaObszaru.MouseDown, Sub(sender, e)
                                              If e.Button <> MouseButtons.Left Then Return
                                              _mapaObszaru.Focus()
                                              If _edytujeGranice Then RozpocznijZmianeGranic(e.Location)
                                          End Sub
        AddHandler _mapaObszaru.MouseMove, Sub(sender, e)
                                              If _edytujeGranice Then PrzesunGranice(e.Location)
                                          End Sub
        AddHandler _mapaObszaru.MouseUp, Sub(sender, e)
                                            If _edytujeGranice AndAlso e.Button = MouseButtons.Left Then ZakonczZmianeGranic(e.Location)
                                        End Sub
        AddHandler _mapaObszaru.MouseCaptureChanged, Sub()
                                                        If _mapaObszaru.Capture OrElse Not _poczatekGranic.HasValue Then Return
                                                        _poczatekGranic = Nothing
                                                        _obrysGranic = Nothing
                                                        _mapaObszaru.Invalidate()
                                                    End Sub
        AddHandler _mapaObszaru.KeyDown, Sub(sender, e)
                                            Select Case e.KeyCode
                                                Case Keys.Add, Keys.Oemplus : ZmienZoomMapy(1)
                                                Case Keys.Subtract, Keys.OemMinus : ZmienZoomMapy(-1)
                                                Case Keys.Home : DopasujMapeObszaru(ZasiegDoKadrowaniaMapy())
                                                Case Else : Return
                                            End Select
                                            e.SuppressKeyPress = True
                                        End Sub
    End Sub

    Private Function ZasiegDoKadrowaniaMapy() As Zasieg
        If _biezacyKrok = 1 OrElse Not _wybranyZasieg.Poprawny Then Return PrzykladowyZasieg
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
        If _mapaObszaru Is Nothing OrElse (_biezacyKrok <> 1 AndAlso _biezacyKrok <> 2 AndAlso _biezacyKrok <> 4) Then Return
        Dim z = ZasiegDoKadrowaniaMapy()
        Dim zmianaKroku = _ostatniKrokMapy <> _biezacyKrok
        Dim zmianaZasiegu = Not z.Equals(_ostatniZasiegMapy)
        _ostatniKrokMapy = _biezacyKrok
        _ostatniZasiegMapy = z
        If zmianaKroku OrElse (_wybranyZasieg.Poprawny AndAlso zmianaZasiegu) OrElse _dopasujPoPokazaniuMapy Then DopasujMapeObszaru(z)
        lblStanPodgladuObszar.Text = OpisMapyOrientacyjnej()
        Dim opis = ObszarKreatora.OpisObszaru(z, Not _wybranyZasieg.Poprawny, PobierzEfektywnyKorytarz())
        _podpowiedzi.SetToolTip(lblStanPodgladuObszar, If(_wybranyZasieg.Poprawny, opis.Item2, "Podkład OpenStreetMap."))
        _mapaObszaru.Invalidate()
        OdswiezWyborObszaru()
    End Sub

    Private Function OpisMapyOrientacyjnej() As String
        If _edytujeGranice Then Return "Przeciągnij narożnik lub narysuj prostokąt. Esc anuluje."
        If _biezacyKrok = 1 Then Return "Przykładowa mapa · Dolina Kościeliska"
        If _biezacyKrok = 4 Then Return "Zasięg zapisu"
        Return "Mapa orientacyjna"
    End Function

    Private Sub DopasujMapeObszaru(z As Zasieg)
        If Not _mapaObszaru.Visible OrElse _mapaObszaru.ClientSize.Width < 20 OrElse _mapaObszaru.ClientSize.Height < 20 Then
            _dopasujPoPokazaniuMapy = True
            Return
        End If
        Dim rogi = NaroznikiWgs84(z)
        Dim lewy = rogi.Min(Function(p) p.Lng)
        Dim prawy = rogi.Max(Function(p) p.Lng)
        Dim gora = rogi.Max(Function(p) p.Lat)
        Dim dol = rogi.Min(Function(p) p.Lat)
        Dim marginesX = (prawy - lewy) * 0.1
        Dim marginesY = (gora - dol) * 0.1
        Dim ramka = RectLatLng.FromLTRB(lewy - marginesX, gora + marginesY, prawy + marginesX, dol - marginesY)
        _mapaObszaru.Position = New PointLatLng((gora + dol) / 2, (lewy + prawy) / 2)
        _dopasujPoPokazaniuMapy = Not _mapaObszaru.SetZoomToFitRect(ramka)
        OdswiezPrzyciskiMapy()
    End Sub

    Private Sub OdswiezPrzyciskiMapy()
        btnZoomMinusObszar.Enabled = Not _edytujeGranice AndAlso _mapaObszaru.Zoom > _mapaObszaru.MinZoom
        btnZoomPlusObszar.Enabled = Not _edytujeGranice AndAlso _mapaObszaru.Zoom < _mapaObszaru.MaxZoom
        btnZoomResetObszar.Enabled = Not _edytujeGranice
    End Sub

    Private Sub ZmienZoomMapy(delta As Integer)
        If Not _edytujeGranice Then _mapaObszaru.Zoom = Math.Clamp(_mapaObszaru.Zoom + delta, _mapaObszaru.MinZoom, _mapaObszaru.MaxZoom)
    End Sub

    Private Sub btnZoomPlusObszar_Click(sender As Object, e As EventArgs) Handles btnZoomPlusObszar.Click
        ZmienZoomMapy(1)
    End Sub

    Private Sub btnZoomMinusObszar_Click(sender As Object, e As EventArgs) Handles btnZoomMinusObszar.Click
        ZmienZoomMapy(-1)
    End Sub

    Private Sub btnZoomResetObszar_Click(sender As Object, e As EventArgs) Handles btnZoomResetObszar.Click
        DopasujMapeObszaru(ZasiegDoKadrowaniaMapy())
    End Sub

    Private Function PunktEkranuMapy(wgs As PointLatLng) As Point
        Dim punkt = _mapaObszaru.FromLatLngToLocal(wgs)
        Return New Point(CInt(punkt.X), CInt(punkt.Y))
    End Function

    Private Sub MapaObszaru_RysujZaznaczenie(sender As Object, e As PaintEventArgs)
        Dim g = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        If _biezacyKrok <> 1 Then
            Dim z = _obrysGranic.GetValueOrDefault(_wybranyZasieg)
            If z.Poprawny Then
                Dim trasa = PobierzEfektywnyKorytarz()
                If trasa Is Nothing Then
                    Dim punkty = NaroznikiWgs84(z).Select(AddressOf PunktEkranuMapy).ToArray()
                    Dim czekaNaPotwierdzenie = _biezacyKrok = 2 AndAlso rbObszarMapa.Checked AndAlso _obszarDoPotwierdzenia AndAlso Not _edytujeGranice
                    Dim kolor = If(czekaNaPotwierdzenie, TekstPomocniczyKreatora, ZielenKreatora)
                    Using wypelnienie As New SolidBrush(Color.FromArgb(If(czekaNaPotwierdzenie, 25, 48), kolor)),
                          linia As New Pen(kolor, Px(2)) With {.DashStyle = If(czekaNaPotwierdzenie, DashStyle.Dash, DashStyle.Solid)},
                          kontrast As New Pen(Color.White, Px(4))
                        g.FillPolygon(wypelnienie, punkty)
                        g.DrawPolygon(kontrast, punkty)
                        g.DrawPolygon(linia, punkty)
                        If _edytujeGranice Then
                            For Each p In punkty
                                Dim r As New Rectangle(p.X - Px(5), p.Y - Px(5), Px(10), Px(10))
                                g.FillRectangle(Brushes.White, r)
                                g.DrawRectangle(linia, r)
                            Next
                        End If
                    End Using
                Else
                    RysujPasTrasyNaMapie(g, trasa)
                End If
            End If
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

    Private Sub RysujPasTrasyNaMapie(g As Graphics, trasa As Korytarz)
        Dim rozdzielczosc = _mapaObszaru.MapProvider.Projection?.GetGroundResolution(CInt(_mapaObszaru.Zoom), _mapaObszaru.Position.Lat)
        Dim szerokosc = If(rozdzielczosc.HasValue AndAlso rozdzielczosc.Value > 0,
                          Math.Clamp(2 * trasa.SzerokoscMetry / rozdzielczosc.Value, Px(3), Px(10000)), Px(3))
        Using pas As New Pen(Color.FromArgb(64, ZielenKreatora), CSng(szerokosc)) With {
            .StartCap = LineCap.Round, .EndCap = LineCap.Round, .LineJoin = LineJoin.Round},
              slad As New Pen(ZielenKreatora, Px(2))
            For Each odcinek In trasa.Linie
                Dim punkty = odcinek.Select(Function(p) PunktEkranuMapy(New PointLatLng(p.Szerokosc, p.Dlugosc))).ToArray()
                If punkty.Length >= 2 Then
                    g.DrawLines(pas, punkty)
                    g.DrawLines(slad, punkty)
                End If
            Next
        End Using
    End Sub

    Private Function NazwaAktywnegoObszaru() As String
        If Not _wybranyZasieg.Poprawny Then Return "Nie wybrano obszaru"
        If rbObszarMiejscowosc.Checked AndAlso _ostatnieMiejsce IsNot Nothing Then Return _ostatnieMiejsce.KrotkaNazwa
        If PobierzEfektywnyKorytarz() IsNot Nothing Then Return _wybranyKorytarz.Nazwa
        If _obszarPrzykladowy Then Return "Przykład • Dolina Kościeliska"
        If _obszarDoPotwierdzenia Then Return "Obszar z okna głównego • do potwierdzenia"
        Return If(_obszarZOknaGlownego, "Prostokąt z okna głównego", "Prostokąt na podglądzie")
    End Function

    Private Sub OdswiezWyborObszaru()
        If _kartaObszaru Is Nothing OrElse _biezacyKrok <> 2 Then Return
        Dim czeka = rbObszarMapa.Checked AndAlso _obszarDoPotwierdzenia
        Dim wybrany = _wybranyZasieg.Poprawny AndAlso Not czeka
        _kartaObszaru.Text = NazwaAktywnegoObszaru()
        If _wybranyZasieg.Poprawny Then
            _kartaObszaru.Text &= vbCrLf & ObszarKreatora.FormatujWymiary(_wybranyZasieg)
        End If
        _kartaObszaru.BackColor = If(wybrany, TloWyboruKreatora, Color.FromArgb(236, 239, 237))
        _btnPotwierdzObszar.Visible = czeka
        _btnObszarPrzykladowy.Visible = Not wybrany
        _btnDopasujGranice.Text = If(_edytujeGranice, "Anuluj edycję granic",
                                    If(wybrany, "Dopasuj granice na podglądzie", "Zaznacz na podglądzie"))
        _btnDopasujGranice.Visible = PobierzEfektywnyKorytarz() Is Nothing
        _btnDopasujGranice.Enabled = _mapaObszaru IsNot Nothing
        _podpowiedzi.SetToolTip(_btnDopasujGranice, "Przeciągnij narożnik lub narysuj nowy prostokąt.")
        btnDalej.Enabled = wybrany AndAlso Not _edytujeGranice
        UlozKreator()
    End Sub

    Private Sub PotwierdzObszarZMapy()
        _obszarDoPotwierdzenia = False
        _wybranyZasieg = _wybranyZasiegZMapy
        _mapaObszaru.Invalidate()
        OdswiezWyborObszaru()
    End Sub

    Private Sub WybierzPrzykladowyObszar()
        UstawProstokatKreatora(PrzykladowyZasieg, True)
    End Sub

    Private Sub UstawProstokatKreatora(z As Zasieg, przykladowy As Boolean, Optional zOknaGlownego As Boolean = False)
        AnulujWyszukiwanieMiejsc()
        PrzerwijEdycjeGranic()
        _obszarDoPotwierdzenia = False
        _obszarPrzykladowy = przykladowy
        _obszarZOknaGlownego = zOknaGlownego
        _wybranyZasiegZMapy = z
        _wybranyZasieg = z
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

    Private Sub PrzelaczEdycjeGranic()
        If _edytujeGranice Then
            PrzerwijEdycjeGranic()
        ElseIf _mapaObszaru IsNot Nothing AndAlso PobierzEfektywnyKorytarz() Is Nothing Then
            _edytujeGranice = True
            ' Uchwyt nie konkuruje z panningiem GMap.NET po rozpoczęciu przeciągania.
            _mapaObszaru.CanDragMap = False
            _mapaObszaru.MouseWheelZoomEnabled = False
            _mapaObszaru.Cursor = Cursors.Cross
            lblStanPodgladuObszar.Text = OpisMapyOrientacyjnej()
            OdswiezPrzyciskiMapy()
        End If
        _mapaObszaru.Invalidate()
        OdswiezWyborObszaru()
    End Sub

    Private Sub PrzerwijEdycjeGranic()
        If Not _edytujeGranice Then Return
        _edytujeGranice = False
        _poczatekGranic = Nothing
        _obrysGranic = Nothing
        _mapaObszaru.Capture = False
        _mapaObszaru.CanDragMap = True
        _mapaObszaru.MouseWheelZoomEnabled = True
        _mapaObszaru.Cursor = Cursors.Hand
        _mapaObszaru.Invalidate()
        lblStanPodgladuObszar.Text = OpisMapyOrientacyjnej()
        OdswiezPrzyciskiMapy()
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.Escape AndAlso _edytujeGranice Then
            PrzerwijEdycjeGranic()
            OdswiezWyborObszaru()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Function PunktNaMapiePodgladu(p As Point) As PunktXY
        Dim gps = _mapaObszaru.FromLocalToLatLng(p.X, p.Y)
        Return UkladWspolrzednych.PL1992.ZWgs84(gps.Lat, gps.Lng)
    End Function

    Private Sub RozpocznijZmianeGranic(p As Point)
        _punktEkranuGranic = p
        _poczatekGranic = PunktNaMapiePodgladu(p)
        If _wybranyZasieg.Poprawny Then
            Dim narozniki = NaroznikiMapy(_wybranyZasieg)
            Dim gps = NaroznikiWgs84(_wybranyZasieg)
            For i = 0 To narozniki.Length - 1
                Dim kat = PunktEkranuMapy(gps(i))
                If Math.Abs(kat.X - p.X) <= Px(11) AndAlso Math.Abs(kat.Y - p.Y) <= Px(11) Then
                    _poczatekGranic = narozniki((i + 2) Mod narozniki.Length)
                    Exit For
                End If
            Next
        End If
        _mapaObszaru.Capture = True
    End Sub

    Private Sub PrzesunGranice(p As Point)
        If Not _poczatekGranic.HasValue Then Return
        p = New Point(Math.Clamp(p.X, 0, _mapaObszaru.Width - 1), Math.Clamp(p.Y, 0, _mapaObszaru.Height - 1))
        Dim z = ObszarKreatora.ProstokatZPunktow(_poczatekGranic.Value, PunktNaMapiePodgladu(p))
        _obrysGranic = If(z.Poprawny, CType(z, Zasieg?), Nothing)
        _mapaObszaru.Invalidate()
    End Sub

    Private Sub ZakonczZmianeGranic(p As Point)
        If Not _poczatekGranic.HasValue Then Return
        PrzesunGranice(p)
        Dim przesunieto = Math.Abs(p.X - _punktEkranuGranic.X) >= Px(4) OrElse Math.Abs(p.Y - _punktEkranuGranic.Y) >= Px(4)
        If przesunieto AndAlso _obrysGranic.HasValue Then
            UstawProstokatKreatora(_obrysGranic.Value, False)
        Else
            _poczatekGranic = Nothing
            _obrysGranic = Nothing
            _mapaObszaru.Capture = False
            _mapaObszaru.Invalidate()
        End If
    End Sub
End Class

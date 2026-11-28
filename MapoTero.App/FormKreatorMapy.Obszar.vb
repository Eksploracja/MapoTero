'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'Licencja GPL-3.0-or-later.

Imports System.Drawing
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
        _btnDopasujGranice.Enabled = _bazaPodgladuObszaru IsNot Nothing
        _podpowiedzi.SetToolTip(_btnDopasujGranice, If(_btnDopasujGranice.Enabled, "Przeciągnij narożnik albo narysuj nowy prostokąt.",
                                                             "Przycisk jest dostępny po wczytaniu mapy. Możesz też zaznaczyć obszar w oknie głównym."))
        btnDalej.Enabled = wybrany
        UlozKreator()
    End Sub

    Private Sub PotwierdzObszarZMapy()
        _obszarDoPotwierdzenia = False
        _wybranyZasieg = _wybranyZasiegZMapy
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
        _wlasnyPunktObszaru = Nothing
        _indeksZoomuObszaru = IndeksZoomu1do1
        _bazaPrzeciaganiaObszaru = Point.Empty
        _deltaPrzeciaganiaObszaru = Point.Empty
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
        ElseIf _bazaPodgladuObszaru IsNot Nothing AndAlso PobierzEfektywnyKorytarz() Is Nothing Then
            _edytujeGranice = True
            picPodgladObszaru.Cursor = Cursors.Cross
            lblStanPodgladuObszar.Text = "Przeciągnij narożnik lub narysuj prostokąt. Esc anuluje."
        End If
        picPodgladObszaru.Invalidate()
        OdswiezWyborObszaru()
    End Sub

    Private Sub PrzerwijEdycjeGranic()
        If Not _edytujeGranice Then Return
        _edytujeGranice = False
        _poczatekGranic = Nothing
        _obrysGranic = Nothing
        picPodgladObszaru.Capture = False
        picPodgladObszaru.Cursor = Cursors.Default
        picPodgladObszaru.Invalidate()
        If _bazaPodgladuObszaru IsNot Nothing Then lblStanPodgladuObszar.Text = "Mapa orientacyjna"
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.Escape AndAlso _edytujeGranice Then
            PrzerwijEdycjeGranic()
            OdswiezWyborObszaru()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Shared Function ProstokatProbki(probka As Bitmap, ramka As Control, przesuniecie As Point) As Rectangle
        Dim skala = SkalaWypelnienia(probka, ramka)
        Dim w = CInt(Math.Ceiling(probka.Width * skala))
        Dim h = CInt(Math.Ceiling(probka.Height * skala))
        Return New Rectangle((ramka.Width - w) \ 2 + przesuniecie.X, (ramka.Height - h) \ 2 + przesuniecie.Y, w, h)
    End Function

    Private Function PunktNaMapiePodgladu(p As Point) As PunktXY
        Dim r = ProstokatProbki(_bazaPodgladuObszaru, picPodgladObszaru, _deltaPrzeciaganiaObszaru)
        Return ObszarKreatora.PunktProbki(_zasiegObrazuObszaru.Value, (p.X - r.X) / CDbl(r.Width), (p.Y - r.Y) / CDbl(r.Height))
    End Function

    Private Sub RozpocznijZmianeGranic(p As Point)
        If Not _zasiegObrazuObszaru.HasValue OrElse _bazaPodgladuObszaru Is Nothing Then Return
        Dim wskazany = PunktNaMapiePodgladu(p)
        _punktEkranuGranic = p
        _poczatekGranic = wskazany
        If _wybranyZasieg.Poprawny Then
            Dim r = ProstokatProbki(_bazaPodgladuObszaru, picPodgladObszaru, _deltaPrzeciaganiaObszaru)
            Dim z = _zasiegObrazuObszaru.Value
            Dim zaznaczenie = _wybranyZasieg
            Dim narozniki = {zaznaczenie.LewyGorny, zaznaczenie.PrawyGorny, zaznaczenie.PrawyDolny, zaznaczenie.LewyDolny}
            For i = 0 To narozniki.Length - 1
                Dim kat = narozniki(i)
                If Math.Abs(kat.Y - wskazany.Y) * r.Width / z.Szerokosc <= Px(11) AndAlso
                   Math.Abs(kat.X - wskazany.X) * r.Height / z.Wysokosc <= Px(11) Then
                    _poczatekGranic = narozniki((i + 2) Mod narozniki.Length)
                    Exit For
                End If
            Next
        End If
        picPodgladObszaru.Capture = True
    End Sub

    Private Sub PrzesunGranice(p As Point)
        If Not _poczatekGranic.HasValue OrElse _bazaPodgladuObszaru Is Nothing Then Return
        p = New Point(Math.Clamp(p.X, 0, picPodgladObszaru.Width - 1), Math.Clamp(p.Y, 0, picPodgladObszaru.Height - 1))
        Dim z = ObszarKreatora.ProstokatZPunktow(_poczatekGranic.Value, PunktNaMapiePodgladu(p))
        _obrysGranic = If(z.Poprawny, CType(z, Zasieg?), Nothing)
        picPodgladObszaru.Invalidate()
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
            picPodgladObszaru.Capture = False
            picPodgladObszaru.Invalidate()
        End If
    End Sub
End Class

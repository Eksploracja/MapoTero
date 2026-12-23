'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'Licencja GPL-3.0-or-later.

Imports System.Drawing
Imports MapoTero.Core

Partial Public Class FormKreatorMapy
    Private Shared ReadOnly TloWyboruKreatora As Color = StylOkien.InfoTlo
    Private Shared ReadOnly TloKreatora As Color = If(SystemInformation.HighContrast, SystemColors.Control, StylOkien.TloPanelu)
    Private Const MarginesTresci As Integer = 12
    Private ReadOnly _przyciskiKrokow As New List(Of Button)
    Private ReadOnly _miniaturyStylow As New Dictionary(Of String, Bitmap)(StringComparer.OrdinalIgnoreCase)
    Private _prawaKolumna As Panel
    Private _pasekStylu As FlowLayoutPanel
    Private _pasekObszaru As FlowLayoutPanel
    Private _pasekTrybowObszaru As FlowLayoutPanel
    Private _panelTrybowObszaru As Panel
    Private _kartaCelu As Panel
    Private _kartaInstrukcjiMapy As Panel
    Private _kartaObszaru As Label
    Private _panelKartyObszaru As Panel
    Private _kartaZasieguZapisu As Label
    Private _lblFolderZapisu As Label
    Private _lblPodpowiedzSzukania As Label
    Private _txtNazwaPliku As TextBox
    Private _odswiezamNazwePliku As Boolean
    Private _folderPliku As String
    Private _btnPotwierdzObszar As Button
    Private _btnZaznaczObszar As Button
    Private _btnWyczyscSzukaj As Button
    Private _btnWidokCalegoObszaru As Button
    Private _btnWidokSzczegolow As Button
    Private _cboSzczegolowosc As ComboBox
    Private _lblSzczegolowosc As Label
    Private _trybZaawansowany As Boolean = True
    Private _rozwinietyWyglad As Boolean
    Private _calyObszarStylu As Boolean = False
    Private _gotowyUklad As Boolean
    Private _zmianaUkladu As Boolean
    Private _zmianaKroku As Boolean
    Private _moznaGenerowacBezSciezki As Boolean
    Private ReadOnly _leweKolumny As New Dictionary(Of Panel, Panel)
    Private ReadOnly _timerRozmiaru As New System.Windows.Forms.Timer With {.Interval = 200}

    Private Function Px(logiczne As Integer) As Integer
        Return CInt(Math.Round(logiczne * DeviceDpi / 96.0))
    End Function

    Private Function LogicznePx(fizyczne As Integer) As Integer
        Return CInt(Math.Ceiling(fizyczne * 96.0 / DeviceDpi))
    End Function

    Private Shared Sub Wstaw(parent As Control, ParamArray kontrolki() As Control)
        For Each kontrolka In kontrolki
            kontrolka.Dock = DockStyle.None
            kontrolka.Anchor = AnchorStyles.Top Or AnchorStyles.Left
            parent.Controls.Add(kontrolka)
        Next
    End Sub

    Private Shared Function Pasek(ParamArray kontrolki() As Control) As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel With {.WrapContents = False, .Padding = New Padding(0), .Margin = New Padding(0), .TabStop = False}
        Wstaw(panel, kontrolki)
        Return panel
    End Function

    Private Shared Function Przycisk(tekst As String, akcja As Action) As Button
        Dim b As New Button With {.Text = tekst, .AutoSize = True, .UseVisualStyleBackColor = True}
        AddHandler b.Click, Sub() akcja()
        Return b
    End Function

    Private Shared Function KartaZasiegu() As Label
        Return New Label With {.BackColor = TloKreatora, .Padding = New Padding(8, 4, 8, 4),
                               .TextAlign = ContentAlignment.MiddleLeft, .UseMnemonic = False}
    End Function

    Private Sub PrzygotujNowyUklad()
        SuspendLayout()
        FormBorderStyle = FormBorderStyle.Sizable
        MaximizeBox = True
        ClientSize = New Size(Px(1040), Px(660))
        Text = "Szybki kreator mapy"
        BackColor = TloKreatora
        Wstaw(pnlNaglowek, pnlKroki)
        btnPomoc.TabIndex = 0
        btnWstecz.TabIndex = 1
        btnDalej.TabIndex = 2
        btnGeneruj.TabIndex = 2
        btnAnuluj.TabIndex = 3
        For i = 1 To _nazwyKrokow.Length
            Dim krok = i
            Dim b = Przycisk(_nazwyKrokow(i - 1), Sub()
                                                     If krok < _biezacyKrok AndAlso Not _trwaPraca Then UstawKrok(krok)
                                                 End Sub)
            b.Name = "btnKrok" & i
            b.AutoSize = False
            pnlKroki.Controls.Add(b)
            _przyciskiKrokow.Add(b)
        Next
        Dim tytul As New Font(Font.FontFamily, 13.0F, FontStyle.Bold)
        AddHandler Disposed, Sub() tytul.Dispose()
        lblTytulKroku.Font = tytul
        lblTytulKroku.AutoSize = False
        lblPodtytulKroku.AutoSize = False
        lblPodtytulKroku.AutoEllipsis = True

        For Each krok In {pnlKrok1, pnlKrok2, pnlKrok3, pnlKrok4}
            Dim lewa As New Panel With {.Name = "pnlUstawienia", .AutoScroll = True, .BackColor = TloKreatora}
            krok.Controls.Add(lewa)
            _leweKolumny.Add(krok, lewa)
        Next

        ' Krok 1: Cel (lewa kolumna kart + prawa karta podsumowująca wybrany cel)
        rbCelTelefon.Text = "Telefon lub tablet"
        lblOpisCelTelefon.Text = "Mapa offline • Locus Map, OsmAnd, OruxMaps, QField"
        rbCelGarmin.Text = "Odbiornik lub zegarek Garmin"
        rbCelWydruk.Text = "Wydruk, obraz lub atlas"
        rbCelCadGis.Text = "Program GIS lub Avenza Maps"
        rbCelCad.Text = "Projekt CAD"
        lblOpisCelGarmin.Text = "KMZ lub JNX, zależnie od urządzenia"
        lblOpisCelWydruk.Text = "JPG, PNG, GeoTIFF lub wielostronicowy atlas PDF"
        lblOpisCelCadGis.Text = "Podkład do QGIS, ArcGIS lub Avenza Maps"
        lblOpisCelCad.Text = "DXF z podkładem, skrypt SCR i opcjonalny LISP"
        Dim opcjeCelu = KontrolkiCelu()
        Wstaw(_leweKolumny(pnlKrok1), opcjeCelu.SelectMany(Function(p) New Control() {p.Radio, p.Opis}).ToArray())
        For Each para In opcjeCelu
            para.Radio.AutoSize = False
            para.Radio.Appearance = Appearance.Button
            para.Radio.TextAlign = ContentAlignment.MiddleLeft
            para.Radio.AccessibleDescription = para.Opis.Text
            _podpowiedzi.SetToolTip(para.Radio, para.Opis.Text)
            para.Opis.Visible = False
        Next
        _kartaCelu = New Panel With {.Name = "pnlOpisCelu", .BackColor = SystemColors.Window}
        Wstaw(pnlKrok1, _kartaCelu)

        ' Krok 2: Obszar
        rbObszarMiejscowosc.Text = "Szukaj"
        rbObszarMapa.Text = "Na mapie"
        rbObszarTrasa.Text = "Trasa"
        btnZaznaczNaMapie.Text = "Otwórz mapę główną…"
        _podpowiedzi.SetToolTip(btnZaznaczNaMapie, "Użyj mapy głównej, aby wskazać obszar z pliku poligonu lub sprawdzić własne warstwy.")
        For Each rb In {rbObszarMiejscowosc, rbObszarMapa, rbObszarTrasa}
            rb.Appearance = Appearance.Button
            rb.AutoSize = False
            rb.TextAlign = ContentAlignment.MiddleCenter
        Next
        _pasekTrybowObszaru = Pasek(rbObszarMiejscowosc, rbObszarMapa, rbObszarTrasa)
        _panelTrybowObszaru = New Panel
        Wstaw(_panelTrybowObszaru, pnlObszarMapa, pnlObszarMiejscowosc, pnlObszarTrasa)
        _btnPotwierdzObszar = Przycisk("Użyj obszaru z okna głównego", AddressOf PotwierdzObszarZMapy)
        _btnPotwierdzObszar.Name = "btnPotwierdzObszar"
        _btnPotwierdzObszar.AutoSize = False
        _btnZaznaczObszar = Przycisk("Zaznacz obszar", AddressOf PrzelaczWyborNaroznikow)
        _btnZaznaczObszar.Name = "btnZaznaczObszar"
        _podpowiedzi.SetToolTip(_btnZaznaczObszar, "Kliknij dwa przeciwległe narożniki obszaru lub przeciągnij lewym przyciskiem.")
        _kartaInstrukcjiMapy = New Panel With {.Name = "pnlInstrukcjaMapy", .BackColor = SystemColors.Window}
        _btnWyczyscSzukaj = Przycisk("×", Sub() txtSzukajMiejsca.Clear())
        _btnWyczyscSzukaj.AutoSize = False
        _btnWyczyscSzukaj.AccessibleName = "Wyczyść wyszukiwanie"
        _podpowiedzi.SetToolTip(_btnWyczyscSzukaj, _btnWyczyscSzukaj.AccessibleName)
        _lblPodpowiedzSzukania = New Label With {
            .Name = "lblPodpowiedzSzukania",
            .Text = "Przykłady wyszukiwania:" & vbCrLf &
                    "• Zakopane lub ul. Floriańska Kraków" & vbCrLf &
                    "• 50.0614, 19.9366 (WGS84 lub PL-1992)" & vbCrLf &
                    "• działka Wieliczka 123/4 (lub TERYT)",
            .Padding = New Padding(4, 4, 4, 4),
            .Cursor = Cursors.IBeam,
            .UseMnemonic = False
        }
        AddHandler _lblPodpowiedzSzukania.Click, Sub() txtSzukajMiejsca.Focus()
        Wstaw(pnlObszarMiejscowosc, _btnWyczyscSzukaj, _lblPodpowiedzSzukania)
        _lblPodpowiedzSzukania.BringToFront()
        Wstaw(pnlObszarMapa, _kartaInstrukcjiMapy)
        lblStanPodgladuObszar.AutoEllipsis = True
        lblWynikMiejscowosci.AutoEllipsis = True
        lblStatusTrasy.AutoEllipsis = True
        txtSzukajMiejsca.PlaceholderText = "Miejsce, działka, współrzędne"
        _kartaObszaru = KartaZasiegu()
        _panelKartyObszaru = New Panel
        Wstaw(_panelKartyObszaru, _kartaObszaru, _btnPotwierdzObszar)
        Wstaw(_leweKolumny(pnlKrok3), _pasekTrybowObszaru, _panelTrybowObszaru, _panelKartyObszaru)
        lblStatusZaznaczenia.Visible = False

        ' Krok 3: Styl (pełna lista stylów po lewej, opis + ustawienia + duży podgląd po prawej)
        lblNaglowekSzablonow.Visible = False
        Wstaw(_leweKolumny(pnlKrok2), lstSzablony, btnZapiszStyl, btnUsunStyl, btnUdostepnijStyl)
        grpSzczegolySzablonu.Text = "Wybrany styl i warstwy"
        btnUdostepnijStyl.Text = "Udostępnij ▾"
        grpSzczegolySzablonu.Controls.Remove(lblSkladnikiNaglowek)
        lblSkladnikiNaglowek.Dispose()
        lblOpisSzablonu.AutoSize = False
        lblSkladnikiSzablonu.AutoSize = False

        ' Krok 4: Zapis i podsumowanie (lewa kolumna ustawień, prawa kolumna podsumowania i kontroli)
        _kartaZasieguZapisu = KartaZasiegu()
        _lblFolderZapisu = New Label With {.AutoEllipsis = True, .UseMnemonic = False}
        _txtNazwaPliku = New TextBox With {.Name = "txtNazwaPliku", .AccessibleName = "Nazwa pliku wynikowego"}
        lblFormatInfo.AutoEllipsis = False
        lnkPikselZalecany.AutoEllipsis = False
        lblSzacunekSegmenty.AutoSize = False
        lblSzacunekSegmenty.AutoEllipsis = True
        lblSzacunekRozmiar.AutoEllipsis = True
        lblSzacunekCzas.AutoEllipsis = True
        For Each c In New Control() {lblFormatWydruku, lblFormatRastraCad, lblFormatAtlasu, lblRozmiarPiksela,
                                     chkKorektaObrazu, chkWlasnyZoom, lblDrawOrder, chkPodzialTomow, lblUkladCad, lblCadInfo}
            c.AutoSize = False
        Next
        For Each chk In {chkKorektaObrazu, chkWlasnyZoom, chkPodzialTomow}
            chk.AutoEllipsis = True
        Next
        lblDrawOrder.AutoEllipsis = True
        lblUkladCad.AutoEllipsis = True
        AddHandler _txtNazwaPliku.TextChanged, AddressOf ZmienNazwePliku
        AddHandler _txtNazwaPliku.Leave, AddressOf ZatwierdzNazwePlikuPoOpuszczeniu
        Wstaw(grpZapis, lblFormatWydruku, lblFormatRastraCad, lblFormatAtlasu, cboFormatAtlasu, _txtNazwaPliku, _lblFolderZapisu)
        AddHandler _btnSiatkaKm.Click, AddressOf KonfigurujSiatkeKm
        AddHandler _btnSiatkaHeks.Click, AddressOf KonfigurujSiatkeHeks
        Wstaw(_leweKolumny(pnlKrok4), grpZapis, grpWariant, grpSzczegolowosc, lnkZaawansowane, grpZaawansowane)
        lnkZaawansowane.TabStop = True
        AddHandler lnkZaawansowane.LinkClicked, Sub()
                                                   _trybZaawansowany = Not _trybZaawansowany
                                                   UstawWidocznoscZaawansowanych()
                                                   If _trybZaawansowany Then _leweKolumny(pnlKrok4).ScrollControlIntoView(grpZaawansowane)
                                               End Sub
        _cboSzczegolowosc = New ComboBox With {.Name = "cboSzczegolowosc", .AccessibleName = "Szczegółowość mapy",
                                               .DropDownStyle = ComboBoxStyle.DropDownList}
        _cboSzczegolowosc.Items.AddRange({"Mniejszy plik", "Zalecana", "Więcej szczegółów", "Własna"})
        AddHandler _cboSzczegolowosc.SelectionChangeCommitted, AddressOf ZmienSzczegolowoscKreatora
        _lblSzczegolowosc = New Label With {.AutoEllipsis = True, .TextAlign = ContentAlignment.MiddleLeft}
        Wstaw(grpSzczegolowosc, _cboSzczegolowosc, _lblSzczegolowosc, lnkPikselZalecany)
        Wstaw(grpZaawansowane, lblRozmiarPiksela, numRozmiarPiksela, lblPikselJednostka, chkWieloskalowa, chkOrtofotomapa,
              btnUstawieniaSkal, _btnSiatkaKm, _btnSiatkaHeks)
        picPodgladStylu.BorderStyle = BorderStyle.None

        _btnWidokCalegoObszaru = Przycisk("Cały obszar", Sub() WybierzWidokStylu(True))
        _btnWidokSzczegolow = Przycisk("Zbliżenie", Sub() WybierzWidokStylu(False))
        _pasekStylu = Pasek(_btnWidokCalegoObszaru, _btnWidokSzczegolow, btnZoomMinusStyl, lblZoomStyl, btnZoomPlusStyl,
                           btnZoomResetStyl, btnOdswiezStyl, btnDuzyPodglad)
        _pasekStylu.WrapContents = True
        _pasekObszaru = Pasek(btnZoomMinusObszar, btnZoomPlusObszar, btnZoomResetObszar, _btnZaznaczObszar)
        _pasekObszaru.WrapContents = True
        PrzygotujMapeObszaru()
        btnZoomResetObszar.Text = "Pokaż Polskę"
        btnZoomResetStyl.Text = "Resetuj widok"
        btnOdswiezStyl.Text = "Odśwież"
        btnOdswiezStyl.AutoSize = True
        btnZapiszStyl.Text = "Zapisz styl..."
        _podpowiedzi.SetToolTip(btnZoomResetStyl, "Wróć na środek obszaru w bieżącym trybie podglądu.")

        _prawaKolumna = New Panel With {.Name = "pnlMapyKreatora"}
        Wstaw(_prawaKolumna, grpSzczegolySzablonu, _uwagiPokrycia(0), _pasekStylu, _pasekObszaru,
              picPodgladStylu, _mapaObszaru, lblStanPodgladuStyl, lblStanPodgladuObszar, cboSkalaPodgladu,
              _kartaZasieguZapisu, grpSzacunki, _uwagiPokrycia(2))
        AddHandler _prawaKolumna.Paint, AddressOf RysujRamkiPrawejKolumny
        Wstaw(pnlZawartosc, _prawaKolumna)
        _prawaKolumna.BringToFront()
        pnlKrok5.AutoScroll = True
        PrzygotujWygladKreatora()

        AddHandler SizeChanged, Sub()
                                    If Not _gotowyUklad OrElse WindowState = FormWindowState.Minimized Then Return
                                    UlozKreator()
                                    _timerRozmiaru.Stop()
                                    If Visible Then _timerRozmiaru.Start()
                                End Sub
        AddHandler _timerRozmiaru.Tick, Sub()
                                           _timerRozmiaru.Stop()
                                           If _biezacyKrok = 4 Then _dopasujPoPokazaniuMapy = True
                                           OdswiezPodgladBiezacegoKroku()
                                       End Sub
        AddHandler Disposed, Sub()
                                 _timerRozmiaru.Dispose()
                                 WyczyscMiniaturyStylow()
                             End Sub
        AddHandler Shown, Sub()
                              Dim ekran = Screen.FromControl(Me).WorkingArea
                              MinimumSize = New Size(Math.Min(Px(720), ekran.Width), Math.Min(Px(490), ekran.Height))
                              Bounds = New Rectangle(Math.Clamp(Left, ekran.Left, Math.Max(ekran.Left, ekran.Right - Width)),
                                                     Math.Clamp(Top, ekran.Top, Math.Max(ekran.Top, ekran.Bottom - Height)),
                                                     Math.Min(Width, ekran.Width), Math.Min(Height, ekran.Height))
                              UlozKreator()
                              OdswiezPodgladBiezacegoKroku()
                          End Sub
        _gotowyUklad = True
        ResumeLayout()
    End Sub

    Private Function KontrolkiCelu() As (Radio As RadioButton, Opis As Label, Cel As CelMapy)()
        Return {(rbCelTelefon, lblOpisCelTelefon, CelMapy.TelefonTablet),
                (rbCelGarmin, lblOpisCelGarmin, CelMapy.OdbiornikGarmin),
                (rbCelWydruk, lblOpisCelWydruk, CelMapy.WydrukKomputer),
                (rbCelCadGis, lblOpisCelCadGis, CelMapy.ProjektCadGis),
                (rbCelCad, lblOpisCelCad, CelMapy.ProjektCad)}
    End Function

    Private Sub Pozycja(c As Control, x As Integer, y As Integer, w As Integer, h As Integer)
        c.SetBounds(Px(x), Px(y), Px(Math.Max(1, w)), Px(Math.Max(1, h)))
    End Sub

    Private Sub RysujRamkiPrawejKolumny(sender As Object, e As PaintEventArgs)
        Dim kolor = If(SystemInformation.HighContrast, SystemColors.ControlText, StylOkien.RamkaKarty)
        If _biezacyKrok = 2 Then
            ControlPaint.DrawBorder(e.Graphics, _prawaKolumna.ClientRectangle, kolor, ButtonBorderStyle.Solid)
        ElseIf _biezacyKrok = 3 AndAlso picPodgladStylu.Visible Then
            Dim ramka = New Rectangle(picPodgladStylu.Left - 1, _pasekStylu.Top - 1,
                                      picPodgladStylu.Width + 2, lblStanPodgladuStyl.Bottom - _pasekStylu.Top + 3)
            ControlPaint.DrawBorder(e.Graphics, ramka, kolor, ButtonBorderStyle.Solid)
        ElseIf _biezacyKrok = 4 AndAlso _mapaObszaru.Visible Then
            Dim ramka = New Rectangle(_mapaObszaru.Left - 1, _pasekObszaru.Top - 1,
                                      _mapaObszaru.Width + 2, _mapaObszaru.Bottom - _pasekObszaru.Top + 2)
            ControlPaint.DrawBorder(e.Graphics, ramka, kolor, ButtonBorderStyle.Solid)
        End If
    End Sub

    Private Sub UlozKreator()
        If Not _gotowyUklad OrElse _zmianaUkladu Then Return
        _zmianaUkladu = True
        SuspendLayout()
        Try
            Dim szer = CInt(ClientSize.Width * 96.0 / DeviceDpi)
            pnlNaglowek.Height = Px(84)
            pnlStopka.Height = Px(44)
            Dim szerPaska = Math.Min(500, szer - 2 * MarginesTresci)
            Pozycja(pnlKroki, MarginesTresci, 0, szerPaska, 30)
            For i = 0 To _przyciskiKrokow.Count - 1
                Dim b = _przyciskiKrokow(i)
                Dim n = i + 1
                Pozycja(b, szerPaska * i \ 4, 0, szerPaska * n \ 4 - szerPaska * i \ 4, 30)
                b.Text = $"{n}. {_nazwyKrokow(i)}"
                b.Enabled = n < _biezacyKrok AndAlso Not _trwaPraca
                b.AccessibleDescription = If(n = _biezacyKrok, "Bieżący krok", If(n < _biezacyKrok, "Ukończony krok", "Kolejny krok"))
                b.Invalidate()
            Next
            Pozycja(lblTytulKroku, MarginesTresci, 36, szer - 2 * MarginesTresci, 25)
            Pozycja(lblPodtytulKroku, MarginesTresci, 61, szer - 2 * MarginesTresci, 19)
            Pozycja(btnPomoc, MarginesTresci, 8, 72, 28)
            Pozycja(btnWstecz, If(_biezacyKrok = 5, szer - 174, szer - 344), 8, 76, 28)
            Pozycja(btnAnuluj, szer - 92, 8, 80, 28)
            For Each b In {btnDalej, btnGeneruj}
                Pozycja(b, szer - 262, 8, 164, 28)
            Next
            If btnDodajDoKolejki IsNot Nothing Then Pozycja(btnDodajDoKolejki, szer - 484, 8, 134, 28)

            If _biezacyKrok < 5 Then
                Dim panel = {pnlKrok1, pnlKrok3, pnlKrok2, pnlKrok4}(_biezacyKrok - 1)
                Dim lewa = _leweKolumny(panel)
                Dim h = CInt((ClientSize.Height - pnlNaglowek.Height - pnlStopka.Height) * 96.0 / DeviceDpi)
                If _biezacyKrok = 1 Then
                    UlozCele(szer, h)
                    Return
                End If

                Dim proporcjaLewej = If(_biezacyKrok = 4, 0.54, 0.34)
                Dim minLewej = If(_biezacyKrok = 4, 390, 270)
                Dim maxLewej = If(_biezacyKrok = 4, 570, 365)
                Dim szerLewej = Math.Clamp(CInt(szer * proporcjaLewej), minLewej, maxLewej)
                lewa.SetBounds(0, 0, Px(szerLewej), Math.Max(1, ClientSize.Height - pnlNaglowek.Height - pnlStopka.Height))
                Dim w = szerLewej - 2 * MarginesTresci
                Dim scroll = lewa.AutoScrollPosition
                lewa.SuspendLayout()
                lewa.AutoScrollPosition = Point.Empty
                Try
                    Select Case _biezacyKrok
                        Case 2 : UlozObszar(w, h)
                        Case 3 : UlozStyl(w, h)
                        Case 4 : UlozZapis(w)
                    End Select
                Finally
                    lewa.ResumeLayout()
                    lewa.AutoScrollPosition = New Point(-scroll.X, -scroll.Y)
                End Try

                _prawaKolumna.SetBounds(Px(szerLewej), Px(8), Math.Max(1, ClientSize.Width - Px(szerLewej) - Px(MarginesTresci)),
                                        Math.Max(1, ClientSize.Height - pnlNaglowek.Height - pnlStopka.Height - Px(16)))
                UlozMapyKreatora()
            Else
                UlozPostep(szer)
            End If
        Finally
            ResumeLayout()
            _zmianaUkladu = False
        End Try
    End Sub

    Private Sub UlozCele(szer As Integer, wys As Integer)
        Dim opcje = KontrolkiCelu()
        Dim szerLewej = Math.Clamp(CInt(szer * 0.47), 310, 480)
        Dim lewa = _leweKolumny(pnlKrok1)
        lewa.SetBounds(0, 0, Px(szerLewej), Math.Max(1, ClientSize.Height - pnlNaglowek.Height - pnlStopka.Height))
        Dim wLewej = szerLewej - 2 * MarginesTresci
        Dim wysKart = opcje.Length * 56 + (opcje.Length - 1) * 8
        Dim yStart = Math.Clamp((wys - wysKart) \ 3, 12, 48)
        Dim scroll = lewa.AutoScrollPosition
        lewa.SuspendLayout()
        Try
            lewa.AutoScrollPosition = Point.Empty
            Dim y = yStart
            For Each para In opcje
                Pozycja(para.Radio, MarginesTresci, y, wLewej, 56)
                y += 64
            Next
        Finally
            lewa.ResumeLayout()
            lewa.AutoScrollPosition = New Point(-scroll.X, -scroll.Y)
        End Try
        Dim hKarty = Math.Clamp(wys - 2 * yStart, Math.Max(340, wysKart), Math.Max(340, wys - 24))
        Pozycja(_kartaCelu, szerLewej, yStart, Math.Max(180, szer - szerLewej - MarginesTresci), hKarty)
        _kartaCelu.Invalidate()
    End Sub

    Private Sub UlozObszar(w As Integer, wys As Integer)
        Dim szer1 = (w - 8) \ 3
        rbObszarMiejscowosc.Margin = New Padding(0, 0, Px(4), 0)
        rbObszarMapa.Margin = New Padding(0, 0, Px(4), 0)
        rbObszarTrasa.Margin = Padding.Empty
        rbObszarMiejscowosc.Size = New Size(Px(szer1), Px(27))
        rbObszarMapa.Size = New Size(Px(szer1), Px(27))
        rbObszarTrasa.Size = New Size(Math.Max(1, Px(w) - 2 * Px(szer1) - 2 * Px(4)), Px(27))
        Pozycja(_pasekTrybowObszaru, MarginesTresci, 6, w, 33)

        pnlObszarMapa.Visible = rbObszarMapa.Checked
        pnlObszarMiejscowosc.Visible = rbObszarMiejscowosc.Checked
        pnlObszarTrasa.Visible = rbObszarTrasa.Checked

        Const hOpisu As Integer = 68
        Dim czeka = rbObszarMapa.Checked AndAlso _obszarDoPotwierdzenia
        Dim hKarty = hOpisu + If(czeka, 38, 0)
        Dim yKarty = Math.Max(210, wys - hKarty - 10)
        Dim hDostepne = Math.Max(155, yKarty - 52)
        Dim h As Integer
        If rbObszarMiejscowosc.Checked Then
            h = Math.Max(186, hDostepne)
        ElseIf rbObszarTrasa.Checked Then
            h = 114
        Else
            h = 130
        End If
        Pozycja(_panelTrybowObszaru, MarginesTresci, 44, w, h)
        For Each p In {pnlObszarMapa, pnlObszarMiejscowosc, pnlObszarTrasa}
            Pozycja(p, 0, 0, w, h)
        Next

        ' Tryb: Szukaj (pole szukania -> promień -> lista wyników -> opis)
        Pozycja(txtSzukajMiejsca, 0, 2, w - 102, 24)
        Pozycja(_btnWyczyscSzukaj, w - 98, 0, 26, 27)
        Pozycja(btnSzukajMiejsca, w - 68, 0, 68, 27)
        Pozycja(lblPromien, 0, 36, 58, 21)
        Pozycja(cboPromien, 64, 33, 124, 25)
        lstWynikiMiejscowosci.ItemHeight = Px(38)
        Dim hWynikow = Math.Max(78, h - 100)
        Pozycja(lstWynikiMiejscowosci, 0, 64, w, hWynikow)
        If _lblPodpowiedzSzukania IsNot Nothing Then
            _lblPodpowiedzSzukania.Visible = (lstWynikiMiejscowosci.Items.Count = 0)
            Pozycja(_lblPodpowiedzSzukania, 8, 70, Math.Max(40, w - 16), Math.Max(40, hWynikow - 12))
        End If
        Pozycja(lblWynikMiejscowosci, 0, 68 + hWynikow, w, 30)

        ' Tryb: Na mapie (potwierdzenie z okna głównego + instrukcja + skrót do mapy głównej)
        Pozycja(_kartaInstrukcjiMapy, 0, 0, w, 96)
        _kartaInstrukcjiMapy.Invalidate()
        Pozycja(btnZaznaczNaMapie, 0, 102, w, 26)

        ' Tryb: Trasa
        Pozycja(btnWybierzTrase, 0, 0, w - 84, 28)
        Pozycja(btnProfilTrasy, w - 78, 0, 78, 28)
        Pozycja(lblKorytarzOpis, 0, 38, 165, 22)
        Pozycja(numKorytarz, 172, 35, 82, 26)
        Pozycja(lblStatusTrasy, 0, 67, w, 44)

        Pozycja(_panelKartyObszaru, MarginesTresci, Math.Max(52 + h, yKarty), w, hKarty)
        Pozycja(_kartaObszaru, 1, 1, w - 2, hOpisu - 2)
        Pozycja(_btnPotwierdzObszar, 8, hOpisu, w - 16, 30)
    End Sub

    Private Sub UlozStyl(w As Integer, wys As Integer)
        Const wiersz As Integer = 68
        Dim miejsceNaListe = Math.Max(2 * wiersz + 2, wys - 52)
        Dim liczbaWierszy = Math.Min(Math.Max(1, lstSzablony.Items.Count), (miejsceNaListe - 2) \ wiersz)
        Dim ramkaListy = Math.Max(2, lstSzablony.Height - lstSzablony.ClientSize.Height)
        Dim hListyMax = CInt(Math.Ceiling((liczbaWierszy * Px(wiersz) + ramkaListy) * 96.0 / DeviceDpi))
        Dim h = Math.Min(miejsceNaListe, hListyMax)
        lstSzablony.IntegralHeight = False
        Pozycja(lstSzablony, MarginesTresci, 8, w, h)
        lstSzablony.ItemHeight = Px(wiersz)
        Dim yPrzyciskow = h + 14
        Dim wUsun = 58
        Dim wUdostepnij = 96
        Dim wZapisz = Math.Max(80, w - wUsun - wUdostepnij - 12)
        Pozycja(btnZapiszStyl, MarginesTresci, yPrzyciskow, wZapisz, 28)
        Pozycja(btnUsunStyl, MarginesTresci + wZapisz + 6, yPrzyciskow, wUsun, 28)
        Pozycja(btnUdostepnijStyl, MarginesTresci + wZapisz + wUsun + 12, yPrzyciskow, wUdostepnij, 28)
    End Sub

    Private Sub UlozZapis(w As Integer)
        Dim atlas = CzyTrybAtlasu()
        Dim formatRastra = (_wybranyCel = CelMapy.WydrukKomputer OrElse _wybranyCel = CelMapy.ProjektCad) AndAlso Not atlas
        Dim y = If(formatRastra, 46, 18)
        Dim hInfo = Math.Max(18, WysokoscTekstu(lblFormatInfo, w - 24))
        Dim yInfo = If(atlas, 66, y + 46)
        Dim hPliku = yInfo + hInfo + 6
        Pozycja(grpZapis, MarginesTresci, 6, w, hPliku)
        Pozycja(lblFormatWydruku, 12, 20, 56, 21)
        Pozycja(lblFormatRastraCad, 12, 20, 56, 21)
        For Each c In {cboFormatWydruku, cboFormatRastraCad}
            Pozycja(c, 72, 17, w - 84, 24)
        Next
        Pozycja(lblFormatAtlasu, 12, 18, w - 24, 18)
        Pozycja(cboFormatAtlasu, 12, 38, w - 24, 24)
        _txtNazwaPliku.Visible = Not atlas
        txtSciezkaDocelowa.Visible = False
        Pozycja(_txtNazwaPliku, 12, y + 2, w - 101, 24)
        Pozycja(btnPrzegladajDocelowy, w - 84, y, 72, 26)
        Pozycja(_lblFolderZapisu, 12, y + 28, w - 24, 17)
        _lblFolderZapisu.Visible = Not atlas
        Pozycja(lblFormatInfo, 12, yInfo, w - 24, hInfo)

        Dim top = 12 + hPliku
        Pozycja(grpWariant, MarginesTresci, top, w, 62)
        Pozycja(rbWariantPojedynczy, 12, 17, w - 24, 20)
        Pozycja(rbWariantWielopoziomowy, 12, 38, w - 24, 20)
        Pozycja(rbWariantAtlas, 12, 38, w - 24, 20)
        For Each rb In {rbWariantPojedynczy, rbWariantWielopoziomowy, rbWariantAtlas}
            _podpowiedzi.SetToolTip(rb, rb.Text)
        Next
        top += 68

        Dim hZalecenia = If(lnkPikselZalecany.Visible, WysokoscTekstu(lnkPikselZalecany, w - 24), 0)
        Dim hSzczegolowosci = 46 + hZalecenia
        Pozycja(grpSzczegolowosc, MarginesTresci, top, w, hSzczegolowosci)
        Dim wCombo = Math.Clamp(CInt(w * 0.42), 120, 190)
        Pozycja(_cboSzczegolowosc, 12, 17, wCombo, 25)
        Pozycja(_lblSzczegolowosc, 18 + wCombo, 17, Math.Max(40, w - 30 - wCombo), 25)
        Pozycja(lnkPikselZalecany, 12, 43, w - 24, hZalecenia)
        top += hSzczegolowosci + 5

        Pozycja(lnkZaawansowane, MarginesTresci, top, w, 22)
        Dim yZaaw = 18
        Dim siatkiArkusza = CzySiatkiNaArkuszu()
        _btnSiatkaKm.Visible = siatkiArkusza
        _btnSiatkaHeks.Visible = siatkiArkusza
        If siatkiArkusza Then
            If w >= 350 Then
                Dim wPrzycisku = (w - 30) \ 2
                Pozycja(_btnSiatkaKm, 12, yZaaw, wPrzycisku, 28)
                Pozycja(_btnSiatkaHeks, 18 + wPrzycisku, yZaaw, wPrzycisku, 28)
                yZaaw += 32
            Else
                Pozycja(_btnSiatkaKm, 12, yZaaw, w - 24, 28)
                Pozycja(_btnSiatkaHeks, 12, yZaaw + 32, w - 24, 28)
                yZaaw += 64
            End If
        End If
        Dim hJednostki = Math.Max(22, WysokoscTekstu(lblPikselJednostka, w - 220))
        Pozycja(lblRozmiarPiksela, 12, yZaaw, 112, 22)
        Pozycja(numRozmiarPiksela, 128, yZaaw - 3, 74, 24)
        Pozycja(lblPikselJednostka, 207, yZaaw, w - 220, hJednostki)
        _podpowiedzi.SetToolTip(lblPikselJednostka, lblPikselJednostka.Text)
        yZaaw += Math.Max(24, hJednostki) + 4

        If chkWieloskalowa.Visible OrElse btnUstawieniaSkal.Visible Then
            Dim wSkal = If(btnUstawieniaSkal.Visible, 146, 0)
            If chkWieloskalowa.Visible Then
                Pozycja(chkWieloskalowa, 12, yZaaw + 2, Math.Max(80, w - 28 - wSkal), 21)
            End If
            If btnUstawieniaSkal.Visible Then
                Pozycja(btnUstawieniaSkal, w - wSkal - 12, yZaaw - 1, wSkal, 25)
            End If
            yZaaw += 28
        End If
        If chkOrtofotomapa.Visible Then
            Pozycja(chkOrtofotomapa, 12, yZaaw, w - 24, 21)
            yZaaw += 24
        End If

        ' Korekta obrazu i wybrany profil w jednym wierszu
        Pozycja(chkKorektaObrazu, 12, yZaaw + 2, 118, 21)
        Pozycja(btnDostosujKorekte, 134, yZaaw, 126, 25)
        Pozycja(lblProfilKorekty, 266, yZaaw + 3, Math.Max(40, w - 278), 20)
        _podpowiedzi.SetToolTip(lblProfilKorekty, lblProfilKorekty.Text)
        yZaaw += 29

        If chkWlasnyZoom.Visible Then
            lblZoomMin.Text = "Od"
            lblZoomMax.Text = "Do"
            If w >= 420 Then
                Pozycja(chkWlasnyZoom, 12, yZaaw + 2, w - 226, 21)
                Pozycja(lblZoomMin, w - 208, yZaaw + 3, 24, 20)
                Pozycja(numZoomMin, w - 182, yZaaw, 56, 24)
                Pozycja(lblZoomMax, w - 120, yZaaw + 3, 24, 20)
                Pozycja(numZoomMax, w - 94, yZaaw, 56, 24)
                yZaaw += 28
            Else
                Pozycja(chkWlasnyZoom, 12, yZaaw, w - 24, 20)
                yZaaw += 23
                Pozycja(lblZoomMin, 12, yZaaw + 3, 26, 20)
                Pozycja(numZoomMin, 42, yZaaw, 56, 24)
                Pozycja(lblZoomMax, 110, yZaaw + 3, 26, 20)
                Pozycja(numZoomMax, 140, yZaaw, 56, 24)
                yZaaw += 28
            End If
        End If

        If lblDrawOrder.Visible Then
            If chkPodzialTomow.Visible AndAlso w >= 440 Then
                Pozycja(lblDrawOrder, 12, yZaaw + 2, 174, 21)
                Pozycja(numDrawOrder, 188, yZaaw, 52, 24)
                Pozycja(chkPodzialTomow, 248, yZaaw + 2, w - 260, 22)
                yZaaw += 28
            Else
                Pozycja(lblDrawOrder, 12, yZaaw + 2, 190, 21)
                Pozycja(numDrawOrder, 204, yZaaw, 54, 24)
                yZaaw += 27
                If chkPodzialTomow.Visible Then
                    Pozycja(chkPodzialTomow, 12, yZaaw, w - 24, 22)
                    yZaaw += 25
                End If
            End If
        End If

        If lblUkladCad.Visible Then
            Pozycja(lblUkladCad, 12, yZaaw + 3, 134, 20)
            Pozycja(cboUkladCad, 150, yZaaw, Math.Max(80, w - 162), 24)
            yZaaw += 27
            Dim hCad = Math.Max(22, WysokoscTekstu(lblCadInfo, w - 24))
            Pozycja(lblCadInfo, 12, yZaaw, w - 24, hCad)
            yZaaw += hCad + 3
        End If

        If btnOtworzWieloskalowy.Visible Then
            Pozycja(btnOtworzWieloskalowy, 12, yZaaw, 192, 26)
            Dim hWielo = Math.Max(26, WysokoscTekstu(lblWieloskalowyOpis, Math.Max(60, w - 220)))
            Pozycja(lblWieloskalowyOpis, 210, yZaaw, Math.Max(60, w - 222), hWielo)
            yZaaw += Math.Max(28, hWielo + 2)
        End If
        Pozycja(grpZaawansowane, MarginesTresci, top + 24, w, yZaaw + 6)
    End Sub

    Private Function WysokoscTekstu(etykieta As Label, szerokosc As Integer) As Integer
        If String.IsNullOrEmpty(etykieta.Text) Then Return 0
        Dim rozmiar = TextRenderer.MeasureText(etykieta.Text, etykieta.Font, New Size(Px(Math.Max(20, szerokosc)), Integer.MaxValue),
                                               TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix)
        Return LogicznePx(rozmiar.Height) + 2
    End Function

    Private Sub UlozMapyKreatora()
        Dim krok = _biezacyKrok
        If Not SystemInformation.HighContrast Then
            _prawaKolumna.BackColor = If(krok = 2, SystemColors.Window, TloKreatora)
        End If

        For Each c In {DirectCast(grpSzczegolySzablonu, Control), _uwagiPokrycia(0), _pasekStylu, lblStanPodgladuStyl, picPodgladStylu}
            c.Visible = (krok = 3)
        Next
        _pasekObszaru.Visible = (krok = 2 OrElse krok = 4)
        lblStanPodgladuObszar.Visible = (krok = 2)
        _mapaObszaru.Visible = (krok = 2 OrElse krok = 4)
        _btnZaznaczObszar.Visible = (krok = 2)
        cboSkalaPodgladu.Visible = (krok = 3 AndAlso cboSkalaPodgladu.Items.Count > 1)
        _kartaZasieguZapisu.Visible = (krok = 4)
        grpSzacunki.Visible = (krok = 4)
        _uwagiPokrycia(0).Visible = (krok = 3 AndAlso Not String.IsNullOrEmpty(_uwagiPokrycia(0).Text) AndAlso _styl.ZestawNiestandardowy Is Nothing)
        _uwagiPokrycia(2).Visible = (krok = 4 AndAlso Not String.IsNullOrEmpty(_uwagiPokrycia(2).Text) AndAlso _styl.ZestawNiestandardowy Is Nothing)

        Dim scrollPrawej = _prawaKolumna.AutoScrollPosition
        _prawaKolumna.SuspendLayout()
        _prawaKolumna.AutoScroll = False
        _prawaKolumna.AutoScrollPosition = Point.Empty
        Try
            Dim w = Math.Max(40, CInt(_prawaKolumna.Width * 96.0 / DeviceDpi))
            Dim h = Math.Max(60, CInt(_prawaKolumna.Height * 96.0 / DeviceDpi))

            Select Case krok
                Case 2
                    UlozPraweOknoObszaru(w, h)
                Case 3
                    If UlozPraweOknoStylu(w, h) > h Then
                        _prawaKolumna.AutoScroll = True
                        UlozPraweOknoStylu(Math.Max(40, w - LogicznePx(SystemInformation.VerticalScrollBarWidth) - 2), h)
                    End If
                Case 4
                    If UlozPraweOknoPodsumowania(w, h) > h Then
                        _prawaKolumna.AutoScroll = True
                        UlozPraweOknoPodsumowania(Math.Max(40, w - LogicznePx(SystemInformation.VerticalScrollBarWidth) - 2), h)
                    End If
            End Select
        Finally
            _prawaKolumna.ResumeLayout()
            If _prawaKolumna.AutoScroll Then
                _prawaKolumna.AutoScrollPosition = New Point(-scrollPrawej.X, -scrollPrawej.Y)
            End If
        End Try
        _prawaKolumna.Invalidate()
    End Sub

    Private Sub UlozPraweOknoObszaru(w As Integer, h As Integer)
        Const hStopki As Integer = 27
        Dim wPaska = w - 2
        Dim hPaska = UlozPasekMapy(_pasekObszaru, 1, 1, wPaska)
        Pozycja(_mapaObszaru, 1, hPaska + 1, wPaska, Math.Max(60, h - hPaska - 1 - hStopki))
        Pozycja(lblStanPodgladuObszar, 7, h - hStopki + 2, w - 12, 23)
    End Sub

    Private Function UlozPraweOknoStylu(w As Integer, h As Integer) As Integer
        Dim top = 0
        Dim wAkcji = 128
        Dim wOpisu = Math.Max(120, w - 24 - wAkcji - 10)
        Dim hNazwy = Math.Max(20, WysokoscTekstu(lblNazwaSzablonu, wOpisu))
        Dim hOpisu = Math.Max(18, WysokoscTekstu(lblOpisSzablonu, wOpisu))
        Dim hSkladu = Math.Max(18, WysokoscTekstu(lblSkladnikiSzablonu, wOpisu))
        Dim yPola = 20
        Pozycja(lblNazwaSzablonu, 12, yPola, wOpisu, hNazwy)
        Pozycja(lblOpisSzablonu, 12, yPola + hNazwy + 2, wOpisu, hOpisu)
        Pozycja(lblSkladnikiSzablonu, 12, yPola + hNazwy + hOpisu + 5, wOpisu, hSkladu)
        Pozycja(btnDostosujWarstwy, w - wAkcji - 12, yPola, wAkcji, 27)
        Pozycja(btnSkaleStylu, w - wAkcji - 12, yPola + 32, wAkcji, 27)
        Dim maPrzyciskOkna = btnWybierzWOknoGlownym IsNot Nothing AndAlso btnWybierzWOknoGlownym.Visible
        If maPrzyciskOkna Then Pozycja(btnWybierzWOknoGlownym, w - wAkcji - 12, yPola + 64, wAkcji, 27)
        yPola = Math.Max(yPola + If(maPrzyciskOkna, 96, 64), yPola + hNazwy + hOpisu + hSkladu + 10)
        If tbCieniowanie.Visible Then
            Pozycja(lblCieniowanieOpis, 12, yPola + 3, 134, 19)
            Pozycja(tbCieniowanie, 150, yPola, Math.Max(60, w - 200), 24)
            Pozycja(lblCieniowanieWartosc, w - 46, yPola + 3, 36, 19)
            yPola += 26
        End If
        If tbRegulacja2.Visible Then
            Pozycja(lblRegulacja2, 12, yPola + 3, 134, 19)
            Pozycja(tbRegulacja2, 150, yPola, Math.Max(60, w - 200), 24)
            Pozycja(lblRegulacjaWartosc2, w - 46, yPola + 3, 36, 19)
            yPola += 26
        End If
        If _polaGrup.Count > 0 Then
            For i = 0 To _polaGrup.Count - 1
                _polaGrup(i).AutoSize = False
                _polaGrup(i).AutoEllipsis = True
                Pozycja(_polaGrup(i), 12 + i Mod 2 * (w - 24) \ 2, yPola + i \ 2 * 22, (w - 24) \ 2, 21)
            Next
            yPola += 22 * ((_polaGrup.Count + 1) \ 2) + 2
        End If
        Dim hSzczegolow = yPola + 8
        Pozycja(grpSzczegolySzablonu, 0, top, w, hSzczegolow)
        top += hSzczegolow + 6

        If _uwagiPokrycia(0).Visible Then
            Dim hUwagi = Math.Max(26, WysokoscTekstu(_uwagiPokrycia(0), w - 20) + 12)
            Pozycja(_uwagiPokrycia(0), 0, top, w, hUwagi)
            top += hUwagi + 6
        End If

        Const hStopki As Integer = 27
        Dim wPodgladu = w - 2
        Dim hPaska = UlozPasekMapy(_pasekStylu, 1, top + 1, wPodgladu)
        Dim yObrazu = top + 1 + hPaska
        Dim hObrazu = Math.Max(56, h - yObrazu - hStopki - 1)
        Pozycja(picPodgladStylu, 1, yObrazu, wPodgladu, hObrazu)
        Dim yStopki = yObrazu + hObrazu
        Pozycja(lblStanPodgladuStyl, 7, yStopki + 2, w - If(cboSkalaPodgladu.Visible, 138, 14), 23)
        Pozycja(cboSkalaPodgladu, w - 129, yStopki + 2, 124, 22)
        _btnWidokCalegoObszaru.Enabled = Not _calyObszarStylu
        _btnWidokSzczegolow.Enabled = _calyObszarStylu
        Return yStopki + hStopki
    End Function

    Private Function UlozPraweOknoPodsumowania(w As Integer, h As Integer) As Integer
        Const hKartyZasiegu As Integer = 70
        Dim hKomunikatu = WysokoscTekstu(lblSzacunekKomunikat, w - 24)
        Dim hSzacunku = 66 + hKomunikatu
        Dim hUwagi = If(_uwagiPokrycia(2).Visible, Math.Max(28, WysokoscTekstu(_uwagiPokrycia(2), w - 20) + 12), 0)
        Dim wysDolu = hKartyZasiegu + 6 + hSzacunku + If(hUwagi > 0, 6 + hUwagi, 0)
        Dim wMapy = w - 2
        Dim hPaska = UlozPasekMapy(_pasekObszaru, 1, 1, wMapy)
        Dim hMapki = Math.Max(68, h - hPaska - wysDolu - 10)
        Pozycja(_mapaObszaru, 1, hPaska + 1, wMapy, hMapki)
        Dim top = hPaska + hMapki + 8
        Pozycja(_kartaZasieguZapisu, 0, top, w, hKartyZasiegu)
        top += hKartyZasiegu + 6

        Pozycja(grpSzacunki, 0, top, w, hSzacunku)
        lblSzacunekRozmiar.AutoSize = False
        lblSzacunekCzas.AutoSize = False
        Pozycja(lblSzacunekRozmiar, 12, 19, (w - 30) \ 2, 24)
        Pozycja(lblSzacunekCzas, 18 + (w - 30) \ 2, 19, (w - 30) \ 2, 24)
        Pozycja(lblSzacunekSegmenty, 12, 44, w - 24, 19)
        Pozycja(lblSzacunekKomunikat, 12, 64, w - 24, hKomunikatu)
        top += hSzacunku

        If _uwagiPokrycia(2).Visible Then
            top += 6
            Pozycja(_uwagiPokrycia(2), 0, top, w, hUwagi)
            top += hUwagi
        End If
        Return top
    End Function

    Private Function UlozPasekMapy(pasek As FlowLayoutPanel, x As Integer, y As Integer, w As Integer) As Integer
        pasek.SuspendLayout()
        Try
            For Each c As Control In pasek.Controls
                If c Is _btnZaznaczObszar AndAlso _biezacyKrok <> 2 Then Continue For
                c.AutoSize = False
                c.Margin = New Padding(Px(2))
                Dim szerokosc = Math.Max(Px(26), TextRenderer.MeasureText(c.Text, c.Font).Width + Px(10))
                If c Is lblZoomStyl Then szerokosc = Px(42)
                c.Size = New Size(szerokosc, Px(25))
            Next
            Pozycja(pasek, x, y, w, 200)
        Finally
            pasek.ResumeLayout()
        End Try
        pasek.PerformLayout()
        Dim maxBottom = Px(29)
        For Each c As Control In pasek.Controls
            If Not c.Visible Then Continue For
            If c Is _btnZaznaczObszar AndAlso _biezacyKrok <> 2 Then Continue For
            maxBottom = Math.Max(maxBottom, c.Bottom + c.Margin.Bottom)
        Next
        Dim wysokosc = Math.Max(29, LogicznePx(maxBottom))
        Pozycja(pasek, x, y, w, wysokosc)
        Return wysokosc
    End Function

    Private Sub UlozPostep(szer As Integer)
        Dim w = Math.Min(szer - 48, 700)
        Dim x = (szer - w) \ 2
        Dim scroll = pnlKrok5.AutoScrollPosition
        pnlKrok5.SuspendLayout()
        pnlKrok5.AutoScrollPosition = Point.Empty
        Try
            Dim yPostep = 16
            Pozycja(lblStanPostepu, x, yPostep, w, 24)
            yPostep += 28
            Dim hSzczegolyPostepu = Math.Max(34, WysokoscTekstu(lblSzczegolyPostepu, w))
            Pozycja(lblSzczegolyPostepu, x, yPostep, w, hSzczegolyPostepu)
            yPostep += hSzczegolyPostepu + 6
            Pozycja(pbPostep, x, yPostep, w, 18)
            yPostep += 26
            Pozycja(btnPrzerwij, x, yPostep, 82, 28)
            Dim wPonow = CInt(Math.Ceiling(btnPonow.GetPreferredSize(Size.Empty).Width * 96.0 / DeviceDpi)) + 12
            Pozycja(btnPonow, x + If(btnPrzerwij.Visible, 88, 0), yPostep, Math.Max(132, wPonow), 28)
            yPostep += 34
            Pozycja(chkAutoUzupelnianie, x, yPostep, w, 22)
            yPostep += 28
            Dim hBledu = If(lblPrzyczynaBledu.Visible, Math.Max(22, WysokoscTekstu(lblPrzyczynaBledu, w)), 0)
            Pozycja(lblPrzyczynaBledu, x, yPostep, w, hBledu)
            If lblPrzyczynaBledu.Visible Then yPostep += hBledu + 8
            Dim ySukces = 7
            Dim padSukces = 14
            Dim wSukcesTresc = Math.Max(80, w - 2 * padSukces)
            Pozycja(lblSukcesTytul, padSukces, ySukces, wSukcesTresc, 24)
            ySukces += 37
            Dim hSukcesPlik = Math.Max(36, WysokoscTekstu(lblSukcesPlik, wSukcesTresc))
            Pozycja(lblSukcesPlik, padSukces, ySukces, wSukcesTresc, hSukcesPlik)
            ySukces += hSukcesPlik + 6
            Dim hWskazowka = If(lblSukcesWskazowka.Visible, Math.Max(20, WysokoscTekstu(lblSukcesWskazowka, wSukcesTresc)), 0)
            Pozycja(lblSukcesWskazowka, padSukces, ySukces, wSukcesTresc, hWskazowka)
            If hWskazowka > 0 Then ySukces += hWskazowka + 6
            Dim hUwagaSukces = If(lblSukcesUwaga.Visible, Math.Max(20, WysokoscTekstu(lblSukcesUwaga, wSukcesTresc)), 0)
            Pozycja(lblSukcesUwaga, padSukces, ySukces, wSukcesTresc, hUwagaSukces)
            If hUwagaSukces > 0 Then ySukces += hUwagaSukces + 8
            Pozycja(btnPokazWFolderze, padSukces, ySukces, 128, 28)
            Pozycja(btnOtworzMape, padSukces + 134, ySukces, 106, 28)
            Pozycja(btnWyslijNaTelefon, padSukces + If(btnOtworzMape.Visible, 246, 134), ySukces, 134, 28)
            ySukces += 34
            Pozycja(btnZaladujDoProgramu, padSukces, ySukces, 215, 28)
            Pozycja(btnNowaMapa, padSukces + 221, ySukces, 143, 28)
            Pozycja(pnlSukces, x, yPostep, w, ySukces + 40)
        Finally
            pnlKrok5.ResumeLayout()
            pnlKrok5.AutoScrollPosition = New Point(-scroll.X, -scroll.Y)
        End Try
    End Sub

    Private Sub OdswiezPodgladBiezacegoKroku()
        If IsDisposed Then Return
        Select Case _biezacyKrok
            Case 2, 4
                AktualizujPodgladObszaru()
            Case 3
                OdswiezPodgladStyluAsync()
        End Select
    End Sub

    Private Sub WybierzWidokStylu(caly As Boolean)
        _calyObszarStylu = caly
        _wlasnyPunktStylu = Nothing
        _indeksZoomuStylu = IndeksZoomu1do1
        _deltaPrzeciaganiaStylu = Point.Empty
        _bazaPrzeciaganiaStylu = Point.Empty
        UlozKreator()
        OdswiezPodgladStyluAsync()
    End Sub

    Private Sub ZmienSzczegolowoscKreatora(sender As Object, e As EventArgs)
        If _cboSzczegolowosc.SelectedIndex = 3 Then
            _trybZaawansowany = True
            UstawWidocznoscZaawansowanych()
            _leweKolumny(pnlKrok4).ScrollControlIntoView(grpZaawansowane)
            numRozmiarPiksela.Focus()
            Return
        End If
        If _cboSzczegolowosc.SelectedIndex >= 0 Then UstawPiksel(PikselSzczegolowosci(_cboSzczegolowosc.SelectedIndex))
    End Sub

    ''' <summary>
    ''' Rozmiar piksela z okna głównego w metrach. W sesji WGS84 okno podaje piksel w stopniach - dawniej kreator
    ''' traktował go jak metry i przycinał do 0,1 m (MT-073).
    ''' </summary>
    Private Function PikselOknaWMetrach(piksel As Double) As Double
        If piksel <= 0 OrElse _form1 Is Nothing OrElse Not Ustawienia.Uklad.Geograficzny Then Return piksel
        Dim srodek As New PunktGeo(_form1.mapa.Position.Lat, _form1.mapa.Position.Lng)
        Return Ustawienia.Uklad.PrzeliczRozmiarPiksela(UkladWspolrzednych.PL1992, piksel, srodek)
    End Function

    Private Function PikselSzczegolowosci(indeks As Integer) As Double
        Dim siatkaOkna = If(_styl.CzyWlasnyZestaw AndAlso _form1 IsNot Nothing, _form1.BiezacaSiatka(), Nothing)
        Dim piksel = _styl.PikselDomyslny(If(siatkaOkna Is Nothing, 0, PikselOknaWMetrach(siatkaOkna.RozmiarPiksela)))
        Return CDbl(Math.Round(Math.Clamp(piksel * {2.0, 1.0, 0.5}(indeks), CDbl(numRozmiarPiksela.Minimum),
                                          CDbl(numRozmiarPiksela.Maximum)), numRozmiarPiksela.DecimalPlaces))
    End Function

    Private Function CzyPoprawnaNazwaPlikuZapisu() As Boolean
        Dim nazwa = _txtNazwaPliku.Text.Trim()
        Return nazwa.Length > 0 AndAlso nazwa.IndexOfAny(IO.Path.GetInvalidFileNameChars()) < 0
    End Function

    Private Sub UstawEtykieteFolderuZapisu(pelnyFolder As String)
        Dim krotkiFolder = IO.Path.GetFileName(IO.Path.TrimEndingDirectorySeparator(pelnyFolder))
        If String.IsNullOrEmpty(krotkiFolder) Then krotkiFolder = pelnyFolder
        _lblFolderZapisu.Text = "Folder: " & krotkiFolder
        _podpowiedzi.SetToolTip(_lblFolderZapisu, pelnyFolder)
    End Sub

    Private Sub ZmienNazwePliku(sender As Object, e As EventArgs)
        If _odswiezamNazwePliku Then Return
        _sciezkaZmienionaPrzezUzytkownika = True
        Dim nazwa = _txtNazwaPliku.Text.Trim()
        Dim folder = If(String.IsNullOrEmpty(_folderPliku), FolderDownload, _folderPliku)
        If nazwa.Length = 0 Then
            _odswiezamNazwePliku = True
            Try
                txtSciezkaDocelowa.Text = ""
            Finally
                _odswiezamNazwePliku = False
            End Try
            _lblFolderZapisu.Text = "Podaj nazwę pliku."
            btnGeneruj.Enabled = False
            Return
        End If
        If nazwa.IndexOfAny(IO.Path.GetInvalidFileNameChars()) >= 0 Then
            _lblFolderZapisu.Text = "Nazwa pliku zawiera niedozwolony znak."
            btnGeneruj.Enabled = False
            Return
        End If
        _odswiezamNazwePliku = True
        Try
            txtSciezkaDocelowa.Text = IO.Path.Combine(folder, nazwa)
        Finally
            _odswiezamNazwePliku = False
        End Try
        UstawEtykieteFolderuZapisu(folder)
        _podpowiedzi.SetToolTip(_txtNazwaPliku, nazwa)
        btnGeneruj.Enabled = _moznaGenerowacBezSciezki
    End Sub

    Private Sub ZatwierdzNazwePlikuPoOpuszczeniu(sender As Object, e As EventArgs)
        If _odswiezamNazwePliku OrElse CzyTrybAtlasu() Then Return
        If Not CzyPoprawnaNazwaPlikuZapisu() Then Return
        Dim sciezka = txtSciezkaDocelowa.Text.Trim()
        If sciezka.Length = 0 Then Return
        Dim dopasowana = PodsumowanieKreatora.DopasujRozszerzenieSciezki(sciezka, RozszerzenieDlaWyboru())
        If Not String.Equals(sciezka, dopasowana, StringComparison.Ordinal) Then
            _odswiezamNazwePliku = True
            Try
                txtSciezkaDocelowa.Text = dopasowana
            Finally
                _odswiezamNazwePliku = False
            End Try
        End If
        OdswiezPolaSciezki(ignorujFokus:=True)
    End Sub

    Private Sub OdswiezPolaSciezki(Optional ignorujFokus As Boolean = False)
        If _lblFolderZapisu Is Nothing Then Return
        Dim sciezka = txtSciezkaDocelowa.Text.Trim()
        Dim folder = IO.Path.GetDirectoryName(sciezka)
        If Not String.IsNullOrEmpty(folder) Then _folderPliku = folder
        Dim pelnyFolder = If(String.IsNullOrEmpty(_folderPliku), FolderDownload, _folderPliku)
        UstawEtykieteFolderuZapisu(pelnyFolder)
        _podpowiedzi.SetToolTip(_txtNazwaPliku, IO.Path.GetFileName(sciezka))
        If _odswiezamNazwePliku OrElse (_txtNazwaPliku.Focused AndAlso Not ignorujFokus) Then Return
        _odswiezamNazwePliku = True
        Try
            _txtNazwaPliku.Text = IO.Path.GetFileName(sciezka)
        Finally
            _odswiezamNazwePliku = False
        End Try
    End Sub

    Private Sub ZapiszMiniatureStylu()
        If _bazaPodgladuStylu Is Nothing OrElse _styl.Szablon Is Nothing Then Return
        Dim id = _styl.Szablon.Id
        Dim miniatura As New Bitmap(90, 60)
        Using g = Graphics.FromImage(miniatura)
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
            Dim h = _bazaPodgladuStylu.Height * 2 \ 3
            Dim probka As New Rectangle(0, (_bazaPodgladuStylu.Height - h) \ 2, _bazaPodgladuStylu.Width, h)
            g.DrawImage(_bazaPodgladuStylu, New Rectangle(0, 0, miniatura.Width, miniatura.Height), probka, GraphicsUnit.Pixel)
        End Using
        Dim stara As Bitmap = Nothing
        If _miniaturyStylow.TryGetValue(id, stara) Then stara.Dispose()
        _miniaturyStylow(id) = miniatura
        lstSzablony.Invalidate()
    End Sub

    Private Sub WyczyscMiniaturyStylow()
        For Each miniatura In _miniaturyStylow.Values
            miniatura.Dispose()
        Next
        _miniaturyStylow.Clear()
    End Sub

    Private Sub OdswiezKontrolkiZapisu()
        If _cboSzczegolowosc Is Nothing Then Return
        _cboSzczegolowosc.Enabled = numRozmiarPiksela.Enabled
        Dim piksel = CDbl(numRozmiarPiksela.Value)
        Dim indeks = {1, 0, 2}.FirstOrDefault(Function(i) Math.Abs(PikselSzczegolowosci(i) - piksel) < 0.0001, 3)
        _cboSzczegolowosc.SelectedIndex = If(numRozmiarPiksela.Enabled, indeks, 3)
        Dim skala = If(PodsumowanieKreatora.CzyPokazacSkaleWydruku(_wybranyCel, CzyTrybAtlasu()),
                       " · " & PodsumowanieKreatora.OpisSkaliWydruku(piksel), "")
        _lblSzczegolowosc.Text = If(numRozmiarPiksela.Enabled,
                                    $"{piksel:0.##} m/px" & skala,
                                    "Własny plan skal")
        Dim uklad = If(_wybranyCel = CelMapy.ProjektCad, PobierzWybranyUklad(), UkladWspolrzednych.PL1992)
        Dim zasiegKarty = If(_wybranyCel = CelMapy.ProjektCad AndAlso _wybranyZasieg.Poprawny,
                             ZasiegArkuszaCad(uklad, piksel), _wybranyZasieg)
        Dim wgs = ObszarKreatora.FormatujWspolrzedneSkrot(zasiegKarty, uklad, dwaWiersze:=True)
        Dim wymiary = ObszarKreatora.FormatujWymiary(zasiegKarty) & If(_wybranyCel = CelMapy.ProjektCad, " · " & uklad.Nazwa, "")
        _kartaZasieguZapisu.Text = NazwaAktywnegoObszaru() & vbCrLf & wymiary &
                                   If(wgs <> "", vbCrLf & wgs, "")
        grpSzacunki.Text = If(_styl.Szablon IsNot Nothing, "Szacunek operacji · " & _styl.Szablon.Nazwa, "Szacunek operacji")
        If Not CzyTrybAtlasu() AndAlso (String.IsNullOrWhiteSpace(txtSciezkaDocelowa.Text) OrElse
           _txtNazwaPliku.Text.IndexOfAny(IO.Path.GetInvalidFileNameChars()) >= 0) Then btnGeneruj.Enabled = False
        If Not _zmianaKroku Then UlozKreator()
    End Sub

End Class

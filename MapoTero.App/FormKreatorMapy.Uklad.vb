'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'Licencja GPL-3.0-or-later.

Imports System.Drawing
Imports MapoTero.Core

Partial Public Class FormKreatorMapy
    Private Shared ReadOnly ZielenKreatora As Color = Color.FromArgb(28, 94, 71)
    Private Shared ReadOnly TloWyboruKreatora As Color = Color.FromArgb(227, 243, 234)
    Private Shared ReadOnly TloKreatora As Color = Color.FromArgb(248, 249, 247)
    Private ReadOnly _przyciskiKrokow As New List(Of Button)
    Private ReadOnly _miniaturyStylow As New Dictionary(Of String, Bitmap)(StringComparer.OrdinalIgnoreCase)
    Private _prawaKolumna As Panel
    Private _pasekStylu As FlowLayoutPanel
    Private _pasekObszaru As FlowLayoutPanel
    Private _pasekTrybowObszaru As FlowLayoutPanel
    Private _panelTrybowObszaru As Panel
    Private _kartaObszaru As Label
    Private _kartaZasieguZapisu As Label
    Private _lblFolderZapisu As Label
    Private _txtNazwaPliku As TextBox
    Private _odswiezamNazwePliku As Boolean
    Private _folderPliku As String
    Private _btnPotwierdzObszar As Button
    Private _btnObszarPrzykladowy As Button
    Private _btnDopasujGranice As Button
    Private _btnWyczyscSzukaj As Button
    Private _btnWidokCalegoObszaru As Button
    Private _btnWidokSzczegolow As Button
    Private _btnWyglad As Button
    Private _cboSzczegolowosc As ComboBox
    Private _trybZaawansowany As Boolean
    Private _rozwinietyWyglad As Boolean
    Private _calyObszarStylu As Boolean = True
    Private _gotowyUklad As Boolean
    Private _zmianaUkladu As Boolean
    Private ReadOnly _leweKolumny As New Dictionary(Of Panel, Panel)
    Private ReadOnly _timerRozmiaru As New System.Windows.Forms.Timer With {.Interval = 200}

    Private Function Px(logiczne As Integer) As Integer
        Return CInt(Math.Round(logiczne * DeviceDpi / 96.0))
    End Function

    Private Shared Sub Wstaw(parent As Control, ParamArray kontrolki() As Control)
        For Each kontrolka In kontrolki
            kontrolka.Dock = DockStyle.None
            kontrolka.Anchor = AnchorStyles.Top Or AnchorStyles.Left
            parent.Controls.Add(kontrolka)
        Next
    End Sub

    Private Shared Function Pasek(ParamArray kontrolki() As Control) As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel With {.WrapContents = False, .Padding = New Padding(0), .TabStop = False}
        Wstaw(panel, kontrolki)
        Return panel
    End Function

    Private Shared Function Przycisk(tekst As String, akcja As Action) As Button
        Dim b As New Button With {.Text = tekst, .AutoSize = True, .UseVisualStyleBackColor = True}
        AddHandler b.Click, Sub() akcja()
        Return b
    End Function

    Private Shared Function KartaZasiegu() As Label
        Return New Label With {.BackColor = TloWyboruKreatora, .ForeColor = ZielenKreatora, .Padding = New Padding(10, 6, 10, 6),
                               .TextAlign = ContentAlignment.MiddleLeft, .UseMnemonic = False}
    End Function

    Private Sub PrzygotujNowyUklad()
        SuspendLayout()
        FormBorderStyle = FormBorderStyle.Sizable
        MaximizeBox = True
        ClientSize = New Size(1140, 700)
        Text = "MapoTero — Szybki kreator mapy"
        BackColor = TloKreatora
        pnlNaglowek.BackColor = Color.White
        pnlStopka.BackColor = Color.White
        pnlKroki.BackColor = Color.White
        Wstaw(pnlNaglowek, pnlKroki)
        For i = 1 To _nazwyKrokow.Length
            Dim krok = i
            Dim b = Przycisk(_nazwyKrokow(i - 1), Sub()
                                                     If krok < _biezacyKrok AndAlso Not _trwaPraca Then UstawKrok(krok)
                                                 End Sub)
            b.Name = "btnKrok" & i
            b.AutoSize = False
            b.FlatStyle = FlatStyle.Flat
            b.FlatAppearance.BorderSize = 0
            pnlKroki.Controls.Add(b)
            _przyciskiKrokow.Add(b)
        Next
        Dim tytul As New Font(Font.FontFamily, 17, FontStyle.Bold)
        AddHandler Disposed, Sub() tytul.Dispose()
        lblTytulKroku.Font = tytul
        lblTytulKroku.AutoSize = False
        lblPodtytulKroku.AutoSize = False
        lblPodtytulKroku.AutoEllipsis = True

        For Each krok In {pnlKrok1, pnlKrok2, pnlKrok3, pnlKrok4}
            Dim lewa As New Panel With {.Name = "pnlUstawienia", .AutoScroll = True, .BackColor = TloKreatora, .Dock = DockStyle.Left}
            krok.Controls.Add(lewa)
            _leweKolumny.Add(krok, lewa)
        Next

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
        Wstaw(_leweKolumny(pnlKrok1), opcjeCelu.SelectMany(Function(p) New Control() {p.Item1, p.Item2}).ToArray())
        For Each para In opcjeCelu
            Dim radio = para.Item1
            radio.AutoSize = False
            radio.Appearance = Appearance.Button
            radio.FlatStyle = FlatStyle.Flat
            radio.FlatAppearance.BorderColor = Color.FromArgb(213, 220, 216)
            radio.FlatAppearance.CheckedBackColor = TloWyboruKreatora
            radio.TextAlign = ContentAlignment.MiddleLeft
            radio.Padding = New Padding(8, 0, 0, 0)
            radio.AccessibleDescription = para.Item2.Text
        Next

        rbObszarMiejscowosc.Text = "Szukaj"
        rbObszarMapa.Text = "Na mapie"
        rbObszarTrasa.Text = "Wczytaj trasę"
        For Each rb In {rbObszarMiejscowosc, rbObszarMapa, rbObszarTrasa}
            rb.Appearance = Appearance.Button
            rb.AutoSize = False
            rb.TextAlign = ContentAlignment.MiddleCenter
            rb.FlatStyle = FlatStyle.Flat
            rb.FlatAppearance.BorderColor = Color.FromArgb(213, 220, 216)
            rb.FlatAppearance.CheckedBackColor = TloWyboruKreatora
        Next
        _pasekTrybowObszaru = Pasek(rbObszarMiejscowosc, rbObszarMapa, rbObszarTrasa)
        _panelTrybowObszaru = New Panel
        Wstaw(_panelTrybowObszaru, pnlObszarMapa, pnlObszarMiejscowosc, pnlObszarTrasa)
        _btnPotwierdzObszar = Przycisk("Użyj obszaru z okna głównego", AddressOf PotwierdzObszarZMapy)
        _btnPotwierdzObszar.Name = "btnPotwierdzObszar"
        _btnObszarPrzykladowy = Przycisk("Użyj przykładowego obszaru", AddressOf WybierzPrzykladowyObszar)
        _btnObszarPrzykladowy.Name = "btnObszarPrzykladowy"
        _btnDopasujGranice = Przycisk("Zaznacz na podglądzie", AddressOf PrzelaczEdycjeGranic)
        _btnWyczyscSzukaj = Przycisk("Wyczyść", Sub() txtSzukajMiejsca.Clear())
        Wstaw(pnlObszarMiejscowosc, _btnWyczyscSzukaj)
        Wstaw(pnlObszarMapa, _btnPotwierdzObszar)
        lblStanPodgladuObszar.AutoEllipsis = True
        txtSzukajMiejsca.PlaceholderText = "Miejsce, adres, działka lub współrzędne"
        _kartaObszaru = KartaZasiegu()
        Wstaw(_leweKolumny(pnlKrok3), _pasekTrybowObszaru, _panelTrybowObszaru, _kartaObszaru,
              _btnDopasujGranice, _btnObszarPrzykladowy)
        lblStatusZaznaczenia.Visible = False

        _btnWyglad = Przycisk("Warstwy i wygląd", Sub()
                                                     _rozwinietyWyglad = Not _rozwinietyWyglad
                                                     UlozKreator()
                                                 End Sub)
        Wstaw(_leweKolumny(pnlKrok2), lstSzablony, btnZapiszStyl, btnUsunStyl, btnUdostepnijStyl,
              _btnWyglad, btnSkaleStylu, grpSzczegolySzablonu, _uwagiPokrycia(0))
        grpSzczegolySzablonu.Text = "Warstwy i wygląd"
        btnUdostepnijStyl.Text = "Import / eksport"
        grpSzczegolySzablonu.Controls.Remove(lblSkladnikiNaglowek)
        lblSkladnikiNaglowek.Dispose()

        _kartaZasieguZapisu = KartaZasiegu()
        _lblFolderZapisu = New Label With {.AutoEllipsis = True, .UseMnemonic = False}
        _txtNazwaPliku = New TextBox With {.Name = "txtNazwaPliku", .AccessibleName = "Nazwa pliku wynikowego"}
        AddHandler _txtNazwaPliku.TextChanged, AddressOf ZmienNazwePliku
        AddHandler _txtNazwaPliku.Leave, Sub() OdswiezPolaSciezki(ignorujFokus:=True)
        Wstaw(grpZapis, _txtNazwaPliku, _lblFolderZapisu)
        Wstaw(_leweKolumny(pnlKrok4), _kartaZasieguZapisu, grpZapis, grpWariant, grpSzczegolowosc,
              grpSzacunki, lnkZaawansowane, grpZaawansowane, _uwagiPokrycia(2))
        lnkZaawansowane.TabStop = True
        lnkZaawansowane.LinkColor = ZielenKreatora
        AddHandler lnkZaawansowane.LinkClicked, Sub()
                                                   _trybZaawansowany = Not _trybZaawansowany
                                                   UstawWidocznoscZaawansowanych()
                                               End Sub
        _cboSzczegolowosc = New ComboBox With {.Name = "cboSzczegolowosc", .AccessibleName = "Szczegółowość mapy",
                                               .DropDownStyle = ComboBoxStyle.DropDownList}
        _cboSzczegolowosc.Items.AddRange({"Mniejszy plik", "Zalecana", "Więcej szczegółów", "Własna"})
        AddHandler _cboSzczegolowosc.SelectionChangeCommitted, AddressOf ZmienSzczegolowoscKreatora
        Wstaw(grpSzczegolowosc, _cboSzczegolowosc)

        _btnWidokCalegoObszaru = Przycisk("Cały obszar", Sub() WybierzWidokStylu(True))
        _btnWidokSzczegolow = Przycisk("Zbliżenie", Sub() WybierzWidokStylu(False))
        _pasekStylu = Pasek(_btnWidokCalegoObszaru, _btnWidokSzczegolow, btnZoomMinusStyl, lblZoomStyl, btnZoomPlusStyl,
                           btnZoomResetStyl, btnOdswiezStyl, btnDuzyPodglad)
        _pasekStylu.WrapContents = True
        _pasekObszaru = Pasek(btnZoomMinusObszar, lblZoomObszar, btnZoomPlusObszar, btnZoomResetObszar)
        btnZoomResetObszar.Text = "Dopasuj"
        btnZoomResetStyl.Text = "Wyśrodkuj"
        _podpowiedzi.SetToolTip(btnZoomResetObszar, "Pokaż cały obszar.")
        _podpowiedzi.SetToolTip(btnZoomResetStyl, "Wróć na środek obszaru w bieżącym trybie podglądu.")
        _prawaKolumna = New Panel With {.Name = "pnlMapyKreatora", .BackColor = Color.White}
        Wstaw(_prawaKolumna, _pasekStylu, _pasekObszaru, picPodgladStylu, picPodgladObszaru,
              lblStanPodgladuStyl, lblStanPodgladuObszar, cboSkalaPodgladu, lblObszarWspolrzedne)
        Wstaw(pnlZawartosc, _prawaKolumna)
        _prawaKolumna.BringToFront()
        pnlKrok5.AutoScroll = True

        AddHandler SizeChanged, Sub()
                                    If Not _gotowyUklad OrElse WindowState = FormWindowState.Minimized Then Return
                                    UlozKreator()
                                    _timerRozmiaru.Stop()
                                    If Visible Then _timerRozmiaru.Start()
                                End Sub
        AddHandler _timerRozmiaru.Tick, Sub()
                                           _timerRozmiaru.Stop()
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

    Private Function KontrolkiCelu() As (RadioButton, Label)()
        Return {(rbCelTelefon, lblOpisCelTelefon), (rbCelGarmin, lblOpisCelGarmin),
                (rbCelWydruk, lblOpisCelWydruk), (rbCelCadGis, lblOpisCelCadGis), (rbCelCad, lblOpisCelCad)}
    End Function

    Private Sub Pozycja(c As Control, x As Integer, y As Integer, w As Integer, h As Integer)
        c.SetBounds(Px(x), Px(y), Px(Math.Max(1, w)), Px(Math.Max(1, h)))
    End Sub

    Private Sub UlozKreator()
        If Not _gotowyUklad OrElse _zmianaUkladu Then Return
        _zmianaUkladu = True
        SuspendLayout()
        Try
            Dim szer = CInt(ClientSize.Width * 96.0 / DeviceDpi)
            pnlNaglowek.Height = Px(112)
            pnlStopka.Height = Px(54)
            Pozycja(pnlKroki, 0, 0, szer, 35)
            For i = 0 To _przyciskiKrokow.Count - 1
                Dim b = _przyciskiKrokow(i)
                Dim n = i + 1
                Pozycja(b, szer * i \ 4, 0, szer * n \ 4 - szer * i \ 4, 35)
                b.Text = If(n < _biezacyKrok, "✓  ", $"{n}  ") & _nazwyKrokow(i)
                b.Enabled = n < _biezacyKrok AndAlso Not _trwaPraca
                b.UseVisualStyleBackColor = False
                b.BackColor = If(n = _biezacyKrok, TloWyboruKreatora, Color.White)
                b.ForeColor = If(n <= _biezacyKrok, ZielenKreatora, SystemColors.GrayText)
            Next
            Pozycja(lblTytulKroku, 18, 42, szer - 36, 35)
            Pozycja(lblPodtytulKroku, 18, 80, szer - 36, 22)
            Pozycja(btnPomoc, 14, 10, 79, 33)
            Pozycja(btnWstecz, 101, 10, 87, 33)
            Pozycja(btnAnuluj, szer - 104, 10, 90, 33)
            For Each b In {btnDalej, btnGeneruj}
                Pozycja(b, szer - 322, 10, 210, 33)
                If Not SystemInformation.HighContrast Then b.BackColor = ZielenKreatora
            Next

            If _biezacyKrok < 5 Then
                Dim panel = {pnlKrok1, pnlKrok3, pnlKrok2, pnlKrok4}(_biezacyKrok - 1)
                Dim lewa = _leweKolumny(panel)
                Dim szerLewej = Math.Min(480, Math.Max(330, CInt(szer * 0.43)))
                lewa.Width = Px(szerLewej)
                Dim w = szerLewej - 40
                Dim scroll = lewa.AutoScrollPosition
                lewa.SuspendLayout()
                lewa.AutoScrollPosition = Point.Empty
                Try
                    Select Case _biezacyKrok
                        Case 1 : UlozCele(w)
                        Case 2 : UlozObszar(w)
                        Case 3 : UlozStyl(w)
                        Case 4 : UlozZapis(w)
                    End Select
                Finally
                    lewa.ResumeLayout()
                    lewa.AutoScrollPosition = New Point(-scroll.X, -scroll.Y)
                End Try
                _prawaKolumna.SetBounds(Px(szerLewej), 0, Math.Max(1, ClientSize.Width - Px(szerLewej) - Px(12)),
                                        Math.Max(1, ClientSize.Height - pnlNaglowek.Height - pnlStopka.Height - Px(10)))
                UlozMapyKreatora()
            End If
        Finally
            ResumeLayout()
            _zmianaUkladu = False
        End Try
    End Sub

    Private Sub UlozCele(w As Integer)
        Dim y = 10
        For Each para In KontrolkiCelu()
            para.Item2.AutoSize = False
            Pozycja(para.Item1, 16, y, w, 37)
            Pozycja(para.Item2, 24, y + 39, w - 14, 33)
            y += 76
        Next
    End Sub

    Private Sub UlozObszar(w As Integer)
        For Each rb In {rbObszarMiejscowosc, rbObszarMapa, rbObszarTrasa}
            rb.Size = New Size(Px((w - 20) \ 3), Px(32))
        Next
        Pozycja(_pasekTrybowObszaru, 16, 10, w, 40)
        pnlObszarMapa.Visible = rbObszarMapa.Checked
        pnlObszarMiejscowosc.Visible = rbObszarMiejscowosc.Checked
        pnlObszarTrasa.Visible = rbObszarTrasa.Checked
        Dim h = If(rbObszarMiejscowosc.Checked, 218, If(rbObszarTrasa.Checked, 126, If(_obszarDoPotwierdzenia, 82, 44)))
        Pozycja(_panelTrybowObszaru, 16, 62, w, h)
        For Each p In {pnlObszarMapa, pnlObszarMiejscowosc, pnlObszarTrasa}
            Pozycja(p, 0, 0, w, h)
        Next
        Pozycja(txtSzukajMiejsca, 0, 1, w - 150, 26)
        Pozycja(_btnWyczyscSzukaj, w - 146, 0, 74, 28)
        Pozycja(btnSzukajMiejsca, w - 68, 0, 68, 28)
        Pozycja(lstWynikiMiejscowosci, 0, 38, w, 103)
        Pozycja(lblPromien, 0, 146, 58, 22)
        Pozycja(cboPromien, 64, 143, 115, 25)
        Pozycja(lblWynikMiejscowosci, 0, 176, w, 42)
        Pozycja(btnZaznaczNaMapie, 0, 0, w, 33)
        Pozycja(_btnPotwierdzObszar, 0, 42, w, 33)
        Pozycja(btnWybierzTrase, 0, 0, w - 85, 33)
        Pozycja(btnProfilTrasy, w - 78, 0, 78, 33)
        Pozycja(lblKorytarzOpis, 0, 48, 165, 23)
        Pozycja(numKorytarz, 174, 44, 78, 26)
        Pozycja(lblStatusTrasy, 0, 78, w, 46)
        Pozycja(_kartaObszaru, 16, 65 + h, w, 66)
        Pozycja(_btnDopasujGranice, 16, 139 + h, w, 34)
        Pozycja(_btnObszarPrzykladowy, 16, 183 + h, w, 32)
    End Sub

    Private Sub UlozStyl(w As Integer)
        Dim h = If(_rozwinietyWyglad, 192, 255)
        Pozycja(lstSzablony, 16, 10, w, h)
        lstSzablony.ItemHeight = Px(50)
        Pozycja(btnZapiszStyl, 16, h + 18, 100, 31)
        Pozycja(btnUsunStyl, 121, h + 18, 65, 31)
        Pozycja(btnUdostepnijStyl, 192, h + 18, w - 176, 31)
        Pozycja(_btnWyglad, 16, h + 61, w - 125, 32)
        Pozycja(btnSkaleStylu, 16 + w - 119, h + 61, 119, 32)
        _btnWyglad.Text = If(_rozwinietyWyglad, "−  Warstwy i wygląd", "+  Warstwy i wygląd")
        grpSzczegolySzablonu.Visible = _rozwinietyWyglad
        Pozycja(grpSzczegolySzablonu, 16, h + 101, w, 185)
        For Each c In {lblNazwaSzablonu, lblOpisSzablonu, lblSkladnikiSzablonu}
            c.Width = Px(w - 23)
        Next
        Pozycja(tbCieniowanie, 135, 94, w - 188, 24)
        Pozycja(tbRegulacja2, 135, 118, w - 188, 24)
        Pozycja(lblCieniowanieWartosc, w - 45, 97, 42, 19)
        Pozycja(lblRegulacjaWartosc2, w - 45, 121, 42, 19)
        For i = 0 To _polaGrup.Count - 1
            Pozycja(_polaGrup(i), 12 + i Mod 2 * (w - 24) \ 2, 141 + i \ 2 * 24, (w - 24) \ 2, 22)
        Next
        Pozycja(btnDostosujWarstwy, 12, 152 + 24 * ((_polaGrup.Count + 1) \ 2), 130, 28)
        grpSzczegolySzablonu.Height = btnDostosujWarstwy.Bottom + Px(8)
        Pozycja(_uwagiPokrycia(0), 16, If(_rozwinietyWyglad, CInt(grpSzczegolySzablonu.Bottom * 96.0 / DeviceDpi) + 8, h + 104), w, 92)
    End Sub

    Private Sub UlozZapis(w As Integer)
        Dim atlas = CzyTrybAtlasu()
        Dim formatRastra = (_wybranyCel = CelMapy.WydrukKomputer OrElse _wybranyCel = CelMapy.ProjektCad) AndAlso Not atlas
        Pozycja(_kartaZasieguZapisu, 16, 8, w, 51)
        Dim hPliku = If(atlas, 96, If(formatRastra, 135, 106))
        Pozycja(grpZapis, 16, 66, w, hPliku)
        For Each c In {cboFormatWydruku, cboFormatRastraCad}
            Pozycja(c, 69, 18, w - 83, 24)
        Next
        Dim y = If(formatRastra, 52, 22)
        _txtNazwaPliku.Visible = Not atlas
        txtSciezkaDocelowa.Visible = False
        Pozycja(_txtNazwaPliku, 12, y, w - 103, 25)
        Pozycja(btnPrzegladajDocelowy, w - 83, y - 1, 71, 27)
        Pozycja(_lblFolderZapisu, 12, y + 29, w - 24, 20)
        _lblFolderZapisu.Visible = Not atlas
        Pozycja(lblFormatInfo, 12, If(atlas, 62, y + 51), w - 24, 25)
        Dim top = 72 + hPliku
        Pozycja(grpWariant, 16, top, w, 74)
        For Each rb In {rbWariantPojedynczy, rbWariantWielopoziomowy, rbWariantAtlas}
            rb.Width = Px(w - 30)
            _podpowiedzi.SetToolTip(rb, rb.Text)
        Next
        top += 80
        Dim hSzczegolowosci = If(chkOrtofotomapa.Visible, 128, If(chkWieloskalowa.Visible, 103, 80))
        If lnkPikselZalecany.Visible Then hSzczegolowosci += 26
        Pozycja(grpSzczegolowosc, 16, top, w, hSzczegolowosci)
        Pozycja(_cboSzczegolowosc, 12, 20, w - 24, 25)
        Pozycja(lblRozmiarPiksela, 12, 52, 111, 22)
        Pozycja(numRozmiarPiksela, 127, 48, 72, 25)
        Pozycja(lblPikselJednostka, 202, 52, w - 210, 21)
        Pozycja(lnkPikselZalecany, 12, 75, w - 24, 25)
        Dim ySkal = If(lnkPikselZalecany.Visible, 103, 77)
        Pozycja(chkWieloskalowa, 12, ySkal, w - 24, 22)
        Pozycja(chkOrtofotomapa, 12, ySkal + 24, w - 24, 22)
        top += hSzczegolowosci + 6
        Pozycja(grpSzacunki, 16, top, w, 116)
        Pozycja(lblSzacunekSegmenty, 12, 19, w - 24, 19)
        Pozycja(lblSzacunekRozmiar, 12, 40, w - 24, 19)
        Pozycja(lblSzacunekCzas, 12, 60, w - 24, 19)
        Pozycja(lblSzacunekKomunikat, 12, 81, w - 24, 33)
        top += 122
        Pozycja(lnkZaawansowane, 16, top, w, 31)
        Pozycja(grpZaawansowane, 16, top + 35, w, 273)
        Pozycja(chkKorektaObrazu, 12, 18, 125, 22)
        Pozycja(btnDostosujKorekte, 140, 17, 132, 26)
        Pozycja(lblProfilKorekty, 12, 46, w - 24, 18)
        Pozycja(chkWlasnyZoom, 12, 69, w - 24, 20)
        lblZoomMin.Text = "Od"
        lblZoomMax.Text = "Do"
        Pozycja(lblZoomMin, 12, 96, 28, 21)
        Pozycja(numZoomMin, 43, 92, 58, 24)
        Pozycja(lblZoomMax, 112, 96, 28, 21)
        Pozycja(numZoomMax, 143, 92, 58, 24)
        Pozycja(lblDrawOrder, 12, 129, 190, 22)
        Pozycja(numDrawOrder, 204, 125, 54, 24)
        Pozycja(chkPodzialTomow, 12, 154, w - 24, 22)
        Pozycja(lblUkladCad, 12, 127, w - 24, 20)
        Pozycja(cboUkladCad, 12, 148, w - 24, 25)
        Pozycja(lblCadInfo, 12, 177, w - 24, 31)
        Pozycja(btnOtworzWieloskalowy, 12, 122, w - 24, 28)
        Pozycja(lblWieloskalowyOpis, 12, 154, w - 24, 47)
        Pozycja(btnUstawieniaSkal, 12, 214, w - 24, 28)
        Pozycja(_uwagiPokrycia(2), 16, top + If(_trybZaawansowany, 315, 38), w, 91)
    End Sub

    Private Sub UlozMapyKreatora()
        Dim styl = _biezacyKrok = 3
        _prawaKolumna.Visible = _biezacyKrok <= 4
        For Each c In {DirectCast(_pasekStylu, Control), lblStanPodgladuStyl, picPodgladStylu}
            c.Visible = styl
        Next
        For Each c In {DirectCast(_pasekObszaru, Control), lblStanPodgladuObszar, picPodgladObszaru}
            c.Visible = Not styl
        Next
        lblObszarWspolrzedne.Visible = _biezacyKrok = 2 AndAlso _wybranyZasieg.Poprawny
        cboSkalaPodgladu.Visible = styl AndAlso cboSkalaPodgladu.Items.Count > 1
        Dim w = CInt(_prawaKolumna.Width * 96.0 / DeviceDpi) - 14
        Dim h = CInt(_prawaKolumna.Height * 96.0 / DeviceDpi)
        Dim hStopki = If(lblObszarWspolrzedne.Visible, 65, 28)
        Dim hPaska = If(styl AndAlso w < 420, 67, 37)
        Pozycja(_pasekStylu, 7, 3, w, hPaska)
        Pozycja(_pasekObszaru, 7, 3, w, 37)
        For Each b In {btnZoomMinusStyl, btnZoomPlusStyl, btnZoomMinusObszar, btnZoomPlusObszar}
            b.Size = New Size(Px(27), Px(27))
        Next
        For Each b In {btnZoomResetStyl, btnZoomResetObszar}
            b.Size = New Size(Px(76), Px(27))
        Next
        For Each c In {lblZoomStyl, lblZoomObszar}
            c.Size = New Size(Px(42), Px(27))
            c.TextAlign = ContentAlignment.MiddleCenter
        Next
        Pozycja(picPodgladStylu, 7, hPaska + 8, w, h - hPaska - 8 - hStopki)
        Pozycja(picPodgladObszaru, 7, 45, w, h - 45 - hStopki)
        Pozycja(lblStanPodgladuStyl, 7, h - 26, w - If(cboSkalaPodgladu.Visible, 132, 0), 24)
        Pozycja(cboSkalaPodgladu, w - 117, h - 29, 124, 22)
        Pozycja(lblStanPodgladuObszar, 7, h - hStopki + 4, w, 24)
        Pozycja(lblObszarWspolrzedne, 7, h - 38, w, 36)
        _btnWidokCalegoObszaru.Enabled = Not _calyObszarStylu
        _btnWidokSzczegolow.Enabled = _calyObszarStylu
    End Sub

    Private Sub OdswiezPodgladBiezacegoKroku()
        If IsDisposed Then Return
        Select Case _biezacyKrok
            Case 1, 2, 4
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
            numRozmiarPiksela.Focus()
            Return
        End If
        If _cboSzczegolowosc.SelectedIndex >= 0 Then UstawPiksel(PikselSzczegolowosci(_cboSzczegolowosc.SelectedIndex))
    End Sub

    Private Function PikselSzczegolowosci(indeks As Integer) As Double
        Dim siatkaOkna = If(_styl.CzyWlasnyZestaw AndAlso _form1 IsNot Nothing, _form1.BiezacaSiatka(), Nothing)
        Dim piksel = _styl.PikselDomyslny(If(siatkaOkna Is Nothing, 0, siatkaOkna.RozmiarPiksela))
        Return CDbl(Math.Round(Math.Clamp(piksel * {2.0, 1.0, 0.5}(indeks), CDbl(numRozmiarPiksela.Minimum),
                                          CDbl(numRozmiarPiksela.Maximum)), numRozmiarPiksela.DecimalPlaces))
    End Function

    Private Sub ZmienNazwePliku(sender As Object, e As EventArgs)
        If _odswiezamNazwePliku Then Return
        _sciezkaZmienionaPrzezUzytkownika = True
        Dim nazwa = _txtNazwaPliku.Text.Trim()
        If nazwa.IndexOfAny(IO.Path.GetInvalidFileNameChars()) >= 0 Then
            _lblFolderZapisu.Text = "Nazwa pliku zawiera niedozwolony znak."
            btnGeneruj.Enabled = False
            Return
        End If
        _odswiezamNazwePliku = True
        Try
            txtSciezkaDocelowa.Text = If(nazwa.Length = 0, "", IO.Path.Combine(If(String.IsNullOrEmpty(_folderPliku), FolderDownload, _folderPliku), nazwa))
        Finally
            _odswiezamNazwePliku = False
        End Try
        PrzygotujPodsumowanie()
    End Sub

    Private Sub OdswiezPolaSciezki(Optional ignorujFokus As Boolean = False)
        If _lblFolderZapisu Is Nothing Then Return
        Dim sciezka = txtSciezkaDocelowa.Text.Trim()
        Dim folder = IO.Path.GetDirectoryName(sciezka)
        If Not String.IsNullOrEmpty(folder) Then _folderPliku = folder
        _lblFolderZapisu.Text = "Folder: " & If(String.IsNullOrEmpty(_folderPliku), FolderDownload, _folderPliku)
        _podpowiedzi.SetToolTip(_lblFolderZapisu, _lblFolderZapisu.Text)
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
        _kartaZasieguZapisu.Text = NazwaAktywnegoObszaru() & vbCrLf & ObszarKreatora.FormatujWymiary(_wybranyZasieg)
        If Not CzyTrybAtlasu() AndAlso (String.IsNullOrWhiteSpace(txtSciezkaDocelowa.Text) OrElse
           _txtNazwaPliku.Text.IndexOfAny(IO.Path.GetInvalidFileNameChars()) >= 0) Then btnGeneruj.Enabled = False
        UlozKreator()
    End Sub

End Class

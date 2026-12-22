'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MapoTero.Core

Partial Friend NotInheritable Class FormBibliotekaMap

    ' Współdzielony pasek filtrów (Biblioteka + Mapa zasięgów)
    Private ReadOnly _panelFiltrowWspolny As New Panel() With {.Dock = DockStyle.Top, .AutoSize = True}
    Private ReadOnly _txtSzukaj As New TextBox() With {.Width = 240, .PlaceholderText = "Szukaj nazwy lub warstwy…"}
    Private ReadOnly _btnOdswiezBiblioteke As New Button() With {.Text = "Odśwież bibliotekę", .AutoSize = True}
    Private ReadOnly _btnFoldery As New Button() With {.Text = "Foldery…", .AutoSize = True}

    Private ReadOnly _rbRodzajWszystkie As New RadioButton() With {.Text = "Wszystkie", .Appearance = Appearance.Button, .AutoSize = True, .Checked = True, .Margin = New Padding(0, 0, 2, 0)}
    Private ReadOnly _rbRodzajMapy As New RadioButton() With {.Text = "Gotowe mapy", .Appearance = Appearance.Button, .AutoSize = True, .Margin = New Padding(0, 0, 2, 0)}
    Private ReadOnly _rbRodzajSesje As New RadioButton() With {.Text = "Sesje", .Appearance = Appearance.Button, .AutoSize = True, .Margin = New Padding(0, 0, 8, 0)}
    Private ReadOnly _cmbFormat As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 140}
    Private ReadOnly _cmbPrzestrzen As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 175}
    Private ReadOnly _btnWiecejFiltrow As New Button() With {.Text = "Więcej filtrów ▾", .AutoSize = True}
    Private ReadOnly _btnWyczyscFiltry As New LinkLabel() With {.Text = "Wyczyść filtry", .AutoSize = True, .Margin = New Padding(8, 6, 4, 0), .Visible = False}
    Private _blokujFiltry As Boolean
    Private _idFolderowWFiltrze As New List(Of String)()

    ' Rozwijany wiersz filtrów
    Private ReadOnly _panelWiecejFiltrow As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(8, 0, 8, 6), .WrapContents = True, .Visible = False}
    Private ReadOnly _cmbLokalizacja As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 220}
    Private ReadOnly _cmbOkres As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 135}
    Private ReadOnly _chkTylkoDostepne As New CheckBox() With {.Text = "Tylko dostępne", .AutoSize = True, .Margin = New Padding(6, 5, 4, 0)}

    ' Pasek podsumowania
    Private ReadOnly _lblPodsumowanie As New Label() With {.AutoSize = True, .Margin = New Padding(4, 5, 8, 0)}
    Private ReadOnly _btnPrzelaczSzczegoly As New Button() With {.Text = "Szczegóły »", .AutoSize = True, .Dock = DockStyle.Right}

    ' Środek: SplitContainer
    Private ReadOnly _splitBiblioteka As New SplitContainer() With {.Dock = DockStyle.Fill, .Orientation = Orientation.Vertical, .FixedPanel = FixedPanel.Panel2}
    Private ReadOnly _lstMapy As New ListView() With {.View = View.Details, .FullRowSelect = True, .MultiSelect = False, .GridLines = True, .HideSelection = False, .Dock = DockStyle.Fill}
    Private ReadOnly _panelPustyStan As New Panel() With {.Dock = DockStyle.Fill, .Visible = False, .Padding = New Padding(24)}
    Private ReadOnly _lblPustyTytul As New Label() With {.AutoSize = True}
    Private ReadOnly _lblPustyOpis As New Label() With {.AutoSize = True, .MaximumSize = New Size(520, 0), .Padding = New Padding(0, 6, 0, 12)}
    Private ReadOnly _pasekPostepuPusty As New ProgressBar() With {.Width = 320, .Height = 16, .Style = ProgressBarStyle.Marquee, .MarqueeAnimationSpeed = 30, .Margin = New Padding(0, 0, 0, 12), .Visible = False}
    Private ReadOnly _btnPustyPrzerwij As New Button() With {.Text = "Przerwij indeksowanie", .AutoSize = True, .Visible = False}
    Private ReadOnly _btnPustyWyszukaj As New Button() With {.Text = "Wyszukaj moje mapy", .AutoSize = True}
    Private ReadOnly _btnPustyDodajFolder As New Button() With {.Text = "Dodaj folder…", .AutoSize = True}
    Private ReadOnly _btnPustyFoldery As New Button() With {.Text = "Foldery…", .AutoSize = True}
    Private ReadOnly _btnPustyWyczyscFiltry As New Button() With {.Text = "Wyczyść filtry", .AutoSize = True}

    ' Karta szczegółów (Panel2)
    Private ReadOnly _panelSzczegolyPrzewijany As New Panel() With {.Dock = DockStyle.Fill, .AutoScroll = True, .Padding = New Padding(8)}
    Private ReadOnly _ukladSzczegolow As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .FlowDirection = FlowDirection.TopDown, .WrapContents = False}
    Private ReadOnly _picMiniatura As New PictureBox() With {.Size = New Size(220, 180), .SizeMode = PictureBoxSizeMode.Zoom, .BorderStyle = BorderStyle.FixedSingle, .Visible = False, .Margin = New Padding(0, 0, 0, 8)}
    Private ReadOnly _lblSzczegolyTytul As New Label() With {.AutoSize = True, .MaximumSize = New Size(280, 0), .Margin = New Padding(0, 0, 0, 6)}
    Private ReadOnly _lblSzczegoly As New Label() With {.AutoSize = True, .MaximumSize = New Size(280, 0), .Margin = New Padding(0, 0, 0, 8)}
    Private ReadOnly _lblNaglowekPowiazan As New Label() With {.AutoSize = True, .MaximumSize = New Size(280, 0), .Margin = New Padding(0, 4, 0, 4), .Visible = False}
    Private ReadOnly _panelPowiazan As New FlowLayoutPanel() With {.AutoSize = True, .FlowDirection = FlowDirection.TopDown, .WrapContents = False, .Margin = New Padding(0), .Visible = False}

    ' Dolny pasek akcji
    Private ReadOnly _panelAkcjiDolny As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .MinimumSize = New Size(0, 42), .AutoSize = True, .Padding = New Padding(8, 6, 8, 6), .WrapContents = True}
    Private ReadOnly _btnOtworzSesje As New Button() With {.Text = "Otwórz sesję", .AutoSize = True, .Visible = False}
    Private ReadOnly _btnEksportuj As New Button() With {.Text = "Eksportuj…", .AutoSize = True, .Visible = False}
    Private ReadOnly _btnPodglad As New Button() With {.Text = "Podgląd MBTiles", .AutoSize = True, .Visible = False}
    Private ReadOnly _btnWyslijNaTelefon As New Button() With {.Text = "Wyślij na telefon…", .AutoSize = True, .Visible = False}
    Private ReadOnly _btnPokazFolder As New Button() With {.Text = "Pokaż folder", .AutoSize = True, .Visible = False}
    Private ReadOnly _btnPokazZasieg As New Button() With {.Text = "Pokaż zasięg", .AutoSize = True, .Visible = False}
    Private ReadOnly _btnPowiazZSesja As New Button() With {.Text = "Powiąż z sesją…", .AutoSize = True, .Visible = False}
    Private ReadOnly _btnZmienLokalizacje As New Button() With {.Text = "Zmień lokalizację…", .AutoSize = True, .Visible = False}
    Private ReadOnly _lblBrakWyboruAkcji As New Label() With {.Text = "Zaznacz sesję lub mapę na liście, aby wyświetlić dostępne akcje.", .AutoSize = True, .ForeColor = SystemColors.GrayText, .Margin = New Padding(4, 6, 4, 0)}

    ' Menu kontekstowe PPM
    Private ReadOnly _menuKontekstoweListy As New ContextMenuStrip()

    ' Stan sortowania
    Private _sortKolumna As KolumnaSortowaniaBiblioteki = KolumnaSortowaniaBiblioteki.Zmodyfikowano
    Private _sortRosnaco As Boolean = False

    Private Shared ReadOnly BazoweNaglowkiKolumn As String() = {"Nazwa", "Format", "Zmodyfikowano", "Rozmiar", "Stan"}

    Private Sub ZbudujPasekFiltrowWspolny()
        ' Wiersz 1
        Dim wiersz1 As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(8, 8, 8, 2), .WrapContents = True}
        AddHandler _txtSzukaj.TextChanged, Sub() ZastosujFiltry()
        AddHandler _btnOdswiezBiblioteke.Click, Async Sub()
                                                    If _ctsSkan IsNot Nothing Then
                                                        PrzerwijSkan()
                                                    Else
                                                        Await AnalizujAsync()
                                                    End If
                                                End Sub
        AddHandler _btnFoldery.Click, Sub() OtworzFoldery()
        wiersz1.Controls.AddRange({_txtSzukaj, _btnOdswiezBiblioteke, _btnFoldery})

        ' Wiersz 2 (główne filtry + szybki przełącznik rodzaju)
        Dim wiersz2 As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(8, 2, 8, 4), .WrapContents = True}
        Dim przelacznikRodzaju As New FlowLayoutPanel() With {.AutoSize = True, .WrapContents = False, .Margin = New Padding(0)}
        przelacznikRodzaju.Controls.AddRange({_rbRodzajWszystkie, _rbRodzajMapy, _rbRodzajSesje})
        Dim obsluzRodzaj = Sub(sender As Object, e As EventArgs)
                               Dim rb = TryCast(sender, RadioButton)
                               If rb IsNot Nothing AndAlso rb.Checked Then ZastosujFiltry()
                           End Sub
        AddHandler _rbRodzajWszystkie.CheckedChanged, obsluzRodzaj
        AddHandler _rbRodzajMapy.CheckedChanged, obsluzRodzaj
        AddHandler _rbRodzajSesje.CheckedChanged, obsluzRodzaj

        _cmbFormat.Items.AddRange({"Wszystkie formaty", "MBTiles", "GeoTIFF", "KMZ", "JNX", "PDF", "Sesja"})
        _cmbFormat.SelectedIndex = 0
        _cmbPrzestrzen.Items.AddRange({"Cały obszar", "W zaznaczonym obszarze", "W widoku mapy", "W punkcie środka"})
        _cmbPrzestrzen.SelectedIndex = If(_filtrObszaruPoczatkowy.HasValue, 1, 0)

        AddHandler _cmbFormat.SelectedIndexChanged, Sub() ZastosujFiltry()
        AddHandler _cmbPrzestrzen.SelectedIndexChanged, Sub() ZastosujFiltry()
        AddHandler _btnWiecejFiltrow.Click, Sub() PrzelaczWiecejFiltrow()
        AddHandler _btnWyczyscFiltry.Click, Sub() WyczyscFiltry()
        wiersz2.Controls.AddRange({przelacznikRodzaju, _cmbFormat, _cmbPrzestrzen, _btnWiecejFiltrow, _btnWyczyscFiltry})

        ' Rozwijany wiersz 2b
        _cmbOkres.Items.AddRange({"Wszystkie daty", "Ostatnie 7 dni", "Ostatnie 30 dni", "Ostatni rok"})
        _cmbOkres.SelectedIndex = 0
        AddHandler _cmbLokalizacja.SelectedIndexChanged, Sub() ZastosujFiltry()
        AddHandler _cmbOkres.SelectedIndexChanged, Sub() ZastosujFiltry()
        AddHandler _chkTylkoDostepne.CheckedChanged, Sub() ZastosujFiltry()
        _panelWiecejFiltrow.Controls.AddRange({_cmbLokalizacja, _cmbOkres, _chkTylkoDostepne})

        ' Kolejność dodawania dla poprawnego dokowania Top
        _panelFiltrowWspolny.Controls.Add(_panelWiecejFiltrow)
        _panelFiltrowWspolny.Controls.Add(wiersz2)
        _panelFiltrowWspolny.Controls.Add(wiersz1)
    End Sub

    Private Sub ZbudujZakladkeBiblioteka()
        Dim czcionkaPogrubiona = UtworzCzcionke(Me.Font.FontFamily, Me.Font.Size, FontStyle.Bold)
        _lblPustyTytul.Font = UtworzCzcionke(Me.Font.FontFamily, Me.Font.Size + 2.0F, FontStyle.Bold)
        _lblSzczegolyTytul.Font = UtworzCzcionke(Me.Font.FontFamily, Me.Font.Size + 1.0F, FontStyle.Bold)
        _lblNaglowekPowiazan.Font = czcionkaPogrubiona
        _btnOtworzSesje.Font = czcionkaPogrubiona
        _btnPodglad.Font = czcionkaPogrubiona
        _btnZmienLokalizacje.Font = czcionkaPogrubiona

        ' Pasek podsumowania
        Dim pasekPodsumowania As New Panel() With {.Dock = DockStyle.Top, .Height = 32, .Padding = New Padding(8, 2, 8, 2)}
        _lblPodsumowanie.Dock = DockStyle.Left
        _lblPodsumowanie.TextAlign = ContentAlignment.MiddleLeft
        AddHandler _btnPrzelaczSzczegoly.Click, Sub()
                                                    _splitBiblioteka.Panel2Collapsed = Not _splitBiblioteka.Panel2Collapsed
                                                    OdswiezPrzyciskSzczegolow()
                                                End Sub
        pasekPodsumowania.Controls.Add(_lblPodsumowanie)
        pasekPodsumowania.Controls.Add(_btnPrzelaczSzczegoly)

        ' Tabela listy
        _lstMapy.Columns.Add(BazoweNaglowkiKolumn(0), 300)
        _lstMapy.Columns.Add(BazoweNaglowkiKolumn(1), 95)
        _lstMapy.Columns.Add(BazoweNaglowkiKolumn(2), 115)
        _lstMapy.Columns.Add(BazoweNaglowkiKolumn(3), 90, HorizontalAlignment.Right)
        _lstMapy.Columns.Add(BazoweNaglowkiKolumn(4), 130)
        AktualizujNaglowkiSortowania()

        AddHandler _lstMapy.SelectedIndexChanged, Async Sub() Await OdswiezSzczegolyWybranejAsync()
        AddHandler _lstMapy.ColumnClick, AddressOf LstMapy_ColumnClick
        AddHandler _lstMapy.DoubleClick, AddressOf LstMapy_DoubleClick
        AddHandler _lstMapy.Resize, Sub() DopasujSzerokoscKolumnyNazwy()
        ZbudujMenuKontekstoweListy()
        _lstMapy.ContextMenuStrip = _menuKontekstoweListy

        ' Pusty stan
        AddHandler _btnPustyPrzerwij.Click, Sub() PrzerwijSkan()
        AddHandler _btnPustyWyszukaj.Click, Async Sub() Await AnalizujAsync()
        AddHandler _btnPustyDodajFolder.Click, Sub() DodajFolderSzybko()
        AddHandler _btnPustyFoldery.Click, Sub() OtworzFoldery()
        AddHandler _btnPustyWyczyscFiltry.Click, Sub() WyczyscFiltry()

        Dim ukladPustego As New FlowLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .AutoSize = True
        }
        Dim przyciskiPustego As New FlowLayoutPanel() With {.AutoSize = True, .WrapContents = True}
        przyciskiPustego.Controls.AddRange({_btnPustyPrzerwij, _btnPustyWyszukaj, _btnPustyDodajFolder, _btnPustyFoldery, _btnPustyWyczyscFiltry})
        ukladPustego.Controls.AddRange({_lblPustyTytul, _lblPustyOpis, _pasekPostepuPusty, przyciskiPustego})
        _panelPustyStan.Controls.Add(ukladPustego)

        ' Panel1MinSize/Panel2MinSize ustawiane dopiero po rozłożeniu okna (domyślna szerokość SplitContainer w konstruktorze to 150 px)
        _splitBiblioteka.Panel1.Controls.Add(_lstMapy)
        _splitBiblioteka.Panel1.Controls.Add(_panelPustyStan)

        ' Karta szczegółów (Panel2)
        _ukladSzczegolow.Controls.AddRange({_picMiniatura, _lblSzczegolyTytul, _lblSzczegoly, _lblNaglowekPowiazan, _panelPowiazan})
        _panelSzczegolyPrzewijany.Controls.Add(_ukladSzczegolow)
        AddHandler _panelSzczegolyPrzewijany.SizeChanged, Sub() DopasujSzerokoscKartySzczegolow()
        _splitBiblioteka.Panel2.Controls.Add(_panelSzczegolyPrzewijany)

        ' Stały dolny pasek akcji
        AddHandler _btnOtworzSesje.Click, Sub() OtworzSesjeWybranej()
        AddHandler _btnEksportuj.Click, Sub() EksportujWybrana()
        AddHandler _btnPodglad.Click, Sub() OtworzPodgladWybranej()
        AddHandler _btnWyslijNaTelefon.Click, Sub() WyslijWybranaNaTelefon()
        AddHandler _btnPokazFolder.Click, Sub() PokazFolderWybranej()
        AddHandler _btnPokazZasieg.Click, Sub() PokazZasiegWybranej()
        AddHandler _btnPowiazZSesja.Click, Sub() PowiazWybranaZSesja()
        AddHandler _btnZmienLokalizacje.Click, Async Sub() Await ZmienLokalizacjeWybranejAsync()
        _panelAkcjiDolny.Controls.AddRange({_btnOtworzSesje, _btnEksportuj, _btnPodglad, _btnWyslijNaTelefon,
                                           _btnPokazFolder, _btnPokazZasieg, _btnPowiazZSesja, _btnZmienLokalizacje,
                                           _lblBrakWyboruAkcji})

        ' Kolejność dodawania dla poprawnego dokowania WinForms (Fill na końcu/pierwszy wg z-order)
        _tabBiblioteka.Controls.Add(_splitBiblioteka)
        _tabBiblioteka.Controls.Add(pasekPodsumowania)
        _tabBiblioteka.Controls.Add(_panelAkcjiDolny)
    End Sub

    Private Sub ZastosujPoczatkowyUkladPaneluSzczegolow()
        If _zastosowanoPoczatkowyUklad Then Return
        Dim dostepne = _splitBiblioteka.Width - _splitBiblioteka.SplitterWidth
        If dostepne < 200 Then Return
        _zastosowanoPoczatkowyUklad = True

        Dim ust = Program.Ustawienia
        Dim progWaskiego = CInt(Math.Round(850.0 * Me.DeviceDpi / 96.0))
        Dim czyWaskieOkno = (Me.Width < progWaskiego)

        Dim zwiniete As Boolean
        If czyWaskieOkno Then
            zwiniete = True
        ElseIf ust IsNot Nothing AndAlso ust.BibliotekaSzczegolyZwiniete = 1 Then
            zwiniete = True
        Else
            zwiniete = False
        End If

        Dim min1 = Math.Min(320, Math.Max(80, dostepne \ 2 - 10))
        Dim min2 = Math.Min(240, Math.Max(80, dostepne \ 2 - 10))
        If dostepne > min1 + min2 Then
            Dim docelowaSzerSzczegolow = 310
            If ust IsNot Nothing AndAlso ust.BibliotekaSzerokoscSzczegolow >= min2 Then
                docelowaSzerSzczegolow = ust.BibliotekaSzerokoscSzczegolow
            End If
            Dim dystans = Math.Max(min1, Math.Min(dostepne - min2, dostepne - docelowaSzerSzczegolow))
            _splitBiblioteka.Panel2Collapsed = False
            _splitBiblioteka.Panel1MinSize = 25
            _splitBiblioteka.Panel2MinSize = 25
            _splitBiblioteka.SplitterDistance = dystans
            _splitBiblioteka.Panel1MinSize = min1
            _splitBiblioteka.Panel2MinSize = min2
        End If

        _splitBiblioteka.Panel2Collapsed = zwiniete

        OdswiezPrzyciskSzczegolow()
        DopasujSzerokoscKolumnyNazwy()
        DopasujSzerokoscKartySzczegolow()
    End Sub

    Private Sub OdswiezPrzyciskSzczegolow()
        _btnPrzelaczSzczegoly.Text = If(_splitBiblioteka.Panel2Collapsed, "« Szczegóły", "Szczegóły »")
    End Sub

    Private Sub PrzelaczWiecejFiltrow()
        _panelWiecejFiltrow.Visible = Not _panelWiecejFiltrow.Visible
        _btnWiecejFiltrow.Text = If(_panelWiecejFiltrow.Visible, "Więcej filtrów ▴", "Więcej filtrów ▾")
    End Sub

    Private Sub DopasujSzerokoscKolumnyNazwy()
        If _lstMapy.Columns.Count < 5 OrElse _lstMapy.ClientSize.Width <= 0 Then Return
        Dim zajete = _lstMapy.Columns(1).Width + _lstMapy.Columns(2).Width + _lstMapy.Columns(3).Width + _lstMapy.Columns(4).Width
        _lstMapy.Columns(0).Width = Math.Max(180, _lstMapy.ClientSize.Width - zajete - 4)
    End Sub

    Private Sub DopasujSzerokoscKartySzczegolow()
        Dim szer = Math.Max(180, _panelSzczegolyPrzewijany.ClientSize.Width - 24)
        _lblSzczegolyTytul.MaximumSize = New Size(szer, 0)
        _lblSzczegoly.MaximumSize = New Size(szer, 0)
        _lblNaglowekPowiazan.MaximumSize = New Size(szer, 0)
        _picMiniatura.Width = Math.Min(240, szer)
    End Sub

    Private Sub OdswiezListeLokalizacji()
        Dim poprzednieBlokowanie = _blokujFiltry
        _blokujFiltry = True
        Try
            'Filtr trzyma się folderu, a nie numeru: po odłączeniu folderu ten sam numer wskazywał następny.
            Dim nr = _cmbLokalizacja.SelectedIndex - 1
            Dim poprzednieId = If(nr >= 0 AndAlso nr < _idFolderowWFiltrze.Count, _idFolderowWFiltrze(nr), "")
            _idFolderowWFiltrze = _lokalizacje.Select(Function(l) l.IdLokalizacji).ToList()
            _cmbLokalizacja.Items.Clear()
            _cmbLokalizacja.Items.Add("Wszystkie foldery")
            For Each l In _lokalizacje
                Dim status = If(l.Stan = StanLokalizacji.Dostepna, "", $" [{LogikaStanuBiblioteki.OpisStanuLokalizacji(l.Stan)}]")
                _cmbLokalizacja.Items.Add(l.OstatniaSciezka & status)
            Next
            _cmbLokalizacja.SelectedIndex = If(poprzednieId = "", 0, _idFolderowWFiltrze.IndexOf(poprzednieId) + 1)
        Finally
            _blokujFiltry = poprzednieBlokowanie
        End Try
    End Sub

    Private Function WybranyRodzajFiltru() As Integer?
        If _rbRodzajSesje.Checked Then Return CInt(RodzajOpracowaniaBiblioteki.Sesja)
        If _rbRodzajMapy.Checked Then Return CInt(RodzajOpracowaniaBiblioteki.GotowaMapa)
        Return Nothing
    End Function

    Private Function CzyJakikolwiekFiltrAktywny() As Boolean
        Return Not String.IsNullOrWhiteSpace(_txtSzukaj.Text) OrElse
               WybranyRodzajFiltru().HasValue OrElse
               _cmbFormat.SelectedIndex > 0 OrElse
               _cmbPrzestrzen.SelectedIndex > 0 OrElse
               _cmbLokalizacja.SelectedIndex > 0 OrElse
               _cmbOkres.SelectedIndex > 0 OrElse
               _chkTylkoDostepne.Checked
    End Function

    Private Sub ZastosujFiltry()
        If _blokujFiltry Then Return
        Dim dataOd As DateTime? = Nothing
        Select Case _cmbOkres.SelectedIndex
            Case 1 : dataOd = DateTime.UtcNow.AddDays(-7)
            Case 2 : dataOd = DateTime.UtcNow.AddDays(-30)
            Case 3 : dataOd = DateTime.UtcNow.AddYears(-1)
        End Select

        Dim obszarGeo As ProstokatGeo? = Nothing
        Dim punktGeo As PunktGeo? = Nothing
        Select Case _cmbPrzestrzen.SelectedIndex
            Case 1
                If _filtrObszaruPoczatkowy.HasValue Then
                    obszarGeo = _filtrObszaruPoczatkowy
                ElseIf _wlasciciel IsNot Nothing Then
                    Dim s = _wlasciciel.BiezacaSiatka()
                    If s IsNot Nothing AndAlso s.Poprawna Then
                        Dim z = s.Obszar
                        Dim u = _wlasciciel.UstawieniaUkladu()
                        Dim narozniki = {u.DoWgs84(z.LewyGorny), u.DoWgs84(New PunktXY(z.XGora, z.YPrawy)),
                                         u.DoWgs84(New PunktXY(z.XDol, z.YLewy)), u.DoWgs84(z.PrawyDolny)}
                        obszarGeo = New ProstokatGeo(
                            narozniki.Max(Function(p) p.Szerokosc),
                            narozniki.Min(Function(p) p.Szerokosc),
                            narozniki.Max(Function(p) p.Dlugosc),
                            narozniki.Min(Function(p) p.Dlugosc))
                    End If
                End If
            Case 2
                If _mapaZasiegow IsNot Nothing AndAlso Not _mapaZasiegow.ViewArea.IsEmpty Then
                    Dim va = _mapaZasiegow.ViewArea
                    obszarGeo = New ProstokatGeo(va.Top, va.Bottom, va.Right, va.Left)
                End If
            Case 3
                If _wlasciciel IsNot Nothing Then
                    Dim pos = _wlasciciel.SrodekMapyWgs84()
                    punktGeo = New PunktGeo(pos.Lat, pos.Lng)
                End If
        End Select

        Dim kryteria As New KryteriaFiltruBiblioteki With {
            .SzukanyTekst = _txtSzukaj.Text,
            .Rodzaj = WybranyRodzajFiltru(),
            .Format = If(_cmbFormat.SelectedIndex <= 0, "", Convert.ToString(_cmbFormat.SelectedItem)),
            .IdLokalizacji = If(_cmbLokalizacja.SelectedIndex > 0 AndAlso _cmbLokalizacja.SelectedIndex - 1 < _lokalizacje.Count,
                                _lokalizacje(_cmbLokalizacja.SelectedIndex - 1).IdLokalizacji, ""),
            .TylkoDostepne = _chkTylkoDostepne.Checked,
            .DataOdUtc = dataOd,
            .ObszarGeo = obszarGeo,
            .PunktGeo = punktGeo
        }

        Dim przefiltrowane = If(kryteria.IdLokalizacji = "", _rekordyBezPowtorzen, _wszystkieRekordy).Where(
            Function(r)
                Dim p As New PozycjaFiltruBiblioteki With {
                    .Nazwa = r.Nazwa,
                    .WarstwyTekst = String.Join(" ", r.Warstwy),
                    .Rodzaj = CInt(r.Rodzaj),
                    .Format = r.Format,
                    .IdLokalizacji = r.IdLokalizacji,
                    .CzyDostepna = (r.StanDostepnosci = StanLokalizacji.Dostepna),
                    .CzyArchiwalne = r.CzyArchiwalne,
                    .DataUtc = r.ModyfikacjaUtc,
                    .ZasiegWgs84 = r.ZasiegWgs84
                }
                Return FiltrBiblioteki.Pasuje(p, kryteria)
            End Function)

        _widoczneRekordy = SortowanieBiblioteki.Sortuj(
            przefiltrowane,
            Function(r) New KluczSortowaniaBiblioteki With {
                .Nazwa = r.Nazwa,
                .Format = FormatDoTabeli(r),
                .ModyfikacjaUtc = r.ModyfikacjaUtc,
                .RozmiarBajty = r.RozmiarBajty,
                .Stan = r.StanDostepnosci
            },
            _sortKolumna,
            _sortRosnaco)

        _btnWyczyscFiltry.Visible = CzyJakikolwiekFiltrAktywny()
        WypelnijTabeleListy()
        If _zakladki.SelectedTab Is _tabZasiegi Then OdswiezMapeZasiegow()
    End Sub

    Private Shared Function FormatDoTabeli(r As RekordOpracowaniaBiblioteki) As String
        If r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja Then Return "Sesja"
        Return If(String.IsNullOrWhiteSpace(r.Format), "Mapa", r.Format)
    End Function

    Private Sub WypelnijTabeleListy()
        Dim poprzednieId = WybranyRekord()?.IdOpracowania
        Dim indeksDoZaznaczenia = FiltrBiblioteki.ZnajdzIndeksPoId(poprzednieId, _widoczneRekordy.Select(Function(r) r.IdOpracowania).ToList())

        _lstMapy.BeginUpdate()
        _lstMapy.Items.Clear()
        For i = 0 To _widoczneRekordy.Count - 1
            Dim r = _widoczneRekordy(i)
            Dim it As New ListViewItem(r.Nazwa)
            it.Tag = r
            it.SubItems.Add(FormatDoTabeli(r))
            it.SubItems.Add(r.ModyfikacjaUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture))
            it.SubItems.Add(FormatujRozmiar(r.RozmiarBajty))
            it.SubItems.Add(LogikaStanuBiblioteki.OpisStanuLokalizacjiZSymbolem(r.StanDostepnosci))
            _lstMapy.Items.Add(it)
            If i = indeksDoZaznaczenia Then
                it.Selected = True
                it.Focused = True
                it.EnsureVisible()
            End If
        Next
        _lstMapy.EndUpdate()

        Dim liczbaMap = _rekordyBezPowtorzen.Where(Function(r) r.Rodzaj = RodzajOpracowaniaBiblioteki.GotowaMapa).Count()
        Dim liczbaSesji = _rekordyBezPowtorzen.Where(Function(r) r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja).Count()
        _lblPodsumowanie.Text = LogikaStanuBiblioteki.FormatujPodsumowanie(_widoczneRekordy.Count, _rekordyBezPowtorzen.Count, liczbaMap, liczbaSesji)

        OdswiezPustyStan()
        Dim unused = OdswiezSzczegolyWybranejAsync()
    End Sub

    Private Sub LstMapy_ColumnClick(sender As Object, e As ColumnClickEventArgs)
        If e.Column < 0 OrElse e.Column > 4 Then Return
        Dim kliknieta = CType(e.Column, KolumnaSortowaniaBiblioteki)
        If _sortKolumna = kliknieta Then
            _sortRosnaco = Not _sortRosnaco
        Else
            _sortKolumna = kliknieta
            _sortRosnaco = (kliknieta <> KolumnaSortowaniaBiblioteki.Zmodyfikowano AndAlso kliknieta <> KolumnaSortowaniaBiblioteki.Rozmiar)
        End If
        AktualizujNaglowkiSortowania()
        ZastosujFiltry()
    End Sub

    Private Sub AktualizujNaglowkiSortowania()
        For i = 0 To Math.Min(_lstMapy.Columns.Count, BazoweNaglowkiKolumn.Length) - 1
            Dim nazwa = BazoweNaglowkiKolumn(i)
            If i = CInt(_sortKolumna) Then
                nazwa &= If(_sortRosnaco, " ▲", " ▼")
            End If
            _lstMapy.Columns(i).Text = nazwa
        Next
    End Sub

    Private Sub LstMapy_DoubleClick(sender As Object, e As EventArgs)
        Dim r = WybranyRekord()
        If r Is Nothing Then Return
        UruchomDomyslnaAkcjeRekordu(r)
    End Sub

    Private Sub ZbudujMenuKontekstoweListy()
        AddHandler _menuKontekstoweListy.Opening,
            Sub(s, e)
                _menuKontekstoweListy.Items.Clear()
                Dim r = WybranyRekord()
                If r Is Nothing Then
                    e.Cancel = True
                    Return
                End If
                Dim dostepna = (r.StanDostepnosci = StanLokalizacji.Dostepna)
                If Not dostepna Then
                    _menuKontekstoweListy.Items.Add("Zmień lokalizację…", Nothing, Async Sub() Await ZmienLokalizacjeWybranejAsync())
                ElseIf r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja Then
                    _menuKontekstoweListy.Items.Add("Otwórz sesję", Nothing, Sub() OtworzSesjeWybranej()).Enabled = Directory.Exists(r.PelnaSciezka)
                    _menuKontekstoweListy.Items.Add("Eksportuj…", Nothing, Sub() EksportujWybrana()).Enabled = Directory.Exists(r.PelnaSciezka)
                    _menuKontekstoweListy.Items.Add("Pokaż folder", Nothing, Sub() PokazFolderWybranej()).Enabled = Directory.Exists(r.PelnaSciezka)
                    _menuKontekstoweListy.Items.Add("Pokaż zasięg", Nothing, Sub() PokazZasiegWybranej()).Enabled = r.ZasiegWgs84.Poprawny
                Else
                    If r.Format.Equals("MBTiles", StringComparison.OrdinalIgnoreCase) AndAlso File.Exists(r.PelnaSciezka) Then
                        _menuKontekstoweListy.Items.Add("Podgląd MBTiles", Nothing, Sub() OtworzPodgladWybranej())
                    End If
                    _menuKontekstoweListy.Items.Add("Wyślij na telefon…", Nothing, Sub() WyslijWybranaNaTelefon()).Enabled = File.Exists(r.PelnaSciezka)
                    _menuKontekstoweListy.Items.Add("Pokaż folder", Nothing, Sub() PokazFolderWybranej()).Enabled = File.Exists(r.PelnaSciezka) OrElse Directory.Exists(r.PelnaSciezka)
                    _menuKontekstoweListy.Items.Add("Pokaż zasięg", Nothing, Sub() PokazZasiegWybranej()).Enabled = r.ZasiegWgs84.Poprawny
                    _menuKontekstoweListy.Items.Add("Powiąż z sesją…", Nothing, Sub() PowiazWybranaZSesja())
                End If
                _menuKontekstoweListy.Items.Add(New ToolStripSeparator())
                _menuKontekstoweListy.Items.Add("Kopiuj ścieżkę", Nothing, Sub() KopiujSciezkeWybranej())
            End Sub
    End Sub

    Private Sub KopiujSciezkeWybranej()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse String.IsNullOrWhiteSpace(r.PelnaSciezka) Then Return
        Try
            Clipboard.SetText(r.PelnaSciezka)
            _lblStatusStopka.Text = $"Skopiowano ścieżkę: {r.PelnaSciezka}"
        Catch
        End Try
    End Sub

    Private Sub OdswiezPustyStan()
        Dim kontekst As New KontekstStanuBiblioteki With {
            .LiczbaWidocznych = _widoczneRekordy.Count,
            .LiczbaWszystkich = _wszystkieRekordy.Count,
            .TrwaSkan = (_ctsSkan IsNot Nothing),
            .MaDostepnaLokalizacje = _lokalizacje.Any(Function(l) l.Stan = StanLokalizacji.Dostepna),
            .CzyWykonanoSkan = _ostatnieOdswiezenieBibliotekiUtc.HasValue OrElse
                               _lokalizacje.Any(Function(l) l.OstatniSkanUtc.HasValue) OrElse
                               _wszystkieRekordy.Count > 0,
            .CzyFiltrObszaruAktywny = (_cmbPrzestrzen.SelectedIndex > 0),
            .CzyInneFiltryAktywne = Not String.IsNullOrWhiteSpace(_txtSzukaj.Text) OrElse
                                    WybranyRodzajFiltru().HasValue OrElse
                                    _cmbFormat.SelectedIndex > 0 OrElse
                                    _cmbLokalizacja.SelectedIndex > 0 OrElse
                                    _cmbOkres.SelectedIndex > 0 OrElse
                                    _chkTylkoDostepne.Checked
        }

        Dim stan = LogikaStanuBiblioteki.OkreslPustyStan(kontekst)
        If stan = PustyStanBiblioteki.NiePusty Then
            _panelPustyStan.Visible = False
            _lstMapy.Visible = True
            Return
        End If

        _lstMapy.Visible = False
        _panelPustyStan.Visible = True
        _panelPustyStan.BringToFront()

        _pasekPostepuPusty.Visible = False
        _btnPustyPrzerwij.Visible = False
        _btnPustyWyszukaj.Visible = False
        _btnPustyDodajFolder.Visible = False
        _btnPustyFoldery.Visible = False
        _btnPustyWyczyscFiltry.Visible = False

        Dim domyslnyFolder = _lokalizacje.Where(Function(l) l.Stan = StanLokalizacji.Dostepna).
            Select(Function(l) l.OstatniaSciezka).FirstOrDefault()
        Dim dopisekFolderu = If(String.IsNullOrWhiteSpace(domyslnyFolder), "", $"{Environment.NewLine}Obserwowany folder: {domyslnyFolder}")

        Select Case stan
            Case PustyStanBiblioteki.TrwaPierwszeSkanowanie
                _lblPustyTytul.Text = "Trwa indeksowanie danych…"
                _lblPustyOpis.Text = $"Przeszukiwanie folderów MapoTero w poszukiwaniu sesji i gotowych map. Przy dużej liczbie plików może to potrwać kilka sekund.{dopisekFolderu}"
                _pasekPostepuPusty.Visible = True
                _btnPustyPrzerwij.Visible = True
            Case PustyStanBiblioteki.BrakDostepnychLokalizacji
                _lblPustyTytul.Text = "Brak dostępnych folderów biblioteki"
                _lblPustyOpis.Text = "Żaden z obserwowanych folderów nie jest obecnie dostępny. Sprawdź podłączenie dysku lub zarządzaj folderami."
                _btnPustyFoldery.Visible = True
            Case PustyStanBiblioteki.PierwszeUruchomienieBrakSkanu
                _lblPustyTytul.Text = "Brak zaindeksowanych map w bibliotece"
                _lblPustyOpis.Text = $"Uruchom wyszukiwanie, aby zaindeksować istniejące sesje i gotowe mapy, lub wskaż kolejny folder z mapami.{dopisekFolderu}"
                _btnPustyWyszukaj.Visible = True
                _btnPustyDodajFolder.Visible = True
            Case PustyStanBiblioteki.BrakMapWWybranymObszarze
                _lblPustyTytul.Text = "Brak map w wybranym obszarze"
                _lblPustyOpis.Text = "Żadna z zaindeksowanych map nie pokrywa wybranego obszaru. Wyczyść filtry, aby zobaczyć cały zbiór."
                _btnPustyWyczyscFiltry.Visible = True
            Case Else
                _lblPustyTytul.Text = "Brak map spełniających wybrane kryteria"
                _lblPustyOpis.Text = "Zmień lub wyczyść aktywne filtry wyszukiwania, aby zobaczyć wszystkie zaindeksowane mapy."
                _btnPustyWyczyscFiltry.Visible = True
        End Select
    End Sub

    Private Sub WyczyscFiltry()
        _blokujFiltry = True
        Try
            _filtrObszaruPoczatkowy = Nothing
            _txtSzukaj.Text = ""
            _rbRodzajWszystkie.Checked = True
            _cmbFormat.SelectedIndex = 0
            _cmbLokalizacja.SelectedIndex = 0
            _cmbOkres.SelectedIndex = 0
            _cmbPrzestrzen.SelectedIndex = 0
            _chkTylkoDostepne.Checked = False
        Finally
            _blokujFiltry = False
        End Try
        ZastosujFiltry()
    End Sub

    Private Function WybranyRekord() As RekordOpracowaniaBiblioteki
        If _lstMapy.SelectedItems.Count = 0 Then Return Nothing
        Return TryCast(_lstMapy.SelectedItems(0).Tag, RekordOpracowaniaBiblioteki)
    End Function

    Private Sub ZaznaczRekordPoId(idOpracowania As String, Optional przewinDoWidoku As Boolean = False)
        If String.IsNullOrEmpty(idOpracowania) Then Return
        Dim idx = FiltrBiblioteki.ZnajdzIndeksPoId(idOpracowania, _widoczneRekordy.Select(Function(x) x.IdOpracowania).ToList())
        If idx < 0 OrElse idx >= _lstMapy.Items.Count Then Return
        _lstMapy.SelectedItems.Clear()
        _lstMapy.Items(idx).Selected = True
        _lstMapy.Items(idx).Focused = True
        If przewinDoWidoku Then
            _lstMapy.Items(idx).EnsureVisible()
            _lstMapy.Focus()
        End If
    End Sub

    Private Sub OdswiezDolnyPasekAkcji(r As RekordOpracowaniaBiblioteki)
        _btnOtworzSesje.Visible = False
        _btnEksportuj.Visible = False
        _btnPodglad.Visible = False
        _btnWyslijNaTelefon.Visible = False
        _btnPokazFolder.Visible = False
        _btnPokazZasieg.Visible = False
        _btnPowiazZSesja.Visible = False
        _btnZmienLokalizacje.Visible = False
        _lblBrakWyboruAkcji.Visible = False

        If r Is Nothing Then
            _lblBrakWyboruAkcji.Visible = True
            Return
        End If

        If r.StanDostepnosci <> StanLokalizacji.Dostepna Then
            _btnZmienLokalizacje.Visible = True
            _btnZmienLokalizacje.Enabled = True
            Return
        End If

        If r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja Then
            Dim istniejeFolder = Directory.Exists(r.PelnaSciezka)
            _btnOtworzSesje.Visible = True
            _btnOtworzSesje.Enabled = istniejeFolder
            _btnEksportuj.Visible = True
            _btnEksportuj.Enabled = istniejeFolder
            _btnPokazFolder.Visible = True
            _btnPokazFolder.Enabled = istniejeFolder
            _btnPokazZasieg.Visible = True
            _btnPokazZasieg.Enabled = r.ZasiegWgs84.Poprawny
        Else
            Dim istniejePlik = File.Exists(r.PelnaSciezka)
            Dim jestMbtiles = r.Format.Equals("MBTiles", StringComparison.OrdinalIgnoreCase) AndAlso istniejePlik
            _btnPodglad.Visible = jestMbtiles
            _btnPodglad.Enabled = jestMbtiles
            _btnWyslijNaTelefon.Visible = True
            _btnWyslijNaTelefon.Enabled = istniejePlik
            _btnPokazFolder.Visible = True
            _btnPokazFolder.Enabled = istniejePlik OrElse Directory.Exists(r.PelnaSciezka)
            _btnPokazZasieg.Visible = True
            _btnPokazZasieg.Enabled = r.ZasiegWgs84.Poprawny
            _btnPowiazZSesja.Visible = True
            _btnPowiazZSesja.Enabled = True
        End If
    End Sub

    Private Async Function OdswiezSzczegolyWybranejAsync() As Task
        If _ctsMiniatura IsNot Nothing Then
            _ctsMiniatura.Cancel()
            _ctsMiniatura.Dispose()
            _ctsMiniatura = Nothing
        End If

        Dim r = WybranyRekord()
        OdswiezDolnyPasekAkcji(r)

        If _picMiniatura.Image IsNot Nothing Then
            Dim stare = _picMiniatura.Image
            _picMiniatura.Image = Nothing
            stare.Dispose()
        End If

        Dim starePowiazania = _panelPowiazan.Controls.Cast(Of Control)().ToList()
        _panelPowiazan.Controls.Clear()
        For Each c In starePowiazania
            c.Dispose()
        Next
        _lblNaglowekPowiazan.Visible = False
        _panelPowiazan.Visible = False

        If r Is Nothing Then
            _picMiniatura.Visible = False
            _lblSzczegolyTytul.Text = "Szczegóły"
            _lblSzczegoly.Text = "Zaznacz opracowanie na liście."
            Return
        End If

        Dim obslugujeMiniature = (r.StanDostepnosci = StanLokalizacji.Dostepna) AndAlso
                                 r.Format.Equals("MBTiles", StringComparison.OrdinalIgnoreCase) AndAlso
                                 File.Exists(r.PelnaSciezka)
        _picMiniatura.Visible = obslugujeMiniature

        _lblSzczegolyTytul.Text = r.Nazwa
        _lblSzczegoly.Text =
            $"Rodzaj: {If(r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja, "Sesja", "Gotowa mapa")}{Environment.NewLine}" &
            $"Format: {FormatDoTabeli(r)} ({FormatujRozmiar(r.RozmiarBajty)}){Environment.NewLine}" &
            $"Dostępność: {LogikaStanuBiblioteki.OpisStanuLokalizacji(r.StanDostepnosci)}{Environment.NewLine}" &
            $"Kompletność: {LogikaStanuBiblioteki.OpisStanuKompletnosci(r.StanKompletnosci)}{Environment.NewLine}" &
            $"Data pobrania: {If(String.IsNullOrWhiteSpace(r.DataPobrania), "Brak danych", r.DataPobrania)}{Environment.NewLine}" &
            $"Zmodyfikowano: {r.ModyfikacjaUtc.ToLocalTime():yyyy-MM-dd HH:mm}{Environment.NewLine}" &
            $"Układ: {If(r.KodEpsg.HasValue, "EPSG:" & r.KodEpsg.Value.ToString(CultureInfo.InvariantCulture), "Brak danych")}{Environment.NewLine}" &
            $"Zasięg: {LogikaStanuBiblioteki.OpisZrodlaZasiegu(r.ZrodloZasiegu)}{Environment.NewLine}" &
            $"Ścieżka: {r.PelnaSciezka}" &
            If(String.IsNullOrWhiteSpace(r.Uwaga), "", $"{Environment.NewLine}Uwaga: {r.Uwaga}")

        ZbudujSekcjePowiazan(r)

        If obslugujeMiniature Then
            _ctsMiniatura = New CancellationTokenSource()
            Dim tok = _ctsMiniatura.Token
            Try
                Await Task.Delay(250, tok)
                Dim bmp = Await _miniatury.PobierzLubUtworzAsync(r, tok)
                If Not tok.IsCancellationRequested AndAlso bmp IsNot Nothing AndAlso Not Me.IsDisposed Then
                    _picMiniatura.Image = bmp
                ElseIf bmp IsNot Nothing Then
                    bmp.Dispose()
                End If
            Catch
            End Try
        End If
    End Function

    Private Sub ZbudujSekcjePowiazan(r As RekordOpracowaniaBiblioteki)
        Dim szer = Math.Max(180, _panelSzczegolyPrzewijany.ClientSize.Width - 24)
        If r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja Then
            Dim powiazania = _rejestrPowiazan.PobierzDlaSesji(r.PelnaSciezka)
            _lblNaglowekPowiazan.Text = $"Utworzone mapy ({powiazania.Count})"
            _lblNaglowekPowiazan.Visible = True
            _panelPowiazan.Visible = True

            If powiazania.Count = 0 Then
                _panelPowiazan.Controls.Add(New Label() With {
                    .Text = "Brak powiązanych map.",
                    .AutoSize = True,
                    .ForeColor = SystemColors.GrayText,
                    .MaximumSize = New Size(szer, 0)
                })
                Return
            End If

            For Each p In powiazania
                Dim sciezka = p.SciezkaWyniku
                Dim nazwa = Path.GetFileName(sciezka)
                Dim dopisek = If(Not p.CzyPlikWynikuIstnieje,
                                 " (brak pliku)",
                                 If(Not p.CzyPlikAktualny, " (plik zmieniony)", ""))
                Dim link As New LinkLabel() With {
                    .Text = $"{nazwa} [{p.Format}]{dopisek}",
                    .AutoSize = True,
                    .MaximumSize = New Size(szer, 0),
                    .Margin = New Padding(0, 2, 0, 2)
                }
                AddHandler link.LinkClicked, Sub() PrzejdzDoOpracowaniaLubFolderu(sciezka, czyFolder:=False)
                _panelPowiazan.Controls.Add(link)
            Next
        Else
            Dim powiazanie = _rejestrPowiazan.PobierzDlaWyniku(r.PelnaSciezka)
            _lblNaglowekPowiazan.Text = "Sesja źródłowa"
            _lblNaglowekPowiazan.Visible = True
            _panelPowiazan.Visible = True

            If powiazanie Is Nothing Then
                _panelPowiazan.Controls.Add(New Label() With {
                    .Text = LogikaStanuBiblioteki.OpisStatusuPowiazania(StatusPowiazaniaEksportu.BrakPowiazania),
                    .AutoSize = True,
                    .ForeColor = SystemColors.GrayText,
                    .MaximumSize = New Size(szer, 0)
                })
                Return
            End If

            _panelPowiazan.Controls.Add(New Label() With {
                .Text = $"Status: {LogikaStanuBiblioteki.OpisStatusuPowiazania(powiazanie.Status)}",
                .AutoSize = True,
                .MaximumSize = New Size(szer, 0),
                .Margin = New Padding(0, 0, 0, 4)
            })

            If powiazanie.FolderySesjiZrodlowych.Count = 0 Then
                _panelPowiazan.Controls.Add(New Label() With {
                    .Text = "Brak zapisanych folderów sesji.",
                    .AutoSize = True,
                    .ForeColor = SystemColors.GrayText,
                    .MaximumSize = New Size(szer, 0)
                })
                Return
            End If

            For Each folderSesji In powiazanie.FolderySesjiZrodlowych
                Dim sciezkaSesji = folderSesji
                Dim nazwaSesji = Path.GetFileName(sciezkaSesji.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                If String.IsNullOrWhiteSpace(nazwaSesji) Then nazwaSesji = sciezkaSesji
                Dim istnieje = Directory.Exists(sciezkaSesji)
                Dim dopisek = If(istnieje, "", " (niedostępna)")
                Dim link As New LinkLabel() With {
                    .Text = $"{nazwaSesji}{dopisek}",
                    .AutoSize = True,
                    .MaximumSize = New Size(szer, 0),
                    .Margin = New Padding(0, 2, 0, 2)
                }
                AddHandler link.LinkClicked, Sub() PrzejdzDoOpracowaniaLubFolderu(sciezkaSesji, czyFolder:=True)
                _panelPowiazan.Controls.Add(link)
            Next
        End If
    End Sub

    Private Sub PrzejdzDoOpracowaniaLubFolderu(pelnaSciezka As String, czyFolder As Boolean)
        Dim znormalizowana = ZarzadcaLokalizacji.NormalizujSciezke(pelnaSciezka)
        Dim cel = _rekordyBezPowtorzen.FirstOrDefault(
            Function(x) String.Equals(ZarzadcaLokalizacji.NormalizujSciezke(x.PelnaSciezka), znormalizowana, StringComparison.OrdinalIgnoreCase))

        If cel IsNot Nothing Then
            Dim idx = FiltrBiblioteki.ZnajdzIndeksPoId(cel.IdOpracowania, _widoczneRekordy.Select(Function(x) x.IdOpracowania).ToList())
            If idx < 0 Then
                WyczyscFiltry()
                idx = FiltrBiblioteki.ZnajdzIndeksPoId(cel.IdOpracowania, _widoczneRekordy.Select(Function(x) x.IdOpracowania).ToList())
            End If
            If idx >= 0 AndAlso idx < _lstMapy.Items.Count Then
                _lstMapy.SelectedItems.Clear()
                _lstMapy.Items(idx).Selected = True
                _lstMapy.Items(idx).Focused = True
                _lstMapy.Items(idx).EnsureVisible()
                _lstMapy.Focus()
                Return
            End If
        End If

        Dim folderDoOtwarcia = If(czyFolder, znormalizowana, Path.GetDirectoryName(znormalizowana))
        If Not String.IsNullOrEmpty(folderDoOtwarcia) AndAlso Directory.Exists(folderDoOtwarcia) Then
            Program.OtworzFolder(folderDoOtwarcia)
        Else
            MessageBox.Show(Me, $"Pozycja nie jest dostępna na dysku:{Environment.NewLine}{znormalizowana}",
                            "Biblioteka map", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End If
    End Sub

    Private Sub OtworzPodgladWybranej()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse Not File.Exists(r.PelnaSciezka) Then Return
        FormPodgladMbtiles.Pokaz(Me, r.PelnaSciezka)
    End Sub

    Private Sub OtworzSesjeWybranej()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse _wlasciciel Is Nothing OrElse Not Directory.Exists(r.PelnaSciezka) Then Return
        If _wlasciciel.PobieranieTrwa("Otwieranie sesji") Then Return
        Dim folder = r.PelnaSciezka
        If Not folder.EndsWith(Path.DirectorySeparatorChar) Then folder &= Path.DirectorySeparatorChar
        If _wlasciciel.WczytajConfZFolderu(folder, True) Then
            Me.Close()
        Else
            MessageBox.Show(Me, "Nie udało się otworzyć sesji z wybranego folderu (brak lub uszkodzony plik conf.txt).",
                            "Otwórz sesję", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
    End Sub

    Private Sub EksportujWybrana()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse _wlasciciel Is Nothing Then Return
        If _wlasciciel.PobieranieTrwa("Eksport mapy") Then Return
        Dim folder = r.PelnaSciezka
        If Not folder.EndsWith(Path.DirectorySeparatorChar) Then folder &= Path.DirectorySeparatorChar
        Dim conf As KonfiguracjaSesji = Nothing
        Dim blad As String = ""
        If Not KonfiguracjaSesji.SprawdzFolderSesji(folder, NarzedziaTekstu.KodowanieSystemowe(), conf, blad) Then
            MessageBox.Show(Me, blad, "Eksport mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Using f As New FormEksport() With {.FolderPoczatkowy = folder, .WymagajFolderuPoczatkowego = True}
            f.ShowDialog(Me)
            OknoPustychWarstw.PokazJakPonowic(Me, f.FolderPonowieniaPustych)
        End Using
    End Sub

    Private Sub PokazFolderWybranej()
        Dim r = WybranyRekord()
        If r Is Nothing Then Return
        Dim sciezka = If(Directory.Exists(r.PelnaSciezka), r.PelnaSciezka, Path.GetDirectoryName(r.PelnaSciezka))
        If Not String.IsNullOrEmpty(sciezka) AndAlso Directory.Exists(sciezka) Then Program.OtworzFolder(sciezka)
    End Sub

    Private Sub PowiazWybranaZSesja()
        Dim r = WybranyRekord()
        If r Is Nothing Then Return
        Using fbd As New FolderBrowserDialog() With {.Description = "Wskaż folder sesji źródłowej (z plikiem conf.txt)"}
            If fbd.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim sciezkaConf = Path.Combine(fbd.SelectedPath, "conf.txt")
            If Not File.Exists(sciezkaConf) Then
                MessageBox.Show(Me, "Wskazany folder nie zawiera pliku conf.txt.", "Powiązanie z sesją", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim porownanie = $"Plik mapy: {r.Nazwa} ({r.Format}, {FormatujRozmiar(r.RozmiarBajty)})" & vbCrLf &
                             $"Folder sesji: {fbd.SelectedPath}"
            Try
                Dim conf = KonfiguracjaSesji.Wczytaj(sciezkaConf, NarzedziaTekstu.KodowanieSystemowe())
                porownanie &= vbCrLf & $"Warstwy sesji: {String.Join(", ", conf.Warstwy.Where(Function(w) Not String.IsNullOrWhiteSpace(w)))}" &
                              vbCrLf & $"Układ sesji: EPSG:{conf.UkladEpsg}, piksel: {conf.RozmiarPiksela} m"
            Catch
            End Try
            If MessageBox.Show(Me, porownanie & vbCrLf & vbCrLf & "Potwierdzić powiązanie tej mapy ze wskazaną sesją?",
                               "Porównanie parametrów powiązania", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            Try
                _rejestrPowiazan.ZapiszRecznePowiazanie(r.PelnaSciezka, r.Format, {fbd.SelectedPath})
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się zapisać powiązania: " & OpisBledu.Z(ex), "Powiązanie z sesją", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End Try
            Dim unused = OdswiezSzczegolyWybranejAsync()
        End Using
    End Sub

    Private Sub WyslijWybranaNaTelefon()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse Not File.Exists(r.PelnaSciezka) Then Return
        FormWyslijNaTelefon.PokazDlaPliku(Me, r.PelnaSciezka)
    End Sub

    Private Async Function ZmienLokalizacjeWybranejAsync() As Task
        Dim r = WybranyRekord()
        If r Is Nothing OrElse CzySkanBlokujeZmianeFolderow() Then Return
        Dim lokalizacja = _lokalizacje.FirstOrDefault(Function(l) String.Equals(l.IdLokalizacji, r.IdLokalizacji, StringComparison.OrdinalIgnoreCase))
        If lokalizacja Is Nothing Then
            OtworzFoldery()
            Return
        End If
        If Not FormFolderyBiblioteki.WskazNowaLokalizacje(Me, lokalizacja, _zarzadcaLokalizacji, _indeks, _lokalizacje) Then Return
        If _ostatniRaport IsNot Nothing Then _raportDyskuNieaktualny = True
        Await AnalizujLokalizacjeAsync(lokalizacja)
    End Function

End Class

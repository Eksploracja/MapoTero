'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MapoTero.Core

Partial Friend NotInheritable Class FormBibliotekaMap

    Private NotInheritable Class PozycjaNajwiekszaDysk
        Public Sub New(sciezka As String, czyFolder As Boolean)
            Me.Sciezka = sciezka
            Me.CzyFolder = czyFolder
        End Sub
        Public ReadOnly Property Sciezka As String
        Public ReadOnly Property CzyFolder As Boolean
    End Class

    Private NotInheritable Class PozycjaWoluminuCombo
        Public Sub New(podsumowanie As PodsumowanieWoluminu, tekst As String)
            Me.Podsumowanie = podsumowanie
            Me.Tekst = tekst
        End Sub
        Public ReadOnly Property Podsumowanie As PodsumowanieWoluminu
        Public ReadOnly Property Tekst As String
        Public Overrides Function ToString() As String
            Return Tekst
        End Function
    End Class

    Private NotInheritable Class PasekZajetosciDyskuPanel
        Inherits Panel

        Private _calkowity As Long?
        Private _wolne As Long?
        Private _mapoTero As Long

        Public Sub New()
            Me.DoubleBuffered = True
            Me.ResizeRedraw = True
            Me.Height = 26
        End Sub

        Public Sub UstawDane(calkowity As Long?, wolne As Long?, mapoTero As Long)
            _calkowity = calkowity
            _wolne = wolne
            _mapoTero = Math.Max(0L, mapoTero)
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim g = e.Graphics
            Dim rect = New Rectangle(0, 0, Math.Max(1, Me.ClientSize.Width - 1), Math.Max(1, Me.ClientSize.Height - 1))

            If Not _calkowity.HasValue OrElse _calkowity.Value <= 0 OrElse Not _wolne.HasValue Then
                Using bTlo As New SolidBrush(SystemColors.ControlLight)
                    g.FillRectangle(bTlo, rect)
                End Using
                Using bTekst As New SolidBrush(SystemColors.GrayText)
                    Using sf As New StringFormat() With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                        g.DrawString("Brak pomiaru całkowitego rozmiaru dysku", Me.Font, bTekst, rect, sf)
                    End Using
                End Using
                Using penRamka As New Pen(SystemColors.ControlDark)
                    g.DrawRectangle(penRamka, rect)
                End Using
                Return
            End If

            Dim total = CDbl(_calkowity.Value)
            Dim wolne = Math.Max(0L, Math.Min(_calkowity.Value, _wolne.Value))
            Dim zajeteRazem = Math.Max(0L, _calkowity.Value - wolne)
            Dim mapoTero = Math.Min(zajeteRazem, _mapoTero)
            Dim inneDane = Math.Max(0L, zajeteRazem - mapoTero)

            Dim szerMapoTero = CInt(Math.Round((mapoTero / total) * rect.Width))
            If mapoTero > 0 AndAlso szerMapoTero < 3 Then szerMapoTero = 3
            Dim szerInne = CInt(Math.Round((inneDane / total) * rect.Width))
            If szerMapoTero + szerInne > rect.Width Then
                szerInne = Math.Max(0, rect.Width - szerMapoTero)
            End If
            Dim szerWolne = Math.Max(0, rect.Width - szerMapoTero - szerInne)

            Dim x = rect.X
            If szerMapoTero > 0 Then
                Using bMapo As New SolidBrush(Color.FromArgb(41, 128, 185))
                    g.FillRectangle(bMapo, x, rect.Y, szerMapoTero, rect.Height)
                End Using
                x += szerMapoTero
            End If
            If szerInne > 0 Then
                Using bInne As New SolidBrush(Color.FromArgb(189, 195, 199))
                    g.FillRectangle(bInne, x, rect.Y, szerInne, rect.Height)
                End Using
                x += szerInne
            End If
            If szerWolne > 0 Then
                Using bWolne As New SolidBrush(Color.FromArgb(228, 242, 232))
                    g.FillRectangle(bWolne, x, rect.Y, szerWolne, rect.Height)
                End Using
            End If

            Using penRamka As New Pen(SystemColors.ControlDark)
                g.DrawRectangle(penRamka, rect)
            End Using
        End Sub
    End Class

    Private NotInheritable Class PasekProporcjiKategoriiPanel
        Inherits Panel

        Private _proporcja As Double

        Public Sub New()
            Me.DoubleBuffered = True
            Me.ResizeRedraw = True
            Me.Height = 14
        End Sub

        Public Sub UstawProporcje(proporcja As Double)
            _proporcja = Math.Max(0.0, Math.Min(1.0, proporcja))
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim g = e.Graphics
            Dim rect = New Rectangle(0, 2, Math.Max(1, Me.ClientSize.Width - 1), Math.Max(1, Me.ClientSize.Height - 5))
            Using bTlo As New SolidBrush(SystemColors.ControlLight)
                g.FillRectangle(bTlo, rect)
            End Using
            If _proporcja > 0 Then
                Dim szer = Math.Max(3, CInt(Math.Round(rect.Width * _proporcja)))
                szer = Math.Min(szer, rect.Width)
                Using bWypelnienie As New SolidBrush(Color.FromArgb(52, 152, 219))
                    g.FillRectangle(bWypelnienie, rect.X, rect.Y, szer, rect.Height)
                End Using
            End If
        End Sub
    End Class

    ' Zakładka Miejsce na dysku – strefa górna
    Private ReadOnly _cmbWolumin As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 280, .Enabled = False}
    Private ReadOnly _btnDyskAnalizuj As New Button() With {.Text = "Analizuj", .AutoSize = True}
    Private ReadOnly _panelNieaktualnyDysk As New Panel() With {.Dock = DockStyle.Top, .AutoSize = True, .BackColor = Color.FromArgb(255, 244, 206), .Padding = New Padding(8), .Visible = False}
    Private ReadOnly _lblNieaktualnyDysk As New Label() With {.AutoSize = True, .Text = "Raport zajętości dysku jest nieaktualny po zmianie folderów lub częściowym skanowaniu. Odśwież analizę przed czyszczeniem."}
    Private ReadOnly _btnOdswiezAnalizeDysku As New Button() With {.Text = "Odśwież analizę", .AutoSize = True}

    ' Strefa środkowa (przewijana)
    Private ReadOnly _panelDyskSrodek As New Panel() With {.Dock = DockStyle.Fill, .AutoScroll = True, .Padding = New Padding(12)}
    Private ReadOnly _lblPustyDysk As New Label() With {.AutoSize = True, .ForeColor = SystemColors.GrayText, .Text = "Kliknij ""Analizuj"", aby zbadać zajętość miejsca na dysku.", .Padding = New Padding(4, 8, 4, 8)}

    Private ReadOnly _lblKartaWolneWartosc As New Label() With {.AutoSize = True, .Text = "—"}
    Private ReadOnly _lblKartaWolneOpis As New Label() With {.AutoSize = True, .ForeColor = SystemColors.GrayText, .Text = "Całkowity rozmiar: —"}
    Private ReadOnly _lblKartaMapoTeroWartosc As New Label() With {.AutoSize = True, .Text = "—"}
    Private ReadOnly _lblKartaMapoTeroOpis As New Label() With {.AutoSize = True, .ForeColor = SystemColors.GrayText, .Text = "w badanych folderach"}
    Private ReadOnly _lblKartaOczyszczenieWartosc As New Label() With {.AutoSize = True, .Text = "—"}
    Private ReadOnly _lblKartaOczyszczenieOpis As New Label() With {.AutoSize = True, .ForeColor = SystemColors.GrayText, .Text = "domyślny wybór buforów"}

    Private ReadOnly _pasekZajetosciDysku As New PasekZajetosciDyskuPanel() With {.Dock = DockStyle.Top}
    Private ReadOnly _lblLegendaDysku As New Label() With {.AutoSize = True, .ForeColor = SystemColors.GrayText, .Padding = New Padding(0, 4, 0, 8)}

    Private ReadOnly _tblKategorieDysku As New TableLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .ColumnCount = 3, .Margin = New Padding(0, 4, 0, 8)}
    Private ReadOnly _lblPozostaleWartosc As New Label() With {.AutoSize = True, .TextAlign = ContentAlignment.MiddleRight, .Anchor = AnchorStyles.Right}

    Private ReadOnly _btnTrybMapy As New Button() With {.Text = "Gotowe mapy", .AutoSize = True}
    Private ReadOnly _btnTrybSesje As New Button() With {.Text = "Sesje", .AutoSize = True}
    Private ReadOnly _lstNajwieksze As New ListView() With {.View = View.Details, .FullRowSelect = True, .GridLines = True, .Dock = DockStyle.Top, .Height = 200}

    Private _ukladDyskTresc As TableLayoutPanel
    Private _pokazujSesjeWNajwiekszych As Boolean
    Private _woluminyRaportu As List(Of PodsumowanieWoluminu) = New List(Of PodsumowanieWoluminu)()
    Private _biezacyWolumin As PodsumowanieWoluminu

    ' Strefa dolna
    Private ReadOnly _btnDyskPokazWBibliotece As New Button() With {.Text = "Pokaż w bibliotece", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnDyskPokazFolder As New Button() With {.Text = "Pokaż folder", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnDyskWyczysc As New Button() With {.Text = "Zwolnij miejsce…", .AutoSize = True, .Enabled = False}
    Private ReadOnly _lblStatusDysku As New Label() With {.AutoSize = True, .ForeColor = SystemColors.GrayText, .Text = "Ostatnia analiza: brak"}
    Private ReadOnly _lnkPominieteFoldery As New LinkLabel() With {.AutoSize = True, .Visible = False}

    Private Sub ZbudujZakladkeDysk()
        ' 1. Stały górny pasek
        Dim gora As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(8), .WrapContents = True}
        Dim lblWybierzDysk As New Label() With {.AutoSize = True, .Text = "Wolumin:", .Margin = New Padding(0, 6, 4, 0)}
        AddHandler _cmbWolumin.SelectedIndexChanged, Sub() OnWybranoWolumin()
        AddHandler _btnDyskAnalizuj.Click, Async Sub()
                                               If _ctsSkan IsNot Nothing Then
                                                   PrzerwijSkan()
                                               Else
                                                   Await AnalizujAsync()
                                               End If
                                           End Sub
        AddHandler _btnOdswiezAnalizeDysku.Click, Async Sub() Await AnalizujAsync()
        gora.Controls.AddRange({lblWybierzDysk, _cmbWolumin, _btnDyskAnalizuj})

        Dim banerUklad As New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .AutoSize = True, .WrapContents = True}
        banerUklad.Controls.AddRange({_lblNieaktualnyDysk, _btnOdswiezAnalizeDysku})
        _panelNieaktualnyDysk.Controls.Add(banerUklad)

        ' 2. Przewijana część środkowa
        _ukladDyskTresc = New TableLayoutPanel() With {
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .ColumnCount = 1,
            .Visible = False
        }
        _ukladDyskTresc.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))

        Dim czcionkaWartosci = UtworzCzcionke(_tabDysk.Font.FontFamily, _tabDysk.Font.Size + 4.0F, FontStyle.Bold)
        Dim czcionkaNaglowka = UtworzCzcionke(_tabDysk.Font.FontFamily, _tabDysk.Font.Size + 1.0F, FontStyle.Bold)

        _lblKartaWolneWartosc.Font = czcionkaWartosci
        _lblKartaMapoTeroWartosc.Font = czcionkaWartosci
        _lblKartaOczyszczenieWartosc.Font = czcionkaWartosci

        Dim kartyPanel As New TableLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .ColumnCount = 3, .Margin = New Padding(0, 0, 0, 10)}
        kartyPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.33F))
        kartyPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.33F))
        kartyPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.34F))

        kartyPanel.Controls.Add(UtworzKartePodsumowania("Wolne miejsce", _lblKartaWolneWartosc, _lblKartaWolneOpis, New Padding(0, 0, 8, 0)), 0, 0)
        kartyPanel.Controls.Add(UtworzKartePodsumowania("Dane MapoTero", _lblKartaMapoTeroWartosc, _lblKartaMapoTeroOpis, New Padding(0, 0, 8, 0)), 1, 0)
        kartyPanel.Controls.Add(UtworzKartePodsumowania("Do oczyszczenia", _lblKartaOczyszczenieWartosc, _lblKartaOczyszczenieOpis, New Padding(0)), 2, 0)

        Dim sekcjaPasekDysku As New Panel() With {.Dock = DockStyle.Top, .AutoSize = True, .Margin = New Padding(0, 0, 0, 12)}
        Dim lblPasekNaglowek As New Label() With {.AutoSize = True, .Text = "Zajętość całego dysku", .Font = czcionkaNaglowka, .Dock = DockStyle.Top, .Padding = New Padding(0, 0, 0, 4)}
        _lblLegendaDysku.Dock = DockStyle.Top
        sekcjaPasekDysku.Controls.Add(_lblLegendaDysku)
        sekcjaPasekDysku.Controls.Add(_pasekZajetosciDysku)
        sekcjaPasekDysku.Controls.Add(lblPasekNaglowek)

        ' Sekcja Dane MapoTero
        Dim sekcjaKategorie As New Panel() With {.Dock = DockStyle.Top, .AutoSize = True, .Margin = New Padding(0, 0, 0, 12)}
        Dim lblKatNaglowek As New Label() With {.AutoSize = True, .Text = "Dane MapoTero", .Font = czcionkaNaglowka, .Dock = DockStyle.Top, .Padding = New Padding(0, 0, 0, 4)}
        _tblKategorieDysku.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 230.0F))
        _tblKategorieDysku.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        _tblKategorieDysku.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 110.0F))

        Dim liniaOddzielajaca As New Panel() With {.Dock = DockStyle.Top, .Height = 1, .BackColor = SystemColors.ControlDark, .Margin = New Padding(0, 6, 0, 6)}
        Dim wierszPozostale As New TableLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .ColumnCount = 2, .Padding = New Padding(0, 4, 0, 4)}
        wierszPozostale.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        wierszPozostale.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 110.0F))
        Dim lblPozostaleNazwa As New Label() With {.AutoSize = True, .Text = "Pozostałe pliki w badanych folderach (nieruszane)", .ForeColor = SystemColors.GrayText}
        _lblPozostaleWartosc.ForeColor = SystemColors.GrayText
        wierszPozostale.Controls.Add(lblPozostaleNazwa, 0, 0)
        wierszPozostale.Controls.Add(_lblPozostaleWartosc, 1, 0)

        sekcjaKategorie.Controls.Add(wierszPozostale)
        sekcjaKategorie.Controls.Add(liniaOddzielajaca)
        sekcjaKategorie.Controls.Add(_tblKategorieDysku)
        sekcjaKategorie.Controls.Add(lblKatNaglowek)

        ' Sekcja Największe opracowania
        Dim sekcjaNajwieksze As New Panel() With {.Dock = DockStyle.Top, .AutoSize = True, .Margin = New Padding(0, 0, 0, 8)}
        Dim pasekNajwieksze As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .WrapContents = True, .Padding = New Padding(0, 0, 0, 6)}
        Dim lblNajwNaglowek As New Label() With {.AutoSize = True, .Text = "Największe opracowania", .Font = czcionkaNaglowka, .Margin = New Padding(0, 5, 12, 0)}
        AddHandler _btnTrybMapy.Click, Sub() UstawTrybNajwiekszych(pokazujSesje:=False)
        AddHandler _btnTrybSesje.Click, Sub() UstawTrybNajwiekszych(pokazujSesje:=True)
        pasekNajwieksze.Controls.AddRange({lblNajwNaglowek, _btnTrybMapy, _btnTrybSesje})

        _lstNajwieksze.Columns.Add("Nazwa", 300)
        _lstNajwieksze.Columns.Add("Rozmiar", 110, HorizontalAlignment.Right)
        _lstNajwieksze.Columns.Add("Szczegóły", 420)
        AddHandler _lstNajwieksze.SelectedIndexChanged, Sub() OdswiezPrzyciskiDolneDysku()
        AddHandler _lstNajwieksze.DoubleClick, Sub() PokazWBiblioteceZDysku()

        sekcjaNajwieksze.Controls.Add(_lstNajwieksze)
        sekcjaNajwieksze.Controls.Add(pasekNajwieksze)

        _ukladDyskTresc.Controls.Add(kartyPanel, 0, 0)
        _ukladDyskTresc.Controls.Add(sekcjaPasekDysku, 0, 1)
        _ukladDyskTresc.Controls.Add(sekcjaKategorie, 0, 2)
        _ukladDyskTresc.Controls.Add(sekcjaNajwieksze, 0, 3)

        _panelDyskSrodek.Controls.Add(_ukladDyskTresc)
        _panelDyskSrodek.Controls.Add(_lblPustyDysk)

        ' 3. Stały dolny pasek
        Dim dolnyPanel As New Panel() With {.Dock = DockStyle.Bottom, .AutoSize = True, .Padding = New Padding(8, 6, 8, 6)}
        Dim liniaDol As New Panel() With {.Dock = DockStyle.Top, .Height = 1, .BackColor = SystemColors.ControlLight}
        Dim przyciskiDol As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .WrapContents = True, .Padding = New Padding(0, 6, 0, 2)}
        AddHandler _btnDyskPokazWBibliotece.Click, Sub() PokazWBiblioteceZDysku()
        AddHandler _btnDyskPokazFolder.Click, Sub() PokazFolderZDysku()
        AddHandler _btnDyskWyczysc.Click, Async Sub() Await OtworzCzyszczenieBuforowAsync()
        przyciskiDol.Controls.AddRange({_btnDyskPokazWBibliotece, _btnDyskPokazFolder, _btnDyskWyczysc})

        Dim stopkaDysku As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .WrapContents = True, .Padding = New Padding(0, 2, 0, 0)}
        AddHandler _lnkPominieteFoldery.LinkClicked, Sub() PokazPominieteFoldery()
        stopkaDysku.Controls.AddRange({_lblStatusDysku, _lnkPominieteFoldery})

        dolnyPanel.Controls.Add(stopkaDysku)
        dolnyPanel.Controls.Add(przyciskiDol)
        dolnyPanel.Controls.Add(liniaDol)

        _tabDysk.Controls.Add(_panelDyskSrodek)
        _tabDysk.Controls.Add(_panelNieaktualnyDysk)
        _tabDysk.Controls.Add(gora)
        _tabDysk.Controls.Add(dolnyPanel)

        AktualizujWygladPrzyciskowTrybuNajwiekszych()
    End Sub

    Private Shared Function UtworzKartePodsumowania(tytul As String, lblWartosc As Label, lblOpis As Label, margines As Padding) As Panel
        Dim karta As New Panel() With {
            .Dock = DockStyle.Fill,
            .BorderStyle = BorderStyle.FixedSingle,
            .BackColor = SystemColors.Window,
            .Padding = New Padding(10),
            .Margin = margines,
            .AutoSize = True
        }
        Dim uklad As New FlowLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .AutoSize = True
        }
        Dim lblTytul As New Label() With {.AutoSize = True, .Text = tytul, .ForeColor = SystemColors.GrayText}
        uklad.Controls.AddRange({lblTytul, lblWartosc, lblOpis})
        karta.Controls.Add(uklad)
        Return karta
    End Function

    Private Sub OdswiezZakladkeDysk()
        Dim poprzedniKorzen = _biezacyWolumin?.KorzenWoluminu

        If _ostatniRaport Is Nothing Then
            _woluminyRaportu.Clear()
            _biezacyWolumin = Nothing
            _cmbWolumin.Items.Clear()
            _cmbWolumin.Enabled = False
            _ukladDyskTresc.Visible = False
            _lblPustyDysk.Visible = True
            OdswiezPrzyciskiDolneDysku()
            OdswiezStanAktualnosciDysku()
            OdswiezStopkeDysku()
            Return
        End If

        _woluminyRaportu = AnalizaDysku.ZbudujRaportWoluminow(_ostatniRaport)
        _cmbWolumin.BeginUpdate()
        _cmbWolumin.Items.Clear()
        Dim indeksDoWyboru As Integer = 0
        For i = 0 To _woluminyRaportu.Count - 1
            Dim w = _woluminyRaportu(i)
            Dim wolneTxt = If(w.WolneMiejsceBajty.HasValue, $"wolne {FormatujRozmiar(w.WolneMiejsceBajty.Value)}", "brak pomiaru")
            _cmbWolumin.Items.Add(New PozycjaWoluminuCombo(w, $"Dysk {w.KorzenWoluminu} ({wolneTxt})"))
            If Not String.IsNullOrEmpty(poprzedniKorzen) AndAlso String.Equals(w.KorzenWoluminu, poprzedniKorzen, StringComparison.OrdinalIgnoreCase) Then
                indeksDoWyboru = i
            End If
        Next
        _cmbWolumin.EndUpdate()
        _cmbWolumin.Enabled = (_cmbWolumin.Items.Count > 0) AndAlso (_ctsSkan Is Nothing)

        If _cmbWolumin.Items.Count > 0 Then
            _cmbWolumin.SelectedIndex = indeksDoWyboru
            WyswietlWybranyWolumin(_woluminyRaportu(indeksDoWyboru))
        Else
            _biezacyWolumin = Nothing
            _ukladDyskTresc.Visible = False
            _lblPustyDysk.Text = "Brak rozpoznanych plików w skanowanych folderach."
            _lblPustyDysk.Visible = True
        End If

        OdswiezStanAktualnosciDysku()
        OdswiezStopkeDysku()
    End Sub

    Private Sub OnWybranoWolumin()
        Dim poz = TryCast(_cmbWolumin.SelectedItem, PozycjaWoluminuCombo)
        If poz Is Nothing Then Return
        WyswietlWybranyWolumin(poz.Podsumowanie)
    End Sub

    Private Sub WyswietlWybranyWolumin(w As PodsumowanieWoluminu)
        _biezacyWolumin = w
        If w Is Nothing Then
            _ukladDyskTresc.Visible = False
            _lblPustyDysk.Visible = True
            OdswiezPrzyciskiDolneDysku()
            Return
        End If

        _lblPustyDysk.Visible = False
        _ukladDyskTresc.Visible = True

        ' 1. Karty podsumowania
        _lblKartaWolneWartosc.Text = If(w.WolneMiejsceBajty.HasValue, FormatujRozmiar(w.WolneMiejsceBajty.Value), "Brak pomiaru")
        _lblKartaWolneOpis.Text = If(w.CalkowityRozmiarDyskuBajty.HasValue, $"z {FormatujRozmiar(w.CalkowityRozmiarDyskuBajty.Value)}", "Całkowity rozmiar niedostępny")

        _lblKartaMapoTeroWartosc.Text = FormatujRozmiar(w.RozpoznaneZasobyMapoTeroBajty)
        _lblKartaMapoTeroOpis.Text = "w badanych folderach"

        Dim folderMiniatur = Program.FolderMiniaturBiblioteki()
        Dim folderGalerii = Path.Combine(Program.FolderCacheGalerii(), "galeria_cache")
        Dim doOczyszczenia = CzyszczenieBuforow.ObliczRozmiarDomyslnegoPlanu(_ostatniRaport, folderMiniatur, folderGalerii, w.KorzenWoluminu)
        _lblKartaOczyszczenieWartosc.Text = FormatujRozmiar(doOczyszczenia)
        _lblKartaOczyszczenieOpis.Text = $"domyślny wybór buforów ({w.KorzenWoluminu})"

        ' 2. Pasek zajętości całego dysku
        _pasekZajetosciDysku.UstawDane(w.CalkowityRozmiarDyskuBajty, w.WolneMiejsceBajty, w.RozpoznaneZasobyMapoTeroBajty)
        If w.CalkowityRozmiarDyskuBajty.HasValue AndAlso w.WolneMiejsceBajty.HasValue Then
            Dim zajeteRazem = Math.Max(0L, w.CalkowityRozmiarDyskuBajty.Value - w.WolneMiejsceBajty.Value)
            Dim inneDane = Math.Max(0L, zajeteRazem - Math.Min(zajeteRazem, w.RozpoznaneZasobyMapoTeroBajty))
            _lblLegendaDysku.Text = $"■ Dane MapoTero: {FormatujRozmiar(w.RozpoznaneZasobyMapoTeroBajty)}    ■ Inne dane: {FormatujRozmiar(inneDane)}    ■ Wolne: {FormatujRozmiar(w.WolneMiejsceBajty.Value)}"
        Else
            _lblLegendaDysku.Text = $"■ Dane MapoTero: {FormatujRozmiar(w.RozpoznaneZasobyMapoTeroBajty)}"
        End If

        ' 3. Sekcja Dane MapoTero (kategorie posortowane malejąco + Pozostałe pod kreską)
        WypelnijKategorieDysku(w)
        _lblPozostaleWartosc.Text = FormatujRozmiar(w.PozostalePlikiWBadanychFolderachBajty)

        ' 4. Sekcja Największe opracowania
        WypelnijNajwiekszeOpracowania()
        OdswiezPrzyciskiDolneDysku()
    End Sub

    Private Sub WypelnijKategorieDysku(w As PodsumowanieWoluminu)
        _tblKategorieDysku.SuspendLayout()
        Try
            Dim stareKontrolki = _tblKategorieDysku.Controls.Cast(Of Control)().ToList()
            _tblKategorieDysku.Controls.Clear()
            For Each ctrl In stareKontrolki
                ctrl.Dispose()
            Next
            _tblKategorieDysku.RowStyles.Clear()

            Dim kategorie = w.RozmiaryKategorii.
                Where(Function(kv) kv.Key <> KategoriaZajetosciDysku.Pozostale AndAlso kv.Value > 0).
                OrderByDescending(Function(kv) kv.Value).
                ToList()

            If kategorie.Count = 0 Then
                _tblKategorieDysku.RowCount = 1
                _tblKategorieDysku.RowStyles.Add(New RowStyle(SizeType.AutoSize))
                Dim lblBrak As New Label() With {.AutoSize = True, .ForeColor = SystemColors.GrayText, .Text = "Brak rozpoznanych danych MapoTero na tym dysku."}
                _tblKategorieDysku.Controls.Add(lblBrak, 0, 0)
                _tblKategorieDysku.SetColumnSpan(lblBrak, 3)
                Return
            End If

            Dim sumaKategorii = Math.Max(1L, kategorie.Sum(Function(kv) kv.Value))
            _tblKategorieDysku.RowCount = kategorie.Count
            For i = 0 To kategorie.Count - 1
                Dim kv = kategorie(i)
                _tblKategorieDysku.RowStyles.Add(New RowStyle(SizeType.AutoSize))

                Dim lblNazwa As New Label() With {
                    .AutoSize = True,
                    .Text = LogikaStanuBiblioteki.OpisKategoriiZajetosciDysku(kv.Key),
                    .Anchor = AnchorStyles.Left,
                    .Padding = New Padding(0, 3, 8, 3)
                }
                Dim pasek As New PasekProporcjiKategoriiPanel() With {
                    .Dock = DockStyle.Fill,
                    .Margin = New Padding(4, 3, 8, 3)
                }
                pasek.UstawProporcje(kv.Value / CDbl(sumaKategorii))

                Dim lblRozmiar As New Label() With {
                    .AutoSize = True,
                    .Text = FormatujRozmiar(kv.Value),
                    .Anchor = AnchorStyles.Right,
                    .TextAlign = ContentAlignment.MiddleRight,
                    .Padding = New Padding(4, 3, 0, 3)
                }

                _tblKategorieDysku.Controls.Add(lblNazwa, 0, i)
                _tblKategorieDysku.Controls.Add(pasek, 1, i)
                _tblKategorieDysku.Controls.Add(lblRozmiar, 2, i)
            Next
        Finally
            _tblKategorieDysku.ResumeLayout(True)
        End Try
    End Sub

    Private Sub UstawTrybNajwiekszych(pokazujSesje As Boolean)
        If _pokazujSesjeWNajwiekszych = pokazujSesje Then Return
        _pokazujSesjeWNajwiekszych = pokazujSesje
        AktualizujWygladPrzyciskowTrybuNajwiekszych()
        WypelnijNajwiekszeOpracowania()
        OdswiezPrzyciskiDolneDysku()
    End Sub

    Private Sub AktualizujWygladPrzyciskowTrybuNajwiekszych()
        For Each para In {(Przycisk:=_btnTrybMapy, Wybrany:=Not _pokazujSesjeWNajwiekszych), (Przycisk:=_btnTrybSesje, Wybrany:=_pokazujSesjeWNajwiekszych)}
            StylOkien.StylZwyklegoPrzycisku(para.Przycisk)
            para.Przycisk.BackColor = If(para.Wybrany, SystemColors.Highlight, SystemColors.Window)
            para.Przycisk.ForeColor = If(para.Wybrany, SystemColors.HighlightText, SystemColors.WindowText)
            para.Przycisk.FlatAppearance.MouseOverBackColor = If(para.Wybrany, SystemColors.Highlight, StylOkien.TloNaglowka)
        Next
    End Sub

    Private Sub WypelnijNajwiekszeOpracowania()
        _lstNajwieksze.BeginUpdate()
        _lstNajwieksze.Items.Clear()

        If _biezacyWolumin Is Nothing Then
            _lstNajwieksze.EndUpdate()
            Return
        End If

        If _pokazujSesjeWNajwiekszych Then
            For Each s In _biezacyWolumin.NajwiekszeSesje
                Dim it As New ListViewItem(s.NazwaSesji) With {.Tag = New PozycjaNajwiekszaDysk(s.FolderSesji, True)}
                it.SubItems.Add(FormatujRozmiar(s.RozmiarSegmentowBajty + s.RozmiarKafliPomocniczychBajty))
                it.SubItems.Add($"Segmenty: {FormatujRozmiar(s.RozmiarSegmentowBajty)}, kafle WMTS: {FormatujRozmiar(s.RozmiarKafliPomocniczychBajty)} — {s.FolderSesji}")
                _lstNajwieksze.Items.Add(it)
            Next
        Else
            For Each m In _biezacyWolumin.NajwiekszeMapy
                Dim nazwa = Path.GetFileName(m.PelnaSciezka)
                Dim it As New ListViewItem(nazwa) With {.Tag = New PozycjaNajwiekszaDysk(m.PelnaSciezka, False)}
                it.SubItems.Add(FormatujRozmiar(m.RozmiarBajty))
                it.SubItems.Add(m.PelnaSciezka)
                _lstNajwieksze.Items.Add(it)
            Next
        End If

        _lstNajwieksze.EndUpdate()
    End Sub

    Private Sub OdswiezStopkeDysku()
        Dim czasDysku = If(_ostatniaPelnaAnalizaDyskuUtc.HasValue, _ostatniaPelnaAnalizaDyskuUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), "brak")
        Dim czasBib = If(_ostatnieOdswiezenieBibliotekiUtc.HasValue, _ostatnieOdswiezenieBibliotekiUtc.Value.ToLocalTime().ToString("HH:mm:ss"), "brak")
        _lblStatusDysku.Text = $"Ostatnia analiza dysku: {czasDysku}  |  Biblioteka: {czasBib}"

        Dim pominiete = If(_ostatniRaport IsNot Nothing, _ostatniRaport.LiczbaPominietychFolderow, 0)
        If pominiete > 0 Then
            _lnkPominieteFoldery.Text = $"Pominięto folderów: {pominiete} (pokaż listę)"
            _lnkPominieteFoldery.Visible = True
        Else
            _lnkPominieteFoldery.Visible = False
        End If
    End Sub

    Private Sub PokazPominieteFoldery()
        If _ostatniRaport Is Nothing OrElse _ostatniRaport.LiczbaPominietychFolderow <= 0 Then Return
        Dim lista = If(_ostatniRaport.PominieteLokalizacje IsNot Nothing AndAlso _ostatniRaport.PominieteLokalizacje.Count > 0,
                       String.Join(Environment.NewLine, _ostatniRaport.PominieteLokalizacje.Take(40)),
                       "Brak szczegółowej listy pominiętych ścieżek.")
        If _ostatniRaport.PominieteLokalizacje IsNot Nothing AndAlso _ostatniRaport.PominieteLokalizacje.Count > 40 Then
            lista &= $"{Environment.NewLine}… (łącznie {_ostatniRaport.PominieteLokalizacje.Count})"
        End If
        MessageBox.Show(Me, lista, "Pominięte foldery podczas analizy", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub OdswiezStanAktualnosciDysku()
        Dim status = LogikaStanuBiblioteki.OkreslStatusRaportuDysku(_ostatniRaport IsNot Nothing, _raportDyskuNieaktualny)
        _panelNieaktualnyDysk.Visible = (status = StatusRaportuDysku.Nieaktualny)
        _btnDyskWyczysc.Enabled = LogikaStanuBiblioteki.CzyMoznaCzyscicBufor(_ostatniRaport IsNot Nothing, _raportDyskuNieaktualny, _ctsSkan IsNot Nothing)
    End Sub

    Private Sub OdswiezPrzyciskiDolneDysku()
        Dim poz = WybranaPozycjaDysku()
        If poz Is Nothing Then
            _btnDyskPokazWBibliotece.Enabled = False
            _btnDyskPokazFolder.Enabled = False
            Return
        End If
        _btnDyskPokazWBibliotece.Enabled = True
        Dim folder = If(poz.CzyFolder, poz.Sciezka, Path.GetDirectoryName(poz.Sciezka))
        _btnDyskPokazFolder.Enabled = Not String.IsNullOrWhiteSpace(folder) AndAlso Directory.Exists(folder)
    End Sub

    Private Function WybranaPozycjaDysku() As PozycjaNajwiekszaDysk
        If _lstNajwieksze.SelectedItems.Count = 0 Then Return Nothing
        Return TryCast(_lstNajwieksze.SelectedItems(0).Tag, PozycjaNajwiekszaDysk)
    End Function

    Private Sub PokazWBiblioteceZDysku()
        Dim poz = WybranaPozycjaDysku()
        If poz Is Nothing Then Return
        _zakladki.SelectedTab = _tabBiblioteka
        PrzejdzDoOpracowaniaLubFolderu(poz.Sciezka, poz.CzyFolder)
    End Sub

    Private Sub PokazFolderZDysku()
        Dim poz = WybranaPozycjaDysku()
        If poz Is Nothing Then Return
        Dim folder = If(poz.CzyFolder, poz.Sciezka, Path.GetDirectoryName(poz.Sciezka))
        If Not String.IsNullOrEmpty(folder) AndAlso Directory.Exists(folder) Then
            Program.OtworzFolder(folder)
        End If
    End Sub

    Private Async Function OtworzCzyszczenieBuforowAsync() As Task
        If Not LogikaStanuBiblioteki.CzyMoznaCzyscicBufor(_ostatniRaport IsNot Nothing, _raportDyskuNieaktualny, _ctsSkan IsNot Nothing) Then
            Return
        End If
        Dim korzenWoluminu = If(_biezacyWolumin IsNot Nothing, _biezacyWolumin.KorzenWoluminu, "")
        Dim wynik As DialogResult
        Using f As New FormCzyszczenieBuforow(
            _ostatniRaport,
            Program.FolderMiniaturBiblioteki(),
            Path.Combine(Program.FolderCacheGalerii(), "galeria_cache"),
            Program.FolderKonfiguracjiBiblioteki(),
            Program.FolderBuforuKafli(),
            Program.Ustawienia.FolderSegmentow,
            korzenWoluminu)
            wynik = f.ShowDialog(Me)
        End Using
        If wynik = DialogResult.OK AndAlso Not Me.IsDisposed AndAlso Not Me.Disposing Then
            Await AnalizujAsync()
        End If
    End Function

End Class

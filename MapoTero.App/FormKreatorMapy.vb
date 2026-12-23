'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>
''' Szybki kreator generowania map: prowadzi użytkownika krok po kroku od celu i stylu do gotowego pliku mapy.
''' </summary>
Public Class FormKreatorMapy

    <DllImport("user32.dll")>
    Friend Shared Function SetForegroundWindow(hWnd As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Private Shared Function ShowWindow(hWnd As IntPtr, nCmdShow As Integer) As Boolean
    End Function

    ''' <summary>
    ''' Przywraca zminimalizowane okno do stanu sprzed minimalizacji; okna niezminimalizowanego nie zmienia.
    ''' Dlaczego nie WindowState = Normal: to zdejmuje maksymalizację, więc okno główne zmniejszało się po zamknięciu kreatora.
    ''' </summary>
    Friend Shared Sub PrzywrocZMinimalizacji(okno As Form)
        Const SW_RESTORE As Integer = 9
        If okno.WindowState = FormWindowState.Minimized Then ShowWindow(okno.Handle, SW_RESTORE)
    End Sub

    ' Wybory zapamiętane między kolejnymi otwarciami kreatora w jednej sesji programu
    Private Shared _ostatniCel As CelMapy? = Nothing
    Private Shared _ostatniSzablonId As String = ""
    Private Shared _poczatkowyPlanWlasny As List(Of PlanStopnia) = Nothing

    ''' <summary>Wskazuje szablon (np. zapisany z galerii WWW), który kreator zaznaczy przy najbliższym otwarciu.</summary>
    Friend Shared Sub WybierzSzablonNaStarcie(id As String, Optional planWlasny As List(Of PlanStopnia) = Nothing)
        _ostatniSzablonId = If(id, "")
        _poczatkowyPlanWlasny = If(planWlasny IsNot Nothing AndAlso planWlasny.Count > 1, planWlasny, Nothing)
    End Sub

    Private ReadOnly _form1 As Form1
    Private _biezacyKrok As Integer = 1

    Private _wybranyCel As CelMapy = CelMapy.TelefonTablet
    ' Styl z kroku 3: szablon, zestaw niestandardowy, plan skal, suwaki krycia i grupy warstw (logika w MapoTero.Core)
    Private ReadOnly _styl As StylKreatora
    Private _stopienPodgladu As StopienSkali
    Private _zasiegObrazuStylu As Zasieg?
    Private cboSkalaPodgladu As ComboBox
    Private btnDuzyPodglad As Button
    Private btnZapiszStyl As Button
    Private btnProfilTrasy As Button
    Private _plikTrasy As String = ""
    Private btnUsunStyl As Button
    Private btnUdostepnijStyl As Button
    Private mnuUdostepnijStyl As ContextMenuStrip
    ' Rodzaj grupy warstw regulowanej suwakiem w każdym z dwóch wierszy i pola wyboru grup warstw
    Private ReadOnly _rodzajeWierszy(1) As RodzajRegulacji
    Private ReadOnly _polaGrup As New List(Of CheckBox)()
    Private _celListy As CelMapy? = Nothing

    Private _wybranyZasieg As Zasieg
    Private _wybranyZasiegZMapy As Zasieg
    Private _wybranyZasiegMiejscowosci As Zasieg
    Private _wybranyZasiegTrasy As Zasieg
    Private _wybranyKorytarz As Korytarz
    Private _ostatnieMiejsce As WynikGeokodowania

    ' Krok 4: format i ustawienia domyślne stosowane tylko przy zmianie celu lub stylu - dawniej każda zmiana piksela
    ' lub wariantu kasowała korektę obrazu, profil i zakres powiększeń ustawione przez użytkownika
    Private _formatDocelowy As RodzajEksportu = RodzajEksportu.MBTiles
    Private _kluczDomyslnych As String = ""
    Private _wTrakciePodsumowania As Boolean = False
    Private ReadOnly _profileListy As ProfilKorektyRastra() = {
        ProfilKorektyRastra.GarminMip, ProfilKorektyRastra.WyostrzenieKrawedzi, ProfilKorektyRastra.StareMapyKontrast,
        ProfilKorektyRastra.RozjasnienieLasow, ProfilKorektyRastra.PodkladCadStonowany, ProfilKorektyRastra.SkanCadCzarnoBialy}

    Private Function PobierzEfektywnyKorytarz() As Korytarz
        If rbObszarTrasa.Checked Then
            Return _wybranyKorytarz
        End If
        Return Nothing
    End Function

    ' Silniki i bufory podglądu prawdziwych map
    Private ReadOnly _silnikPodgladuStylu As New PodgladWarstwSilnik() With {.Bok = 512}

    ' Przesuwanie (panning) podglądu stylu myszką
    Private _przeciaganieStylu As Boolean = False
    Private _punktStartStylu As Point
    Private _bazaPrzeciaganiaStylu As Point = Point.Empty
    Private _deltaPrzeciaganiaStylu As Point = Point.Empty
    Private _wlasnyPunktStylu As PunktXY? = Nothing

    Private _ctsPodgladStylu As CancellationTokenSource
    Private _bazaPodgladuStylu As Bitmap
    Private _ostatniaProbkaBmp As Bitmap
    Private _opcjeKorekty As New OpcjeKorekcjiMip()
    ' Plik zapisany przez kreator z brakami - ponowienie może go zastąpić uzupełnioną mapą
    Private _plikZBrakami As String = ""
    Private _sciezkaZmienionaPrzezUzytkownika As Boolean = False

    Private ReadOnly _poziomyZoomu As Double() = {0.25, 0.5, 0.75, 1.0, 1.5, 2.0, 3.0, 4.0, 6.0, 8.0, 12.0}
    Private Const IndeksZoomu1do1 As Integer = 3
    Private _indeksZoomuStylu As Integer = IndeksZoomu1do1

    Private ReadOnly _timerWyszukiwania As New System.Windows.Forms.Timer() With {.Interval = 380}
    Private _ctsWyszukiwania As CancellationTokenSource

    Private _cts As CancellationTokenSource
    Private _trwaPraca As Boolean = False
    Private _generujAtlas As Boolean = False
    Private _sciezkaWygenerowanegoPliku As String = ""
    Private _folderWygenerowanejSesji As String = ""
    ' Zadania pobierania: jedno dla mapy jednoskalowej, po jednym na stopień skali dla mapy wieloskalowej
    Private ReadOnly _zadaniaPobierania As New List(Of ZadaniePobierania)
    Private _planGenerowania As List(Of PlanStopnia)
    Private _zadanieEksportu As ZadanieEksportu
    Private _opcjeKompilacji As OpcjeKompilatoraMbtiles
    Private _plikDocelowyCadDxf As String = ""
    Private _cadZLisp As Boolean = False
    Private _opisMapyCad As String = ""
    ' Piksel ostatniego podglądu stylu - w stylu wieloskalowym wyznacza pokazywany stopień skali
    Private _pikselPodgladuStylu As Double = 0

    ' Kontrolki tworzone w kodzie (PrzygotujDodatkoweKontrolki)
    Private ReadOnly _podpowiedzi As New ToolTip() With {.AutoPopDelay = 15000, .InitialDelay = 400}
    Private rbWariantAtlas As RadioButton
    Private lblFormatAtlasu As Label
    Private cboFormatAtlasu As ComboBox
    Private lblFormatWydruku As Label
    Private cboFormatWydruku As ComboBox
    Private lblFormatRastraCad As Label
    Private cboFormatRastraCad As ComboBox
    Private _topRb1 As Integer, _topRb2 As Integer, _wysGrpWariant As Integer, _topGrpZapis As Integer, _wysGrpZapis As Integer
    Private grpSzczegolowosc As GroupBox
    Private lnkPikselZalecany As LinkLabel
    Private lnkZaawansowane As LinkLabel
    Private chkWieloskalowa As CheckBox
    Private chkOrtofotomapa As CheckBox
    ' Czy szablon i format pozwalają dodać ortofotomapę (Visible pola zależy też od widoczności panelu kroku)
    Private _ortofotomapaMozliwa As Boolean
    Private _ukladCadWybranyRecznie As Boolean
    Private _ustawiamUkladCad As Boolean
    Private btnUstawieniaSkal As Button
    Private btnSkaleStylu As Button
    Private btnWybierzWOknoGlownym As Button
    Private lblRegulacja2 As Label
    Private tbRegulacja2 As TrackBar
    Private lblRegulacjaWartosc2 As Label
    Private ReadOnly _uwagiPokrycia As New List(Of Label)()
    Private btnPonow As Button
    Private chkAutoUzupelnianie As CheckBox
    Private lblPrzyczynaBledu As Label
    Private btnNowaMapa As Button
    Private btnOtworzMape As Button
    Private btnWyslijNaTelefon As Button
    Private btnDodajDoKolejki As Button
    Private lblSukcesWskazowka As Label
    Private lblSukcesUwaga As Label
    Private _poprzednieBrakujaceSegmenty As Integer? = Nothing
    Private pnlKroki As Panel
    ' Kolejność kroków: cel, obszar, styl, zapis - styl wybierany po obszarze, żeby podgląd pokazywał teren użytkownika.
    ' Panele z projektanta: pnlKrok3 - obszar (krok 2), pnlKrok2 - styl (krok 3).
    Private ReadOnly _nazwyKrokow As String() = {"Cel", "Obszar", "Styl", "Zapis"}
    ' Cel, dla którego ostatnio ustawiono korektę domyślną (zmiana celu zmienia sugerowany profil)
    Private _celKorekty As CelMapy? = Nothing
    Private lblProfilKorekty As Label
    Private _srodekPodgladuStylu As PunktXY? = Nothing

    ''' <summary>Styl wybrany w kroku 3 (testy sprawdzają przez niego zestaw warstw złożony z ustawień okna).</summary>
    Friend ReadOnly Property Styl As StylKreatora
        Get
            Return _styl
        End Get
    End Property

    Friend ReadOnly Property BiezacyKrok As Integer
        Get
            Return _biezacyKrok
        End Get
    End Property

    ''' <summary>Format pliku, który powstanie przy bieżących ustawieniach kroku 4.</summary>
    Friend ReadOnly Property FormatDocelowy As RodzajEksportu
        Get
            Return _formatDocelowy
        End Get
    End Property

    Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean
        Get
            If Form1.TrybOkienBezAktywacji Then Return True
            Return MyBase.ShowWithoutActivation
        End Get
    End Property

    Protected Overrides ReadOnly Property CreateParams As CreateParams
        Get
            Dim cp = MyBase.CreateParams
            If Form1.TrybOkienBezAktywacji Then
                cp.ExStyle = cp.ExStyle Or &H8000000 Or &H80 Or &H20
            End If
            Return cp
        End Get
    End Property

    Public Sub New(form1 As Form1)
        ' Styl przed InitializeComponent - zdarzenia kontrolek z projektanta już z niego korzystają
        If form1 IsNot Nothing Then
            _styl = New StylKreatora(Function() form1.ZrodlaMapSesji(), Function() form1.WybranyZestaw())
        Else
            _styl = New StylKreatora()
        End If
        _styl.UdzialBieli = AddressOf UdzialBieliProbkiStylu
        InitializeComponent()
        StylOkien.StylDialogu(Me, wyrownajStopke:=False)
        lblTytulKroku.ForeColor = StylOkien.TekstNaglowka
        lblPodtytulKroku.ForeColor = StylOkien.TekstPomocniczy
        pnlSeparatorGora.BackColor = StylOkien.LiniaSeparatora
        pnlStopka.BackColor = StylOkien.TloStopki
        pnlSeparatorDol.BackColor = StylOkien.LiniaSeparatora
        If MapoTero.Form1.TrybOkienBezAktywacji Then
            ShowInTaskbar = False
            Opacity = 0
        End If
        _form1 = form1

        PrzygotujDodatkoweKontrolki()
        PrzygotujNowyUklad()

        ' Plik trasy GPX/KML/KMZ można przeciągnąć na okno w kroku 2 (w testach bez rejestracji OLE RegisterDragDrop)
        If Not MapoTero.Form1.TrybTestowyBezSieci Then WlaczUpuszczanie(Me)

        ' Esc w polu wyszukiwania czyści pole, a poza nim zamyka okno - w krokach 2-4 po pytaniu (OnFormClosing).
        ' Dawniej Esc zamykał kreator bez pytania i przepadał obszar, zmiany Miksera i plan skal (IN-K02).
        KeyPreview = True
        AddHandler KeyDown, AddressOf KreatorEsc

        ' Pomoc i klawisz F1
        _podpowiedzi.SetToolTip(btnPomoc, "Instrukcja obsługi szybkiego kreatora mapy (F1)")
        KeyPreview = True
        AddHandler KeyDown, Sub(s As Object, e As KeyEventArgs)
                                If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.Kreator)
                                End If
                            End Sub

        ' Konfiguracja timera interaktywnego wyszukiwania
        AddHandler _timerWyszukiwania.Tick, AddressOf TimerWyszukiwania_Tick

        WczytajStyleWlasne()
        InicjalizujStanPoczatkowy()
        UstawKrok(1)
    End Sub

    ''' <summary>Kontrolki i układ dodane w kodzie: sekcja szczegółowości, zwijane opcje zaawansowane, pasek kroków, ponawianie.</summary>
    Private Sub PrzygotujDodatkoweKontrolki()
        ' Lista profili korekty z nazwami z MapoTero.Core - dawniej pozycje listy w projektancie nie zgadzały się
        ' z profilami w kodzie („Stare mapy” włączało podkład CAD)
        cboProfilKorekty.Items.Clear()
        For Each p In _profileListy
            cboProfilKorekty.Items.Add(OpcjeKorekcjiMip.NazwaProfilu(p))
        Next
        cboProfilKorekty.SelectedIndex = 1

        btnDodajDoKolejki = New Button With {
            .Name = "btnDodajDoKolejki",
            .Text = "Dodaj do kolejki…",
            .Size = New Size(135, btnGeneruj.Height),
            .Location = New Point(Math.Max(12, btnGeneruj.Left - 143), btnGeneruj.Top),
            .Anchor = btnGeneruj.Anchor,
            .Visible = False
        }
        AddHandler btnDodajDoKolejki.Click, AddressOf btnDodajDoKolejki_Click
        btnGeneruj.Parent?.Controls.Add(btnDodajDoKolejki)

        ' Warianty: stała szerokość z wielokropkiem zamiast wychodzenia tekstu poza ramkę
        For Each rb In {rbWariantPojedynczy, rbWariantWielopoziomowy}
            rb.AutoSize = False
            rb.AutoEllipsis = True
            rb.Size = New Size(336, 21)
        Next
        _topRb1 = rbWariantPojedynczy.Top
        _topRb2 = rbWariantWielopoziomowy.Top
        _wysGrpWariant = grpWariant.Height
        _topGrpZapis = grpZapis.Top
        _wysGrpZapis = grpZapis.Height
        rbWariantAtlas = New RadioButton With {
            .Name = "rbWariantAtlas",
            .Text = "Wielostronicowy atlas (PDF / obrazy JPG, PNG)",
            .AutoSize = False,
            .AutoEllipsis = True,
            .Location = New Point(rbWariantPojedynczy.Left, rbWariantWielopoziomowy.Bottom + 1),
            .Size = rbWariantPojedynczy.Size,
            .Visible = False,
            .UseVisualStyleBackColor = True
        }
        AddHandler rbWariantAtlas.CheckedChanged, AddressOf rbWariant_CheckedChanged
        grpWariant.Controls.Add(rbWariantAtlas)
        _podpowiedzi.SetToolTip(rbWariantAtlas, "Pobiera mapę i otwiera okno Atlasu PDF z podglądem na żywo, podziałem na strony A5–A1, siatką i zapisem PDF/JPEG/PNG.")

        lblOpisSzablonu.Size = New Size(374, 32)
        lblOpisSzablonu.AutoEllipsis = True
        lblSkladnikiNaglowek.Visible = False
        lblSkladnikiSzablonu.Location = New Point(14, 72)
        lblSkladnikiSzablonu.Size = New Size(374, 18)
        lblSkladnikiSzablonu.AutoEllipsis = True
        ' Dwa wiersze suwaków (etykieta - suwak - wartość); pierwszy to dawny suwak cieniowania z projektanta
        lblCieniowanieOpis.AutoSize = False
        lblCieniowanieOpis.Location = New Point(14, 98)
        lblCieniowanieOpis.Size = New Size(148, 18)
        tbCieniowanie.Location = New Point(162, 95)
        tbCieniowanie.Size = New Size(178, 24)
        lblCieniowanieWartosc.Location = New Point(344, 98)
        lblRegulacja2 = New Label With {.Name = "lblRegulacja2", .AutoSize = False, .Location = New Point(14, 123), .Size = New Size(148, 18),
                                        .Font = lblCieniowanieOpis.Font, .Visible = False}
        tbRegulacja2 = New TrackBar With {.Name = "tbRegulacja2", .AutoSize = False, .Location = New Point(162, 120), .Size = New Size(178, 24),
                                          .Minimum = 0, .Maximum = 100, .TickStyle = TickStyle.None, .Visible = False}
        lblRegulacjaWartosc2 = New Label With {.Name = "lblRegulacjaWartosc2", .AutoSize = True, .Location = New Point(344, 123),
                                               .Font = lblCieniowanieWartosc.Font, .Visible = False}
        AddHandler tbRegulacja2.Scroll, Sub() ZmienRegulacje(1, tbRegulacja2.Value)
        grpSzczegolySzablonu.Controls.AddRange({lblRegulacja2, tbRegulacja2, lblRegulacjaWartosc2})
        btnDuzyPodglad = New Button With {.Name = "btnDuzyPodglad", .Text = "Duży podgląd",
                                          .AutoSize = True, .UseVisualStyleBackColor = True}
        AddHandler btnDuzyPodglad.Click, Sub() PokazDuzyPodglad()
        AddHandler picPodgladStylu.DoubleClick, Sub() PokazDuzyPodglad()
        btnOdswiezStyl.Text = "↻"
        btnOdswiezStyl.AccessibleName = "Odśwież podgląd"
        _podpowiedzi.SetToolTip(btnOdswiezStyl, "Odśwież podgląd")
        btnDostosujWarstwy.Text = "Mikser warstw…"
        btnDostosujWarstwy.Width = 124
        btnSkaleStylu = New Button With {.Name = "btnSkaleStylu", .Text = "Ustawienia skal...",
                                         .Location = New Point(142, 386), .Size = New Size(88, 25),
                                         .UseVisualStyleBackColor = True}
        AddHandler btnSkaleStylu.Click, Sub() OtworzUstawieniaSkal()
        grpSzczegolySzablonu.Controls.Add(btnSkaleStylu)
        _podpowiedzi.SetToolTip(btnSkaleStylu, "Konfiguracja skal mapy wieloskalowej (dodawanie i edycja stopni skali oraz ich warstw).")
        btnWybierzWOknoGlownym = New Button With {.Name = "btnWybierzWOknoGlownym", .Text = "Wybierz w oknie…",
                                                  .Location = New Point(142, 416), .Size = New Size(124, 27),
                                                  .Visible = False, .UseVisualStyleBackColor = True}
        AddHandler btnWybierzWOknoGlownym.Click, AddressOf btnWybierzWOknoGlownym_Click
        grpSzczegolySzablonu.Controls.Add(btnWybierzWOknoGlownym)
        _podpowiedzi.SetToolTip(btnWybierzWOknoGlownym, "Tymczasowo wraca do okna głównego, aby zaznaczyć lub zmienić warstwy w drzewie 'Wybierz mapy'.")
        cboSkalaPodgladu = New ComboBox With {.Name = "cboSkalaPodgladu", .AccessibleName = "Skala podglądu",
            .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(234, 387), .Size = New Size(124, 23), .Visible = False}
        AddHandler cboSkalaPodgladu.SelectionChangeCommitted,
            Sub()
                _stopienPodgladu = TryCast(cboSkalaPodgladu.SelectedItem, StopienSkali)
                WybierzWidokStylu(False)
            End Sub
        grpSzczegolySzablonu.Controls.Add(cboSkalaPodgladu)

        ' Własne szablony: zapis bieżącej kompozycji pod nazwą, usuwanie oraz eksport/import .mapotero.json
        lstSzablony.Height = 360
        btnZapiszStyl = New Button With {.Name = "btnZapiszStyl", .Text = "Zapisz styl...", .Location = New Point(lstSzablony.Left, lstSzablony.Bottom + 6),
                                         .Size = New Size(148, 28), .UseVisualStyleBackColor = True}
        btnUsunStyl = New Button With {.Name = "btnUsunStyl", .Text = "Usuń", .Location = New Point(lstSzablony.Left + 154, lstSzablony.Bottom + 6),
                                       .Size = New Size(76, 28), .UseVisualStyleBackColor = True, .Enabled = False}
        btnUdostepnijStyl = New Button With {.Name = "btnUdostepnijStyl", .Text = "Plik / JSON ▾", .Location = New Point(lstSzablony.Left + 236, lstSzablony.Bottom + 6),
                                             .Size = New Size(lstSzablony.Width - 236, 28), .UseVisualStyleBackColor = True}
        mnuUdostepnijStyl = New ContextMenuStrip()
        mnuUdostepnijStyl.Items.Add("Eksportuj styl do pliku (.mapotero.json)...", Nothing, AddressOf mnuEksportujStylPlik_Click)
        mnuUdostepnijStyl.Items.Add("Kopiuj styl (JSON) do schowka", Nothing, AddressOf mnuKopiujStylSchowek_Click)
        mnuUdostepnijStyl.Items.Add(New ToolStripSeparator())
        mnuUdostepnijStyl.Items.Add("Importuj styl z pliku (.mapotero.json)...", Nothing, AddressOf mnuImportujStylPlik_Click)
        mnuUdostepnijStyl.Items.Add("Wklej styl (JSON) ze schowka", Nothing, AddressOf mnuWklejStylSchowek_Click)
        AddHandler btnZapiszStyl.Click, AddressOf btnZapiszStyl_Click
        AddHandler btnUsunStyl.Click, AddressOf btnUsunStyl_Click
        AddHandler btnUdostepnijStyl.Click, Sub() mnuUdostepnijStyl.Show(btnUdostepnijStyl, New Point(0, btnUdostepnijStyl.Height))
        lstSzablony.ContextMenuStrip = mnuUdostepnijStyl
        lstSzablony.Parent.Controls.AddRange({btnZapiszStyl, btnUsunStyl, btnUdostepnijStyl})
        _podpowiedzi.SetToolTip(btnZapiszStyl, "Zapisuje bieżący skład warstw z kryciem, trybami mieszania i skalami jako własny styl na liście - także po ponownym uruchomieniu programu.")
        _podpowiedzi.SetToolTip(btnUsunStyl, "Usuwa zaznaczony styl zapisany przez Ciebie (wbudowanych stylów nie można usunąć).")
        _podpowiedzi.SetToolTip(btnUdostepnijStyl, "Eksportuje albo importuje styl (także wieloskalowy) w formacie .mapotero.json przez plik lub schowek.")
        _podpowiedzi.SetToolTip(cboSkalaPodgladu, "Przełącza skalę wyświetlaną wyłącznie w podglądzie powyżej (nie zmienia skal pliku wynikowego).")

        ' Uwagi o pokryciu map (np. arkusze 1:25 000 tylko dla części kraju) pod treścią kroków 2, 3 i 4
        ClientSize = New Size(ClientSize.Width, ClientSize.Height + 40)
        For Each para In {Tuple.Create(pnlKrok2, 436), Tuple.Create(pnlKrok3, 436), Tuple.Create(pnlKrok4, 446)}
            Dim uw As New Label With {.Name = "lblUwagaPokrycia" & para.Item1.Name.Substring(para.Item1.Name.Length - 1),
                                      .Location = New Point(16, para.Item2), .Size = New Size(744, 36),
                                      .ForeColor = Color.FromArgb(150, 85, 0), .Visible = False}
            para.Item1.Controls.Add(uw)
            _uwagiPokrycia.Add(uw)
        Next

        ' Krok 4: szczegółowość mapy zawsze widoczna, reszta opcji w zwijanej sekcji
        grpSzczegolowosc = New GroupBox With {.Name = "grpSzczegolowosc", .Text = "Szczegółowość mapy",
                                              .Location = New Point(16, 180), .Size = New Size(744, 90)}
        lblRozmiarPiksela.Text = "Rozmiar piksela:"
        lblRozmiarPiksela.Location = New Point(14, 25)
        numRozmiarPiksela.Location = New Point(118, 22)
        numRozmiarPiksela.Size = New Size(70, 23)
        lblPikselJednostka.AutoSize = False
        lblPikselJednostka.Location = New Point(194, 25)
        lblPikselJednostka.Size = New Size(540, 17)
        lblPikselJednostka.AutoEllipsis = True
        lnkPikselZalecany = New LinkLabel With {.Name = "lnkPikselZalecany", .Location = New Point(14, 49), .Size = New Size(720, 17),
                                                .AutoEllipsis = True, .Visible = False, .LinkColor = Color.FromArgb(180, 90, 0),
                                                .ActiveLinkColor = Color.FromArgb(200, 60, 0)}
        AddHandler lnkPikselZalecany.LinkClicked, AddressOf lnkPikselZalecany_LinkClicked
        chkWieloskalowa = New CheckBox With {.Name = "chkWieloskalowa", .Location = New Point(14, 66), .Size = New Size(292, 20),
                                             .AutoEllipsis = True, .Checked = True, .Visible = False}
        AddHandler chkWieloskalowa.CheckedChanged, Sub()
                                                       If _biezacyKrok = 4 Then PrzygotujPodsumowanie()
                                                   End Sub
        ' Ortofotomapa przy zbliżeniu - stopień opcjonalny szablonu (domyślnie wyłączony: plik rośnie kilkakrotnie)
        chkOrtofotomapa = New CheckBox With {.Name = "chkOrtofotomapa", .Location = New Point(310, 66), .Size = New Size(272, 20),
                                             .AutoEllipsis = True, .Checked = False, .Visible = False}
        AddHandler chkOrtofotomapa.CheckedChanged, Sub()
                                                       If _biezacyKrok = 4 Then PrzygotujPodsumowanie()
                                                   End Sub
        btnUstawieniaSkal = New Button With {.Name = "btnUstawieniaSkal", .Text = "Ustawienia skal...", .Location = New Point(588, 62),
                                             .Size = New Size(146, 25), .Visible = False, .UseVisualStyleBackColor = True}
        AddHandler btnUstawieniaSkal.Click, AddressOf btnUstawieniaSkal_Click
        _podpowiedzi.SetToolTip(btnUstawieniaSkal, "Włączanie skal, ich rozmiar piksela, zakresy powiększeń i warstwy każdej skali (pozwala też przekształcić zwykłą mapę w wieloskalową).")
        grpSzczegolowosc.Controls.AddRange({lblRozmiarPiksela, numRozmiarPiksela, lblPikselJednostka, lnkPikselZalecany, chkWieloskalowa, chkOrtofotomapa, btnUstawieniaSkal})
        pnlKrok4.Controls.Add(grpSzczegolowosc)
        lblFormatAtlasu = New Label With {.Name = "lblFormatAtlasu", .Text = "Format zapisu w oknie Atlasu:",
                                          .Location = New Point(14, 20), .AutoSize = True, .Visible = False}
        cboFormatAtlasu = New ComboBox With {.Name = "cboFormatAtlasu", .DropDownStyle = ComboBoxStyle.DropDownList,
                                             .Location = New Point(14, 38), .Width = 240, .Visible = False}
        cboFormatAtlasu.Items.AddRange({"PDF (jeden plik)", "Obrazy JPEG (folder)", "Obrazy PNG (folder)"})
        cboFormatAtlasu.SelectedIndex = Math.Max(0, Math.Min(2, Ustawienia.AtlasFormatZapisu))
        AddHandler cboFormatAtlasu.SelectedIndexChanged, Sub()
                                                              Ustawienia.AtlasFormatZapisu = cboFormatAtlasu.SelectedIndex
                                                          End Sub
        lblFormatWydruku = New Label With {.Name = "lblFormatWydruku", .Text = "Format:", .Location = New Point(14, 22), .AutoSize = True, .Visible = False}
        cboFormatWydruku = New ComboBox With {.Name = "cboFormatWydruku", .DropDownStyle = ComboBoxStyle.DropDownList,
                                              .Location = New Point(66, 18), .Width = 282, .Visible = False}
        cboFormatWydruku.Items.AddRange({"Obraz JPEG (.jpg) - lekki do druku", "Obraz PNG (.png) - bezstratny", "GeoTIFF (.tif) - z georeferencją"})
        cboFormatWydruku.SelectedIndex = 0
        AddHandler cboFormatWydruku.SelectedIndexChanged, Sub()
                                                               If _biezacyKrok = 4 Then OdswiezPodsumowanie()
                                                           End Sub
        lblFormatRastraCad = New Label With {.Name = "lblFormatRastraCad", .Text = "Podkład:", .Location = New Point(14, 22), .AutoSize = True, .Visible = False}
        cboFormatRastraCad = New ComboBox With {.Name = "cboFormatRastraCad", .DropDownStyle = ComboBoxStyle.DropDownList,
                                                .Location = New Point(68, 18), .Width = 280, .Visible = False}
        cboFormatRastraCad.Items.AddRange({"JPEG (.jpg + .jpgw) – zalecany do CAD", "PNG (.png + .pngw) – bezstratny", "GeoTIFF (.tif + .tfw) – bezstratny"})
        cboFormatRastraCad.SelectedIndex = 0
        AddHandler cboFormatRastraCad.SelectedIndexChanged, Sub()
                                                                  If _biezacyKrok = 4 Then OdswiezPodsumowanie()
                                                              End Sub
        grpZapis.Controls.AddRange({lblFormatAtlasu, cboFormatAtlasu, lblFormatWydruku, cboFormatWydruku, lblFormatRastraCad, cboFormatRastraCad})
        txtSciezkaDocelowa.Top = 34
        txtSciezkaDocelowa.AccessibleName = "Ścieżka pliku mapy"
        btnPrzegladajDocelowy.Top = 33
        lblFormatInfo.Top = 61
        lblFormatInfo.Height = 16
        lblFormatInfo.AutoEllipsis = True

        lnkZaawansowane = New LinkLabel With {.Name = "lnkZaawansowane", .Location = New Point(16, 275), .Size = New Size(0, 0), .Visible = False}
        pnlKrok4.Controls.Add(lnkZaawansowane)

        grpZaawansowane.Text = ""
        grpZaawansowane.AccessibleName = "Opcje zaawansowane"
        grpZaawansowane.Location = New Point(16, 281)
        grpZaawansowane.Size = New Size(744, 153)
        grpZaawansowane.Visible = True
        ' Korekta: pole wyboru i przycisk okna korekty (aktywny tylko po zaznaczeniu opcji); lista profili ukryta
        chkKorektaObrazu.Text = "Korekta obrazu"
        chkKorektaObrazu.AutoSize = True
        chkKorektaObrazu.Location = New Point(16, 22)
        btnDostosujKorekte.Text = "Korekta obrazu..."
        btnDostosujKorekte.Location = New Point(150, 17)
        btnDostosujKorekte.Size = New Size(150, 26)
        btnDostosujKorekte.Enabled = chkKorektaObrazu.Checked
        lblProfilKorekty = New Label With {.Name = "lblProfilKorekty", .AutoSize = False, .Location = New Point(310, 23),
                                           .Size = New Size(420, 18), .ForeColor = Color.FromArgb(70, 70, 70), .AutoEllipsis = True}
        grpZaawansowane.Controls.Add(lblProfilKorekty)
        lblProfil.Visible = False
        cboProfilKorekty.Visible = False
        _podpowiedzi.SetToolTip(chkKorektaObrazu, "Włącz korektę obrazu (kontrast, wyostrzenie, filtr MIP), aby aktywować podgląd i wybór profilu.")
        _podpowiedzi.SetToolTip(btnDostosujKorekte, "Okno korekty obrazu: profil (np. Garmin MIP), suwaki i podgląd; przycisk 'Resetuj korektę' przywraca obraz bez zmian.")
        chkWlasnyZoom.Text = "Własny zakres powiększeń kafli:"
        chkWlasnyZoom.Location = New Point(16, 52)
        lblZoomMin.Location = New Point(330, 54)
        numZoomMin.Location = New Point(398, 51)
        lblZoomMax.Location = New Point(465, 54)
        numZoomMax.Location = New Point(535, 51)
        lblDrawOrder.Location = New Point(16, 82)
        numDrawOrder.Location = New Point(290, 79)
        chkPodzialTomow.Location = New Point(375, 81)
        lblUkladCad.Location = New Point(16, 82)
        cboUkladCad.Location = New Point(175, 79)
        lblCadInfo.Location = New Point(400, 77)
        lblCadInfo.AutoSize = False
        lblCadInfo.Size = New Size(334, 28)
        lblCadInfo.Text = "1 j. = 1 m; obrys i opis na warstwach MAPOTERO_..."
        _podpowiedzi.SetToolTip(lblCadInfo, "Osie X/Y zamieniane są automatycznie (X = wschód, Y = północ, 1 jednostka = 1 m). Rysunek DXF zapisuje ścieżkę względną do rastra (.\nazwa).")
        btnOtworzWieloskalowy.Location = New Point(16, 110)
        btnOtworzWieloskalowy.Size = New Size(280, 26)
        lblWieloskalowyOpis.Location = New Point(305, 110)
        lblWieloskalowyOpis.Size = New Size(430, 28)

        ' Krok 5: ponawianie, automat uzupełniania, przyczyna błędu, wskazówka wgrania, kolejna mapa
        lblSzczegolyPostepu.Location = New Point(40, 82)
        lblSzczegolyPostepu.Size = New Size(694, 38)
        pbPostep.Location = New Point(40, 122)
        pbPostep.Size = New Size(694, 24)
        btnPrzerwij.Location = New Point(40, 154)
        btnPrzerwij.Size = New Size(110, 30)

        btnPonow = New Button With {.Name = "btnPonow", .Text = "Ponów pobieranie", .Location = New Point(160, 154),
                                    .Size = New Size(220, 30), .Visible = False, .UseVisualStyleBackColor = True}
        AddHandler btnPonow.Click, AddressOf btnPonow_Click
        pnlKrok5.Controls.Add(btnPonow)
        _podpowiedzi.SetToolTip(btnPonow, "Pobiera tylko brakujące segmenty (już pobrane zostają) i ponownie tworzy plik mapy.")

        chkAutoUzupelnianie = New CheckBox With {
            .Name = "chkAutoUzupelnianie",
            .Text = "Automatycznie uzupełniaj brakujące segmenty (wolniej, 1–2 wątki)",
            .Checked = True,
            .AutoSize = True,
            .Location = New Point(392, 159)
        }
        pnlKrok5.Controls.Add(chkAutoUzupelnianie)
        _podpowiedzi.SetToolTip(chkAutoUzupelnianie, "Po niepełnym pobraniu program sam odczekuje chwilę i próbuje dociągnąć brakujące segmenty z mniejszą równoległością i dłuższym limitem czasu.")

        lblPrzyczynaBledu = New Label With {
            .Name = "lblPrzyczynaBledu",
            .Location = New Point(40, 188),
            .Size = New Size(694, 24),
            .ForeColor = Color.FromArgb(150, 55, 0),
            .Font = New Font("Segoe UI", 8.5!),
            .Visible = False
        }
        pnlKrok5.Controls.Add(lblPrzyczynaBledu)

        pnlSukces.Size = New Size(694, 222)
        lblSukcesTytul.Location = New Point(0, 4)
        lblSukcesPlik.Location = New Point(2, 34)
        lblSukcesPlik.Size = New Size(690, 36)
        lblSukcesWskazowka = New Label With {.Name = "lblSukcesWskazowka", .Location = New Point(2, 72), .Size = New Size(690, 36),
                                             .ForeColor = Color.FromArgb(16, 44, 87), .Font = New Font("Segoe UI", 9.0!)}
        lblSukcesUwaga = New Label With {.Name = "lblSukcesUwaga", .Location = New Point(2, 108), .Size = New Size(690, 36),
                                         .ForeColor = Color.FromArgb(180, 90, 0), .Visible = False}
        btnPokazWFolderze.Location = New Point(2, 146)
        btnPokazWFolderze.Size = New Size(140, 32)
        btnWyslijNaTelefon = New Button With {.Name = "btnWyslijNaTelefon", .Text = "Wyślij na telefon...", .Location = New Point(148, 146),
                                              .Size = New Size(155, 32), .UseVisualStyleBackColor = True, .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold)}
        AddHandler btnWyslijNaTelefon.Click, AddressOf btnWyslijNaTelefon_Click
        _podpowiedzi.SetToolTip(btnWyslijNaTelefon, "Prześlij wygenerowaną mapę bezpośrednio na telefon przez lokalną sieć Wi-Fi za pomocą kodu QR.")

        btnOtworzMape = New Button With {.Name = "btnOtworzMape", .Text = "Otwórz mapę", .Location = New Point(310, 146),
                                         .Size = New Size(110, 32), .UseVisualStyleBackColor = True, .Visible = False}
        AddHandler btnOtworzMape.Click, AddressOf btnOtworzMape_Click
        _podpowiedzi.SetToolTip(btnOtworzMape, "Otwiera plik mapy w programie przypisanym w Windows (np. GeoTIFF w QGIS, KMZ w Google Earth).")

        btnZaladujDoProgramu.Location = New Point(2, 182)
        btnZaladujDoProgramu.Size = New Size(240, 32)

        btnNowaMapa = New Button With {.Name = "btnNowaMapa", .Text = "Utwórz kolejną mapę", .Location = New Point(248, 182),
                                       .Size = New Size(160, 32), .UseVisualStyleBackColor = True}
        AddHandler btnNowaMapa.Click, AddressOf btnNowaMapa_Click

        pnlSukces.Controls.AddRange({lblSukcesWskazowka, lblSukcesUwaga, btnWyslijNaTelefon, btnNowaMapa, btnOtworzMape})

        pnlKroki = New Panel With {.Name = "pnlKroki"}

        _podpowiedzi.SetToolTip(numRozmiarPiksela, "Ile metrów terenu przypada na jeden piksel mapy. Mniejsza wartość - więcej szczegółów i większy plik.")
        _podpowiedzi.SetToolTip(tbCieniowanie, "Krycie warstw tej grupy: 0% - niewidoczne, 100% - pełne.")
        _podpowiedzi.SetToolTip(tbRegulacja2, "Krycie warstw tej grupy: 0% - niewidoczne, 100% - pełne.")
        _podpowiedzi.SetToolTip(btnPrzegladajDocelowy, "Wybierz folder i nazwę pliku mapy.")
        ' Profil wysokościowy wczytanej trasy (okno profilu NMT z tym samym plikiem)
        btnProfilTrasy = New Button With {.Name = "btnProfilTrasy", .Text = "Profil...", .Location = New Point(368, 4), .Size = New Size(80, 28),
                                          .UseVisualStyleBackColor = True, .Enabled = False}
        AddHandler btnProfilTrasy.Click, AddressOf btnProfilTrasy_Click
        btnWybierzTrase.Parent.Controls.Add(btnProfilTrasy)
        _podpowiedzi.SetToolTip(btnProfilTrasy, "Profil wysokościowy wczytanej trasy z numerycznego modelu terenu (NMT GUGiK).")
        _podpowiedzi.SetToolTip(btnWybierzTrase, "Wskaż plik GPX, KML lub KMZ - albo przeciągnij go myszą na okno kreatora.")
        ' Obszar miejscowości: promień albo prostokąt otaczający miejscowość z wyszukiwarki (lista szersza, pole wyszukiwania węższe)
        txtSzukajMiejsca.Width = 190
        lblPromien.Left = 194
        cboPromien.Left = 248
        cboPromien.Width = 98
        cboPromien.Items.Add(ObszarKreatora.OpcjaGranic)
        _podpowiedzi.SetToolTip(cboPromien, "Promień wokół wybranego miejsca albo '" & ObszarKreatora.OpcjaGranic & "' - prostokąt otaczający miejscowość z wyszukiwarki (dla adresu co najmniej 1 km).")
        _podpowiedzi.SetToolTip(txtSzukajMiejsca, "Nazwa miejscowości, adres albo współrzędne punktu, np. 50.0614, 19.9366 lub 50°03'41""N 19°56'12""E (WGS84)," & vbCrLf &
                                                  "albo X Y w PL-1992 / PL-2000 (X - północ). Obszar wokół punktu wyznacza promień obok." & vbCrLf &
                                                  "Działka: identyfikator TERYT (np. 121901_1.0001.123/4) albo 'działka Wieliczka 123/4' - obszar to działka z pasem 150 m.")
        UstawWidocznoscZaawansowanych()
    End Sub

    Private Sub UstawWidocznoscZaawansowanych()
        grpZaawansowane.Visible = _trybZaawansowany
        lnkZaawansowane.Visible = True
        lnkZaawansowane.Text = If(_trybZaawansowany, "−  Opcje zaawansowane", "+  Opcje zaawansowane")
        UlozKreator()
    End Sub

    Private Sub InicjalizujStanPoczatkowy()
        ' Pola XY przechowują zaznaczenie przed zaokrągleniem do segmentów.
        If _form1 IsNot Nothing Then
            Dim z = ZasiegZOknaGlownego()
            If z.Poprawny Then
                _obszarZOknaGlownego = True
                _obszarDoPotwierdzenia = Not _form1.CzyZasiegZaznaczonyMysza()
                _wybranyZasiegZMapy = z
                _wybranyZasieg = z
                AktualizujStatusZaznaczeniaNaMapie()
                rbObszarMapa.Checked = True
            End If
        End If

        ' Cel wybrany przy poprzednim otwarciu kreatora
        If _ostatniCel.HasValue Then
            Select Case _ostatniCel.Value
                Case CelMapy.OdbiornikGarmin : rbCelGarmin.Checked = True
                Case CelMapy.WydrukKomputer : rbCelWydruk.Checked = True
                Case CelMapy.ProjektCadGis : rbCelCadGis.Checked = True
                Case CelMapy.ProjektCad : rbCelCad.Checked = True
                Case Else : rbCelTelefon.Checked = True
            End Select
            _wybranyCel = _ostatniCel.Value
        End If

        OdswiezListeSzablonow()
    End Sub

    ''' <summary>
    ''' Wypełnia listę stylów dla bieżącego celu i zaznacza poprzednio wybrany styl (dawniej powrót z kroku 3 zaznaczał
    ''' zawsze pierwszy styl i kasował warstwy dostosowane przez użytkownika).
    ''' </summary>
    Private Sub OdswiezListeSzablonow()
        Dim idDoZaznaczenia = If(_styl.Szablon IsNot Nothing, _styl.Szablon.Id, _ostatniSzablonId)
        lstSzablony.BeginUpdate()
        lstSzablony.Items.Clear()
        For Each s In ZarzadcaSzablonow.PobierzDlaCelu(_wybranyCel)
            lstSzablony.Items.Add(s)
        Next
        lstSzablony.EndUpdate()
        _celListy = _wybranyCel
        If lstSzablony.Items.Count = 0 Then Exit Sub
        Dim style = lstSzablony.Items.Cast(Of SzablonMapy)().ToList()
        Dim indeks = style.FindIndex(Function(s) String.Equals(s.Id, idDoZaznaczenia, StringComparison.OrdinalIgnoreCase))
        If indeks < 0 AndAlso _wybranyCel = CelMapy.ProjektCad Then indeks = style.FindIndex(Function(s) s.Id = "cad_dzialka")
        lstSzablony.SelectedIndex = Math.Max(0, indeks)
        If _poczatkowyPlanWlasny IsNot Nothing AndAlso _styl.Szablon IsNot Nothing AndAlso
           String.Equals(_styl.Szablon.Id, idDoZaznaczenia, StringComparison.OrdinalIgnoreCase) Then
            _styl.PlanWlasny = _poczatkowyPlanWlasny
            _poczatkowyPlanWlasny = Nothing
            PokazSzczegolySzablonu(_styl.Szablon, True)
        End If
    End Sub

    ''' <param name="zachowajUstawienia">True - ten sam styl wybrany ponownie (np. po powrocie z kroku 3): suwak cieniowania
    ''' zachowuje wartość ustawioną przez użytkownika.</param>
    Private Sub PokazSzczegolySzablonu(s As SzablonMapy, Optional zachowajUstawienia As Boolean = False)
        _styl.Szablon = s
        If s Is Nothing Then Exit Sub

        ' Bez piktogramu: etykieta (GDI) pokazywała emoji jako pusty prostokąt, lista stylów rysuje je poprawnie
        lblNazwaSzablonu.Text = s.Nazwa
        lblOpisSzablonu.Text = s.Opis

        lblSkladnikiSzablonu.Text = _styl.OpisSkladu()
        grpSzczegolySzablonu.Text = If(String.IsNullOrWhiteSpace(s.Kategoria), "Wybrany styl i warstwy", s.Kategoria & " · warstwy stylu")
        _podpowiedzi.SetToolTip(lblOpisSzablonu, s.Opis)
        _podpowiedzi.SetToolTip(lblSkladnikiSzablonu, lblSkladnikiSzablonu.Text)
        btnSkaleStylu.Text = _styl.EtykietaPrzyciskuSkal()
        Dim skaleAktywne = (_wybranyCel <> CelMapy.WydrukKomputer AndAlso _wybranyCel <> CelMapy.ProjektCad)
        btnSkaleStylu.Enabled = skaleAktywne
        If btnWybierzWOknoGlownym IsNot Nothing Then btnWybierzWOknoGlownym.Visible = _styl.CzyWlasnyZestaw
        _podpowiedzi.SetToolTip(btnSkaleStylu, If(skaleAktywne,
                                                  "Konfiguracja skal mapy wieloskalowej (dodawanie i edycja stopni skali oraz ich warstw).",
                                                  "Mapy wieloskalowe dotyczą formatów kafelkowych (telefon, Garmin, GIS). Dla wydruku i CAD używana jest jedna skala."))
        OdswiezSkalePodgladu()

        ' Suwaki krycia grup warstw: ze szablonu (krycie proporcjonalne w stopniach skali) albo z zestawu własnego
        Dim wykryte = _styl.UstawRegulacje(zachowajUstawienia)
        Dim wiersze = {Tuple.Create(lblCieniowanieOpis, tbCieniowanie, lblCieniowanieWartosc), Tuple.Create(lblRegulacja2, tbRegulacja2, lblRegulacjaWartosc2)}
        For k = 0 To wiersze.Length - 1
            Dim widoczny = k < wykryte.Count
            wiersze(k).Item1.Visible = widoczny
            wiersze(k).Item2.Visible = widoczny
            wiersze(k).Item3.Visible = widoczny
            _rodzajeWierszy(k) = If(widoczny, wykryte(k).Key, RodzajRegulacji.Brak)
            If widoczny Then
                Dim r = wykryte(k).Key
                If Not _styl.Regulacje.ContainsKey(r) Then _styl.Regulacje(r) = wykryte(k).Value
                wiersze(k).Item1.Text = ZarzadcaSzablonow.NazwaRegulacji(r) & ":"
                wiersze(k).Item2.Value = Math.Max(0, Math.Min(100, _styl.Regulacje(r)))
                wiersze(k).Item3.Text = _styl.Regulacje(r) & "%"
            End If
        Next

        ' Pola wyboru grup warstw (np. zabytki archeologiczne / nieruchome) - wiersz pod suwakami
        For Each cb In _polaGrup
            grpSzczegolySzablonu.Controls.Remove(cb)
            cb.Dispose()
        Next
        _polaGrup.Clear()
        Dim x = 14
        For Each g In _styl.GrupyDoWyboru()
            Dim nazwaGrupy = g
            Dim cb As New CheckBox With {.Name = "chkGrupa" & _polaGrup.Count, .Text = g, .AutoSize = True, .Location = New Point(x, 145),
                                         .Checked = Not _styl.WylaczoneGrupy.Contains(g)}
            AddHandler cb.CheckedChanged, Sub()
                                              If cb.Checked Then _styl.WylaczoneGrupy.Remove(nazwaGrupy) Else _styl.WylaczoneGrupy.Add(nazwaGrupy)
                                              OdswiezPodgladStyluAsync()
                                          End Sub
            grpSzczegolySzablonu.Controls.Add(cb)
            _polaGrup.Add(cb)
            x += TextRenderer.MeasureText(g, cb.Font).Width + 34
        Next
        ' Uwaga o dostępności warstw dopiero po wybraniu stylu.
        For Each uw In {_uwagiPokrycia(0), _uwagiPokrycia(2)}
            uw.Text = s.UwagaPokrycia
            uw.Visible = Not String.IsNullOrEmpty(s.UwagaPokrycia) AndAlso _styl.ZestawNiestandardowy Is Nothing
        Next
        If _biezacyKrok = 3 AndAlso Not _zmianaKroku Then
            UlozKreator()
            OdswiezPodgladStyluAsync()
        End If
    End Sub

    Private Sub OdswiezSkalePodgladu()
        cboSkalaPodgladu.Items.Clear()
        cboSkalaPodgladu.Items.Add("Podgląd: auto")
        cboSkalaPodgladu.Items.AddRange(_styl.StopniePodgladu().Cast(Of Object)().ToArray())
        cboSkalaPodgladu.Visible = cboSkalaPodgladu.Items.Count > 1
        cboSkalaPodgladu.SelectedIndex = Math.Max(0, If(_stopienPodgladu Is Nothing, 0, cboSkalaPodgladu.Items.IndexOf(_stopienPodgladu)))
        _stopienPodgladu = TryCast(cboSkalaPodgladu.SelectedItem, StopienSkali)
    End Sub

    ''' <summary>Zmiana suwaka w wierszu <paramref name="wiersz"/> - natychmiastowe złożenie podglądu z warstw w buforze.</summary>
    Private Sub ZmienRegulacje(wiersz As Integer, wartosc As Integer)
        Dim r = _rodzajeWierszy(wiersz)
        If r = RodzajRegulacji.Brak Then Exit Sub
        _styl.Regulacje(r) = wartosc
        If wiersz = 0 Then lblCieniowanieWartosc.Text = wartosc & "%" Else lblRegulacjaWartosc2.Text = wartosc & "%"
        If _styl.Szablon Is Nothing Then Exit Sub
        Dim zestaw = _styl.UtworzZestaw(_pikselPodgladuStylu, _stopienPodgladu)
        Dim staraBaza = _bazaPodgladuStylu
        _bazaPodgladuStylu = _silnikPodgladuStylu.ZlozObraz(zestaw)
        staraBaza?.Dispose()
        _ostatniaProbkaBmp?.Dispose()
        _ostatniaProbkaBmp = If(_bazaPodgladuStylu IsNot Nothing, New Bitmap(_bazaPodgladuStylu), Nothing)
        ZapiszMiniatureStylu()
        ZastosujZoomStylu()
    End Sub

    Private Sub UstawKrok(krok As Integer)
        If krok <> 2 Then
            AnulujWyszukiwanieMiejsc()
            PrzerwijEdycjeGranic()
        End If
        If krok <> 3 Then _ctsPodgladStylu?.Cancel()
        _biezacyKrok = krok
        btnDalej.Enabled = True
        If _prawaKolumna IsNot Nothing Then _prawaKolumna.Visible = krok >= 2 AndAlso krok <= 4

        pnlKrok1.Visible = (krok = 1)
        pnlKrok3.Visible = (krok = 2)
        pnlKrok2.Visible = (krok = 3)
        pnlKrok4.Visible = (krok = 4)
        pnlKrok5.Visible = (krok = 5)

        _zmianaKroku = True
        Try
            Select Case krok
                Case 1
                    lblTytulKroku.Text = "Do czego potrzebujesz mapy?"
                    lblPodtytulKroku.Text = "Kreator dobierze format i ustawienia do wybranego celu."
                    btnDalej.Text = "Dalej: wybierz obszar"
                    btnWstecz.Enabled = False
                    btnDalej.Visible = True
                    btnGeneruj.Visible = False
                    If btnDodajDoKolejki IsNot Nothing Then btnDodajDoKolejki.Visible = False
                    btnAnuluj.Text = "Anuluj"
                    btnAnuluj.Enabled = True
                    AcceptButton = btnDalej

                Case 2
                    lblTytulKroku.Text = "Wybierz obszar mapy"
                    lblPodtytulKroku.Text = "Wyszukaj miejsce, zaznacz prostokąt lub wczytaj trasę."
                    btnDalej.Text = "Dalej: wybierz styl"
                    AktualizujStatusZaznaczeniaNaMapie()
                    btnWstecz.Enabled = True
                    btnDalej.Visible = True
                    btnGeneruj.Visible = False
                    If btnDodajDoKolejki IsNot Nothing Then btnDodajDoKolejki.Visible = False
                    btnAnuluj.Text = "Anuluj"
                    btnAnuluj.Enabled = True
                    ' Enter w polu wyszukiwania uruchamia szukanie, a nie przejście dalej
                    AcceptButton = Nothing
                    If Not _celListy.HasValue OrElse _celListy.Value <> _wybranyCel Then OdswiezListeSzablonow()

                Case 3
                    lblTytulKroku.Text = "Wybierz styl mapy"
                    lblPodtytulKroku.Text = NazwaAktywnegoObszaru() & " • " & ObszarKreatora.FormatujWymiary(_wybranyZasieg)
                    btnDalej.Text = "Dalej: sprawdź zapis"
                    btnWstecz.Enabled = True
                    btnDalej.Visible = True
                    btnGeneruj.Visible = False
                    If btnDodajDoKolejki IsNot Nothing Then btnDodajDoKolejki.Visible = False
                    btnAnuluj.Text = "Anuluj"
                    btnAnuluj.Enabled = True
                    AcceptButton = btnDalej
                    If Not _celListy.HasValue OrElse _celListy.Value <> _wybranyCel Then OdswiezListeSzablonow()
                    If _styl.Szablon IsNot Nothing Then PokazSzczegolySzablonu(_styl.Szablon, zachowajUstawienia:=True)
                    ' Nowy obszar - podgląd wraca na jego środek w skali szczegółowej stylu
                    Dim srodek As PunktXY? = If(_wybranyZasieg.Poprawny, _wybranyZasieg.Srodek, CType(Nothing, PunktXY?))
                    If Not Nullable.Equals(srodek, _srodekPodgladuStylu) Then
                        WyczyscMiniaturyStylow()
                        WyczyscBazePodgladuStylu()
                        _srodekPodgladuStylu = srodek
                        _wlasnyPunktStylu = Nothing
                        _indeksZoomuStylu = IndeksZoomu1do1
                        _calyObszarStylu = False
                        _deltaPrzeciaganiaStylu = Point.Empty
                        _bazaPrzeciaganiaStylu = Point.Empty
                    End If

                Case 4
                    lblTytulKroku.Text = "Sprawdź i zapisz mapę"
                    lblPodtytulKroku.Text = "Sprawdź zasięg na mapie oraz miejsce zapisu."
                    btnWstecz.Enabled = True
                    btnDalej.Visible = False
                    btnGeneruj.Visible = True
                    If btnDodajDoKolejki IsNot Nothing Then btnDodajDoKolejki.Visible = Not CzyTrybAtlasu() AndAlso _wybranyCel <> CelMapy.ProjektCad
                    btnAnuluj.Text = "Anuluj"
                    btnAnuluj.Enabled = True
                    AcceptButton = btnGeneruj
                    PrzygotujPodsumowanie()

                Case 5
                    lblTytulKroku.Text = "Tworzenie mapy"
                    lblPodtytulKroku.Text = "Pobieranie danych z serwerów i zapis pliku mapy."
                    btnWstecz.Enabled = False
                    btnDalej.Visible = False
                    btnGeneruj.Visible = False
                    If btnDodajDoKolejki IsNot Nothing Then btnDodajDoKolejki.Visible = False
                    btnAnuluj.Text = "Zamknij"
                    btnAnuluj.Enabled = False
                    AcceptButton = Nothing
            End Select
        Finally
            _zmianaKroku = False
        End Try
        UlozKreator()
        If _biezacyKrok = 2 Then OdswiezWyborObszaru()
        If Visible Then OdswiezPodgladBiezacegoKroku()
    End Sub

#Region "Krok 4: podsumowanie"

    ''' <summary>
    ''' Odświeża krok 4. Ustawienia domyślne (piksel, wariant, korekta, zakres powiększeń) stosuje tylko przy zmianie celu
    ''' lub stylu, a przy zmianie piksela czy wariantu przelicza jedynie szacunki, format i ścieżkę.
    ''' </summary>
    Private Sub PrzygotujPodsumowanie()
        If _wTrakciePodsumowania Then Exit Sub
        _wTrakciePodsumowania = True
        Try
            Dim klucz = _styl.KluczDomyslnych(_wybranyCel)
            If klucz <> _kluczDomyslnych Then
                _kluczDomyslnych = klucz
                ZastosujUstawieniaDomyslne()
            End If
            OdswiezPodsumowanie()
        Finally
            _wTrakciePodsumowania = False
        End Try
    End Sub

    Private Sub ZastosujUstawieniaDomyslne()
        Dim siatkaOkna = If(_styl.CzyWlasnyZestaw AndAlso _form1 IsNot Nothing, _form1.BiezacaSiatka(), Nothing)
        UstawPiksel(_styl.PikselDomyslny(If(siatkaOkna IsNot Nothing, PikselOknaWMetrach(siatkaOkna.RozmiarPiksela), 0)))

        Dim wielo = ZarzadcaSzablonow.ZalecanyWariantWielopoziomowy(_wybranyCel)
        rbWariantWielopoziomowy.Checked = wielo
        rbWariantPojedynczy.Checked = Not wielo
        If rbWariantAtlas IsNot Nothing Then rbWariantAtlas.Checked = False
        If cboFormatAtlasu IsNot Nothing Then
            cboFormatAtlasu.SelectedIndex = Math.Max(0, Math.Min(2, Ustawienia.AtlasFormatZapisu))
        End If

        chkWlasnyZoom.Checked = False
        chkWieloskalowa.Checked = True
        chkOrtofotomapa.Checked = False
    End Sub

    Private Function CzyTrybAtlasu() As Boolean
        Return _wybranyCel = CelMapy.WydrukKomputer AndAlso rbWariantAtlas IsNot Nothing AndAlso rbWariantAtlas.Checked
    End Function

    Private Sub UstawPiksel(piksel As Double)
        numRozmiarPiksela.Value = CDec(Math.Max(CDbl(numRozmiarPiksela.Minimum), Math.Min(CDbl(numRozmiarPiksela.Maximum), Math.Round(piksel, 2))))
    End Sub

    Private Function CzyCadZLisp() As Boolean
        Return _wybranyCel = CelMapy.ProjektCad AndAlso rbWariantWielopoziomowy.Checked
    End Function

    Private Function FormatArkuszaCad(korytarz As Korytarz) As FormatArkusza
        If cboFormatRastraCad IsNot Nothing Then
            Select Case cboFormatRastraCad.SelectedIndex
                Case 0 : Return FormatArkusza.Jpeg
                Case 1 : Return FormatArkusza.Png
                Case Else : Return FormatArkusza.GeoTiff
            End Select
        End If
        Return FormatArkusza.Jpeg
    End Function

    Private Function FormatArkuszaWydruku(korytarz As Korytarz) As FormatArkusza
        If _wybranyCel = CelMapy.ProjektCad Then Return FormatArkuszaCad(korytarz)
        If _wybranyCel = CelMapy.WydrukKomputer AndAlso cboFormatWydruku IsNot Nothing Then
            Select Case cboFormatWydruku.SelectedIndex
                Case 0 : Return FormatArkusza.Jpeg
                Case 1 : Return FormatArkusza.Png
                Case Else : Return If(korytarz Is Nothing, FormatArkusza.GeoTiffJpeg, FormatArkusza.GeoTiff)
            End Select
        End If
        Return If(korytarz Is Nothing, FormatArkusza.GeoTiffJpeg, FormatArkusza.GeoTiff)
    End Function

    Private Function RozszerzenieDlaWyboru() As String
        If _wybranyCel = CelMapy.ProjektCad Then Return ".dxf"
        If _wybranyCel = CelMapy.WydrukKomputer AndAlso Not CzyTrybAtlasu() AndAlso _formatDocelowy = RodzajEksportu.GeoTiff AndAlso cboFormatWydruku IsNot Nothing Then
            Select Case cboFormatWydruku.SelectedIndex
                Case 0 : Return ".jpg"
                Case 1 : Return ".png"
                Case Else : Return ".tif"
            End Select
        End If
        Return ZarzadcaSzablonow.RozszerzenieDlaRodzaju(_formatDocelowy)
    End Function

    Private Sub OdswiezPodsumowanie()
        Dim piksel = CDbl(numRozmiarPiksela.Value)
        Dim korytarz = PobierzEfektywnyKorytarz()
        Dim trybAtlasu = CzyTrybAtlasu()
        Dim pokazSkaleWydruku = PodsumowanieKreatora.CzyPokazacSkaleWydruku(_wybranyCel, trybAtlasu)
        Dim wydruk = (_wybranyCel = CelMapy.WydrukKomputer)
        Dim cad = (_wybranyCel = CelMapy.ProjektCad)
        If wydruk AndAlso rbWariantWielopoziomowy.Checked Then
            rbWariantPojedynczy.Checked = True
        End If
        If cad AndAlso Not _ukladCadWybranyRecznie AndAlso Not _ustawiamUkladCad Then
            Dim srodekLon = If(_wybranyZasieg.Poprawny, UkladWspolrzednych.PL1992.DoWgs84(_wybranyZasieg.Srodek).Dlugosc, 19.0)
            Dim sug = UkladWspolrzednych.SugerujStrefaPl2000(srodekLon)
            _ustawiamUkladCad = True
            Try
                cboUkladCad.SelectedIndex = If(sug.Epsg >= 2176 AndAlso sug.Epsg <= 2179, sug.Epsg - 2176, 4)
            Finally
                _ustawiamUkladCad = False
            End Try
        End If
        Dim ukladEfektywny = PobierzWybranyUklad()
        _formatDocelowy = If(trybAtlasu, RodzajEksportu.GeoTiff, ZarzadcaSzablonow.DopasujFormatDocelowy(_wybranyCel, rbWariantWielopoziomowy.Checked))
        Dim zestaw = _styl.UtworzZestaw(piksel)
        Dim szerokoscGeo = ObszarKreatora.SzerokoscGeo(_wybranyZasieg)

        rbWariantWielopoziomowy.Visible = Not wydruk
        If rbWariantAtlas IsNot Nothing Then rbWariantAtlas.Visible = wydruk

        ' Mapa wieloskalowa: MBTiles (kompilator łączy osobno pobrane stopnie skali), SQLiteDB i JNX (każdy poziom ze źródła swojej skali)
        Dim mozliwaWieloskalowa = Not trybAtlasu AndAlso _styl.MozliwaWieloskalowa(_formatDocelowy)
        chkWieloskalowa.Visible = mozliwaWieloskalowa
        btnUstawieniaSkal.Visible = Not trybAtlasu AndAlso StylKreatora.FormatWieloskalowy(_formatDocelowy)
        Dim wieloskalowa = Not trybAtlasu AndAlso CzyWieloskalowaAktywna()
        btnUstawieniaSkal.Enabled = If(mozliwaWieloskalowa, wieloskalowa, True)
        ' Własny plan skal ma własne piksele - pole piksela nie zmienia wtedy mapy wieloskalowej
        numRozmiarPiksela.Enabled = Not (wieloskalowa AndAlso _styl.PlanWlasny IsNot Nothing)
        btnUstawieniaSkal.Text = _styl.EtykietaPrzyciskuSkal()
        ' Własny plan skal sam decyduje o ortofotomapie (wiersz w oknie „Ustawienia skal”)
        Dim opcjonalny = If(_styl.Szablon IsNot Nothing, _styl.Szablon.StopienOpcjonalny, Nothing)
        _ortofotomapaMozliwa = mozliwaWieloskalowa AndAlso opcjonalny IsNot Nothing
        chkOrtofotomapa.Visible = _ortofotomapaMozliwa
        chkOrtofotomapa.Enabled = wieloskalowa AndAlso _styl.PlanWlasny Is Nothing
        If _ortofotomapaMozliwa Then
            Dim planBezOrto = _styl.PlanAutomatyczny(piksel, szerokoscGeo, False, KrotszyBokObszaru())
            Dim zOrto = ZarzadcaSzablonow.PlanStopniaOpcjonalnego(_styl.Szablon, planBezOrto, szerokoscGeo)
            chkOrtofotomapa.Text = PodsumowanieKreatora.OpisOrtofotomapy(zOrto)
            _podpowiedzi.SetToolTip(chkOrtofotomapa, "Na największych powiększeniach, na których mapa byłaby już tylko powiększonymi pikselami," & vbCrLf &
                                    "plik pokaże zdjęcie lotnicze ze szlakami (piksel " & opcjonalny.Piksel.ToString("0.##") & " m)." & vbCrLf &
                                    "Plik i czas pobierania rosną kilkakrotnie - szacunek poniżej uwzględnia ortofotomapę." &
                                    If(zOrto Is Nothing, vbCrLf & "Przy obecnym rozmiarze piksela mapa jest już równie dokładna - ortofotomapa nie zostanie dodana.", ""))
        End If
        Dim plan = If(wieloskalowa, PlanBiezacy(), Nothing)
        If mozliwaWieloskalowa Then
            chkWieloskalowa.Text = "Mapa wieloskalowa - inna mapa przy oddalaniu"
            _podpowiedzi.SetToolTip(chkWieloskalowa, PodsumowanieKreatora.OpisPlanu(PlanBiezacy()))
        End If

        Dim szacunek = SzacujWynik(piksel, korytarz, plan, zestaw)
        Dim siatka = PodsumowanieKreatora.SiatkaKreatora(_wybranyZasieg, piksel)

        lblSzacunekSegmenty.Text = PodsumowanieKreatora.OpisPobierania(szacunek, If(wieloskalowa, plan.Count, 0))
        lblSzacunekRozmiar.Text = szacunek.SformatowanyPrzedzialRozmiaru()
        lblSzacunekCzas.Text = $"Od ok. {szacunek.SformatowanyCzas()}"
        lblSzacunekRozmiar.AccessibleDescription = If(trybAtlasu, "Szacowana ilość danych atlasu do pobrania", "Szacowana wielkość pliku")
        _podpowiedzi.SetToolTip(lblSzacunekRozmiar, lblSzacunekRozmiar.AccessibleDescription)
        _podpowiedzi.SetToolTip(lblSzacunekCzas, "Czas zależy od odpowiedzi źródeł. Jeden segment może wymagać wielu zapytań o kafle.")

        If Not siatka.Poprawna Then
            lblSzacunekKomunikat.Text = "Nie można utworzyć mapy: " & siatka.PowodNiepoprawnosci & ". Wróć do kroku 2 i wybierz obszar."
            lblSzacunekKomunikat.ForeColor = Color.FromArgb(200, 30, 30)
        Else
            lblSzacunekKomunikat.Text = szacunek.Ostrzezenie
            Select Case szacunek.PoziomOstrzezenia
                Case 0
                    lblSzacunekKomunikat.Text = ""
                    ' Arkusz do druku: rozmiar papieru przy tej samej rozdzielczości co skala wydruku w polu piksela
                    If cad Then
                        lblSzacunekKomunikat.Text = ukladEfektywny.Nazwa
                    ElseIf pokazSkaleWydruku Then
                        lblSzacunekKomunikat.Text = ZarzadcaSzablonow.OpisArkuszaWydruku(_wybranyZasieg.Szerokosc, _wybranyZasieg.Wysokosc, piksel) &
                                                     $" ({PodsumowanieKreatora.OpisSkaliWydruku(piksel)})"
                    End If
                    lblSzacunekKomunikat.ForeColor = Color.FromArgb(0, 130, 40)
                Case 1 : lblSzacunekKomunikat.ForeColor = Color.FromArgb(180, 110, 0)
                Case Else : lblSzacunekKomunikat.ForeColor = Color.FromArgb(200, 30, 30)
            End Select
        End If
        btnGeneruj.Enabled = siatka.Poprawna AndAlso zestaw.Liczba > 0
        btnGeneruj.Text = If(trybAtlasu, "Konfiguruj Atlas…", "Generuj mapę")
        If btnDodajDoKolejki IsNot Nothing AndAlso _biezacyKrok = 4 Then
            btnDodajDoKolejki.Visible = Not trybAtlasu AndAlso _wybranyCel <> CelMapy.ProjektCad
            btnDodajDoKolejki.Enabled = btnGeneruj.Enabled
        End If

        ' Etykiety wariantów zgodne z formatem, który faktycznie powstanie
        Select Case _wybranyCel
            Case CelMapy.TelefonTablet
                grpWariant.Text = "Format pliku dla telefonu / tabletu"
                rbWariantWielopoziomowy.Text = "MBTiles - zalecany (Locus Map, OruxMaps)"
                rbWariantPojedynczy.Text = "SQLiteDB (OsmAnd, Locus Map)"
            Case CelMapy.OdbiornikGarmin
                grpWariant.Text = "Format pliku dla odbiornika Garmin"
                rbWariantPojedynczy.Text = "Garmin KMZ (Custom Maps) - zalecany"
                rbWariantWielopoziomowy.Text = "Garmin JNX (BirdsEye) - wiele powiększeń"
            Case CelMapy.WydrukKomputer
                grpWariant.Text = "Sposób przygotowania wydruku"
                rbWariantPojedynczy.Text = "Pojedynczy obrazek (JPG, PNG, GeoTIFF)"
            Case CelMapy.ProjektCadGis
                grpWariant.Text = "Format podkładu GIS"
                rbWariantPojedynczy.Text = "Arkusz GeoTIFF w PL-1992 - zalecany"
                rbWariantWielopoziomowy.Text = "Piramida kafli MBTiles (QGIS, ArcGIS)"
            Case CelMapy.ProjektCad
                grpWariant.Text = "Pliki projektu CAD"
                rbWariantPojedynczy.Text = "Rysunek DXF + skrypt SCR – zalecany"
                rbWariantWielopoziomowy.Text = "Pakiet: DXF + skrypt SCR + program LISP (.lsp)"
        End Select

        ' Zakres powiększeń z planu skal albo dopasowany do piksela i obszaru
        Dim wieloFormat = Not trybAtlasu AndAlso ZarzadcaSzablonow.CzyFormatWielopoziomowy(_formatDocelowy)
        Dim zakres = PodsumowanieKreatora.ZakresPowiekszen(plan, piksel, szerokoscGeo, chkWlasnyZoom.Checked, KrotszyBokObszaru())
        If zakres IsNot Nothing Then
            numZoomMax.Value = Math.Max(numZoomMax.Minimum, Math.Min(numZoomMax.Maximum, zakres.Item2))
            numZoomMin.Value = Math.Max(numZoomMin.Minimum, Math.Min(numZoomMin.Maximum, zakres.Item1))
        End If
        chkWlasnyZoom.Visible = wieloFormat
        lblZoomMin.Visible = wieloFormat
        numZoomMin.Visible = wieloFormat
        lblZoomMax.Visible = wieloFormat
        numZoomMax.Visible = wieloFormat
        chkWlasnyZoom.Enabled = wieloFormat AndAlso Not wieloskalowa
        numZoomMin.Enabled = wieloFormat AndAlso chkWlasnyZoom.Checked AndAlso Not wieloskalowa
        numZoomMax.Enabled = wieloFormat AndAlso chkWlasnyZoom.Checked AndAlso Not wieloskalowa

        Dim wydrukPojedynczy = wydruk AndAlso Not trybAtlasu
        grpZapis.Text = If(trybAtlasu, "Wyjście: Atlas PDF / obrazy", "Zapis pliku wynikowego")
        If lblFormatWydruku IsNot Nothing Then lblFormatWydruku.Visible = wydrukPojedynczy
        If cboFormatWydruku IsNot Nothing Then cboFormatWydruku.Visible = wydrukPojedynczy
        If lblFormatRastraCad IsNot Nothing Then lblFormatRastraCad.Visible = cad
        If cboFormatRastraCad IsNot Nothing Then cboFormatRastraCad.Visible = cad
        btnPrzegladajDocelowy.Visible = Not trybAtlasu
        If lblFormatAtlasu IsNot Nothing Then lblFormatAtlasu.Visible = trybAtlasu
        If cboFormatAtlasu IsNot Nothing Then cboFormatAtlasu.Visible = trybAtlasu
        lblFormatInfo.Text = If(trybAtlasu,
                                "Otworzy się okno Atlasu (A5–A1, skala, siatka). Pobieranie nastąpi przy zapisie.",
                                If(cad,
                                   PodsumowanieKreatora.OpisFormatuCad(FormatArkuszaCad(korytarz), CzyCadZLisp()),
                                   If(wydrukPojedynczy,
                                      $"Format: {cboFormatWydruku?.SelectedItem}",
                                      PodsumowanieKreatora.OpisFormatu(_formatDocelowy, wieloskalowa, CInt(numZoomMin.Value), CInt(numZoomMax.Value)))))

        ' Szczegółowość: skala wydruku, opis i ostrzeżenie przed pikselem dokładniejszym niż dane
        lblPikselJednostka.Text = PodsumowanieKreatora.OpisPiksela(piksel, pokazSkaleWydruku)
        Dim zalecany = PodsumowanieKreatora.PikselZalecany(zestaw, piksel)
        If zalecany > 0 Then
            lnkPikselZalecany.Text = $"Dane mają rozdzielczość ok. {zalecany:0.##} m - mniejszy piksel nie doda szczegółów, a powiększy plik. Kliknij, aby ustawić {zalecany:0.##} m."
            lnkPikselZalecany.Tag = zalecany
            lnkPikselZalecany.Visible = True
        Else
            lnkPikselZalecany.Visible = False
        End If

        ' Opcje zależne od formatu
        Dim garmin = _wybranyCel = CelMapy.OdbiornikGarmin
        lblDrawOrder.Visible = garmin
        numDrawOrder.Visible = garmin
        chkPodzialTomow.Visible = _formatDocelowy = RodzajEksportu.KmzGarmin
        lblUkladCad.Visible = cad
        cboUkladCad.Visible = cad
        lblCadInfo.Visible = cad

        Dim bladUkladu = ZarzadcaSzablonow.SprawdzZgodnoscUkladu(zestaw, ukladEfektywny)
        If String.IsNullOrEmpty(bladUkladu) AndAlso wieloskalowa AndAlso plan IsNot Nothing Then
            For Each ps In plan
                bladUkladu = ZarzadcaSzablonow.SprawdzZgodnoscUkladu(_styl.UtworzZestawStopnia(ps), ukladEfektywny)
                If Not String.IsNullOrEmpty(bladUkladu) Then Exit For
            Next
        End If
        If Not String.IsNullOrEmpty(bladUkladu) Then
            lblSzacunekKomunikat.Text = bladUkladu
            lblSzacunekKomunikat.ForeColor = Color.FromArgb(200, 30, 30)
            btnGeneruj.Enabled = False
        ElseIf String.IsNullOrEmpty(lblSzacunekKomunikat.Text) Then
            Dim infoPrzel = ZarzadcaSzablonow.InformacjaOPrzeliczaniuUkladu(zestaw, ukladEfektywny)
            If Not String.IsNullOrEmpty(infoPrzel) Then
                lblSzacunekKomunikat.Text = infoPrzel
                lblSzacunekKomunikat.ForeColor = Color.FromArgb(30, 80, 140)
            End If
        End If
        _moznaGenerowacBezSciezki = btnGeneruj.Enabled
        Dim mbtiles = _formatDocelowy = RodzajEksportu.MBTiles
        btnOtworzWieloskalowy.Visible = mbtiles AndAlso Not mozliwaWieloskalowa
        lblWieloskalowyOpis.Visible = mbtiles AndAlso Not mozliwaWieloskalowa
        If mbtiles Then
            lblWieloskalowyOpis.Text = "Warstwy: " & StylKreatora.OpisZestawu(zestaw) & vbCrLf & "Zakresy powiększeń warstw, krycie, mieszanie i podgląd kafli."
        End If

        UstawSciezkeDocelowa()
        OdswiezKontrolkiZapisu()
        _mapaObszaru?.Invalidate()
    End Sub

    Private Sub lnkPikselZalecany_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs)
        If TypeOf lnkPikselZalecany.Tag Is Double Then UstawPiksel(CDbl(lnkPikselZalecany.Tag))
    End Sub

    ''' <summary>Nazwa pliku z nazwy trasy albo miejscowości, stylu i daty.</summary>
    Private Function ProponowanaNazwaPliku() As String
        Dim korytarz = PobierzEfektywnyKorytarz()
        Dim miejsce As String = Nothing
        If korytarz IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(korytarz.Nazwa) Then
            miejsce = korytarz.Nazwa
        ElseIf rbObszarMiejscowosc.Checked AndAlso _ostatnieMiejsce IsNot Nothing Then
            miejsce = _ostatnieMiejsce.KrotkaNazwa
        End If
        Return PodsumowanieKreatora.ProponowanaNazwaPliku(miejsce, _styl.Szablon?.Id, DateTime.Now)
    End Function

    ''' <summary>Ścieżka, pod którą nie ma jeszcze mapy (dopisuje _2, _3…), żeby nie nadpisać poprzedniej.</summary>
    Friend Shared Function UnikalnaSciezka(sciezka As String) As String
        Return PodsumowanieKreatora.UnikalnaSciezka(sciezka, AddressOf IstniejeWynik)
    End Function

    Private Shared Function IstniejeWynik(plik As String) As Boolean
        Return File.Exists(plik) OrElse Directory.Exists(plik) OrElse
            (String.Equals(Path.GetExtension(plik), ".kmz", StringComparison.OrdinalIgnoreCase) AndAlso EksportMapy.IstniejaceTomyKmz(plik).Any())
    End Function

    Private Function KolizjePakietuCad(plik As String, format As FormatArkusza, zLisp As Boolean) As String()
        Return PodsumowanieKreatora.PlikiPakietuCad(plik, format, zLisp).Where(AddressOf IstniejeWynik).ToArray()
    End Function

    Private Function IstniejeWynikKreatora(plik As String) As Boolean
        If _wybranyCel <> CelMapy.ProjektCad Then Return IstniejeWynik(plik)
        Return KolizjePakietuCad(plik, FormatArkuszaCad(PobierzEfektywnyKorytarz()), CzyCadZLisp()).Length > 0
    End Function

    Private Function UnikalnaSciezkaKreatora(plik As String) As String
        Return PodsumowanieKreatora.UnikalnaSciezka(plik, AddressOf IstniejeWynikKreatora)
    End Function

    Private Sub UstawSciezkeDocelowa()
        Dim rozszerzenie = RozszerzenieDlaWyboru()
        If Not _sciezkaZmienionaPrzezUzytkownika Then
            Dim folderZapisu = If(Not String.IsNullOrEmpty(FolderDownload) AndAlso Directory.Exists(FolderDownload),
                                  FolderDownload,
                                  Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory))
            txtSciezkaDocelowa.Text = UnikalnaSciezkaKreatora(Path.Combine(folderZapisu, ProponowanaNazwaPliku() & rozszerzenie))
        Else
            If _txtNazwaPliku IsNot Nothing AndAlso _txtNazwaPliku.Focused Then Exit Sub
            Dim sciezka = txtSciezkaDocelowa.Text.Trim()
            If sciezka.Length > 0 Then
                Dim dopasowana = PodsumowanieKreatora.DopasujRozszerzenieSciezki(sciezka, rozszerzenie)
                If Not String.Equals(sciezka, dopasowana, StringComparison.Ordinal) Then
                    txtSciezkaDocelowa.Text = dopasowana
                End If
            End If
        End If
    End Sub

#End Region

#Region "Obsługa kroków i nawigacji"

    Private Sub rbCel_DoubleClick(sender As Object, e As EventArgs) Handles rbCelTelefon.DoubleClick, rbCelGarmin.DoubleClick, rbCelWydruk.DoubleClick, rbCelCadGis.DoubleClick, rbCelCad.DoubleClick
        btnDalej.PerformClick()
    End Sub

    Private Sub btnDalej_Click(sender As Object, e As EventArgs) Handles btnDalej.Click
        Select Case _biezacyKrok
            Case 1
                _wybranyCel = CelZPrzyciskow()
                If Not _celKorekty.HasValue OrElse _celKorekty.Value <> _wybranyCel Then UstawKorekteDomyslna()
                _ostatniCel = _wybranyCel
                UstawKrok(2)

            Case 2
                If _wybieramNarozniki OrElse _przyciskGestu <> MouseButtons.None OrElse Not AktywnyZasiegMapy().Poprawny Then Return
                UstawKrok(3)

            Case 3
                Dim blad = _styl.BladWyboru()
                If blad IsNot Nothing Then
                    MessageBox.Show(blad, "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Exit Sub
                End If
                If Not _wybranyZasieg.Poprawny Then
                    UstawKrok(2)
                    Exit Sub
                End If
                UstawKrok(4)
        End Select
    End Sub

    Private Sub btnWstecz_Click(sender As Object, e As EventArgs) Handles btnWstecz.Click
        If _trwaPraca Then Exit Sub
        If _biezacyKrok = 5 Then
            ' Po błędzie, przerwaniu albo gotowej mapie - powrót do ustawień bez zamykania kreatora
            UstawKrok(4)
        ElseIf _biezacyKrok > 1 Then
            UstawKrok(_biezacyKrok - 1)
        End If
    End Sub

    ''' <summary>Anuluj w stopce zamyka bez pytania (świadoma decyzja); Esc i krzyżyk w krokach 2-4 pytają.</summary>
    Private _zamknijBezPytania As Boolean

    ''' <summary>Zastępuje pytanie o zamknięcie (testy).</summary>
    Friend Shared PytanieOZamkniecie As Func(Of Form, Boolean)

    Private Function ZapytajOZamkniecie() As Boolean
        If PytanieOZamkniecie IsNot Nothing Then Return PytanieOZamkniecie(Me)
        'Testy zamykają kreator przez Close() w krokach 2-4 - okno komunikatu zatrzymałoby je na zawsze
        If Form1.TrybTestowyBezSieci Then Return True
        Return MessageBox.Show(Me, "Zamknąć kreator? Wybrany obszar, styl i ustawienia skal nie zostaną zapamiętane.", "Kreator mapy",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) = DialogResult.Yes
    End Function

    Private Sub KreatorEsc(sender As Object, e As KeyEventArgs)
        If e.KeyCode <> Keys.Escape OrElse e.Modifiers <> Keys.None OrElse e.Handled Then Return
        Dim lista = TryCast(ActiveControl, ComboBox)
        If lista IsNot Nothing AndAlso lista.DroppedDown Then Return
        e.Handled = True
        e.SuppressKeyPress = True
        If ActiveControl Is txtSzukajMiejsca AndAlso txtSzukajMiejsca.Text <> "" Then
            txtSzukajMiejsca.Clear()
            Return
        End If
        Close()
    End Sub

    Private Sub btnAnuluj_Click(sender As Object, e As EventArgs) Handles btnAnuluj.Click
        If _trwaPraca Then
            If MessageBox.Show("Trwa generowanie mapy. Czy na pewno chcesz przerwać?", "Kreator mapy",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
                _cts?.Cancel()
            End If
            Exit Sub
        End If
        Me.DialogResult = DialogResult.Cancel
        _zamknijBezPytania = True
        Me.Close()
        _zamknijBezPytania = False
    End Sub

    Private Sub btnPomoc_Click(sender As Object, e As EventArgs) Handles btnPomoc.Click
        FormPomocMbtiles.Pokaz(Me, TematPomocy.Kreator)
    End Sub

    Private Function CelZPrzyciskow() As CelMapy
        If rbCelTelefon.Checked Then Return CelMapy.TelefonTablet
        If rbCelGarmin.Checked Then Return CelMapy.OdbiornikGarmin
        If rbCelWydruk.Checked Then Return CelMapy.WydrukKomputer
        If rbCelCad.Checked Then Return CelMapy.ProjektCad
        Return CelMapy.ProjektCadGis
    End Function

    Private Sub OdswiezWybranyCelWKroku1()
        _wybranyCel = CelZPrzyciskow()
        _kartaCelu?.Invalidate()
    End Sub

    Private Sub lstSzablony_DrawItem(sender As Object, e As DrawItemEventArgs) Handles lstSzablony.DrawItem
        If e.Index < 0 OrElse e.Index >= lstSzablony.Items.Count Then Exit Sub
        Dim s = TryCast(lstSzablony.Items(e.Index), SzablonMapy)
        If s Is Nothing Then Exit Sub

        Dim wybrany = (e.State And DrawItemState.Selected) <> 0
        Dim wysokiKontrast = SystemInformation.HighContrast
        Dim tlo = If(wysokiKontrast, If(wybrany, SystemColors.Highlight, SystemColors.Window),
                     If(wybrany, TloWyboruKreatora, SystemColors.Window))
        Dim glowny = If(wysokiKontrast, If(wybrany, SystemColors.HighlightText, SystemColors.WindowText), StylOkien.TekstGlowny)
        Dim pomocniczy = If(wysokiKontrast, glowny, StylOkien.TekstPomocniczy)
        Dim karta = e.Bounds
        Using wypelnienie As New SolidBrush(tlo),
              linia As New Pen(If(wysokiKontrast, glowny, StylOkien.LiniaSeparatora))
            e.Graphics.FillRectangle(wypelnienie, karta)
            e.Graphics.DrawLine(linia, karta.Left, karta.Bottom - 1, karta.Right, karta.Bottom - 1)
        End Using
        If wybrany AndAlso Not wysokiKontrast Then
            Using pedzel As New SolidBrush(StylOkien.Akcent)
                e.Graphics.FillRectangle(pedzel, karta.Left, karta.Top, Px(2), karta.Height)
            End Using
        End If
        Dim ramka As New Rectangle(karta.Left + Px(8), karta.Top + Px(8), Px(44), Px(34))
        Dim miniatura As Bitmap = Nothing
        If _miniaturyStylow.TryGetValue(s.Id, miniatura) Then
            e.Graphics.DrawImage(miniatura, ramka)
            If Not wysokiKontrast Then ControlPaint.DrawBorder(e.Graphics, ramka, StylOkien.RamkaKarty, ButtonBorderStyle.Solid)
        Else
            RysujIkoneStylu(e.Graphics, s, ramka, wybrany, glowny)
        End If
        Dim x = ramka.Right + Px(9)
        Dim szerDostepna = Math.Max(1, karta.Right - x - Px(8))
        Const flagi As TextFormatFlags = TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix
        Dim hNazwy = Math.Max(Px(17), _czcionkaNawigacji.Height)
        TextRenderer.DrawText(e.Graphics, s.Nazwa, _czcionkaNawigacji, New Rectangle(x, karta.Top + Px(6), szerDostepna, hNazwy),
                              glowny, flagi Or TextFormatFlags.SingleLine)
        Dim opis = s.OpisWiersza()
        Dim yOpisu = karta.Top + Px(9) + hNazwy
        TextRenderer.DrawText(e.Graphics, opis, _czcionkaPomocnicza, New Rectangle(x, yOpisu, szerDostepna, Math.Max(1, karta.Bottom - yOpisu - Px(4))),
                              pomocniczy, flagi Or TextFormatFlags.WordBreak)
        If (e.State And DrawItemState.Focus) <> 0 Then ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(karta, -Px(3), -Px(2)))
    End Sub

    ' Pełny skład stylu w podpowiedzi wiersza pod kursorem - wiersz pokazuje tylko krótki opis
    Private _indeksPodpowiedziStylu As Integer = -1

    Private Sub lstSzablony_MouseMove(sender As Object, e As MouseEventArgs) Handles lstSzablony.MouseMove
        Dim indeks = lstSzablony.IndexFromPoint(e.Location)
        If indeks = _indeksPodpowiedziStylu Then Exit Sub
        _indeksPodpowiedziStylu = indeks
        Dim s = If(indeks >= 0 AndAlso indeks < lstSzablony.Items.Count, TryCast(lstSzablony.Items(indeks), SzablonMapy), Nothing)
        _podpowiedzi.SetToolTip(lstSzablony, If(s Is Nothing, "", s.OpisPodpowiedzi()))
    End Sub

    Private Sub lstSzablony_MouseLeave(sender As Object, e As EventArgs) Handles lstSzablony.MouseLeave
        _indeksPodpowiedziStylu = -1
    End Sub

    Private Sub lstSzablony_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lstSzablony.SelectedIndexChanged
        Dim s = TryCast(lstSzablony.SelectedItem, SzablonMapy)
        If s Is Nothing Then Exit Sub
        Dim tenSam = Not _styl.Wybierz(s)
        If Not tenSam Then
            WyczyscBazePodgladuStylu()
            _stopienPodgladu = Nothing
            _wlasnyPunktStylu = Nothing
            _deltaPrzeciaganiaStylu = Point.Empty
            _bazaPrzeciaganiaStylu = Point.Empty
        End If
        _ostatniSzablonId = s.Id
        btnUsunStyl.Enabled = SzablonyWlasne.CzyWlasny(s)
        ' sugerowany profil korekty domyślnej zależy od stylu
        If Not tenSam Then UstawKorekteDomyslna()
        PokazSzczegolySzablonu(s, tenSam)
    End Sub

    Private Sub lstSzablony_DoubleClick(sender As Object, e As EventArgs) Handles lstSzablony.DoubleClick
        If _styl.Szablon IsNot Nothing Then
            btnDalej.PerformClick()
        End If
    End Sub

    Private Function PobierzParametryProbkiStylu() As Tuple(Of PunktXY, Double)
        Return PobierzParametryProbkiSkali(_stopienPodgladu)
    End Function

    ''' <param name="stopien">Skala, dla której liczony jest piksel próbki (Nothing - piksel próbki szablonu).</param>
    Private Function PobierzParametryProbkiSkali(stopien As StopienSkali) As Tuple(Of PunktXY, Double)
        If _styl.Szablon Is Nothing Then
            Return Tuple.Create(New PunktXY(0, 0), 1.0)
        End If
        Dim zoom = _poziomyZoomu(_indeksZoomuStylu)
        If _calyObszarStylu AndAlso _wybranyZasieg.Poprawny AndAlso stopien Is Nothing Then
            Dim minPx = Math.Min(1.0, Math.Max(0.1, If(_styl.Szablon IsNot Nothing AndAlso _styl.Szablon.DomyslnyPiksel > 0, _styl.Szablon.DomyslnyPiksel, 0.25)))
            Dim piksel = PikselDopasowanegoPodgladu(_wybranyZasieg, picPodgladStylu, _silnikPodgladuStylu.Bok, zoom, minPx)
            Return Tuple.Create(If(_wlasnyPunktStylu, _wybranyZasieg.Srodek), piksel)
        End If
        ' Podgląd pokazuje środek obszaru wybranego w kroku 2 (dawniej zawsze przykładowe miejsce stylu)
        Dim srodekObszaru As PunktXY? = If(_wybranyZasieg.Poprawny, _wybranyZasieg.Srodek, CType(Nothing, PunktXY?))
        If _styl.CzyWlasnyZestaw AndAlso _form1 IsNot Nothing Then
            Dim pt = If(_wlasnyPunktStylu, If(srodekObszaru, UkladWspolrzednych.PL1992.ZWgs84(_form1.mapa.Position.Lat, _form1.mapa.Position.Lng)))
            Dim px = Math.Max(0.1, PikselOknaWMetrach(_form1.PikselPodgladuBezSiatki()))
            Dim effPx = Math.Max(0.05, px / zoom)
            Return Tuple.Create(pt, effPx)
        End If
        Return Tuple.Create(_styl.PunktProbki(_wlasnyPunktStylu, _wybranyZasieg), _styl.PikselProbki(stopien, zoom))
    End Function

    ''' <summary>Powiększenie, przy którym próbka wypełnia ramkę podglądu (1 - próbka nie mniejsza niż ramka).</summary>
    Private Shared Function SkalaWypelnienia(probka As Bitmap, ramka As Control) As Double
        If probka Is Nothing Then Return 1.0
        If probka.Width < ramka.Width OrElse probka.Height < ramka.Height Then
            Return Math.Max(ramka.Width / Math.Max(1.0, probka.Width), ramka.Height / Math.Max(1.0, probka.Height))
        End If
        Return 1.0
    End Function

    Private Sub tbCieniowanie_Scroll(sender As Object, e As EventArgs) Handles tbCieniowanie.Scroll
        ZmienRegulacje(0, tbCieniowanie.Value)
    End Sub

    Private Sub btnDostosujWarstwy_Click(sender As Object, e As EventArgs) Handles btnDostosujWarstwy.Click
        If _styl.Szablon Is Nothing OrElse _form1 Is Nothing Then Exit Sub

        ' Przy automatycznej skali podglądu okno pokazuje najdokładniejszą skalę: ma najwięcej warstw (np. w mapach WIG
        ' także arkusze 1:25 000, których nie było w próbce 1:100 000). Zmiany krycia i trybu warstw wspólnych
        ' obowiązują we wszystkich skalach (ZmianyWygladu).
        Dim stopienOkna = _styl.StopienOknaWarstw(_stopienPodgladu)
        Dim zestaw = If(stopienOkna Is Nothing, _styl.UtworzZestaw(_pikselPodgladuStylu, _stopienPodgladu), _styl.UtworzZestaw(0, stopienOkna))
        Dim przed = zestaw.Kopia()

        Dim parametry = PobierzParametryProbkiSkali(If(stopienOkna, _stopienPodgladu))
        Dim punkt = parametry.Item1
        Dim probkaPiksel = parametry.Item2
        Dim pol = _silnikPodgladuStylu.Bok * probkaPiksel / 2.0
        Dim zasiegProbki As New Zasieg(punkt.X - pol, punkt.Y - pol, punkt.X + pol, punkt.Y + pol)
        Dim siatkaProbki As New Siatka(zasiegProbki, probkaPiksel, _silnikPodgladuStylu.Bok)

        Dim zadanie As New ZadaniePobierania With {
            .Uklad = UkladWspolrzednych.PL1992,
            .Siatka = siatkaProbki,
            .Zbiory = zestaw.Zbiory(),
            .ZrodlaMap = _styl.ZrodlaMap(),
            .Format = "png",
            .LimitCzasuSekundy = Math.Max(20, Math.Min(60, Ustawienia.LimitCzasuSekundy)),
            .Folder = Path.Combine(Path.GetTempPath(), "MapoTero_kreator_warstwy") & "\"
        }

        Using okno As New FormWarstwyZaawansowane(zestaw, zadanie, 0, _silnikPodgladuStylu, OpcjeKorektyDoOkna())
            Dim stopienTytulu = If(stopienOkna, _stopienPodgladu)
            If stopienTytulu IsNot Nothing Then okno.Text &= " - skala " & stopienTytulu.Opis
            If okno.ShowDialog(Me) = DialogResult.OK Then
                ' korekta ustawiona w oknie warstw trafia do kroku 4 (jedno ustawienie korekty w kreatorze)
                _opcjeKorekty = okno.OpcjeKorekty
                chkKorektaObrazu.Checked = _opcjeKorekty.Wlaczona
                AktualizujOpisKorekty()
                If _styl.CzyWieloskalowy AndAlso Not przed.TaSamaKompozycja(zestaw) Then
                    Dim nazwaSkali = If(stopienTytulu IsNot Nothing, stopienTytulu.Opis, "bieżącej")
                    Dim btnTylkoSkala As New TaskDialogButton($"Tylko dla skali '{nazwaSkali}'")
                    Dim btnWszystkie As New TaskDialogButton("Dla wszystkich skal (jedna kompozycja)")
                    Dim btnAnulujZmiane As New TaskDialogButton("Anuluj")
                    Dim strona As New TaskDialogPage With {
                        .Caption = "Własny zestaw warstw",
                        .Heading = "Zmieniono skład lub kolejność warstw",
                        .Text = "Czy zastosować tę zmianę tylko dla edytowanej skali, czy zastąpić wszystkie powiększenia jedną kompozycją?",
                        .Buttons = New TaskDialogButtonCollection From {btnTylkoSkala, btnWszystkie, btnAnulujZmiane},
                        .DefaultButton = btnTylkoSkala
                    }
                    Dim wybor = TaskDialog.ShowDialog(Me, strona)
                    If wybor Is btnTylkoSkala Then
                        _styl.PrzyjmijZestawDlaSkali(stopienTytulu, zestaw, _pikselPodgladuStylu,
                                                    ObszarKreatora.SzerokoscGeo(_wybranyZasieg),
                                                    _ortofotomapaMozliwa AndAlso chkOrtofotomapa.Checked, KrotszyBokObszaru())
                        PokazSzczegolySzablonu(_styl.Szablon, True)
                    ElseIf wybor Is btnWszystkie Then
                        _styl.PrzyjmijZestawOkna(przed, zestaw, Function() True)
                        _stopienPodgladu = Nothing
                        PokazSzczegolySzablonu(_styl.Szablon, False)
                    End If
                Else
                    Select Case _styl.PrzyjmijZestawOkna(przed, zestaw,
                            Function() MessageBox.Show("Zmieniono skład lub kolejność warstw. Użyć tego zestawu na wszystkich powiększeniach?",
                                                       "Własny zestaw warstw", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes, stopienTytulu)
                        Case ZmianaZestawuOkna.ZmianaWygladu
                            PokazSzczegolySzablonu(_styl.Szablon, True)
                        Case ZmianaZestawuOkna.ZestawNiestandardowy
                            _stopienPodgladu = Nothing
                            PokazSzczegolySzablonu(_styl.Szablon, False)
                    End Select
                End If
            End If
        End Using
    End Sub

    Private Sub WyczyscBazePodgladuStylu()
        _bazaPodgladuStylu?.Dispose()
        _bazaPodgladuStylu = Nothing
        _ostatniaProbkaBmp?.Dispose()
        _ostatniaProbkaBmp = Nothing
        _zasiegObrazuStylu = Nothing
        ZastosujZoomStylu()
    End Sub

    Private Async Sub OdswiezPodgladStyluAsync(Optional wymus As Boolean = False)
        If _biezacyKrok <> 3 OrElse Not Visible OrElse _styl.Szablon Is Nothing OrElse _form1 Is Nothing Then Return

        _ctsPodgladStylu?.Cancel()
        _ctsPodgladStylu?.Dispose()
        _ctsPodgladStylu = New CancellationTokenSource()
        Dim token = _ctsPodgladStylu.Token

        lblStanPodgladuStyl.Text = "Pobieranie próbki terenu..."
        lblStanPodgladuStyl.ForeColor = Color.FromArgb(0, 100, 180)

        _pikselPodgladuStylu = PobierzParametryProbkiStylu().Item2
        Dim zestaw = _styl.UtworzZestaw(_pikselPodgladuStylu, _stopienPodgladu)
        If zestaw Is Nothing OrElse zestaw.Liczba = 0 Then
            WyczyscBazePodgladuStylu()
            _deltaPrzeciaganiaStylu = Point.Empty
            _bazaPrzeciaganiaStylu = Point.Empty
            lblStanPodgladuStyl.Text = If(_styl.CzyWlasnyZestaw, "Brak warstw w oknie głównym", "Brak warstw w zestawie")
            lblStanPodgladuStyl.ForeColor = Color.DarkOrange
            picPodgladStylu.Invalidate()
            Exit Sub
        End If

        Dim parametry = PobierzParametryProbkiStylu()
        Dim punkt = parametry.Item1
        Dim probkaPiksel = parametry.Item2

        Dim zmieniono = _silnikPodgladuStylu.SprawdzIZaktualizujParametry(punkt, probkaPiksel, UkladWspolrzednych.PL1992, wymus)

        ' Jeśli parametry próbki się nie zmieniły i wszystkie warstwy są już w buforze, składamy obraz natychmiast w RAM
        If Not zmieniono AndAlso zestaw.Warstwy.All(Function(w) _silnikPodgladuStylu.CzyWarstwaWBuforze(w)) Then
            Dim staraBaza = _bazaPodgladuStylu
            _bazaPodgladuStylu = _silnikPodgladuStylu.ZlozObraz(zestaw)
            _zasiegObrazuStylu = _silnikPodgladuStylu.ZasiegProbki()
            staraBaza?.Dispose()
            _ostatniaProbkaBmp?.Dispose()
            _ostatniaProbkaBmp = If(_bazaPodgladuStylu IsNot Nothing, New Bitmap(_bazaPodgladuStylu), Nothing)
            ZapiszMiniatureStylu()
            _deltaPrzeciaganiaStylu = Point.Empty
            _bazaPrzeciaganiaStylu = Point.Empty
            ZastosujZoomStylu()
            lblStanPodgladuStyl.Text = _styl.OpisSkaliPodgladu(_stopienPodgladu, _pikselPodgladuStylu) & $" · {_pikselPodgladuStylu:0.##} m/px"
            lblStanPodgladuStyl.ForeColor = Color.FromArgb(0, 130, 40)
            Exit Sub
        End If

        If Form1.TrybTestowyBezSieci Then
            lblStanPodgladuStyl.Text = "Podgląd offline (tryb testowy)"
            lblStanPodgladuStyl.ForeColor = Color.FromArgb(120, 120, 120)
            Exit Sub
        End If

        Try
            Dim zasiegProbki = _silnikPodgladuStylu.ZasiegProbki()
            If Not zasiegProbki.HasValue Then
                Dim pol = _silnikPodgladuStylu.Bok * probkaPiksel / 2.0
                zasiegProbki = New Zasieg(punkt.X - pol, punkt.Y - pol, punkt.X + pol, punkt.Y + pol)
            End If
            Dim siatkaProbki As New Siatka(zasiegProbki.Value, probkaPiksel, _silnikPodgladuStylu.Bok)

            Dim zadanie As New ZadaniePobierania With {
                .Uklad = UkladWspolrzednych.PL1992,
                .Siatka = siatkaProbki,
                .Zbiory = zestaw.Zbiory(),
                .ZrodlaMap = _styl.ZrodlaMap(),
                .Format = "png",
                .LimitCzasuSekundy = Math.Max(20, Math.Min(60, Ustawienia.LimitCzasuSekundy)),
                .Folder = Path.Combine(Path.GetTempPath(), "MapoTero_kreator_styl") & "\"
            }

            Dim postep As New Progress(Of String)(Sub(msg)
                                                      If Not token.IsCancellationRequested Then
                                                          lblStanPodgladuStyl.Text = msg
                                                          lblStanPodgladuStyl.ForeColor = Color.FromArgb(0, 100, 180)
                                                      End If
                                                  End Sub)

            Dim wynik = Await _silnikPodgladuStylu.PobierzPodgladAsync(zadanie, zestaw, token, postep)
            If token.IsCancellationRequested OrElse IsDisposed Then
                wynik.Item1?.Dispose()
                Exit Sub
            End If

            Dim staraBaza = _bazaPodgladuStylu
            _bazaPodgladuStylu = wynik.Item1
            ' tryb cieniowania zależy od bieli w próbce podkładu, której przed pobraniem nie było - po pobraniu składamy ponownie z RAM
            Dim poDoborze = _styl.UtworzZestaw(_pikselPodgladuStylu, _stopienPodgladu)
            If poDoborze IsNot Nothing AndAlso (poDoborze.TekstTrybowMieszania() <> zestaw.TekstTrybowMieszania() OrElse poDoborze.TekstKrycia() <> zestaw.TekstKrycia()) Then
                Dim zDoborem = _silnikPodgladuStylu.ZlozObraz(poDoborze)
                If zDoborem IsNot Nothing Then
                    _bazaPodgladuStylu = zDoborem
                    wynik.Item1?.Dispose()
                End If
            End If
            _zasiegObrazuStylu = zasiegProbki
            staraBaza?.Dispose()

            _ostatniaProbkaBmp?.Dispose()
            _ostatniaProbkaBmp = If(_bazaPodgladuStylu IsNot Nothing, New Bitmap(_bazaPodgladuStylu), Nothing)
            ZapiszMiniatureStylu()

            ' Gdy nowa próbka terenu jest gotowa, zerujemy przesunięcie ekranowe - przejście jest całkowicie płynne
            _deltaPrzeciaganiaStylu = Point.Empty
            _bazaPrzeciaganiaStylu = Point.Empty
            ZastosujZoomStylu()

            If _bazaPodgladuStylu Is Nothing Then
                lblStanPodgladuStyl.Text = "Brak podglądu z serwera"
                lblStanPodgladuStyl.ForeColor = Color.FromArgb(180, 50, 0)
            ElseIf wynik.Item2.Count > 0 Then
                ' Część warstw nie przyszła - podgląd nie wygląda tak, jak obiecuje opis stylu
                lblStanPodgladuStyl.Text = "Niepełny podgląd: " & wynik.Item2.Count & " warstw bez odpowiedzi"
                lblStanPodgladuStyl.ForeColor = Color.FromArgb(180, 90, 0)
                _podpowiedzi.SetToolTip(lblStanPodgladuStyl, String.Join(vbCrLf, wynik.Item2))
            Else
                lblStanPodgladuStyl.Text = _styl.OpisSkaliPodgladu(_stopienPodgladu, _pikselPodgladuStylu) & $" · {_pikselPodgladuStylu:0.##} m/px"
                lblStanPodgladuStyl.ForeColor = Color.FromArgb(0, 130, 40)
                _podpowiedzi.SetToolTip(lblStanPodgladuStyl, "")
            End If
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
            'okno zamknięte w trakcie pobierania podglądu
        Catch ex As Exception
            If IsDisposed Then Exit Sub
            lblStanPodgladuStyl.Text = "Błąd podglądu: " & OpisBledu.Z(ex)
            lblStanPodgladuStyl.ForeColor = Color.Red
        End Try
    End Sub

    Private Sub ZastosujZoomStylu()
        If picPodgladStylu.Width <= 0 OrElse picPodgladStylu.Height <= 0 Then Return
        If _bazaPodgladuStylu Is Nothing Then
            Dim stary = picPodgladStylu.Image
            picPodgladStylu.Image = Nothing
            stary?.Dispose()
            lblZoomStyl.Text = "100%"
            Exit Sub
        End If

        Dim zoom = _poziomyZoomu(_indeksZoomuStylu)
        Dim powiekszony = PodgladWarstwSilnik.ZastosujZoom(_bazaPodgladuStylu, 1.0,
                                                          picPodgladStylu.Width, picPodgladStylu.Height,
                                                          dopasujWypelnienie:=True,
                                                          przesuniecieX:=_deltaPrzeciaganiaStylu.X,
                                                          przesuniecieY:=_deltaPrzeciaganiaStylu.Y)

        Dim staryImg = picPodgladStylu.Image
        picPodgladStylu.Image = powiekszony
        staryImg?.Dispose()

        lblZoomStyl.Text = If(Math.Abs(zoom - 1.0) < 0.01, "100%", "×" & zoom.ToString("0.##"))
        btnZoomMinusStyl.Enabled = (_indeksZoomuStylu > 0) OrElse (Not _calyObszarStylu AndAlso _wybranyZasieg.Poprawny AndAlso _stopienPodgladu Is Nothing)
        btnZoomPlusStyl.Enabled = (_indeksZoomuStylu < _poziomyZoomu.Length - 1) OrElse _calyObszarStylu
        btnZoomResetStyl.Enabled = (_indeksZoomuStylu <> IndeksZoomu1do1 OrElse _wlasnyPunktStylu.HasValue)
    End Sub

    Private Sub picPodgladStylu_MouseEnter(sender As Object, e As EventArgs) Handles picPodgladStylu.MouseEnter
        PrzejmijFokusDlaKolka(picPodgladStylu)
        picPodgladStylu.Cursor = Cursors.Hand
    End Sub

    ''' <summary>
    ''' Fokus dla kółka myszy na podglądzie - ale nie zabiera go z pola edycji: dawniej przesunięcie myszy nad podgląd
    ''' w trakcie wpisywania nazwy miejscowości przenosiło dalsze znaki do podglądu.
    ''' </summary>
    Private Sub PrzejmijFokusDlaKolka(podglad As Control)
        Dim aktywna = ActiveControl
        While TypeOf aktywna Is ContainerControl AndAlso DirectCast(aktywna, ContainerControl).ActiveControl IsNot Nothing
            aktywna = DirectCast(aktywna, ContainerControl).ActiveControl
        End While
        If TypeOf aktywna Is TextBoxBase OrElse TypeOf aktywna Is UpDownBase OrElse TypeOf aktywna?.Parent Is UpDownBase OrElse
           TypeOf aktywna Is ComboBox Then Exit Sub
        podglad.Focus()
    End Sub

    Private Sub picPodgladStylu_MouseLeave(sender As Object, e As EventArgs) Handles picPodgladStylu.MouseLeave
        If Not _przeciaganieStylu Then picPodgladStylu.Cursor = Cursors.Default
    End Sub

    Private Sub picPodgladStylu_MouseDown(sender As Object, e As MouseEventArgs) Handles picPodgladStylu.MouseDown
        If e.Button = MouseButtons.Left AndAlso _bazaPodgladuStylu IsNot Nothing Then
            _przeciaganieStylu = True
            _punktStartStylu = e.Location
            _bazaPrzeciaganiaStylu = _deltaPrzeciaganiaStylu
            picPodgladStylu.Cursor = Cursors.SizeAll
        End If
    End Sub

    Private Sub picPodgladStylu_MouseMove(sender As Object, e As MouseEventArgs) Handles picPodgladStylu.MouseMove
        If _przeciaganieStylu AndAlso _bazaPodgladuStylu IsNot Nothing Then
            _deltaPrzeciaganiaStylu = New Point(_bazaPrzeciaganiaStylu.X + (e.X - _punktStartStylu.X),
                                                _bazaPrzeciaganiaStylu.Y + (e.Y - _punktStartStylu.Y))
            ZastosujZoomStylu()
        End If
    End Sub

    Private Sub picPodgladStylu_MouseUp(sender As Object, e As MouseEventArgs) Handles picPodgladStylu.MouseUp
        If _przeciaganieStylu Then
            _przeciaganieStylu = False
            picPodgladStylu.Cursor = Cursors.Hand

            Dim dx = e.X - _punktStartStylu.X
            Dim dy = e.Y - _punktStartStylu.Y

            If Math.Abs(dx) > 2 OrElse Math.Abs(dy) > 2 Then
                Dim param = PobierzParametryProbkiStylu()
                Dim effPiksel = param.Item2
                Dim skalaWyswietlania = SkalaWypelnienia(_bazaPodgladuStylu, picPodgladStylu)
                Dim effPikselEkranu = effPiksel / Math.Max(0.001, skalaWyswietlania)
                Dim starySrodek = param.Item1
                Dim nowyX = starySrodek.X + dy * effPikselEkranu
                Dim nowyY = starySrodek.Y - dx * effPikselEkranu
                _wlasnyPunktStylu = New PunktXY(nowyX, nowyY)
                btnZoomResetStyl.Enabled = True

                ' Nie zerujemy _deltaPrzeciaganiaStylu - przesunięty obraz pozostaje na ekranie
                ' aż do chwili pobrania nowej próbki terenu przez OdswiezPodgladStyluAsync
                OdswiezPodgladStyluAsync(wymus:=True)
            Else
                ZastosujZoomStylu()
            End If
        End If
    End Sub

    Private Sub PrzyblizPodgladStylu()
        If _calyObszarStylu Then
            If _indeksZoomuStylu < _poziomyZoomu.Length - 1 Then
                Dim nastepnyZoom = _poziomyZoomu(_indeksZoomuStylu + 1)
                Dim minPx = Math.Min(1.0, Math.Max(0.1, If(_styl.Szablon IsNot Nothing AndAlso _styl.Szablon.DomyslnyPiksel > 0, _styl.Szablon.DomyslnyPiksel, 0.25)))
                Dim pikselPo = If(_wybranyZasieg.Poprawny, PikselDopasowanegoPodgladu(_wybranyZasieg, picPodgladStylu, _silnikPodgladuStylu.Bok, nastepnyZoom, minPx), 0.0)
                Dim pikselSzczegolu = _styl.PikselProbki(_stopienPodgladu, 1.0)
                If _stopienPodgladu Is Nothing AndAlso pikselPo > 0 AndAlso pikselPo <= pikselSzczegolu Then
                    _calyObszarStylu = False
                    _indeksZoomuStylu = IndeksZoomu1do1
                    UlozKreator()
                    OdswiezPodgladStyluAsync(wymus:=True)
                    Exit Sub
                End If
                _indeksZoomuStylu += 1
                ZastosujZoomStylu()
                OdswiezPodgladStyluAsync(wymus:=True)
            Else
                _calyObszarStylu = False
                _indeksZoomuStylu = IndeksZoomu1do1
                UlozKreator()
                OdswiezPodgladStyluAsync(wymus:=True)
            End If
            Exit Sub
        End If
        If _indeksZoomuStylu < _poziomyZoomu.Length - 1 Then
            _indeksZoomuStylu += 1
            ZastosujZoomStylu()
            OdswiezPodgladStyluAsync(wymus:=True)
        End If
    End Sub

    Private Sub OddalPodgladStylu()
        If _indeksZoomuStylu > 0 Then
            _indeksZoomuStylu -= 1
            ZastosujZoomStylu()
            OdswiezPodgladStyluAsync(wymus:=True)
        ElseIf Not _calyObszarStylu AndAlso _wybranyZasieg.Poprawny AndAlso _stopienPodgladu Is Nothing Then
            _calyObszarStylu = True
            _indeksZoomuStylu = IndeksZoomu1do1
            _wlasnyPunktStylu = Nothing
            _deltaPrzeciaganiaStylu = Point.Empty
            _bazaPrzeciaganiaStylu = Point.Empty
            UlozKreator()
            OdswiezPodgladStyluAsync(wymus:=True)
        End If
    End Sub

    Private Sub picPodgladStylu_MouseWheel(sender As Object, e As MouseEventArgs) Handles picPodgladStylu.MouseWheel
        If _bazaPodgladuStylu Is Nothing Then Exit Sub
        If e.Delta > 0 Then
            PrzyblizPodgladStylu()
        ElseIf e.Delta < 0 Then
            OddalPodgladStylu()
        End If
    End Sub

    Private Sub picPodgladStylu_Paint(sender As Object, e As PaintEventArgs) Handles picPodgladStylu.Paint
        If picPodgladStylu.Image Is Nothing Then
            RysujPustyPodglad(e.Graphics, picPodgladStylu.ClientRectangle, "Podgląd stylu mapy",
                             If(String.IsNullOrEmpty(lblStanPodgladuStyl.Text), "Wybierz styl z listy po lewej", lblStanPodgladuStyl.Text))
        ElseIf _zasiegObrazuStylu.HasValue AndAlso _wybranyZasieg.Poprawny AndAlso _bazaPodgladuStylu IsNot Nothing Then
            Dim z = _zasiegObrazuStylu.Value
            Dim skala = SkalaWypelnienia(_bazaPodgladuStylu, picPodgladStylu)
            Dim w = CInt(Math.Ceiling(_bazaPodgladuStylu.Width * skala))
            Dim h = CInt(Math.Ceiling(_bazaPodgladuStylu.Height * skala))
            Dim x = (picPodgladStylu.Width - w) \ 2 + _deltaPrzeciaganiaStylu.X
            Dim y = (picPodgladStylu.Height - h) \ 2 + _deltaPrzeciaganiaStylu.Y
            RysujZasiegNaPodgladzie(e.Graphics, z, New Rectangle(x, y, w, h))
            RysujPodzialkeKreatora(e.Graphics, picPodgladStylu, z.Szerokosc / w)
        End If
    End Sub

    Private Sub btnZoomPlusStyl_Click(sender As Object, e As EventArgs) Handles btnZoomPlusStyl.Click
        PrzyblizPodgladStylu()
    End Sub

    Private Sub btnZoomMinusStyl_Click(sender As Object, e As EventArgs) Handles btnZoomMinusStyl.Click
        OddalPodgladStylu()
    End Sub

    Private Sub btnZoomResetStyl_Click(sender As Object, e As EventArgs) Handles btnZoomResetStyl.Click
        _wlasnyPunktStylu = Nothing
        _bazaPrzeciaganiaStylu = Point.Empty
        _deltaPrzeciaganiaStylu = Point.Empty
        _indeksZoomuStylu = IndeksZoomu1do1
        ZastosujZoomStylu()
        OdswiezPodgladStyluAsync(wymus:=True)
    End Sub

    ''' <summary>Okno dużego podglądu z tym samym zestawem, punktem i pikselem co mały podgląd stylu.</summary>
    Private Sub PokazDuzyPodglad()
        If _styl.Szablon Is Nothing OrElse _form1 Is Nothing Then Exit Sub
        Dim zestaw = _styl.UtworzZestaw(_pikselPodgladuStylu, _stopienPodgladu)
        If zestaw.Liczba = 0 Then Exit Sub
        Dim parametry = PobierzParametryProbkiStylu()
        Dim tytul = _styl.Szablon.Nazwa & If(_stopienPodgladu IsNot Nothing, " - skala " & _stopienPodgladu.Opis, "")
        Using okno As New FormPodgladDuzy(tytul, zestaw, parametry.Item1, parametry.Item2, _styl.ZrodlaMap(),
                                          _wybranyZasieg, PobierzEfektywnyKorytarz())
            okno.ShowDialog(Me)
        End Using
    End Sub

    Private Sub btnOdswiezStyl_Click(sender As Object, e As EventArgs) Handles btnOdswiezStyl.Click
        _bazaPrzeciaganiaStylu = Point.Empty
        _deltaPrzeciaganiaStylu = Point.Empty
        OdswiezPodgladStyluAsync(wymus:=True)
    End Sub

#End Region

#Region "Krok 3: Wybór obszaru"

    Private Sub txtSzukajMiejsca_Enter(sender As Object, e As EventArgs) Handles txtSzukajMiejsca.Enter, txtSzukajMiejsca.Click
        rbObszarMiejscowosc.Checked = True
    End Sub

    Private Sub txtSzukajMiejsca_TextChanged(sender As Object, e As EventArgs) Handles txtSzukajMiejsca.TextChanged
        If _biezacyKrok <> 2 Then Return
        rbObszarMiejscowosc.Checked = True
        AnulujWyszukiwanieMiejsc()
        PrzerwijEdycjeGranic()
        Dim trzebaZmienicPodglad = _wybranyZasieg.Poprawny
        WyczyscWynikWyszukiwania()
        lstWynikiMiejscowosci.Items.Clear()
        If _lblPodpowiedzSzukania IsNot Nothing Then _lblPodpowiedzSzukania.Visible = True
        cboPromien.Enabled = True
        Dim fraza = txtSzukajMiejsca.Text.Trim()
        lblWynikMiejscowosci.Text = If(fraza.Length = 0, "Wpisz miejsce, adres, działkę lub współrzędne.",
                                      If(fraza.Length < 3, "Wpisz co najmniej 3 znaki lub wybierz Szukaj.", "Szukam…"))
        lblWynikMiejscowosci.ForeColor = StylOkien.TekstPomocniczy
        If trzebaZmienicPodglad Then AktualizujPodgladObszaru() Else OdswiezWyborObszaru()
        If fraza.Length >= 3 Then _timerWyszukiwania.Start()
    End Sub

    Private Sub WyczyscWynikWyszukiwania()
        _wybranyZasiegMiejscowosci = New Zasieg()
        _wybranyZasieg = New Zasieg()
        _ostatnieMiejsce = Nothing
    End Sub

    Private Sub TimerWyszukiwania_Tick(sender As Object, e As EventArgs)
        _timerWyszukiwania.Stop()
        Dim fraza = txtSzukajMiejsca.Text.Trim()
        If fraza.Length >= 3 Then
            WyszukajMiejscowosciAsync(fraza)
        End If
    End Sub

    Private Sub txtSzukajMiejsca_KeyDown(sender As Object, e As KeyEventArgs) Handles txtSzukajMiejsca.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            _timerWyszukiwania.Stop()
            Dim fraza = txtSzukajMiejsca.Text.Trim()
            If fraza.Length >= 2 Then
                WyszukajMiejscowosciAsync(fraza)
            End If
        ElseIf e.KeyCode = Keys.Down AndAlso lstWynikiMiejscowosci.Items.Count > 0 Then
            lstWynikiMiejscowosci.Focus()
            If lstWynikiMiejscowosci.SelectedIndex < 0 Then
                lstWynikiMiejscowosci.SelectedIndex = 0
            End If
            e.Handled = True
        End If
    End Sub

    Private Sub btnSzukajMiejsca_Click(sender As Object, e As EventArgs) Handles btnSzukajMiejsca.Click
        _timerWyszukiwania.Stop()
        Dim fraza = txtSzukajMiejsca.Text.Trim()
        If String.IsNullOrWhiteSpace(fraza) Then Exit Sub
        WyszukajMiejscowosciAsync(fraza)
    End Sub

    Private Async Sub WyszukajMiejscowosciAsync(fraza As String)
        If _biezacyKrok <> 2 OrElse Not rbObszarMiejscowosc.Checked Then Return
        AnulujWyszukiwanieMiejsc()
        Dim cts As New CancellationTokenSource()
        _ctsWyszukiwania = cts
        Dim token = cts.Token
        btnSzukajMiejsca.Enabled = False
        lblWynikMiejscowosci.Text = "Szukam: " & fraza & "…"
        lblWynikMiejscowosci.ForeColor = StylOkien.TekstPomocniczy

        Try
            Dim zapytanie = ObszarKreatora.RozpoznajZapytanie(fraza)
            Dim wyniki As List(Of WynikGeokodowania)
            Dim dzialka = zapytanie.Rodzaj = RodzajZapytania.Dzialka
            If zapytanie.Punkt IsNot Nothing Then
                wyniki = New List(Of WynikGeokodowania) From {zapytanie.Punkt}
            ElseIf dzialka Then
                Dim dzialki = Await KlientUldk.SzukajDzialekAsync(zapytanie.Tekst, token)
                wyniki = dzialki.Select(Function(d) CType(WynikDzialki.Z(d), WynikGeokodowania)).ToList()
            Else
                wyniki = Await KlientGeokodowania.SzukajMiejscaAsync(fraza, token)
            End If
            If Not CzyBiezaceWyszukiwanie(cts, fraza) Then Return

            Dim trzebaZmienicPodglad = _wybranyZasieg.Poprawny
            WyczyscWynikWyszukiwania()
            lstWynikiMiejscowosci.BeginUpdate()
            Try
                lstWynikiMiejscowosci.Items.Clear()
                If wyniki IsNot Nothing Then lstWynikiMiejscowosci.Items.AddRange(wyniki.Cast(Of Object)().ToArray())
            Finally
                lstWynikiMiejscowosci.EndUpdate()
            End Try
            If _lblPodpowiedzSzukania IsNot Nothing Then _lblPodpowiedzSzukania.Visible = (lstWynikiMiejscowosci.Items.Count = 0)
            Select Case lstWynikiMiejscowosci.Items.Count
                Case 0
                    lblWynikMiejscowosci.Text = If(dzialka, "Usługa ULDK nie znalazła takiej działki.", "Brak wyników dla podanego miejsca.")
                    lblWynikMiejscowosci.ForeColor = Color.FromArgb(150, 55, 0)
                Case 1
                    lstWynikiMiejscowosci.SelectedIndex = 0
                    Return
                Case Else
                    lblWynikMiejscowosci.Text = "Wybierz właściwe miejsce z listy."
            End Select
            If trzebaZmienicPodglad Then AktualizujPodgladObszaru() Else OdswiezWyborObszaru()
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Catch ex As Exception
            If Not CzyBiezaceWyszukiwanie(cts, fraza) Then Return
            Dim trzebaZmienicPodglad = _wybranyZasieg.Poprawny
            WyczyscWynikWyszukiwania()
            lstWynikiMiejscowosci.Items.Clear()
            If trzebaZmienicPodglad Then AktualizujPodgladObszaru() Else OdswiezWyborObszaru()
            lblWynikMiejscowosci.Text = "Wyszukiwanie: " & OpisBledu.Z(ex)
            lblWynikMiejscowosci.ForeColor = Color.FromArgb(150, 55, 0)
        Finally
            If _ctsWyszukiwania Is cts Then
                _ctsWyszukiwania = Nothing
                If Not IsDisposed Then btnSzukajMiejsca.Enabled = True
            End If
            cts.Dispose()
        End Try
    End Sub

    Private Function CzyBiezaceWyszukiwanie(cts As CancellationTokenSource, fraza As String) As Boolean
        Return Not IsDisposed AndAlso _ctsWyszukiwania Is cts AndAlso Not cts.IsCancellationRequested AndAlso
            _biezacyKrok = 2 AndAlso rbObszarMiejscowosc.Checked AndAlso txtSzukajMiejsca.Text.Trim().Equals(fraza, StringComparison.Ordinal)
    End Function

    Private Sub lstWynikiMiejscowosci_DrawItem(sender As Object, e As DrawItemEventArgs) Handles lstWynikiMiejscowosci.DrawItem
        If e.Index < 0 OrElse e.Index >= lstWynikiMiejscowosci.Items.Count Then Exit Sub
        Dim m = TryCast(lstWynikiMiejscowosci.Items(e.Index), WynikGeokodowania)
        If m Is Nothing Then Exit Sub

        Dim wysokiKontrast = SystemInformation.HighContrast
        Dim wybrany = (e.State And DrawItemState.Selected) = DrawItemState.Selected
        Dim tlo = If(wysokiKontrast, If(wybrany, SystemColors.Highlight, SystemColors.Window),
                     If(wybrany, TloWyboruKreatora, SystemColors.Window))
        Dim glowny = If(wysokiKontrast, If(wybrany, SystemColors.HighlightText, SystemColors.WindowText), StylOkien.TekstGlowny)
        Dim pomocniczy = If(wysokiKontrast, glowny, StylOkien.TekstPomocniczy)

        Using bTlo As New SolidBrush(tlo)
            e.Graphics.FillRectangle(bTlo, e.Bounds)
        End Using

        If wybrany AndAlso Not wysokiKontrast Then
            Using pAkcent As New SolidBrush(StylOkien.Akcent)
                e.Graphics.FillRectangle(pAkcent, e.Bounds.X, e.Bounds.Y, Px(2), e.Bounds.Height)
            End Using
        End If

        Dim x = e.Bounds.X + Px(7)
        Dim szer = Math.Max(1, e.Bounds.Width - Px(11))
        Const flagi As TextFormatFlags = TextFormatFlags.Left Or TextFormatFlags.EndEllipsis Or TextFormatFlags.SingleLine
        ' Linia 1: Nazwa miejscowości + typ
        Dim naglowek = m.KrotkaNazwa & " (" & m.TypOpis & ")"
        TextRenderer.DrawText(e.Graphics, naglowek, _czcionkaNawigacji,
                              New Rectangle(x, e.Bounds.Y + Px(2), szer, Px(17)), glowny, flagi)

        ' Linia 2: Ścieżka administracyjna (gmina, powiat, województwo)
        TextRenderer.DrawText(e.Graphics, ObszarKreatora.SformatujLokalizacje(m), _czcionkaPomocnicza,
                              New Rectangle(x, e.Bounds.Y + Px(19), szer, Px(16)), pomocniczy, flagi)
    End Sub

    ' Każdy sposób wyboru obszaru używa wyłącznie własnego zasięgu - dawniej przełączenie na „Miejscowość” bez wyniku
    ' (albo anulowany wybór trasy) zostawiało zasięg z mapy i kreator pobierał obszar, którego użytkownik już nie wybierał

    Private Sub rbObszarMapa_CheckedChanged(sender As Object, e As EventArgs) Handles rbObszarMapa.CheckedChanged
        If rbObszarMapa.Checked Then
            AnulujWyszukiwanieMiejsc()
            PrzerwijEdycjeGranic()
            If Not _wybranyZasiegZMapy.Poprawny AndAlso _form1 IsNot Nothing Then
                Dim z = ZasiegZOknaGlownego()
                If z.Poprawny Then
                    _obszarZOknaGlownego = True
                    _obszarDoPotwierdzenia = Not _form1.CzyZasiegZaznaczonyMysza()
                    _wybranyZasiegZMapy = z
                    AktualizujStatusZaznaczeniaNaMapie()
                End If
            End If
            _wybranyZasieg = _wybranyZasiegZMapy
            AktualizujPodgladObszaru()
        End If
    End Sub

    Private Sub AktualizujStatusZaznaczeniaNaMapie()
        If _wybranyZasiegZMapy.Poprawny Then
            Dim zrodlo = If(_form1 IsNot Nothing AndAlso _form1.CzyZasiegZaznaczonyMysza(),
                            "✓ Zaznaczono na mapie: ",
                            "✓ Obszar z mapy głównej: ")
            lblStatusZaznaczenia.Text = zrodlo & ObszarKreatora.FormatujWymiary(_wybranyZasiegZMapy)
            lblStatusZaznaczenia.ForeColor = Color.FromArgb(0, 120, 50)
        Else
            lblStatusZaznaczenia.Text = "Brak zaznaczonego prostokąta na mapie."
            lblStatusZaznaczenia.ForeColor = Color.FromArgb(60, 60, 60)
        End If
    End Sub

    Private Function ZasiegZOknaGlownego() As Zasieg
        Dim zasieg = _form1.ZasiegPolXY()
        Dim uklad = Program.Ustawienia.Uklad
        If Not zasieg.Poprawny OrElse uklad.Epsg = UkladWspolrzednych.PL1992.Epsg Then Return zasieg
        Dim narozniki = {zasieg.LewyGorny, zasieg.PrawyGorny, zasieg.LewyDolny, zasieg.PrawyDolny}
        Return EksportMapy.ObszarPunktow(UkladWspolrzednych.PL1992, narozniki.Select(Function(p) uklad.DoWgs84(p)))
    End Function

    Private Sub rbObszarMiejscowosc_CheckedChanged(sender As Object, e As EventArgs) Handles rbObszarMiejscowosc.CheckedChanged
        If rbObszarMiejscowosc.Checked Then
            PrzerwijEdycjeGranic()
            If Not _wybranyZasiegMiejscowosci.Poprawny AndAlso lstWynikiMiejscowosci.SelectedItem IsNot Nothing Then
                lstWynikiMiejscowosci_SelectedIndexChanged(lstWynikiMiejscowosci, EventArgs.Empty)
                Exit Sub
            End If
            _wybranyZasieg = _wybranyZasiegMiejscowosci
            AktualizujPodgladObszaru()
        End If
    End Sub

    Private Sub rbObszarTrasa_CheckedChanged(sender As Object, e As EventArgs) Handles rbObszarTrasa.CheckedChanged
        If rbObszarTrasa.Checked Then
            AnulujWyszukiwanieMiejsc()
            PrzerwijEdycjeGranic()
            _wybranyZasieg = If(_wybranyKorytarz IsNot Nothing, _wybranyZasiegTrasy, New Zasieg())
            AktualizujPodgladObszaru()
        End If
    End Sub

    Private Sub lstWynikiMiejscowosci_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lstWynikiMiejscowosci.SelectedIndexChanged
        Dim m = TryCast(lstWynikiMiejscowosci.SelectedItem, WynikGeokodowania)
        If m Is Nothing Then Exit Sub

        _ostatnieMiejsce = m
        PrzerwijEdycjeGranic()

        _wybranyZasiegMiejscowosci = ZasiegWyniku(m)

        Dim jestDzialka = TypeOf m Is WynikDzialki
        cboPromien.Enabled = Not jestDzialka
        Dim admin = ObszarKreatora.SformatujLokalizacje(m)
        lblWynikMiejscowosci.Text = If(jestDzialka,
            If(String.IsNullOrEmpty(admin), "Pas +150 m wokół działki", "Pas +150 m wokół działki · " & admin),
            admin)
        lblWynikMiejscowosci.ForeColor = Color.FromArgb(0, 120, 50)

        If rbObszarMiejscowosc.Checked Then
            _wybranyZasieg = _wybranyZasiegMiejscowosci
            AktualizujPodgladObszaru()
        Else
            rbObszarMiejscowosc.Checked = True
        End If
    End Sub

    ''' <summary>Obszar wybranego wyniku wyszukiwania przy promieniu wybranym na liście (<see cref="ObszarKreatora.ZasiegWyniku"/>).</summary>
    Friend Function ZasiegWyniku(m As WynikGeokodowania) As Zasieg
        Return ObszarKreatora.ZasiegWyniku(m, TryCast(cboPromien.SelectedItem, String))
    End Function

    Private Sub lstWynikiMiejscowosci_DoubleClick(sender As Object, e As EventArgs) Handles lstWynikiMiejscowosci.DoubleClick
        If lstWynikiMiejscowosci.SelectedItem IsNot Nothing Then
            btnDalej.PerformClick()
        End If
    End Sub

    Private Sub lstWynikiMiejscowosci_KeyDown(sender As Object, e As KeyEventArgs) Handles lstWynikiMiejscowosci.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            If lstWynikiMiejscowosci.SelectedItem IsNot Nothing Then
                btnDalej.PerformClick()
            End If
        End If
    End Sub

    Private Sub cboPromien_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboPromien.SelectedIndexChanged
        If lstWynikiMiejscowosci.SelectedItem IsNot Nothing Then
            lstWynikiMiejscowosci_SelectedIndexChanged(lstWynikiMiejscowosci, EventArgs.Empty)
        End If
    End Sub

    Private Sub btnWybierzWOknoGlownym_Click(sender As Object, e As EventArgs)
        If _form1 Is Nothing OrElse Not _styl.CzyWlasnyZestaw Then Exit Sub

        _form1.Enabled = True
        PrzywrocZMinimalizacji(_form1)
        _form1.Show()
        If Not Form1.TrybOkienBezAktywacji Then
            _form1.Activate()
            _form1.BringToFront()
            SetForegroundWindow(_form1.Handle)
        End If

        Me.Hide()

        Dim pasek As New FormPasekZaznaczania(
            _form1,
            "Kreator mapy - wybór warstw w oknie głównym",
            "Zaznacz lub zmień warstwy w panelu 'Wybierz mapy', a potem kliknij Gotowe",
            pokazAnuluj:=False)
        AddHandler pasek.FormClosed, Sub()
                                         Try
                                             If Me.IsDisposed Then
                                                 If _form1 IsNot Nothing AndAlso Not _form1.IsDisposed Then
                                                     _form1.Enabled = True
                                                     If Not Form1.TrybOkienBezAktywacji Then _form1.Activate()
                                                 End If
                                                 Exit Sub
                                             End If
                                             _form1.Enabled = False
                                             Me.Visible = True
                                             _styl.ZestawNiestandardowy = Nothing
                                             PokazSzczegolySzablonu(_styl.Szablon, zachowajUstawienia:=False)
                                             OdswiezPodgladStyluAsync(wymus:=True)
                                             If Me.WindowState = FormWindowState.Minimized Then
                                                 Me.WindowState = FormWindowState.Normal
                                             End If
                                             If Not Form1.TrybOkienBezAktywacji Then
                                                 Me.BringToFront()
                                                 Me.Activate()
                                                 SetForegroundWindow(Me.Handle)
                                             End If
                                         Catch ex As Exception
                                             If _form1 IsNot Nothing AndAlso Not _form1.IsDisposed Then
                                                 _form1.Enabled = True
                                                 If Not Form1.TrybOkienBezAktywacji Then _form1.Activate()
                                             End If
                                         End Try
                                     End Sub
        pasek.Show(_form1)
    End Sub

    Private Sub btnZaznaczNaMapie_Click(sender As Object, e As EventArgs) Handles btnZaznaczNaMapie.Click
        If _form1 Is Nothing Then Exit Sub

        ' Aktywuj i odblokuj okno główne przed pokazaniem pływającego paska
        _form1.UstawEdycjeXY(False)
        _form1.Enabled = True
        PrzywrocZMinimalizacji(_form1)
        _form1.Show()
        If Not Form1.TrybOkienBezAktywacji Then
            _form1.Activate()
            _form1.BringToFront()
            SetForegroundWindow(_form1.Handle)
        End If

        Me.Hide()

        Dim pasek As New FormPasekZaznaczania(_form1)
        AddHandler pasek.Zatwierdzono, Sub()
                                           Dim z = ZasiegZOknaGlownego()
                                           If z.Poprawny Then
                                               UstawProstokatKreatora(z, zOknaGlownego:=True)
                                           End If
                                       End Sub
        AddHandler pasek.FormClosed, Sub()
                                         Try
                                             If Me.IsDisposed Then
                                                 If _form1 IsNot Nothing AndAlso Not _form1.IsDisposed Then
                                                     _form1.Enabled = True
                                                     If Not Form1.TrybOkienBezAktywacji Then _form1.Activate()
                                                 End If
                                                 Exit Sub
                                             End If
                                             _form1.Enabled = False ' Przywróć blokadę modalną dla okna kreatora
                                             Me.Visible = True
                                             AktualizujPodgladObszaru()
                                             If Me.WindowState = FormWindowState.Minimized Then
                                                 Me.WindowState = FormWindowState.Normal
                                             End If
                                             If Not Form1.TrybOkienBezAktywacji Then
                                                 Me.BringToFront()
                                                 Me.Activate()
                                                 SetForegroundWindow(Me.Handle)
                                             End If
                                         Catch ex As Exception
                                             If _form1 IsNot Nothing AndAlso Not _form1.IsDisposed Then
                                                 _form1.Enabled = True
                                                 If Not Form1.TrybOkienBezAktywacji Then _form1.Activate()
                                             End If
                                         End Try
                                     End Sub
        pasek.Show(_form1)
    End Sub

    Private Sub btnWybierzTrase_Click(sender As Object, e As EventArgs) Handles btnWybierzTrase.Click
        Using dlg As New OpenFileDialog()
            dlg.Title = "Wskaż plik ze śladem trasy (GPX, KML, KMZ, GPKG)"
            dlg.Filter = "Pliki tras GPS i GIS (*.gpx;*.kml;*.kmz;*.gpkg)|*.gpx;*.kml;*.kmz;*.gpkg|Pliki GPX (*.gpx)|*.gpx|Pliki KML/KMZ (*.kml;*.kmz)|*.kml;*.kmz|GeoPackage (*.gpkg)|*.gpkg|Wszystkie pliki (*.*)|*.*"
            If dlg.ShowDialog(Me) = DialogResult.OK Then WczytajPlikTrasy(dlg.FileName)
        End Using
    End Sub

    ''' <summary>Wczytuje ślad trasy z pliku GPX/KML/KMZ/GPKG jako obszar mapy (przycisk albo plik upuszczony na okno).</summary>
    Friend Sub WczytajPlikTrasy(sciezka As String)
        Try
            Dim k As Korytarz
            If Path.GetExtension(sciezka).Equals(".gpkg", StringComparison.OrdinalIgnoreCase) Then
                Dim geometria = WyborWarstwyGeoPackage.Wczytaj(Me, sciezka, linie:=True)
                If geometria Is Nothing Then Exit Sub
                k = geometria.TrasaWgs84(Path.GetFileNameWithoutExtension(sciezka))
            Else
                k = Korytarz.WczytajTrase(sciezka)
            End If
            If k IsNot Nothing AndAlso k.Poprawny Then
                k.SzerokoscMetry = CDbl(numKorytarz.Value)
                _wybranyKorytarz = k
                _wybranyZasiegTrasy = k.Zasieg(UkladWspolrzednych.PL1992)
                _plikTrasy = sciezka
                btnProfilTrasy.Enabled = True
                Dim nazwaTrasy = If(Not String.IsNullOrEmpty(k.Nazwa), k.Nazwa, Path.GetFileNameWithoutExtension(sciezka))
                If String.IsNullOrEmpty(k.Nazwa) Then k.Nazwa = nazwaTrasy
                lblStatusTrasy.Text = $"Wczytano trasę: {nazwaTrasy} ({k.DlugoscKm:0.0} km, {k.LiczbaPunktow} pkt), pas {numKorytarz.Value} m"
                lblStatusTrasy.ForeColor = Color.FromArgb(0, 120, 50)
                If rbObszarTrasa.Checked Then
                    _wybranyZasieg = _wybranyZasiegTrasy
                    AktualizujPodgladObszaru()
                Else
                    rbObszarTrasa.Checked = True
                End If
            Else
                OdrzucTrase("Plik nie zawiera poprawnego śladu ani linii trasy.")
            End If
        Catch ex As Exception
            OdrzucTrase("Błąd odczytu trasy: " & OpisBledu.Z(ex))
        End Try
    End Sub

    Private Sub OdrzucTrase(komunikat As String)
        _wybranyKorytarz = Nothing
        _wybranyZasiegTrasy = New Zasieg()
        _plikTrasy = ""
        btnProfilTrasy.Enabled = False
        lblStatusTrasy.Text = komunikat
        lblStatusTrasy.ForeColor = Color.FromArgb(150, 55, 0)
        If rbObszarTrasa.Checked Then
            _wybranyZasieg = New Zasieg()
            AktualizujPodgladObszaru()
        End If
    End Sub

    Private Sub btnProfilTrasy_Click(sender As Object, e As EventArgs)
        If Not File.Exists(_plikTrasy) Then Exit Sub
        Using okno As New FormProfilNmt(_wybranyKorytarz, _plikTrasy)
            okno.ShowDialog(Me)
        End Using
    End Sub

    ''' <summary>Ścieżka jednego pliku GPX/KML/KMZ przeciąganego na okno (Nothing - inne dane).</summary>
    Friend Shared Function PlikTrasyZUpuszczenia(dane As IDataObject) As String
        If dane Is Nothing OrElse Not dane.GetDataPresent(DataFormats.FileDrop) Then Return Nothing
        Dim pliki = TryCast(dane.GetData(DataFormats.FileDrop), String())
        If pliki Is Nothing OrElse pliki.Length <> 1 Then Return Nothing
        Dim ext = Path.GetExtension(pliki(0)).ToLowerInvariant()
        Return If(ext = ".gpx" OrElse ext = ".kml" OrElse ext = ".kmz", pliki(0), Nothing)
    End Function

    ' Upuszczenie działa tylko w kroku 2 (wybór obszaru) - w innych krokach plik niczego nie zmienia
    Protected Overrides Sub OnDragEnter(e As DragEventArgs)
        MyBase.OnDragEnter(e)
        e.Effect = If(_biezacyKrok = 2 AndAlso Not _trwaPraca AndAlso PlikTrasyZUpuszczenia(e.Data) IsNot Nothing, DragDropEffects.Copy, DragDropEffects.None)
    End Sub

    Protected Overrides Sub OnDragDrop(e As DragEventArgs)
        MyBase.OnDragDrop(e)
        Dim plik = PlikTrasyZUpuszczenia(e.Data)
        If _biezacyKrok = 2 AndAlso plik IsNot Nothing Then WczytajPlikTrasy(plik)
    End Sub

    ''' <summary>Upuszczenie pliku na dowolną kontrolkę okna obsługuje formularz.</summary>
    Private Sub WlaczUpuszczanie(kontrolka As Control)
        kontrolka.AllowDrop = True
        If kontrolka IsNot Me Then
            AddHandler kontrolka.DragEnter, Sub(s, e) OnDragEnter(e)
            AddHandler kontrolka.DragDrop, Sub(s, e) OnDragDrop(e)
        End If
        For Each c As Control In kontrolka.Controls
            WlaczUpuszczanie(c)
        Next
    End Sub

    Private Sub numKorytarz_ValueChanged(sender As Object, e As EventArgs) Handles numKorytarz.ValueChanged
        If _wybranyKorytarz IsNot Nothing Then
            _wybranyKorytarz.SzerokoscMetry = CDbl(numKorytarz.Value)
            _wybranyZasiegTrasy = _wybranyKorytarz.Zasieg(UkladWspolrzednych.PL1992)
            lblStatusTrasy.Text = $"Korytarz: pas {numKorytarz.Value} m po obu stronach trasy - zasięg {ObszarKreatora.FormatujWymiary(_wybranyZasiegTrasy)}"
            If rbObszarTrasa.Checked Then
                _wybranyZasieg = _wybranyZasiegTrasy
                AktualizujPodgladObszaru()
            End If
        End If
    End Sub

    ''' <summary>Obszar podglądu: wybrany przez użytkownika albo przykładowy obszar stylu (Item2 = True).</summary>
    Private Shared Function PikselDopasowanegoPodgladu(zasieg As Zasieg, ramka As Control, bok As Integer, zoom As Double, minPiksel As Double) As Double
        Dim wypelnienie = Math.Max(1.0, Math.Max(ramka.Width, ramka.Height) / CDbl(bok))
        Return ObszarKreatora.PikselPodgladu(zasieg, CInt(ramka.Width / wypelnienie), CInt(ramka.Height / wypelnienie), minPiksel, zoom)
    End Function

    ''' <summary>Obrys wybranego prostokąta albo pas trasy na obrazie próbki o zasięgu <paramref name="z"/> narysowanym w <paramref name="obraz"/>.</summary>
    Private Sub RysujZasiegNaPodgladzie(g As Graphics, z As Zasieg, obraz As Rectangle)
        Dim punktEkranu = Function(p As PunktXY) New PointF(CSng(obraz.X + (p.Y - z.YLewy) * obraz.Width / z.Szerokosc),
                                                           CSng(obraz.Y + (z.XGora - p.X) * obraz.Height / z.Wysokosc))
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim trasa = PobierzEfektywnyKorytarz()
        If trasa IsNot Nothing Then
            Dim szer = CSng(Math.Max(1, 2 * trasa.SzerokoscMetry * obraz.Width / z.Szerokosc))
            Using pas As New Pen(Color.FromArgb(80, 17, 88, 183), szer) With {
                .StartCap = LineCap.Round, .EndCap = LineCap.Round, .LineJoin = LineJoin.Round},
                pedzel As New SolidBrush(pas.Color),
                os As New Pen(Color.FromArgb(230, 210, 20, 20), 1.5F)
                For Each linia In trasa.Linie
                    Dim punkty = linia.Select(Function(p) punktEkranu(UkladWspolrzednych.PL1992.ZWgs84(p))).ToArray()
                    If punkty.Length > 1 Then
                        g.DrawLines(pas, punkty)
                        g.DrawLines(os, punkty)
                    ElseIf punkty.Length = 1 Then
                        g.FillEllipse(pedzel, punkty(0).X - szer / 2, punkty(0).Y - szer / 2, szer, szer)
                    End If
                Next
            End Using
            Exit Sub
        End If
        Dim lewyGorny = punktEkranu(_wybranyZasieg.LewyGorny)
        Dim prawyDolny = punktEkranu(_wybranyZasieg.PrawyDolny)
        Dim obrys = RectangleF.FromLTRB(lewyGorny.X, lewyGorny.Y, prawyDolny.X, prawyDolny.Y)
        ' Tylko obrys (bez półprzezroczystego wypełnienia), aby nie przekłamywać kolorów podglądu stylu mapy.
        Using tlo As New Pen(Color.White, 3), linia As New Pen(StylOkien.Akcent, 2)
            g.DrawRectangle(tlo, obrys.X, obrys.Y, obrys.Width, obrys.Height)
            g.DrawRectangle(linia, obrys.X, obrys.Y, obrys.Width, obrys.Height)
        End Using
    End Sub

    Private Sub RysujPodzialkeKreatora(g As Graphics, podglad As Control, metryNaPiksel As Double)
        If metryNaPiksel <= 0 OrElse Not Double.IsFinite(metryNaPiksel) Then Return
        Dim zakres = metryNaPiksel * Px(105)
        Dim rzad = Math.Pow(10, Math.Floor(Math.Log10(zakres)))
        Dim metry = {5.0, 2.0, 1.0}.FirstOrDefault(Function(n) n * rzad <= zakres, 1.0) * rzad
        Dim szer = CInt(metry / metryNaPiksel)
        Dim ramka As New Rectangle(podglad.Width - Math.Max(szer + Px(20), Px(65)) - Px(9),
                                   podglad.Height - Px(42), Math.Max(szer + Px(20), Px(65)), Px(33))
        g.FillRectangle(Brushes.White, ramka)
        Dim opis = If(metry >= 1000, $"{metry / 1000:0.##} km", $"{metry:0.##} m")
        TextRenderer.DrawText(g, opis, Font, ramka, Color.Black, TextFormatFlags.HorizontalCenter)
        Dim lewy = ramka.Left + (ramka.Width - szer) \ 2
        Dim y = ramka.Bottom - Px(8)
        g.DrawLine(Pens.Black, lewy, y, lewy + szer, y)
        g.DrawLine(Pens.Black, lewy, y - Px(3), lewy, y + Px(3))
        g.DrawLine(Pens.Black, lewy + szer, y - Px(3), lewy + szer, y + Px(3))
    End Sub

    Private Sub RysujPustyPodglad(g As Graphics, bounds As Rectangle, tytul As String, opis As String)
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        Using bTlo As New SolidBrush(Color.FromArgb(248, 250, 253))
            g.FillRectangle(bTlo, bounds)
        End Using

        ' Subtelna siatka kartograficzna w tle
        Using pSiatka As New Pen(Color.FromArgb(230, 235, 242), 1.0!)
            For x = bounds.Left To bounds.Right Step 24
                g.DrawLine(pSiatka, x, bounds.Top, x, bounds.Bottom)
            Next
            For y = bounds.Top To bounds.Bottom Step 24
                g.DrawLine(pSiatka, bounds.Left, y, bounds.Right, y)
            Next
        End Using

        ' Tekst na środku
        Using fTytul As New Font("Segoe UI", 9.5!, FontStyle.Bold)
            Using bTytul As New SolidBrush(Color.FromArgb(70, 90, 120))
                Using sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                    Dim rectTytul As New Rectangle(bounds.Left + 10, bounds.Top + bounds.Height \ 2 - 24, bounds.Width - 20, 24)
                    g.DrawString(tytul, fTytul, bTytul, rectTytul, sf)
                End Using
            End Using
        End Using

        Using fOpis As New Font("Segoe UI", 8.0!, FontStyle.Regular)
            Using bOpis As New SolidBrush(Color.FromArgb(120, 130, 145))
                Using sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                    Dim rectOpis As New Rectangle(bounds.Left + 10, bounds.Top + bounds.Height \ 2 + 2, bounds.Width - 20, 36)
                    g.DrawString(opis, fOpis, bOpis, rectOpis, sf)
                End Using
            End Using
        End Using
    End Sub

#End Region

#Region "Własne style użytkownika"

    Private Shared ReadOnly Property PlikStylowWlasnych As String
        Get
            Return Program.SciezkaPlikuStanu(SzablonyWlasne.NazwaPliku)
        End Get
    End Property

    ''' <summary>Wczytuje style zapisane przez użytkownika do listy stylów (uszkodzony plik - komunikat, lista gotowych stylów działa dalej).</summary>
    Private Sub WczytajStyleWlasne()
        Try
            ZarzadcaSzablonow.UstawWlasne(SzablonyWlasne.Wczytaj(PlikStylowWlasnych))
        Catch ex As Exception
            ZarzadcaSzablonow.UstawWlasne(Nothing)
            MessageBox.Show("Nie udało się wczytać zapisanych stylów z pliku " & PlikStylowWlasnych & ": " & OpisBledu.Z(ex) & vbCrLf & vbCrLf &
                            "Kreator pokaże tylko gotowe style. Plik nie zostanie zmieniony, dopóki nie zapiszesz nowego stylu.",
                            "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    ''' <summary>Styl z bieżącej kompozycji kroku 3; punkt próbki - środek wybranego obszaru.</summary>
    Friend Function UtworzStylWlasny(nazwa As String) As SzablonMapy
        Return _styl.UtworzStylWlasny(nazwa, _wybranyZasieg)
    End Function

    Private Sub btnZapiszStyl_Click(sender As Object, e As EventArgs)
        If _styl.Szablon Is Nothing Then Exit Sub
        Dim proponowana = If(SzablonyWlasne.CzyWlasny(_styl.Szablon), _styl.Szablon.Nazwa, "Mój styl - " & _styl.Szablon.Nazwa)
        Dim nazwa = StylOkien.ZapytajOTekst(Me, "Zapisz jako styl", "Nazwa stylu na liście stylów kreatora:", proponowana)
        If String.IsNullOrWhiteSpace(nazwa) Then Exit Sub
        ZapiszStylWlasny(nazwa, Function(pytanie) MessageBox.Show(pytanie, "Zapisz jako styl", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes)
    End Sub

    ''' <summary>Zapisuje bieżącą kompozycję jako szablon i zaznacza go na liście; <paramref name="potwierdz"/> - pytanie o zastąpienie szablonu o tej nazwie.</summary>
    Friend Function ZapiszStylWlasny(nazwa As String, potwierdz As Func(Of String, Boolean)) As SzablonMapy
        Dim styl = UtworzStylWlasny(nazwa)
        If styl Is Nothing OrElse (styl.Warstwy.Count = 0 AndAlso styl.StopnieSkali.Count = 0) Then
            MessageBox.Show("Styl nie zawiera żadnej warstwy - nie ma czego zapisać.", "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return Nothing
        End If
        Dim lista = ZarzadcaSzablonow.PobierzWlasne().ToList()
        Dim istniejacy = lista.FindIndex(Function(x) String.Equals(x.Nazwa, nazwa, StringComparison.CurrentCultureIgnoreCase))
        If istniejacy >= 0 Then
            If Not potwierdz("Styl '" & nazwa & "' już istnieje. Zastąpić go bieżącą kompozycją?") Then Return Nothing
            lista(istniejacy) = styl
        Else
            lista.Add(styl)
        End If
        Try
            SzablonyWlasne.Zapisz(PlikStylowWlasnych, lista)
        Catch ex As Exception
            MessageBox.Show("Nie udało się zapisać stylu: " & OpisBledu.Z(ex), "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return Nothing
        End Try
        ZarzadcaSzablonow.UstawWlasne(lista)
        ' zapisany szablon zastępuje kompozycję - zaznaczamy go na liście (ustawienia są już w jego warstwach)
        _styl.Szablon = Nothing
        _ostatniSzablonId = styl.Id
        OdswiezListeSzablonow()
        Return styl
    End Function

    Private Sub btnUsunStyl_Click(sender As Object, e As EventArgs)
        Dim styl = _styl.Szablon
        If Not SzablonyWlasne.CzyWlasny(styl) Then Exit Sub
        If MessageBox.Show("Usunąć styl '" & styl.Nazwa & "' z listy? Tej operacji nie można cofnąć.", "Usuń styl",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Exit Sub
        UsunStylWlasny(styl)
    End Sub

    Friend Sub UsunStylWlasny(styl As SzablonMapy)
        Dim lista = ZarzadcaSzablonow.PobierzWlasne().Where(Function(x) x.Id <> styl.Id).ToList()
        Try
            SzablonyWlasne.Zapisz(PlikStylowWlasnych, lista)
        Catch ex As Exception
            MessageBox.Show("Nie udało się usunąć stylu: " & OpisBledu.Z(ex), "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End Try
        ZarzadcaSzablonow.UstawWlasne(lista)
        _styl.Szablon = Nothing
        _ostatniSzablonId = ""
        OdswiezListeSzablonow()
    End Sub

    Private Function BudujPrzepisBiezacegoStylu() As DaneZestawuGalerii
        If _styl.Szablon Is Nothing Then Return Nothing
        Dim biezacy = UtworzStylWlasny(_styl.Szablon.Nazwa)
        If biezacy Is Nothing Then Return Nothing
        Dim plan = If(_styl.PlanWlasny IsNot Nothing AndAlso _styl.PlanWlasny.Count > 1, _styl.PlanWlasny, Nothing)
        Return PrzekazZestawu.ZSzablonuMapy(biezacy, plan, _styl.Szablon.Nazwa)
    End Function

    Private Sub mnuEksportujStylPlik_Click(sender As Object, e As EventArgs)
        Dim dane = BudujPrzepisBiezacegoStylu()
        If dane Is Nothing OrElse (dane.Warstwy.Count = 0 AndAlso (dane.Skale Is Nothing OrElse dane.Skale.Count = 0)) Then
            MessageBox.Show(Me, "Wybierz styl zawierający warstwy.", "Eksport stylu", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Exit Sub
        End If
        Using dlg As New SaveFileDialog()
            dlg.Title = "Eksportuj styl mapy"
            dlg.Filter = "Przepis zestawu MapoTero (*.mapotero.json)|*.mapotero.json|Wszystkie pliki (*.*)|*.*"
            dlg.FileName = System.Text.RegularExpressions.Regex.Replace(If(dane.Nazwa, "szablon"), "[^\w\-]+", "_").Trim("_"c) & ".mapotero.json"
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Exit Sub
            Try
                File.WriteAllText(dlg.FileName, PrzekazZestawu.DoTekstu(dane), New System.Text.UTF8Encoding(False))
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się zapisać pliku: " & OpisBledu.Z(ex), "Eksport stylu", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Using
    End Sub

    Private Sub mnuKopiujStylSchowek_Click(sender As Object, e As EventArgs)
        Dim dane = BudujPrzepisBiezacegoStylu()
        If dane Is Nothing Then Exit Sub
        Try
            Clipboard.SetText(PrzekazZestawu.DoTekstu(dane))
        Catch ex As Exception
            MessageBox.Show(Me, "Nie udało się skopiować stylu do schowka: " & OpisBledu.Z(ex), "Eksport stylu", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub mnuImportujStylPlik_Click(sender As Object, e As EventArgs)
        Using dlg As New OpenFileDialog()
            dlg.Title = "Importuj styl mapy"
            dlg.Filter = "Przepis zestawu MapoTero (*.mapotero.json;*.mapotero)|*.mapotero.json;*.mapotero;*.json|Wszystkie pliki (*.*)|*.*"
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Exit Sub
            Try
                ImportujPrzepisStylu(File.ReadAllText(dlg.FileName, System.Text.Encoding.UTF8))
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się wczytać stylu: " & OpisBledu.Z(ex), "Import stylu", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Using
    End Sub

    Private Sub mnuWklejStylSchowek_Click(sender As Object, e As EventArgs)
        Try
            If Not Clipboard.ContainsText() Then
                MessageBox.Show(Me, "Schowek nie zawiera stylu w formacie JSON.", "Import stylu", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Exit Sub
            End If
            ImportujPrzepisStylu(Clipboard.GetText())
        Catch ex As Exception
            MessageBox.Show(Me, "Nie udało się wczytać stylu ze schowka: " & OpisBledu.Z(ex), "Import stylu", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub ImportujPrzepisStylu(json As String)
        Dim dane = PrzekazZestawu.ZTekstu(json)
        Dim zrodla = _styl.ZrodlaMap()
        Dim styl As SzablonMapy = Nothing
        Dim planWlasny As List(Of PlanStopnia) = Nothing
        Dim pominiete As New List(Of String)()

        If dane.Skale IsNot Nothing AndAlso dane.Skale.Count > 1 Then
            Dim wynik = PrzekazZestawu.ZbudujSzablonWieloskalowy(dane, zrodla)
            styl = wynik.Szablon
            planWlasny = wynik.PlanWlasny
            pominiete.AddRange(wynik.Pominiete)
        Else
            Dim wynik = PrzekazZestawu.ZbudujZestaw(dane, zrodla)
            pominiete.AddRange(wynik.Pominiete)
            If wynik.Zestaw.Liczba > 0 Then
                Dim rozdziel = PrzekazZestawu.WykryjRozpietoscSkal(wynik.Zestaw) AndAlso
                               MessageBox.Show(Me, "Przepis ma warstwy o dużej rozpiętości skal. Rozdzielić je automatycznie na osobne stopnie skali?",
                                               "Mapa wieloskalowa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes
                styl = PrzekazZestawu.UtworzStylSzablonu(wynik.Zestaw, dane.Nazwa, rozdzielSkale:=rozdziel)
            End If
        End If

        If styl Is Nothing Then
            Dim szczegoly = If(pominiete.Count > 0, " (" & String.Join(", ", pominiete) & ")", "")
            MessageBox.Show(Me, "Nie rozpoznano żadnej warstwy stylu" & szczegoly & ".", "Import stylu", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If

        Dim lista = ZarzadcaSzablonow.PobierzWlasne().ToList()
        Dim istniejacy = lista.FindIndex(Function(x) String.Equals(x.Nazwa, styl.Nazwa, StringComparison.CurrentCultureIgnoreCase))
        If istniejacy >= 0 Then
            If MessageBox.Show(Me, "Styl '" & styl.Nazwa & "' już istnieje. Zastąpić go?", "Import stylu",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Exit Sub
            lista(istniejacy) = styl
        Else
            lista.Add(styl)
        End If
        SzablonyWlasne.Zapisz(PlikStylowWlasnych, lista)
        ZarzadcaSzablonow.UstawWlasne(lista)
        _styl.Szablon = Nothing
        _ostatniSzablonId = styl.Id
        _poczatkowyPlanWlasny = If(planWlasny IsNot Nothing AndAlso planWlasny.Count > 1, planWlasny, Nothing)
        OdswiezListeSzablonow()
        If pominiete.Count > 0 Then
            MessageBox.Show(Me, "Zaimportowano styl '" & styl.Nazwa & "', ale pominięto niedostępne warstwy: " & String.Join(", ", pominiete),
                            "Import stylu", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End If
    End Sub

#End Region

#Region "Krok 4: Zapis i opcje zaawansowane"

    Private Sub btnPrzegladajDocelowy_Click(sender As Object, e As EventArgs) Handles btnPrzegladajDocelowy.Click
        Using dlg As New SaveFileDialog()
            Dim rozszerzenie = RozszerzenieDlaWyboru()
            dlg.Title = "Wskaż plik docelowy mapy"
            Select Case rozszerzenie
                Case ".dxf" : dlg.Filter = "Rysunek DXF (*.dxf)|*.dxf|Wszystkie pliki (*.*)|*.*"
                Case ".jpg" : dlg.Filter = "Obraz JPEG (*.jpg)|*.jpg"
                Case ".png" : dlg.Filter = "Obraz PNG (*.png)|*.png"
                Case Else : dlg.Filter = ZarzadcaSzablonow.FiltrPliku(_formatDocelowy)
            End Select
            dlg.DefaultExt = rozszerzenie.TrimStart("."c)
            dlg.AddExtension = True
            dlg.FileName = Path.GetFileName(txtSciezkaDocelowa.Text)
            Dim dir = ""
            Try
                dir = Path.GetDirectoryName(txtSciezkaDocelowa.Text)
            Catch ex As ArgumentException
            End Try
            dlg.InitialDirectory = If(Not String.IsNullOrEmpty(dir) AndAlso Directory.Exists(dir), dir, FolderDownload)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                _sciezkaZmienionaPrzezUzytkownika = True
                txtSciezkaDocelowa.Text = PodsumowanieKreatora.DopasujRozszerzenieSciezki(dlg.FileName, rozszerzenie)
            End If
        End Using
    End Sub

    Private Sub txtSciezkaDocelowa_TextChanged(sender As Object, e As EventArgs) Handles txtSciezkaDocelowa.TextChanged
        ' Pole jest wąskie - pełna ścieżka w podpowiedzi
        _podpowiedzi.SetToolTip(txtSciezkaDocelowa, txtSciezkaDocelowa.Text)
        OdswiezPolaSciezki()
    End Sub

    Private Sub rbWariant_CheckedChanged(sender As Object, e As EventArgs) Handles rbWariantPojedynczy.CheckedChanged, rbWariantWielopoziomowy.CheckedChanged
        If _biezacyKrok = 4 AndAlso Not _wTrakciePodsumowania AndAlso DirectCast(sender, RadioButton).Checked Then
            PrzygotujPodsumowanie()
        End If
    End Sub

    Private Sub numZoomMin_ValueChanged(sender As Object, e As EventArgs) Handles numZoomMin.ValueChanged
        If numZoomMin.Value > numZoomMax.Value Then
            numZoomMax.Value = Math.Min(numZoomMax.Maximum, numZoomMin.Value)
        End If
        OdswiezOpisFormatuPoZmianieZoomu()
    End Sub

    Private Sub numZoomMax_ValueChanged(sender As Object, e As EventArgs) Handles numZoomMax.ValueChanged
        If numZoomMax.Value < numZoomMin.Value Then
            numZoomMin.Value = Math.Max(numZoomMin.Minimum, numZoomMax.Value)
        End If
        OdswiezOpisFormatuPoZmianieZoomu()
    End Sub

    Private Sub OdswiezOpisFormatuPoZmianieZoomu()
        If _biezacyKrok = 4 AndAlso chkWlasnyZoom.Checked AndAlso Not _wTrakciePodsumowania Then PrzygotujPodsumowanie()
    End Sub

    ''' <summary>
    ''' Korekta obrazu domyślnie wyłączona (decyzja autora: użytkownik sam ją reguluje). Profil sugerowany - Garmin MIP
    ''' dla odbiorników Garmin albo profil stylu - pojawia się dopiero po otwarciu okna korekty lub zaznaczeniu pola.
    ''' </summary>
    Private Sub UstawKorekteDomyslna()
        _celKorekty = _wybranyCel
        _opcjeKorekty = New OpcjeKorekcjiMip()
        _opcjeKorekty.Resetuj()
        chkKorektaObrazu.Checked = False
        AktualizujOpisKorekty()
    End Sub

    Private Function OpcjeKorektyDoOkna() As OpcjeKorekcjiMip
        Return _styl.OpcjeKorektyDoOkna(_opcjeKorekty, _wybranyCel)
    End Function

    Private Sub AktualizujOpisKorekty()
        If lblProfilKorekty Is Nothing Then Exit Sub
        lblProfilKorekty.Text = _styl.OpisKorekty(chkKorektaObrazu.Checked, _opcjeKorekty, _wybranyCel)
        If btnDostosujKorekte IsNot Nothing Then
            btnDostosujKorekte.Enabled = chkKorektaObrazu.Checked
        End If
        If cboProfilKorekty IsNot Nothing Then
            cboProfilKorekty.Enabled = chkKorektaObrazu.Checked
        End If
    End Sub

    Private Sub chkKorektaObrazu_CheckedChanged(sender As Object, e As EventArgs) Handles chkKorektaObrazu.CheckedChanged
        _styl.WlaczKorekte(_opcjeKorekty, chkKorektaObrazu.Checked, _wybranyCel)
        AktualizujOpisKorekty()
    End Sub

    Private Sub cboProfilKorekty_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboProfilKorekty.SelectedIndexChanged
        'lista profili ukryta - profil wybiera się w oknie korekty (przycisk „Korekta obrazu…”)
    End Sub

    Private Sub btnDostosujKorekte_Click(sender As Object, e As EventArgs) Handles btnDostosujKorekte.Click
        Using dlg As New FormPodgladMip(OpcjeKorektyDoOkna(), _ostatniaProbkaBmp)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                _opcjeKorekty = dlg.Opcje.Kopia()
                chkKorektaObrazu.Checked = _opcjeKorekty.Wlaczona
                AktualizujOpisKorekty()
            End If
        End Using
    End Sub

    Private Sub numRozmiarPiksela_ValueChanged(sender As Object, e As EventArgs) Handles numRozmiarPiksela.ValueChanged
        If _biezacyKrok = 4 Then
            PrzygotujPodsumowanie()
        End If
    End Sub

    Private Sub chkWlasnyZoom_CheckedChanged(sender As Object, e As EventArgs) Handles chkWlasnyZoom.CheckedChanged
        If _biezacyKrok = 4 Then
            PrzygotujPodsumowanie()
        Else
            numZoomMin.Enabled = chkWlasnyZoom.Checked
            numZoomMax.Enabled = chkWlasnyZoom.Checked
        End If
    End Sub

    Private Sub btnOtworzWieloskalowy_Click(sender As Object, e As EventArgs) Handles btnOtworzWieloskalowy.Click
        Dim zestaw = _styl.UtworzZestaw()
        Dim zMin = CInt(numZoomMin.Value)
        Dim zMax = CInt(numZoomMax.Value)

        Dim uklad = UkladWspolrzednych.PL1992
        Dim plikDocelowy = txtSciezkaDocelowa.Text.Trim()
        Dim probka = _ostatniaProbkaBmp

        Using dlg As New FormZaawansowanyMbtiles()
            If dlg.OtworzDlaKreatora(zestaw, _wybranyZasieg, uklad, plikDocelowy, zMin, zMax, _opcjeKorekty, probka, Me, _silnikPodgladuStylu) Then
                dlg.PobierzUstawieniaDlaKreatora(zestaw, zMin, zMax, _opcjeKorekty, plikDocelowy)
                If Not String.Equals(plikDocelowy, txtSciezkaDocelowa.Text.Trim(), StringComparison.OrdinalIgnoreCase) Then
                    _sciezkaZmienionaPrzezUzytkownika = True
                    txtSciezkaDocelowa.Text = plikDocelowy
                End If
                _styl.ZestawNiestandardowy = zestaw
                PokazSzczegolySzablonu(_styl.Szablon, False)

                _wTrakciePodsumowania = True
                Try
                    chkWlasnyZoom.Checked = True
                    numZoomMin.Value = Math.Max(numZoomMin.Minimum, Math.Min(numZoomMin.Maximum, zMin))
                    numZoomMax.Value = Math.Max(numZoomMax.Minimum, Math.Min(numZoomMax.Maximum, zMax))
                    chkKorektaObrazu.Checked = _opcjeKorekty.Wlaczona
                Finally
                    _wTrakciePodsumowania = False
                End Try
                PrzygotujPodsumowanie()

                MessageBox.Show("Zastosowano parametry warstw i powiększeń z podglądu kafli.", "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        End Using
    End Sub

#End Region

#Region "Krok 5: Generowanie i wykonanie"

    ''' <summary>Folder segmentów sesji kreatora w folderze download programu (dawniej %TEMP% - nigdy nieusuwany, a „Przejdź do mapy” wczytywał z niego sesję, którą Windows mógł wyczyścić).</summary>
    Private Shared Function FolderSesjiKreatora(plikDocelowy As String) As String
        Dim baza = FolderDownload
        Try
            If String.IsNullOrEmpty(baza) Then Throw New DirectoryNotFoundException()
            Directory.CreateDirectory(baza)
        Catch ex As Exception
            baza = Path.GetTempPath()
        End Try
        Return Path.Combine(baza, PodsumowanieKreatora.NazwaFolderuSesji(plikDocelowy, DateTime.Now)) & "\"
    End Function

    ''' <summary>Czy kreator utworzy mapę wieloskalową (osobne pobranie każdego stopnia skali).</summary>
    Private Function CzyWieloskalowaAktywna() As Boolean
        Return _styl.WieloskalowaAktywna(_formatDocelowy, chkWieloskalowa.Checked)
    End Function

    Private Function KrotszyBokObszaru() As Double
        Return Math.Min(_wybranyZasieg.Szerokosc, _wybranyZasieg.Wysokosc)
    End Function

    ''' <summary>Plan skal z okna „Ustawienia skal” albo automatyczny (kopia).</summary>
    Private Function PlanBiezacy() As List(Of PlanStopnia)
        Return _styl.PlanBiezacy(CDbl(numRozmiarPiksela.Value), ObszarKreatora.SzerokoscGeo(_wybranyZasieg),
                                 _ortofotomapaMozliwa AndAlso chkOrtofotomapa.Checked, KrotszyBokObszaru())
    End Function

    Private Function PobierzWybranyUklad() As UkladWspolrzednych
        If _wybranyCel = CelMapy.ProjektCad AndAlso cboUkladCad.SelectedIndex >= 0 Then
            Select Case cboUkladCad.SelectedIndex
                Case 0 : Return UkladWspolrzednych.PL2000Strefa5
                Case 1 : Return UkladWspolrzednych.PL2000Strefa6
                Case 2 : Return UkladWspolrzednych.PL2000Strefa7
                Case 3 : Return UkladWspolrzednych.PL2000Strefa8
                Case Else : Return UkladWspolrzednych.PL1992
            End Select
        End If
        Return UkladWspolrzednych.PL1992
    End Function

    Private Sub cboUkladCad_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboUkladCad.SelectedIndexChanged
        If _ustawiamUkladCad Then Return
        If cboUkladCad.Focused Then _ukladCadWybranyRecznie = True
        If _biezacyKrok = 4 Then
            PrzygotujPodsumowanie()
        End If
    End Sub

    Private Function ZasiegArkuszaCad(uklad As UkladWspolrzednych, piksel As Double) As Zasieg
        Dim z = If(uklad.Epsg = UkladWspolrzednych.PL1992.Epsg, _wybranyZasieg, UkladWspolrzednych.PL1992.PrzeliczZasieg(uklad, _wybranyZasieg))
        Return PodsumowanieKreatora.ZasiegKwadratowychPikseli(z, piksel)
    End Function

    Private Function SzacujWynik(piksel As Double, korytarz As Korytarz, plan As List(Of PlanStopnia), zestaw As ZestawWarstw) As SzacunekKreatora
        Dim uklad = PobierzWybranyUklad()
        Dim zasiegEfektywny = If(_wybranyCel = CelMapy.ProjektCad, ZasiegArkuszaCad(uklad, piksel), _wybranyZasieg)
        If plan IsNot Nothing Then
            Return ZarzadcaSzablonow.SzacujWieloskalowo(plan, zasiegEfektywny, korytarz, uklad,
                zrodlaStopni:=plan.Select(Function(p) _styl.UtworzZestawStopnia(p).GrupyZapytan().Count).ToArray())
        End If
        Return ZarzadcaSzablonow.SzacujParametry(zasiegEfektywny, piksel, ZarzadcaSzablonow.BokSegmentuKreatora(zasiegEfektywny, piksel),
            korytarz, uklad, _formatDocelowy, ZarzadcaSzablonow.CzyFormatWielopoziomowy(_formatDocelowy),
            zestaw.GrupyZapytan().Count, przyciety:=True)
    End Function

    Private Sub btnUstawieniaSkal_Click(sender As Object, e As EventArgs)
        OtworzUstawieniaSkal()
    End Sub

    Private Sub OtworzUstawieniaSkal()
        If _styl.Szablon Is Nothing Then Exit Sub
        Dim piksel = If(_biezacyKrok = 4, CDbl(numRozmiarPiksela.Value), If(_styl.Szablon.DomyslnyPiksel > 0, _styl.Szablon.DomyslnyPiksel, 1.0))
        Dim szerokoscGeo = ObszarKreatora.SzerokoscGeo(_wybranyZasieg)
        Dim krotszyBok = KrotszyBokObszaru()
        Dim zOrto = _ortofotomapaMozliwa AndAlso chkOrtofotomapa.Checked
        Dim planStart = _styl.PlanDoEdycjiSkal(piksel, szerokoscGeo, zOrto, krotszyBok)
        Dim planAuto = _styl.PlanAutomatyczny(piksel, szerokoscGeo, zOrto, krotszyBok)
        Dim punktProbki = _styl.PunktProbki(_wlasnyPunktStylu, _wybranyZasieg)
        Using okno As New FormSkaleMapy(_styl.Szablon, planStart, planAuto, szerokoscGeo, _styl.ZrodlaMap(), punktProbki, krotszyBok)
            If okno.ShowDialog(Me) = DialogResult.OK Then
                _styl.PlanWlasny = okno.Wynik
                _styl.ZestawNiestandardowy = Nothing
                If okno.Wynik.Count > 1 Then chkWieloskalowa.Checked = True
                PokazSzczegolySzablonu(_styl.Szablon, True)
                If _biezacyKrok = 4 Then PrzygotujPodsumowanie()
            End If
        End Using
    End Sub

    ''' <summary>
    ''' Udział bieli w próbce podkładu z podglądu stylu - tylko gdy próbkę pobrano przy podobnym pikselu (ta sama skala
    ''' mapy; TOPO przy 2,65 m to już barwna mapa 1:25 000, a przy 1,3 m skan 1:10 000). Inaczej Nothing.
    ''' </summary>
    Private Function UdzialBieliProbkiStylu(podklad As WarstwaWybrana, piksel As Double) As Double?
        Dim pikselProbki = _silnikPodgladuStylu.PikselProbki
        If piksel <= 0 OrElse pikselProbki <= 0 OrElse Math.Abs(Math.Log(piksel / pikselProbki)) > Math.Log(1.5) Then Return Nothing
        Return _silnikPodgladuStylu.UdzialBieli(podklad)
    End Function

    Private Function UtworzZadaniePobierania(zestaw As ZestawWarstw, siatka As Siatka, folder As String, korytarz As Korytarz, Optional uklad As UkladWspolrzednych = Nothing) As ZadaniePobierania
        If korytarz IsNot Nothing Then korytarz.Zapisz(Path.Combine(folder, Korytarz.NazwaPliku))
        Dim zadanie As New ZadaniePobierania With {
            .AdresSerwera = zestaw(0).Adres,
            .Warstwy = zestaw.Nazwy(),
            .Krycia = zestaw.Krycia(),
            .TrybyMieszania = zestaw.TekstTrybowMieszania(),
            .Adresy = zestaw.Adresy(),
            .Zbiory = zestaw.Zbiory(),
            .ZrodlaMap = _styl.ZrodlaMap(),
            .Uklad = If(uklad, UkladWspolrzednych.PL1992),
            .Siatka = siatka,
            .Format = "png",
            .Przezroczystosc = StylKreatora.PrzezroczystoscKreatora(zestaw),
            .Prefiks = "seg",
            .Folder = folder,
            .Korytarz = korytarz,
            .LiczbaWatkow = Math.Max(1, Math.Min(4, Ustawienia.LiczbaWatkow)),
            .IloscProb = Math.Max(2, Ustawienia.IloscProbPobrania),
            .PrzerwaSekundy = Math.Max(3, Ustawienia.PrzerwaMiedzyProbami),
            .PrzerwyPonowienPustych = PustaWarstwa.PrzerwyZTekstu(Ustawienia.PrzerwyPonowienPustychWarstw),
            .LimitCzasuSekundy = Math.Max(30, Math.Min(120, Ustawienia.LimitCzasuSekundy))}
        Dim historyczne = zestaw.Warstwy.Where(Function(w) String.Equals(w.Zbior, ZarzadcaSzablonow.ZbiorMapHistorycznych, StringComparison.OrdinalIgnoreCase) AndAlso
                                                                    w.Krycie > 0).ToArray()
        If historyczne.Length > 0 Then
            zadanie.KontrolaPodkladu = New KontrolaPokryciaPodkladu(historyczne, siatka.Obszar, korytarz?.UtworzMaske(siatka.Obszar, zadanie.Uklad))
        End If
        Dim z = siatka.Obszar
        Dim kultura = CultureInfo.InvariantCulture
        Dim sesja As New KonfiguracjaSesji With {
            .Folder = folder, .RodzajMapy = zestaw(0).Zbior, .AdresSerwera = zadanie.AdresSerwera,
            .XDol = z.XDol.ToString(kultura), .YLewy = z.YLewy.ToString(kultura),
            .XGora = z.XGora.ToString(kultura), .YPrawy = z.YPrawy.ToString(kultura),
            .RozmiarPiksela = siatka.RozmiarPiksela.ToString(kultura), .BokSegmentuPx = siatka.BokSegmentuPx.ToString(kultura),
            .UkladEpsg = zadanie.Uklad.Epsg, .LiczbaWarstw = zestaw.Liczba, .KrycieWarstw = zestaw.TekstKrycia(),
            .AdresyWarstw = ZestawWarstw.Polacz(zadanie.Adresy), .ZbioryWarstw = ZestawWarstw.Polacz(zadanie.Zbiory),
            .TrybyMieszaniaWarstw = zadanie.TrybyMieszania, .Prefiks = zadanie.Prefiks, .Format = zadanie.Format,
            .Numeracja = Siatka.TekstStylu(zadanie.Numeracja), .Przezroczystosc = zadanie.Przezroczystosc,
            .DataPobrania = DateTime.Today.ToString("yyyy-MM-dd", kultura)}
        Dim obszar = ObszarDoPobrania(korytarz, siatka, zadanie.Uklad)
        Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, zadanie.Uklad)
        zadanie.PlanObszaru = plan
        sesja.IdentyfikatorPlanu = plan.IdentyfikatorPlanu
        If obszar.Rodzaj <> RodzajObszaruPobierania.Prostokat AndAlso obszar.Rodzaj <> RodzajObszaruPobierania.Korytarz Then
            sesja.WymaganaGeometria = GeometriaSesji.NazwaPlikuObszaru
        End If
        zadanie.Warstwy.CopyTo(sesja.Warstwy)
        GeometriaSesji.ZapiszPareSesjiAtomowo(folder, sesja, KodowanieSystemowe(), obszar)
        Return zadanie
    End Function

    ''' <summary>
    ''' Obszar pobierania kreatora: trasa, obrys narysowany na mapie (tylko gdy wybrany jest jego zasięg) albo prostokąt.
    ''' Wspólny dla generowania i kolejki - kolejka brała obrys z mapy także wtedy, gdy w kreatorze wybrano inne miejsce.
    ''' </summary>
    Private Function ObszarDoPobrania(korytarz As Korytarz, siatka As Siatka, uklad As UkladWspolrzednych) As ObszarPobierania
        If korytarz IsNot Nothing AndAlso korytarz.Poprawny Then Return ObszarPobierania.ZKorytarza(korytarz)
        Dim obszarZMapy = If(korytarz Is Nothing AndAlso _form1 IsNot Nothing, _form1.BiezacyObszarPobierania(), Nothing)
        If obszarZMapy IsNot Nothing AndAlso obszarZMapy.Rodzaj <> RodzajObszaruPobierania.Prostokat AndAlso obszarZMapy.Rodzaj <> RodzajObszaruPobierania.Korytarz AndAlso
           Math.Abs(siatka.Obszar.XDol - _wybranyZasiegZMapy.XDol) < 1.0 AndAlso Math.Abs(siatka.Obszar.YLewy - _wybranyZasiegZMapy.YLewy) < 1.0 Then
            Return obszarZMapy
        End If
        Return ObszarPobierania.ZProstokata(siatka.Obszar, uklad)
    End Function

    ''' <summary>Warstwa zestawu kreatora z parametrami usługi ze zbioru map (format, limity serwera, kafle).</summary>
    Private Shared Function WarstwaKolejki(w As WarstwaWybrana, zrodla As Dictionary(Of String, PlikWarstw)) As WarstwaZadaniaKolejki
        Dim zrodlo As PlikWarstw = Nothing
        If Not String.IsNullOrEmpty(w.Zbior) Then zrodla.TryGetValue(w.Zbior, zrodlo)
        Return WarstwaZadaniaKolejki.ZeZrodla(w.Zbior, w.Nazwa, w.Adres, w.Krycie, w.TrybMieszania, zrodlo)
    End Function

    Private Sub btnDodajDoKolejki_Click(sender As Object, e As EventArgs)
        If _trwaPraca Then Exit Sub
        If CzyTrybAtlasu() OrElse _wybranyCel = CelMapy.ProjektCad Then Exit Sub
        Dim plikDocelowy = txtSciezkaDocelowa.Text.Trim()
        If String.IsNullOrWhiteSpace(plikDocelowy) Then
            MessageBox.Show(Me, "Wskaż ścieżkę pliku docelowego.", "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If
        If Not Path.IsPathRooted(plikDocelowy) Then
            plikDocelowy = Path.Combine(If(Not String.IsNullOrEmpty(FolderDownload), FolderDownload,
                                           Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)), plikDocelowy)
        End If
        Dim piksel = CDbl(numRozmiarPiksela.Value)
        Dim korytarz = PobierzEfektywnyKorytarz()
        Dim zestaw = _styl.UtworzZestaw(piksel)
        If zestaw.Liczba = 0 Then Exit Sub
        Dim ukladDocelowy = PobierzWybranyUklad()
        Dim siatka = PodsumowanieKreatora.SiatkaKreatora(_wybranyZasieg, piksel)
        If Not siatka.Poprawna Then Exit Sub
        Dim wieloskalowa = CzyWieloskalowaAktywna()
        Dim plan = If(wieloskalowa, PlanBiezacy(), Nothing)
        Dim folderSesji = FolderSesjiKreatora(plikDocelowy)
        Dim obszar = ObszarDoPobrania(korytarz, siatka, ukladDocelowy)
        Dim zrodla = _styl.ZrodlaMap()

        Dim def As New DefinicjaZadaniaKolejki With {
            .Nazwa = Path.GetFileNameWithoutExtension(plikDocelowy),
            .RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj,
            .FolderSesji = folderSesji,
            .Obszar = New ParametryObszaruKolejki With {
                .KodEpsg = ukladDocelowy.Epsg,
                .XDol = siatka.Obszar.XDol, .YLewy = siatka.Obszar.YLewy, .XGora = siatka.Obszar.XGora, .YPrawy = siatka.Obszar.YPrawy,
                .PikselMetry = siatka.RozmiarPiksela,
                .BokSegmentuPiksele = siatka.BokSegmentuPx,
                .NumeracjaTekst = Siatka.TekstStylu(Siatka.StylZTekstu(Ustawienia.Numeracja)),
                .IdentyfikatorPlanu = PlanSegmentowObszaru.Utworz(obszar, siatka, ukladDocelowy).IdentyfikatorPlanu,
                .GeometriaObszaru = If(obszar.Rodzaj <> RodzajObszaruPobierania.Prostokat, GeometriaSesji.DoJson(obszar), "")
            },
            .Pobieranie = New ParametryPobieraniaKolejki With {
                .FormatObrazu = "png",
                .Prefiks = "mapa",
                .Przezroczystosc = StylKreatora.PrzezroczystoscKreatora(zestaw),
                .LiczbaWatkow = Math.Max(1, Math.Min(4, Ustawienia.LiczbaWatkow)),
                .IloscProb = Math.Max(2, Ustawienia.IloscProbPobrania),
                .PrzerwaSekundy = Math.Max(3, Ustawienia.PrzerwaMiedzyProbami),
                .LimitCzasuSekundy = Math.Max(30, Math.Min(120, Ustawienia.LimitCzasuSekundy))
            },
            .Eksport = New ParametryEksportuKolejki With {
                .Rodzaj = _formatDocelowy,
                .PlikDocelowy = plikDocelowy,
                .NazwaMapy = Path.GetFileNameWithoutExtension(plikDocelowy),
                .PoziomMin = CInt(numZoomMin.Value),
                .PoziomMax = CInt(numZoomMax.Value),
                .JakoscJpeg = 85,
                .KaflePng = (_formatDocelowy = RodzajEksportu.MBTiles OrElse _formatDocelowy = RodzajEksportu.SQLiteDB),
                .PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
            }
        }
        For Each w In zestaw.Warstwy
            def.Warstwy.Add(WarstwaKolejki(w, zrodla))
        Next
        If wieloskalowa AndAlso plan IsNot Nothing AndAlso plan.Count > 1 Then
            def.Eksport.TrybWykonania = If(_formatDocelowy = RodzajEksportu.MBTiles OrElse _formatDocelowy = RodzajEksportu.GeoPackage,
                                           RodzajWykonaniaEksportu.KompilacjaMbtiles,
                                           RodzajWykonaniaEksportu.WieloskalowyZeZrodelPoziomow)
            For i = 0 To plan.Count - 1
                Dim st = plan(i)
                Dim zsSt = _styl.UtworzZestaw(st.Stopien.Piksel, st.Stopien)
                Dim fSt = PodsumowanieKreatora.FolderStopnia(folderSesji, i)
                Dim dSt As New StopienSkaliKolejki With {
                    .NazwaStopnia = st.Stopien.Opis,
                    .FolderSesji = fSt,
                    .PikselMetry = st.Stopien.Piksel,
                    .PoziomMin = st.PoziomMin,
                    .PoziomMax = st.PoziomMax
                }
                For Each w In zsSt.Warstwy
                    dSt.Warstwy.Add(WarstwaKolejki(w, zrodla))
                Next
                def.StopnieSkali.Add(dSt)
            Next
        End If
        Dim wal = WalidacjaZadaniaKolejki.Waliduj(def, tylkoWydaniePierwsze:=False)
        If Not wal.CzyPoprawne Then
            MessageBox.Show(Me, "Nie można dodać zadania do kolejki:" & vbCrLf & String.Join(vbCrLf, wal.Bledy),
                            "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If
        Dim kolejka = KolejkaSesjiService.SprobujOtworzyc(Me)
        If kolejka Is Nothing Then Exit Sub
        kolejka.DodajZadanie(def)
        MessageBox.Show(Me, $"Dodano zadanie '{def.Nazwa}' do kolejki zadań.", "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Async Sub btnGeneruj_Click(sender As Object, e As EventArgs) Handles btnGeneruj.Click
        _poprzednieBrakujaceSegmenty = Nothing
        _generujAtlas = CzyTrybAtlasu()
        Dim plikDocelowy As String
        If _generujAtlas Then
            Dim folderBaza = If(Not String.IsNullOrEmpty(FolderDownload), FolderDownload,
                                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory))
            plikDocelowy = Path.Combine(folderBaza, ProponowanaNazwaPliku() & ".pdf")
        Else
            Dim rozszerzenie = RozszerzenieDlaWyboru()
            plikDocelowy = txtSciezkaDocelowa.Text.Trim()
            If String.IsNullOrWhiteSpace(plikDocelowy) Then
                MessageBox.Show("Wskaż ścieżkę pliku docelowego.", "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit Sub
            End If

            Try
                ' Sama nazwa pliku trafia do folderu download (dawniej do bieżącego folderu procesu, np. folderu programu)
                If Not Path.IsPathRooted(plikDocelowy) Then
                    plikDocelowy = Path.Combine(If(Not String.IsNullOrEmpty(FolderDownload), FolderDownload,
                                                   Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)), plikDocelowy)
                End If
                plikDocelowy = Path.GetFullPath(PodsumowanieKreatora.DopasujRozszerzenieSciezki(plikDocelowy, rozszerzenie))
                Dim folderZapisu = Path.GetDirectoryName(plikDocelowy)
                If Not String.IsNullOrEmpty(folderZapisu) AndAlso Not Directory.Exists(folderZapisu) Then
                    Directory.CreateDirectory(folderZapisu)
                End If
            Catch ex As Exception
                MessageBox.Show("Nie można zapisać pliku w tym miejscu: " & OpisBledu.Z(ex), "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit Sub
            End Try

            If IstniejeWynikKreatora(plikDocelowy) Then
                If _sciezkaZmienionaPrzezUzytkownika Then
                    Dim pytanie As String
                    If _wybranyCel = CelMapy.ProjektCad Then
                        Dim kolizje = KolizjePakietuCad(plikDocelowy, FormatArkuszaCad(PobierzEfektywnyKorytarz()), CzyCadZLisp())
                        pytanie = "Zastąpić istniejące pliki projektu CAD?" & vbCrLf &
                            String.Join(vbCrLf, kolizje.Select(Function(p) Path.GetFileName(p)))
                    Else
                        pytanie = $"Mapa {Path.GetFileName(plikDocelowy)} już istnieje. Zastąpić ją wraz z jej tomami?"
                    End If
                    If MessageBox.Show(pytanie, "Kreator mapy", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                                       MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Exit Sub
                Else
                    plikDocelowy = UnikalnaSciezkaKreatora(plikDocelowy)
                End If
            End If
            txtSciezkaDocelowa.Text = plikDocelowy
        End If

        Dim piksel = CDbl(numRozmiarPiksela.Value)
        Dim korytarz = PobierzEfektywnyKorytarz()
        Dim zestaw = _styl.UtworzZestaw(piksel)
        If zestaw.Liczba = 0 Then
            MessageBox.Show("Wybrany styl nie zawiera żadnej warstwy. Wróć do kroku 3 i wybierz styl mapy.", "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Exit Sub
        End If

        Dim ukladDocelowy = PobierzWybranyUklad()
        Dim bladUkladu = ZarzadcaSzablonow.SprawdzZgodnoscUkladu(zestaw, ukladDocelowy)
        If Not String.IsNullOrEmpty(bladUkladu) Then
            MessageBox.Show(bladUkladu, "Niezgodność układu współrzędnych", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If

        Dim zasiegEfektywny = If(_wybranyCel = CelMapy.ProjektCad, ZasiegArkuszaCad(ukladDocelowy, piksel), _wybranyZasieg)
        Dim siatka = PodsumowanieKreatora.SiatkaKreatora(zasiegEfektywny, piksel)
        Dim bladSiatki = PodsumowanieKreatora.BladSiatki(siatka)
        If bladSiatki IsNot Nothing Then
            MessageBox.Show("Nie można utworzyć mapy dla tego obszaru: " & bladSiatki & ".", "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If
        Dim wieloskalowa = CzyWieloskalowaAktywna()
        Dim plan = If(wieloskalowa, PlanBiezacy(), Nothing)
        If wieloskalowa AndAlso plan.Count = 0 Then
            MessageBox.Show("Plan mapy wieloskalowej nie zawiera żadnej aktywnej skali. Włącz co najmniej jedną skalę w 'Ustawienia skal...' albo odznacz mapę wieloskalową.",
                            "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If

        ' Pytanie o duży obszar - te same progi i ten sam format, co szacunek w kroku 4
        Dim szacunek = SzacujWynik(piksel, korytarz, plan, zestaw)
        If szacunek.WymagaPotwierdzenia Then
            Dim odp = MessageBox.Show(PodsumowanieKreatora.PytanieDuzyObszar(szacunek), "Duży obszar mapy", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If odp <> DialogResult.Yes Then Exit Sub
        End If

        ' Wielowoluminowa prognoza miejsca (osobno wolumin sesji i wolumin pliku wynikowego)
        Try
            Dim potrzebneB = PodsumowanieKreatora.PotrzebneMiejsceBajty(szacunek)
            Dim zadanieMiejsca As New ZadanieZapotrzebowaniaMiejsca With {
                .FolderSesji = FolderSesjiKreatora(plikDocelowy),
                .SciezkaPlikuWynikowego = plikDocelowy,
                .NoweSegmentyBajty = potrzebneB \ 2,
                .PlikWynikowyBajty = potrzebneB \ 2,
                .PlikiRoboczeBajty = potrzebneB \ 4,
                .CzyPodmianaIstniejacego = File.Exists(plikDocelowy),
                .KopiaPodmianyBajty = If(File.Exists(plikDocelowy), New FileInfo(plikDocelowy).Length, 0L)
            }
            Dim wynikiMiejsca = PrognozaMiejsca.Oblicz(zadanieMiejsca,
                Function(korzen)
                    Try
                        Dim di As New DriveInfo(korzen)
                        Return If(di.IsReady, CType(di.AvailableFreeSpace, Long?), Nothing)
                    Catch
                        Return Nothing
                    End Try
                End Function)
            Dim niedobory = wynikiMiejsca.Where(Function(w) w.CzyNiedobor).ToList()
            If niedobory.Count > 0 Then
                Dim szczegoly = String.Join(vbCrLf, niedobory.Select(
                    Function(n) $"• Dysk {n.KorzenWoluminu}: wolne {n.WolneMiejsceBajty.GetValueOrDefault() / 1024.0 / 1024 / 1024:0.0} GB, potrzebne ok. {n.SzczytDodatkowegoZapotrzebowaniaBajty / 1024.0 / 1024 / 1024:0.0} GB"))
                If MessageBox.Show("Przewidywany niedobór miejsca na dysku:" & vbCrLf & szczegoly & vbCrLf & vbCrLf &
                                   "Czy mimo to kontynuować?", "Mało miejsca na dysku", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then Exit Sub
            End If
        Catch ex As Exception
            'dysk sieciowy lub nietypowa ścieżka - pomijamy sprawdzenie
        End Try

        Try
            PrzygotujZadaniaGenerowania(plikDocelowy, siatka, zestaw, korytarz, plan)
        Catch ex As Exception
            MessageBox.Show("Nie można przygotować pobierania. " & OpisBledu.Z(ex), "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End Try
        _sciezkaWygenerowanegoPliku = plikDocelowy
        If _generujAtlas Then
            If cboFormatAtlasu IsNot Nothing Then
                Ustawienia.AtlasFormatZapisu = Math.Max(0, Math.Min(2, cboFormatAtlasu.SelectedIndex))
            End If
            OtworzAtlasDlaSesji(_zadaniaPobierania(0))
            Exit Sub
        End If
        Await UruchomGenerowanieAsync()
    End Sub

    Private Sub PrzygotujZadaniaGenerowania(plikDocelowy As String, siatka As Siatka, zestaw As ZestawWarstw,
                                           korytarz As Korytarz, plan As List(Of PlanStopnia))
        Dim ukladDocelowy = PobierzWybranyUklad()
        Dim folderSesji = FolderSesjiKreatora(plikDocelowy)
        Directory.CreateDirectory(folderSesji)
        _folderWygenerowanejSesji = folderSesji
        _zadaniaPobierania.Clear()
        _zadanieEksportu = Nothing
        _opcjeKompilacji = Nothing
        _planGenerowania = Nothing
        _plikDocelowyCadDxf = ""
        _cadZLisp = False
        _opisMapyCad = ""
        Dim korekta = If(chkKorektaObrazu.Checked, _opcjeKorekty.Kopia(), New OpcjeKorekcjiMip With {.Wlaczona = False})

        If plan IsNot Nothing Then
            ' Każdy stopień skali to osobna sesja (najdokładniejszy w głównym folderze, pozostałe obok: _skala2, _skala3…)
            _planGenerowania = plan
            For i = 0 To plan.Count - 1
                Dim folder = PodsumowanieKreatora.FolderStopnia(folderSesji, i)
                Directory.CreateDirectory(folder)
                Dim zestawStopnia = _styl.UtworzZestawStopnia(plan(i))
                If zestawStopnia.Liczba = 0 Then
                    Throw New InvalidOperationException($"Skala {plan(i).Stopien.Opis} nie ma aktywnych warstw. Sprawdź ustawienia skal.")
                End If
                Dim siatkaStopnia = PodsumowanieKreatora.SiatkaKreatora(siatka.Obszar, plan(i).Piksel)
                If PodsumowanieKreatora.BladSiatki(siatkaStopnia) IsNot Nothing Then
                    Throw New InvalidOperationException($"Nie można wyznaczyć siatki dla skali {plan(i).Stopien.Opis}. Sprawdź rozmiar piksela.")
                End If
                _zadaniaPobierania.Add(UtworzZadaniePobierania(zestawStopnia, siatkaStopnia, folder, korytarz, ukladDocelowy))
            Next
            If _formatDocelowy = RodzajEksportu.Jnx OrElse _formatDocelowy = RodzajEksportu.SQLiteDB Then
                ' JNX i SQLiteDB: źródła skal przypisuje UruchomGenerowanieAsync po pobraniu (ZrodlaPoziomow)
                _zadanieEksportu = New ZadanieEksportu With {
                    .Uklad = ukladDocelowy,
                    .Rodzaj = _formatDocelowy,
                    .KaflePng = _formatDocelowy = RodzajEksportu.SQLiteDB,
                    .Plik = plikDocelowy,
                    .Nazwa = Path.GetFileNameWithoutExtension(plikDocelowy),
                    .PoziomMin = plan.Min(Function(ps) ps.PoziomMin),
                    .PoziomMax = plan.Max(Function(ps) ps.PoziomMax),
                    .KolejnoscRysowania = CInt(numDrawOrder.Value)}
                If chkKorektaObrazu.Checked Then _zadanieEksportu.KorekcjaMip = korekta
                Exit Sub
            End If
            _opcjeKompilacji = New OpcjeKompilatoraMbtiles With {
                .PlikDocelowy = plikDocelowy,
                .NazwaMapy = Path.GetFileNameWithoutExtension(plikDocelowy),
                .OpisMapy = _styl.OpisMapyWieloskalowej(plan),
                .Atrybucja = _styl.AtrybucjaWieloskalowej(plan),
                .PoziomMin = plan.Min(Function(ps) ps.PoziomMin),
                .PoziomMax = plan.Max(Function(ps) ps.PoziomMax),
                .FormatKafli = FormatKafliMbtiles.TylkoPng,
                .Korekta = korekta}
        Else
            _zadaniaPobierania.Add(UtworzZadaniePobierania(zestaw, siatka, folderSesji, korytarz, ukladDocelowy))
            Dim zapisKm = If(CzySiatkiNaArkuszu() AndAlso _kmArkuszaWlaczona AndAlso _siatkaKmArkusza IsNot Nothing, _siatkaKmArkusza.Kopia(), Nothing)
            If zapisKm IsNot Nothing AndAlso Not OpcjeEksportuUi.CzyObslugujeRamkeArkusza(_formatDocelowy) Then
                zapisKm.TylkoRamka = False
                zapisKm.BialyMarginesMm = 0
                zapisKm.Opisy = OpisySiatkiArkusza.Brak
            End If
            Dim zapisHeks = If(CzySiatkiNaArkuszu() AndAlso _heksyArkuszaWlaczone, _siatkaHeksArkusza, Nothing)
            If zapisKm IsNot Nothing Then FormSiatkaKilometrowa.ZapiszWSesji(folderSesji, zapisKm)
            If zapisHeks IsNot Nothing Then PanelSiatkiHeksagonalnej.ZapiszWSesji(folderSesji, zapisHeks)
            If _generujAtlas Then Exit Sub
            Dim czyCad = (_wybranyCel = CelMapy.ProjektCad)
            Dim plikRastra = plikDocelowy
            Dim formatArkusza = FormatArkuszaWydruku(korytarz)
            If czyCad Then
                _plikDocelowyCadDxf = plikDocelowy
                _cadZLisp = CzyCadZLisp()
                Dim zrodlo = MetadaneMapy.ZrodloDanych(zestaw(0).Adres)
                _opisMapyCad = "Mapa: " & If(_styl.Szablon?.Nazwa, "Kreator") & " (" & StylKreatora.OpisZestawu(zestaw) & ")" &
                               If(zrodlo <> "", ", źródło: " & zrodlo, "") & vbLf &
                               "Pobrano: " & DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) &
                               ", układ: " & ukladDocelowy.Nazwa & " (MapoTero)"
                formatArkusza = FormatArkuszaCad(korytarz)
                plikRastra = Path.ChangeExtension(plikDocelowy, "." & ZapisRastra.Rozszerzenie(formatArkusza))
            End If
            _zadanieEksportu = New ZadanieEksportu With {
                .Uklad = ukladDocelowy,
                .Rodzaj = _formatDocelowy,
                .Plik = plikRastra,
                .Nazwa = Path.GetFileNameWithoutExtension(plikDocelowy),
                .PoziomMin = CInt(numZoomMin.Value),
                .PoziomMax = CInt(numZoomMax.Value),
                .KaflePng = _formatDocelowy = RodzajEksportu.MBTiles OrElse _formatDocelowy = RodzajEksportu.SQLiteDB OrElse
                            (czyCad AndAlso (formatArkusza = FormatArkusza.Png OrElse formatArkusza = FormatArkusza.GeoTiff) AndAlso korytarz IsNot Nothing) OrElse
                            (Not czyCad AndAlso _formatDocelowy = RodzajEksportu.GeoTiff AndAlso korytarz IsNot Nothing),
                .FormatArkusza = formatArkusza,
                .PiramidyGeoTiff = Not czyCad,
                .SiatkaKilometrowa = zapisKm,
                .SiatkaHeksagonalna = zapisHeks,
                .Georeferencja = If(czyCad, New OpcjeGeoreferencji With {.WorldFile = True}, Nothing),
                .PodzialNaTomy = chkPodzialTomow.Checked,
                .KolejnoscRysowania = CInt(numDrawOrder.Value)}
            If chkKorektaObrazu.Checked Then _zadanieEksportu.KorekcjaMip = korekta
        End If

    End Sub

    Private Function NazwaSkaliZadania(indeks As Integer) As String
        If _planGenerowania IsNot Nothing AndAlso indeks >= 0 AndAlso indeks < _planGenerowania.Count Then
            Return _planGenerowania(indeks).Stopien.Opis
        End If
        Return If(_styl.Szablon?.Nazwa, "Kreator")
    End Function

    Private Function PoliczWszystkieBrakiWZadaniach() As Integer
        Dim suma = 0
        For Each z In _zadaniaPobierania
            suma += PobieranieSegmentow.PoliczBrakujace(z)
        Next
        Return suma
    End Function

    Private Async Function WykonajRundeAutomatuAsync(nrRundy As Integer, liczbaWatkow As Integer, minLimitSekundy As Integer,
                                                       iloscProb As Integer, przerwaSekundy As Integer,
                                                       kandydaci As List(Of Integer),
                                                       wszystkieZadania() As Integer, nieudaneZadania() As Integer,
                                                       ostatnieBledy() As String,
                                                       poprzednieBrakiZadania() As Integer,
                                                       token As CancellationToken) As Task
        Dim sumaWszystkich = wszystkieZadania.Sum()
        For Each i In kandydaci
            If IsDisposed OrElse token.IsCancellationRequested OrElse Not chkAutoUzupelnianie.Checked Then Exit For
            Dim doUzupelnienia = nieudaneZadania(i)
            If doUzupelnienia <= 0 Then Continue For
            poprzednieBrakiZadania(i) = doUzupelnienia
            Dim nazwa = NazwaSkaliZadania(i)
            Dim z = _zadaniaPobierania(i)
            Dim limitS = Math.Max(minLimitSekundy, z.LimitCzasuSekundy)
            Dim kopia = PobieranieSegmentow.KopiaDoUzupelnienia(z, liczbaWatkow, limitS, iloscProb, przerwaSekundy)
            lblSzczegolyPostepu.Text = $"Automat (runda {nrRundy}/2): uzupełnianie {doUzupelnienia:N0} brakujących segmentów" &
                                       If(_zadaniaPobierania.Count > 1, $" ({nazwa})", "") &
                                       $" · {liczbaWatkow} wąt., limit {limitS} s…"
            Dim postepAutomatu As New Progress(Of PostepPobierania)(
                Sub(p)
                    If IsDisposed Then Exit Sub
                    If Not String.IsNullOrEmpty(p.Komunikat) Then
                        lblSzczegolyPostepu.Text = $"Automat (runda {nrRundy}/2): {p.Komunikat}"
                    End If
                End Sub)
            Dim wynik = Await PobieranieSegmentow.PobierzAsync(kopia, postepAutomatu, token)
            If IsDisposed Then Exit Function
            If wynik.Przerwano Then Throw New OperationCanceledException(token)
            nieudaneZadania(i) = PobieranieSegmentow.PoliczBrakujace(z)
            If wynik.PierwszyBlad <> "" Then ostatnieBledy(i) = wynik.PierwszyBlad
            pbPostep.Style = ProgressBarStyle.Blocks
            pbPostep.Value = PodsumowanieKreatora.ProcentPobranych(sumaWszystkich, nieudaneZadania.Sum())
        Next
    End Function

    ''' <summary>
    ''' Automatycznie próbuje uzupełnić brakujące segmenty po niepełnym pobraniu: przy całkowitym braku najpierw
    ''' sprawdza 1 segment kontrolny, a potem uruchamia łagodniejsze rundy (2 wątki -> 1 wątek) z dłuższym limitem czasu.
    ''' </summary>
    Private Async Function AutomatUzupelnijBrakujaceAsync(wszystkieZadania() As Integer, nieudaneZadania() As Integer,
                                                          ostatnieBledy() As String, token As CancellationToken) As Task(Of Tuple(Of Boolean, Boolean))
        Dim kandydaci = Enumerable.Range(0, _zadaniaPobierania.Count).
            Where(Function(i) nieudaneZadania(i) > 0 AndAlso PodsumowanieKreatora.CzyBladRokujePonowienie(ostatnieBledy(i))).
            ToList()
        If kandydaci.Count = 0 Then Return Tuple.Create(False, True)

        lblStanPostepu.Text = "Automatyczne uzupełnianie brakujących segmentów…"
        lblStanPostepu.ForeColor = Color.FromArgb(16, 44, 87)
        lblSzczegolyPostepu.Text = $"Odczekanie 3 s przed próbą uzupełnienia {nieudaneZadania.Sum():N0} z {wszystkieZadania.Sum():N0} segmentów…"
        Await Task.Delay(3000, token)
        If IsDisposed OrElse token.IsCancellationRequested OrElse Not chkAutoUzupelnianie.Checked Then Return Tuple.Create(False, False)

        ' Gdy dla zadania nie udało się pobrać ani jednego segmentu, sonda 1 segmentu chroni przed wielominutowym czekaniem na martwy serwer.
        Dim aktywni As New List(Of Integer)()
        Dim sumaWszystkich = wszystkieZadania.Sum()
        For Each i In kandydaci
            If nieudaneZadania(i) >= wszystkieZadania(i) Then
                Dim pierwszy = PobieranieSegmentow.PierwszyBrakujacySegment(_zadaniaPobierania(i))
                If pierwszy Is Nothing Then
                    nieudaneZadania(i) = 0
                    Continue For
                End If
                lblSzczegolyPostepu.Text = $"Automat: próba kontrolna 1 segmentu ({NazwaSkaliZadania(i)}, brakuje {nieudaneZadania(i):N0} z {wszystkieZadania(i):N0})…"
                Dim z = _zadaniaPobierania(i)
                Dim sonda = PobieranieSegmentow.KopiaDoUzupelnienia(
                    z, liczbaWatkow:=1, limitCzasuSekundy:=Math.Max(45, z.LimitCzasuSekundy), iloscProb:=1, przerwaSekundy:=0,
                    pominSegment:=Function(w, k) w <> pierwszy.Item1 OrElse k <> pierwszy.Item2)
                Dim wynikSondy = Await PobieranieSegmentow.PobierzAsync(sonda, Nothing, token)
                If IsDisposed Then Return Tuple.Create(True, False)
                If wynikSondy.Przerwano Then Throw New OperationCanceledException(token)
                nieudaneZadania(i) = PobieranieSegmentow.PoliczBrakujace(z)
                pbPostep.Value = PodsumowanieKreatora.ProcentPobranych(sumaWszystkich, nieudaneZadania.Sum())
                If wynikSondy.Nieudane > 0 Then
                    If wynikSondy.PierwszyBlad <> "" Then ostatnieBledy(i) = wynikSondy.PierwszyBlad
                    Continue For
                End If
            End If
            If nieudaneZadania(i) > 0 Then aktywni.Add(i)
        Next
        If aktywni.Count = 0 Then Return Tuple.Create(True, False)

        Dim poprzednieRundy(_zadaniaPobierania.Count - 1) As Integer
        Await WykonajRundeAutomatuAsync(1, 2, 45, 2, 5, aktywni, wszystkieZadania, nieudaneZadania, ostatnieBledy, poprzednieRundy, token)
        If IsDisposed OrElse token.IsCancellationRequested OrElse Not chkAutoUzupelnianie.Checked Then Return Tuple.Create(True, False)

        Dim kandydaciRundy2 = aktywni.Where(
            Function(i) nieudaneZadania(i) > 0 AndAlso
                        PodsumowanieKreatora.CzyBladRokujePonowienie(ostatnieBledy(i)) AndAlso
                        (nieudaneZadania(i) < poprzednieRundy(i) OrElse nieudaneZadania(i) <= 16)).ToList()
        If kandydaciRundy2.Count > 0 Then
            lblSzczegolyPostepu.Text = $"Odczekanie 5 s przed dokładniejszą rundą 2/2 (1 wątek, brakuje {nieudaneZadania.Sum():N0})…"
            Await Task.Delay(5000, token)
            If IsDisposed OrElse token.IsCancellationRequested OrElse Not chkAutoUzupelnianie.Checked Then Return Tuple.Create(True, False)
            Await WykonajRundeAutomatuAsync(2, 1, 60, 2, 6, kandydaciRundy2, wszystkieZadania, nieudaneZadania, ostatnieBledy, poprzednieRundy, token)
        End If
        Return Tuple.Create(True, False)
    End Function

    ''' <summary>
    ''' Segmenty, w których podkład lub cieniowanie pozostało puste mimo rund ponawiania (stan sesji każdej skali).
    ''' Dopóki są, okno pyta: „Ponów jeszcze raz” składa je od nowa (z rundami), „Scal mimo to” tworzy mapę z nimi.
    ''' Warstwy map historycznych (KontrolaPokryciaPodkladu) nie trafiają na tę listę - ich luki są celowe.
    ''' </summary>
    Private Async Function PonowPusteWarstwyAsync(nieudaneZadania() As Integer, token As CancellationToken) As Task
        Do
            If IsDisposed OrElse token.IsCancellationRequested Then Exit Function
            Dim puste As New List(Of PustaWarstwaSegmentu)
            Dim zadaniaZPustymi As New List(Of Integer)
            For i = 0 To _zadaniaPobierania.Count - 1
                Dim lista = StanSegmentowSesji.WczytajPusteWarstwy(_zadaniaPobierania(i).Folder, _zadaniaPobierania(i).Siatka)
                If lista.Count = 0 Then Continue For
                puste.AddRange(lista)
                zadaniaZPustymi.Add(i)
            Next
            If puste.Count = 0 OrElse Not OknoPustychWarstw.CzyPonowic(Me, puste) Then Exit Function
            lblStanPostepu.Text = "Ponowne pobieranie segmentów z pustą warstwą…"
            For Each i In zadaniaZPustymi
                Dim z = _zadaniaPobierania(i)
                Dim etap = If(_zadaniaPobierania.Count > 1, NazwaSkaliZadania(i) & ": ", "")
                Dim kopia = PobieranieSegmentow.KopiaDoUzupelnienia(z, z.LiczbaWatkow, z.LimitCzasuSekundy, z.IloscProb, z.PrzerwaSekundy)
                lblSzczegolyPostepu.Text = etap & "składanie segmentów z pustą warstwą…"
                Dim postep As New Progress(Of PostepPobierania)(
                    Sub(p)
                        If Not IsDisposed AndAlso Not String.IsNullOrEmpty(p.Komunikat) Then lblSzczegolyPostepu.Text = etap & p.Komunikat
                    End Sub)
                Dim wynik = Await PobieranieSegmentow.PobierzAsync(kopia, postep, token)
                If IsDisposed Then Exit Function
                If wynik.Przerwano Then Throw New OperationCanceledException(token)
                nieudaneZadania(i) = PobieranieSegmentow.PoliczBrakujace(z)
            Next
        Loop
    End Function

    ''' <summary>
    ''' Pobiera segmenty (w mapie wieloskalowej - każdego stopnia skali) i tworzy plik mapy z zapamiętanych zadań.
    ''' Ponowne wywołanie (przycisk „Ponów pobieranie”) pobiera tylko brakujące segmenty - PobieranieSegmentow pomija istniejące pliki.
    ''' </summary>
    Private Async Function UruchomGenerowanieAsync() As Task
        If _zadaniaPobierania.Count = 0 OrElse (Not _generujAtlas AndAlso _zadanieEksportu Is Nothing AndAlso _opcjeKompilacji Is Nothing) Then Exit Function

        Dim poprzednieBraki = _poprzednieBrakujaceSegmenty
        UstawKrok(5)
        _trwaPraca = True
        UlozKreator()
        btnPrzerwij.Enabled = True
        btnPrzerwij.Visible = True
        btnPonow.Visible = False
        btnPonow.Text = "Ponów pobieranie"
        pnlSukces.Visible = False
        lblSukcesUwaga.Visible = False
        lblSukcesUwaga.ForeColor = Color.FromArgb(180, 90, 0)
        lblPrzyczynaBledu.Visible = False
        lblPrzyczynaBledu.Text = ""
        _podpowiedzi.SetToolTip(lblSzczegolyPostepu, "")
        _podpowiedzi.SetToolTip(lblSukcesUwaga, "")
        _podpowiedzi.SetToolTip(lblPrzyczynaBledu, "")
        lblStanPostepu.ForeColor = Color.FromArgb(16, 44, 87)
        lblSzczegolyPostepu.Text = "Przygotowanie…"
        pbPostep.Style = ProgressBarStyle.Blocks
        pbPostep.Value = 0

        _cts?.Dispose()
        _cts = New CancellationTokenSource()
        Dim token = _cts.Token
        Dim czyCad = Not String.IsNullOrEmpty(_plikDocelowyCadDxf)
        Dim plikDocelowy = If(_generujAtlas, _zadaniaPobierania(0).Folder,
                              If(czyCad, _plikDocelowyCadDxf,
                                 If(_zadanieEksportu IsNot Nothing, _zadanieEksportu.Plik, _opcjeKompilacji.PlikDocelowy)))
        Dim liczbaZadan = _zadaniaPobierania.Count
        Dim wszystkieZadania(liczbaZadan - 1) As Integer
        Dim nieudaneZadania(liczbaZadan - 1) As Integer
        Dim ostatnieBledy(liczbaZadan - 1) As String
        Dim nieudane As Integer = 0, wszystkie As Integer = 0
        Dim braki As New List(Of String)
        Dim szczegolyBledow As New List(Of String)
        Dim plikiWyniku As String() = {plikDocelowy}
        Dim otworzAtlasPo = False
        Dim sumaSegmentow As Long = 0
        ' Pozostały czas z rzeczywistej prędkości pobierania (po kilku sekundach) i liczby segmentów wszystkich skal

        Try
            Dim liczbySegmentow = Await Task.Run(Function() _zadaniaPobierania.Select(Function(zp) If(zp.Korytarz IsNot Nothing,
                CLng(zp.Korytarz.Segmenty(zp.Siatka, zp.Uklad).Count), zp.Siatka.LiczbaSegmentow)).ToList(), token)
            If IsDisposed Then Exit Function
            'przerwanie idzie do obsługi „Operacja została przerwana” - samo wyjście zostawiało okno bez opisu i bez „Ponów”
            token.ThrowIfCancellationRequested()
            sumaSegmentow = liczbySegmentow.Sum()
            Dim pomiar As New PomiarPostepu(sumaSegmentow)
            Dim pobranePrzed As Long = 0
            For i = 0 To liczbaZadan - 1
                Dim etap = If(liczbaZadan > 1, $"skala {i + 1} z {liczbaZadan} ({_planGenerowania(i).Stopien.Opis}): ", "")
                Dim poczatekEtapu = pobranePrzed
                Dim liczbaSkali = liczbySegmentow(i)
                lblStanPostepu.Text = "Pobieranie mapy z serwerów" & If(liczbaZadan > 1, $" - skala {_planGenerowania(i).Stopien.Opis}", "") & "…"
                Dim postepPobierania As New Progress(Of PostepPobierania)(
                    Sub(p)
                        If IsDisposed Then Exit Sub
                        'rundy ponawiania pustych warstw liczą tylko ponawiane segmenty - etykieta pokazuje komunikat rundy
                        If p.PonawianiePustych Then
                            If Not String.IsNullOrEmpty(p.Komunikat) Then lblSzczegolyPostepu.Text = etap & p.Komunikat
                            Exit Sub
                        End If
                        If p.Wszystkie > 0 AndAlso sumaSegmentow > 0 Then
                            pbPostep.Style = ProgressBarStyle.Blocks
                            ' Zostaw 100% na rzeczywiste potwierdzenie kompletu plików po zakończeniu etapu
                            pbPostep.Value = Math.Max(pbPostep.Value, Math.Min(98, CInt((poczatekEtapu + p.Pobrane) * 100L \ sumaSegmentow)))
                        End If
                        If Not String.IsNullOrEmpty(p.Komunikat) Then
                            _podpowiedzi.SetToolTip(lblSzczegolyPostepu, p.Komunikat)
                        End If
                        Dim liczba = If(p.Wszystkie > 0, p.Wszystkie, liczbaSkali)
                        lblSzczegolyPostepu.Text = "Pobieranie: " & etap & p.Pobrane & " z " & liczba & " segmentów" & pomiar.Opis(poczatekEtapu + p.Pobrane)
                    End Sub)
                Dim wynik = Await PobieranieSegmentow.PobierzAsync(_zadaniaPobierania(i), postepPobierania, token)
                If IsDisposed Then Exit Function

                If wynik.Przerwano Then Throw New OperationCanceledException(token)
                wszystkieZadania(i) = wynik.Wszystkie
                nieudaneZadania(i) = If(wynik.Nieudane > 0, PobieranieSegmentow.PoliczBrakujace(_zadaniaPobierania(i)), 0)
                ostatnieBledy(i) = wynik.PierwszyBlad
                pobranePrzed += liczbySegmentow(i)
            Next

            Dim brakiPrzedAutomatem = nieudaneZadania.Sum()
            Dim automatUruchomiony = False
            Dim automatPominalStaly = False
            If brakiPrzedAutomatem > 0 AndAlso chkAutoUzupelnianie.Checked AndAlso Not token.IsCancellationRequested Then
                Dim stanAutomatu = Await AutomatUzupelnijBrakujaceAsync(wszystkieZadania, nieudaneZadania, ostatnieBledy, token)
                If IsDisposed Then Exit Function
                automatUruchomiony = stanAutomatu.Item1
                automatPominalStaly = stanAutomatu.Item2
            End If

            'segmenty z pustym podkładem lub cieniowaniem po wszystkich rundach: ponowienie albo zapis mimo to
            Await PonowPusteWarstwyAsync(nieudaneZadania, token)
            If IsDisposed Then Exit Function

            wszystkie = wszystkieZadania.Sum()
            nieudane = nieudaneZadania.Sum()
            Dim skaleBezPodkladu As New List(Of String)
            Dim pierwszaDostepnaSesja As String = Nothing
            For i = 0 To liczbaZadan - 1
                If nieudaneZadania(i) > 0 Then
                    Dim nazwa = NazwaSkaliZadania(i)
                    braki.Add(PodsumowanieKreatora.FormatujBrakSkali(nazwa, nieudaneZadania(i), wszystkieZadania(i)))
                    If ostatnieBledy(i) <> "" Then szczegolyBledow.Add(nazwa & " – " & ostatnieBledy(i))
                ElseIf _zadaniaPobierania(i).KontrolaPodkladu?.PotwierdzonoBrak(wszystkieZadania(i)) = True Then
                    skaleBezPodkladu.Add(NazwaSkaliZadania(i))
                End If
                If pierwszaDostepnaSesja Is Nothing AndAlso wszystkieZadania(i) > nieudaneZadania(i) Then
                    pierwszaDostepnaSesja = _zadaniaPobierania(i).Folder
                End If
            Next
            Dim uwagaPodkladu = If(skaleBezPodkladu.Count = 0, "",
                "Brak podkładu historycznego w wybranym obszarze (" & String.Join(", ", skaleBezPodkladu) & "). Mogą być widoczne pozostałe warstwy.")

            pbPostep.Style = ProgressBarStyle.Blocks
            pbPostep.Value = PodsumowanieKreatora.ProcentPobranych(wszystkie, nieudane)

            Dim pierwszaPrzyczyna = If(ostatnieBledy.FirstOrDefault(Function(b) Not String.IsNullOrWhiteSpace(b)), "")
            Dim brakiSkalDoOpisu = If(braki.Count > 1 OrElse _planGenerowania IsNot Nothing, braki, Nothing)
            Dim porownajZAutomatem = (Not poprzednieBraki.HasValue) AndAlso automatUruchomiony AndAlso (brakiPrzedAutomatem > 0)
            Dim bazaPorownania As Integer? = If(poprzednieBraki.HasValue, poprzednieBraki, If(porownajZAutomatem, CType(brakiPrzedAutomatem, Integer?), Nothing))
            Dim komunikatBrakow = PodsumowanieKreatora.OpisBrakowSegmentow(wszystkie, nieudane, bazaPorownania, brakiSkalDoOpisu, porownajZAutomatem)

            ' Bez danych nie ma czego zapisać, a cudzą lub wcześniejszą mapę zastępuje tylko mapa kompletna
            Dim istnieje = If(czyCad, KolizjePakietuCad(plikDocelowy, _zadanieEksportu.FormatArkusza, _cadZLisp).Length > 0, IstniejeWynik(plikDocelowy))
            Dim wstrzymanie = PodsumowanieKreatora.PowodWstrzymaniaZapisu(wszystkie, nieudane, istnieje, plikDocelowy, _plikZBrakami)
            If wstrzymanie IsNot Nothing Then
                lblStanPostepu.Text = wstrzymanie
                lblStanPostepu.ForeColor = Color.DarkOrange
                lblSzczegolyPostepu.Text = komunikatBrakow & If(automatPominalStaly, " Automat pominięto – ten błąd wymaga zmiany ustawień lub warstw.", "")
                _podpowiedzi.SetToolTip(lblSzczegolyPostepu, String.Join(vbCrLf, szczegolyBledow))
                If pierwszaPrzyczyna <> "" Then
                    lblPrzyczynaBledu.Text = "Przyczyna błędu: " & PodsumowanieKreatora.SkrotPrzyczynyBledu(pierwszaPrzyczyna)
                    lblPrzyczynaBledu.Visible = True
                    _podpowiedzi.SetToolTip(lblPrzyczynaBledu, String.Join(vbCrLf, szczegolyBledow))
                End If
                btnPonow.Text = $"Ponów pobieranie (brakuje {nieudane:N0})"
                btnPonow.Visible = True
                _poprzednieBrakujaceSegmenty = nieudane
                Exit Function
            End If
            _folderWygenerowanejSesji = pierwszaDostepnaSesja
            If _generujAtlas Then
                If cboFormatAtlasu IsNot Nothing Then
                    Ustawienia.AtlasFormatZapisu = Math.Max(0, Math.Min(2, cboFormatAtlasu.SelectedIndex))
                End If
                pbPostep.Style = ProgressBarStyle.Blocks
                pbPostep.Value = PodsumowanieKreatora.ProcentPobranych(wszystkie, nieudane)
                lblStanPostepu.Text = If(nieudane > 0, "Dane pobrane z brakami", "Gotowe do podziału w Atlasie")
                If nieudane > 0 Then lblStanPostepu.ForeColor = Color.DarkOrange
                lblSzczegolyPostepu.Text = "Dane mapy zostały pobrane (" &
                                           $"{PodsumowanieKreatora.IlePobrano(wszystkie, nieudane):N0}/{wszystkie:N0}). Czas: " &
                                           PomiarPostepu.Czas(pomiar.Uplynelo)
                lblSukcesUwaga.Visible = uwagaPodkladu <> ""
                If uwagaPodkladu <> "" Then
                    lblSukcesUwaga.Text = uwagaPodkladu
                    lblSukcesUwaga.ForeColor = Color.DarkOrange
                End If
                pnlSukces.Visible = True
                _sciezkaWygenerowanegoPliku = _folderWygenerowanejSesji
                lblSukcesPlik.Text = $"Sesja atlasu ({wszystkie - nieudane}/{wszystkie} segmentów): " &
                                     Path.GetFileName(Path.TrimEndingDirectorySeparator(_folderWygenerowanejSesji)) & vbCrLf &
                                     _folderWygenerowanejSesji
                _podpowiedzi.SetToolTip(lblSukcesPlik, _folderWygenerowanejSesji)
                btnWyslijNaTelefon.Visible = False
                btnOtworzMape.Text = "Otwórz Atlas…"
                btnOtworzMape.Visible = True
                _podpowiedzi.SetToolTip(btnOtworzMape, "Otwiera konfigurację Atlasu PDF.")
                StylizujWynikKreatora(_wybranyCel)
                lblSukcesWskazowka.Text = "W oknie Atlasu ustaw format papieru (A5–A1), skalę i siatkę, a potem zapisz PDF lub obrazy."
                If nieudane > 0 Then
                    lblSukcesTytul.Text = "✓ Dane pobrane, ale z brakami"
                    lblSukcesTytul.ForeColor = Color.FromArgb(180, 90, 0)
                    lblSukcesUwaga.ForeColor = Color.FromArgb(180, 90, 0)
                    lblSukcesUwaga.Text = (komunikatBrakow & " " & uwagaPodkladu).Trim()
                    _podpowiedzi.SetToolTip(lblSukcesUwaga, lblSukcesUwaga.Text & vbCrLf & String.Join(vbCrLf, szczegolyBledow))
                    lblSukcesUwaga.Visible = True
                    If pierwszaPrzyczyna <> "" Then
                        lblPrzyczynaBledu.Text = "Przyczyna braków: " & PodsumowanieKreatora.SkrotPrzyczynyBledu(pierwszaPrzyczyna)
                        lblPrzyczynaBledu.Visible = True
                        _podpowiedzi.SetToolTip(lblPrzyczynaBledu, String.Join(vbCrLf, szczegolyBledow))
                    End If
                    btnPonow.Text = $"Ponów pobieranie (brakuje {nieudane:N0})"
                    btnPonow.Visible = True
                    _poprzednieBrakujaceSegmenty = nieudane
                Else
                    _poprzednieBrakujaceSegmenty = Nothing
                    lblSukcesTytul.Text = "✓ Dane do atlasu zostały pobrane!"
                    lblSukcesTytul.ForeColor = Color.FromArgb(0, 130, 40)
                    If bazaPorownania.HasValue AndAlso bazaPorownania.Value > 0 Then
                        lblSukcesUwaga.ForeColor = Color.FromArgb(0, 120, 40)
                        lblSukcesUwaga.Text = "✓ " & komunikatBrakow
                        lblSukcesUwaga.Visible = True
                    End If
                End If
                otworzAtlasPo = Not Form1.TrybTestowyBezSieci
                Exit Function
            End If
            Dim zegarZapisu = Stopwatch.StartNew()

            lblStanPostepu.Text = "Zapisywanie pliku mapy…"
            lblSzczegolyPostepu.Text = "Krok 2 z 2: tworzenie pliku " & Path.GetFileName(plikDocelowy) & "…"
            pbPostep.Style = ProgressBarStyle.Marquee
            Dim maska As Func(Of Double, Double, Boolean) = Nothing
            Dim korytarz = _zadaniaPobierania(0).Korytarz
            If korytarz IsNot Nothing Then
                Dim z = _zadaniaPobierania(0)
                maska = Await Task.Run(Function() korytarz.UtworzMaske(z.Siatka.Obszar, z.Uklad), token)
                If IsDisposed Then Exit Function
                token.ThrowIfCancellationRequested()
            End If

            Dim wynikCad As WynikZapisuCad = Nothing
            If _opcjeKompilacji IsNot Nothing Then
                ' Mapa wieloskalowa: każdy stopień wypełnia swój zakres powiększeń w jednym pliku MBTiles
                Dim warstwy As New List(Of WarstwaWielowarstwowa)()
                For i = 0 To liczbaZadan - 1
                    Dim z = _zadaniaPobierania(i)
                    Dim ps = _planGenerowania(i)
                    warstwy.Add(New WarstwaWielowarstwowa With {
                        .Folder = z.Folder, .Tytul = ps.Stopien.Opis, .OpisPelny = _styl.Szablon?.Nazwa & " - " & ps.Stopien.Opis,
                        .PoziomMin = ps.PoziomMin, .PoziomMax = ps.PoziomMax, .Kolejnosc = i, .Uklad = z.Uklad,
                        .Siatka = z.Siatka, .Zrodlo = New ZrodloSegmentow(z.Folder, z.Prefiks, z.Numeracja, z.Rozszerzenie, z.Siatka, przytnijDoObszaru:=True, maska:=maska)})
                Next
                Dim postepKompilacji As New Progress(Of RaportPostepuKompilacji)(
                    Sub(r)
                        If IsDisposed Then Exit Sub
                        pbPostep.Style = ProgressBarStyle.Blocks
                        pbPostep.Value = Math.Max(0, Math.Min(100, r.Procent))
                        lblSzczegolyPostepu.Text = "Krok 2 z 2: tworzenie mapy wieloskalowej (" & r.Procent & "%" & If(r.AktualnyPoziom > 0, ", poziom " & r.AktualnyPoziom, "") & ")" &
                                                   PomiarPostepu.OpisZProcentu(r.Procent, zegarZapisu.Elapsed.TotalSeconds)
                    End Sub)
                plikDocelowy = Await KompilatorMbtiles.KompilujAsync(warstwy, _opcjeKompilacji, postepKompilacji, token)
                If IsDisposed Then Exit Function
                plikiWyniku = {plikDocelowy}
            Else
                Dim postepEksportu As New Progress(Of Integer)(
                    Sub(procent)
                        If IsDisposed Then Exit Sub
                        pbPostep.Style = ProgressBarStyle.Blocks
                        pbPostep.Value = Math.Max(0, Math.Min(100, procent))
                        lblSzczegolyPostepu.Text = "Krok 2 z 2: tworzenie pliku mapy (" & procent & "%)" & PomiarPostepu.OpisZProcentu(procent, zegarZapisu.Elapsed.TotalSeconds)
                    End Sub)
                Dim zadanieEksportu = _zadanieEksportu
                ' Zestaw segmentów odczytujemy po pobraniu, także przy każdej próbie uzupełniania braków.
                Dim z = _zadaniaPobierania(0)
                zadanieEksportu.Zrodlo = New ZrodloSegmentow(z.Folder, z.Prefiks, z.Numeracja, z.Rozszerzenie, z.Siatka,
                                                            przytnijDoObszaru:=True, maska:=maska)
                zadanieEksportu.ZrodlaPoziomow.Clear()
                If _planGenerowania IsNot Nothing Then
                    ' JNX i SQLiteDB wieloskalowe: każdy zakres poziomów ze źródła swojej skali
                    For i = 0 To liczbaZadan - 1
                        Dim zs = _zadaniaPobierania(i)
                        zadanieEksportu.ZrodlaPoziomow.Add(New ZrodloPoziomow With {
                            .PoziomMin = _planGenerowania(i).PoziomMin, .PoziomMax = _planGenerowania(i).PoziomMax,
                            .Zrodlo = If(i = 0, zadanieEksportu.Zrodlo,
                                         New ZrodloSegmentow(zs.Folder, zs.Prefiks, zs.Numeracja, zs.Rozszerzenie, zs.Siatka, przytnijDoObszaru:=True, maska:=maska))})
                    Next
                End If
                If czyCad Then
                    Dim plikDxf = _plikDocelowyCadDxf
                    Dim opis = _opisMapyCad
                    Dim zLisp = _cadZLisp
                    wynikCad = Await Task.Run(Function() EksportMapy.EksportujProjektCad(zadanieEksportu, plikDxf, opis, korytarz,
                                                                                        zLisp, KodowanieSystemowe(), postepEksportu, token), token)
                    If IsDisposed Then Exit Function
                    plikiWyniku = wynikCad.Pliki.ToArray()
                    plikDocelowy = plikDxf
                Else
                    plikiWyniku = Await Task.Run(Function() EksportMapy.EksportujBezpiecznie(zadanieEksportu, postepEksportu, token), token)
                    If IsDisposed Then Exit Function
                    plikDocelowy = plikiWyniku(0)
                End If
            End If
            _sciezkaWygenerowanegoPliku = plikDocelowy
            FormEksport.OstatnieWyniki.Zapamietaj(plikiWyniku, dopuszczajKmzGarmin:=(_formatDocelowy = RodzajEksportu.KmzGarmin))
            Dim folderySesjiKreatora = _zadaniaPobierania.Select(Function(z) z.Folder).Where(Function(f) Not String.IsNullOrWhiteSpace(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            Dim nazwaFormatuKreatora = If(czyCad, "CAD DXF", _formatDocelowy.ToString())
            For Each pWyn In plikiWyniku
                RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(pWyn, nazwaFormatuKreatora, folderySesjiKreatora)
            Next

            pbPostep.Style = ProgressBarStyle.Blocks
            pbPostep.Value = PodsumowanieKreatora.ProcentPobranych(wszystkie, nieudane)
            lblStanPostepu.Text = If(nieudane > 0, "Mapa zapisana z brakami", If(uwagaPodkladu <> "", "Mapa zapisana z uwagą o pokryciu", "Gotowe"))
            If nieudane > 0 OrElse uwagaPodkladu <> "" Then lblStanPostepu.ForeColor = Color.DarkOrange
            lblSzczegolyPostepu.Text = "Mapa została zapisana (" &
                                       $"{PodsumowanieKreatora.IlePobrano(wszystkie, nieudane):N0}/{wszystkie:N0} segmentów). Całkowity czas: " &
                                       PomiarPostepu.Czas(pomiar.Uplynelo)
            lblSukcesUwaga.Visible = False
            pnlSukces.Visible = True

            Dim rozmiar = plikiWyniku.Sum(Function(p) If(File.Exists(p), New FileInfo(p).Length, 0L))
            Dim rozmiarTekst = PodsumowanieKreatora.OpisRozmiaru(rozmiar)
            If czyCad Then
                Dim extRastra = Path.GetExtension(_zadanieEksportu.Plik).ToLowerInvariant()
                lblSukcesPlik.Text = $"Projekt CAD ({rozmiarTekst}): " & Path.GetFileName(plikDocelowy) &
                                     " (+ .scr" & If(_cadZLisp, ", .lsp", "") & ", " & extRastra & ")" &
                                     vbCrLf & Path.GetDirectoryName(plikDocelowy)
            Else
                lblSukcesPlik.Text = If(plikiWyniku.Length > 1, $"Tomy ({plikiWyniku.Length}, razem {rozmiarTekst}): ",
                                      $"Mapa ({rozmiarTekst}): ") & Path.GetFileName(plikDocelowy)
                If _planGenerowania IsNot Nothing Then
                    lblSukcesPlik.Text &= vbCrLf & PodsumowanieKreatora.OpisSkalWyniku(_planGenerowania)
                Else
                    lblSukcesPlik.Text &= vbCrLf & Path.GetDirectoryName(plikDocelowy)
                End If
            End If
            Dim wykaz = String.Join(vbCrLf, plikiWyniku)
            If _planGenerowania IsNot Nothing Then
                wykaz &= vbCrLf & PodsumowanieKreatora.WykazSkalWyniku(_planGenerowania)
            End If
            _podpowiedzi.SetToolTip(lblSukcesPlik, wykaz)
            btnWyslijNaTelefon.Visible = Not czyCad
            Dim podgladMbtiles = FormPodgladMbtiles.CzyMbtiles(plikDocelowy)
            btnOtworzMape.Text = If(podgladMbtiles, "Podgląd mapy", If(czyCad, "Otwórz DXF", "Otwórz mapę"))
            btnOtworzMape.Visible = podgladMbtiles OrElse MaProgramDoOtwarcia(Path.GetExtension(plikDocelowy))
            _podpowiedzi.SetToolTip(btnOtworzMape, If(podgladMbtiles, "Pokazuje poziomy zapisane w pliku MBTiles.",
                                                     "Otwiera plik w programie przypisanym w Windows."))
            StylizujWynikKreatora(_wybranyCel)
            If czyCad Then
                lblSukcesWskazowka.Text = PodsumowanieKreatora.WskazowkaCad(plikDocelowy, _cadZLisp)
            Else
                lblSukcesWskazowka.Text = ZarzadcaSzablonow.WskazowkaWgrania(If(_zadanieEksportu IsNot Nothing, _zadanieEksportu.Rodzaj, RodzajEksportu.MBTiles))
            End If

            _plikZBrakami = If(nieudane > 0, plikDocelowy, "")
            If nieudane > 0 Then
                lblSukcesTytul.Text = "✓ Mapa zapisana, ale z brakami"
                lblSukcesTytul.ForeColor = Color.FromArgb(180, 90, 0)
                lblSukcesUwaga.ForeColor = Color.FromArgb(180, 90, 0)
                lblSukcesUwaga.Text = (komunikatBrakow & " " & uwagaPodkladu).Trim()
                _podpowiedzi.SetToolTip(lblSukcesUwaga, lblSukcesUwaga.Text & vbCrLf & String.Join(vbCrLf, szczegolyBledow))
                lblSukcesUwaga.Visible = True
                If pierwszaPrzyczyna <> "" Then
                    lblPrzyczynaBledu.Text = "Przyczyna braków: " & PodsumowanieKreatora.SkrotPrzyczynyBledu(pierwszaPrzyczyna)
                    lblPrzyczynaBledu.Visible = True
                    _podpowiedzi.SetToolTip(lblPrzyczynaBledu, String.Join(vbCrLf, szczegolyBledow))
                End If
                btnPonow.Text = $"Ponów pobieranie (brakuje {nieudane:N0})"
                btnPonow.Visible = True
                _poprzednieBrakujaceSegmenty = nieudane
            Else
                _poprzednieBrakujaceSegmenty = Nothing
                lblSukcesTytul.Text = If(uwagaPodkladu <> "", "Mapa zapisana z uwagą o pokryciu", "✓ Mapa została pomyślnie wygenerowana!")
                lblSukcesTytul.ForeColor = If(uwagaPodkladu <> "", Color.DarkOrange, Color.FromArgb(0, 130, 40))
                Dim uwagi As New List(Of String)()
                If uwagaPodkladu <> "" Then uwagi.Add(uwagaPodkladu)
                If bazaPorownania.HasValue AndAlso bazaPorownania.Value > 0 Then
                    uwagi.Add("✓ " & komunikatBrakow)
                End If
                If wynikCad IsNot Nothing AndAlso wynikCad.Uwagi.Count > 0 Then
                    uwagi.Add(String.Join(" ", wynikCad.Uwagi))
                End If
                If uwagi.Count > 0 Then
                    lblSukcesUwaga.ForeColor = If(uwagaPodkladu <> "" OrElse (wynikCad IsNot Nothing AndAlso wynikCad.Uwagi.Count > 0 AndAlso Not (bazaPorownania.HasValue AndAlso bazaPorownania.Value > 0)),
                                                  Color.FromArgb(180, 90, 0),
                                                  Color.FromArgb(0, 120, 40))
                    lblSukcesUwaga.Text = String.Join(" ", uwagi)
                    _podpowiedzi.SetToolTip(lblSukcesUwaga, lblSukcesUwaga.Text)
                    lblSukcesUwaga.Visible = True
                End If
            End If

        Catch ex As OperationCanceledException
            If IsDisposed OrElse Disposing Then Exit Function
            Dim pozostale = PoliczWszystkieBrakiWZadaniach()
            Dim calkowite = If(sumaSegmentow > 0, CInt(sumaSegmentow), _zadaniaPobierania.Sum(Function(zp) CInt(zp.Siatka.LiczbaSegmentow)))
            pbPostep.Style = ProgressBarStyle.Blocks
            pbPostep.Value = PodsumowanieKreatora.ProcentPobranych(calkowite, pozostale)
            lblStanPostepu.Text = "Operacja została przerwana."
            lblStanPostepu.ForeColor = Color.FromArgb(200, 30, 30)
            lblSzczegolyPostepu.Text = If(pozostale > 0,
                                          PodsumowanieKreatora.OpisBrakowSegmentow(calkowite, pozostale, poprzednieBraki) & " 'Ponów pobieranie' dokończy mapę.",
                                          "Przerwano zapis — 'Ponów pobieranie' dokończy tworzenie mapy.")
            _poprzednieBrakujaceSegmenty = If(pozostale > 0, CType(pozostale, Integer?), Nothing)
            btnPonow.Text = If(pozostale > 0, $"Ponów pobieranie (brakuje {pozostale:N0})", "Ponów zapis")
            btnPonow.Visible = True
        Catch ex As ObjectDisposedException
            'okno zamknięte w trakcie generowania
        Catch ex As Exception
            If IsDisposed Then Exit Function
            lblStanPostepu.Text = "Wystąpił błąd podczas generowania mapy."
            lblStanPostepu.ForeColor = Color.FromArgb(200, 30, 30)
            lblSzczegolyPostepu.Text = OpisBledu.Z(ex)
            btnPonow.Text = "Ponów pobieranie"
            btnPonow.Visible = True
        Finally
            _trwaPraca = False
            If _cts IsNot Nothing Then
                _cts.Dispose()
                _cts = Nothing
            End If
            If Not IsDisposed Then
                btnAnuluj.Enabled = True
                btnPrzerwij.Visible = False
                btnWstecz.Enabled = True
                UlozKreator()
            End If
        End Try
        If otworzAtlasPo AndAlso Not IsDisposed Then OtworzAtlasDlaSesji()
    End Function

    Private Sub OtworzAtlasDlaSesji(Optional oczekujaceZadanie As ZadaniePobierania = Nothing)
        If String.IsNullOrEmpty(_folderWygenerowanejSesji) OrElse Not Directory.Exists(_folderWygenerowanejSesji) Then Exit Sub
        Dim blad = ""
        Dim folder = Path.TrimEndingDirectorySeparator(_folderWygenerowanejSesji) & Path.DirectorySeparatorChar
        Dim sesja = SesjaEksportu.Odczytaj(folder, blad)
        If sesja Is Nothing Then
            MessageBox.Show(Me, If(blad <> "", blad, "Nie udało się odczytać sesji do atlasu."),
                            "Atlas PDF", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If
        Dim podklad As New WarstwaAtlasu(sesja) With {
            .Korekta = If(chkKorektaObrazu.Checked, _opcjeKorekty.Kopia(), New OpcjeKorekcjiMip())
        }
        Using atlas As New FormAtlasPdf(folder, New List(Of WarstwaAtlasu) From {podklad}, oczekujaceZadanie:=oczekujaceZadanie,
                                        wstepneHeksy:=If(_heksyArkuszaWlaczone, _siatkaHeksArkusza, Nothing),
                                        wstepnaSiatkaKm:=If(_kmArkuszaWlaczona, _siatkaKmArkusza, Nothing))
            atlas.ShowDialog(Me)
        End Using
    End Sub

    Private Async Sub btnPonow_Click(sender As Object, e As EventArgs)
        If _trwaPraca Then Exit Sub
        Await UruchomGenerowanieAsync()
    End Sub

    Private Sub btnNowaMapa_Click(sender As Object, e As EventArgs)
        If _trwaPraca Then Exit Sub
        ' Wybory zostają - zmienia się tylko to, co użytkownik zmieni; nowa nazwa pliku nie nadpisze gotowej mapy
        _sciezkaZmienionaPrzezUzytkownika = False
        _generujAtlas = False
        _poprzednieBrakujaceSegmenty = Nothing
        _zadaniaPobierania.Clear()
        _zadanieEksportu = Nothing
        _opcjeKompilacji = Nothing
        _plikDocelowyCadDxf = ""
        _cadZLisp = False
        _opisMapyCad = ""
        ResetujSiatkiArkusza()
        pnlSukces.Visible = False
        UstawKrok(1)
    End Sub

    Private Sub btnPrzerwij_Click(sender As Object, e As EventArgs) Handles btnPrzerwij.Click
        _cts?.Cancel()
        btnPrzerwij.Enabled = False
        lblSzczegolyPostepu.Text = "Przerywanie operacji..."
    End Sub

    <DllImport("shlwapi.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function AssocQueryString(flags As Integer, str As Integer, pszAssoc As String, pszExtra As String,
                                             pszOut As System.Text.StringBuilder, ByRef pcchOut As UInteger) As Integer
    End Function

    ''' <summary>Czy w Windows jest program otwierający pliki o tym rozszerzeniu (.mbtiles, .jnx zwykle go nie mają).</summary>
    Friend Shared Function MaProgramDoOtwarcia(rozszerzenie As String) As Boolean
        Const ASSOCSTR_EXECUTABLE As Integer = 2
        ' ASSOCF_INIT_IGNOREUNKNOWN - bez tego nieznane rozszerzenie zwraca okno „Otwórz za pomocą”
        Const ASSOCF_INIT_IGNOREUNKNOWN As Integer = &H400
        Dim dlugosc As UInteger = 0
        Try
            Return AssocQueryString(ASSOCF_INIT_IGNOREUNKNOWN, ASSOCSTR_EXECUTABLE, rozszerzenie, Nothing, Nothing, dlugosc) = 1 AndAlso dlugosc > 0
        Catch ex As Exception When TypeOf ex Is DllNotFoundException OrElse TypeOf ex Is EntryPointNotFoundException
            Return False
        End Try
    End Function

    Private Sub btnOtworzMape_Click(sender As Object, e As EventArgs)
        If _generujAtlas Then
            OtworzAtlasDlaSesji()
            Exit Sub
        End If
        If FormPodgladMbtiles.CzyMbtiles(_sciezkaWygenerowanegoPliku) Then
            FormPodgladMbtiles.Pokaz(Me, _sciezkaWygenerowanegoPliku)
            Exit Sub
        End If
        If Not File.Exists(_sciezkaWygenerowanegoPliku) Then Exit Sub
        Try
            Process.Start(New ProcessStartInfo(_sciezkaWygenerowanegoPliku) With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show("Nie udało się otworzyć mapy: " & OpisBledu.Z(ex), "Kreator mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub btnWyslijNaTelefon_Click(sender As Object, e As EventArgs)
        If Not File.Exists(_sciezkaWygenerowanegoPliku) Then
            MessageBox.Show("Brak wygenerowanego pliku mapy do przesłania.", "Brak pliku", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        Dim ext = Path.GetExtension(_sciezkaWygenerowanegoPliku).ToLowerInvariant()
        If ext = ".jnx" Then
            FormKopiujNaGarmina.PokazDlaPliku(Me, _sciezkaWygenerowanegoPliku)
            Return
        ElseIf ext = ".kmz" AndAlso MenadzerGarminUsb.WykryjDyskiGarmina().Any() Then
            Dim odp = MessageBox.Show(Me, "Wykryto odbiornik Garmin podłączony przez USB." & vbCrLf & vbCrLf &
                                      "Czy chcesz skopiować mapę bezpośrednio do pamięci Garmina?" & vbCrLf &
                                      "(Wybierz 'Nie', aby wyświetlić kod QR do pobrania przez Wi-Fi)",
                                      "Kopiowanie na urządzenie", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
            If odp = DialogResult.Yes Then
                FormKopiujNaGarmina.PokazDlaPliku(Me, _sciezkaWygenerowanegoPliku)
                Return
            ElseIf odp = DialogResult.Cancel Then
                Return
            End If
        End If
        FormWyslijNaTelefon.PokazDlaPliku(Me, _sciezkaWygenerowanegoPliku)
    End Sub

    Private Sub btnPokazWFolderze_Click(sender As Object, e As EventArgs) Handles btnPokazWFolderze.Click
        If File.Exists(_sciezkaWygenerowanegoPliku) OrElse Directory.Exists(_sciezkaWygenerowanegoPliku) Then
            Try
                Process.Start("explorer.exe", "/select,""" & _sciezkaWygenerowanegoPliku & """")
            Catch ex As Exception
                MessageBox.Show("Nie udało się otworzyć folderu: " & OpisBledu.Z(ex), "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End If
    End Sub

    Private Sub btnZaladujDoProgramu_Click(sender As Object, e As EventArgs) Handles btnZaladujDoProgramu.Click
        If _form1 IsNot Nothing Then
            If Directory.Exists(_folderWygenerowanejSesji) Then
                _form1.ZaladujSesjeZFolderu(_folderWygenerowanejSesji)
            End If
            PrzywrocZMinimalizacji(_form1)
            If _wybranyZasieg.Poprawny Then _form1.CentrujNaZasiegu(_wybranyZasieg)
            Dim korytarz = PobierzEfektywnyKorytarz()
            If korytarz IsNot Nothing Then
                _form1.UstawKorytarz(korytarz)
            End If
            If Not Form1.TrybOkienBezAktywacji Then
                SetForegroundWindow(_form1.Handle)
                _form1.Activate()
                _form1.BringToFront()
            End If
            Me.DialogResult = DialogResult.OK
            Me.Close()
        End If
    End Sub

#End Region

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If _trwaPraca Then
            If MessageBox.Show("Trwa generowanie mapy. Czy na pewno chcesz przerwać i zamknąć kreator?", "Kreator mapy",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                e.Cancel = True
                Exit Sub
            End If
            _cts?.Cancel()
        ElseIf e.CloseReason = CloseReason.UserClosing AndAlso Not _zamknijBezPytania AndAlso
               Me.DialogResult <> DialogResult.OK AndAlso _biezacyKrok >= 2 AndAlso _biezacyKrok <= 4 Then
            If Not ZapytajOZamkniecie() Then
                e.Cancel = True
                Me.DialogResult = DialogResult.None
                Exit Sub
            End If
        End If
        ' Najpierw przerwanie, potem zwolnienie - dawniej podglądy pobierały się dalej na zwolnionych obiektach
        _timerWyszukiwania.Stop()
        _ctsWyszukiwania?.Cancel()
        _ctsPodgladStylu?.Cancel()
        _timerWyszukiwania.Dispose()
        _ctsWyszukiwania?.Dispose()
        _ctsPodgladStylu?.Dispose()
        _silnikPodgladuStylu.Dispose()
        _bazaPodgladuStylu?.Dispose()
        _ostatniaProbkaBmp?.Dispose()
        _podpowiedzi.Dispose()
        MyBase.OnFormClosing(e)
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        MyBase.OnFormClosed(e)
        If _form1 IsNot Nothing AndAlso Not _form1.IsDisposed Then
            _form1.Enabled = True
            PrzywrocZMinimalizacji(_form1)
            If Not Form1.TrybOkienBezAktywacji Then
                _form1.Activate()
                _form1.BringToFront()
            End If
        End If
    End Sub

End Class

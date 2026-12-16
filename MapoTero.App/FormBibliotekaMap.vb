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
Imports GMap.NET
Imports GMap.NET.MapProviders
Imports GMap.NET.WindowsForms
Imports MapoTero.Core

''' <summary>
''' Okno biblioteki pobranych map („Moje mapy”), mapy zasięgów oraz analizy zajętości miejsca na dysku.
''' </summary>
Friend NotInheritable Class FormBibliotekaMap
    Inherits Form

    Private ReadOnly _wlasciciel As Form1
    Private ReadOnly _indeks As IndeksBiblioteki
    Private ReadOnly _rejestrPowiazan As RejestrPowiazanEksportow
    Private ReadOnly _skaner As New SkanerZasobowMap()
    Private ReadOnly _miniatury As MiniaturyBiblioteki
    Private ReadOnly _zarzadcaLokalizacji As New ZarzadcaLokalizacji()

    Private ReadOnly _zakladki As New TabControl() With {.Dock = DockStyle.Fill}
    Private ReadOnly _tabBiblioteka As New TabPage("Biblioteka")
    Private ReadOnly _tabZasiegi As New TabPage("Mapa zasięgów")
    Private ReadOnly _tabDysk As New TabPage("Miejsce na dysku")

    ' Zakładka Biblioteka
    Private ReadOnly _txtSzukaj As New TextBox() With {.Width = 200, .PlaceholderText = "Szukaj nazwy lub warstwy…"}
    Private ReadOnly _cmbRodzaj As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 130}
    Private ReadOnly _cmbFormat As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 110}
    Private ReadOnly _cmbLokalizacja As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 180}
    Private ReadOnly _cmbOkres As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 125}
    Private ReadOnly _cmbPrzestrzen As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 165}
    Private ReadOnly _chkTylkoDostepne As New CheckBox() With {.Text = "Tylko dostępne", .AutoSize = True, .Margin = New Padding(4, 6, 4, 0)}
    Private ReadOnly _btnDodajFolder As New Button() With {.Text = "+ Folder", .AutoSize = True}
    Private ReadOnly _btnWskazLokalizacje As New Button() With {.Text = "Wskaż lokalizację…", .AutoSize = True}
    Private ReadOnly _btnOdlaczFolder As New Button() With {.Text = "Odłącz", .AutoSize = True}
    Private ReadOnly _btnAnalizuj As New Button() With {.Text = "Analizuj", .AutoSize = True}
    Private ReadOnly _btnPrzerwij As New Button() With {.Text = "Przerwij", .AutoSize = True, .Enabled = False}
    Private ReadOnly _lstMapy As New ListView() With {.View = View.Details, .FullRowSelect = True, .GridLines = True, .Dock = DockStyle.Fill}
    Private ReadOnly _picMiniatura As New PictureBox() With {.Size = New Size(180, 180), .SizeMode = PictureBoxSizeMode.Zoom, .BorderStyle = BorderStyle.FixedSingle}
    Private ReadOnly _lblSzczegoly As New Label() With {.Dock = DockStyle.Fill, .AutoEllipsis = True}
    Private ReadOnly _btnPodglad As New Button() With {.Text = "Podgląd", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnOtworzSesje As New Button() With {.Text = "Otwórz sesję", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnEksportuj As New Button() With {.Text = "Eksportuj…", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnPokazFolder As New Button() With {.Text = "Pokaż folder", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnPowiazZSesja As New Button() With {.Text = "Powiąż z sesją…", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnWyslijNaTelefon As New Button() With {.Text = "Wyślij na telefon", .AutoSize = True, .Enabled = False}

    ' Zakładka Mapa zasięgów
    Private ReadOnly _mapaZasiegow As New GMapControl() With {.Dock = DockStyle.Fill}
    Private ReadOnly _chkPodkladOnline As New CheckBox() With {.Text = "Podkład online (OSM)", .AutoSize = True, .Checked = False}
    Private ReadOnly _lblInfoZasiegow As New Label() With {.AutoSize = True}
    Private _warstwaZasiegow As GMapOverlay

    ' Zakładka Miejsce na dysku
    Private ReadOnly _lstDysk As New ListView() With {.View = View.Details, .FullRowSelect = True, .GridLines = True, .Dock = DockStyle.Fill}
    Private ReadOnly _lblStatusDysku As New Label() With {.AutoSize = True, .Text = "Kliknij ""Analizuj"", aby zbadać zajętość dysku."}
    Private ReadOnly _btnDyskAnalizuj As New Button() With {.Text = "Analizuj", .AutoSize = True}
    Private ReadOnly _btnDyskPrzerwij As New Button() With {.Text = "Przerwij", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnDyskPokazFolder As New Button() With {.Text = "Pokaż folder", .AutoSize = True}
    Private ReadOnly _btnDyskWyczysc As New Button() With {.Text = "Wyczyść pamięć podręczną…", .AutoSize = True}

    Private ReadOnly _lblStatusStopka As New Label() With {.Dock = DockStyle.Bottom, .Height = 24, .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(8, 0, 8, 0)}

    Private _lokalizacje As List(Of LokalizacjaBiblioteki) = New List(Of LokalizacjaBiblioteki)()
    Private _wszystkieRekordy As List(Of RekordOpracowaniaBiblioteki) = New List(Of RekordOpracowaniaBiblioteki)()
    Private _widoczneRekordy As List(Of RekordOpracowaniaBiblioteki) = New List(Of RekordOpracowaniaBiblioteki)()
    Private _ostatniRaport As RaportSkanowaniaMap
    Private _ctsSkan As CancellationTokenSource
    Private _ctsMiniatura As CancellationTokenSource
    Private _filtrObszaruPoczatkowy As ProstokatGeo?

    Friend Sub New(wlasciciel As Form1, Optional indeksZakladki As Integer = 0, Optional filtrObszaru As ProstokatGeo? = Nothing)
        _wlasciciel = wlasciciel
        _indeks = Program.UtworzIndeksBiblioteki()
        _rejestrPowiazan = Program.UtworzRejestrPowiazan()
        _miniatury = New MiniaturyBiblioteki(Program.FolderMiniaturBiblioteki(), 24)
        _filtrObszaruPoczatkowy = filtrObszaru

        Me.Text = "Moje mapy i miejsce na dysku"
        Me.StartPosition = FormStartPosition.CenterParent
        Me.Size = New Size(1020, 680)
        Me.MinimumSize = New Size(760, 520)
        Me.AutoScaleMode = AutoScaleMode.Font

        ZbudujOkno()
        WczytajStanPoczatkowy()

        If indeksZakladki >= 0 AndAlso indeksZakladki < _zakladki.TabCount Then
            _zakladki.SelectedIndex = indeksZakladki
        End If
    End Sub

    Private Sub ZbudujOkno()
        ZbudujZakladkeBiblioteka()
        ZbudujZakladkeZasiegow()
        ZbudujZakladkeDysk()

        _zakladki.TabPages.AddRange({_tabBiblioteka, _tabZasiegi, _tabDysk})
        AddHandler _zakladki.SelectedIndexChanged, Sub()
                                                       If _zakladki.SelectedTab Is _tabZasiegi Then
                                                           OdswiezMapeZasiegow()
                                                       End If
                                                   End Sub

        Me.Controls.Add(_zakladki)
        Me.Controls.Add(_lblStatusStopka)
    End Sub

    Private Sub ZbudujZakladkeBiblioteka()
        Dim gora As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(8), .WrapContents = True}
        _cmbRodzaj.Items.AddRange({"Wszystkie", "Sesje", "Gotowe mapy"})
        _cmbRodzaj.SelectedIndex = 0
        _cmbFormat.Items.AddRange({"Wszystkie", "MBTiles", "GeoTIFF", "KMZ", "JNX", "PDF", "Sesja"})
        _cmbFormat.SelectedIndex = 0
        _cmbOkres.Items.AddRange({"Wszystkie daty", "Ostatnie 7 dni", "Ostatnie 30 dni", "Ostatni rok"})
        _cmbOkres.SelectedIndex = 0
        _cmbPrzestrzen.Items.AddRange({"Cały zbiór", "W zaznaczonym obszarze", "W widoku mapy", "W punkcie środka"})
        _cmbPrzestrzen.SelectedIndex = If(_filtrObszaruPoczatkowy.HasValue, 1, 0)

        AddHandler _txtSzukaj.TextChanged, Sub() ZastosujFiltry()
        AddHandler _cmbRodzaj.SelectedIndexChanged, Sub() ZastosujFiltry()
        AddHandler _cmbFormat.SelectedIndexChanged, Sub() ZastosujFiltry()
        AddHandler _cmbLokalizacja.SelectedIndexChanged, Sub() ZastosujFiltry()
        AddHandler _cmbOkres.SelectedIndexChanged, Sub() ZastosujFiltry()
        AddHandler _cmbPrzestrzen.SelectedIndexChanged, Sub()
                                                              ZastosujFiltry()
                                                              If _zakladki.SelectedTab Is _tabZasiegi Then OdswiezMapeZasiegow()
                                                          End Sub
        AddHandler _chkTylkoDostepne.CheckedChanged, Sub() ZastosujFiltry()
        AddHandler _btnDodajFolder.Click, Sub() DodajFolder()
        AddHandler _btnWskazLokalizacje.Click, Sub() WskazNowaLokalizacje()
        AddHandler _btnOdlaczFolder.Click, Sub() OdlaczWybranyFolder()
        AddHandler _btnAnalizuj.Click, Async Sub() Await AnalizujAsync()
        AddHandler _btnPrzerwij.Click, Sub() PrzerwijSkan()

        gora.Controls.AddRange({_txtSzukaj, _cmbRodzaj, _cmbFormat, _cmbLokalizacja, _cmbOkres, _cmbPrzestrzen, _chkTylkoDostepne,
                                _btnDodajFolder, _btnWskazLokalizacje, _btnOdlaczFolder, _btnAnalizuj, _btnPrzerwij})

        _lstMapy.Columns.Add("Nazwa", 240)
        _lstMapy.Columns.Add("Rodzaj", 90)
        _lstMapy.Columns.Add("Format", 80)
        _lstMapy.Columns.Add("Data", 110)
        _lstMapy.Columns.Add("Rozmiar", 90, HorizontalAlignment.Right)
        _lstMapy.Columns.Add("Stan", 110)
        AddHandler _lstMapy.SelectedIndexChanged, Async Sub() Await OdswiezSzczegolyWybranejAsync()

        Dim panelPrawy As New Panel() With {.Dock = DockStyle.Right, .Width = 280, .Padding = New Padding(8)}
        _picMiniatura.Dock = DockStyle.Top
        panelPrawy.Controls.Add(_lblSzczegoly)
        panelPrawy.Controls.Add(_picMiniatura)
        _lblSzczegoly.BringToFront()

        Dim dol As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .AutoSize = True, .Padding = New Padding(8)}
        AddHandler _btnPodglad.Click, Sub() OtworzPodgladWybranej()
        AddHandler _btnOtworzSesje.Click, Sub() OtworzSesjeWybranej()
        AddHandler _btnEksportuj.Click, Sub() EksportujWybrana()
        AddHandler _btnPokazFolder.Click, Sub() PokazFolderWybranej()
        AddHandler _btnPowiazZSesja.Click, Sub() PowiazWybranaZSesja()
        AddHandler _btnWyslijNaTelefon.Click, Sub() WyslijWybranaNaTelefon()
        dol.Controls.AddRange({_btnPodglad, _btnOtworzSesje, _btnEksportuj, _btnPokazFolder, _btnPowiazZSesja, _btnWyslijNaTelefon})

        _tabBiblioteka.Controls.Add(_lstMapy)
        _tabBiblioteka.Controls.Add(panelPrawy)
        _tabBiblioteka.Controls.Add(gora)
        _tabBiblioteka.Controls.Add(dol)
    End Sub

    Private Sub ZbudujZakladkeZasiegow()
        Dim gora As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(8)}
        Dim btnPokazNaLiscie As New Button() With {.Text = "Pokaż na liście", .AutoSize = True}
        AddHandler btnPokazNaLiscie.Click, Sub() _zakladki.SelectedTab = _tabBiblioteka
        AddHandler _chkPodkladOnline.CheckedChanged, Sub()
                                                         _mapaZasiegow.Manager.Mode = If(_chkPodkladOnline.Checked AndAlso Not Form1.TrybTestowyBezSieci,
                                                                                         AccessMode.ServerAndCache, AccessMode.CacheOnly)
                                                         _mapaZasiegow.Refresh()
                                                     End Sub
        gora.Controls.AddRange({_chkPodkladOnline, btnPokazNaLiscie, _lblInfoZasiegow})

        _mapaZasiegow.MapProvider = GMapProviders.OpenStreetMap
        _mapaZasiegow.Manager.Mode = AccessMode.CacheOnly
        _mapaZasiegow.Position = New PointLatLng(52.0, 19.0)
        _mapaZasiegow.MinZoom = 4
        _mapaZasiegow.MaxZoom = 17
        _mapaZasiegow.Zoom = 6
        _mapaZasiegow.ShowCenter = False

        _warstwaZasiegow = New GMapOverlay("zasiegi_biblioteki")
        _mapaZasiegow.Overlays.Add(_warstwaZasiegow)

        _tabZasiegi.Controls.Add(_mapaZasiegow)
        _tabZasiegi.Controls.Add(gora)
    End Sub

    Private Sub ZbudujZakladkeDysk()
        Dim gora As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(8)}
        AddHandler _btnDyskAnalizuj.Click, Async Sub() Await AnalizujAsync()
        AddHandler _btnDyskPrzerwij.Click, Sub() PrzerwijSkan()
        AddHandler _btnDyskPokazFolder.Click, Sub() PokazFolderZDysku()
        AddHandler _btnDyskWyczysc.Click, Sub() OtworzCzyszczenieBuforow()
        gora.Controls.AddRange({_btnDyskAnalizuj, _btnDyskPrzerwij, _btnDyskPokazFolder, _btnDyskWyczysc, _lblStatusDysku})

        _lstDysk.Columns.Add("Wolumin / Kategoria / Pozycja", 380)
        _lstDysk.Columns.Add("Rozmiar", 120, HorizontalAlignment.Right)
        _lstDysk.Columns.Add("Szczegóły", 360)

        _tabDysk.Controls.Add(_lstDysk)
        _tabDysk.Controls.Add(gora)
    End Sub

    Private Sub WczytajStanPoczatkowy()
        _indeks.ZapewnijBaze()
        _lokalizacje = _indeks.WczytajLokalizacje()
        If _lokalizacje.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(Program.FolderDownload) Then
            Dim domyslna = _zarzadcaLokalizacji.UtworzLokalizacje(Program.FolderDownload, czyGlownyFolderPobierania:=True)
            _lokalizacje.Add(domyslna)
            _indeks.ZapiszLokalizacje(_lokalizacje)
        End If

        For Each l In _lokalizacje
            _zarzadcaLokalizacji.OdswiezStanLokalizacji(l)
            _indeks.OznaczStanLokalizacji(l)
        Next

        OdswiezListeLokalizacji()
        _wszystkieRekordy = _indeks.PobierzOpracowania()
        ZastosujFiltry()
        _lblStatusStopka.Text = $"Wczytano z indeksu: {_wszystkieRekordy.Count} opracowań. Kliknij ""Analizuj"", aby odświeżyć dane z dysku."
    End Sub

    Private Sub OdswiezListeLokalizacji()
        _cmbLokalizacja.Items.Clear()
        _cmbLokalizacja.Items.Add("Wszystkie foldery")
        For Each l In _lokalizacje
            Dim status = If(l.Stan = StanLokalizacji.Dostepna, "", $" [{l.Stan}]")
            _cmbLokalizacja.Items.Add(l.OstatniaSciezka & status)
        Next
        _cmbLokalizacja.SelectedIndex = 0
    End Sub

    Private Async Function AnalizujAsync() As Task
        If _ctsSkan IsNot Nothing Then Return
        _ctsSkan = New CancellationTokenSource()
        UstawTrybSkanowania(True)

        Try
            For Each l In _lokalizacje
                _zarzadcaLokalizacji.OdswiezStanLokalizacji(l)
            Next
            _indeks.ZapiszLokalizacje(_lokalizacje)

            Dim dostepne = _lokalizacje.Where(Function(l) l.Stan = StanLokalizacji.Dostepna).ToList()
            Dim korzenie = dostepne.Select(Function(l) l.OstatniaSciezka).ToList()
            Dim folderBuforaGMap = Program.FolderBuforuKafli()
            Dim folderGalerii = Path.Combine(Program.FolderCacheGalerii(), "galeria_cache")
            Dim folderMiniatur = Program.FolderMiniaturBiblioteki()
            For Each katBufora In {folderBuforaGMap, folderGalerii, folderMiniatur}
                If Not String.IsNullOrWhiteSpace(katBufora) AndAlso Directory.Exists(katBufora) AndAlso
                   Not korzenie.Any(Function(k) ZarzadcaLokalizacji.CzyZagniezdzona(katBufora, k)) Then
                    korzenie.Add(katBufora)
                End If
            Next

            Dim postep As New Progress(Of PostepSkanowaniaMap)(
                Sub(p)
                    If Me.IsDisposed OrElse Me.Disposing Then Return
                    _lblStatusStopka.Text = $"Skanowanie: {p.PrzeskanowanePliki} plików ({FormatujRozmiar(p.PrzeskanowaneBajty)}) – {p.BiezacyFolder}"
                End Sub)

            Dim opcje As New OpcjeSkanowaniaMap With {
                .SciezkiKorzeni = korzenie,
                .SciezkaBuforaPodkladu = folderBuforaGMap,
                .SciezkaCacheGalerii = folderGalerii,
                .SciezkaBiblioteki = folderMiniatur
            }

            Dim raport = Await _skaner.SkanujAsync(opcje, postep, _ctsSkan.Token)
            If Me.IsDisposed OrElse Me.Disposing Then Return
            If raport.Anulowano Then
                _lblStatusStopka.Text = "Analiza została przerwana. Poprzednie wpisy w indeksie zostały zachowane."
                Return
            End If
            _ostatniRaport = raport

            Dim noweOdczyty As Integer = 0
            Dim niedostepne = _lokalizacje.Where(Function(x) x.Stan <> StanLokalizacji.Dostepna).ToList()
            Dim rekordy = Await Task.Run(
                Function()
                    Dim sumaOdczytow As Integer = 0
                    For Each l In dostepne
                        l.OstatniSkanUtc = DateTime.UtcNow
                        Dim wynik = _indeks.ZapiszRaportSkanowania(l, raport)
                        sumaOdczytow += wynik.LiczbaOdczytowMetadanych
                    Next
                    For Each l In niedostepne
                        _indeks.OznaczStanLokalizacji(l)
                    Next
                    noweOdczyty = sumaOdczytow
                    Return _indeks.PobierzOpracowania()
                End Function)
            If Me.IsDisposed OrElse Me.Disposing Then Return

            _wszystkieRekordy = rekordy
            ZastosujFiltry()
            OdswiezZakladkeDysk()
            If _zakladki.SelectedTab Is _tabZasiegi Then OdswiezMapeZasiegow()

            _lblStatusStopka.Text = $"Zakończono skan: {_wszystkieRekordy.Count} opracowań, {_ostatniRaport.Pliki.Count} plików (odczytano metadanych: {noweOdczyty})."
        Catch ex As OperationCanceledException
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                _lblStatusStopka.Text = "Analiza została przerwana. Poprzednie wpisy w indeksie zostały zachowane."
            End If
        Catch ex As Exception
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                MessageBox.Show(Me, OpisBledu.Z(ex), "Błąd analizy biblioteki", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        Finally
            _ctsSkan?.Dispose()
            _ctsSkan = Nothing
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                UstawTrybSkanowania(False)
            End If
        End Try
    End Function

    Private Sub PrzerwijSkan()
        If _ctsSkan IsNot Nothing Then _ctsSkan.Cancel()
    End Sub

    Private Sub UstawTrybSkanowania(wTrakcie As Boolean)
        _btnAnalizuj.Enabled = Not wTrakcie
        _btnDyskAnalizuj.Enabled = Not wTrakcie
        _btnPrzerwij.Enabled = wTrakcie
        _btnDyskPrzerwij.Enabled = wTrakcie
    End Sub

    Private Sub ZastosujFiltry()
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
            .Rodzaj = If(_cmbRodzaj.SelectedIndex <= 0, CType(Nothing, Integer?), _cmbRodzaj.SelectedIndex - 1),
            .Format = If(_cmbFormat.SelectedIndex <= 0, "", Convert.ToString(_cmbFormat.SelectedItem)),
            .IdLokalizacji = If(_cmbLokalizacja.SelectedIndex > 0 AndAlso _cmbLokalizacja.SelectedIndex - 1 < _lokalizacje.Count,
                                _lokalizacje(_cmbLokalizacja.SelectedIndex - 1).IdLokalizacji, ""),
            .TylkoDostepne = _chkTylkoDostepne.Checked,
            .DataOdUtc = dataOd,
            .ObszarGeo = obszarGeo,
            .PunktGeo = punktGeo
        }

        _widoczneRekordy = _wszystkieRekordy.Where(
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
            End Function).ToList()

        _lstMapy.BeginUpdate()
        _lstMapy.Items.Clear()
        For Each r In _widoczneRekordy
            Dim it As New ListViewItem(r.Nazwa)
            it.Tag = r
            it.SubItems.Add(If(r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja, "Sesja", "Mapa"))
            it.SubItems.Add(r.Format)
            it.SubItems.Add(r.ModyfikacjaUtc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.CurrentCulture))
            it.SubItems.Add(FormatujRozmiar(r.RozmiarBajty))
            it.SubItems.Add(r.StanDostepnosci.ToString())
            _lstMapy.Items.Add(it)
        Next
        _lstMapy.EndUpdate()
    End Sub

    Private Function WybranyRekord() As RekordOpracowaniaBiblioteki
        If _lstMapy.SelectedItems.Count = 0 Then Return Nothing
        Return TryCast(_lstMapy.SelectedItems(0).Tag, RekordOpracowaniaBiblioteki)
    End Function

    Private Async Function OdswiezSzczegolyWybranejAsync() As Task
        If _ctsMiniatura IsNot Nothing Then
            _ctsMiniatura.Cancel()
            _ctsMiniatura.Dispose()
            _ctsMiniatura = Nothing
        End If

        Dim r = WybranyRekord()
        Dim maPlik = r IsNot Nothing AndAlso r.StanDostepnosci = StanLokalizacji.Dostepna
        _btnPodglad.Enabled = maPlik AndAlso r.Format.Equals("MBTiles", StringComparison.OrdinalIgnoreCase) AndAlso File.Exists(r.PelnaSciezka)
        _btnOtworzSesje.Enabled = maPlik AndAlso r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja AndAlso Directory.Exists(r.PelnaSciezka)
        _btnEksportuj.Enabled = _btnOtworzSesje.Enabled
        _btnPokazFolder.Enabled = maPlik AndAlso (File.Exists(r.PelnaSciezka) OrElse Directory.Exists(r.PelnaSciezka))
        _btnPowiazZSesja.Enabled = r IsNot Nothing AndAlso r.Rodzaj = RodzajOpracowaniaBiblioteki.GotowaMapa
        _btnWyslijNaTelefon.Enabled = maPlik AndAlso r.Rodzaj = RodzajOpracowaniaBiblioteki.GotowaMapa AndAlso File.Exists(r.PelnaSciezka)

        If _picMiniatura.Image IsNot Nothing Then
            Dim stare = _picMiniatura.Image
            _picMiniatura.Image = Nothing
            stare.Dispose()
        End If

        If r Is Nothing Then
            _lblSzczegoly.Text = "Zaznacz opracowanie na liście."
            Return
        End If

        Dim powiazanie = If(r.Rodzaj = RodzajOpracowaniaBiblioteki.GotowaMapa, _rejestrPowiazan.PobierzDlaWyniku(r.PelnaSciezka), Nothing)
        Dim tekstPowiazania = If(powiazanie Is Nothing, "Brak", $"{powiazanie.Status} ({powiazanie.FolderySesjiZrodlowych.Count} sesji)")

        _lblSzczegoly.Text =
            $"Nazwa: {r.Nazwa}{Environment.NewLine}" &
            $"Format: {r.Format} ({FormatujRozmiar(r.RozmiarBajty)}){Environment.NewLine}" &
            $"Dostępność: {r.StanDostepnosci}{Environment.NewLine}" &
            $"Kompletność: {r.StanKompletnosci}{Environment.NewLine}" &
            $"Data pobrania: {If(String.IsNullOrWhiteSpace(r.DataPobrania), "Brak danych", r.DataPobrania)}{Environment.NewLine}" &
            $"Zmodyfikowano: {r.ModyfikacjaUtc.ToLocalTime():yyyy-MM-dd HH:mm}{Environment.NewLine}" &
            $"Układ: {If(r.KodEpsg.HasValue, "EPSG:" & r.KodEpsg.Value.ToString(CultureInfo.InvariantCulture), "Brak danych")}{Environment.NewLine}" &
            $"Zasięg: {r.ZrodloZasiegu}{Environment.NewLine}" &
            $"Powiązanie: {tekstPowiazania}{Environment.NewLine}" &
            $"Ścieżka: {r.PelnaSciezka}{Environment.NewLine}" &
            If(String.IsNullOrWhiteSpace(r.Uwaga), "", $"{Environment.NewLine}Uwaga: {r.Uwaga}")

        If maPlik AndAlso r.Format.Equals("MBTiles", StringComparison.OrdinalIgnoreCase) Then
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

    Private Sub OdswiezMapeZasiegow()
        If _warstwaZasiegow Is Nothing Then Return
        For Each p In _warstwaZasiegow.Polygons
            p.Stroke?.Dispose()
            p.Stroke = Nothing
            p.Fill?.Dispose()
            p.Fill = Nothing
            p.Dispose()
        Next
        _warstwaZasiegow.Polygons.Clear()
        Dim zZasiegiem = _widoczneRekordy.Where(Function(r) r.ZasiegWgs84.Poprawny).ToList()
        Dim doNarysowania = zZasiegiem
        If zZasiegiem.Count > 300 AndAlso _mapaZasiegow IsNot Nothing AndAlso Not _mapaZasiegow.ViewArea.IsEmpty Then
            Dim va = _mapaZasiegow.ViewArea
            Dim widok = New ProstokatGeo(va.Top, va.Bottom, va.Right, va.Left)
            doNarysowania = zZasiegiem.Where(Function(r) r.ZasiegWgs84.Polnoc >= widok.Poludnie AndAlso r.ZasiegWgs84.Poludnie <= widok.Polnoc AndAlso
                                                         r.ZasiegWgs84.Wschod >= widok.Zachod AndAlso r.ZasiegWgs84.Zachod <= widok.Wschod).ToList()
        End If
        Dim wybrany = WybranyRekord()

        For Each r In doNarysowania.Take(300)
            Dim z = r.ZasiegWgs84
            Dim punkty As New List(Of PointLatLng) From {
                New PointLatLng(z.Polnoc, z.Zachod),
                New PointLatLng(z.Polnoc, z.Wschod),
                New PointLatLng(z.Poludnie, z.Wschod),
                New PointLatLng(z.Poludnie, z.Zachod)
            }
            Dim czyWybrany = wybrany IsNot Nothing AndAlso wybrany.IdOpracowania = r.IdOpracowania
            Dim kolor = If(czyWybrany, Color.Red, Color.RoyalBlue)
            Dim poli As New GMapPolygon(punkty, r.Nazwa) With {
                .Stroke = New Pen(kolor, If(czyWybrany, 3.0F, 1.5F)),
                .Fill = New SolidBrush(Color.FromArgb(If(czyWybrany, 55, 25), kolor))
            }
            _warstwaZasiegow.Polygons.Add(poli)
        Next

        Dim pozaAnaliza = _widoczneRekordy.Count - zZasiegiem.Count
        _lblInfoZasiegow.Text = $"Na mapie: {zZasiegiem.Count} | Poza analizą przestrzenną (brak zasięgu): {pozaAnaliza}"
        _mapaZasiegow.Refresh()
    End Sub

    Private Sub OdswiezZakladkeDysk()
        _lstDysk.BeginUpdate()
        _lstDysk.Items.Clear()
        If _ostatniRaport Is Nothing Then
            _lstDysk.EndUpdate()
            Return
        End If

        Dim woluminy = AnalizaDysku.ZbudujRaportWoluminow(_ostatniRaport)
        For Each w In woluminy
            Dim wolneTxt = If(w.WolneMiejsceBajty.HasValue, FormatujRozmiar(w.WolneMiejsceBajty.Value), "Brak pomiaru")
            Dim naglowek As New ListViewItem($"Dysk {w.KorzenWoluminu} (wolne: {wolneTxt})") With {.Tag = w.KorzenWoluminu}
            naglowek.SubItems.Add(FormatujRozmiar(w.RozpoznaneZasobyMapoTeroBajty))
            naglowek.SubItems.Add($"Pozostałe pliki w badanych folderach: {FormatujRozmiar(w.PozostalePlikiWBadanychFolderachBajty)}")
            naglowek.Font = New Font(_lstDysk.Font, FontStyle.Bold)
            _lstDysk.Items.Add(naglowek)

            For Each kv In w.RozmiaryKategorii.Where(Function(x) x.Value > 0).OrderByDescending(Function(x) x.Value)
                Dim it As New ListViewItem($"   {kv.Key}")
                it.SubItems.Add(FormatujRozmiar(kv.Value))
                it.SubItems.Add("")
                _lstDysk.Items.Add(it)
            Next

            For Each s In w.NajwiekszeSesje.Take(5)
                Dim it As New ListViewItem($"   Sesja: {s.NazwaSesji}") With {.Tag = s.FolderSesji}
                it.SubItems.Add(FormatujRozmiar(s.RozmiarSegmentowBajty + s.RozmiarKafliPomocniczychBajty))
                it.SubItems.Add($"Segmenty: {FormatujRozmiar(s.RozmiarSegmentowBajty)}, kafle WMTS: {FormatujRozmiar(s.RozmiarKafliPomocniczychBajty)}")
                _lstDysk.Items.Add(it)
            Next
        Next
        _lstDysk.EndUpdate()
        _lblStatusDysku.Text = $"Ostatnia analiza: {DateTime.Now:HH:mm:ss} | Pominiętych lokalizacji: {_ostatniRaport.LiczbaPominietychFolderow}"
    End Sub

    Private Sub DodajFolder()
        Using fbd As New FolderBrowserDialog() With {.Description = "Wskaż folder z mapami lub sesjami MapoTero"}
            If fbd.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim nowa = _zarzadcaLokalizacji.UtworzLokalizacje(fbd.SelectedPath)
            If _lokalizacje.Any(Function(l) String.Equals(l.OstatniaSciezka, nowa.OstatniaSciezka, StringComparison.OrdinalIgnoreCase)) Then Return
            _lokalizacje.Add(nowa)
            _indeks.ZapiszLokalizacje(_lokalizacje)
            OdswiezListeLokalizacji()
        End Using
    End Sub

    Private Sub OdlaczWybranyFolder()
        If _cmbLokalizacja.SelectedIndex <= 0 OrElse _cmbLokalizacja.SelectedIndex - 1 >= _lokalizacje.Count Then Return
        Dim doUsuniecia = _lokalizacje(_cmbLokalizacja.SelectedIndex - 1)
        _lokalizacje.Remove(doUsuniecia)
        _indeks.UsunLokalizacje(doUsuniecia.IdLokalizacji)
        _indeks.ZapiszLokalizacje(_lokalizacje)
        _wszystkieRekordy.RemoveAll(Function(r) String.Equals(r.IdLokalizacji, doUsuniecia.IdLokalizacji, StringComparison.OrdinalIgnoreCase))
        OdswiezListeLokalizacji()
        ZastosujFiltry()
    End Sub

    Private Sub WskazNowaLokalizacje()
        If _cmbLokalizacja.SelectedIndex <= 0 OrElse _cmbLokalizacja.SelectedIndex - 1 >= _lokalizacje.Count Then
            MessageBox.Show(Me, "Wybierz z listy rozwijanej folder (lokalizację), który chcesz wskazać na nowo.",
                            "Wskaż nową lokalizację", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        Dim wybrana = _lokalizacje(_cmbLokalizacja.SelectedIndex - 1)
        Using fbd As New FolderBrowserDialog() With {.Description = $"Wskaż nową ścieżkę dla lokalizacji: {wybrana.OstatniaSciezka}"}
            If fbd.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim kandydat = _zarzadcaLokalizacji.UtworzLokalizacje(fbd.SelectedPath)
            Dim zgodnyWolumin = Not String.IsNullOrEmpty(wybrana.IdWoluminu) AndAlso
                                String.Equals(wybrana.IdWoluminu, kandydat.IdWoluminu, StringComparison.OrdinalIgnoreCase)
            Dim opisPotwierdzenia = If(zgodnyWolumin,
                                       $"Potwierdzono ten sam wolumin ({kandydat.NazwaWoluminu}). Zaktualizować ścieżkę na:{vbCrLf}{kandydat.OstatniaSciezka}?",
                                       $"Wskazany folder ma inny lub niezweryfikowany wolumin.{vbCrLf}Stara ścieżka: {wybrana.OstatniaSciezka}{vbCrLf}Nowa ścieżka: {kandydat.OstatniaSciezka}{vbCrLf}{vbCrLf}Czy na pewno przypisać nową lokalizację?")
            If MessageBox.Show(Me, opisPotwierdzenia, "Wskaż nową lokalizację",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
            wybrana.OstatniaSciezka = kandydat.OstatniaSciezka
            wybrana.SciezkaWzgledna = kandydat.SciezkaWzgledna
            wybrana.IdWoluminu = kandydat.IdWoluminu
            wybrana.NumerSeryjny = kandydat.NumerSeryjny
            wybrana.NazwaWoluminu = kandydat.NazwaWoluminu
            wybrana.Stan = StanLokalizacji.Dostepna
            _indeks.ZapiszLokalizacje(_lokalizacje)
            OdswiezListeLokalizacji()
            Dim unused = AnalizujAsync()
        End Using
    End Sub

    Private Sub OtworzPodgladWybranej()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse Not File.Exists(r.PelnaSciezka) Then Return
        FormPodgladMbtiles.Pokaz(Me, r.PelnaSciezka)
    End Sub

    Private Sub OtworzSesjeWybranej()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse Not Directory.Exists(r.PelnaSciezka) Then Return
        If _wlasciciel.PobieranieTrwa("Otwieranie sesji") Then Return
        Dim folder = r.PelnaSciezka
        If Not folder.EndsWith(Path.DirectorySeparatorChar) Then folder &= Path.DirectorySeparatorChar
        _wlasciciel.WczytajConfZFolderu(folder, True)
        Me.Close()
    End Sub

    Private Sub EksportujWybrana()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse _wlasciciel Is Nothing OrElse Not Directory.Exists(r.PelnaSciezka) Then Return
        If _wlasciciel.PobieranieTrwa("Eksport mapy") Then Return
        Dim folder = r.PelnaSciezka
        If Not folder.EndsWith(Path.DirectorySeparatorChar) Then folder &= Path.DirectorySeparatorChar
        _wlasciciel.WczytajConfZFolderu(folder, True)
        Using f As New FormEksport()
            f.ShowDialog(Me)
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
            _rejestrPowiazan.ZapiszRecznePowiazanie(r.PelnaSciezka, r.Format, {fbd.SelectedPath})
            Dim unused = OdswiezSzczegolyWybranejAsync()
        End Using
    End Sub

    Private Sub WyslijWybranaNaTelefon()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse Not File.Exists(r.PelnaSciezka) Then Return
        FormWyslijNaTelefon.PokazDlaPliku(Me, r.PelnaSciezka)
    End Sub

    Private Sub PokazFolderZDysku()
        If _lstDysk.SelectedItems.Count = 0 Then Return
        Dim sciezka = TryCast(_lstDysk.SelectedItems(0).Tag, String)
        If Not String.IsNullOrEmpty(sciezka) AndAlso Directory.Exists(sciezka) Then Program.OtworzFolder(sciezka)
    End Sub

    Private Sub OtworzCzyszczenieBuforow()
        Using f As New FormCzyszczenieBuforow(
            _ostatniRaport,
            Program.FolderMiniaturBiblioteki(),
            Path.Combine(Program.FolderCacheGalerii(), "galeria_cache"),
            Program.FolderKonfiguracjiBiblioteki(),
            Program.FolderBuforuKafli(),
            Program.Ustawienia.FolderSegmentow)
            f.ShowDialog(Me)
        End Using
    End Sub

    Private Shared Function FormatujRozmiar(bajty As Long) As String
        If bajty < 1024L Then Return $"{bajty} B"
        If bajty < 1024L * 1024L Then Return $"{(bajty / 1024.0).ToString("F1", CultureInfo.CurrentCulture)} KB"
        If bajty < 1024L * 1024L * 1024L Then Return $"{(bajty / (1024.0 * 1024.0)).ToString("F1", CultureInfo.CurrentCulture)} MB"
        Return $"{(bajty / (1024.0 * 1024.0 * 1024.0)).ToString("F2", CultureInfo.CurrentCulture)} GB"
    End Function

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        If _ctsSkan IsNot Nothing Then _ctsSkan.Cancel()
        If _ctsMiniatura IsNot Nothing Then
            _ctsMiniatura.Cancel()
            _ctsMiniatura.Dispose()
            _ctsMiniatura = Nothing
        End If
        If _warstwaZasiegow IsNot Nothing Then
            For Each p In _warstwaZasiegow.Polygons
                p.Stroke?.Dispose()
                p.Stroke = Nothing
                p.Fill?.Dispose()
                p.Fill = Nothing
                p.Dispose()
            Next
            _warstwaZasiegow.Polygons.Clear()
        End If
        If _picMiniatura.Image IsNot Nothing Then
            _picMiniatura.Image.Dispose()
            _picMiniatura.Image = Nothing
        End If
        _miniatury.Dispose()
        MyBase.OnFormClosed(e)
    End Sub

End Class

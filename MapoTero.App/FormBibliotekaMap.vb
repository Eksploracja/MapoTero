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

''' <summary>
''' Okno biblioteki pobranych map („Moje mapy”), mapy zasięgów oraz analizy zajętości miejsca na dysku.
''' </summary>
Partial Friend NotInheritable Class FormBibliotekaMap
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

    Private ReadOnly _panelStopka As New Panel() With {.Dock = DockStyle.Bottom, .Height = 26, .Padding = New Padding(8, 2, 8, 2)}
    Private ReadOnly _lblStatusStopka As New Label() With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .AutoEllipsis = True}
    Private ReadOnly _pasekPostepuStopka As New ProgressBar() With {.Dock = DockStyle.Right, .Width = 140, .Style = ProgressBarStyle.Marquee, .MarqueeAnimationSpeed = 30, .Visible = False}

    Private _lokalizacje As List(Of LokalizacjaBiblioteki) = New List(Of LokalizacjaBiblioteki)()
    Private _wszystkieRekordy As List(Of RekordOpracowaniaBiblioteki) = New List(Of RekordOpracowaniaBiblioteki)()
    Private _widoczneRekordy As List(Of RekordOpracowaniaBiblioteki) = New List(Of RekordOpracowaniaBiblioteki)()
    Private _ostatniRaport As RaportSkanowaniaMap
    Private _raportDyskuNieaktualny As Boolean
    Private _ostatnieOdswiezenieBibliotekiUtc As DateTime?
    Private _ostatniaPelnaAnalizaDyskuUtc As DateTime?
    Private _ctsSkan As CancellationTokenSource
    Private _ctsMiniatura As CancellationTokenSource
    Private _filtrObszaruPoczatkowy As ProstokatGeo?
    Private _zastosowanoPoczatkowyUklad As Boolean
    Private ReadOnly _utworzoneCzcionki As New List(Of Font)()

    Private Function UtworzCzcionke(rodzina As String, rozmiar As Single, styl As FontStyle) As Font
        Dim f As New Font(rodzina, rozmiar, styl)
        _utworzoneCzcionki.Add(f)
        Return f
    End Function

    Private Function UtworzCzcionke(rodzina As FontFamily, rozmiar As Single, styl As FontStyle) As Font
        Dim f As New Font(rodzina, rozmiar, styl)
        _utworzoneCzcionki.Add(f)
        Return f
    End Function

    Friend Sub New(wlasciciel As Form1, Optional indeksZakladki As Integer = 0, Optional filtrObszaru As ProstokatGeo? = Nothing)
        _wlasciciel = wlasciciel
        _indeks = Program.UtworzIndeksBiblioteki()
        _rejestrPowiazan = Program.UtworzRejestrPowiazan()
        _miniatury = New MiniaturyBiblioteki(Program.FolderMiniaturBiblioteki(), 24)
        _filtrObszaruPoczatkowy = filtrObszaru

        Me.Text = "Moje mapy"
        Me.StartPosition = FormStartPosition.CenterParent
        Me.Size = New Size(1060, 700)
        Me.MinimumSize = New Size(760, 520)
        Me.AutoScaleMode = AutoScaleMode.Font

        PrzywrocRozmiarOknaZUstawien()
        ZbudujOkno()
        WczytajStanPoczatkowy()

        If indeksZakladki >= 0 AndAlso indeksZakladki < _zakladki.TabCount Then
            _zakladki.SelectedIndex = indeksZakladki
        End If
    End Sub

    Private Sub ZbudujOkno()
        ZbudujPasekFiltrowWspolny()
        ZbudujZakladkeBiblioteka()
        ZbudujZakladkeZasiegow()
        ZbudujZakladkeDysk()

        _zakladki.TabPages.AddRange({_tabBiblioteka, _tabZasiegi, _tabDysk})
        AddHandler _zakladki.SelectedIndexChanged, Sub()
                                                       PodepnijPasekFiltrowDoBiezacejZakladki()
                                                       If _zakladki.SelectedTab Is _tabBiblioteka Then
                                                           ZastosujPoczatkowyUkladPaneluSzczegolow()
                                                       ElseIf _zakladki.SelectedTab Is _tabZasiegi Then
                                                           AktywujZakladkeZasiegow()
                                                       End If
                                                   End Sub

        PodepnijPasekFiltrowDoBiezacejZakladki()
        _panelStopka.Controls.Add(_lblStatusStopka)
        _panelStopka.Controls.Add(_pasekPostepuStopka)
        Me.Controls.Add(_zakladki)
        Me.Controls.Add(_panelStopka)
    End Sub

    Private Sub PodepnijPasekFiltrowDoBiezacejZakladki()
        Dim docelowa As TabPage = Nothing
        If _zakladki.SelectedTab Is _tabBiblioteka OrElse _zakladki.SelectedTab Is Nothing Then
            docelowa = _tabBiblioteka
        ElseIf _zakladki.SelectedTab Is _tabZasiegi Then
            docelowa = _tabZasiegi
        End If

        If docelowa Is Nothing Then
            _panelFiltrowWspolny.Visible = False
            Return
        End If

        If _panelFiltrowWspolny.Parent IsNot docelowa Then
            docelowa.SuspendLayout()
            Try
                _panelFiltrowWspolny.Parent?.Controls.Remove(_panelFiltrowWspolny)
                docelowa.Controls.Add(_panelFiltrowWspolny)
            Finally
                docelowa.ResumeLayout(True)
            End Try
        End If
        _panelFiltrowWspolny.Visible = True
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        ZastosujPoczatkowyUkladPaneluSzczegolow()
        If _zakladki.SelectedTab Is _tabZasiegi Then
            AktywujZakladkeZasiegow()
        End If
        ' Przy otwarciu okna automatycznie indeksujemy dostępne foldery (w tym katalog MapoTero),
        ' aby użytkownik od razu zobaczył aktualne mapy i zajętość dysku bez ręcznego klikania.
        If Not Form1.TrybTestowyBezSieci AndAlso _ctsSkan Is Nothing AndAlso
           _lokalizacje.Any(Function(l) l.Stan = StanLokalizacji.Dostepna) Then
            Dim unused = AnalizujAsync(automatycznePrzyStarcie:=True)
        End If
    End Sub

    Private Sub PrzywrocRozmiarOknaZUstawien()
        Dim ust = Program.Ustawienia
        If ust Is Nothing Then Return
        If ust.BibliotekaSzerokoscOkna >= Me.MinimumSize.Width AndAlso ust.BibliotekaWysokoscOkna >= Me.MinimumSize.Height Then
            Dim ekran = Screen.FromControl(Me).WorkingArea
            Dim szer = Math.Min(ust.BibliotekaSzerokoscOkna, ekran.Width)
            Dim wys = Math.Min(ust.BibliotekaWysokoscOkna, ekran.Height)
            Me.Size = New Size(szer, wys)
        End If
    End Sub

    Private Sub ZapiszUkladOknaDoUstawien()
        Dim ust = Program.Ustawienia
        If ust Is Nothing Then Return
        Try
            If Me.WindowState = FormWindowState.Normal Then
                ust.BibliotekaSzerokoscOkna = Me.Width
                ust.BibliotekaWysokoscOkna = Me.Height
            End If
            ust.BibliotekaSzczegolyZwiniete = If(_splitBiblioteka.Panel2Collapsed, 1, 0)
            If Not _splitBiblioteka.Panel2Collapsed AndAlso _splitBiblioteka.Width > 0 Then
                Dim szerSzczegolow = _splitBiblioteka.Width - _splitBiblioteka.SplitterDistance - _splitBiblioteka.SplitterWidth
                If szerSzczegolow >= 200 Then
                    ust.BibliotekaSzerokoscSzczegolow = szerSzczegolow
                End If
            End If
            If Not Form1.TrybTestowyBezSieci Then
                ust.BibliotekaPodkladOnline = _chkPodkladOnline.Checked
                If Not String.IsNullOrWhiteSpace(Program.PlikLastsettings) Then
                    ust.Zapisz(Program.PlikLastsettings)
                End If
            End If
        Catch
        End Try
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
        Dim najnowszySkan = _lokalizacje.Where(Function(l) l.OstatniSkanUtc.HasValue).
            Select(Function(l) l.OstatniSkanUtc.Value).
            DefaultIfEmpty().Max()
        If najnowszySkan <> DateTime.MinValue Then
            _ostatnieOdswiezenieBibliotekiUtc = najnowszySkan
        End If
        ZastosujFiltry()
        OdswiezStanAktualnosciDysku()
        _lblStatusStopka.Text = $"Wczytano z indeksu: {_wszystkieRekordy.Count} map i sesji."
    End Sub

    Private Async Function AnalizujAsync(Optional automatycznePrzyStarcie As Boolean = False) As Task
        If _ctsSkan IsNot Nothing Then Return
        _ctsSkan = New CancellationTokenSource()
        UstawTrybSkanowania(True)
        _lblStatusStopka.Text = If(automatycznePrzyStarcie AndAlso _wszystkieRekordy.Count > 0,
                                   "Trwa indeksowanie danych w tle…",
                                   "Trwa indeksowanie map i sesji w folderach MapoTero…")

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
                    _lblStatusStopka.Text = $"Indeksowanie danych: {p.PrzeskanowanePliki} plików ({FormatujRozmiar(p.PrzeskanowaneBajty)}) – {p.BiezacyFolder}"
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
            _raportDyskuNieaktualny = False
            Dim terazUtc = DateTime.UtcNow
            _ostatnieOdswiezenieBibliotekiUtc = terazUtc
            _ostatniaPelnaAnalizaDyskuUtc = terazUtc

            Dim noweOdczyty As Integer = 0
            Dim niedostepne = _lokalizacje.Where(Function(x) x.Stan <> StanLokalizacji.Dostepna).ToList()
            Dim rekordy = Await Task.Run(
                Function()
                    Dim sumaOdczytow As Integer = 0
                    For Each l In dostepne
                        l.OstatniSkanUtc = terazUtc
                        Dim wynik = _indeks.ZapiszRaportSkanowania(l, raport)
                        sumaOdczytow += wynik.LiczbaOdczytowMetadanych
                    Next
                    For Each l In niedostepne
                        _indeks.OznaczStanLokalizacji(l)
                    Next
                    _indeks.ZapiszLokalizacje(_lokalizacje)
                    noweOdczyty = sumaOdczytow
                    Return _indeks.PobierzOpracowania()
                End Function)
            If Me.IsDisposed OrElse Me.Disposing Then Return

            _wszystkieRekordy = rekordy
            OdswiezListeLokalizacji()
            ZastosujFiltry()
            OdswiezZakladkeDysk()
            If _zakladki.SelectedTab Is _tabZasiegi Then AktywujZakladkeZasiegow()

            _lblStatusStopka.Text = $"Zakończono indeksowanie ({terazUtc.ToLocalTime():HH:mm:ss}): {_wszystkieRekordy.Count} map i sesji, {_ostatniRaport.Pliki.Count} plików (nowe metadane: {noweOdczyty})."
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

    Private Async Function AnalizujLokalizacjeAsync(lokalizacja As LokalizacjaBiblioteki) As Task
        If lokalizacja Is Nothing OrElse _ctsSkan IsNot Nothing Then Return
        _ctsSkan = New CancellationTokenSource()
        UstawTrybSkanowania(True)

        Try
            _zarzadcaLokalizacji.OdswiezStanLokalizacji(lokalizacja)
            _indeks.ZapiszLokalizacje(_lokalizacje)
            If lokalizacja.Stan <> StanLokalizacji.Dostepna Then
                _indeks.OznaczStanLokalizacji(lokalizacja)
                _raportDyskuNieaktualny = True
                _wszystkieRekordy = _indeks.PobierzOpracowania()
                OdswiezListeLokalizacji()
                ZastosujFiltry()
                OdswiezStanAktualnosciDysku()
                Return
            End If

            Dim postep As New Progress(Of PostepSkanowaniaMap)(
                Sub(p)
                    If Me.IsDisposed OrElse Me.Disposing Then Return
                    _lblStatusStopka.Text = $"Skanowanie folderu: {p.PrzeskanowanePliki} plików ({FormatujRozmiar(p.PrzeskanowaneBajty)}) – {p.BiezacyFolder}"
                End Sub)

            Dim opcje As New OpcjeSkanowaniaMap With {
                .SciezkiKorzeni = {lokalizacja.OstatniaSciezka}
            }

            Dim raportCzesciowy = Await _skaner.SkanujAsync(opcje, postep, _ctsSkan.Token)
            If Me.IsDisposed OrElse Me.Disposing Then Return
            If raportCzesciowy.Anulowano Then
                _lblStatusStopka.Text = "Skanowanie folderu zostało przerwane. Poprzednie wpisy w indeksie zostały zachowane."
                Return
            End If

            Dim terazUtc = DateTime.UtcNow
            _ostatnieOdswiezenieBibliotekiUtc = terazUtc
            _raportDyskuNieaktualny = True

            Dim noweOdczyty As Integer = 0
            Dim rekordy = Await Task.Run(
                Function()
                    lokalizacja.OstatniSkanUtc = terazUtc
                    Dim wynik = _indeks.ZapiszRaportSkanowania(lokalizacja, raportCzesciowy)
                    _indeks.ZapiszLokalizacje(_lokalizacje)
                    noweOdczyty = wynik.LiczbaOdczytowMetadanych
                    Return _indeks.PobierzOpracowania()
                End Function)
            If Me.IsDisposed OrElse Me.Disposing Then Return

            _wszystkieRekordy = rekordy
            OdswiezListeLokalizacji()
            ZastosujFiltry()
            OdswiezStanAktualnosciDysku()
            If _zakladki.SelectedTab Is _tabZasiegi Then OdswiezMapeZasiegow()

            _lblStatusStopka.Text = $"Zakończono skan folderu ({terazUtc.ToLocalTime():HH:mm:ss}): {_wszystkieRekordy.Count} opracowań w bibliotece (odczytano metadanych: {noweOdczyty})."
        Catch ex As OperationCanceledException
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                _lblStatusStopka.Text = "Skanowanie folderu zostało przerwane. Poprzednie wpisy w indeksie zostały zachowane."
            End If
        Catch ex As Exception
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                MessageBox.Show(Me, OpisBledu.Z(ex), "Błąd skanowania folderu", MessageBoxButtons.OK, MessageBoxIcon.Warning)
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
        _btnOdswiezBiblioteke.Text = If(wTrakcie, "Przerwij", "Odśwież bibliotekę")
        _btnDyskAnalizuj.Text = If(wTrakcie, "Przerwij", "Analizuj")
        _pasekPostepuStopka.Visible = wTrakcie
        _cmbWolumin.Enabled = Not wTrakcie
        _btnFoldery.Enabled = Not wTrakcie
        _btnOdswiezAnalizeDysku.Enabled = Not wTrakcie
        If _ostatniRaport Is Nothing Then
            _lblPustyDysk.Text = If(wTrakcie,
                                    "Trwa analiza folderów MapoTero… Wyniki zajętości dysku pojawią się automatycznie po zakończeniu.",
                                    "Kliknij ""Analizuj"", aby zbadać zajętość miejsca na dysku.")
        End If
        OdswiezStanAktualnosciDysku()
        OdswiezPustyStan()
    End Sub

    Private Sub OtworzFoldery()
        Using f As New FormFolderyBiblioteki(_lokalizacje, _zarzadcaLokalizacji, _indeks, AddressOf AnalizujLokalizacjeAsync)
            f.ShowDialog(Me)
            If f.CzyZmienionoLokalizacje OrElse f.CzyWykonanoSkan Then
                If _ostatniRaport IsNot Nothing Then _raportDyskuNieaktualny = True
                _wszystkieRekordy = _indeks.PobierzOpracowania()
                OdswiezListeLokalizacji()
                ZastosujFiltry()
                OdswiezStanAktualnosciDysku()
                If _zakladki.SelectedTab Is _tabZasiegi Then OdswiezMapeZasiegow()
            End If
        End Using
    End Sub

    Private Sub DodajFolderSzybko()
        Using fbd As New FolderBrowserDialog() With {.Description = "Wskaż folder z mapami lub sesjami MapoTero"}
            If fbd.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim nowa = _zarzadcaLokalizacji.UtworzLokalizacje(fbd.SelectedPath)
            If _lokalizacje.Any(Function(l) String.Equals(l.OstatniaSciezka, nowa.OstatniaSciezka, StringComparison.OrdinalIgnoreCase)) Then Return
            _lokalizacje.Add(nowa)
            _indeks.ZapiszLokalizacje(_lokalizacje)
            If _ostatniRaport IsNot Nothing Then _raportDyskuNieaktualny = True
            OdswiezListeLokalizacji()
            OdswiezPustyStan()
            OdswiezStanAktualnosciDysku()
        End Using
    End Sub

    Private Shared Function FormatujRozmiar(bajty As Long) As String
        If bajty < 1024L Then Return $"{bajty} B"
        If bajty < 1024L * 1024L Then Return $"{(bajty / 1024.0).ToString("F1", CultureInfo.CurrentCulture)} KB"
        If bajty < 1024L * 1024L * 1024L Then Return $"{(bajty / (1024.0 * 1024.0)).ToString("F1", CultureInfo.CurrentCulture)} MB"
        Return $"{(bajty / (1024.0 * 1024.0 * 1024.0)).ToString("F2", CultureInfo.CurrentCulture)} GB"
    End Function

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        ZapiszUkladOknaDoUstawien()
        If _ctsSkan IsNot Nothing Then _ctsSkan.Cancel()
        If _ctsMiniatura IsNot Nothing Then
            _ctsMiniatura.Cancel()
            _ctsMiniatura.Dispose()
            _ctsMiniatura = Nothing
        End If
        ZwolnijZasobyZasiegow()
        _menuKontekstoweListy.Dispose()
        If _picMiniatura.Image IsNot Nothing Then
            _picMiniatura.Image.Dispose()
            _picMiniatura.Image = Nothing
        End If
        For Each f In _utworzoneCzcionki
            f.Dispose()
        Next
        _utworzoneCzcionki.Clear()
        _miniatury.Dispose()
        MyBase.OnFormClosed(e)
    End Sub

End Class

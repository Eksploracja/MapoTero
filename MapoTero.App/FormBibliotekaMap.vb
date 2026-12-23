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

    Private ReadOnly _panelStopka As New Panel() With {.Dock = DockStyle.Bottom, .Height = 36, .Padding = New Padding(8, 3, 8, 3)}
    Private ReadOnly _lblStatusStopka As New Label() With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .AutoEllipsis = True}
    Private ReadOnly _pasekPostepuStopka As New ProgressBar() With {.Dock = DockStyle.Right, .Width = 140, .Style = ProgressBarStyle.Marquee, .MarqueeAnimationSpeed = 30, .Visible = False}

    Private _lokalizacje As List(Of LokalizacjaBiblioteki) = New List(Of LokalizacjaBiblioteki)()
    Private _wszystkieRekordy As List(Of RekordOpracowaniaBiblioteki) = New List(Of RekordOpracowaniaBiblioteki)()
    ''' <summary>To samo bez powtórzeń z zagnieżdżonych folderów; pełna lista służy tylko filtrowi jednego folderu.</summary>
    Private _rekordyBezPowtorzen As List(Of RekordOpracowaniaBiblioteki) = New List(Of RekordOpracowaniaBiblioteki)()
    Private _bladWczytania As String = ""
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
        StylOkien.StylDialogu(Me, _btnPustyWyszukaj, pokazIkone:=True)
        StylOkien.StylGlownegoPrzycisku(_btnDyskAnalizuj)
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
        Dim ukladStopki As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 3, .RowCount = 1}
        ukladStopki.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        ukladStopki.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        ukladStopki.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        _pasekPostepuStopka.Dock = DockStyle.None
        _pasekPostepuStopka.Anchor = AnchorStyles.Right
        _pasekPostepuStopka.Margin = New Padding(8, 0, 8, 0)
        Dim btnPomoc As New Button() With {.Name = "btnPomoc", .Text = "Pomoc", .AutoSize = True, .Anchor = AnchorStyles.Right}
        AddHandler btnPomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.MojeMapy)
        KeyPreview = True
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.MojeMapy)
                                End If
                            End Sub
        ukladStopki.Controls.Add(_lblStatusStopka, 0, 0)
        ukladStopki.Controls.Add(_pasekPostepuStopka, 1, 0)
        ukladStopki.Controls.Add(btnPomoc, 2, 0)
        _panelStopka.Controls.Add(ukladStopki)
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

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        ZastosujPoczatkowyUkladPaneluSzczegolow()
        If _zakladki.SelectedTab Is _tabZasiegi Then
            AktywujZakladkeZasiegow()
        End If
        If Form1.TrybTestowyBezSieci Then Return

        If _bladWczytania <> "" Then
            MessageBox.Show(Me, "Nie udało się wczytać biblioteki map: " & _bladWczytania & vbCrLf & vbCrLf &
                            "Lista folderów nie została zmieniona. Kliknij ""Odśwież bibliotekę"", aby spróbować ponownie.",
                            "Moje mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        If _indeks.KopiaUszkodzonejListy <> "" Then
            MessageBox.Show(Me, "Plik z listą folderów biblioteki był uszkodzony, więc program zaczął od folderu domyślnego." & vbCrLf & vbCrLf &
                            "Dodaj ponownie pozostałe foldery. Uszkodzony plik został zachowany:" & vbCrLf & _indeks.KopiaUszkodzonejListy,
                            "Moje mapy", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
        ' Przy otwarciu okna automatycznie indeksujemy dostępne foldery (w tym katalog MapoTero),
        ' aby użytkownik od razu zobaczył aktualne mapy i zajętość dysku bez ręcznego klikania.
        If _ctsSkan Is Nothing AndAlso _lokalizacje.Count > 0 Then Await AnalizujAsync(automatycznePrzyStarcie:=True)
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

    ' Dostępność folderów sprawdza dopiero AnalizujAsync w tle: odłączony dysk sieciowy wstrzymywał tu otwarcie okna.
    Private Sub WczytajStanPoczatkowy()
        Try
            _indeks.ZapewnijBaze()
            _lokalizacje = _indeks.WczytajLokalizacje()
            If _lokalizacje.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(Program.FolderDownload) Then
                Dim domyslna = _zarzadcaLokalizacji.UtworzLokalizacje(Program.FolderDownload, czyGlownyFolderPobierania:=True)
                _indeks.DodajLokalizacje(domyslna)
                _lokalizacje.Add(domyslna)
            End If
            _indeks.UsunWpisySpozaListy(_lokalizacje)
            UstawRekordy(_indeks.PobierzOpracowania())
        Catch ex As Exception
            _bladWczytania = OpisBledu.Z(ex)
        End Try

        OdswiezListeLokalizacji()
        Dim najnowszySkan = _lokalizacje.Where(Function(l) l.OstatniSkanUtc.HasValue).
            Select(Function(l) l.OstatniSkanUtc.Value).
            DefaultIfEmpty().Max()
        If najnowszySkan <> DateTime.MinValue Then
            _ostatnieOdswiezenieBibliotekiUtc = najnowszySkan
        End If
        ZastosujFiltry()
        OdswiezStanAktualnosciDysku()
        _lblStatusStopka.Text = If(_bladWczytania = "",
                                   $"Wczytano z indeksu: {_rekordyBezPowtorzen.Count} map i sesji.",
                                   "Nie udało się wczytać biblioteki map.")
    End Sub

    Private Sub UstawRekordy(rekordy As List(Of RekordOpracowaniaBiblioteki))
        _wszystkieRekordy = rekordy
        _rekordyBezPowtorzen = IndeksBiblioteki.BezPowtorzen(rekordy)
    End Sub

    ''' <summary>Foldery buforów są potrzebne także przy skanie jednego folderu, bo decydują o rozpoznaniu plików.</summary>
    Private Shared Function UtworzOpcjeSkanowania(korzenie As IReadOnlyList(Of String)) As OpcjeSkanowaniaMap
        Return New OpcjeSkanowaniaMap With {
            .SciezkiKorzeni = korzenie,
            .SciezkaBuforaPodkladu = Program.FolderBuforuKafli(),
            .SciezkaCacheGalerii = Path.Combine(Program.FolderCacheGalerii(), "galeria_cache"),
            .SciezkaBiblioteki = Program.FolderMiniaturBiblioteki()
        }
    End Function

    ''' <summary>
    ''' Zapisuje wynik skanu folderów do indeksu; działa w wątku roboczym. Folder, który zniknął w trakcie skanu,
    ''' zachowuje wpisy i datę poprzedniego skanu. Zwraca liczbę odczytów metadanych albo Nothing po przerwaniu.
    ''' </summary>
    Private Function ZapiszSkanFolderow(foldery As IEnumerable(Of LokalizacjaBiblioteki),
                                        raport As RaportSkanowaniaMap,
                                        czasSkanuUtc As DateTime,
                                        ct As CancellationToken) As Integer?
        Dim sumaOdczytow As Integer = 0
        For Each l In foldery
            Dim sciezka = l.OstatniaSciezka
            If raport.PominieteLokalizacje.Any(Function(x) String.Equals(x, sciezka, StringComparison.OrdinalIgnoreCase)) Then
                _zarzadcaLokalizacji.OdswiezStanLokalizacji(l)
                _indeks.OznaczStanLokalizacji(l)
                Continue For
            End If
            Dim poprzedniSkan = l.OstatniSkanUtc
            l.OstatniSkanUtc = czasSkanuUtc
            Dim wynik = _indeks.ZapiszRaportSkanowania(l, raport, ct:=ct)
            If wynik.PominietoZPowoduAnulowania Then
                l.OstatniSkanUtc = poprzedniSkan
                Return Nothing
            End If
            sumaOdczytow += wynik.LiczbaOdczytowMetadanych
        Next
        Return sumaOdczytow
    End Function

    Private Shared Function OpisPominietych(raport As RaportSkanowaniaMap) As String
        Return If(raport.LiczbaPominietychFolderow > 0, $" Bez dostępu: {raport.LiczbaPominietychFolderow}, wcześniejsze wpisy zachowane.", "")
    End Function

    Private Async Function AnalizujAsync(Optional automatycznePrzyStarcie As Boolean = False) As Task
        If _ctsSkan IsNot Nothing Then Return
        _ctsSkan = New CancellationTokenSource()
        Dim ct = _ctsSkan.Token
        UstawTrybSkanowania(True)
        _lblStatusStopka.Text = If(automatycznePrzyStarcie AndAlso _wszystkieRekordy.Count > 0,
                                   "Trwa indeksowanie danych w tle…",
                                   "Trwa indeksowanie map i sesji w folderach MapoTero…")

        Try
            If _lokalizacje.Count = 0 Then
                ' Nieudany odczyt listy przy otwarciu okna - druga próba.
                Dim wczytane = Await Task.Run(Function() _indeks.WczytajLokalizacje())
                If Me.IsDisposed OrElse Me.Disposing Then Return
                _lokalizacje = wczytane
            End If
            Dim foldery = _lokalizacje.ToList()
            Await Task.Run(
                Sub()
                    For Each l In foldery
                        _zarzadcaLokalizacji.OdswiezStanLokalizacji(l)
                        If l.Stan <> StanLokalizacji.Dostepna Then _indeks.OznaczStanLokalizacji(l)
                    Next
                    _indeks.AktualizujStanLokalizacji(foldery)
                End Sub)
            If Me.IsDisposed OrElse Me.Disposing Then Return
            OdswiezListeLokalizacji()

            Dim dostepne = foldery.Where(Function(l) l.Stan = StanLokalizacji.Dostepna).ToList()
            If automatycznePrzyStarcie AndAlso dostepne.Count = 0 Then
                UstawRekordy(_indeks.PobierzOpracowania())
                ZastosujFiltry()
                _lblStatusStopka.Text = "Żaden z folderów biblioteki nie jest teraz dostępny."
                Return
            End If

            Dim opcje = UtworzOpcjeSkanowania(Array.Empty(Of String)())
            Dim korzenie = dostepne.Select(Function(l) l.OstatniaSciezka).ToList()
            For Each katBufora In {opcje.SciezkaBuforaPodkladu, opcje.SciezkaCacheGalerii, opcje.SciezkaBiblioteki}
                If Not String.IsNullOrWhiteSpace(katBufora) AndAlso Directory.Exists(katBufora) AndAlso
                   Not korzenie.Any(Function(k) ZarzadcaLokalizacji.CzyZagniezdzona(katBufora, k)) Then
                    korzenie.Add(katBufora)
                End If
            Next
            opcje.SciezkiKorzeni = korzenie

            Dim postep As New Progress(Of PostepSkanowaniaMap)(
                Sub(p)
                    If Me.IsDisposed OrElse Me.Disposing Then Return
                    _lblStatusStopka.Text = $"Indeksowanie danych: {p.PrzeskanowanePliki} plików ({FormatujRozmiar(p.PrzeskanowaneBajty)}) – {p.BiezacyFolder}"
                End Sub)

            Dim raport = Await _skaner.SkanujAsync(opcje, postep, ct)
            If Me.IsDisposed OrElse Me.Disposing Then Return
            If raport.Anulowano Then
                _lblStatusStopka.Text = "Analiza została przerwana. Poprzednie wpisy w indeksie zostały zachowane."
                Return
            End If
            _lblStatusStopka.Text = "Odczyt danych o mapach i zapis indeksu…"

            Dim terazUtc = DateTime.UtcNow
            Dim noweOdczyty As Integer? = Nothing
            Dim rekordy = Await Task.Run(
                Function()
                    noweOdczyty = ZapiszSkanFolderow(dostepne, raport, terazUtc, ct)
                    If noweOdczyty.HasValue Then _indeks.AktualizujStanLokalizacji(foldery)
                    Return _indeks.PobierzOpracowania()
                End Function)
            If Me.IsDisposed OrElse Me.Disposing Then Return

            UstawRekordy(rekordy)
            OdswiezListeLokalizacji()
            If Not noweOdczyty.HasValue Then
                ZastosujFiltry()
                _lblStatusStopka.Text = "Analiza została przerwana. Poprzednie wpisy w indeksie zostały zachowane."
                Return
            End If

            _ostatniRaport = raport
            _raportDyskuNieaktualny = False
            _ostatnieOdswiezenieBibliotekiUtc = terazUtc
            _ostatniaPelnaAnalizaDyskuUtc = terazUtc
            ZastosujFiltry()
            OdswiezZakladkeDysk()
            If _zakladki.SelectedTab Is _tabZasiegi Then AktywujZakladkeZasiegow()

            _lblStatusStopka.Text = $"Zakończono indeksowanie ({terazUtc.ToLocalTime():HH:mm:ss}): {_rekordyBezPowtorzen.Count} map i sesji, {raport.Pliki.Count} plików (nowe metadane: {noweOdczyty.Value}).{OpisPominietych(raport)}"
        Catch ex As OperationCanceledException
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                _lblStatusStopka.Text = "Analiza została przerwana. Poprzednie wpisy w indeksie zostały zachowane."
            End If
        Catch ex As Exception
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                _lblStatusStopka.Text = "Analiza nie powiodła się."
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
        Dim ct = _ctsSkan.Token
        UstawTrybSkanowania(True)

        Try
            Dim rekordy = Await Task.Run(
                Function()
                    _zarzadcaLokalizacji.OdswiezStanLokalizacji(lokalizacja)
                    _indeks.AktualizujStanLokalizacji({lokalizacja})
                    If lokalizacja.Stan = StanLokalizacji.Dostepna Then Return Nothing
                    _indeks.OznaczStanLokalizacji(lokalizacja)
                    Return _indeks.PobierzOpracowania()
                End Function)
            If Me.IsDisposed OrElse Me.Disposing Then Return
            If rekordy IsNot Nothing Then
                _raportDyskuNieaktualny = True
                UstawRekordy(rekordy)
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

            Dim raportCzesciowy = Await _skaner.SkanujAsync(UtworzOpcjeSkanowania({lokalizacja.OstatniaSciezka}), postep, ct)
            If Me.IsDisposed OrElse Me.Disposing Then Return
            If raportCzesciowy.Anulowano Then
                _lblStatusStopka.Text = "Skanowanie folderu zostało przerwane. Poprzednie wpisy w indeksie zostały zachowane."
                Return
            End If
            _lblStatusStopka.Text = "Odczyt danych o mapach i zapis indeksu…"

            Dim terazUtc = DateTime.UtcNow
            Dim noweOdczyty As Integer? = Nothing
            rekordy = Await Task.Run(
                Function()
                    noweOdczyty = ZapiszSkanFolderow({lokalizacja}, raportCzesciowy, terazUtc, ct)
                    If noweOdczyty.HasValue Then _indeks.AktualizujStanLokalizacji({lokalizacja})
                    Return _indeks.PobierzOpracowania()
                End Function)
            If Me.IsDisposed OrElse Me.Disposing Then Return

            _raportDyskuNieaktualny = True
            UstawRekordy(rekordy)
            OdswiezListeLokalizacji()
            ZastosujFiltry()
            OdswiezStanAktualnosciDysku()
            If Not noweOdczyty.HasValue Then
                _lblStatusStopka.Text = "Skanowanie folderu zostało przerwane. Poprzednie wpisy w indeksie zostały zachowane."
                Return
            End If
            _ostatnieOdswiezenieBibliotekiUtc = terazUtc
            If _zakladki.SelectedTab Is _tabZasiegi Then OdswiezMapeZasiegow()

            _lblStatusStopka.Text = $"Zakończono skan folderu ({terazUtc.ToLocalTime():HH:mm:ss}): {_rekordyBezPowtorzen.Count} opracowań w bibliotece (odczytano metadanych: {noweOdczyty.Value}).{OpisPominietych(raportCzesciowy)}"
        Catch ex As OperationCanceledException
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                _lblStatusStopka.Text = "Skanowanie folderu zostało przerwane. Poprzednie wpisy w indeksie zostały zachowane."
            End If
        Catch ex As Exception
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                _lblStatusStopka.Text = "Skanowanie folderu nie powiodło się."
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

    ''' <summary>Zmiana folderu w trakcie skanu zapisywała do indeksu raport starej ścieżki, czyli pustą listę map.</summary>
    Private Function CzySkanBlokujeZmianeFolderow() As Boolean
        If _ctsSkan Is Nothing Then Return False
        MessageBox.Show(Me, "Trwa indeksowanie folderów. Poczekaj na jego koniec albo je przerwij, a potem zmień foldery.",
                        "Foldery biblioteki", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Return True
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
        If CzySkanBlokujeZmianeFolderow() Then Return
        Using f As New FormFolderyBiblioteki(_lokalizacje, _zarzadcaLokalizacji, _indeks, AddressOf AnalizujLokalizacjeAsync)
            f.ShowDialog(Me)
            If f.CzyZmienionoLokalizacje OrElse f.CzyWykonanoSkan Then
                If _ostatniRaport IsNot Nothing Then _raportDyskuNieaktualny = True
                UstawRekordy(_indeks.PobierzOpracowania())
                OdswiezListeLokalizacji()
                ZastosujFiltry()
                OdswiezStanAktualnosciDysku()
                If _zakladki.SelectedTab Is _tabZasiegi Then OdswiezMapeZasiegow()
            End If
        End Using
    End Sub

    Private Sub DodajFolderSzybko()
        If CzySkanBlokujeZmianeFolderow() Then Return
        Using fbd As New FolderBrowserDialog() With {.Description = "Wskaż folder z mapami lub sesjami MapoTero"}
            If fbd.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim nowa = _zarzadcaLokalizacji.UtworzLokalizacje(fbd.SelectedPath)
            If _lokalizacje.Any(Function(l) String.Equals(l.OstatniaSciezka, nowa.OstatniaSciezka, StringComparison.OrdinalIgnoreCase)) Then Return
            Try
                _indeks.DodajLokalizacje(nowa)
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się zapisać listy folderów: " & OpisBledu.Z(ex), "Dodaj folder", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End Try
            _lokalizacje.Add(nowa)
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

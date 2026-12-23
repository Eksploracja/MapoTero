Imports System.Diagnostics
Imports System.Globalization
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core

Friend NotInheritable Class FormAtlasPdf
    Inherits Form

    Private ReadOnly _format As ComboBox = Lista(
        "A5 (148 × 210 mm)", "A4 (210 × 297 mm)", "A3 (297 × 420 mm)",
        "A2 (420 × 594 mm)", "A1 (594 × 841 mm)", "Własny rozmiar…")
    Private _lblWymiarPapieru As Label
    Private _wierszWymiaruPapieru As TableLayoutPanel
    Private ReadOnly _szerPapieruMm As New NumericUpDown With {.Minimum = 50, .Maximum = 2000, .Value = 210, .Width = 78}
    Private ReadOnly _wysPapieruMm As New NumericUpDown With {.Minimum = 50, .Maximum = 2000, .Value = 297, .Width = 78}
    Private ReadOnly _orientacja As ComboBox = Lista("Automatyczna", "Pionowa", "Pozioma")
    Private ReadOnly _skala As ComboBox = Lista()
    Private _lblMianownik As Label
    Private ReadOnly _mianownik As New NumericUpDown With {.Minimum = 100, .Maximum = 1000000, .Value = 25000, .ThousandsSeparator = True, .Width = 192}
    Private ReadOnly _dpi As ComboBox = Lista("150 DPI (mniejszy plik)", "300 DPI (do druku)")
    Private ReadOnly _formatZapisu As ComboBox = Lista("PDF (jeden plik)", "Obrazy JPEG (folder)", "Obrazy PNG (folder)")
    Private ReadOnly _siatka As ComboBox = Lista(
        "Brak", "PL-1992", "PL-2000 automatycznie", "PL-2000 strefa 5", "PL-2000 strefa 6", "PL-2000 strefa 7", "PL-2000 strefa 8",
        "UTM automatycznie", "UTM 33N", "UTM 34N", "UTM 35N", "WGS84 (stopnie / minuty)")
    Private ReadOnly _heksy As New PanelSiatkiHeksagonalnej()
    Private ReadOnly _wstepneHeksy As NakladkaHeksagonalna
    Private ReadOnly _wstepnaSiatkaKm As ParametrySiatkiKilometrowej
    Private _stylSiatkiKm As ParametrySiatkiKilometrowej = ParametrySiatkiKilometrowej.DomyslnaDlaAtlasu()
    Private ReadOnly _btnWygladSiatkiKm As New Button With {.Text = "Wygląd i opisy…", .AutoSize = True, .Enabled = False}
    Private ReadOnly _formaSiatki As ComboBox = Lista("Tylko ramka", "Pełna siatka")
    Private ReadOnly _trybSiatkiKm As ComboBox = Lista(TrybyMieszaniaSiatek.Nazwy)
    Private ReadOnly _krokSiatki As ComboBox = Lista("Automatyczny", "50 m", "100 m", "250 m", "500 m", "1 km", "2 km", "5 km", "10 km")
    Private ReadOnly _tytul As New TextBox With {.Width = 192, .PlaceholderText = "Opcjonalny tytuł atlasu"}
    Private ReadOnly _zakresArkuszy As New TextBox With {.Width = 192, .PlaceholderText = "Wszystkie (np. 1, 3-5)"}
    Private ReadOnly _zakladka As New CheckBox With {.Text = "Zakładka", .AutoSize = True}
    Private ReadOnly _procentZakladki As New NumericUpDown With {.Minimum = 1, .Maximum = PlanAtlasu.MaksZakladkaProcent,
        .Value = PlanAtlasu.DomyslnaZakladkaProcent, .Width = 54, .Enabled = False}
    Private _sugerowanyUtm As UkladWspolrzednych
    Private _sugerowanyPl2000 As UkladWspolrzednych
    Private ReadOnly _sesjaBtn As New Button With {.Text = "Zmień sesję…", .AutoSize = True}
    Private ReadOnly _gpxBtn As New Button With {.Text = "Trasa z pliku…", .AutoSize = True}
    Private ReadOnly _obszarBtn As New Button With {.Text = "Obszar sesji", .AutoSize = True, .Enabled = False}
    Private ReadOnly _trasaSesjiBtn As New Button With {.Text = "Trasa z sesji", .AutoSize = True, .Enabled = False}
    Private ReadOnly _warstwy As New Button With {.Text = "Warstwy i korekta…", .Width = 304, .Height = 28, .Enabled = False}
    Private ReadOnly _wektoryBtn As New Button With {.Text = "Nakładki wektorowe…", .Width = 304, .Height = 28}
    Private _kompozycja As New List(Of WarstwaAtlasu)
    Private _nakladkiWektorowe As New ZestawNakladekWektorowych()

    Friend ReadOnly Property NakladkiWektorowe As ZestawNakladekWektorowych
        Get
            Return _nakladkiWektorowe
        End Get
    End Property
    Private ReadOnly _skorowidz As New CheckBox With {.Text = "Skorowidz jako pierwsza strona", .AutoSize = True}
    Private ReadOnly _autoobrotSkorowidza As New CheckBox With {.Text = "Autoobrót skorowidza o 90°", .AutoSize = True}
    Private ReadOnly _ramka As New CheckBox With {.Text = "Cienka ramka wokół mapy", .AutoSize = True}
    Private ReadOnly _opisy As New CheckBox With {.Text = "Opisy arkuszy i źródła", .AutoSize = True}
    Private ReadOnly _podzialka As New CheckBox With {.Text = "Podziałka liniowa", .AutoSize = True}
    Private ReadOnly _marginesOprawy As New CheckBox With {.Text = "Margines na oprawę", .AutoSize = True}
    Private ReadOnly _marginesOprawyMm As New NumericUpDown With {.Minimum = 1, .Maximum = CDec(PlanAtlasu.MaksMarginesOprawyMm),
        .Value = CDec(PlanAtlasu.DomyslnyMarginesOprawyMm), .Width = 54, .Enabled = False}
    Private ReadOnly _pominPuste As New CheckBox With {.Text = "Pomiń puste arkusze", .AutoSize = True, .Checked = True}
    Private ReadOnly _wypelnijPuste As New CheckBox With {.Text = "Wypełnij puste obszary mapą", .AutoSize = True}
    Private ReadOnly _dopelnijBtn As New Button With {.Text = "Dopełnij…", .AutoSize = True, .Visible = False, .Height = 25}
    Private ReadOnly _otworzPoZapisie As New CheckBox With {.Text = "Otwórz PDF po zapisie", .AutoSize = True}
    Private ReadOnly _resetUstawien As New Button With {.Text = "↺ Resetuj ustawienia atlasu", .Width = 304, .Height = 28}
    Private ReadOnly _doSkorowidza As New Button With {.Text = "⏮ Skorowidz", .AutoSize = True, .Height = 28, .Enabled = False, .AccessibleName = "Przejdź do skorowidza"}
    Private ReadOnly _poprzednia As New Button With {.Text = "◀", .Width = 32, .Height = 28, .Enabled = False, .AccessibleName = "Poprzednia strona"}
    Private ReadOnly _strona As ComboBox = ListaSzeroka(180)
    Private ReadOnly _nastepna As New Button With {.Text = "▶", .Width = 32, .Height = 28, .Enabled = False, .AccessibleName = "Następna strona"}
    Private ReadOnly _powiekszenie100 As New CheckBox With {.Text = "100%", .Appearance = Appearance.Button, .AutoSize = True, .Height = 28}
    Private ReadOnly _trybPrzesuwania As New CheckBox With {.Text = "✋ Przesuń mapę", .Appearance = Appearance.Button, .AutoSize = True, .Height = 28, .Enabled = False}
    Private ReadOnly _resetPrzesuniecia As New Button With {.Text = "↺ Wyśrodkuj", .AutoSize = True, .Height = 28, .Visible = False}
    Private ReadOnly _statusPodgladu As New Label With {.AutoSize = True, .ForeColor = StylOkien.TekstPomocniczy, .Margin = New Padding(8, 7, 4, 0)}
    Private ReadOnly _pasekInfoWmts As New Panel With {.Dock = DockStyle.Fill, .Height = 42, .Margin = Padding.Empty, .Visible = False,
                                                       .BackColor = StylOkien.OstrzezenieTlo, .Padding = New Padding(12, 5, 12, 5)}
    Private ReadOnly _lblInfoWmts As New Label With {.AutoEllipsis = True, .ForeColor = StylOkien.OstrzezenieTekst, .Dock = DockStyle.Fill}
    Private ReadOnly _pasekPracy As New Panel With {.Dock = DockStyle.Fill, .Visible = False, .BackColor = StylOkien.InfoTlo, .Padding = New Padding(12, 6, 12, 6), .AutoSize = True}
    Private ReadOnly _etykietaPracy As New Label With {.AutoSize = True, .ForeColor = StylOkien.TekstNaglowka, .Anchor = AnchorStyles.Left}
    Private ReadOnly _postepPracy As New ProgressBar With {.Width = 180, .Height = 16, .Anchor = AnchorStyles.Right, .MarqueeAnimationSpeed = 28}
    Private ReadOnly _anulujPraceBtn As New Button With {.Text = "Anuluj", .AutoSize = True, .Height = 26, .Anchor = AnchorStyles.Right}
    Private ReadOnly _panelObrazu As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .BackColor = StylOkien.TloObszaruPodgladu}
    Private ReadOnly _obraz As New PictureBox With {.Dock = DockStyle.Fill, .SizeMode = PictureBoxSizeMode.Zoom,
                                                   .BackColor = StylOkien.TloObszaruPodgladu, .Padding = New Padding(12)}
    Private ReadOnly _stopkaInfo As New Label With {.AutoSize = True, .ForeColor = StylOkien.TekstPomocniczy, .Anchor = AnchorStyles.Left}
    Private ReadOnly _zapisz As New Button With {.Text = "Zapisz PDF…", .AutoSize = True, .MinimumSize = New Size(132, 32), .Enabled = False}
    Private ReadOnly _zamknij As New Button With {.Text = "Zamknij", .AutoSize = True, .MinimumSize = New Size(88, 32)}
    Private ReadOnly _zrodlo As New Label With {.AutoSize = True, .MaximumSize = New Size(302, 0), .ForeColor = StylOkien.TekstPomocniczy,
                                               .Margin = New Padding(0, 6, 0, 4), .UseMnemonic = False}
    Private _uwagaFolderu As String = ""
    Private ReadOnly _stan As New Label With {.AutoSize = True, .MaximumSize = New Size(286, 0), .ForeColor = StylOkien.TekstGlowny}
    Private ReadOnly _opcje As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown,
        .WrapContents = False, .AutoScroll = True, .BackColor = StylOkien.TloPanelu, .Padding = New Padding(14, 10, 12, 12)}
    Private ReadOnly _timer As New System.Windows.Forms.Timer With {.Interval = 220}
    Private ReadOnly _tytulTimer As New System.Windows.Forms.Timer With {.Interval = 300}
    Private ReadOnly _toolTip As New ToolTip()
    Private ReadOnly _folderStartowy As String
    Private ReadOnly _wstepneWarstwy As List(Of WarstwaAtlasu)
    Private ReadOnly _poczatkowyPlikTrasy As String
    Private _oczekujaceZadanie As ZadaniePobierania
    Private _podkladPodgladu As Bitmap
    Private _pobieraniePodkladu As Task
    Private _zasiegPodkladu As Zasieg
    Private _ukladPodkladu As UkladWspolrzednych
    Private _ctsPodklad As CancellationTokenSource
    Private ReadOnly _uzupelnieniaSesji As New Dictionary(Of String, ZrodloSegmentow)(StringComparer.OrdinalIgnoreCase)
    Private _sesja As SesjaEksportu
    Private _trasaSesji As Korytarz
    Private _slad As Korytarz
    Private _nazwaSladu As String = ""
    Private _plan As PlanAtlasu
    Private _zadanie As ZadanieEksportu
    Private _uklad As UkladWspolrzednych
    Private _trasa As List(Of List(Of PunktXY))
    Private _cts As CancellationTokenSource
    Private _trwaZapis As Boolean
    Private _zamknijPoAnulowaniu As Boolean
    Private _renderowanie As Task(Of Bitmap)
    Private _zmianaListy As Boolean
    Private _aktualizujeKontrolki As Boolean
    Private _krokSiatkiCzyGeo As Boolean
    Private _wersja As Integer
    Private _przesuniecieMapyX As Double
    Private _przesuniecieMapyY As Double
    Private _spacjaPrzesuwa As Boolean
    Private _przeciagaMape As Boolean
    Private _pomijaKlikPoPrzeciaganiu As Boolean
    Private _startPrzeciagania As Point
    Private _biezacePrzesunieciePx As Point
    Private _liczbaBrakujacychUzupelnienia As Integer

    Private ReadOnly _fontNaglowka As New Font(Font, FontStyle.Bold)

    Public Sub New(folder As String, Optional wstepneWarstwy As List(Of WarstwaAtlasu) = Nothing, Optional plikTrasy As String = "",
                   Optional oczekujaceZadanie As ZadaniePobierania = Nothing, Optional wstepneHeksy As NakladkaHeksagonalna = Nothing,
                   Optional wstepnaSiatkaKm As ParametrySiatkiKilometrowej = Nothing,
                   Optional wstepneWektory As ZestawNakladekWektorowych = Nothing)
        _folderStartowy = folder
        _wstepneWarstwy = wstepneWarstwy
        _poczatkowyPlikTrasy = If(plikTrasy, "")
        _oczekujaceZadanie = oczekujaceZadanie
        _wstepneHeksy = wstepneHeksy
        _wstepnaSiatkaKm = wstepnaSiatkaKm
        If wstepneWektory IsNot Nothing Then _nakladkiWektorowe = wstepneWektory
        Text = "Atlas PDF"
        KeyPreview = True
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(1120, 730)
        MinimumSize = New Size(820, 560)

        Dim przyciskiZrodla As New TableLayoutPanel With {.ColumnCount = 2, .RowCount = 2, .Width = 304, .Height = 60, .AutoSize = False, .Margin = Padding.Empty}
        przyciskiZrodla.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        przyciskiZrodla.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        przyciskiZrodla.RowStyles.Add(New RowStyle(SizeType.Percent, 50))
        przyciskiZrodla.RowStyles.Add(New RowStyle(SizeType.Percent, 50))
        For Each btn In {_sesjaBtn, _gpxBtn, _obszarBtn, _trasaSesjiBtn}
            btn.Dock = DockStyle.Fill
            btn.Margin = Padding.Empty
        Next
        _sesjaBtn.Margin = New Padding(0, 0, 3, 2)
        _gpxBtn.Margin = New Padding(3, 0, 0, 2)
        _obszarBtn.Margin = New Padding(0, 2, 3, 0)
        _trasaSesjiBtn.Margin = New Padding(3, 2, 0, 0)
        przyciskiZrodla.Controls.Add(_sesjaBtn, 0, 0)
        przyciskiZrodla.Controls.Add(_gpxBtn, 1, 0)
        przyciskiZrodla.Controls.Add(_obszarBtn, 0, 1)
        przyciskiZrodla.Controls.Add(_trasaSesjiBtn, 1, 1)
        _warstwy.Margin = New Padding(0, 2, 0, 2)
        _wektoryBtn.Margin = New Padding(0, 2, 0, 2)
        AktualizujPrzyciskWektorow()

        Naglowek("Źródło mapy", pierwszy:=True)
        _opcje.Controls.AddRange({przyciskiZrodla, _zrodlo, _warstwy, _wektoryBtn})

        Naglowek("Papier, skala i jakość")
        _format.DropDownWidth = 210
        _skala.Items.Add("Automatyczna")
        For Each skala In PlanAtlasu.Skale
            _skala.Items.Add($"1:{skala:N0}")
        Next
        _skala.Items.Add("Własna…")
        _skala.SelectedIndex = 0
        _siatka.DropDownWidth = 210
        _krokSiatki.DropDownWidth = 192

        _aktualizujeKontrolki = True
        Try
            _format.SelectedIndex = Math.Max(0, Math.Min(5, Ustawienia.AtlasFormat))
            _szerPapieruMm.Value = Math.Max(50, Math.Min(2000, Ustawienia.AtlasPapierSzerMm))
            _wysPapieruMm.Value = Math.Max(50, Math.Min(2000, Ustawienia.AtlasPapierWysMm))
            _orientacja.SelectedIndex = Math.Max(0, Math.Min(2, Ustawienia.AtlasOrientacja))
            _dpi.SelectedIndex = If(Ustawienia.AtlasDpi >= 300, 1, 0)
            _formatZapisu.SelectedIndex = Math.Max(0, Math.Min(2, Ustawienia.AtlasFormatZapisu))
            _skorowidz.Checked = Ustawienia.AtlasSkorowidz
            _autoobrotSkorowidza.Checked = Ustawienia.AtlasAutoobrotSkorowidza
            _ramka.Checked = Ustawienia.AtlasRamka
            _opisy.Checked = Ustawienia.AtlasOpisy
            _podzialka.Checked = Ustawienia.AtlasPodzialka
            _zakladka.Checked = Ustawienia.AtlasZakladka
            _procentZakladki.Value = Math.Max(1, Math.Min(PlanAtlasu.MaksZakladkaProcent, Ustawienia.AtlasZakladkaProcent))
            _procentZakladki.Enabled = _zakladka.Checked
            _marginesOprawy.Checked = Ustawienia.AtlasMarginesOprawy
            _marginesOprawyMm.Value = Math.Clamp(Ustawienia.AtlasMarginesOprawyMm, CInt(_marginesOprawyMm.Minimum), CInt(_marginesOprawyMm.Maximum))
            _marginesOprawyMm.Enabled = _marginesOprawy.Checked
            _pominPuste.Checked = Ustawienia.AtlasPominPuste
            _wypelnijPuste.Checked = Ustawienia.AtlasWypelnijPuste
            _siatka.SelectedIndex = Math.Max(0, Math.Min(_siatka.Items.Count - 1, Ustawienia.AtlasUkladSiatki))
            OdswiezListeKrokowSiatki(CzyWybranaSiatkaGeo())
            _formaSiatki.SelectedIndex = Math.Max(0, Math.Min(1, Ustawienia.AtlasFormaSiatki))
            _formaSiatki.Enabled = _siatka.SelectedIndex > 0
            _krokSiatki.SelectedIndex = Math.Max(0, Math.Min(_krokSiatki.Items.Count - 1, Ustawienia.AtlasKrokSiatki))
            _krokSiatki.Enabled = _siatka.SelectedIndex > 0
            _trybSiatkiKm.SelectedIndex = Math.Clamp(Ustawienia.AtlasTrybSiatki, 0, _trybSiatkiKm.Items.Count - 1)
            _trybSiatkiKm.Enabled = _siatka.SelectedIndex > 0 AndAlso _formaSiatki.SelectedIndex = 1
            _btnWygladSiatkiKm.Enabled = _siatka.SelectedIndex > 0
            _otworzPoZapisie.Checked = Ustawienia.AtlasOtworzPoZapisie
            AktualizujEtykietyZapisu()
        Finally
            _aktualizujeKontrolki = False
        End Try

        Dim tabela = UtworzTabelePol()
        Pole(tabela, "Papier", _format)
        _wierszWymiaruPapieru = New TableLayoutPanel With {.ColumnCount = 3, .AutoSize = True, .Margin = New Padding(0, 2, 0, 2)}
        _szerPapieruMm.Margin = Padding.Empty
        _wysPapieruMm.Margin = Padding.Empty
        Dim znakRazy As New Label With {.Text = "×", .AutoSize = True, .Anchor = AnchorStyles.None, .Margin = New Padding(6, 0, 6, 0)}
        _wierszWymiaruPapieru.Controls.Add(_szerPapieruMm, 0, 0)
        _wierszWymiaruPapieru.Controls.Add(znakRazy, 1, 0)
        _wierszWymiaruPapieru.Controls.Add(_wysPapieruMm, 2, 0)
        _lblWymiarPapieru = Pole(tabela, "Wymiar [mm]", _wierszWymiaruPapieru)
        AktualizujWidocznoscWymiaruPapieru()
        Pole(tabela, "Orientacja", _orientacja)
        Pole(tabela, "Skala", _skala)
        _lblMianownik = Pole(tabela, "Mianownik 1:", _mianownik)
        Pole(tabela, "Jakość", _dpi)
        Pole(tabela, "Format", _formatZapisu)
        _mianownik.Enabled = False
        _mianownik.Visible = False
        _lblMianownik.Visible = False
        _opcje.Controls.Add(tabela)

        Naglowek("Siatki na mapie")
        Dim siatki = UtworzTabelePol()
        Pole(siatki, "Siatka kilometrowa", _siatka)
        Pole(siatki, "Rysowanie", _formaSiatki)
        Pole(siatki, "Krok siatki", _krokSiatki)
        Pole(siatki, "Mieszanie linii km", _trybSiatkiKm)
        Pole(siatki, "Styl siatki km", _btnWygladSiatkiKm)
        AddHandler _btnWygladSiatkiKm.Click, AddressOf KonfigurujWygladSiatkiKm
        Pole(siatki, "Siatka heksagonalna", _heksy).MaximumSize = New Size(104, 0)
        AddHandler _heksy.UstawieniaKlik, Sub()
                                             If _plan IsNot Nothing AndAlso _cts Is Nothing Then
                                                 _heksy.Konfiguruj(Me, _zadanie, AddressOf KopiaPodkladuHeksow, _uklad)
                                             End If
                                         End Sub
        AddHandler _heksy.Zmieniono, Sub()
                                        If Not _aktualizujeKontrolki AndAlso _plan IsNot Nothing AndAlso _cts Is Nothing Then Zaplanuj()
                                    End Sub
        _opcje.Controls.Add(siatki)

        Naglowek("Dodatki do wydruku")
        Dim wierszTytul = UtworzTabelePol()
        Pole(wierszTytul, "Tytuł atlasu", _tytul)
        Pole(wierszTytul, "Zakres arkuszy", _zakresArkuszy)
        _opcje.Controls.Add(wierszTytul)

        For Each chk In {_skorowidz, _autoobrotSkorowidza, _ramka, _opisy, _podzialka, _pominPuste, _otworzPoZapisie}
            chk.Margin = New Padding(0, 3, 0, 3)
        Next
        Dim wierszOprawy = WierszOpcji(_marginesOprawy, _marginesOprawyMm, New Label With {.Text = "mm", .AutoSize = True})
        Dim wierszWypelniania = WierszOpcji(_wypelnijPuste, _dopelnijBtn)
        Dim wierszZakladki = WierszOpcji(_zakladka, _procentZakladki, New Label With {.Text = "%", .AutoSize = True})
        _opcje.Controls.AddRange({_skorowidz, _autoobrotSkorowidza, _ramka, _opisy, _podzialka, wierszOprawy, _pominPuste, wierszWypelniania, wierszZakladki})
        _opcje.Controls.Add(_otworzPoZapisie)

        Dim kartaStanu As New Panel With {.Width = 304, .AutoSize = True, .BackColor = StylOkien.TloNaglowka,
                                          .Padding = New Padding(9, 7, 9, 7), .Margin = New Padding(0, 8, 0, 6)}
        kartaStanu.Controls.Add(_stan)
        _stan.Dock = DockStyle.Fill
        _opcje.Controls.Add(kartaStanu)
        _resetUstawien.Margin = New Padding(0, 2, 0, 4)
        _opcje.Controls.Add(_resetUstawien)

        _toolTip.SetToolTip(_zakladka, "Powiększa część wspólną sąsiednich arkuszy. Dla trasy na zakrętach utrzymywana jest co najmniej 10% zakładka.")
        _toolTip.SetToolTip(_procentZakladki, "Szerokość zakładki w procentach rozmiaru arkusza (1–50%).")
        _toolTip.SetToolTip(_powiekszenie100, "Przełącza podgląd między dopasowaniem do okna a skalą 1:1 (100%).")
        _toolTip.SetToolTip(_trybPrzesuwania, "Przesuwa mapę podkładową pod siatką arkuszy na skorowidzu (można też przytrzymać Spację i przeciągnąć myszą).")
        _toolTip.SetToolTip(_resetPrzesuniecia, "Przywraca wyśrodkowanie mapy względem siatki arkuszy.")
        _toolTip.SetToolTip(_ramka, "Otacza mapę na każdym arkuszu cienką, czystą ramką bez opisów współrzędnych.")
        _toolTip.SetToolTip(_marginesOprawy, "Dodaje lewy margines (1–50 mm) na bindowanie lub wpięcie w segregator.")
        _toolTip.SetToolTip(_marginesOprawyMm, "Szerokość lewego marginesu na oprawę w milimetrach (1–50 mm).")
        _toolTip.SetToolTip(_pominPuste, "Pomija narożne arkusze bez pobranych segmentów (przydatne przy trasach i poligonach).")
        _toolTip.SetToolTip(_wypelnijPuste, "Dociąga z serwera brakujące fragmenty mapy wokół zaznaczenia i poza korytarzem trasy, aby na arkuszach nie zostawały białe pola.")
        _toolTip.SetToolTip(_dopelnijBtn, "Pobiera brakujące fragmenty mapy z serwera do podglądu i zapisu.")
        _toolTip.SetToolTip(_resetUstawien, "Przywraca domyślne ustawienia atlasu i wyśrodkowanie mapy.")
        _toolTip.SetToolTip(_doSkorowidza, "Wraca na początek atlasu (do podglądu skorowidza).")
        _toolTip.SetToolTip(_zakresArkuszy, "Zostaw puste dla całego atlasu albo wpisz wybrane numery, np. 1, 3-5.")
        _toolTip.SetToolTip(_autoobrotSkorowidza, "Automatycznie obraca treść skorowidza o 90°, gdy lepiej wypełnia kartkę (np. dla dwóch poziomych arkuszy).")

        Dim ukladOkna As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 3, .RowCount = 1, .Margin = Padding.Empty}
        ukladOkna.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 352))
        ukladOkna.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 1))
        ukladOkna.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        ukladOkna.Controls.Add(_opcje, 0, 0)
        ukladOkna.Controls.Add(New Panel With {.Dock = DockStyle.Fill, .BackColor = StylOkien.LiniaSeparatora}, 1, 0)

        Dim prawaStrona As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 6, .Margin = Padding.Empty}
        prawaStrona.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        prawaStrona.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        prawaStrona.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        prawaStrona.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        prawaStrona.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        prawaStrona.RowStyles.Add(New RowStyle(SizeType.Absolute, 1))
        prawaStrona.RowStyles.Add(New RowStyle(SizeType.AutoSize))

        Dim pasekPodgladuPanel As New Panel With {.Dock = DockStyle.Fill, .AutoSize = True, .BackColor = Color.White, .Padding = New Padding(10, 6, 10, 6)}
        Dim nawigacja = Pasek(_doSkorowidza, _poprzednia, _strona, _nastepna,
                              New Panel With {.Width = 10, .Height = 1},
                              _powiekszenie100, _trybPrzesuwania, _resetPrzesuniecia, _statusPodgladu)
        nawigacja.WrapContents = True
        nawigacja.Dock = DockStyle.Fill
        pasekPodgladuPanel.Controls.Add(nawigacja)
        pasekPodgladuPanel.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = StylOkien.LiniaSeparatora})
        prawaStrona.Controls.Add(pasekPodgladuPanel, 0, 0)

        _pasekInfoWmts.Controls.Add(_lblInfoWmts)
        _pasekInfoWmts.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = StylOkien.LiniaSeparatora})
        prawaStrona.Controls.Add(_pasekInfoWmts, 0, 1)

        Dim tabelaPracy As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 3, .AutoSize = True}
        tabelaPracy.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        tabelaPracy.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        tabelaPracy.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        tabelaPracy.Controls.Add(_etykietaPracy, 0, 0)
        tabelaPracy.Controls.Add(_postepPracy, 1, 0)
        _anulujPraceBtn.Margin = New Padding(8, 0, 0, 0)
        tabelaPracy.Controls.Add(_anulujPraceBtn, 2, 0)
        _pasekPracy.Controls.Add(tabelaPracy)
        _pasekPracy.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = StylOkien.LiniaSeparatora})
        prawaStrona.Controls.Add(_pasekPracy, 0, 2)

        _panelObrazu.Controls.Add(_obraz)
        prawaStrona.Controls.Add(_panelObrazu, 0, 3)
        prawaStrona.Controls.Add(New Panel With {.Dock = DockStyle.Fill, .BackColor = StylOkien.LiniaSeparatora}, 0, 4)

        Dim btnPomoc As New Button With {.Name = "btnPomoc", .Text = "Pomoc", .AutoSize = True, .MinimumSize = New Size(78, 32), .UseVisualStyleBackColor = True, .Margin = New Padding(0, 0, 10, 0)}
        _toolTip.SetToolTip(btnPomoc, "Instrukcja obsługi atlasu PDF (F1)")
        AddHandler btnPomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.AtlasPdf)

        Dim stopka As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 3, .AutoSize = True, .BackColor = StylOkien.TloStopki, .Padding = New Padding(12, 8, 12, 8)}
        stopka.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        stopka.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        stopka.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        stopka.Controls.Add(btnPomoc, 0, 0)
        stopka.Controls.Add(_stopkaInfo, 1, 0)
        _zapisz.Margin = New Padding(0, 0, 8, 0)
        _zamknij.Margin = Padding.Empty
        _zamknij.UseVisualStyleBackColor = True
        stopka.Controls.Add(Pasek(_zapisz, _zamknij), 2, 0)
        StylOkien.StylDialogu(Me, _zapisz, pokazIkone:=True)
        prawaStrona.Controls.Add(stopka, 0, 5)

        ukladOkna.Controls.Add(prawaStrona, 2, 0)
        Controls.Add(ukladOkna)

        AddHandler _sesjaBtn.Click, AddressOf WybierzSesje
        AddHandler _gpxBtn.Click, AddressOf WybierzTrase
        AddHandler _obszarBtn.Click, Sub()
                                         _slad = Nothing
                                         _nazwaSladu = ""
                                         _przesuniecieMapyX = 0
                                         _przesuniecieMapyY = 0
                                         PokazZrodlo()
                                         Zaplanuj()
                                     End Sub
        AddHandler _trasaSesjiBtn.Click, Sub()
                                             If _trasaSesji Is Nothing Then Return
                                             _slad = _trasaSesji
                                             _nazwaSladu = If(_trasaSesji.Nazwa <> "", _trasaSesji.Nazwa, "Trasa sesji")
                                             _przesuniecieMapyX = 0
                                             _przesuniecieMapyY = 0
                                             PokazZrodlo()
                                             Zaplanuj()
                                         End Sub
        AddHandler _format.SelectedIndexChanged, Sub()
                                                     If _aktualizujeKontrolki Then Return
                                                     AktualizujWidocznoscWymiaruPapieru()
                                                     Zaplanuj()
                                                 End Sub
        For Each rozmiar In {_szerPapieruMm, _wysPapieruMm}
            AddHandler rozmiar.ValueChanged, Sub()
                                                 If Not _aktualizujeKontrolki AndAlso CzyPapierWlasny() Then Zaplanuj()
                                             End Sub
        Next
        For Each kontrolka In {_orientacja, _formaSiatki, _krokSiatki, _trybSiatkiKm}
            AddHandler kontrolka.SelectedIndexChanged, Sub()
                                                           If Not _aktualizujeKontrolki Then Zaplanuj()
                                                       End Sub
        Next
        AddHandler _skala.SelectedIndexChanged, Sub()
            If _aktualizujeKontrolki Then Return
            Dim wlasna = CzySkalaWlasna()
            _mianownik.Enabled = wlasna
            _mianownik.Visible = wlasna
            _lblMianownik.Visible = wlasna
            Zaplanuj()
        End Sub
        AddHandler _mianownik.ValueChanged, Sub()
                                               If Not _aktualizujeKontrolki AndAlso CzySkalaWlasna() Then Zaplanuj()
                                           End Sub
        AddHandler _dpi.SelectedIndexChanged, Sub()
                                                  If Not _aktualizujeKontrolki Then UstawStan()
                                              End Sub
        AddHandler _formatZapisu.SelectedIndexChanged, Sub()
                                                           If Not _aktualizujeKontrolki Then AktualizujEtykietyZapisu()
                                                       End Sub
        AddHandler _formaSiatki.SelectedIndexChanged,
            Sub() _trybSiatkiKm.Enabled = _siatka.SelectedIndex > 0 AndAlso _formaSiatki.SelectedIndex = 1
        AddHandler _siatka.SelectedIndexChanged, Sub()
                                                    If _aktualizujeKontrolki Then Return
                                                    Dim wlaczona = _siatka.SelectedIndex > 0
                                                    _aktualizujeKontrolki = True
                                                    Try
                                                        OdswiezListeKrokowSiatki(CzyWybranaSiatkaGeo())
                                                    Finally
                                                        _aktualizujeKontrolki = False
                                                    End Try
                                                    _formaSiatki.Enabled = wlaczona
                                                    _krokSiatki.Enabled = wlaczona
                                                    _trybSiatkiKm.Enabled = wlaczona AndAlso _formaSiatki.SelectedIndex = 1
                                                    _btnWygladSiatkiKm.Enabled = wlaczona
                                                    Zaplanuj()
                                                End Sub
        AddHandler _tytul.TextChanged, Sub()
                                           _tytulTimer.Stop()
                                           _tytulTimer.Start()
                                       End Sub
        AddHandler _tytulTimer.Tick, Sub()
                                         If _cts IsNot Nothing Then Return
                                         _tytulTimer.Stop()
                                         Zaplanuj()
                                     End Sub
        AddHandler _zakladka.CheckedChanged, Sub()
                                                 If _aktualizujeKontrolki Then Return
                                                 _procentZakladki.Enabled = _zakladka.Checked
                                                 Zaplanuj()
                                             End Sub
        AddHandler _procentZakladki.ValueChanged, Sub()
                                                      If Not _aktualizujeKontrolki Then Zaplanuj()
                                                  End Sub
        AddHandler _warstwy.Click, AddressOf EdytujWarstwy
        AddHandler _wektoryBtn.Click, AddressOf EdytujNakladkiWektorowe
        AddHandler _ramka.CheckedChanged, Sub()
                                              If Not _aktualizujeKontrolki Then Zaplanuj()
                                          End Sub
        AddHandler _opisy.CheckedChanged, Sub()
                                              If Not _aktualizujeKontrolki Then Zaplanuj()
                                          End Sub
        AddHandler _podzialka.CheckedChanged, Sub()
                                                  If Not _aktualizujeKontrolki Then Zaplanuj()
                                              End Sub
        AddHandler _marginesOprawy.CheckedChanged, Sub()
                                                       If _aktualizujeKontrolki Then Return
                                                       _marginesOprawyMm.Enabled = _marginesOprawy.Checked
                                                       Zaplanuj()
                                                   End Sub
        AddHandler _marginesOprawyMm.ValueChanged, Sub()
                                                         If Not _aktualizujeKontrolki AndAlso _marginesOprawy.Checked Then Zaplanuj()
                                                     End Sub
        AddHandler _pominPuste.CheckedChanged, Sub()
                                                   If Not _aktualizujeKontrolki Then Zaplanuj()
                                               End Sub
        AddHandler _wypelnijPuste.CheckedChanged, Async Sub()
                                                      If _aktualizujeKontrolki Then Return
                                                      If Not _wypelnijPuste.Checked AndAlso _cts IsNot Nothing AndAlso Not _trwaZapis Then
                                                          _cts.Cancel()
                                                      End If
                                                      Zaplanuj()
                                                      If _wypelnijPuste.Checked AndAlso _liczbaBrakujacychUzupelnienia > 0 AndAlso
                                                         Not Form1.TrybTestowyBezSieci Then
                                                          Await UzupelnijBrakujaceAsync(Nothing, True)
                                                      End If
                                                  End Sub
        AddHandler _dopelnijBtn.Click, Async Sub()
                                           Await UzupelnijBrakujaceAsync(Nothing, True)
                                       End Sub
        AddHandler _anulujPraceBtn.Click, Sub() _cts?.Cancel()
        AddHandler _resetUstawien.Click, Sub() ResetujUstawienia()
        AddHandler _autoobrotSkorowidza.CheckedChanged, Sub()
                                                            If Not _aktualizujeKontrolki Then Zaplanuj()
                                                        End Sub
        AddHandler _skorowidz.CheckedChanged, Sub()
                                                  If _aktualizujeKontrolki Then Return
                                                  If _strona.Items.Count > 0 Then
                                                      _zmianaListy = True
                                                      _strona.Items(0) = NazwaSkorowidza()
                                                      _zmianaListy = False
                                                      If _skorowidz.Checked AndAlso _strona.SelectedIndex <> 0 Then
                                                          _strona.SelectedIndex = 0
                                                      ElseIf Not _skorowidz.Checked AndAlso _strona.SelectedIndex = 0 AndAlso _strona.Items.Count > 1 Then
                                                          _strona.SelectedIndex = 1
                                                      End If
                                                  End If
                                                  UstawStan()
                                              End Sub
        AddHandler _doSkorowidza.Click, Sub()
                                            If _strona.Items.Count > 0 Then _strona.SelectedIndex = 0
                                        End Sub
        AddHandler _poprzednia.Click, Sub()
                                          If _strona.SelectedIndex > 0 Then _strona.SelectedIndex -= 1
                                      End Sub
        AddHandler _nastepna.Click, Sub()
                                        If _strona.SelectedIndex < _strona.Items.Count - 1 Then _strona.SelectedIndex += 1
                                    End Sub
        AddHandler _powiekszenie100.CheckedChanged, Sub() ZmienPowiekszeniePodgladu()
        AddHandler _trybPrzesuwania.CheckedChanged, Sub() AktualizujKursorObrazu()
        AddHandler _resetPrzesuniecia.Click, Sub()
                                                 If _cts IsNot Nothing Then Return
                                                 _przesuniecieMapyX = 0
                                                 _przesuniecieMapyY = 0
                                                 Zaplanuj()
                                             End Sub
        AddHandler _obraz.MouseDown, Sub(s, e)
                                         If _cts IsNot Nothing OrElse e.Button <> MouseButtons.Left OrElse
                                            Not CzyTrybLapki() OrElse _obraz.Image Is Nothing Then Return
                                         _przeciagaMape = True
                                         _pomijaKlikPoPrzeciaganiu = False
                                         _startPrzeciagania = e.Location
                                         _biezacePrzesunieciePx = Point.Empty
                                         _obraz.Cursor = Cursors.SizeAll
                                     End Sub
        AddHandler _obraz.MouseMove, Sub(s, e)
                                         If _przeciagaMape Then
                                             _biezacePrzesunieciePx = New Point(e.X - _startPrzeciagania.X, e.Y - _startPrzeciagania.Y)
                                             _obraz.Invalidate()
                                             Return
                                         End If
                                         AktualizujKursorObrazu(e.Location)
                                     End Sub
        AddHandler _obraz.MouseUp, Sub(s, e)
                                       If Not _przeciagaMape OrElse e.Button <> MouseButtons.Left Then Return
                                       _przeciagaMape = False
                                       Dim dx = e.X - _startPrzeciagania.X, dy = e.Y - _startPrzeciagania.Y
                                       _biezacePrzesunieciePx = Point.Empty
                                       AktualizujKursorObrazu(e.Location)
                                       If _cts IsNot Nothing OrElse (Math.Abs(dx) < 3 AndAlso Math.Abs(dy) < 3) Then
                                           _obraz.Invalidate()
                                           Return
                                       End If
                                       _pomijaKlikPoPrzeciaganiu = True
                                       Dim t = TransformacjaObrazu()
                                       If _plan IsNot Nothing AndAlso _obraz.Image IsNot Nothing AndAlso t.Skala > 0 Then
                                           Dim d = AtlasPdf.PrzeliczPrzesuniecieSkorowidza(_plan, _obraz.Image.Size, dx / t.Skala, dy / t.Skala)
                                           _przesuniecieMapyX += d.DeltaX
                                           _przesuniecieMapyY += d.DeltaY
                                           Zaplanuj()
                                       Else
                                           _obraz.Invalidate()
                                       End If
                                   End Sub
        AddHandler _obraz.Paint, Sub(s, e)
                                     If Not _przeciagaMape OrElse _obraz.Image Is Nothing OrElse _plan Is Nothing Then Return
                                     Dim t = TransformacjaObrazu()
                                     If t.Skala <= 0 Then Return
                                     Dim sk = AtlasPdf.ObrysySkorowidzaNaObrazie(_plan, _obraz.Image.Size)
                                     If sk.Obrysy.Count = 0 Then Return
                                     Dim mapaKontrolki As New RectangleF(t.X0 + sk.Mapa.Left * t.Skala, t.Y0 + sk.Mapa.Top * t.Skala,
                                                                         sk.Mapa.Width * t.Skala, sk.Mapa.Height * t.Skala)
                                     e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                                     Dim stan = e.Graphics.Save()
                                     e.Graphics.SetClip(mapaKontrolki)
                                     e.Graphics.FillRectangle(Brushes.WhiteSmoke, mapaKontrolki)
                                     e.Graphics.DrawImage(_obraz.Image,
                                                          New RectangleF(t.X0 + _biezacePrzesunieciePx.X, t.Y0 + _biezacePrzesunieciePx.Y,
                                                                         _obraz.Image.Width * t.Skala, _obraz.Image.Height * t.Skala))
                                     Using halo As New Pen(Color.FromArgb(220, Color.White), 3.0F) With {.LineJoin = Drawing2D.LineJoin.Round},
                                           siatka As New Pen(Color.FromArgb(240, 20, 95, 190), 1.8F) With {.LineJoin = Drawing2D.LineJoin.Round}
                                         For Each wielokat In sk.Obrysy
                                             Dim pts = wielokat.Select(Function(pt) New PointF(t.X0 + pt.X * t.Skala, t.Y0 + pt.Y * t.Skala)).ToArray()
                                             e.Graphics.DrawPolygon(halo, pts)
                                             e.Graphics.DrawPolygon(siatka, pts)
                                         Next
                                     End Using
                                     e.Graphics.Restore(stan)
                                 End Sub
        AddHandler _obraz.MouseClick, Sub(s, e)
                                          If _pomijaKlikPoPrzeciaganiu Then
                                              _pomijaKlikPoPrzeciaganiu = False
                                              Return
                                          End If
                                          If CzyTrybLapki() Then Return
                                          Dim nr = ArkuszPodKursorem(e.Location)
                                          If nr > 0 AndAlso nr < _strona.Items.Count Then _strona.SelectedIndex = nr
                                      End Sub
        AddHandler _strona.SelectedIndexChanged, Sub()
            If _zmianaListy Then Return
            AktualizujNawigacjeStron()
            KolejkujPodglad()
        End Sub
        AddHandler _timer.Tick, AddressOf OdswiezPodglad
        AddHandler _zapisz.Click, AddressOf ZapiszAtlas
        AddHandler _zamknij.Click, Sub()
                                      If _cts Is Nothing Then
                                          Close()
                                      ElseIf PotwierdzPrzerwanieZapisu() Then
                                          _cts?.Cancel()
                                      End If
                                  End Sub
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.AtlasPdf)
                                End If
                            End Sub
        CancelButton = _zamknij
        SuspendLayout()
        AutoScaleDimensions = New SizeF(96.0!, 96.0!)
        AutoScaleMode = AutoScaleMode.Dpi
        ResumeLayout(True)
    End Sub

    Friend Function UstawieniaHeksow(folder As String) As NakladkaHeksagonalna
        Return _heksy.UstawieniaDlaFolderu(folder)
    End Function

    Friend Function UstawieniaSiatkiKm(folder As String) As ParametrySiatkiKilometrowej
        If Not String.Equals(_sesja?.Folder, folder, StringComparison.OrdinalIgnoreCase) Then Return Nothing
        If _siatka.SelectedIndex <= 0 Then Return Nothing
        Dim czyGeo = CzyWybranaSiatkaGeo()
        Dim krokReczny = If(Not czyGeo AndAlso _krokSiatki.SelectedIndex > 0, PlanAtlasu.KrokiSiatki(_krokSiatki.SelectedIndex - 1), 0)
        Dim krokSekReczny = If(czyGeo AndAlso _krokSiatki.SelectedIndex > 0, SiatkaKilometrowa.KrokiSekundy(_krokSiatki.SelectedIndex - 1), 0)
        Return ZbudujParametrySiatkiKm(krokReczny, krokSekReczny)
    End Function

    Private Function CzyWybranaSiatkaGeo() As Boolean
        Return _siatka.SelectedIndex = 11
    End Function

    Private Sub OdswiezListeKrokowSiatki(czyGeo As Boolean)
        If _krokSiatkiCzyGeo = czyGeo AndAlso _krokSiatki.Items.Count > 1 Then Return
        _krokSiatkiCzyGeo = czyGeo
        _krokSiatki.Items.Clear()
        _krokSiatki.Items.Add("Automatyczny")
        If czyGeo Then
            For Each s In SiatkaKilometrowa.KrokiSekundy
                _krokSiatki.Items.Add(SiatkaKilometrowa.FormatujKrokKatowy(s))
            Next
        Else
            For Each k In PlanAtlasu.KrokiSiatki
                _krokSiatki.Items.Add(FormatujKrok(k))
            Next
        End If
        _krokSiatki.SelectedIndex = 0
    End Sub

    Private Function AktualnyKodUkladuSiatki() As Integer
        Select Case _siatka.SelectedIndex
            Case 1 : Return 2180
            Case 2 : Return SiatkaKilometrowa.KodPl2000Auto
            Case 3 : Return 2176
            Case 4 : Return 2177
            Case 5 : Return 2178
            Case 6 : Return 2179
            Case 7 : Return SiatkaKilometrowa.KodUtmAuto
            Case 8 : Return 32633
            Case 9 : Return 32634
            Case 10 : Return 32635
            Case 11 : Return SiatkaKilometrowa.KodWgs84
            Case Else : Return 0
        End Select
    End Function

    Private Shared Function IndeksDlaKoduSiatki(kod As Integer) As Integer
        Select Case kod
            Case 2180 : Return 1
            Case SiatkaKilometrowa.KodPl2000Auto : Return 2
            Case 2176 : Return 3
            Case 2177 : Return 4
            Case 2178 : Return 5
            Case 2179 : Return 6
            Case SiatkaKilometrowa.KodUtmAuto : Return 7
            Case 32633 : Return 8
            Case 32634 : Return 9
            Case 32635 : Return 10
            Case SiatkaKilometrowa.KodWgs84 : Return 11
            Case Else : Return 1
        End Select
    End Function

    Private Function ZbudujParametrySiatkiKm(krokReczny As Integer, Optional krokSekReczny As Integer = 0) As ParametrySiatkiKilometrowej
        Dim p = _stylSiatkiKm.Kopia()
        Dim kod = AktualnyKodUkladuSiatki()
        If kod > 0 Then p.UkladSiatki = CType(kod, UkladSiatkiWydruku)
        p.KrokMetry = If(kod = SiatkaKilometrowa.KodWgs84, 0, krokReczny)
        p.KrokSekundy = If(kod = SiatkaKilometrowa.KodWgs84, krokSekReczny, 0)
        p.TylkoRamka = (_formaSiatki.SelectedIndex = 0)
        p.BialyMarginesMm = 0
        p.StopkaRedakcyjna = False
        p.TrybMieszania = CType(Math.Max(0, _trybSiatkiKm.SelectedIndex), TrybMieszania)
        Return p
    End Function

    Private Sub ZastosujSiatkeKm(parametry As ParametrySiatkiKilometrowej, tylkoStyl As Boolean)
        If parametry Is Nothing Then Return
        _stylSiatkiKm = parametry.Kopia()
        If tylkoStyl Then Return
        _aktualizujeKontrolki = True
        Try
            _siatka.SelectedIndex = IndeksDlaKoduSiatki(CInt(parametry.UkladSiatki))
            Dim czyGeo = (parametry.UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna)
            OdswiezListeKrokowSiatki(czyGeo)
            _formaSiatki.SelectedIndex = If(parametry.TylkoRamka, 0, 1)
            Dim idxKroku = If(czyGeo,
                              SiatkaKilometrowa.KrokiSekundy.ToList().IndexOf(parametry.KrokSekundy),
                              PlanAtlasu.KrokiSiatki.ToList().IndexOf(parametry.KrokMetry))
            _krokSiatki.SelectedIndex = If(idxKroku >= 0, idxKroku + 1, 0)
            _trybSiatkiKm.SelectedIndex = Math.Clamp(CInt(parametry.TrybMieszania), 0, _trybSiatkiKm.Items.Count - 1)
            Dim wlaczona = _siatka.SelectedIndex > 0
            _formaSiatki.Enabled = wlaczona
            _krokSiatki.Enabled = wlaczona
            _trybSiatkiKm.Enabled = wlaczona AndAlso _formaSiatki.SelectedIndex = 1
            _btnWygladSiatkiKm.Enabled = wlaczona
        Finally
            _aktualizujeKontrolki = False
        End Try
    End Sub

    Private Sub KonfigurujWygladSiatkiKm(sender As Object, e As EventArgs)
        If _sesja Is Nothing OrElse _uklad Is Nothing OrElse _plan Is Nothing OrElse _cts IsNot Nothing Then Return
        Dim czyGeo = CzyWybranaSiatkaGeo()
        Dim krokReczny = If(Not czyGeo AndAlso _krokSiatki.SelectedIndex > 0, PlanAtlasu.KrokiSiatki(_krokSiatki.SelectedIndex - 1), 0)
        Dim krokSekReczny = If(czyGeo AndAlso _krokSiatki.SelectedIndex > 0, SiatkaKilometrowa.KrokiSekundy(_krokSiatki.SelectedIndex - 1), 0)
        Dim aktualna = ZbudujParametrySiatkiKm(krokReczny, krokSekReczny)
        Dim obszar = _plan.ObwiedniaArkuszy()
        If Not obszar.Poprawny Then obszar = _sesja.Siatka.Obszar
        Dim kopiaPodkladu = KopiujBitmape(_podkladPodgladu)
        Dim podklad As (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)? =
            If(kopiaPodkladu IsNot Nothing, (kopiaPodkladu, _zasiegPodkladu, _ukladPodkladu),
               CType(Nothing, (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?))
        Using obrazPodkladu = kopiaPodkladu,
              okno As New FormSiatkaKilometrowa(_uklad, obszar, aktualna, True, podklad, _zadanie,
                                                wlaczenieWArkuszu:=Nothing, trybOkna:=TrybOknaSiatkiKm.Atlas)
            If okno.ShowDialog(Me) <> DialogResult.OK Then Return
            ZastosujSiatkeKm(okno.Wynik, tylkoStyl:=False)
            Try
                FormSiatkaKilometrowa.ZapiszWSesji(_sesja.Folder, _stylSiatkiKm)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                MessageBox.Show(Me, "Styl siatki będzie użyty w bieżącym atlasie. Nie udało się zapamiętać ustawień w folderze sesji." &
                                vbCrLf & OpisBledu.Z(ex), "Siatka kilometrowa", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
            Zaplanuj()
        End Using
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Dim ekran = Screen.FromControl(Me).WorkingArea
        MinimumSize = New Size(Math.Min(MinimumSize.Width, ekran.Width), Math.Min(MinimumSize.Height, ekran.Height))
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        If _wstepneWarstwy IsNot Nothing AndAlso _wstepneWarstwy.Count > 0 Then
            _kompozycja = _wstepneWarstwy.Select(Function(w) w.Kopia()).ToList()
            _sesja = _kompozycja(0).Sesja
            _heksy.UstawSesje(_sesja)
            _heksy.Przejmij(_wstepneHeksy, True)
            If _wstepnaSiatkaKm IsNot Nothing Then
                ZastosujSiatkeKm(_wstepnaSiatkaKm, tylkoStyl:=False)
            Else
                Dim zSesjiKm = FormSiatkaKilometrowa.OdczytajZSesji(_sesja.Folder, _sesja.Uklad)
                If zSesjiKm IsNot Nothing Then ZastosujSiatkeKm(zSesjiKm, tylkoStyl:=True)
            End If
            _warstwy.Text = $"Warstwy i korekta ({_kompozycja.Count})…"
            _warstwy.Enabled = True
            UstawTraseSesji()
            If _poczatkowyPlikTrasy <> "" Then
                WczytajPlikTrasy(_poczatkowyPlikTrasy, zaplanujPo:=False)
            ElseIf _trasaSesji IsNot Nothing Then
                _slad = _trasaSesji
                _nazwaSladu = If(_trasaSesji.Nazwa <> "", _trasaSesji.Nazwa, "Trasa sesji")
            End If
            PokazZrodlo()
            Zaplanuj()
            If _oczekujaceZadanie IsNot Nothing AndAlso Not Form1.TrybTestowyBezSieci Then
                _pobieraniePodkladu = PobierzPodkladPodgladuAsync()
            End If
        Else
            Dim uwaga = ""
            Dim folder = FolderSesjiDlaNarzedzia(_folderStartowy, uwaga)
            WczytajSesje(folder, uwaga)
        End If
    End Sub

    Private Shared Function ListaSzeroka(szerokosc As Integer, ParamArray elementy As String()) As ComboBox
        Dim wynik As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = szerokosc}
        wynik.Items.AddRange(elementy)
        Return wynik
    End Function

    Private Shared Function Lista(ParamArray elementy As String()) As ComboBox
        Return ListaSzeroka(192, elementy)
    End Function

    Private Shared Function Pasek(ParamArray pola As Control()) As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel With {.AutoSize = True, .WrapContents = False, .Margin = Padding.Empty}
        panel.Controls.AddRange(pola)
        Return panel
    End Function

    Private Shared Function UtworzTabelePol() As TableLayoutPanel
        Dim tabela As New TableLayoutPanel With {.AutoSize = True, .ColumnCount = 2, .Width = 304, .Margin = New Padding(0, 0, 0, 4)}
        tabela.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 108))
        tabela.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 196))
        Return tabela
    End Function

    Private Shared Function WierszOpcji(lewa As CheckBox, ParamArray prawa As Control()) As TableLayoutPanel
        Dim panel As New TableLayoutPanel With {.AutoSize = True, .ColumnCount = 1 + prawa.Length, .Width = 304, .Margin = New Padding(0, 2, 0, 2)}
        panel.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        For i = 0 To prawa.Length - 1
            panel.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        Next
        lewa.Anchor = AnchorStyles.Left
        lewa.Margin = New Padding(0, 2, 6, 2)
        panel.Controls.Add(lewa, 0, 0)
        For i = 0 To prawa.Length - 1
            prawa(i).Anchor = AnchorStyles.Left
            prawa(i).Margin = New Padding(0, 1, 4, 1)
            panel.Controls.Add(prawa(i), i + 1, 0)
        Next
        Return panel
    End Function

    Private Sub Naglowek(tekst As String, Optional pierwszy As Boolean = False)
        Dim kontener As New TableLayoutPanel With {.AutoSize = True, .ColumnCount = 1, .Width = 304,
                                                   .Margin = New Padding(0, If(pierwszy, 2, 12), 0, 4)}
        Dim etykieta As New Label With {.Text = tekst, .AutoSize = True, .ForeColor = StylOkien.TekstNaglowka,
                                        .Font = _fontNaglowka, .Margin = New Padding(0, 0, 0, 3)}
        Dim linia As New Panel With {.Width = 304, .Height = 1, .BackColor = StylOkien.LiniaSeparatora, .Margin = Padding.Empty}
        kontener.Controls.Add(etykieta, 0, 0)
        kontener.Controls.Add(linia, 0, 1)
        _opcje.Controls.Add(kontener)
    End Sub

    Private Shared Function Pole(tabela As TableLayoutPanel, etykieta As String, kontrolka As Control) As Label
        Dim wiersz = tabela.RowCount
        tabela.RowCount += 1
        Dim lbl As New Label With {.Text = etykieta, .AutoSize = True, .Anchor = AnchorStyles.Left,
                                   .ForeColor = StylOkien.TekstPomocniczy, .Margin = New Padding(0, 4, 4, 4)}
        kontrolka.Anchor = AnchorStyles.Left
        kontrolka.Margin = New Padding(0, 2, 0, 2)
        tabela.Controls.Add(lbl, 0, wiersz)
        tabela.Controls.Add(kontrolka, 1, wiersz)
        Return lbl
    End Function

    Private Sub WybierzSesje(sender As Object, e As EventArgs)
        Using dlg As New FolderBrowserDialog With {.Description = "Wybierz folder z pobranymi segmentami i plikiem conf.txt.",
                                                    .SelectedPath = If(_sesja?.Folder, FolderDownload), .ShowNewFolderButton = False}
            If dlg.ShowDialog(Me) = DialogResult.OK Then WczytajSesje(dlg.SelectedPath)
        End Using
    End Sub

    Private Sub UstawTraseSesji()
        _trasaSesji = If(_sesja IsNot Nothing, Korytarz.ZFolderu(_sesja.Folder), Nothing)
        _trasaSesjiBtn.Enabled = _trasaSesji IsNot Nothing
    End Sub

    Private Sub WczytajSesje(folder As String, Optional uwagaFolderu As String = "")
        Try
            Dim blad = ""
            Dim sesja = SesjaEksportu.Odczytaj(Path.TrimEndingDirectorySeparator(folder) & Path.DirectorySeparatorChar, blad)
            If sesja Is Nothing Then Throw New InvalidDataException(blad)
            If sesja.Zrodlo.ZnajdzIstniejacySegmentSrodkowy() = "" Then
                Throw New InvalidDataException("W tym folderze nie ma pobranych segmentów mapy.")
            End If
            Dim podklad As New WarstwaAtlasu(sesja)
            If _kompozycja.Count > 0 Then
                If String.Equals(_kompozycja(0).Sesja.Folder, sesja.Folder, StringComparison.OrdinalIgnoreCase) Then
                    podklad.Korekta = _kompozycja(0).Korekta
                    podklad.BialePrzezroczyste = _kompozycja(0).BialePrzezroczyste
                End If
                _kompozycja.RemoveAt(0)
            End If
            _kompozycja.RemoveAll(Function(w) String.Equals(w.Sesja.Folder, sesja.Folder, StringComparison.OrdinalIgnoreCase))
            _kompozycja.Insert(0, podklad)
            _warstwy.Text = $"Warstwy i korekta ({_kompozycja.Count})…"
            _sesja = sesja
            _uwagaFolderu = uwagaFolderu
            Dim zSesjiKm = FormSiatkaKilometrowa.OdczytajZSesji(sesja.Folder, sesja.Uklad)
            _stylSiatkiKm = If(zSesjiKm, ParametrySiatkiKilometrowej.DomyslnaDlaAtlasu())
            _oczekujaceZadanie = Nothing
            _pasekInfoWmts.Visible = False
            _podkladPodgladu?.Dispose()
            _podkladPodgladu = Nothing
            _uzupelnieniaSesji.Remove(sesja.Folder)
            _warstwy.Enabled = True
            _przesuniecieMapyX = 0
            _przesuniecieMapyY = 0
            UstawTraseSesji()
            If _trasaSesji IsNot Nothing Then
                _slad = _trasaSesji
                _nazwaSladu = If(_trasaSesji.Nazwa <> "", _trasaSesji.Nazwa, "Trasa sesji")
            Else
                _slad = Nothing
                _nazwaSladu = ""
            End If
            PokazZrodlo()
            Zaplanuj()
        Catch ex As Exception
            _stan.ForeColor = StylOkien.BladTekst
            _stan.Text = OpisBledu.Z(ex)
        End Try
    End Sub

    Private Sub WybierzTrase(sender As Object, e As EventArgs)
        Using dlg As New OpenFileDialog With {.Title = "Trasa atlasu",
                                              .Filter = "Trasa (*.gpx;*.kml;*.kmz;*.gpkg)|*.gpx;*.kml;*.kmz;*.gpkg|Ślad GPX (*.gpx)|*.gpx|Plik KML/KMZ (*.kml;*.kmz)|*.kml;*.kmz|Linia GeoPackage (*.gpkg)|*.gpkg"}
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            WczytajPlikTrasy(dlg.FileName, zaplanujPo:=True)
        End Using
    End Sub

    Private Sub WczytajPlikTrasy(sciezka As String, zaplanujPo As Boolean)
        Try
            Dim slad As Korytarz
            If Path.GetExtension(sciezka).Equals(".gpkg", StringComparison.OrdinalIgnoreCase) Then
                Dim geometria = WyborWarstwyGeoPackage.Wczytaj(Me, sciezka, linie:=True)
                If geometria Is Nothing Then Return
                slad = geometria.TrasaWgs84(Path.GetFileNameWithoutExtension(sciezka))
            Else
                slad = Korytarz.WczytajTrase(sciezka)
            End If
            If slad Is Nothing OrElse Not slad.Linie.Any(Function(l) l.Count >= 2) Then
                Throw New InvalidDataException("W pliku ani w wybranej warstwie nie ma linii trasy.")
            End If
            _slad = slad
            _nazwaSladu = Path.GetFileName(sciezka)
            _przesuniecieMapyX = 0
            _przesuniecieMapyY = 0
            PokazZrodlo()
            If zaplanujPo Then Zaplanuj()
        Catch ex As Exception
            _stan.ForeColor = StylOkien.BladTekst
            _stan.Text = OpisBledu.Z(ex)
        End Try
    End Sub

    Private Sub EdytujWarstwy(sender As Object, e As EventArgs)
        If _sesja Is Nothing Then Return
        Using okno As New FormWarstwyAtlasu(_kompozycja)
            If okno.ShowDialog(Me) <> DialogResult.OK Then Return
            _kompozycja = okno.Warstwy
            _warstwy.Text = $"Warstwy i korekta ({_kompozycja.Count})…"
            Zaplanuj()
        End Using
    End Sub

    Private Sub EdytujNakladkiWektorowe(sender As Object, e As EventArgs)
        Using okno As New FormNakladkiWektorowe(_nakladkiWektorowe)
            If okno.ShowDialog(Me) <> DialogResult.OK Then Return
            _nakladkiWektorowe = okno.Zestaw
            AktualizujPrzyciskWektorow()
            If _zadanie IsNot Nothing Then _zadanie.NakladkiWektorowe = _nakladkiWektorowe
            KolejkujPodglad()
        End Using
    End Sub

    Private Sub AktualizujPrzyciskWektorow()
        Dim aktywne = _nakladkiWektorowe.Warstwy.Where(Function(w) w.Widoczna AndAlso w.LiczbaObiektow > 0).ToList()
        If aktywne.Count = 0 Then
            _wektoryBtn.Text = "Nakładki wektorowe…"
        Else
            Dim suma = aktywne.Sum(Function(w) w.LiczbaObiektow)
            _wektoryBtn.Text = $"Nakładki wektorowe ({aktywne.Count}, {suma} ob.)…"
        End If
    End Sub

    Private Sub PokazZrodlo()
        Dim nazwa = If(_sesja IsNot Nothing, "Sesja: " & Path.GetFileName(Path.TrimEndingDirectorySeparator(_sesja.Folder)),
                       If(_oczekujaceZadanie IsNot Nothing, "Źródło: mapa z kreatora", "Wybierz pobraną sesję."))
        If _uwagaFolderu <> "" Then nazwa = _uwagaFolderu
        _zrodlo.ForeColor = If(_uwagaFolderu = "", StylOkien.TekstPomocniczy, StylOkien.OstrzezenieTekst)
        If _slad IsNot Nothing Then
            Dim zrodloTrasy = If(_slad Is _trasaSesji, "trasa z sesji", "trasa z pliku")
            nazwa &= vbLf & $"Zasięg: {zrodloTrasy} · {_nazwaSladu}"
        ElseIf _sesja IsNot Nothing OrElse _oczekujaceZadanie IsNot Nothing Then
            nazwa &= vbLf & "Zasięg: cały obszar mapy"
        End If
        _zrodlo.Text = nazwa
        _obszarBtn.Enabled = (_slad IsNot Nothing)
    End Sub

    Private Function CzySkalaWlasna() As Boolean
        Return _skala.SelectedIndex = _skala.Items.Count - 1
    End Function

    Private Function CzyPapierWlasny() As Boolean
        Return _format.SelectedIndex = 5
    End Function

    Private Sub AktualizujWidocznoscWymiaruPapieru()
        Dim wlasny = CzyPapierWlasny()
        If _lblWymiarPapieru IsNot Nothing Then _lblWymiarPapieru.Visible = wlasny
        If _wierszWymiaruPapieru IsNot Nothing Then _wierszWymiaruPapieru.Visible = wlasny
    End Sub

    Private Function CzyMoznaPrzesuwacMape() As Boolean
        Return _plan IsNot Nothing AndAlso Not _plan.WzdluzTrasy AndAlso _strona.SelectedIndex = 0 AndAlso _cts Is Nothing
    End Function

    Private Function CzyTrybLapki() As Boolean
        Return CzyMoznaPrzesuwacMape() AndAlso (_trybPrzesuwania.Checked OrElse _spacjaPrzesuwa)
    End Function

    Private Sub AktualizujKursorObrazu(Optional punkt As Point? = Nothing)
        If _przeciagaMape Then
            _obraz.Cursor = Cursors.SizeAll
        ElseIf CzyTrybLapki() Then
            _obraz.Cursor = Cursors.Hand
        ElseIf punkt.HasValue AndAlso ArkuszPodKursorem(punkt.Value) > 0 Then
            _obraz.Cursor = Cursors.Hand
        Else
            _obraz.Cursor = Cursors.Default
        End If
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If (keyData And Keys.KeyCode) = Keys.Space AndAlso CzyMoznaPrzesuwacMape() Then
            Dim aktywna = ActiveControl
            Dim wPoluTekstowym = TypeOf aktywna Is TextBoxBase OrElse TypeOf aktywna Is UpDownBase
            Dim wRozwinietejLiscie = TypeOf aktywna Is ComboBox AndAlso DirectCast(aktywna, ComboBox).DroppedDown
            If Not wPoluTekstowym AndAlso Not wRozwinietejLiscie Then
                _spacjaPrzesuwa = True
                AktualizujKursorObrazu()
                Return True
            End If
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Protected Overrides Sub OnKeyUp(e As KeyEventArgs)
        If e.KeyCode = Keys.Space AndAlso _spacjaPrzesuwa Then
            _spacjaPrzesuwa = False
            AktualizujKursorObrazu()
        End If
        MyBase.OnKeyUp(e)
    End Sub

    Protected Overrides Sub OnDeactivate(e As EventArgs)
        If _spacjaPrzesuwa Then
            _spacjaPrzesuwa = False
            AktualizujKursorObrazu()
        End If
        MyBase.OnDeactivate(e)
    End Sub

    Private Function WybraneDpi() As Integer
        Return If(_dpi.SelectedIndex = 1, 300, 150)
    End Function

    Private Function WybranyFormatZapisu() As FormatZapisuAtlasu
        Return CType(Math.Max(0, Math.Min(2, _formatZapisu.SelectedIndex)), FormatZapisuAtlasu)
    End Function

    Private Sub AktualizujEtykietyZapisu()
        Dim czyPdf = (WybranyFormatZapisu() = FormatZapisuAtlasu.Pdf)
        If _oczekujaceZadanie IsNot Nothing Then
            _zapisz.Text = If(czyPdf, "Pobierz i zapisz PDF…", "Pobierz i zapisz obrazy…")
        Else
            _zapisz.Text = If(czyPdf, "Zapisz PDF…", "Zapisz obrazy…")
        End If
        _otworzPoZapisie.Text = If(czyPdf, "Otwórz PDF po zapisie", "Otwórz pierwszy obraz po zapisie")
    End Sub

    Private Function NazwaSkorowidza() As String
        Return If(_skorowidz.Checked, "Skorowidz", "Skorowidz (tylko podgląd)")
    End Function

    Private Sub AktualizujNawigacjeStron()
        Dim liczba = _strona.Items.Count
        Dim i = _strona.SelectedIndex
        _doSkorowidza.Enabled = Not _trwaZapis AndAlso liczba > 0 AndAlso i > 0
        _poprzednia.Enabled = Not _trwaZapis AndAlso liczba > 0 AndAlso i > 0
        _nastepna.Enabled = Not _trwaZapis AndAlso liczba > 0 AndAlso i >= 0 AndAlso i < liczba - 1
        _trybPrzesuwania.Enabled = CzyMoznaPrzesuwacMape() AndAlso Not _trwaZapis
        If Not _trybPrzesuwania.Enabled AndAlso _trybPrzesuwania.Checked Then _trybPrzesuwania.Checked = False
        _resetPrzesuniecia.Visible = _plan IsNot Nothing AndAlso Not _plan.WzdluzTrasy AndAlso
            (Math.Abs(_przesuniecieMapyX) > 0.01 OrElse Math.Abs(_przesuniecieMapyY) > 0.01)
        AktualizujKursorObrazu()
    End Sub

    Private Sub ZmienPowiekszeniePodgladu()
        If _powiekszenie100.Checked Then
            _obraz.Dock = DockStyle.None
            _obraz.Padding = Padding.Empty
            _obraz.Location = New Point(10, 10)
            _obraz.SizeMode = PictureBoxSizeMode.AutoSize
        Else
            _obraz.Dock = DockStyle.Fill
            _obraz.Padding = New Padding(10)
            _obraz.Location = Point.Empty
            _obraz.SizeMode = PictureBoxSizeMode.Zoom
        End If
        If _plan IsNot Nothing Then KolejkujPodglad()
    End Sub

    Private Function TransformacjaObrazu() As (X0 As Single, Y0 As Single, Skala As Single)
        Dim img = _obraz.Image
        If img Is Nothing OrElse img.Width <= 0 OrElse img.Height <= 0 Then Return (0, 0, 0)
        If _powiekszenie100.Checked Then Return (0, 0, 1)
        Dim obszar = New Rectangle(_obraz.Padding.Left, _obraz.Padding.Top,
                                   Math.Max(1, _obraz.ClientSize.Width - _obraz.Padding.Horizontal),
                                   Math.Max(1, _obraz.ClientSize.Height - _obraz.Padding.Vertical))
        Dim skala = Math.Min(obszar.Width / CSng(img.Width), obszar.Height / CSng(img.Height))
        If skala <= 0 Then Return (0, 0, 0)
        Dim x0 = obszar.Left + (obszar.Width - img.Width * skala) / 2.0F
        Dim y0 = obszar.Top + (obszar.Height - img.Height * skala) / 2.0F
        Return (x0, y0, skala)
    End Function

    Private Function ArkuszPodKursorem(lokalnyPunkt As Point) As Integer
        If _plan Is Nothing OrElse _strona.SelectedIndex <> 0 OrElse _obraz.Image Is Nothing Then Return 0
        Dim t = TransformacjaObrazu()
        If t.Skala <= 0 Then Return 0
        Dim ix = (lokalnyPunkt.X - t.X0) / t.Skala
        Dim iy = (lokalnyPunkt.Y - t.Y0) / t.Skala
        Return AtlasPdf.ArkuszWPunkcieSkorowidza(_plan, _obraz.Image.Size, New PointF(ix, iy))
    End Function

    Private Shared Function FormatujKrok(metry As Integer) As String
        Return If(metry >= 1000, $"{metry / 1000:0.##} km", $"{metry} m")
    End Function

    Private Function SrodekAtlasu() As PunktGeo
        If _slad Is Nothing Then Return _sesja.Uklad.DoWgs84(_sesja.Siatka.Obszar.Srodek)
        Dim punkty = _slad.Linie.SelectMany(Function(l) l).ToList()
        Dim pierwsza = punkty(0).Dlugosc
        ' Środek trasy przecinającej południk 180° wyznaczamy po rozwinięciu długości względem pierwszego punktu.
        Dim dlugosci = punkty.Select(Function(p) ((p.Dlugosc - pierwsza + 540) Mod 360) - 180).ToList()
        Return New PunktGeo((punkty.Min(Function(p) p.Szerokosc) + punkty.Max(Function(p) p.Szerokosc)) / 2,
                            pierwsza + (dlugosci.Min() + dlugosci.Max()) / 2)
    End Function

    Private Sub Zaplanuj()
        If _cts IsNot Nothing AndAlso Not _trwaZapis Then _cts.Cancel()
        _plan = Nothing
        _heksy.UstawSesje(_sesja)
        If _sesja Is Nothing Then Return
        Try
            Dim indeksSiatki = _siatka.SelectedIndex
            ' 0: Brak, 1: PL-1992, 2: PL-2000 auto, 3..6: PL-2000 5..8, 7: UTM auto, 8..10: UTM 33N..35N, 11: WGS84
            Dim kody = {0, 2180, 0, 2176, 2177, 2178, 2179, 0, 32633, 32634, 32635, SiatkaKilometrowa.KodWgs84}
            Dim ukladSesji = _sesja.Uklad
            Dim siatkaWlaczona = indeksSiatki > 0
            Dim srodek = SrodekAtlasu()
            _sugerowanyUtm = UkladWspolrzednych.SugerujUtm(srodek)
            _sugerowanyPl2000 = UkladWspolrzednych.SugerujStrefaPl2000(srodek.Dlugosc)
            _aktualizujeKontrolki = True
            Try
                Dim nrPl2000 = _sugerowanyPl2000.Epsg - 2171
                _siatka.Items(2) = $"PL-2000 auto (strefa {nrPl2000})"
                _siatka.Items(7) = If(_sugerowanyUtm IsNot Nothing,
                                      $"UTM automatycznie ({_sugerowanyUtm.OznaczenieStrefyUtm()})",
                                      "UTM automatycznie")
            Finally
                _aktualizujeKontrolki = False
            End Try
            Select Case indeksSiatki
                Case 0, 11
                    _uklad = If(ukladSesji.Geograficzny, UkladWspolrzednych.PL1992, ukladSesji)
                Case 2
                    _uklad = _sugerowanyPl2000
                Case 7
                    _uklad = _sugerowanyUtm
                    If _uklad Is Nothing Then Throw New InvalidDataException("Środek atlasu leży poza obszarem siatki UTM.")
                Case Else
                    _uklad = UkladWspolrzednych.ZKodu(kody(indeksSiatki))
            End Select
            Dim obszar = _sesja.Siatka.Obszar
            If ukladSesji.Epsg <> _uklad.Epsg Then obszar = ukladSesji.PrzeliczZasieg(_uklad, obszar)
            _trasa = Nothing
            If _slad IsNot Nothing Then
                Dim granice = _sesja.Siatka.ZasiegSiatki
                If _slad.Linie.SelectMany(Function(l) l).Select(Function(p) ukladSesji.ZWgs84(p)).
                    Any(Function(p) p.X < granice.XDol OrElse p.X > granice.XGora OrElse
                                    p.Y < granice.YLewy OrElse p.Y > granice.YPrawy) Then
                    Throw New InvalidDataException("Trasa wykracza poza obszar tej sesji. Wybierz mapę pokrywającą całą trasę.")
                End If
                _trasa = _slad.Linie.Select(Function(l) l.Select(Function(p) _uklad.ZWgs84(p)).ToList()).ToList()
                Dim punkty = _trasa.SelectMany(Function(l) l).ToList()
                obszar = New Zasieg(punkty.Min(Function(p) p.X) - 1, punkty.Min(Function(p) p.Y) - 1,
                                    punkty.Max(Function(p) p.X) + 1, punkty.Max(Function(p) p.Y) + 1)
            End If
            Dim formaty = {(148, 210), (210, 297), (297, 420), (420, 594), (594, 841)}
            Dim papier = If(CzyPapierWlasny(),
                            (Math.Min(CInt(_szerPapieruMm.Value), CInt(_wysPapieruMm.Value)),
                             Math.Max(CInt(_szerPapieruMm.Value), CInt(_wysPapieruMm.Value))),
                            formaty(_format.SelectedIndex))
            Dim zakladka = If(_zakladka.Checked, CInt(_procentZakladki.Value), 0)
            Dim oprawaMm = If(_marginesOprawy.Checked, CDbl(_marginesOprawyMm.Value), 0)
            Dim stalaSkala As Integer = If(_skala.SelectedIndex = 0, 0,
                                           If(CzySkalaWlasna(), CInt(_mianownik.Value), PlanAtlasu.Skale(_skala.SelectedIndex - 1)))
            Dim poziom = If(_orientacja.SelectedIndex = 0,
                            PlanAtlasu.SugerujOrientacjePozioma(papier.Item1, papier.Item2, stalaSkala, obszar, _trasa,
                                                                _opisy.Checked, _podzialka.Checked, siatkaWlaczona, zakladka, oprawaMm),
                            _orientacja.SelectedIndex = 2)
            Dim szer = If(poziom, papier.Item2, papier.Item1), wys = If(poziom, papier.Item1, papier.Item2)
            Dim skalaDocelowa = If(_skala.SelectedIndex = 0,
                                   PlanAtlasu.SugerowanaSkala(szer, wys, obszar, _trasa, _opisy.Checked, _podzialka.Checked, siatkaWlaczona, zakladka, oprawaMm),
                                   stalaSkala)
            Dim czyGeo = (indeksSiatki = 11)
            Dim krokReczny = If(Not czyGeo AndAlso _krokSiatki.SelectedIndex > 0, PlanAtlasu.KrokiSiatki(_krokSiatki.SelectedIndex - 1), 0)
            Dim krokSekReczny = If(czyGeo AndAlso _krokSiatki.SelectedIndex > 0, SiatkaKilometrowa.KrokiSekundy(_krokSiatki.SelectedIndex - 1), 0)
            _aktualizujeKontrolki = True
            Try
                _orientacja.Items(0) = If(poziom, "Automatyczna (Pozioma)", "Automatyczna (Pionowa)")
                _skala.Items(0) = $"Automatyczna (1:{skalaDocelowa:N0})"
                If czyGeo Then
                    Dim szacStopnie = (szer / 1000.0 * skalaDocelowa) / 71500.0
                    Dim autoSek = SiatkaKilometrowa.DobierzKrokKatowySekundy(szacStopnie)
                    _krokSiatki.Items(0) = $"Automatyczny ({SiatkaKilometrowa.FormatujKrokKatowy(autoSek)})"
                Else
                    _krokSiatki.Items(0) = $"Automatyczny ({FormatujKrok(PlanAtlasu.DomyslnyKrokSiatki(skalaDocelowa))})"
                End If
                If _skala.SelectedIndex = 0 OrElse Not CzySkalaWlasna() Then
                    _mianownik.Value = Math.Clamp(skalaDocelowa, CInt(_mianownik.Minimum), CInt(_mianownik.Maximum))
                End If
            Finally
                _aktualizujeKontrolki = False
            End Try
            AktualizujZrodlaMapy()
            Dim zrodlaPokrycia = _kompozycja.Select(Function(w) (w.Sesja.Zrodlo, w.Sesja.Uklad)).ToList()
            Dim filtrPokrycia As Func(Of ArkuszAtlasu, Boolean) = Nothing
            If _pominPuste.Checked AndAlso _oczekujaceZadanie Is Nothing Then
                filtrPokrycia = Function(a As ArkuszAtlasu) AtlasPdf.CzyArkuszPokryty(a, _uklad, zrodlaPokrycia)
            End If
            _plan = New PlanAtlasu(szer, wys, skalaDocelowa, obszar, _trasa, _opisy.Checked, _podzialka.Checked,
                                   siatkaWlaczona, zakladka, _formaSiatki.SelectedIndex = 1, _tytul.Text,
                                   krokReczny, oprawaMm, filtrPokrycia, _przesuniecieMapyX, _przesuniecieMapyY,
                                   _autoobrotSkorowidza.Checked, _ramka.Checked)
            AktualizujBrakiUzupelnienia()
            _zadanie = New ZadanieEksportu With {.Zrodlo = _kompozycja(0).Sesja.Zrodlo, .Uklad = ukladSesji,
                                               .KorekcjaMip = _kompozycja(0).Korekta.Kopia(), .SiatkaHeksagonalna = _heksy.Aktywna,
                                               .SiatkaKilometrowa = If(siatkaWlaczona, ZbudujParametrySiatkiKm(krokReczny, krokSekReczny), Nothing),
                                               .NakladkiWektorowe = _nakladkiWektorowe}
            For i = 0 To _kompozycja.Count - 1
                Dim warstwa = _kompozycja(i)
                Dim sesja = warstwa.Sesja
                _zadanie.Metadane.DodajZrodlo(MetadaneMapy.ZrodloDanych(sesja.AdresSerwera,
                    Form1.AtrybucjaZbioru(sesja.Konfiguracja.RodzajMapy, sesja.AdresSerwera)))
                If i = 0 Then Continue For
                _zadanie.Nakladki.Add(New WarstwaEksportu With {.Zrodlo = sesja.Zrodlo, .Uklad = sesja.Uklad,
                    .Krycie = warstwa.Krycie / 100.0, .TrybMieszania = warstwa.Tryb, .Korekta = warstwa.Korekta.Kopia()})
            Next
            Dim indeks = _strona.SelectedIndex
            _zmianaListy = True
            _strona.Items.Clear()
            _strona.Items.Add(NazwaSkorowidza())
            For Each arkusz In _plan.Arkusze
                _strona.Items.Add($"Arkusz {arkusz.Numer}")
            Next
            _strona.SelectedIndex = If(indeks < 0, If(_skorowidz.Checked, 0, 1), Math.Min(indeks, _strona.Items.Count - 1))
            _zmianaListy = False
            AktualizujNawigacjeStron()
            UstawStan()
            KolejkujPodglad()
        Catch ex As Exception
            _plan = Nothing
            _wersja += 1
            _zapisz.Enabled = False
            _statusPodgladu.Text = ""
            _stopkaInfo.Text = ""
            WstawObraz(Nothing)
            AktualizujNawigacjeStron()
            _stan.ForeColor = StylOkien.BladTekst
            _stan.Text = OpisBledu.Z(ex)
        End Try
    End Sub

    Private Sub UstawStan()
        If _plan Is Nothing Then Return
        _stan.ForeColor = SystemColors.ControlText
        Dim tekst = $"Liczba arkuszy: {_plan.Arkusze.Count}"
        If _skorowidz.Checked Then tekst &= " + skorowidz"
        tekst &= vbLf & $"Arkusz: {_plan.OpisWymiaruArkusza()}"
        If _plan.PominietePuste > 0 Then tekst &= vbLf & $"Pominięto puste arkusze: {_plan.PominietePuste}"
        If _wypelnijPuste.Checked AndAlso _liczbaBrakujacychUzupelnienia > 0 Then
            tekst &= vbLf & $"Brakujące brzegi do pobrania: {_liczbaBrakujacychUzupelnienia} segm."
        End If
        If _plan.WzdluzTrasy Then tekst &= vbLf & "Arkusze obracane, z zakładką na zakrętach."
        If _sugerowanyUtm IsNot Nothing Then
            Dim etykieta = If(_siatka.SelectedIndex = 7, "Siatka UTM", "Sugerowana siatka UTM")
            tekst &= vbLf & $"{etykieta} {_sugerowanyUtm.OznaczenieStrefyUtm()}"
        End If
        If _plan.KrokSiatki > 0 Then
            If CzyWybranaSiatkaGeo() Then
                Dim szacStopnie = _plan.Arkusze(0).Zasieg.Szerokosc / 71500.0
                Dim sek = If(_krokSiatki.SelectedIndex > 0,
                             SiatkaKilometrowa.KrokiSekundy(_krokSiatki.SelectedIndex - 1),
                             SiatkaKilometrowa.DobierzKrokKatowySekundy(szacStopnie))
                tekst &= vbLf & $"Odstęp siatki WGS84: {SiatkaKilometrowa.FormatujKrokKatowy(sek)}"
            Else
                tekst &= vbLf & $"Odstęp siatki: {FormatujKrok(_plan.KrokSiatki)}"
            End If
        End If
        Dim heksy = _heksy.Aktywna
        If heksy IsNot Nothing Then
            Dim rozstawMm = heksy.Siatka.Rozstaw * 1000 / _plan.Skala
            tekst &= vbLf & $"Heks na wydruku: ok. {rozstawMm:0.##} mm między bokami"
        End If
        Dim gestosc = If(CzyWybranaSiatkaGeo(), "", PlanAtlasu.OstrzezenieGestosciSiatki(_plan))
        If gestosc <> "" Then tekst &= vbLf & gestosc
        Dim pikselM = If(_sesja.Uklad.Geograficzny,
                         _sesja.Siatka.RozmiarPiksela * 111320 * Math.Cos(SrodekAtlasu().Szerokosc * Math.PI / 180),
                         _sesja.Siatka.RozmiarPiksela)
        Dim ostrzezenie = PlanAtlasu.OstrzezenieRozdzielczosci(pikselM, _plan.Skala, WybraneDpi())
        If ostrzezenie <> "" Then tekst &= vbLf & ostrzezenie
        If _oczekujaceZadanie IsNot Nothing Then
            tekst &= vbLf & "Podgląd układu stron — segmenty zostaną pobrane przy zapisie."
        End If
        _stan.Text = tekst
        Dim papierSkr = If(_format.SelectedIndex >= 0 AndAlso _format.SelectedIndex < _format.Items.Count,
                           _format.Items(_format.SelectedIndex).ToString().Split(" "c)(0), "Własny")
        Dim iloscArkuszy = _plan.Arkusze.Count
        Dim opisArkuszy = $"{iloscArkuszy} " & NarzedziaTekstu.Odmiana(iloscArkuszy, "arkusz", "arkusze", "arkuszy")
        _stopkaInfo.Text = $"{papierSkr}  •  1:{_plan.Skala:N0}  •  {opisArkuszy}" & If(_skorowidz.Checked, " + skorowidz", "")
    End Sub

    Private Sub KolejkujPodglad()
        _wersja += 1
        _zapisz.Enabled = (_plan IsNot Nothing AndAlso _cts Is Nothing)
        _timer.Stop()
        _timer.Start()
    End Sub

    Private Async Sub OdswiezPodglad(sender As Object, e As EventArgs)
        If _cts IsNot Nothing Then Return
        _timer.Stop()
        If _renderowanie IsNot Nothing OrElse _plan Is Nothing Then Return
        Dim wersja = _wersja
        Dim plan = _plan, zadanie = _zadanie, uklad = _uklad, trasa = _trasa, strona = _strona.SelectedIndex
        Dim dpiPodgladu = If(_powiekszenie100.Checked, 125, 90)
        Dim kopiaPodkladu = KopiujBitmape(_podkladPodgladu)
        Dim podklad As (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)? =
            If(kopiaPodkladu IsNot Nothing, (kopiaPodkladu, _zasiegPodkladu, _ukladPodkladu),
               CType(Nothing, (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?))
        _statusPodgladu.Text = "Odświeżanie…"
        Try
            _renderowanie = Task.Run(Function() AtlasPdf.Podglad(zadanie, plan, uklad, trasa, strona, dpiPodgladu, podklad))
            Dim wynik = Await _renderowanie
            If IsDisposed OrElse wersja <> _wersja Then
                wynik.Dispose()
            Else
                WstawObraz(wynik)
                UstawStan()
                _zapisz.Enabled = (_cts Is Nothing)
            End If
        Catch ex As Exception
            If Not IsDisposed AndAlso wersja = _wersja Then
                WstawObraz(Nothing)
                _stan.ForeColor = StylOkien.BladTekst
                _stan.Text = OpisBledu.Z(ex)
            End If
        Finally
            _renderowanie = Nothing
            kopiaPodkladu?.Dispose()
            If Not IsDisposed Then
                If _plan Is Nothing OrElse wersja = _wersja Then _statusPodgladu.Text = ""
                If _plan IsNot Nothing AndAlso wersja <> _wersja Then _timer.Start()
            End If
        End Try
    End Sub

    Private Shared Function KopiujBitmape(zrodlo As Bitmap) As Bitmap
        If zrodlo Is Nothing Then Return Nothing
        Dim kopia As New Bitmap(zrodlo.Width, zrodlo.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb)
        Using g = Graphics.FromImage(kopia)
            g.DrawImage(zrodlo, 0, 0, zrodlo.Width, zrodlo.Height)
        End Using
        Return kopia
    End Function

    Private Sub WstawObraz(nowy As Image)
        Dim poprzedni = _obraz.Image
        _obraz.Image = nowy
        poprzedni?.Dispose()
    End Sub

    Private Async Sub ZapiszAtlas(sender As Object, e As EventArgs)
        If _cts Is Nothing AndAlso _tytulTimer.Enabled Then
            _tytulTimer.Stop()
            Zaplanuj()
        End If
        If _plan Is Nothing OrElse _renderowanie IsNot Nothing OrElse _cts IsNot Nothing Then Return
        Dim wybrane As IReadOnlyList(Of Integer)
        Try
            wybrane = PlanAtlasu.ParsujZakresArkuszy(_zakresArkuszy.Text, _plan.Arkusze.Count)
        Catch ex As Exception
            _stan.ForeColor = StylOkien.BladTekst
            _stan.Text = OpisBledu.Z(ex)
            Return
        End Try
        Dim formatZapisu = WybranyFormatZapisu()
        Dim nazwaDomyslna = PlanAtlasu.DomyslnaNazwaPliku(Path.GetFileName(Path.TrimEndingDirectorySeparator(_sesja.Folder)), _nazwaSladu)
        Dim folderZapisu = PlanAtlasu.DomyslnyFolderZapisu(_sesja.Folder, FolderDownload)
        Dim celOtwarcia = ""
        Dim folderObrazow = ""
        If formatZapisu = FormatZapisuAtlasu.Pdf Then
            Using dlg As New SaveFileDialog With {.Filter = "Atlas PDF (*.pdf)|*.pdf", .DefaultExt = "pdf",
                                                   .FileName = nazwaDomyslna, .InitialDirectory = folderZapisu}
                If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
                celOtwarcia = dlg.FileName
            End Using
        Else
            Using dlg As New FolderBrowserDialog With {.Description = "Wybierz folder docelowy dla obrazów atlasu.",
                                                        .SelectedPath = folderZapisu, .ShowNewFolderButton = True}
                If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
                folderObrazow = dlg.SelectedPath
                celOtwarcia = folderObrazow
            End Using
        End If
        If _oczekujaceZadanie IsNot Nothing AndAlso Not Form1.TrybTestowyBezSieci Then
            Dim pobrano = Await PobierzOczekujacaSesjeAsync()
            If Not pobrano Then Return
        End If
        If _wypelnijPuste.Checked AndAlso Not Form1.TrybTestowyBezSieci Then
            Dim statusPrzedZapisem = Await UzupelnijBrakujaceAsync(If(_skorowidz.Checked, Nothing, wybrane), True, przedZapisem:=True)
            If Not statusPrzedZapisem Then Return
        End If
        If _oczekujaceZadanie Is Nothing AndAlso _sesja IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_sesja.Folder) AndAlso _sesja.Konfiguracja IsNot Nothing Then
            Dim stylAtl = Siatka.StylZTekstu(If(_sesja.Konfiguracja.Numeracja = "", Ustawienia.Numeracja, _sesja.Konfiguracja.Numeracja))
            Dim kompl = KontrolaKompletnosciSesji.Sprawdz(_sesja.Folder, _sesja.Konfiguracja, stylAtl)
            If kompl IsNot Nothing AndAlso kompl.Brakujace > 0 AndAlso Not Form1.TrybTestowyBezSieci Then
                Dim odpBraki = MessageBox.Show(Me,
                    $"W sesji bazowej brakuje {kompl.Brakujace} z {kompl.Wymagane} segmentów z planu obszaru." & vbCrLf &
                    "Brakujące fragmenty zostaną pozostawione puste na arkuszach atlasu. Czy kontynuować zapis?",
                    "Niekompletna sesja", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
                If odpBraki <> DialogResult.Yes Then Return
            End If
        End If
        Dim plan = _plan, zadanie = _zadanie, uklad = _uklad, trasa = _trasa
        Dim skorowidz = _skorowidz.Checked
        Dim dpi = WybraneDpi()
        Dim razem = wybrane.Count + If(skorowidz, 1, 0)
        Dim tytul = RozpocznijPrace($"Atlas · zapis 0 / {razem}", True, $"Zapisywanie atlasu: 0 / {razem} stron…", razem)
        Dim praca = _cts
        Try
            Dim postep As New Progress(Of Integer)(Sub(n)
                                                       If _cts IsNot praca Then Return
                                                       Text = $"Atlas · zapis {n} / {razem}"
                                                       _etykietaPracy.Text = $"Zapisywanie atlasu: {n} / {razem} stron…"
                                                       _postepPracy.Value = Math.Min(_postepPracy.Maximum, n)
                                                   End Sub)
            Dim token = _cts.Token
            _stan.ForeColor = SystemColors.ControlText
            Dim folderySesji = _kompozycja.Select(Function(w) w.Sesja?.Folder).Where(Function(f) Not String.IsNullOrWhiteSpace(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            If formatZapisu = FormatZapisuAtlasu.Pdf Then
                Await Task.Run(Sub() AtlasPdf.Zapisz(celOtwarcia, zadanie, plan, uklad, trasa, postep, token, skorowidz, dpi, wybrane), token)
                _stan.Text = "Zapisano " & Path.GetFileName(celOtwarcia)
                RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(celOtwarcia, "Atlas GeoPDF", folderySesji)
            Else
                Dim baza = Path.GetFileNameWithoutExtension(nazwaDomyslna)
                Dim pliki = Await Task.Run(Function() AtlasPdf.ZapiszObrazy(folderObrazow, baza, formatZapisu, zadanie, plan, uklad, trasa,
                                                                            postep, token, skorowidz, dpi, wybrane), token)
                _stan.Text = $"Zapisano {pliki.Count} plików w {Path.GetFileName(Path.TrimEndingDirectorySeparator(folderObrazow))}"
                For Each p In pliki
                    RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(p, "Atlas obraz", folderySesji)
                Next
                celOtwarcia = If(pliki.Count > 0, pliki(0), "")
            End If
            If _otworzPoZapisie.Checked AndAlso celOtwarcia <> "" Then
                Try
                    Process.Start(New ProcessStartInfo(celOtwarcia) With {.UseShellExecute = True})
                Catch ex As Exception
                    _stan.ForeColor = StylOkien.BladTekst
                    _stan.Text = $"Zapisano, ale nie udało się otworzyć wyniku: {OpisBledu.Z(ex)}"
                End Try
            End If
        Catch ex As OperationCanceledException
            _stan.ForeColor = SystemColors.ControlText
            _stan.Text = "Anulowano zapis."
        Catch ex As Exception
            _stan.ForeColor = StylOkien.BladTekst
            _stan.Text = OpisBledu.Z(ex)
        Finally
            ZakonczPrace(tytul)
        End Try
    End Sub

    Private Async Function KopiaPodkladuHeksow() As Task(Of (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?)
        If _pobieraniePodkladu IsNot Nothing Then Await _pobieraniePodkladu
        Dim obraz = KopiujBitmape(_podkladPodgladu)
        If obraz Is Nothing Then Return Nothing
        Return (obraz, _zasiegPodkladu, _ukladPodkladu)
    End Function

    Private Async Function PobierzPodkladPodgladuAsync() As Task
        Dim zadanie = _oczekujaceZadanie
        If zadanie Is Nothing OrElse IsDisposed Then Return
        _ctsPodklad?.Cancel()
        _ctsPodklad?.Dispose()
        _ctsPodklad = New CancellationTokenSource()
        Dim token = _ctsPodklad.Token
        Try
            Dim conf = KonfiguracjaSesji.Wczytaj(Path.Combine(zadanie.Folder, "conf.txt"), KodowanieSystemowe())
            Dim zrodlaMap = If(zadanie.ZrodlaMap, AdapterSesjiCli.PrzygotujZrodloMap(conf))
            Dim zestaw = AdapterSesjiCli.ZestawDoPobrania(conf, zrodlaMap)
            If zestaw Is Nothing OrElse zestaw.Liczba = 0 Then Return
            Dim obszar = zadanie.Siatka.Obszar
            Dim uklad = zadanie.Uklad
            Dim piksel = Math.Max(obszar.Szerokosc / 760.0, obszar.Wysokosc / 760.0)
            Dim pikselDocelowy = zadanie.Siatka.RozmiarPiksela
            If ZarzadcaSzablonow.CzyZawieraAutomatyczneWmtsTopo(zestaw) AndAlso piksel > pikselDocelowy * 1.15 Then
                _lblInfoWmts.Text = $"TOPO_WMTS dobiera skalę automatycznie. Podgląd: {piksel:0.#} m/px. Zapis: {pikselDocelowy:0.##} m/px."
                _toolTip.SetToolTip(_lblInfoWmts, "Mapa w podglądzie może pochodzić z innej skali niż plik końcowy. Aby wybrać konkretną skalę, użyj warstwy WMS z grupy Skany map topograficznych GUGiK.")
                _pasekInfoWmts.Visible = True
            Else
                _pasekInfoWmts.Visible = False
            End If
            Using silnik As New PodgladWarstwSilnik() With {.Bok = 800}
                silnik.SprawdzIZaktualizujParametry(obszar.Srodek, piksel, uklad, True)
                Dim zasiegDoPobrania = silnik.ZasiegProbki().GetValueOrDefault(obszar)
                Dim siatkaPodgladu As New Siatka(zasiegDoPobrania, piksel, silnik.Bok)
                Dim zadaniePodgladu As New ZadaniePobierania With {
                    .Uklad = uklad,
                    .Siatka = siatkaPodgladu,
                    .Zbiory = zestaw.Zbiory(),
                    .ZrodlaMap = zrodlaMap,
                    .Format = "png",
                    .LimitCzasuSekundy = 15,
                    .Folder = Path.Combine(Path.GetTempPath(), "MapoTero_atlas_podglad") & "\"
                }
                _statusPodgladu.Text = "Pobieranie podglądu mapy…"
                Dim wynik = Await silnik.PobierzPodgladAsync(zadaniePodgladu, zestaw, token)
                If token.IsCancellationRequested OrElse IsDisposed OrElse _oczekujaceZadanie Is Nothing Then
                    wynik.Item1?.Dispose()
                    Return
                End If
                If wynik.Item1 IsNot Nothing Then
                    _podkladPodgladu?.Dispose()
                    _podkladPodgladu = wynik.Item1
                    _zasiegPodkladu = zasiegDoPobrania
                    _ukladPodkladu = uklad
                    KolejkujPodglad()
                End If
            End Using
        Catch
            ' Podgląd tła jest opcjonalny — układ stron działa również bez niego.
        End Try
    End Function

    Private Async Function PobierzOczekujacaSesjeAsync() As Task(Of Boolean)
        Dim zadanie = _oczekujaceZadanie
        If zadanie Is Nothing Then Return True
        Dim liczbaSegmentow = If(zadanie.Korytarz IsNot Nothing,
                                 zadanie.Korytarz.Segmenty(zadanie.Siatka, zadanie.Uklad).Count,
                                 CInt(Math.Min(Integer.MaxValue, zadanie.Siatka.LiczbaSegmentow)))
        Dim tytul = RozpocznijPrace($"Atlas · pobieranie 0 / {liczbaSegmentow}", True,
                                    $"Pobieranie mapy: 0 / {liczbaSegmentow} segmentów…", Math.Max(1, liczbaSegmentow))
        Dim praca = _cts
        Dim pobranoOk = False
        Try
            Dim token = praca.Token
            Dim pomiar As New PomiarPostepu(liczbaSegmentow)
            Dim postep As New Progress(Of PostepPobierania)(
                Sub(p)
                    If _cts IsNot praca Then Return
                    Dim biezacy = Math.Min(liczbaSegmentow, p.Pobrane)
                    Text = $"Atlas · pobieranie {biezacy} / {liczbaSegmentow}"
                    _etykietaPracy.Text = $"Pobieranie mapy: {biezacy} / {p.Wszystkie} segmentów" & pomiar.Opis(biezacy)
                    If p.Wszystkie > 0 Then
                        _postepPracy.Maximum = p.Wszystkie
                        _postepPracy.Value = Math.Min(p.Wszystkie, p.Pobrane)
                    End If
                End Sub)
            Dim wynik = Await PobieranieSegmentow.PobierzAsync(zadanie, postep, token)
            ' PobierzAsync po przerwaniu nie rzuca wyjątku, tylko ustawia Przerwano - dawniej Atlas zapisywał wtedy
            ' PDF z niekompletnej mapy (MT-077)
            If wynik.Przerwano Then
                _stan.ForeColor = SystemColors.ControlText
                _stan.Text = "Anulowano pobieranie mapy."
                Return False
            End If
            If wynik.Nieudane >= wynik.Wszystkie Then
                _stan.ForeColor = StylOkien.BladTekst
                _stan.Text = "Nie udało się pobrać segmentów mapy."
                Return False
            End If
            _oczekujaceZadanie = Nothing
            _pasekInfoWmts.Visible = False
            _podkladPodgladu?.Dispose()
            _podkladPodgladu = Nothing
            AktualizujEtykietyZapisu()
            Dim blad = ""
            Dim nowaSesja = SesjaEksportu.Odczytaj(zadanie.Folder, blad)
            If nowaSesja IsNot Nothing AndAlso _kompozycja.Count > 0 Then
                _sesja = nowaSesja
                _kompozycja(0) = New WarstwaAtlasu(nowaSesja) With {
                    .Krycie = _kompozycja(0).Krycie,
                    .Tryb = _kompozycja(0).Tryb,
                    .BialePrzezroczyste = _kompozycja(0).BialePrzezroczyste,
                    .Korekta = _kompozycja(0).Korekta
                }
            End If
            pobranoOk = True
        Catch ex As OperationCanceledException
            _stan.ForeColor = SystemColors.ControlText
            _stan.Text = "Anulowano pobieranie mapy."
            Return False
        Catch ex As Exception
            _stan.ForeColor = StylOkien.BladTekst
            _stan.Text = OpisBledu.Z(ex)
            Return False
        Finally
            ZakonczPrace(tytul)
        End Try
        If pobranoOk Then Zaplanuj()
        Return pobranoOk
    End Function

    Private Shared Function FolderUzupelnienia(folderSesji As String) As String
        Return Path.Combine(Path.TrimEndingDirectorySeparator(folderSesji), "_atlas_dopelnienie") & Path.DirectorySeparatorChar
    End Function

    Private Shared Function WczytajUzupelnienieJesliJest(sesja As SesjaEksportu) As ZrodloSegmentow
        If sesja Is Nothing OrElse String.IsNullOrWhiteSpace(sesja.Folder) Then Return Nothing
        Dim folderDop = FolderUzupelnienia(sesja.Folder)
        If Not File.Exists(Path.Combine(folderDop, "conf.txt")) Then Return Nothing
        Dim blad = ""
        Dim sDop = SesjaEksportu.Odczytaj(folderDop, blad)
        Return sDop?.Zrodlo
    End Function

    Private Function PobierzUzupelnienieZCache(sesja As SesjaEksportu) As ZrodloSegmentow
        If sesja Is Nothing OrElse String.IsNullOrWhiteSpace(sesja.Folder) Then Return Nothing
        Dim wynik As ZrodloSegmentow = Nothing
        If _uzupelnieniaSesji.TryGetValue(sesja.Folder, wynik) Then Return wynik
        wynik = WczytajUzupelnienieJesliJest(sesja)
        _uzupelnieniaSesji(sesja.Folder) = wynik
        Return wynik
    End Function

    Private Sub AktualizujZrodlaMapy()
        For Each warstwa In _kompozycja
            Dim zrodlo = warstwa.Sesja.Zrodlo
            zrodlo.BialePrzezroczyste = warstwa.BialePrzezroczyste
            Dim uzupelnienie = If(_wypelnijPuste.Checked, PobierzUzupelnienieZCache(warstwa.Sesja), Nothing)
            If uzupelnienie IsNot Nothing Then uzupelnienie.BialePrzezroczyste = warstwa.BialePrzezroczyste
            zrodlo.Uzupelnienie = uzupelnienie
        Next
    End Sub

    Private Sub AktualizujBrakiUzupelnienia()
        If _plan Is Nothing OrElse Not _wypelnijPuste.Checked OrElse _oczekujaceZadanie IsNot Nothing Then
            _liczbaBrakujacychUzupelnienia = 0
            _dopelnijBtn.Visible = False
            Return
        End If
        Dim suma = 0
        For Each warstwa In _kompozycja
            suma += AtlasPdf.PlanUzupelnienia(_plan, _uklad, warstwa.Sesja.Zrodlo, warstwa.Sesja.Uklad).DoPobrania.Count
        Next
        _liczbaBrakujacychUzupelnienia = suma
        _dopelnijBtn.Visible = (suma > 0)
        If suma > 0 Then _dopelnijBtn.Text = $"Dopełnij ({suma})"
    End Sub

    Private Function RozpocznijPrace(tytulPracy As String, czyZapis As Boolean, etykieta As String, Optional maksimum As Integer = 0) As String
        If czyZapis Then _timer.Stop()
        _trwaZapis = czyZapis
        _cts = New CancellationTokenSource()
        ' Zmiana planu może odłączyć uzupełnienie z siatką, według której zapisano dotychczasowe segmenty.
        _opcje.Enabled = False
        _sesjaBtn.Enabled = False
        _gpxBtn.Enabled = False
        _obszarBtn.Enabled = False
        _trasaSesjiBtn.Enabled = False
        _warstwy.Enabled = False
        _dopelnijBtn.Enabled = False
        _resetUstawien.Enabled = False
        _zapisz.Enabled = False
        If czyZapis Then
            _strona.Enabled = False
            _doSkorowidza.Enabled = False
            _poprzednia.Enabled = False
            _nastepna.Enabled = False
            _trybPrzesuwania.Enabled = False
        End If
        _zamknij.Text = "Anuluj"
        _etykietaPracy.Text = etykieta
        If maksimum > 0 Then
            _postepPracy.Style = ProgressBarStyle.Blocks
            _postepPracy.Maximum = maksimum
            _postepPracy.Value = 0
        Else
            _postepPracy.Style = ProgressBarStyle.Marquee
        End If
        _pasekPracy.Visible = True
        Dim poprzedniTytul = Text
        Text = tytulPracy
        Return poprzedniTytul
    End Function

    Private Sub ZakonczPrace(poprzedniTytul As String)
        _cts?.Dispose()
        _cts = Nothing
        _trwaZapis = False
        _pasekPracy.Visible = False
        _opcje.Enabled = True
        _sesjaBtn.Enabled = True
        _gpxBtn.Enabled = True
        _obszarBtn.Enabled = (_slad IsNot Nothing)
        _trasaSesjiBtn.Enabled = (_trasaSesji IsNot Nothing)
        _warstwy.Enabled = (_sesja IsNot Nothing)
        _dopelnijBtn.Enabled = True
        _resetUstawien.Enabled = True
        _strona.Enabled = True
        AktualizujNawigacjeStron()
        _zapisz.Enabled = (_plan IsNot Nothing)
        _zamknij.Text = "Zamknij"
        _zamknij.Enabled = True
        Text = poprzedniTytul
        If _zamknijPoAnulowaniu AndAlso Not IsDisposed AndAlso Not Disposing Then
            _zamknijPoAnulowaniu = False
            Close()
        End If
    End Sub

    Private Async Function UzupelnijBrakujaceAsync(wybraneArkusze As IReadOnlyList(Of Integer), czyPytacDuzy As Boolean,
                                                   Optional przedZapisem As Boolean = False) As Task(Of Boolean)
        If _plan Is Nothing OrElse _cts IsNot Nothing Then Return False
        Dim kompozycjaKopia = _kompozycja.ToList()
        Dim plan = _plan, uklad = _uklad
        Dim tytul = RozpocznijPrace("Atlas · sprawdzanie braków…", False, "Trwa sprawdzanie i uzupełnianie pustych obszarów mapy…")
        Dim praca = _cts
        Try
            Dim token = praca.Token
            Dim renderowanie = _renderowanie
            If renderowanie IsNot Nothing Then
                ' GDI+ trzyma otwarty segment do końca odczytu. Dopełnianie może zmieniać nazwy tych plików.
                Try
                    Await renderowanie
                Catch ex As Exception
                    ' Obsługa podglądu pokazuje własny błąd.
                End Try
            End If
            token.ThrowIfCancellationRequested()
            Dim planyWarstw = Await Task.Run(Function()
                                                 Dim lista As New List(Of (Warstwa As WarstwaAtlasu, Siatka As Siatka, DoPobrania As HashSet(Of Integer)))
                                                 For Each warstwa In kompozycjaKopia
                                                     token.ThrowIfCancellationRequested()
                                                     Dim p = AtlasPdf.PlanUzupelnienia(plan, uklad, warstwa.Sesja.Zrodlo, warstwa.Sesja.Uklad, wybraneArkusze)
                                                     If p.DoPobrania.Count > 0 Then lista.Add((warstwa, p.Siatka, p.DoPobrania))
                                                 Next
                                                 Return lista
                                             End Function, token)
            Dim sumaBrakow = planyWarstw.Sum(Function(x) x.DoPobrania.Count)
            If sumaBrakow = 0 Then Return True
            If czyPytacDuzy AndAlso sumaBrakow > 150 Then
                If przedZapisem Then
                    Dim odp = MessageBox.Show(Me,
                                              $"Wypełnienie pustych obszarów wymaga pobrania {sumaBrakow} brakujących segmentów z serwera.{vbLf}{vbLf}Czy pobrać brakujące fragmenty przed zapisem?{vbLf}(Wybierz ""Nie"", aby zapisać bez dopełniania).",
                                              "Wypełnij puste obszary mapą", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
                    If odp = DialogResult.Cancel Then Return False
                    If odp = DialogResult.No Then Return True
                Else
                    Dim odp = MessageBox.Show(Me,
                                              $"Wypełnienie pustych obszarów wymaga pobrania {sumaBrakow} brakujących segmentów z serwera.{vbLf}{vbLf}Czy pobrać teraz?",
                                              "Wypełnij puste obszary mapą", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    If odp <> DialogResult.Yes Then Return False
                End If
            End If
            _postepPracy.Style = ProgressBarStyle.Blocks
            _postepPracy.Maximum = sumaBrakow
            _postepPracy.Value = 0
            _etykietaPracy.Text = $"Trwa uzupełnianie pustych obszarów mapy: 0 / {sumaBrakow} segmentów…"
            Text = $"Atlas · dopełnianie 0 / {sumaBrakow}"
            _stan.ForeColor = SystemColors.ControlText
            _stan.Text = $"Trwa pobieranie brakujących fragmentów (0/{sumaBrakow})…"

            Dim watkiLimit = Math.Max(1, Ustawienia.LiczbaWatkow)
            Dim limitCzasu = Math.Max(10, Ustawienia.LimitCzasuSekundy)
            Dim iloscProb = Math.Max(1, Ustawienia.IloscProbPobrania)
            Dim przerwaSek = Math.Max(1, Ustawienia.PrzerwaMiedzyProbami)
            Dim kodowanie = KodowanieSystemowe()

            Dim postepUi As IProgress(Of Integer) = New Progress(Of Integer)(Sub(n)
                                                                                 If _cts IsNot praca Then Return
                                                                                 Dim biezacy = Math.Min(sumaBrakow, n)
                                                                                 Text = $"Atlas · dopełnianie {biezacy} / {sumaBrakow}"
                                                                                 _etykietaPracy.Text = $"Trwa uzupełnianie pustych obszarów mapy: {biezacy} / {sumaBrakow} segmentów…"
                                                                                 _postepPracy.Value = biezacy
                                                                             End Sub)

            Dim wynikZbiorczy = Await Task.Run(Async Function()
                                                   Dim pobranoPrzed = 0
                                                   Dim nieudaneRazem = 0
                                                   Dim bledy As New List(Of String)
                                                   Dim noweZrodla As New Dictionary(Of String, ZrodloSegmentow)(StringComparer.OrdinalIgnoreCase)
                                                   For Each pozycja In planyWarstw
                                                       token.ThrowIfCancellationRequested()
                                                       Dim sesja = pozycja.Warstwa.Sesja
                                                       Dim plikConfOryg = Path.Combine(sesja.Folder, "conf.txt")
                                                       If Not File.Exists(plikConfOryg) Then Continue For
                                                       Dim kopiaConf = KonfiguracjaSesji.Wczytaj(plikConfOryg, kodowanie)
                                                       Dim zrodlaMap = AdapterSesjiCli.PrzygotujZrodloMap(kopiaConf)
                                                       Dim zestaw = AdapterSesjiCli.ZestawDoPobrania(kopiaConf, zrodlaMap)
                                                       If String.IsNullOrWhiteSpace(kopiaConf.AdresSerwera) AndAlso
                                                          zestaw.Adresy().All(Function(a) String.IsNullOrWhiteSpace(a)) AndAlso zrodlaMap.Count = 0 Then
                                                           Continue For
                                                       End If
                                                       Dim folderDop = FolderUzupelnienia(sesja.Folder)
                                                       AtlasPdf.ZapiszSiatkeUzupelnienia(folderDop, sesja.Zrodlo.Uzupelnienie?.Siatka,
                                                                                         pozycja.Siatka, kopiaConf, kodowanie, token)

                                                       Dim doPobrania = pozycja.DoPobrania
                                                       Dim docelowaSiatka = pozycja.Siatka
                                                       Dim obszarSesji = GeometriaSesji.WczytajZFolderu(sesja.Folder)
                                                       Dim planObszaru = If(obszarSesji IsNot Nothing, PlanSegmentowObszaru.Utworz(obszarSesji, docelowaSiatka, sesja.Uklad), Nothing)
                                                       Dim filtrAtlasu As Func(Of Integer, Integer, Boolean) = Function(w, k) Not doPobrania.Contains(docelowaSiatka.NumerKolejny(w, k) - 1)
                                                       Dim zadaniePob As New ZadaniePobierania With {
                                                           .Folder = folderDop,
                                                           .Uklad = sesja.Uklad,
                                                           .Siatka = docelowaSiatka,
                                                           .Zbiory = zestaw.Zbiory(),
                                                           .Adresy = zestaw.Adresy(),
                                                           .Warstwy = kopiaConf.WybraneWarstwy(),
                                                           .Krycia = kopiaConf.KryciaWarstw(),
                                                           .TrybyMieszania = kopiaConf.TrybyMieszaniaWarstw,
                                                           .Przezroczystosc = kopiaConf.Przezroczystosc,
                                                           .ZrodlaMap = zrodlaMap,
                                                           .AdresSerwera = sesja.AdresSerwera,
                                                           .Format = kopiaConf.Format,
                                                           .Prefiks = kopiaConf.Prefiks,
                                                           .Numeracja = StylNumeracji.WierszKolumna,
                                                           .PlanObszaru = planObszaru,
                                                           .PominSegment = If(planObszaru IsNot Nothing, planObszaru.PolaczFiltry(filtrAtlasu), filtrAtlasu),
                                                           .LiczbaWatkow = watkiLimit,
                                                           .LimitCzasuSekundy = limitCzasu,
                                                           .IloscProb = iloscProb,
                                                           .PrzerwaSekundy = przerwaSek,
                                                           .Georeferencja = New OpcjeGeoreferencji()
                                                       }
                                                       Dim bazaPostepu = pobranoPrzed
                                                       Dim postepWew As New Progress(Of PostepPobierania)(Sub(st) postepUi.Report(bazaPostepu + st.Pobrane))
                                                       Dim wynik = Await PobieranieSegmentow.PobierzAsync(zadaniePob, postepWew, token).ConfigureAwait(False)
                                                       pobranoPrzed += doPobrania.Count
                                                       nieudaneRazem += wynik.Nieudane
                                                       If wynik.PierwszyBlad <> "" Then bledy.Add(wynik.PierwszyBlad)
                                                       noweZrodla(sesja.Folder) = WczytajUzupelnienieJesliJest(sesja)
                                                       If wynik.Przerwano Then Throw New OperationCanceledException(token)
                                                   Next
                                                   Return (Nieudane:=nieudaneRazem, Bledy:=bledy, Zrodla:=noweZrodla)
                                               End Function, token)

            For Each para In wynikZbiorczy.Zrodla
                _uzupelnieniaSesji(para.Key) = para.Value
            Next
            AktualizujZrodlaMapy()
            AktualizujBrakiUzupelnienia()
            UstawStan()
            KolejkujPodglad()
            If wynikZbiorczy.Nieudane > 0 Then
                _stan.ForeColor = StylOkien.BladTekst
                Dim przyczyna = If(wynikZbiorczy.Bledy.Count > 0, " (" & wynikZbiorczy.Bledy(0) & ")", "")
                _stan.Text &= vbLf & $"Nie pobrano {wynikZbiorczy.Nieudane} segmentów{przyczyna}."
            End If
            Return True
        Catch ex As OperationCanceledException
            _uzupelnieniaSesji.Clear()
            AktualizujZrodlaMapy()
            AktualizujBrakiUzupelnienia()
            _stan.ForeColor = SystemColors.ControlText
            _stan.Text = "Anulowano dopełnianie brakujących fragmentów."
            KolejkujPodglad()
            Return False
        Catch ex As Exception
            _uzupelnieniaSesji.Clear()
            AktualizujZrodlaMapy()
            AktualizujBrakiUzupelnienia()
            _stan.ForeColor = StylOkien.BladTekst
            _stan.Text = OpisBledu.Z(ex)
            Return Not przedZapisem
        Finally
            ZakonczPrace(tytul)
        End Try
    End Function

    Private Sub ResetujUstawienia()
        If _cts IsNot Nothing Then Return
        _tytulTimer.Stop()
        _aktualizujeKontrolki = True
        Try
            _format.SelectedIndex = 1
            _szerPapieruMm.Value = 210
            _wysPapieruMm.Value = 297
            AktualizujWidocznoscWymiaruPapieru()
            _orientacja.SelectedIndex = 0
            _skala.SelectedIndex = 0
            _mianownik.Enabled = False
            _mianownik.Visible = False
            _lblMianownik.Visible = False
            _dpi.SelectedIndex = 0
            _formatZapisu.SelectedIndex = 0
            AktualizujEtykietyZapisu()
            _tytul.Text = ""
            _zakresArkuszy.Text = ""
            _skorowidz.Checked = True
            _autoobrotSkorowidza.Checked = True
            _ramka.Checked = False
            _opisy.Checked = False
            _podzialka.Checked = False
            _zakladka.Checked = False
            _procentZakladki.Value = PlanAtlasu.DomyslnaZakladkaProcent
            _procentZakladki.Enabled = False
            _marginesOprawy.Checked = False
            _marginesOprawyMm.Value = CDec(PlanAtlasu.DomyslnyMarginesOprawyMm)
            _marginesOprawyMm.Enabled = False
            _pominPuste.Checked = True
            _wypelnijPuste.Checked = False
            _siatka.SelectedIndex = 0
            OdswiezListeKrokowSiatki(False)
            _heksy.Wylacz()
            _stylSiatkiKm = ParametrySiatkiKilometrowej.DomyslnaDlaAtlasu()
            _btnWygladSiatkiKm.Enabled = False
            _formaSiatki.SelectedIndex = 0
            _formaSiatki.Enabled = False
            _krokSiatki.SelectedIndex = 0
            _krokSiatki.Enabled = False
            _trybSiatkiKm.SelectedIndex = 0
            _trybSiatkiKm.Enabled = False
            _otworzPoZapisie.Checked = True
            _powiekszenie100.Checked = False
            _trybPrzesuwania.Checked = False
            _przesuniecieMapyX = 0
            _przesuniecieMapyY = 0
        Finally
            _aktualizujeKontrolki = False
        End Try
        ZmienPowiekszeniePodgladu()
        _zmianaListy = True
        _strona.SelectedIndex = -1
        _zmianaListy = False
        Zaplanuj()
    End Sub

    ''' <summary>Esc, „Anuluj” i krzyżyk przerywały dawniej bez pytania wielominutowe pobieranie i zapis atlasu (IN-E01).
    ''' Pytanie tylko przy zapisie - przerwanie podglądu nic nie kosztuje.</summary>
    Private Function PotwierdzPrzerwanieZapisu() As Boolean
        If Not _trwaZapis Then Return True
        Return MessageBox.Show(Me, "Trwa pobieranie i zapis atlasu. Przerwać go? Niedokończony atlas nie zostanie zapisany.",
                               "Przerwanie zapisu", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                               MessageBoxDefaultButton.Button2) = DialogResult.Yes
    End Function

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If _cts IsNot Nothing Then
            e.Cancel = True
            If _zamknijPoAnulowaniu Then Return
            If e.CloseReason = CloseReason.UserClosing AndAlso Not PotwierdzPrzerwanieZapisu() Then Return
            If _cts Is Nothing Then
                'Praca skończyła się, gdy pytanie było otwarte - okno można po prostu zamknąć
                e.Cancel = False
                MyBase.OnFormClosing(e)
                Return
            End If
            _cts.Cancel()
            _zamknijPoAnulowaniu = True
            _zamknij.Enabled = False
            _etykietaPracy.Text = "Trwa przerywanie operacji..."
            e.Cancel = True
            Return
        End If
        MyBase.OnFormClosing(e)
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        _timer.Stop()
        _ctsPodklad?.Cancel()
        _ctsPodklad?.Dispose()
        _ctsPodklad = Nothing
        _podkladPodgladu?.Dispose()
        _podkladPodgladu = Nothing
        Ustawienia.AtlasFormat = _format.SelectedIndex
        Ustawienia.AtlasPapierSzerMm = CInt(_szerPapieruMm.Value)
        Ustawienia.AtlasPapierWysMm = CInt(_wysPapieruMm.Value)
        Ustawienia.AtlasOrientacja = _orientacja.SelectedIndex
        Ustawienia.AtlasDpi = WybraneDpi()
        Ustawienia.AtlasFormatZapisu = _formatZapisu.SelectedIndex
        Ustawienia.AtlasSkorowidz = _skorowidz.Checked
        Ustawienia.AtlasAutoobrotSkorowidza = _autoobrotSkorowidza.Checked
        Ustawienia.AtlasOpisy = _opisy.Checked
        Ustawienia.AtlasPodzialka = _podzialka.Checked
        Ustawienia.AtlasRamka = _ramka.Checked
        Ustawienia.AtlasZakladka = _zakladka.Checked
        Ustawienia.AtlasZakladkaProcent = CInt(_procentZakladki.Value)
        Ustawienia.AtlasMarginesOprawy = _marginesOprawy.Checked
        Ustawienia.AtlasMarginesOprawyMm = CInt(_marginesOprawyMm.Value)
        Ustawienia.AtlasPominPuste = _pominPuste.Checked
        Ustawienia.AtlasWypelnijPuste = _wypelnijPuste.Checked
        Ustawienia.AtlasUkladSiatki = _siatka.SelectedIndex
        Ustawienia.AtlasFormaSiatki = _formaSiatki.SelectedIndex
        Ustawienia.AtlasKrokSiatki = _krokSiatki.SelectedIndex
        Ustawienia.AtlasTrybSiatki = Math.Max(0, _trybSiatkiKm.SelectedIndex)
        Ustawienia.AtlasOtworzPoZapisie = _otworzPoZapisie.Checked
        _timer.Dispose()
        _tytulTimer.Dispose()
        _toolTip.Dispose()
        WstawObraz(Nothing)
        MyBase.OnFormClosed(e)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        Try
            MyBase.Dispose(disposing)
        Finally
            If disposing Then _fontNaglowka.Dispose()
        End Try
    End Sub
End Class

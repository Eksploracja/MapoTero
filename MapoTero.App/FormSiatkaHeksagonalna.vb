Imports System.Drawing
Imports System.IO
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports System.Text
Imports MapoTero.Core

Friend Module TrybyMieszaniaSiatek
    Friend ReadOnly Nazwy As String() = TrybMieszaniaRozszerzenia.WszystkieNazwy.Take(CInt(TrybMieszania.RzezbaTerenu)).ToArray()
End Module

Friend NotInheritable Class PanelSiatkiHeksagonalnej
    Inherits FlowLayoutPanel

    Private ReadOnly _wlacz As New CheckBox With {.Text = "Włącz", .AutoSize = True, .Margin = New Padding(0, 5, 8, 0)}
    Private ReadOnly _ustawienia As New Button With {.Text = "Ustawienia heksów…", .AutoSize = True, .Margin = Padding.Empty}
    Private _sesja As SesjaEksportu
    Private _nakladka As NakladkaHeksagonalna

    Public Event Zmieniono As EventHandler
    Public Event UstawieniaKlik As EventHandler

    Public Sub New()
        AutoSize = True
        WrapContents = False
        Margin = Padding.Empty
        Controls.AddRange({_wlacz, _ustawienia})
        Enabled = False
        AddHandler _wlacz.CheckedChanged, Sub() RaiseEvent Zmieniono(Me, EventArgs.Empty)
        AddHandler _ustawienia.Click, Sub() RaiseEvent UstawieniaKlik(Me, EventArgs.Empty)
    End Sub

    Public ReadOnly Property Aktywna As NakladkaHeksagonalna
        Get
            Return If(_wlacz.Checked, _nakladka, Nothing)
        End Get
    End Property

    Public Sub UstawSesje(sesja As SesjaEksportu)
        If _sesja Is sesja Then Return
        Dim taSama = _sesja IsNot Nothing AndAlso sesja IsNot Nothing AndAlso
            String.Equals(_sesja.Folder, sesja.Folder, StringComparison.OrdinalIgnoreCase)
        _sesja = sesja
        Enabled = sesja IsNot Nothing
        If taSama Then Return
        _nakladka = If(sesja IsNot Nothing, Odczytaj(sesja), Nothing)
        _wlacz.Checked = False
    End Sub

    Public Function UstawieniaDlaFolderu(folder As String) As NakladkaHeksagonalna
        If Not String.Equals(_sesja?.Folder, folder, StringComparison.OrdinalIgnoreCase) Then Return Nothing
        Return _nakladka
    End Function

    Public Sub Przejmij(nakladka As NakladkaHeksagonalna, wlacz As Boolean)
        If nakladka Is Nothing OrElse _sesja Is Nothing Then Return
        _nakladka = nakladka
        _wlacz.Checked = wlacz
    End Sub

    Public Sub Wylacz()
        _wlacz.Checked = False
    End Sub

    Public Sub Konfiguruj(wlasciciel As Form, zadanie As ZadanieEksportu,
                          Optional podkladAtlasu As Func(Of Task(Of (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?)) = Nothing,
                          Optional ukladDocelowy As UkladWspolrzednych = Nothing)
        If _sesja Is Nothing Then Return
        Using okno As New FormSiatkaHeksagonalna(_sesja, _nakladka, zadanie, podkladAtlasu, ukladDocelowy)
            If okno.ShowDialog(wlasciciel) <> DialogResult.OK Then Return
            _nakladka = okno.Wynik
        End Using
        Try
            ZapiszWSesji(_sesja.Folder, _nakladka)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            MessageBox.Show(wlasciciel, "Siatka będzie użyta w bieżącym eksporcie. Nie udało się zapamiętać ustawień w folderze sesji." &
                            vbCrLf & OpisBledu.Z(ex), "Siatka heksagonalna", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
        If _wlacz.Checked Then
            RaiseEvent Zmieniono(Me, EventArgs.Empty)
        Else
            _wlacz.Checked = True
        End If
    End Sub

    Friend Shared Sub ZapiszWSesji(folder As String, p As NakladkaHeksagonalna)
        If String.IsNullOrWhiteSpace(folder) OrElse p Is Nothing Then Return
        Dim plik As New PlikUstawien()
        plik.Ustaw("epsg", p.Uklad.Epsg)
        plik.Ustaw("zgodny_z_mapa", p.UkladZgodnyZMapa)
        plik.Ustaw("x", p.Siatka.Poczatkowy.X)
        plik.Ustaw("y", p.Siatka.Poczatkowy.Y)
        plik.Ustaw("rozstaw", p.Siatka.Rozstaw)
        plik.Ustaw("wierzcholek", p.Siatka.WierzcholekUGory)
        plik.Ustaw("numeracja", p.Numeracja)
        plik.Ustaw("jasna", p.KolorLinii.GetBrightness() >= 0.5F)
        plik.Ustaw("kolor_argb", p.KolorLinii.ToArgb())
        plik.Ustaw("grubosc", CDbl(p.Grubosc))
        plik.Ustaw("tryb_mieszania", CInt(p.TrybMieszania))
        plik.Ustaw("krycie", p.Krycie)
        plik.Zapisz(Path.Combine(folder, "siatka_heksagonalna.txt"), Encoding.UTF8)
    End Sub

    Friend Shared Function OpisKrotki(p As NakladkaHeksagonalna) As String
        If p Is Nothing Then Return ""
        Dim rozstaw = SiatkaKilometrowa.FormatujKrok(CInt(Math.Round(p.Siatka.Rozstaw)))
        If p.Siatka.Rozstaw >= 1000 AndAlso Math.Abs(p.Siatka.Rozstaw - Math.Round(p.Siatka.Rozstaw)) > 0.01 Then
            rozstaw = $"{p.Siatka.Rozstaw:0.#} m"
        End If
        Dim czesci As New List(Of String) From {rozstaw}
        If p.Numeracja Then czesci.Add("numery")
        If Not p.UkladZgodnyZMapa Then czesci.Add(SiatkaKilometrowa.SkrotUkladu(p.Uklad.Epsg, p.Uklad))
        Return String.Join(" · ", czesci)
    End Function

    Private Shared Function Sciezka(sesja As SesjaEksportu) As String
        Return Path.Combine(sesja.Folder, "siatka_heksagonalna.txt")
    End Function

    Private Shared Function Odczytaj(sesja As SesjaEksportu) As NakladkaHeksagonalna
        Return OdczytajZSesji(sesja.Folder, sesja.Uklad, sesja.Zrodlo.ZasiegMapy)
    End Function

    Friend Shared Function OdczytajZSesji(folder As String, ukladSesji As UkladWspolrzednych, zasieg As Zasieg) As NakladkaHeksagonalna
        Dim uklad = If(ukladSesji.Geograficzny, UkladWspolrzednych.PL1992, ukladSesji)
        Try
            Dim sciezkaPliku = Path.Combine(folder, "siatka_heksagonalna.txt")
            If File.Exists(sciezkaPliku) Then
                Dim plik = PlikUstawien.Wczytaj(sciezkaPliku, Encoding.UTF8)
                Dim zapisanyUklad = UkladWspolrzednych.ZKodu(plik.Calkowita("epsg", uklad.Epsg))
                Dim zgodny = plik.Logiczna("zgodny_z_mapa", zapisanyUklad.Epsg = uklad.Epsg)
                Dim x = plik.Liczba("x", Double.NaN), y = plik.Liczba("y", Double.NaN)
                If Not zapisanyUklad.Geograficzny AndAlso Double.IsFinite(x) AndAlso Double.IsFinite(y) Then
                    Dim kolorDomyslny = If(plik.Logiczna("jasna", False), Color.White, Color.FromArgb(35, 35, 35))
                    Dim kolor = Color.FromArgb(plik.Calkowita("kolor_argb", kolorDomyslny.ToArgb()))
                    Return New NakladkaHeksagonalna(zapisanyUklad,
                        New SiatkaHeksagonalna(New PunktXY(x, y), Math.Clamp(plik.Liczba("rozstaw", 500), 1, 1000000),
                                               plik.Logiczna("wierzcholek", False)),
                        plik.Logiczna("numeracja", False), kolor, plik.Calkowita("krycie", 55),
                        CSng(Math.Clamp(plik.Liczba("grubosc", 1), 0.5, 6)),
                        CType(Math.Clamp(plik.Calkowita("tryb_mieszania", 0), 0, TrybyMieszaniaSiatek.Nazwy.Length - 1), TrybMieszania),
                        zgodny)
                End If
            End If
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ' Starsza lub dostępna tylko do odczytu sesja dostaje ustawienia początkowe.
        End Try
        Return FormSiatkaHeksagonalna.Domyslna(ukladSesji, zasieg)
    End Function
End Class

Friend NotInheritable Class FormSiatkaHeksagonalna
    Inherits Form

    Private NotInheritable Class PozycjaUkladuHeks
        Public ReadOnly Property Uklad As UkladWspolrzednych
        Public ReadOnly Property Nazwa As String

        Public Sub New(uklad As UkladWspolrzednych, nazwa As String)
            Me.Uklad = uklad
            Me.Nazwa = nazwa
        End Sub

        Public Overrides Function ToString() As String
            Return Nazwa
        End Function
    End Class

    Private ReadOnly _ukladCombo As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _rozstaw As NumericUpDown = PoleLiczbowe(1, 1000000, 50, 1)
    Private ReadOnly _polnoc As NumericUpDown = PoleLiczbowe(-20000000, 20000000, 10, 3)
    Private ReadOnly _wschod As NumericUpDown = PoleLiczbowe(-20000000, 20000000, 10, 3)
    Private ReadOnly _krycie As NumericUpDown = PoleLiczbowe(0, 100, 5, 0)
    Private ReadOnly _grubosc As NumericUpDown = PoleLiczbowe(0.5D, 6, 0.1D, 1)
    Private ReadOnly _orientacja As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _wybierzKolor As New Button With {.AutoSize = True, .AccessibleName = "Kolor linii"}
    Private ReadOnly _tryb As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _wlaczona As New CheckBox With {.Text = "Dodaj do arkusza", .AutoSize = True, .Checked = True, .Margin = New Padding(6, 3, 3, 6)}
    Private ReadOnly _numery As New CheckBox With {.Text = "Pokaż numery pól", .AutoSize = True}
    Private ReadOnly _widok As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 175, .AccessibleName = "Zasięg podglądu"}
    Private ReadOnly _panel As New PictureBox With {.Dock = DockStyle.Fill, .BackColor = StylOkien.TloObszaruPodgladu,
                                                   .Cursor = Cursors.SizeAll, .Margin = Padding.Empty}
    Private ReadOnly _stan As New Label With {.Dock = DockStyle.Fill, .AutoEllipsis = True, .Margin = New Padding(0, 6, 0, 0)}
    Private ReadOnly _timer As New System.Windows.Forms.Timer With {.Interval = 200}
    Private ReadOnly _ukladMapy As UkladWspolrzednych
    Private ReadOnly _zasiegMapy As Zasieg
    Private ReadOnly _ukladDocelowy As UkladWspolrzednych
    Private _uklad As UkladWspolrzednych
    Private _poczatek As PunktXY
    Private ReadOnly _zadanie As ZadanieEksportu
    Private ReadOnly _podkladAtlasu As Func(Of Task(Of (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?))
    Private _obszar As Zasieg
    Private _srodekProbki As PunktXY
    Private _kolor As Color
    Private _zasieg As Zasieg
    Private _obraz As Bitmap
    Private _stanPodkladu As String = ""
    Private _przeciagniecie As Point?
    Private _wczytywanie As Boolean
    Private _przenosi As Boolean
    Private _wersja As Integer

    Public ReadOnly Property Wynik As NakladkaHeksagonalna
        Get
            Dim zgodny = _ukladCombo.SelectedIndex = 0
            Return New NakladkaHeksagonalna(_uklad,
                New SiatkaHeksagonalna(New PunktXY(_poczatek.X + CDbl(_polnoc.Value), _poczatek.Y + CDbl(_wschod.Value)),
                                       CDbl(_rozstaw.Value), _orientacja.SelectedIndex = 1),
                _numery.Checked, _kolor, CInt(_krycie.Value), CSng(_grubosc.Value), CType(_tryb.SelectedIndex, TrybMieszania),
                ukladZgodnyZMapa:=zgodny)
        End Get
    End Property

    Public ReadOnly Property Wlaczona As Boolean
        Get
            Return _wlaczona.Checked
        End Get
    End Property

    Public Sub New(sesja As SesjaEksportu, nakladka As NakladkaHeksagonalna, zadanie As ZadanieEksportu,
                   podkladAtlasu As Func(Of Task(Of (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?)),
                   Optional ukladDocelowy As UkladWspolrzednych = Nothing)
        Me.New(sesja.Uklad, sesja.Zrodlo.ZasiegMapy, nakladka, zadanie, podkladAtlasu, ukladDocelowy:=ukladDocelowy)
    End Sub

    Public Sub New(ukladMapy As UkladWspolrzednych, zasiegMapy As Zasieg, nakladka As NakladkaHeksagonalna,
                   zadanie As ZadanieEksportu,
                   podkladAtlasu As Func(Of Task(Of (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?)),
                   Optional wlaczenieWArkuszu As Boolean? = Nothing,
                   Optional ukladDocelowy As UkladWspolrzednych = Nothing)
        UstawStylOkna(Me, "Siatka heksagonalna")
        ClientSize = New Size(842, 520)
        _ukladMapy = ukladMapy
        _zasiegMapy = zasiegMapy
        _ukladDocelowy = If(ukladDocelowy IsNot Nothing AndAlso Not ukladDocelowy.Geograficzny, ukladDocelowy,
                            If(ukladMapy.Geograficzny, UkladWspolrzednych.PL1992, ukladMapy))
        Dim aktywnaNakladka = nakladka.DlaUkladu(_ukladDocelowy)
        _uklad = aktywnaNakladka.Uklad
        _zadanie = zadanie
        _podkladAtlasu = podkladAtlasu
        _obszar = ukladMapy.PrzeliczZasieg(_uklad, zasiegMapy)
        _srodekProbki = If(zadanie Is Nothing, _obszar.Srodek, AtlasPdf.SrodekProbkiSiatki(zadanie, _uklad, _obszar))
        _poczatek = ukladMapy.PrzeliczDo(_uklad, zasiegMapy.LewyGorny)
        _rozstaw.Value = CDec(aktywnaNakladka.Siatka.Rozstaw)
        _polnoc.Value = OgraniczonePrzesuniecie(aktywnaNakladka.Siatka.Poczatkowy.X - _poczatek.X)
        _wschod.Value = OgraniczonePrzesuniecie(aktywnaNakladka.Siatka.Poczatkowy.Y - _poczatek.Y)
        _orientacja.Items.AddRange({"Płaski bok u góry", "Wierzchołek u góry"})
        _orientacja.SelectedIndex = If(aktywnaNakladka.Siatka.WierzcholekUGory, 1, 0)
        _krycie.Value = aktywnaNakladka.Krycie
        _grubosc.Value = CDec(aktywnaNakladka.Grubosc)
        _numery.Checked = aktywnaNakladka.Numeracja

        _ukladCombo.Items.Add(New PozycjaUkladuHeks(_ukladDocelowy, $"Zgodny z mapą ({SiatkaKilometrowa.SkrotUkladu(_ukladDocelowy.Epsg, _ukladDocelowy)})"))
        For Each u In UkladWspolrzednych.Wszystkie.Where(Function(x) Not x.Geograficzny)
            _ukladCombo.Items.Add(New PozycjaUkladuHeks(u, u.Nazwa))
        Next
        If aktywnaNakladka.UkladZgodnyZMapa Then
            _ukladCombo.SelectedIndex = 0
        Else
            Dim idx = _ukladCombo.Items.Cast(Of PozycjaUkladuHeks)().Skip(1).ToList().FindIndex(Function(x) x.Uklad.Epsg = _uklad.Epsg)
            _ukladCombo.SelectedIndex = If(idx >= 0, idx + 1, 0)
        End If

        Dim geometria = TabelaPol()
        DodajPole(geometria, 0, "Układ współrzędnych", _ukladCombo)
        DodajPole(geometria, 1, "Rozstaw środków (m)", _rozstaw)
        DodajPole(geometria, 2, "Orientacja", _orientacja)
        DodajPole(geometria, 3, "Na północ (m)", _polnoc)
        DodajPole(geometria, 4, "Na wschód (m)", _wschod)
        Dim wyglad = TabelaPol()
        DodajPole(wyglad, 0, "Kolor linii", _wybierzKolor)
        UstawKolor(aktywnaNakladka.KolorLinii)
        DodajPole(wyglad, 1, "Grubość linii (px)", _grubosc)
        DodajPole(wyglad, 2, "Krycie linii (%)", _krycie)
        _tryb.Items.AddRange(TrybyMieszaniaSiatek.Nazwy)
        _tryb.SelectedIndex = Math.Clamp(CInt(aktywnaNakladka.TrybMieszania), 0, _tryb.Items.Count - 1)
        DodajPole(wyglad, 3, "Mieszanie", _tryb)
        wyglad.Controls.Add(_numery, 0, 4)
        wyglad.SetColumnSpan(_numery, 2)
        Dim wskazowki As New ToolTip()
        wskazowki.SetToolTip(_grubosc, "Grubość w pikselach arkusza. W atlasie wartość odnosi się do 150 dpi i skaluje się przy zapisie.")
        wskazowki.SetToolTip(_rozstaw, "Odległość w terenie między środkami sąsiednich heksów.")
        AddHandler Disposed, Sub() wskazowki.Dispose()

        Dim opcje = KolumnaOpcji()
        If wlaczenieWArkuszu.HasValue Then
            _wlaczona.Checked = wlaczenieWArkuszu.Value
            opcje.Controls.Add(_wlaczona)
        End If
        opcje.Controls.Add(Grupa("Geometria i położenie", geometria))
        opcje.Controls.Add(Grupa("Wygląd", wyglad))

        _widok.Items.AddRange({"Cały obszar", "Zbliżenie na heksy"})
        _widok.SelectedIndex = 1
        Dim pasekPodgladu As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill, .Margin = Padding.Empty}
        pasekPodgladu.Controls.Add(New Label With {.Text = "Widok", .AutoSize = True, .ForeColor = StylOkien.TekstPomocniczy,
                                                   .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 3, 8, 3)})
        pasekPodgladu.Controls.Add(_widok)
        Dim podglad As New TableLayoutPanel With {.ColumnCount = 1, .RowCount = 4, .Dock = DockStyle.Fill, .Margin = New Padding(12, 0, 0, 0)}
        podglad.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        podglad.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        podglad.RowStyles.Add(New RowStyle(SizeType.Absolute, 26))
        podglad.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        podglad.Controls.Add(pasekPodgladu, 0, 0)
        podglad.Controls.Add(_panel, 0, 1)
        podglad.Controls.Add(_stan, 0, 2)
        podglad.Controls.Add(New Label With {.Text = "Przeciągnij siatkę na mapie, aby zmienić jej położenie.", .AutoSize = True,
                                            .Margin = New Padding(0, 1, 0, 0), .ForeColor = StylOkien.TekstPomocniczy}, 0, 3)

        ZbudujUkladOkna(Me, opcje, podglad)

        For Each pole As NumericUpDown In {_polnoc, _wschod, _krycie, _grubosc}
            AddHandler pole.ValueChanged, Sub() If Not _przenosi Then OdswiezSiatke()
        Next
        AddHandler _ukladCombo.SelectedIndexChanged, AddressOf ZmienUklad
        AddHandler _rozstaw.ValueChanged, Sub()
                                             If _widok.SelectedIndex = 1 Then KolejkujPodklad()
                                             OdswiezSiatke()
                                         End Sub
        AddHandler _orientacja.SelectedIndexChanged, Sub() OdswiezSiatke()
        AddHandler _numery.CheckedChanged, Sub() OdswiezSiatke()
        AddHandler _wlaczona.CheckedChanged, Sub() OdswiezSiatke()
        AddHandler _tryb.SelectedIndexChanged, Sub() OdswiezSiatke()
        AddHandler _wybierzKolor.Click, AddressOf ZmienKolor
        AddHandler _widok.SelectedIndexChanged, Sub() KolejkujPodklad()
        AddHandler _timer.Tick, Async Sub()
                                    _timer.Stop()
                                    Await WczytajPodglad()
                                End Sub
        AddHandler _panel.Paint, AddressOf Rysuj
        AddHandler _panel.MouseDown, Sub(sender, e)
                                         If e.Button = MouseButtons.Left Then _przeciagniecie = e.Location
                                     End Sub
        AddHandler _panel.MouseMove, AddressOf Przesun
        AddHandler _panel.MouseUp, Sub() _przeciagniecie = Nothing
        AddHandler _panel.MouseCaptureChanged, Sub() _przeciagniecie = Nothing
        AddHandler Shown, Sub() KolejkujPodklad()
    End Sub

    Private Sub ZmienUklad(sender As Object, e As EventArgs)
        Dim pozycja = TryCast(_ukladCombo.SelectedItem, PozycjaUkladuHeks)
        If pozycja Is Nothing OrElse pozycja.Uklad.Epsg = _uklad.Epsg Then Return
        Dim obecnyPoczatek = New PunktXY(_poczatek.X + CDbl(_polnoc.Value), _poczatek.Y + CDbl(_wschod.Value))
        Dim nowyPoczatek = _uklad.PrzeliczDo(pozycja.Uklad, obecnyPoczatek)
        _uklad = pozycja.Uklad
        _poczatek = _ukladMapy.PrzeliczDo(_uklad, _zasiegMapy.LewyGorny)
        _obszar = _ukladMapy.PrzeliczZasieg(_uklad, _zasiegMapy)
        _srodekProbki = If(_zadanie Is Nothing, _obszar.Srodek, AtlasPdf.SrodekProbkiSiatki(_zadanie, _uklad, _obszar))
        _zasieg = New Zasieg()
        _przenosi = True
        _polnoc.Value = OgraniczonePrzesuniecie(nowyPoczatek.X - _poczatek.X)
        _wschod.Value = OgraniczonePrzesuniecie(nowyPoczatek.Y - _poczatek.Y)
        _przenosi = False
        KolejkujPodklad()
        OdswiezSiatke()
    End Sub

    Friend Shared Function Domyslna(ukladMapy As UkladWspolrzednych, zasiegMapy As Zasieg) As NakladkaHeksagonalna
        Dim uklad = If(ukladMapy.Geograficzny, UkladWspolrzednych.PL1992, ukladMapy)
        Dim poczatek = ukladMapy.PrzeliczDo(uklad, zasiegMapy.LewyGorny)
        Return New NakladkaHeksagonalna(uklad, New SiatkaHeksagonalna(poczatek, 500, False), False, Color.FromArgb(35, 35, 35), 55, ukladZgodnyZMapa:=True)
    End Function

    Private Shared Function PoleLiczbowe(min As Decimal, maks As Decimal, krok As Decimal, miejsca As Integer) As NumericUpDown
        Return New NumericUpDown With {.Minimum = min, .Maximum = maks, .Increment = krok, .DecimalPlaces = miejsca, .ThousandsSeparator = True}
    End Function

    Private Shared Function OgraniczonePrzesuniecie(wartosc As Double) As Decimal
        Return CDec(Math.Clamp(wartosc, -20000000, 20000000))
    End Function

    Friend Shared Sub UstawStylOkna(okno As Form, tytul As String)
        okno.Text = tytul
        okno.StartPosition = FormStartPosition.CenterParent
        okno.FormBorderStyle = FormBorderStyle.FixedDialog
        okno.MinimizeBox = False
        okno.MaximizeBox = False
        okno.ShowInTaskbar = False
        okno.AutoScaleMode = AutoScaleMode.Font
        okno.ClientSize = New Size(842, 488)
        okno.BackColor = StylOkien.TloDialogu
    End Sub

    Friend Shared Function KolumnaOpcji() As TableLayoutPanel
        Dim kolumna As New TableLayoutPanel With {.ColumnCount = 1, .Dock = DockStyle.Top, .AutoSize = True, .Margin = Padding.Empty}
        kolumna.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Return kolumna
    End Function

    Friend Shared Sub ZbudujUkladOkna(okno As Form, opcje As Control, podglad As Control)
        Dim ok As New Button With {.Text = "Zastosuj", .AutoSize = True, .DialogResult = DialogResult.OK, .MinimumSize = New Size(96, 28)}
        Dim anuluj As New Button With {.Text = "Anuluj", .AutoSize = True, .DialogResult = DialogResult.Cancel, .MinimumSize = New Size(88, 28)}
        StylOkien.StylDialogu(okno, ok)
        okno.AcceptButton = ok
        okno.CancelButton = anuluj
        Dim przyciski As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill, .FlowDirection = FlowDirection.RightToLeft,
                                                    .Margin = New Padding(0, 10, 0, 0), .BackColor = StylOkien.TloStopki}
        przyciski.Controls.AddRange({anuluj, ok})

        Dim ukladOkna As New TableLayoutPanel With {.ColumnCount = 2, .RowCount = 2, .Dock = DockStyle.Fill, .Padding = New Padding(12)}
        ukladOkna.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 315))
        ukladOkna.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        ukladOkna.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        ukladOkna.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        ukladOkna.Controls.Add(opcje, 0, 0)
        ukladOkna.Controls.Add(podglad, 1, 0)
        ukladOkna.Controls.Add(przyciski, 0, 1)
        ukladOkna.SetColumnSpan(przyciski, 2)
        okno.Controls.Add(ukladOkna)
    End Sub

    Friend Shared Function TabelaPol() As TableLayoutPanel
        Dim tabela As New TableLayoutPanel With {.ColumnCount = 2, .Dock = DockStyle.Fill, .AutoSize = True}
        tabela.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 48))
        tabela.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 52))
        Return tabela
    End Function

    Friend Shared Function Grupa(tytul As String, tabela As TableLayoutPanel) As GroupBox
        Dim grupaUstawien As New GroupBox With {.Text = tytul, .AutoSize = True, .Dock = DockStyle.Fill, .Padding = New Padding(8),
                                                 .ForeColor = StylOkien.TekstNaglowka}
        grupaUstawien.Controls.Add(tabela)
        Return grupaUstawien
    End Function

    Friend Shared Sub DodajPole(tabela As TableLayoutPanel, wiersz As Integer, opis As String, pole As Control)
        tabela.RowCount = wiersz + 1
        tabela.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        tabela.Controls.Add(New Label With {.Text = opis, .AutoSize = True, .Anchor = AnchorStyles.Left,
                                            .ForeColor = StylOkien.TekstPomocniczy}, 0, wiersz)
        pole.ForeColor = SystemColors.WindowText
        pole.Anchor = AnchorStyles.Left Or AnchorStyles.Right
        tabela.Controls.Add(pole, 1, wiersz)
    End Sub

    Private Sub ZmienKolor(sender As Object, e As EventArgs)
        Using dialog As New ColorDialog With {.Color = _kolor, .FullOpen = True}
            If dialog.ShowDialog(Me) = DialogResult.OK Then
                UstawKolor(dialog.Color)
                OdswiezSiatke()
            End If
        End Using
    End Sub

    Private Sub UstawKolor(kolor As Color)
        _kolor = kolor
        _wybierzKolor.UseVisualStyleBackColor = False
        _wybierzKolor.BackColor = kolor
        _wybierzKolor.ForeColor = If(0.299 * kolor.R + 0.587 * kolor.G + 0.114 * kolor.B >= 150, Color.Black, Color.White)
        _wybierzKolor.Text = $"#{kolor.R:X2}{kolor.G:X2}{kolor.B:X2}…"
    End Sub

    Private Sub KolejkujPodklad()
        _wersja += 1
        _timer.Stop()
        _timer.Start()
    End Sub

    Private Async Function WczytajPodglad() As Task
        If _wczytywanie OrElse _panel.Width <= 0 OrElse _panel.Height <= 0 Then Return
        _wczytywanie = True
        Dim wersja = _wersja
        Dim szer = _panel.Width, wys = _panel.Height
        Dim calyObszar = _widok.SelectedIndex = 0
        Dim polSzer = Math.Max(_obszar.Szerokosc, _obszar.Wysokosc * szer / wys) * 0.53
        If Not calyObszar Then polSzer = Math.Min(polSzer * 0.55, CDbl(_rozstaw.Value) * 4)
        Dim srodek = If(calyObszar, _obszar.Srodek, _srodekProbki)
        Dim polWys = polSzer * wys / szer
        Dim z As New Zasieg(srodek.X - polWys, srodek.Y - polSzer, srodek.X + polWys, srodek.Y + polSzer)
        Dim probka As Bitmap = Nothing
        Try
            If Not _zasieg.Poprawny Then _zasieg = z
            _stanPodkladu = "Wczytywanie podkładu mapy…"
            OdswiezSiatke()
            If _zadanie IsNot Nothing Then probka = Await Task.Run(Function() AtlasPdf.ProbkaPodkladu(_zadanie, z, _uklad, szer, wys))
            If probka Is Nothing AndAlso _podkladAtlasu IsNot Nothing AndAlso Not IsDisposed AndAlso wersja = _wersja Then
                Dim podklad = Await _podkladAtlasu()
                If podklad.HasValue Then
                    Using obrazAtlasu As Bitmap = podklad.Value.Obraz
                        If Not IsDisposed AndAlso wersja = _wersja Then
                            probka = Await Task.Run(Function() AtlasPdf.ProbkaPodkladu(_zadanie, z, _uklad, szer, wys, podklad))
                        End If
                    End Using
                End If
            End If
            If IsDisposed OrElse wersja <> _wersja Then Return
            _obraz?.Dispose()
            _obraz = probka
            probka = Nothing
            _zasieg = z
            _stanPodkladu = If(_obraz Is Nothing, "Brak podkładu w tym widoku. Sprawdź, czy mapa jest pobrana.", "")
            OdswiezSiatke()
        Catch ex As Exception
            If Not IsDisposed AndAlso wersja = _wersja Then
                _stanPodkladu = "Nie udało się wyświetlić podkładu. " & OpisBledu.Z(ex)
                OdswiezSiatke()
            End If
        Finally
            probka?.Dispose()
            _wczytywanie = False
            If Not IsDisposed AndAlso wersja <> _wersja Then _timer.Start()
        End Try
    End Function

    Private Sub OdswiezSiatke()
        Dim komunikat = _stanPodkladu
        If komunikat = "" AndAlso _zasieg.Poprawny AndAlso _wlaczona.Checked Then
            Dim rozstawPx = CDbl(_rozstaw.Value) / _zasieg.Szerokosc * _panel.Width
            If rozstawPx < 5 Then
                komunikat = "Siatka jest za gęsta w tym widoku. Wybierz zbliżenie."
            ElseIf _numery.Checked AndAlso rozstawPx < 37 Then
                komunikat = "Zbliż widok, aby zobaczyć numery heksów."
            End If
        End If
        _stan.Text = komunikat
        _stan.ForeColor = If(komunikat.StartsWith("Brak", StringComparison.Ordinal) OrElse komunikat.StartsWith("Nie udało", StringComparison.Ordinal),
                            StylOkien.OstrzezenieTekst, StylOkien.TekstPomocniczy)
        _panel.Invalidate()
    End Sub

    Private Sub Rysuj(sender As Object, e As PaintEventArgs)
        If Not _zasieg.Poprawny Then Return
        Dim w = _panel.ClientSize.Width, h = _panel.ClientSize.Height
        If w <= 0 OrElse h <= 0 Then Return
        Dim rysujSiatke = _wlaczona.Checked AndAlso CDbl(_rozstaw.Value) / _zasieg.Szerokosc * w >= 5
        Dim siatka = Wynik
        Dim naObraz As Func(Of PunktXY, PointF) =
            Function(p) New PointF(CSng((p.Y - _zasieg.YLewy) / _zasieg.Szerokosc * w),
                                   CSng((_zasieg.XGora - p.X) / _zasieg.Wysokosc * h))
        Dim zObrazu As Func(Of Double, Double, PunktXY) =
            Function(x, y) New PunktXY(_zasieg.XGora - y * _zasieg.Wysokosc / h,
                                        _zasieg.YLewy + x * _zasieg.Szerokosc / w)
        If rysujSiatke AndAlso _obraz IsNot Nothing AndAlso siatka.TrybMieszania <> TrybMieszania.Zwykly Then
            Using podglad As New Bitmap(w, h)
                Using g = Graphics.FromImage(podglad)
                    g.Clear(_panel.BackColor)
                    g.DrawImage(_obraz, _panel.ClientRectangle)
                End Using
                siatka.Naloz(podglad, _uklad, naObraz, zObrazu)
                e.Graphics.DrawImageUnscaled(podglad, 0, 0)
            End Using
        Else
            If _obraz IsNot Nothing Then e.Graphics.DrawImage(_obraz, _panel.ClientRectangle)
            If rysujSiatke Then siatka.Rysuj(e.Graphics, _panel.ClientRectangle, _uklad, naObraz, zObrazu)
        End If
    End Sub

    Private Sub Przesun(sender As Object, e As MouseEventArgs)
        If Not _przeciagniecie.HasValue OrElse e.Button <> MouseButtons.Left OrElse Not _zasieg.Poprawny Then Return
        Dim ostatni = _przeciagniecie.Value
        _przeciagniecie = e.Location
        _przenosi = True
        _wschod.Value = OgraniczonePrzesuniecie(CDbl(_wschod.Value) + (e.X - ostatni.X) * _zasieg.Szerokosc / _panel.Width)
        _polnoc.Value = OgraniczonePrzesuniecie(CDbl(_polnoc.Value) - (e.Y - ostatni.Y) * _zasieg.Wysokosc / _panel.Height)
        _przenosi = False
        OdswiezSiatke()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _timer.Dispose()
            _obraz?.Dispose()
            _obraz = Nothing
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class

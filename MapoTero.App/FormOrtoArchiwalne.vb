'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.
'
'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.
'
'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Option Strict On
Option Explicit On
Option Infer On

Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>
''' Narzędzie wyboru historycznych ortofotomap z Geoportalu (GUGiK):
''' bada dla zaznaczonego obszaru dostępne naloty w usłudze WFS skorowidzów, oblicza pokrycie obszaru,
''' wyświetla podgląd w stałej skali z usług WMS-T (z przesuwaniem kadru i porównaniem Przed / Po)
''' i pozwala dodać wybrane roczniki do listy warstw lub pobrać linki do oryginalnych arkuszy GeoTIFF.
''' </summary>
Public Class FormOrtoArchiwalne
    Inherits Form

    Private Const BokPodgladu As Integer = PodgladWarstwSilnik.BokProbki

    Private ReadOnly _zasieg1992 As Zasieg
    Private ReadOnly _opisObszaru As String
    Private ReadOnly _limitCzasuSekundy As Integer
    Private ReadOnly _wybraneWarstwy As New List(Of WarstwaWybrana)()
    Private _zastapIstniejace As Boolean = False

    Private ReadOnly _fontBold As Font
    Private ReadOnly _fontZoom As Font
    Private ReadOnly _fontEtykiety As Font

    Private ReadOnly _silnikPodgladu As New PodgladWarstwSilnik() With {.Bok = BokPodgladu}
    Private ReadOnly _poziomyZoomu As Double() = {1.0, 2.0, 4.0}
    Private Const IndeksZoomu1do1 As Integer = 0
    Private _indeksZoomu As Integer = IndeksZoomu1do1
    Private _bazaPodgladu As Bitmap
    Private _wczytywaniePodgladu As Boolean = False
    Private _tekstBrakuWmsPodgladu As String = ""

    ' Przesuwanie kadru myszą i stała skala podglądu
    Private _przeciaganie As Boolean = False
    Private _punktStartPrzeciagania As Point
    Private _bazaPrzeciagania As Point = Point.Empty
    Private _deltaPrzeciagania As Point = Point.Empty
    Private _wlasnyPunktPodgladu As PunktXY? = Nothing
    Private _ostatniPikselPodgladu As Double = 0.5
    Private _ustawianieZakresu As Boolean = False

    ' Porównanie Przed / Po dwóch roczników
    Private _wariantPorownania As WariantOrtoArchiwalnej = Nothing
    Private _bazaPorownania As Bitmap = Nothing
    Private _podgladPrawymPrzyciskiem As Boolean = False

    Private _wynikBadania As WynikBadaniaOrtoArchiwalnych
    Private _wypelnianieListy As Boolean = False
    Private _ctsWfs As CancellationTokenSource
    Private _ctsPodglad As CancellationTokenSource
    Private _ctsData As CancellationTokenSource

    Private ReadOnly _lblObszar As New Label()
    Private ReadOnly _chkPokazBezWms As New CheckBox()
    Private ReadOnly _btnOdswiezListe As New Button()
    Private ReadOnly _lvwNaloty As New ListView()
    Private ReadOnly _lblStatus As New Label()

    Private ReadOnly _lblNaglowekPodgladu As New Label()
    Private ReadOnly _picPodglad As New PictureBox()
    Private ReadOnly _btnZoomMinus As New Button()
    Private ReadOnly _btnZoomReset As New Button()
    Private ReadOnly _btnZoomPlus As New Button()
    Private ReadOnly _lblZoom As New Label()
    Private ReadOnly _btnOdswiezPodglad As New Button()
    Private ReadOnly _lblZakres As New Label()
    Private ReadOnly _cmbZakresPodgladu As New ComboBox()
    Private ReadOnly _btnPorownaj As New Button()
    Private ReadOnly _trkPorownaj As New TrackBar()
    Private ReadOnly _lblSzczegoly As New Label()
    Private ReadOnly _btnLinkiGeoTiff As New Button()
    Private ReadOnly _mnuLinkiGeoTiff As New ContextMenuStrip()

    Private ReadOnly _btnZastap As New Button()
    Private ReadOnly _btnDodaj As New Button()
    Private ReadOnly _btnZamknij As New Button()
    Private ReadOnly _podpowiedz As New ToolTip() With {.InitialDelay = 450, .ReshowDelay = 450, .AutoPopDelay = 15000}

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property WybraneWarstwy As List(Of WarstwaWybrana)
        Get
            Return _wybraneWarstwy
        End Get
    End Property

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property ZastapIstniejace As Boolean
        Get
            Return _zastapIstniejace
        End Get
    End Property

    ''' <summary>Liczba warstw na liście „Wybrane warstwy” okna głównego - „Zastąp warstwy” pyta, gdy lista nie jest pusta.</summary>
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property LiczbaBiezacychWarstw As Integer

    Public Sub New(zasieg1992 As Zasieg, opisObszaru As String, Optional limitCzasuSekundy As Integer = 60)
        _zasieg1992 = zasieg1992
        _opisObszaru = If(String.IsNullOrWhiteSpace(opisObszaru), "bieżący obszar", opisObszaru.Trim())
        _limitCzasuSekundy = Math.Max(15, limitCzasuSekundy)

        _fontBold = New Font(Font, FontStyle.Bold)
        _fontZoom = New Font(Font.FontFamily, 10.0!, FontStyle.Bold)
        _fontEtykiety = New Font(Font.FontFamily, 8.25!, FontStyle.Bold)

        Text = "Historyczne ortofotomapy (Geoportal)"
        StartPosition = FormStartPosition.CenterParent
        ShowInTaskbar = False
        MinimizeBox = False
        MaximizeBox = True

        Const Margines As Integer = 12
        Const SzerokoscListy As Integer = 560
        Const WysokoscPrzycisku As Integer = 28
        Dim lewa As Integer = Margines
        Dim prawa As Integer = lewa + SzerokoscListy + Margines
        Dim koniecPrawej As Integer = prawa + BokPodgladu
        Dim goraFiltru As Integer = 34
        Dim goraTresci As Integer = 58
        Dim goraZoomu As Integer = goraTresci + BokPodgladu + 6
        Dim goraZakresu As Integer = goraZoomu + 32
        Dim goraPorownania As Integer = goraZakresu + 29
        Dim goraSzczegolow As Integer = goraPorownania + 47
        Dim goraGeoTiff As Integer = goraSzczegolow + 88
        Dim dolnyPasek As Integer = goraGeoTiff + 38
        ClientSize = New Size(koniecPrawej + Margines, dolnyPasek + WysokoscPrzycisku + Margines)
        MinimumSize = Size

        _lblObszar.Location = New Point(lewa, 10)
        _lblObszar.Size = New Size(SzerokoscListy - 110, 20)
        _lblObszar.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        _lblObszar.AutoEllipsis = True
        _lblObszar.Font = _fontBold
        _lblObszar.Text = "Badany obszar: " & _opisObszaru
        Controls.Add(_lblObszar)

        _btnOdswiezListe.Location = New Point(lewa + SzerokoscListy - 104, 6)
        _btnOdswiezListe.Size = New Size(104, 26)
        _btnOdswiezListe.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _btnOdswiezListe.Text = "Odśwież listę"
        _podpowiedz.SetToolTip(_btnOdswiezListe, "Ponownie odpytuje skorowidz WFS Geoportalu dla badanego obszaru.")
        AddHandler _btnOdswiezListe.Click, Async Sub(s, e) Await ZaladujWariantyAsync()
        Controls.Add(_btnOdswiezListe)

        _chkPokazBezWms.Location = New Point(lewa, goraFiltru)
        _chkPokazBezWms.Size = New Size(SzerokoscListy, 22)
        _chkPokazBezWms.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        _chkPokazBezWms.Checked = True
        _chkPokazBezWms.Text = "Pokaż też archiwalia tylko w plikach GeoTIFF (sprzed 1995 r. i CIR)"
        AddHandler _chkPokazBezWms.CheckedChanged, Sub(s, e) WypelnijListe()
        Controls.Add(_chkPokazBezWms)

        _lvwNaloty.Location = New Point(lewa, goraTresci)
        _lvwNaloty.Size = New Size(SzerokoscListy, dolnyPasek - goraTresci - 46)
        _lvwNaloty.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        _lvwNaloty.View = View.Details
        _lvwNaloty.FullRowSelect = True
        _lvwNaloty.GridLines = True
        _lvwNaloty.CheckBoxes = True
        _lvwNaloty.HideSelection = False
        _lvwNaloty.MultiSelect = False
        _lvwNaloty.Columns.Add("Rok", LogicalToDeviceUnits(68))
        _lvwNaloty.Columns.Add("Piksel", LogicalToDeviceUnits(62))
        _lvwNaloty.Columns.Add("Barwa", LogicalToDeviceUnits(52))
        _lvwNaloty.Columns.Add("Pokrycie", LogicalToDeviceUnits(66))
        _lvwNaloty.Columns.Add("Dostępność", LogicalToDeviceUnits(146))
        _lvwNaloty.Columns.Add("Źródło", LogicalToDeviceUnits(142))
        AddHandler _lvwNaloty.SelectedIndexChanged, AddressOf LvwNaloty_SelectedIndexChanged
        AddHandler _lvwNaloty.ItemCheck, AddressOf LvwNaloty_ItemCheck
        AddHandler _lvwNaloty.DoubleClick, AddressOf LvwNaloty_DoubleClick
        Controls.Add(_lvwNaloty)

        _lblStatus.Location = New Point(lewa, _lvwNaloty.Bottom + 6)
        _lblStatus.Size = New Size(SzerokoscListy, 34)
        _lblStatus.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        _lblStatus.ForeColor = SystemColors.ControlDarkDark
        _lblStatus.Text = "Przygotowanie zapytania do skorowidza Geoportalu…"
        Controls.Add(_lblStatus)

        _lblNaglowekPodgladu.Location = New Point(prawa, goraFiltru)
        _lblNaglowekPodgladu.Size = New Size(BokPodgladu, 20)
        _lblNaglowekPodgladu.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _lblNaglowekPodgladu.TextAlign = ContentAlignment.BottomLeft
        _lblNaglowekPodgladu.Text = "Podgląd (przeciągnij, aby przesunąć kadr):"
        Controls.Add(_lblNaglowekPodgladu)

        _picPodglad.Location = New Point(prawa, goraTresci)
        _picPodglad.Size = New Size(BokPodgladu, BokPodgladu)
        _picPodglad.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _picPodglad.BorderStyle = BorderStyle.FixedSingle
        _picPodglad.BackColor = Color.White
        _picPodglad.SizeMode = PictureBoxSizeMode.CenterImage
        _picPodglad.Cursor = Cursors.Hand
        AddHandler _picPodglad.MouseEnter, Sub(s, e) _picPodglad.Focus()
        AddHandler _picPodglad.MouseWheel, AddressOf Podglad_MouseWheel
        AddHandler _picPodglad.MouseDown, AddressOf Podglad_MouseDown
        AddHandler _picPodglad.MouseMove, AddressOf Podglad_MouseMove
        AddHandler _picPodglad.MouseUp, AddressOf Podglad_MouseUp
        AddHandler _picPodglad.Paint, AddressOf RysujStanPodgladu
        _podpowiedz.SetToolTip(_picPodglad, "Lewy przycisk: przesuwaj kadr. Kółko myszy: przybliż/oddal. Prawy przycisk (przy porównaniu): chwilowy podgląd przypiętego roku.")
        Controls.Add(_picPodglad)

        _btnZoomMinus.Location = New Point(prawa, goraZoomu)
        _btnZoomMinus.Size = New Size(26, 26)
        _btnZoomMinus.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _btnZoomMinus.Text = "−"
        _btnZoomMinus.Font = _fontZoom
        _btnZoomMinus.Enabled = False
        _podpowiedz.SetToolTip(_btnZoomMinus, "Oddal lupę")
        AddHandler _btnZoomMinus.Click, Sub(s, e) ZmienZoom(-1)
        Controls.Add(_btnZoomMinus)

        _btnZoomReset.Location = New Point(_btnZoomMinus.Right + 4, goraZoomu)
        _btnZoomReset.Size = New Size(44, 26)
        _btnZoomReset.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _btnZoomReset.Text = "1:1"
        _btnZoomReset.Enabled = False
        _podpowiedz.SetToolTip(_btnZoomReset, "Skala 1:1 i powrót na środek badanego obszaru")
        AddHandler _btnZoomReset.Click, AddressOf BtnZoomReset_Click
        Controls.Add(_btnZoomReset)

        _btnZoomPlus.Location = New Point(_btnZoomReset.Right + 4, goraZoomu)
        _btnZoomPlus.Size = New Size(26, 26)
        _btnZoomPlus.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _btnZoomPlus.Text = "+"
        _btnZoomPlus.Font = _fontZoom
        _btnZoomPlus.Enabled = False
        _podpowiedz.SetToolTip(_btnZoomPlus, "Przybliż lupę (×2 / ×4)")
        AddHandler _btnZoomPlus.Click, Sub(s, e) ZmienZoom(1)
        Controls.Add(_btnZoomPlus)

        _lblZoom.Location = New Point(_btnZoomPlus.Right + 6, goraZoomu)
        _lblZoom.Size = New Size(44, 26)
        _lblZoom.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _lblZoom.TextAlign = ContentAlignment.MiddleLeft
        _lblZoom.ForeColor = SystemColors.ControlDarkDark
        _lblZoom.Text = "100%"
        Controls.Add(_lblZoom)

        _btnOdswiezPodglad.Size = New Size(116, 26)
        _btnOdswiezPodglad.Location = New Point(koniecPrawej - _btnOdswiezPodglad.Width, goraZoomu)
        _btnOdswiezPodglad.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _btnOdswiezPodglad.Text = "Odśwież podgląd"
        _btnOdswiezPodglad.Enabled = False
        AddHandler _btnOdswiezPodglad.Click, Sub(s, e) OdswiezPodgladWybranego(wymus:=True)
        Controls.Add(_btnOdswiezPodglad)

        _lblZakres.Location = New Point(prawa, goraZakresu + 3)
        _lblZakres.Size = New Size(50, 18)
        _lblZakres.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _lblZakres.Text = "Zakres:"
        Controls.Add(_lblZakres)

        _cmbZakresPodgladu.Location = New Point(prawa + 54, goraZakresu)
        _cmbZakresPodgladu.Size = New Size(BokPodgladu - 54, 23)
        _cmbZakresPodgladu.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _cmbZakresPodgladu.DropDownStyle = ComboBoxStyle.DropDownList
        _cmbZakresPodgladu.Items.AddRange(New Object() {
            "Cały obszar",
            "~300 m (1,0 m/px)",
            "~150 m (0,5 m/px)",
            "~75 m (0,25 m/px)",
            "Natywny (jak wybrany nalot)"
        })
        _ustawianieZakresu = True
        _cmbZakresPodgladu.SelectedIndex = CInt(OrtoArchiwalne.DomyslnyTrybPodgladu(_zasieg1992))
        _ustawianieZakresu = False
        _podpowiedz.SetToolTip(_cmbZakresPodgladu, "Stała skala podglądu utrzymuje wspólny kadr i bufor przy przełączaniu kolejnych lat.")
        AddHandler _cmbZakresPodgladu.SelectedIndexChanged, AddressOf CmbZakresPodgladu_SelectedIndexChanged
        Controls.Add(_cmbZakresPodgladu)

        _btnPorownaj.Location = New Point(prawa, goraPorownania)
        _btnPorownaj.Size = New Size(152, 26)
        _btnPorownaj.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _btnPorownaj.Text = "Przypnij do porównania"
        _btnPorownaj.Enabled = False
        _podpowiedz.SetToolTip(_btnPorownaj, "Przypina bieżący rocznik jako punkt odniesienia do porównania Przed / Po z innym rokiem.")
        AddHandler _btnPorownaj.Click, AddressOf BtnPorownaj_Click
        Controls.Add(_btnPorownaj)

        Dim lblPorownaj As New Label With {.Text = "Podział porównania", .AutoSize = True,
                                           .Location = New Point(_btnPorownaj.Right + 4, goraPorownania),
                                           .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
        Controls.Add(lblPorownaj)
        _trkPorownaj.Location = New Point(lblPorownaj.Left, goraPorownania + 16)
        _trkPorownaj.Size = New Size(BokPodgladu - _btnPorownaj.Width - 4, 24)
        _trkPorownaj.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _trkPorownaj.Minimum = 0
        _trkPorownaj.Maximum = 100
        _trkPorownaj.Value = 50
        _trkPorownaj.TickStyle = TickStyle.None
        _trkPorownaj.AutoSize = False
        _trkPorownaj.Enabled = False
        _trkPorownaj.AccessibleName = lblPorownaj.Text
        _podpowiedz.SetToolTip(_trkPorownaj, "Suwak podziału Przed / Po (lewa strona: przypięty rok, prawa strona: bieżący rok).")
        AddHandler _trkPorownaj.ValueChanged, Sub(s, e) ZastosujZoomDoPodgladu()
        Controls.Add(_trkPorownaj)

        _lblSzczegoly.Location = New Point(prawa, goraSzczegolow)
        _lblSzczegoly.Size = New Size(BokPodgladu, 82)
        _lblSzczegoly.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Right
        _lblSzczegoly.Text = "Wybierz rocznik z listy, aby zobaczyć szczegóły."
        Controls.Add(_lblSzczegoly)

        _btnLinkiGeoTiff.Location = New Point(prawa, goraGeoTiff)
        _btnLinkiGeoTiff.Size = New Size(BokPodgladu, 28)
        _btnLinkiGeoTiff.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        _btnLinkiGeoTiff.Text = "Linki GeoTIFF…"
        _btnLinkiGeoTiff.Enabled = False
        _podpowiedz.SetToolTip(_btnLinkiGeoTiff, "Otwórz w przeglądarce lub skopiuj linki do oryginalnych arkuszy GeoTIFF z PZGiK.")
        AddHandler _btnLinkiGeoTiff.Click, AddressOf BtnLinkiGeoTiff_Click
        Controls.Add(_btnLinkiGeoTiff)

        Dim mnuOtworz As New ToolStripMenuItem("Otwórz arkusze GeoTIFF w przeglądarce")
        AddHandler mnuOtworz.Click, AddressOf OtworzLinkiGeoTiff_Click
        Dim mnuKopiuj As New ToolStripMenuItem("Kopiuj linki i godła do schowka")
        AddHandler mnuKopiuj.Click, AddressOf KopiujLinkiGeoTiff_Click
        _mnuLinkiGeoTiff.Items.Add(mnuOtworz)
        _mnuLinkiGeoTiff.Items.Add(mnuKopiuj)

        _btnZamknij.Size = New Size(86, WysokoscPrzycisku)
        _btnZamknij.Location = New Point(koniecPrawej - _btnZamknij.Width, dolnyPasek)
        _btnZamknij.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        _btnZamknij.Text = "Zamknij"
        _btnZamknij.DialogResult = DialogResult.Cancel
        Controls.Add(_btnZamknij)

        _btnDodaj.Size = New Size(188, WysokoscPrzycisku)
        _btnDodaj.Location = New Point(_btnZamknij.Left - 8 - _btnDodaj.Width, dolnyPasek)
        _btnDodaj.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        _btnDodaj.Text = "Dodaj do wybranych warstw"
        _btnDodaj.Enabled = False
        AddHandler _btnDodaj.Click, Sub(s, e) ZatwierdzWybor(zastap:=False)
        Controls.Add(_btnDodaj)

        _btnZastap.Size = New Size(130, WysokoscPrzycisku)
        _btnZastap.Location = New Point(_btnDodaj.Left - 8 - _btnZastap.Width, dolnyPasek)
        _btnZastap.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        _btnZastap.Text = "Zastąp warstwy"
        _btnZastap.Enabled = False
        _podpowiedz.SetToolTip(_btnZastap, "Czyści bieżącą listę warstw w oknie głównym i wstawia wybrane ortofotomapy.")
        AddHandler _btnZastap.Click, Sub(s, e) ZatwierdzWybor(zastap:=True)
        Controls.Add(_btnZastap)

        AcceptButton = _btnDodaj
        CancelButton = _btnZamknij
        StylOkien.StylDialogu(Me, _btnDodaj, pokazIkone:=True)

        SuspendLayout()
        AutoScaleDimensions = New SizeF(96.0!, 96.0!)
        AutoScaleMode = AutoScaleMode.Dpi
        ResumeLayout(True)
        PomocProgramu.ZamykanieKlawiszemEsc(Me)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        PomocProgramu.DodajPrzyciskPomocy(Me, TematPomocy.OrtoArchiwalne)
        _silnikPodgladu.Bok = _picPodglad.ClientSize.Width
        Dim roboczy = Screen.FromControl(Me).WorkingArea
        If Width > roboczy.Width OrElse Height > roboczy.Height Then
            'Prawy podgląd i dolne przyciski mają pozostać dostępne przez przewijanie.
            For Each kontrolka As Control In Controls
                kontrolka.Anchor = AnchorStyles.Top Or AnchorStyles.Left
            Next
            MinimumSize = New Size(Math.Min(Width, roboczy.Width), Math.Min(Height, roboczy.Height))
            PomocProgramu.DopasujDoEkranu(Me)
        End If
    End Sub

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        If Form1.TrybTestowyBezSieci Then
            _lblStatus.Text = "Tryb bez sieci — pominięto pobieranie skorowidza."
            Return
        End If
        Await ZaladujWariantyAsync()
    End Sub

    Private Async Function ZaladujWariantyAsync() As Task
        _ctsWfs?.Cancel()
        _ctsWfs?.Dispose()
        Dim cts As New CancellationTokenSource()
        _ctsWfs = cts

        _btnOdswiezListe.Enabled = False
        _lvwNaloty.Enabled = False
        _lblStatus.ForeColor = SystemColors.ControlDarkDark
        _lblStatus.Text = "Pobieranie listy roczników ze skorowidza Geoportalu…"
        UaktualnijPrzyciskiWyboru()

        Try
            Dim postep = New Progress(Of String)(Sub(kom)
                                                     If Not IsDisposed AndAlso _ctsWfs Is cts AndAlso Not cts.IsCancellationRequested Then
                                                         _lblStatus.Text = kom
                                                     End If
                                                 End Sub)
            Dim wynik = Await KlientOrtoArchiwalnych.PobierzWariantyAsync(_zasieg1992, cts.Token, postep, Math.Min(_limitCzasuSekundy, 30))
            If IsDisposed OrElse cts.IsCancellationRequested OrElse _ctsWfs IsNot cts Then Return

            _wynikBadania = wynik
            OdpnijPorownanie(odswiez:=False)
            WypelnijListe()
        Catch ex As OperationCanceledException
        Catch ex As Exception
            If Not IsDisposed AndAlso _ctsWfs Is cts Then
                _lblStatus.ForeColor = StylOkien.BladTekst
                _lblStatus.Text = "Nie udało się pobrać skorowidza: " & OpisBledu.Z(ex)
            End If
        Finally
            If _ctsWfs Is cts Then
                _ctsWfs = Nothing
            End If
            cts.Dispose()
            If Not IsDisposed Then
                _btnOdswiezListe.Enabled = True
                _lvwNaloty.Enabled = True
            End If
        End Try
    End Function

    Private Sub WypelnijListe()
        _wypelnianieListy = True
        _lvwNaloty.BeginUpdate()
        Try
            _lvwNaloty.Items.Clear()
            If _wynikBadania Is Nothing Then Return
            Dim pokazBezWms = _chkPokazBezWms.Checked
            For Each w In _wynikBadania.Warianty
                If Not pokazBezWms AndAlso Not w.ObslugiwaneWms Then Continue For
                Dim item As New ListViewItem(w.Rok.ToString("0000", CultureInfo.InvariantCulture)) With {.Tag = w}
                item.SubItems.Add(w.OpisPiksela)
                item.SubItems.Add(w.Kolor)
                item.SubItems.Add(w.PokrycieProcent.ToString(CultureInfo.InvariantCulture) & " %")
                item.SubItems.Add(w.OpisDostepnosci)
                item.SubItems.Add(w.ZrodloDanych)
                If Not w.ObslugiwaneWms Then
                    item.ForeColor = SystemColors.GrayText
                ElseIf w.PokrycieProcent < 100 Then
                    item.ForeColor = StylOkien.OstrzezenieTekst
                End If
                _lvwNaloty.Items.Add(item)
            Next
        Finally
            _lvwNaloty.EndUpdate()
            _wypelnianieListy = False
        End Try

        If _lvwNaloty.Items.Count > 0 Then
            _lvwNaloty.Items(0).Selected = True
            _lvwNaloty.Items(0).Focused = True
        Else
            AktualizujSzczegoly(Nothing)
        End If

        AktualizujStatusPoZaladowaniu()
        UaktualnijPrzyciskiWyboru()
    End Sub

    Private Sub AktualizujStatusPoZaladowaniu()
        If _wynikBadania Is Nothing Then Return
        Dim razem = _wynikBadania.Warianty.Count
        Dim zWms = _wynikBadania.Warianty.Where(Function(v) v.ObslugiwaneWms).Count()
        If razem = 0 Then
            _lblStatus.ForeColor = StylOkien.OstrzezenieTekst
            _lblStatus.Text = "Dla badanego obszaru nie znaleziono żadnych arkuszy ortofotomapy w skorowidzu WFS."
            Return
        End If
        Dim ostrz = If(_wynikBadania.Ostrzezenia.Count > 0, " " & _wynikBadania.Ostrzezenia(0), "")
        _lblStatus.ForeColor = If(_wynikBadania.Ostrzezenia.Count > 0, StylOkien.OstrzezenieTekst, SystemColors.ControlDarkDark)
        _lblStatus.Text = "Znaleziono " & razem & " wariantów (" & zWms & " dostępnych w WMS-T). Zaznacz pola wyboru dla kilku lat lub wybierz jeden wiersz." & ostrz
    End Sub

    Private Function WybranyWariantListy() As WariantOrtoArchiwalnej
        If _lvwNaloty.SelectedItems.Count = 0 Then Return Nothing
        Return TryCast(_lvwNaloty.SelectedItems(0).Tag, WariantOrtoArchiwalnej)
    End Function

    Private Function ZaznaczoneCheckboxyWms() As List(Of WariantOrtoArchiwalnej)
        Dim lista As New List(Of WariantOrtoArchiwalnej)()
        For Each item As ListViewItem In _lvwNaloty.CheckedItems
            Dim w = TryCast(item.Tag, WariantOrtoArchiwalnej)
            If w IsNot Nothing AndAlso w.ObslugiwaneWms Then lista.Add(w)
        Next
        Return lista
    End Function

    Private Function ZaznaczoneWariantyWms() As List(Of WariantOrtoArchiwalnej)
        Dim lista = ZaznaczoneCheckboxyWms()
        If lista.Count = 0 Then
            Dim podswietlony = WybranyWariantListy()
            If podswietlony IsNot Nothing AndAlso podswietlony.ObslugiwaneWms Then
                lista.Add(podswietlony)
            End If
        End If
        Return lista
    End Function

    Private Sub UaktualnijPrzyciskiWyboru()
        Dim zaznaczone = ZaznaczoneCheckboxyWms().Count
        Dim wybrane = ZaznaczoneWariantyWms().Count
        If zaznaczone > 0 Then
            _btnDodaj.Text = "Dodaj zaznaczone (" & zaznaczone & ")"
            _btnZastap.Text = "Zastąp (" & zaznaczone & ")"
        Else
            _btnDodaj.Text = "Dodaj do wybranych warstw"
            _btnZastap.Text = "Zastąp warstwy"
        End If
        _btnDodaj.Enabled = wybrane > 0
        _btnZastap.Enabled = wybrane > 0

        Dim biezacy = WybranyWariantListy()
        _btnPorownaj.Enabled = (_wariantPorownania IsNot Nothing) OrElse (biezacy IsNot Nothing AndAlso biezacy.ObslugiwaneWms)
    End Sub

    Private Sub LvwNaloty_ItemCheck(sender As Object, e As ItemCheckEventArgs)
        If _wypelnianieListy Then Exit Sub
        If e.Index < 0 OrElse e.Index >= _lvwNaloty.Items.Count Then Exit Sub
        Dim w = TryCast(_lvwNaloty.Items(e.Index).Tag, WariantOrtoArchiwalnej)
        If w IsNot Nothing AndAlso Not w.ObslugiwaneWms AndAlso e.NewValue = CheckState.Checked Then
            e.NewValue = CheckState.Unchecked
            _lblStatus.ForeColor = StylOkien.OstrzezenieTekst
            _lblStatus.Text = "Naloty sprzed 1995 r. oraz CIR nie są udostępniane przez WMS-T — pobierz je przez przycisk 'Linki GeoTIFF…' po prawej."
            Exit Sub
        End If
        BeginInvoke(New Action(AddressOf UaktualnijPrzyciskiWyboru))
    End Sub

    Private Sub LvwNaloty_SelectedIndexChanged(sender As Object, e As EventArgs)
        Dim w = WybranyWariantListy()
        AktualizujSzczegoly(w)
        UaktualnijPrzyciskiWyboru()
        OdswiezPodgladWybranego(wymus:=False)
        If w IsNot Nothing AndAlso w.ObslugiwaneWms AndAlso Not w.WysokaRozdzielczoscWms AndAlso String.IsNullOrEmpty(w.DataAktualnosci) Then
            PobierzDateWybranegoAsync(w)
        End If
    End Sub

    Private Sub LvwNaloty_DoubleClick(sender As Object, e As EventArgs)
        ' Szybkie klikanie w pole wyboru wywołuje czasem DoubleClick — ignorujemy je, by nie zamykać okna.
        Dim pt = _lvwNaloty.PointToClient(Control.MousePosition)
        Dim hit = _lvwNaloty.HitTest(pt)
        If hit.Location = ListViewHitTestLocations.StateImage Then Exit Sub

        Dim w = WybranyWariantListy()
        If w Is Nothing Then Exit Sub
        If Not w.ObslugiwaneWms Then
            If _btnLinkiGeoTiff.Enabled Then BtnLinkiGeoTiff_Click(_btnLinkiGeoTiff, EventArgs.Empty)
            Exit Sub
        End If
        ZatwierdzWybor(zastap:=False)
    End Sub

    Private Sub AktualizujSzczegoly(w As WariantOrtoArchiwalnej)
        If w Is Nothing Then
            _lblSzczegoly.Text = "Wybierz rocznik z listy, aby zobaczyć szczegóły."
            _btnLinkiGeoTiff.Text = "Linki GeoTIFF…"
            _btnLinkiGeoTiff.Enabled = False
            _btnOdswiezPodglad.Enabled = False
            Return
        End If

        Dim sb As New StringBuilder()
        sb.Append(w.NazwaWyswietlana)
        If Not String.IsNullOrWhiteSpace(w.DataAktualnosci) Then
            sb.Append(" | data: ").Append(w.DataAktualnosci)
        End If
        sb.AppendLine()
        sb.Append("Pokrycie obszaru: ").Append(w.PokrycieProcent).Append("%")
        If w.PokrycieProcent < 100 AndAlso w.ObslugiwaneWms Then
            sb.Append(" (WMS uzupełni brakujące fragmenty starszym zdjęciem)")
        End If
        sb.AppendLine()
        Dim liczbaLinkow = w.Arkusze.Where(Function(a) OrtoArchiwalne.CzyBezpiecznyUrlHttp(a.UrlDoPobrania)).Count()
        sb.Append("Arkusze w skorowidzu: ").Append(w.LiczbaArkuszy)
        If w.SumaRozmiaruMb > 0 Then
            sb.Append(" (ok. ").Append(w.SumaRozmiaruMb.ToString("0.#", CultureInfo.GetCultureInfo("pl-PL"))).Append(" MB)")
        End If
        If Not String.IsNullOrWhiteSpace(w.ZrodloDanych) Then
            sb.Append(" | ").Append(w.ZrodloDanych)
        End If

        _lblSzczegoly.Text = sb.ToString()
        _btnLinkiGeoTiff.Text = If(liczbaLinkow > 0, "Linki GeoTIFF (" & liczbaLinkow & ")…", "Linki GeoTIFF (brak)")
        _btnLinkiGeoTiff.Enabled = liczbaLinkow > 0
        _btnOdswiezPodglad.Enabled = w.ObslugiwaneWms
    End Sub

    Private Async Sub PobierzDateWybranegoAsync(w As WariantOrtoArchiwalnej)
        _ctsData?.Cancel()
        _ctsData?.Dispose()
        Dim cts As New CancellationTokenSource()
        _ctsData = cts
        Dim punkt = AktualnyBadanyZasieg().Srodek
        Try
            Dim data = Await KlientOrtoArchiwalnych.PobierzDatePunktuAsync(punkt, w, cts.Token)
            If IsDisposed OrElse cts.IsCancellationRequested OrElse _ctsData IsNot cts Then Exit Sub
            If Not String.IsNullOrWhiteSpace(data) Then
                w.DataAktualnosci = data
                If WybranyWariantListy() Is w Then AktualizujSzczegoly(w)
            End If
        Catch
        Finally
            If _ctsData Is cts Then _ctsData = Nothing
            cts.Dispose()
        End Try
    End Sub

    Private Function WybranyTrybPodgladu() As TrybZakresuPodgladu
        Dim idx = _cmbZakresPodgladu.SelectedIndex
        If idx >= 0 AndAlso idx <= CInt(TrybZakresuPodgladu.Natywny) Then
            Return CType(idx, TrybZakresuPodgladu)
        End If
        Return TrybZakresuPodgladu.Metry150
    End Function

    Private Function AktualnyBadanyZasieg() As Zasieg
        If _wynikBadania IsNot Nothing AndAlso _wynikBadania.BadanyZasieg1992.Poprawny Then
            Return _wynikBadania.BadanyZasieg1992
        End If
        Return _zasieg1992
    End Function

    Private Function AktualnySrodekPodgladu() As PunktXY
        If _wlasnyPunktPodgladu.HasValue Then Return _wlasnyPunktPodgladu.Value
        Return AktualnyBadanyZasieg().Srodek
    End Function

    Private Sub CmbZakresPodgladu_SelectedIndexChanged(sender As Object, e As EventArgs)
        If _ustawianieZakresu Then Exit Sub
        If WybranyTrybPodgladu() = TrybZakresuPodgladu.CalyObszar Then
            _wlasnyPunktPodgladu = Nothing
            _deltaPrzeciagania = Point.Empty
            _bazaPrzeciagania = Point.Empty
        End If
        OdswiezPodgladWybranego(wymus:=False)
    End Sub

    Private Sub BtnPorownaj_Click(sender As Object, e As EventArgs)
        If _wariantPorownania IsNot Nothing Then
            OdpnijPorownanie(odswiez:=True)
            Exit Sub
        End If
        Dim w = WybranyWariantListy()
        If w Is Nothing OrElse Not w.ObslugiwaneWms Then Exit Sub
        _wariantPorownania = w
        AktualizujPrzyciskPorownania()
        If WybranyTrybPodgladu() = TrybZakresuPodgladu.Natywny Then
            ' Wspólna stała skala dla porównywanych lat, żeby kadr obu roczników pokrywał ten sam teren.
            _ustawianieZakresu = True
            _cmbZakresPodgladu.SelectedIndex = CInt(TrybZakresuPodgladu.Metry150)
            _ustawianieZakresu = False
            OdswiezPodgladWybranego(wymus:=False)
        ElseIf _bazaPodgladu IsNot Nothing Then
            _bazaPorownania?.Dispose()
            _bazaPorownania = New Bitmap(_bazaPodgladu)
            ZastosujZoomDoPodgladu()
        Else
            OdswiezPodgladWybranego(wymus:=False)
        End If
        _lblStatus.ForeColor = SystemColors.ControlDarkDark
        _lblStatus.Text = "Przypięto " & w.Rok & " — kliknij inny rocznik na liście, aby porównać suwakiem lub prawym przyciskiem myszy."
    End Sub

    Private Sub OdpnijPorownanie(odswiez As Boolean)
        _wariantPorownania = Nothing
        _podgladPrawymPrzyciskiem = False
        _bazaPorownania?.Dispose()
        _bazaPorownania = Nothing
        _trkPorownaj.Enabled = False
        AktualizujPrzyciskPorownania()
        UaktualnijPrzyciskiWyboru()
        If odswiez Then ZastosujZoomDoPodgladu()
    End Sub

    Private Sub AktualizujPrzyciskPorownania()
        If _wariantPorownania IsNot Nothing Then
            _btnPorownaj.Text = "Porównaj z " & _wariantPorownania.Rok & " ✕"
            _btnPorownaj.BackColor = Color.FromArgb(230, 240, 252)
        Else
            _btnPorownaj.Text = "Przypnij do porównania"
            _btnPorownaj.UseVisualStyleBackColor = True
        End If
        UaktualnijPrzyciskiWyboru()
    End Sub

    Private Shared Function UtworzZestawJednejWarstwy(w As WariantOrtoArchiwalnej, piksel As Double) As ZestawWarstw
        Dim warstwa = OrtoArchiwalne.UtworzWarstwe(w)
        Dim zestaw As New ZestawWarstw()
        zestaw.Dodaj(warstwa.Nazwa, warstwa.Krycie, warstwa.Adres, warstwa.Zbior, piksel, warstwa.TypZrodla,
                     maksRozmiarSegmentu:=warstwa.MaksRozmiarSegmentu)
        Return zestaw
    End Function

    Private Async Sub OdswiezPodgladWybranego(wymus As Boolean)
        _ctsPodglad?.Cancel()
        _ctsPodglad?.Dispose()
        _ctsPodglad = Nothing

        Dim w = WybranyWariantListy()
        If w Is Nothing Then
            _trkPorownaj.Enabled = False
            WyczyscObrazPodgladu("")
            Exit Sub
        End If
        If Not w.ObslugiwaneWms Then
            _trkPorownaj.Enabled = False
            WyczyscObrazPodgladu("Ten rocznik (" & w.Rok & If(w.Kolor <> "RGB", ", " & w.Kolor, "") & ") nie ma usługi WMS-T." &
                                 vbCrLf & vbCrLf & "Pobierz oryginalne pliki GeoTIFF" & vbCrLf & "przyciskiem poniżej.")
            Exit Sub
        End If
        If Form1.TrybTestowyBezSieci Then
            _trkPorownaj.Enabled = False
            WyczyscObrazPodgladu("Tryb bez sieci — podgląd wyłączony.")
            Exit Sub
        End If

        Dim zasieg = AktualnyBadanyZasieg()
        Dim punkt = AktualnySrodekPodgladu()
        Dim piksel = OrtoArchiwalne.ObliczPikselPodgladu(WybranyTrybPodgladu(), zasieg, w.PikselMetry, _silnikPodgladu.Bok)
        _ostatniPikselPodgladu = piksel

        Dim zestaw = UtworzZestawJednejWarstwy(w, piksel)
        Dim zestawPor As ZestawWarstw = If(_wariantPorownania IsNot Nothing AndAlso _wariantPorownania IsNot w,
                                           UtworzZestawJednejWarstwy(_wariantPorownania, piksel),
                                           Nothing)

        _silnikPodgladu.SprawdzIZaktualizujParametry(punkt, piksel, UkladWspolrzednych.PL1992, wymus:=wymus)

        Dim wBuforze = _silnikPodgladu.CzyWarstwaWBuforze(zestaw(0), False)
        Dim porWBuforze = (zestawPor Is Nothing) OrElse _silnikPodgladu.CzyWarstwaWBuforze(zestawPor(0), False)
        If Not wymus AndAlso wBuforze AndAlso porWBuforze Then
            Dim zBufora = _silnikPodgladu.ZlozObraz(zestaw)
            If zBufora IsNot Nothing Then
                _bazaPodgladu?.Dispose()
                _bazaPodgladu = zBufora
                If zestawPor IsNot Nothing Then
                    _bazaPorownania?.Dispose()
                    _bazaPorownania = _silnikPodgladu.ZlozObraz(zestawPor)
                End If
                _deltaPrzeciagania = Point.Empty
                _bazaPrzeciagania = Point.Empty
                _wczytywaniePodgladu = False
                _tekstBrakuWmsPodgladu = ""
                AktualizujStanSuwakaPorownania()
                ZastosujZoomDoPodgladu()
                Exit Sub
            End If
        End If

        Dim zadanie As New ZadaniePobierania With {
            .Uklad = UkladWspolrzednych.PL1992,
            .Format = "jpeg",
            .LimitCzasuSekundy = Math.Min(_limitCzasuSekundy, 30),
            .IloscProb = 1,
            .Przezroczystosc = False
        }

        _tekstBrakuWmsPodgladu = ""
        _wczytywaniePodgladu = True
        If _deltaPrzeciagania = Point.Empty Then
            WyczyscObrazPodgladu("", zachowajWczytywanie:=True)
        End If

        Dim cts As New CancellationTokenSource()
        _ctsPodglad = cts
        Try
            Dim wynik = Await _silnikPodgladu.PobierzPodgladAsync(zadanie, zestaw, cts.Token)
            If IsDisposed OrElse cts.IsCancellationRequested OrElse _ctsPodglad IsNot cts Then
                wynik.Item1?.Dispose()
                Exit Sub
            End If

            Dim bmpPorNowa As Bitmap = Nothing
            If zestawPor IsNot Nothing Then
                Dim wynikPor = Await _silnikPodgladu.PobierzPodgladAsync(zadanie, zestawPor, cts.Token)
                If IsDisposed OrElse cts.IsCancellationRequested OrElse _ctsPodglad IsNot cts Then
                    wynik.Item1?.Dispose()
                    wynikPor.Item1?.Dispose()
                    Exit Sub
                End If
                bmpPorNowa = wynikPor.Item1
            End If

            _wczytywaniePodgladu = False
            If wynik.Item1 IsNot Nothing Then
                _bazaPodgladu?.Dispose()
                _bazaPodgladu = wynik.Item1
                If zestawPor IsNot Nothing Then
                    _bazaPorownania?.Dispose()
                    _bazaPorownania = bmpPorNowa
                Else
                    bmpPorNowa?.Dispose()
                End If
                _deltaPrzeciagania = Point.Empty
                _bazaPrzeciagania = Point.Empty
                AktualizujStanSuwakaPorownania()
                ZastosujZoomDoPodgladu()
            Else
                bmpPorNowa?.Dispose()
                Dim blad = If(wynik.Item2.Count > 0, wynik.Item2(0), "brak odpowiedzi serwera")
                WyczyscObrazPodgladu("Nie udało się pobrać podglądu:" & vbCrLf & blad)
            End If
        Catch ex As OperationCanceledException
        Catch ex As Exception
            If Not IsDisposed AndAlso _ctsPodglad Is cts Then
                _wczytywaniePodgladu = False
                WyczyscObrazPodgladu("Błąd podglądu: " & OpisBledu.Z(ex))
            End If
        Finally
            If _ctsPodglad Is cts Then _ctsPodglad = Nothing
            cts.Dispose()
            If Not IsDisposed Then
                _wczytywaniePodgladu = False
                _picPodglad.Invalidate()
            End If
        End Try
    End Sub

    Private Sub AktualizujStanSuwakaPorownania()
        Dim w = WybranyWariantListy()
        _trkPorownaj.Enabled = _wariantPorownania IsNot Nothing AndAlso
                               w IsNot Nothing AndAlso w IsNot _wariantPorownania AndAlso
                               _bazaPodgladu IsNot Nothing AndAlso _bazaPorownania IsNot Nothing
    End Sub

    Private Sub WyczyscObrazPodgladu(komunikat As String, Optional zachowajWczytywanie As Boolean = False)
        If Not zachowajWczytywanie Then _wczytywaniePodgladu = False
        _tekstBrakuWmsPodgladu = komunikat
        _deltaPrzeciagania = Point.Empty
        _bazaPrzeciagania = Point.Empty
        _bazaPodgladu?.Dispose()
        _bazaPodgladu = Nothing
        Dim stary = _picPodglad.Image
        _picPodglad.Image = Nothing
        stary?.Dispose()
        AktualizujStanPrzyciskowZoomu()
        _picPodglad.Invalidate()
    End Sub

    Private Sub RysujStanPodgladu(sender As Object, e As PaintEventArgs)
        If _picPodglad.Image IsNot Nothing Then Exit Sub
        Dim tekst = If(_wczytywaniePodgladu, "Wczytywanie podglądu z Geoportalu…", _tekstBrakuWmsPodgladu)
        If String.IsNullOrEmpty(tekst) Then Exit Sub
        Dim obszar = _picPodglad.ClientRectangle
        obszar.Inflate(-12, -12)
        TextRenderer.DrawText(e.Graphics, tekst, Font, obszar, SystemColors.GrayText,
                              TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.WordBreak)
    End Sub

    Private Sub BtnZoomReset_Click(sender As Object, e As EventArgs)
        Dim byloPrzesuniecie = _wlasnyPunktPodgladu.HasValue OrElse _deltaPrzeciagania <> Point.Empty
        _indeksZoomu = IndeksZoomu1do1
        _wlasnyPunktPodgladu = Nothing
        _deltaPrzeciagania = Point.Empty
        _bazaPrzeciagania = Point.Empty
        If byloPrzesuniecie Then
            OdswiezPodgladWybranego(wymus:=False)
        Else
            ZastosujZoomDoPodgladu()
        End If
    End Sub

    Private Sub ZmienZoom(kierunek As Integer)
        Dim nowy = _indeksZoomu + kierunek
        If nowy < 0 OrElse nowy >= _poziomyZoomu.Length Then Exit Sub
        _indeksZoomu = nowy
        ZastosujZoomDoPodgladu()
    End Sub

    Private Sub Podglad_MouseWheel(sender As Object, e As MouseEventArgs)
        If _bazaPodgladu Is Nothing Then Exit Sub
        If e.Delta > 0 Then
            ZmienZoom(1)
        ElseIf e.Delta < 0 Then
            ZmienZoom(-1)
        End If
    End Sub

    Private Sub Podglad_MouseDown(sender As Object, e As MouseEventArgs)
        If e.Button = MouseButtons.Right Then
            Dim w = WybranyWariantListy()
            If _wariantPorownania IsNot Nothing AndAlso w IsNot _wariantPorownania AndAlso _bazaPorownania IsNot Nothing Then
                _podgladPrawymPrzyciskiem = True
                ZastosujZoomDoPodgladu()
            End If
            Exit Sub
        End If
        If e.Button = MouseButtons.Left AndAlso _bazaPodgladu IsNot Nothing Then
            _przeciaganie = True
            _punktStartPrzeciagania = e.Location
            _bazaPrzeciagania = _deltaPrzeciagania
            _picPodglad.Cursor = Cursors.SizeAll
        End If
    End Sub

    Private Sub Podglad_MouseMove(sender As Object, e As MouseEventArgs)
        If _przeciaganie AndAlso _bazaPodgladu IsNot Nothing Then
            _deltaPrzeciagania = New Point(_bazaPrzeciagania.X + (e.X - _punktStartPrzeciagania.X),
                                            _bazaPrzeciagania.Y + (e.Y - _punktStartPrzeciagania.Y))
            ZastosujZoomDoPodgladu()
        End If
    End Sub

    Private Sub Podglad_MouseUp(sender As Object, e As MouseEventArgs)
        If e.Button = MouseButtons.Right AndAlso _podgladPrawymPrzyciskiem Then
            _podgladPrawymPrzyciskiem = False
            ZastosujZoomDoPodgladu()
            Exit Sub
        End If
        If Not _przeciaganie Then Exit Sub
        _przeciaganie = False
        _picPodglad.Cursor = Cursors.Hand

        Dim dx = e.X - _punktStartPrzeciagania.X
        Dim dy = e.Y - _punktStartPrzeciagania.Y
        If Math.Abs(dx) > 2 OrElse Math.Abs(dy) > 2 Then
            Dim zoom = _poziomyZoomu(_indeksZoomu)
            _wlasnyPunktPodgladu = OrtoArchiwalne.PrzesunPunktPodgladu(AktualnySrodekPodgladu(), dx, dy, _ostatniPikselPodgladu, zoom)
            AktualizujStanPrzyciskowZoomu()
            OdswiezPodgladWybranego(wymus:=False)
        Else
            ZastosujZoomDoPodgladu()
        End If
    End Sub

    Private Sub ZastosujZoomDoPodgladu()
        If _bazaPodgladu Is Nothing Then
            Dim stary = _picPodglad.Image
            _picPodglad.Image = Nothing
            stary?.Dispose()
            AktualizujStanPrzyciskowZoomu()
            Exit Sub
        End If

        Dim zoom = _poziomyZoomu(_indeksZoomu)
        Dim bok = _silnikPodgladu.Bok
        Dim powiekszony = PodgladWarstwSilnik.ZastosujZoom(_bazaPodgladu, zoom, bok, bok,
                                                             przesuniecieX:=_deltaPrzeciagania.X, przesuniecieY:=_deltaPrzeciagania.Y)

        Dim biezacyWariant = WybranyWariantListy()
        If _wariantPorownania IsNot Nothing AndAlso biezacyWariant IsNot Nothing AndAlso
           biezacyWariant IsNot _wariantPorownania AndAlso _bazaPorownania IsNot Nothing Then
            Using bmpPor = PodgladWarstwSilnik.ZastosujZoom(_bazaPorownania, zoom, bok, bok,
                                                              przesuniecieX:=_deltaPrzeciagania.X, przesuniecieY:=_deltaPrzeciagania.Y)
                Using g = Graphics.FromImage(powiekszony)
                    If _podgladPrawymPrzyciskiem Then
                        g.DrawImageUnscaled(bmpPor, 0, 0)
                        RysujEtykieteRoku(g, _wariantPorownania.Rok.ToString("0000", CultureInfo.InvariantCulture) & " (przypięty)", poPrawej:=False)
                    Else
                        Dim xPodzial = Math.Clamp(CInt(Math.Round(bok * _trkPorownaj.Value / 100.0)), 0, bok)
                        If xPodzial > 0 Then
                            Dim wycinek As New Rectangle(0, 0, xPodzial, bok)
                            g.DrawImage(bmpPor, wycinek, wycinek, GraphicsUnit.Pixel)
                        End If
                        If xPodzial > 0 AndAlso xPodzial < bok Then
                            Using bialePioro As New Pen(Color.FromArgb(210, Color.White), 3.0!)
                                g.DrawLine(bialePioro, xPodzial, 0, xPodzial, bok)
                            End Using
                            Using ciemnePioro As New Pen(Color.FromArgb(220, 30, 30, 30), 1.0!)
                                g.DrawLine(ciemnePioro, xPodzial, 0, xPodzial, bok)
                            End Using
                        End If
                        If xPodzial > 45 Then
                            RysujEtykieteRoku(g, _wariantPorownania.Rok.ToString("0000", CultureInfo.InvariantCulture), poPrawej:=False)
                        End If
                        If bok - xPodzial > 45 Then
                            RysujEtykieteRoku(g, biezacyWariant.Rok.ToString("0000", CultureInfo.InvariantCulture), poPrawej:=True)
                        End If
                    End If
                End Using
            End Using
        End If

        If WybranyTrybPodgladu() = TrybZakresuPodgladu.CalyObszar Then
            RysujRamkeObszaru(powiekszony, zoom)
        End If

        Dim staryImg = _picPodglad.Image
        _picPodglad.Image = powiekszony
        staryImg?.Dispose()
        _lblZoom.Text = CInt(Math.Round(zoom * 100)).ToString(CultureInfo.InvariantCulture) & "%"
        AktualizujStanPrzyciskowZoomu()
    End Sub

    Private Sub RysujEtykieteRoku(g As Graphics, tekst As String, poPrawej As Boolean)
        Dim rozmiar = g.MeasureString(tekst, _fontEtykiety)
        Dim w = CInt(Math.Ceiling(rozmiar.Width)) + 10
        Dim h = CInt(Math.Ceiling(rozmiar.Height)) + 4
        Dim x = If(poPrawej, _silnikPodgladu.Bok - w - 6, 6)
        Dim rect As New Rectangle(x, 6, w, h)
        Using tlo As New SolidBrush(Color.FromArgb(170, 20, 20, 20))
            g.FillRectangle(tlo, rect)
        End Using
        TextRenderer.DrawText(g, tekst, _fontEtykiety, rect, Color.White, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
    End Sub

    Private Sub RysujRamkeObszaru(obraz As Bitmap, zoom As Double)
        Dim probka = _silnikPodgladu.ZasiegProbki()
        Dim badany = AktualnyBadanyZasieg()
        If Not probka.HasValue OrElse Not badany.Poprawny Then Exit Sub

        Dim effPiksel = Math.Max(0.001, _ostatniPikselPodgladu) / Math.Max(0.001, zoom)
        Dim srodekProbki = probka.Value.Srodek
        Dim sx = _silnikPodgladu.Bok / 2.0 + _deltaPrzeciagania.X
        Dim sy = _silnikPodgladu.Bok / 2.0 + _deltaPrzeciagania.Y

        Dim lewy = CSng(sx + (badany.YLewy - srodekProbki.Y) / effPiksel)
        Dim prawy = CSng(sx + (badany.YPrawy - srodekProbki.Y) / effPiksel)
        Dim gora = CSng(sy - (badany.XGora - srodekProbki.X) / effPiksel)
        Dim dol = CSng(sy - (badany.XDol - srodekProbki.X) / effPiksel)
        Dim szer = prawy - lewy
        Dim wys = dol - gora
        If szer < 4 OrElse wys < 4 Then Exit Sub

        Using g = Graphics.FromImage(obraz)
            Using cien As New Pen(Color.FromArgb(180, Color.Black), 2.5!)
                g.DrawRectangle(cien, lewy, gora, szer, wys)
            End Using
            Using ramka As New Pen(Color.FromArgb(245, 255, 215, 0), 1.5!) With {.DashStyle = DashStyle.Dash}
                g.DrawRectangle(ramka, lewy, gora, szer, wys)
            End Using
        End Using
    End Sub

    Private Sub AktualizujStanPrzyciskowZoomu()
        Dim maObraz = _bazaPodgladu IsNot Nothing
        _btnZoomMinus.Enabled = maObraz AndAlso _indeksZoomu > 0
        _btnZoomPlus.Enabled = maObraz AndAlso _indeksZoomu < _poziomyZoomu.Length - 1
        _btnZoomReset.Enabled = (maObraz AndAlso _indeksZoomu <> IndeksZoomu1do1) OrElse _wlasnyPunktPodgladu.HasValue
    End Sub

    Private Sub BtnLinkiGeoTiff_Click(sender As Object, e As EventArgs)
        Dim w = WybranyWariantListy()
        If w Is Nothing Then Exit Sub
        _mnuLinkiGeoTiff.Show(_btnLinkiGeoTiff, New Point(0, _btnLinkiGeoTiff.Height))
    End Sub

    Private Sub OtworzLinkiGeoTiff_Click(sender As Object, e As EventArgs)
        Dim w = WybranyWariantListy()
        If w Is Nothing Then Exit Sub
        Dim linki = w.Arkusze.Select(Function(a) a.UrlDoPobrania).Where(AddressOf OrtoArchiwalne.CzyBezpiecznyUrlHttp).
            Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        If linki.Count = 0 Then Exit Sub
        If linki.Count > 3 Then
            Dim odp = MessageBox.Show("Wybrany nalot przecina " & linki.Count & " arkuszy GeoTIFF. Otworzyć wszystkie linki w przeglądarce?",
                                      Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If odp <> DialogResult.Yes Then Exit Sub
        End If
        For Each u In linki
            Try
                Process.Start(New ProcessStartInfo(u) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show("Nie udało się otworzyć linku: " & OpisBledu.Z(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit For
            End Try
        Next
    End Sub

    Private Sub KopiujLinkiGeoTiff_Click(sender As Object, e As EventArgs)
        Dim w = WybranyWariantListy()
        If w Is Nothing Then Exit Sub
        Dim linie = w.Arkusze.Where(Function(a) OrtoArchiwalne.CzyBezpiecznyUrlHttp(a.UrlDoPobrania)).
            Select(Function(a) If(String.IsNullOrWhiteSpace(a.Godlo), a.UrlDoPobrania, a.Godlo & vbTab & a.UrlDoPobrania)).
            ToList()
        If linie.Count = 0 Then Exit Sub
        Clipboard.SetText(String.Join(Environment.NewLine, linie))
        _lblStatus.ForeColor = StylOkien.SukcesTekst
        _lblStatus.Text = "Skopiowano do schowka " & linie.Count & " linków do arkuszy GeoTIFF."
    End Sub

    Private Sub ZatwierdzWybor(zastap As Boolean)
        Dim wybrane = ZaznaczoneWariantyWms()
        If wybrane.Count = 0 Then Exit Sub
        If wybrane.Count > ZestawWarstw.MaksLiczba Then
            MessageBox.Show("Wybrano " & wybrane.Count & " warstw, a maksymalna liczba warstw na liście wynosi " & ZestawWarstw.MaksLiczba & ". Odznacz część roczników.",
                            Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If
        'Dawniej „Zastąp warstwy” czyściło bez pytania listę razem z kryciem i trybami mieszania (IN-N04)
        If zastap AndAlso LiczbaBiezacychWarstw > 0 Then
            Dim n = LiczbaBiezacychWarstw
            If MessageBox.Show(Me, $"Usunąć z listy ""Wybrane warstwy"" {n} {Odmiana(n, "warstwę", "warstwy", "warstw")} (z ustawionym kryciem i trybem mieszania) i wstawić wybrane ortofotomapy?",
                               Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Exit Sub
        End If
        _wybraneWarstwy.Clear()
        For Each w In wybrane
            _wybraneWarstwy.Add(OrtoArchiwalne.UtworzWarstwe(w))
        Next
        _zastapIstniejace = zastap
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        _ctsWfs?.Cancel()
        _ctsPodglad?.Cancel()
        _ctsData?.Cancel()
        MyBase.OnFormClosed(e)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _ctsWfs?.Dispose()
            _ctsPodglad?.Dispose()
            _ctsData?.Dispose()
            _bazaPodgladu?.Dispose()
            _bazaPorownania?.Dispose()
            _picPodglad.Image?.Dispose()
            _silnikPodgladu.Dispose()
            _mnuLinkiGeoTiff.Dispose()
            _podpowiedz.Dispose()
            _fontBold.Dispose()
            _fontZoom.Dispose()
            _fontEtykiety.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

End Class

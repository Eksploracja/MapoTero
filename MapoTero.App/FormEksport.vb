'Copyright (C) <2015>  pajakt

'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.

'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core

''' <summary>
''' Eksport pobranych segmentów do formatów map dla odbiorników GPS i aplikacji mobilnych:
''' KMZ (Garmin Custom Maps, Locus Map, OruxMaps), MBTiles (Locus Map, OruxMaps), SQLiteDB (OsmAnd, Locus Map)
''' i mapy offline OruxMaps, mapa TrekBuddy / Locus Map (.tar) oraz arkusz - segmenty scalone w jeden plik GeoTIFF, JPEG
''' albo PNG z georeferencją (dawne okno Scalanie segmentów). Na mapę można nałożyć warstwy z innych folderów sesji
''' (np. granice działek na ortofotomapę), a mapę z przezroczystym tłem wyeksportować jako nakładkę.
''' </summary>
Public Class FormEksport

    ''' <summary>Warstwa nakładana na mapę - pozycja listy.</summary>
    Private Class PozycjaNakladki
        Public Sesja As SesjaEksportu
        Public Warstwa As WarstwaEksportu

        Public Overrides Function ToString() As String
            Return Warstwa.Opis & " - krycie " & CInt(Warstwa.Krycie * 100) & "%" &
                   If(Warstwa.Zrodlo.BialePrzezroczyste, ", białe tło przezroczyste", "") & " (" & Sesja.Folder & ")"
        End Function
    End Class

    Private _folder As String = ""
    Private _sesja As SesjaEksportu
    Private _btnDodajDoKolejki As Button
    ''' <summary>Folder sesji, dla której użytkownik wybrał „Scal mimo to” przy pustych warstwach (pytanie raz na sesję).</summary>
    Private _pusteZaakceptowane As String = ""
    Private _folderPonowieniaPustych As String = ""

    ''' <summary>
    ''' Folder sesji, którą użytkownik chce pobrać ponownie („Ponów jeszcze raz” przy pustych warstwach); pusty - bez ponowienia.
    ''' Okno główne uruchamia wtedy pobieranie, które składa od nowa tylko segmenty z pustą warstwą.
    ''' </summary>
    Friend ReadOnly Property FolderPonowieniaPustych As String
        Get
            Return _folderPonowieniaPustych
        End Get
    End Property
    Private _przerwanie As CancellationTokenSource
    Private _wyeksportowanyPlikSesji As String = ""
    Private _opcjeMip As New OpcjeKorekcjiMip()
    Private _plikSladuArkusza As String = ""
    Private _btnAtlasZArkusza As Button
    Private _btnCadZArkusza As Button
    Private _btnSiatkaKm As Button
    Private _ustawieniaSiatkiKm As ParametrySiatkiKilometrowej
    Private _folderSesjiWczytanych As String = ""
    Private ReadOnly _heksy As New PanelSiatkiHeksagonalnej()
    Private _nakladkiWektorowe As New ZestawNakladekWektorowych()

    ''' <summary>Ostatnie wyniki zapisu sugerowane przez polecenia transferu w oknie głównym.</summary>
    Friend Shared ReadOnly OstatnieWyniki As New WynikiTransferu()

    ''' <summary>
    ''' Okno otwarte poleceniem „Scalanie segmentów” (menu, przycisk okna głównego, okno CAD) - zaznaczony format Arkusz.
    ''' Scalanie ma od wersji 3.19 jedno okno z eksportem: arkusz dostał nakładki, a kod zapisu arkusza jest w jednym miejscu.
    ''' </summary>
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property ArkuszDomyslnie As Boolean

    ''' <summary>Domyślny rodzaj eksportu przy otwarciu okna.</summary>
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property FormatPoczatkowy As RodzajEksportu? = Nothing

    ''' <summary>Domyślny format arkusza scalonego (GeoTIFF, JPEG, PNG) przy otwarciu okna.</summary>
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property FormatArkuszaPoczatkowy As FormatArkusza? = Nothing

    ''' <summary>Folder sesji zamiast bieżącej sesji okna głównego (okno otwarte z eksportu do CAD lub z biblioteki).</summary>
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property FolderPoczatkowy As String = ""

    ''' <summary>Gdy True, okno nie przełącza się awaryjnie na bieżącą sesję okna głównego przy braku FolderPoczatkowy lub conf.txt.</summary>
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property WymagajFolderuPoczatkowego As Boolean = False

    ''' <summary>Ostatni zapisany arkusz (pusty - nie zapisano) - okno CAD wstawia go do rysunku.</summary>
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property PlikArkusza As String = ""

    ''' <summary>Okno otwarte z Eksportu do CAD („Utwórz arkusz…”) — domyślnie JPEG z world file, bez powrotnego przycisku CAD.</summary>
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DlaCad As Boolean

    ''' <summary>Programowe ustawianie kontrolek warstwy (bez reakcji na zdarzenia).</summary>
    Private _ustawianie As Boolean

    ''' <summary>Blokada przeliczania układu podczas hurtowej inicjalizacji kontrolek w FormEksport_Load.</summary>
    Private _ladowanie As Boolean

    ''' <summary>Rozmiar obszaru roboczego formularza w układzie dwukolumnowym przy 100% DPI.</summary>
    Private Const ProjektSzerokoscKlienta As Integer = 860
    Private Const ProjektWysokoscKlienta As Integer = 600
    Private _bazowyRozmiarKlienta As New Size(ProjektSzerokoscKlienta, ProjektWysokoscKlienta)

    Public Sub New()
        InitializeComponent()
        ZbudujUkladOkna()
        SuspendLayout()
        AutoScaleDimensions = New SizeF(96.0!, 96.0!)
        AutoScaleMode = AutoScaleMode.Dpi
        ResumeLayout(True)
    End Sub

    Protected Overrides Sub ScaleControl(factor As SizeF, specified As BoundsSpecified)
        MyBase.ScaleControl(factor, specified)
        If factor.Width > 0 AndAlso factor.Height > 0 Then
            _skalaX *= factor.Width
            _skalaY *= factor.Height
            _bazowyRozmiarKlienta = New Size(
                CInt(Math.Round(_bazowyRozmiarKlienta.Width * factor.Width)),
                CInt(Math.Round(_bazowyRozmiarKlienta.Height * factor.Height)))
        End If
    End Sub

    Private ReadOnly Property BazowaSzerokoscKlienta As Integer
        Get
            Return _bazowyRozmiarKlienta.Width
        End Get
    End Property

    Private ReadOnly Property BazowaWysokoscKlienta As Integer
        Get
            Return _bazowyRozmiarKlienta.Height
        End Get
    End Property

    Private Sub FormEksport_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.AcceptButton = btnEksportuj
        PomocProgramu.ZamykanieKlawiszemEsc(Me)
        _wyeksportowanyPlikSesji = ""
        PomocProgramu.DodajPrzyciskPomocy(Me, If(ArkuszDomyslnie, TematPomocy.Scalanie, TematPomocy.Eksport), 12)

        _ladowanie = True
        Me.SuspendLayout()
        Try
            If cboKolejnoscGarmin.Items.Count > 0 AndAlso cboKolejnoscGarmin.SelectedIndex < 0 Then
                cboKolejnoscGarmin.SelectedIndex = 0
            End If
            Dim uwagaFolderu As String = ""
            If WymagajFolderuPoczatkowego Then
                If Not String.IsNullOrWhiteSpace(FolderPoczatkowy) Then
                    _folder = If(FolderPoczatkowy.EndsWith("\"), FolderPoczatkowy, FolderPoczatkowy & "\")
                Else
                    _folder = ""
                End If
            ElseIf FolderPoczatkowy <> "" AndAlso Directory.Exists(FolderPoczatkowy) Then
                _folder = If(FolderPoczatkowy.EndsWith("\"), FolderPoczatkowy, FolderPoczatkowy & "\")
            Else
                _folder = FolderSesjiDlaNarzedzia(Form1.FolderSesji, uwagaFolderu)
            End If
            'opcje arkusza zapamiętane jak dawniej w oknie scalania
            If FormatArkuszaPoczatkowy.HasValue Then
                cmbFormatArkusza.SelectedIndex = Math.Max(0, Math.Min(cmbFormatArkusza.Items.Count - 1, CInt(FormatArkuszaPoczatkowy.Value)))
            ElseIf DlaCad Then
                cmbFormatArkusza.SelectedIndex = CInt(FormatArkusza.Jpeg)
            Else
                cmbFormatArkusza.SelectedIndex = Math.Max(0, Math.Min(cmbFormatArkusza.Items.Count - 1, CInt(Ustawienia.FormatArkusza)))
            End If
            chkArkuszWorldFile.Checked = If(DlaCad, True, Ustawienia.ScalanieWorldFile)
            chkArkuszMap.Checked = Ustawienia.ScalanieMap
            chkArkuszTab.Checked = Ustawienia.ScalanieTab
            chkArkuszKml.Checked = Ustawienia.ScalanieKml

            Dim poczatkowyRodzaj As RodzajEksportu
            If FormatPoczatkowy.HasValue Then
                poczatkowyRodzaj = FormatPoczatkowy.Value
            ElseIf ArkuszDomyslnie Then
                poczatkowyRodzaj = RodzajEksportu.GeoTiff
            Else
                'ostatnio używany format (dawniej wybierany polem „Format docelowy” w oknie głównym, bez zapamiętywania)
                poczatkowyRodzaj = Ustawienia.OstatniEksport
            End If
            RadioDlaRodzaju(poczatkowyRodzaj).Checked = True
            If DlaCad Then
                'Eksport do CAD czyta tylko arkusz - po wyborze np. MBTiles dostawał pusty PlikArkusza bez komunikatu (IN-E04)
                For Each rb In _wszystkieRadioFormatow
                    If rb IsNot rbGeoTiff Then rb.Enabled = False
                Next
            End If

            WczytajSesje(uwagaFolderu)
            UsunNiepasujaceNakladki()
            'UstawWgProfilu włącza korektę, więc dawniej po odczycie stanu „wyłączona” korekta znów była zaznaczona
            _opcjeMip = Ustawienia.OpcjeKorekty()
            chkKorekcjaMip.Checked = _opcjeMip.Wlaczona
            AktualizujPrzyciskMip()

        Finally
            _ladowanie = False
            UstawWidok()
            Me.ResumeLayout(True)
        End Try
        DopasujDoWysokosciEkranu()
    End Sub

    ''' <summary>
    ''' Dopasowuje rozmiar okna eksportu do obszaru roboczego ekranu. Przy bardzo niskich ekranach
    ''' włącza przewijanie (AutoScroll), aby cały interfejs pozostał dostępny.
    ''' </summary>
    Public Sub DopasujDoWysokosciEkranu()
        Dim ekran As Rectangle = Screen.FromControl(Me).WorkingArea
        Dim ramkaPionowa As Integer = Math.Max(0, Me.Height - Me.ClientSize.Height)
        Dim ramkaPozioma As Integer = Math.Max(0, Me.Width - Me.ClientSize.Width)
        'Przy włączonym przewijaniu ClientSize jest już zmniejszony - pełny rozmiar treści jest w AutoScrollMinSize
        Dim tresc As Size = If(Me.AutoScroll AndAlso Not Me.AutoScrollMinSize.IsEmpty, Me.AutoScrollMinSize, Me.ClientSize)
        Dim wymaganyKlient As New Size(Math.Max(BazowaSzerokoscKlienta, tresc.Width),
                                       Math.Max(BazowaWysokoscKlienta, tresc.Height))
        Dim wymaganaWysokoscOkna As Integer = wymaganyKlient.Height + ramkaPionowa
        Dim wymaganaSzerokoscOkna As Integer = wymaganyKlient.Width + ramkaPozioma
        Dim maksDozwolonaWysokoscOkna As Integer = Math.Max(320, ekran.Height - 24)
        Dim maksDozwolonaSzerokoscOkna As Integer = Math.Max(480, ekran.Width - 24)

        Dim zaWysokie As Boolean = wymaganaWysokoscOkna > maksDozwolonaWysokoscOkna
        Dim zaSzerokie As Boolean = wymaganaSzerokoscOkna > maksDozwolonaSzerokoscOkna

        Dim btnPomoc = TryCast(Me.Controls("btnPomoc"), Button)
        If zaWysokie OrElse zaSzerokie Then
            Me.AutoScroll = True
            Me.AutoScrollMinSize = wymaganyKlient
            If btnPomoc IsNot Nothing Then btnPomoc.Anchor = AnchorStyles.Top Or AnchorStyles.Left
            Dim nowaSzerokoscKlienta As Integer = If(zaSzerokie,
                Math.Max(360, maksDozwolonaSzerokoscOkna - ramkaPozioma),
                Math.Min(maksDozwolonaSzerokoscOkna - ramkaPozioma, wymaganyKlient.Width + If(zaWysokie, SystemInformation.VerticalScrollBarWidth, 0)))
            Dim nowaWysokoscKlienta As Integer = If(zaWysokie,
                Math.Max(260, maksDozwolonaWysokoscOkna - ramkaPionowa),
                Math.Min(maksDozwolonaWysokoscOkna - ramkaPionowa, wymaganyKlient.Height + If(zaSzerokie, SystemInformation.HorizontalScrollBarHeight, 0)))
            Me.ClientSize = New Size(nowaSzerokoscKlienta, nowaWysokoscKlienta)
        Else
            Me.AutoScroll = False
            Me.AutoScrollMinSize = Size.Empty
            If btnPomoc IsNot Nothing Then btnPomoc.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
            Me.ClientSize = wymaganyKlient
        End If

        Me.StartPosition = FormStartPosition.Manual
        Me.Top = Math.Max(ekran.Top + 4, ekran.Top + (ekran.Height - Me.Height) \ 2)
        Me.Left = Math.Max(ekran.Left + 4, ekran.Left + (ekran.Width - Me.Width) \ 2)
        Me.AutoScrollPosition = New Point(0, 0)
    End Sub

    ''' <summary>
    ''' Usuwa z listy nakładki, które nie pasują do bieżącej mapy podstawowej: folder mapy podstawowej albo segmenty poza
    ''' jej obszarem. Zamknięte okno modalne nie jest niszczone, więc nakładki zostawały z poprzedniego otwarcia okna,
    ''' także po zmianie mapy podstawowej.
    ''' </summary>
    Private Sub UsunNiepasujaceNakladki()
        For i = lstNakladki.Items.Count - 1 To 0 Step -1
            Dim p = TryCast(lstNakladki.Items(i), PozycjaNakladki)
            If p Is Nothing OrElse _sesja Is Nothing OrElse String.Equals(p.Sesja.Folder, _folder, StringComparison.OrdinalIgnoreCase) OrElse
               Not Pokrywa(_sesja, p.Sesja) Then
                lstNakladki.Items.RemoveAt(i)
            End If
        Next
    End Sub

    ''' <summary>Czy segmenty sesji b pokrywają choć część obszaru sesji a.</summary>
    Private Shared Function Pokrywa(a As SesjaEksportu, b As SesjaEksportu) As Boolean
        Dim ga = ProstokatGeo.Opisany(a.Uklad, a.Siatka.ZasiegSiatki)
        Dim gb = ProstokatGeo.Opisany(b.Uklad, b.Siatka.ZasiegSiatki)
        Return Not (gb.Zachod >= ga.Wschod OrElse gb.Wschod <= ga.Zachod OrElse gb.Poludnie >= ga.Polnoc OrElse gb.Polnoc <= ga.Poludnie)
    End Function

    Private Sub Komunikat(tekst As String, kolor As Color)
        If kolor = Color.Green Then
            txtKomunikaty.BackColor = TloSukcesu
            txtKomunikaty.ForeColor = TekstSukcesu
        ElseIf kolor = Color.Red Then
            txtKomunikaty.BackColor = TloBledu
            txtKomunikaty.ForeColor = TekstBledu
        ElseIf kolor = Color.OrangeRed Then
            txtKomunikaty.BackColor = TloOstrzezenia
            txtKomunikaty.ForeColor = TekstOstrzezenia
        Else
            txtKomunikaty.BackColor = SystemColors.Window
            txtKomunikaty.ForeColor = SystemColors.WindowText
        End If
        txtKomunikaty.Text = tekst
    End Sub

    ''' <summary>Parametry segmentów z conf.txt.</summary>
    Private Sub WczytajSesje(Optional uwagaFolderu As String = "")
        txtFolder.PokazSciezke(_folder, ToolTip1)
        _sesja = Nothing
        _lblNazwaSesji.Text = "Brak wczytanej sesji"
        lblInfo.Text = "Wskaż folder pobranej mapy lub upuść go na okno."
        _lblZrodloSesji.Text = ""
        ToolTip1.SetToolTip(_lblZrodloSesji, "")
        lblRozmiar.Text = ""
        _lblHintPoziomy.Text = ""
        _pnlOstrzezenieSesji.Visible = False
        _lblOstrzezenieSesji.Text = ""
        prgEksport.Value = 0
        prgEksport.Visible = False

        Dim blad As String = ""
        Dim s = SesjaEksportu.Odczytaj(_folder, blad)
        If s Is Nothing Then
            _heksy.UstawSesje(Nothing)
            _ustawieniaSiatkiKm = Nothing
            _folderSesjiWczytanych = ""
            chkSiatkaKilometrowa.Checked = False
            Komunikat(blad, Color.Red)
            Exit Sub
        End If
        Dim zmianaSesji = Not String.Equals(_folderSesjiWczytanych, s.Folder, StringComparison.OrdinalIgnoreCase)
        _sesja = s
        _folderSesjiWczytanych = s.Folder
        _heksy.UstawSesje(s)
        If zmianaSesji Then
            _ustawieniaSiatkiKm = FormSiatkaKilometrowa.OdczytajZSesji(s.Folder, s.Uklad)
            chkSiatkaKilometrowa.Checked = False
        End If
        Dim c = s.Konfiguracja

        _lblNazwaSesji.Text = If(String.IsNullOrWhiteSpace(s.Opis), "Sesja mapy", s.Opis)
        Dim zrodlo As String = MetadaneMapy.ZrodloDanych(s.AdresSerwera, Form1.AtrybucjaZbioru(c.RodzajMapy, s.AdresSerwera))
        Dim liczbaOczekiwana = CLng(s.Siatka.LiczbaKolumn) * CLng(s.Siatka.LiczbaWierszy)
        lblInfo.Text = "Siatka: " & s.Siatka.LiczbaKolumn & " × " & s.Siatka.LiczbaWierszy & " segmentów po " & s.Siatka.BokSegmentuPx & " px (pobrano " &
                       s.Zrodlo.LiczbaSegmentow & " z " & liczbaOczekiwana & "), piksel " & c.RozmiarPiksela & If(s.Uklad.Geograficzny, "°", " m") &
                       ", układ " & s.Uklad.Nazwa &
                       If(c.DataPobrania <> "", "  •  " & c.DataPobrania, "")
        _lblZrodloSesji.Text = If(zrodlo = "", "", "Źródło: " & zrodlo)
        ToolTip1.SetToolTip(_lblZrodloSesji, _lblZrodloSesji.Text)

        'mapa pobrana z przezroczystym tłem - domyślnie eksport jako nakładka
        chkNakladka.Checked = c.Przezroczystosc AndAlso Wms.CzyFormatZPrzezroczystoscia(c.Format)
        chkBialePodstawa.Checked = False

        'poziomy powiększenia kafli Web Mercator: najwyższy - pełna szczegółowość segmentów
        Dim zmax As Integer = PoziomNaturalny()
        nudPoziomMax.Value = Math.Min(nudPoziomMax.Maximum, zmax)
        nudPoziomMin.Value = Math.Max(nudPoziomMin.Minimum, Math.Min(zmax, Math.Max(8, zmax - 6)))
        _lblHintPoziomy.Text = "(zalecane maks.: " & zmax & ")"

        Dim maError = File.Exists(_folder & "error.txt")
        Dim puste = StanSegmentowSesji.WczytajPusteWarstwy(_folder, s.Siatka)
        Dim czyKorytarz = Korytarz.ZFolderu(_folder) IsNot Nothing
        Dim brakiSegmentow = (Not czyKorytarz) AndAlso (s.Zrodlo.LiczbaSegmentow < liczbaOczekiwana)

        Dim ostrzezenia As New List(Of String)()
        If uwagaFolderu <> "" Then ostrzezenia.Add(uwagaFolderu)
        If maError Then
            ostrzezenia.Add("Pobieranie lub odświeżanie nie zakończyło się w pełni — mapa może zawierać puste fragmenty lub wcześniejsze wersje segmentów.")
        ElseIf brakiSegmentow Then
            ostrzezenia.Add("W folderze brakuje " & (liczbaOczekiwana - s.Zrodlo.LiczbaSegmentow) & " z " & liczbaOczekiwana & " segmentów — brakujące miejsca pozostaną białe.")
        End If
        If puste.Count > 0 Then
            ostrzezenia.Add("W " & puste.Count & " " & Odmiana(puste.Count, "segmencie", "segmentach", "segmentach") &
                            " serwer zwrócił pusty podkład lub cieniowanie — przed eksportem program zaproponuje ponowienie.")
        End If
        If ostrzezenia.Count > 0 Then
            _lblOstrzezenieSesji.Text = String.Join(vbCrLf, ostrzezenia)
            _pnlOstrzezenieSesji.BackColor = If(maError, TloBledu, TloOstrzezenia)
            _lblOstrzezenieSesji.ForeColor = If(maError, TekstBledu, TekstOstrzezenia)
            _pnlOstrzezenieSesji.Visible = True
        End If

        If maError Then
            Komunikat("Pobieranie lub odświeżanie nie zakończyło się w pełni. Mapa może zawierać puste fragmenty lub wcześniejsze wersje segmentów.", Color.Red)
        ElseIf czyKorytarz Then
            Komunikat("Segmenty pobrane wzdłuż trasy (korytarz) — obszar poza korytarzem pozostanie pusty (przezroczysty w kaflach PNG).", Color.Black)
        Else
            Komunikat("Segmenty gotowe do eksportu.", Color.Black)
        End If
    End Sub

    ''' <summary>Najniższy poziom powiększenia z pełną szczegółowością najdokładniejszej z warstw.</summary>
    Private Function PoziomNaturalny() As Integer
        Dim z = UtworzZadanie()
        Dim srodek = _sesja.Uklad.DoWgs84(_sesja.Siatka.ZasiegSiatki.Srodek)
        Dim wynik As Integer = 0
        For Each w In z.WarstwyRenderowania()
            wynik = Math.Max(wynik, WebMercator.PoziomDlaRozdzielczosci(EksportMapy.PikselWMetrach(w.Zrodlo, w.Uklad), srodek.Szerokosc))
        Next
        Return wynik
    End Function

    Private ReadOnly Property WybranyRodzaj As RodzajEksportu
        Get
            If rbJnx.Checked Then Return RodzajEksportu.Jnx
            If rbMBTiles.Checked Then Return RodzajEksportu.MBTiles
            If rbGeoPackage.Checked Then Return RodzajEksportu.GeoPackage
            If rbSQLiteDB.Checked Then Return RodzajEksportu.SQLiteDB
            If rbOruxMaps.Checked Then Return RodzajEksportu.OruxMaps
            If rbKmz.Checked Then Return RodzajEksportu.Kmz
            If rbGeoTiff.Checked Then Return RodzajEksportu.GeoTiff
            If rbTrekBuddy.Checked Then Return RodzajEksportu.TrekBuddy
            Return RodzajEksportu.KmzGarmin
        End Get
    End Property

    ''' <summary>Opis mapy: tytuł, data pobrania, warstwy i źródła danych.</summary>
    ''' <param name="zNakladkami">False - opis samej mapy podstawowej (kolejka nie zapisuje jeszcze nakładek z innych sesji).</param>
    Private Function UtworzMetadane(Optional zNakladkami As Boolean = True) As MetadaneMapy
        Dim m As New MetadaneMapy With {.DataPobrania = MetadaneMapy.DataZTekstu(_sesja.Konfiguracja.DataPobrania)}
        Dim tytuly As New List(Of String) From {_sesja.Opis}
        m.Warstwy.Add(_sesja.Opis)
        m.DodajZrodlo(MetadaneMapy.ZrodloDanych(_sesja.AdresSerwera, Form1.AtrybucjaZbioru(_sesja.Konfiguracja.RodzajMapy, _sesja.AdresSerwera)))
        For Each p In lstNakladki.Items.Cast(Of PozycjaNakladki)().Where(Function(x) zNakladkami)
            tytuly.Add(p.Warstwa.Opis)
            m.Warstwy.Add(p.Warstwa.Opis)
            m.DodajZrodlo(MetadaneMapy.ZrodloDanych(p.Warstwa.AdresSerwera, Form1.AtrybucjaZbioru("", p.Warstwa.AdresSerwera)))
        Next
        m.Tytul = String.Join(" + ", tytuly)
        Return m
    End Function

    ''' <summary>Format arkusza wybrany na liście (kolejność pozycji jak w wyliczeniu FormatArkusza).</summary>
    Private ReadOnly Property WybranyFormatArkusza As FormatArkusza
        Get
            Return CType(Math.Max(0, cmbFormatArkusza.SelectedIndex), FormatArkusza)
        End Get
    End Property

    ''' <summary>Folder i podstawa nazwy wybrane przyciskiem „Zmień...” (puste - folder sesji i nazwa domyślna).</summary>
    Private _folderWyniku As String = ""
    Private _podstawaWyniku As String = ""

    ''' <summary>
    ''' Pełna ścieżka pliku wynikowego dla wybranego formatu. Dawniej zawsze „_eksport_KxW” w folderze sesji (audyt ER-10);
    ''' arkusz zachowuje przedrostek, po którym rozpoznają go korekta obrazów w folderze i eksport CAD.
    ''' </summary>
    Private Function SciezkaWyniku() As String
        If _sesja Is Nothing Then Return ""
        Dim rodzaj = WybranyRodzaj
        Dim folder = If(_folderWyniku <> "", _folderWyniku, _folder)
        Dim podstawa = If(_podstawaWyniku <> "", _podstawaWyniku,
                          NazwaPlikuEksportu.PodstawaDomyslna(_folder, rodzaj, _sesja.Siatka.LiczbaKolumn, _sesja.Siatka.LiczbaWierszy,
                                                              FormKorektaFolderu.PrzedrostekArkusza))
        Return Path.Combine(folder, podstawa & NazwaPlikuEksportu.Przyrostek(rodzaj, WybranyFormatArkusza))
    End Function

    Private Sub OdswiezPlikWyniku()
        txtPlikWyniku.PokazSciezke(SciezkaWyniku(), ToolTip1)
    End Sub

    Private Sub btnPlikWyniku_Click(sender As Object, e As EventArgs) Handles btnPlikWyniku.Click
        If _sesja Is Nothing Then Return
        Dim sciezka = SciezkaWyniku()
        Dim przyrostek = NazwaPlikuEksportu.Przyrostek(WybranyRodzaj, WybranyFormatArkusza)
        Using okno As New SaveFileDialog With {
            .Title = "Plik wynikowy eksportu", .InitialDirectory = Path.GetDirectoryName(sciezka),
            .FileName = NazwaPlikuEksportu.PodstawaZeSciezki(sciezka), .OverwritePrompt = False, .AddExtension = False,
            .Filter = "Mapa (*" & przyrostek & ")|*" & przyrostek & "|Wszystkie pliki|*.*"}
            If okno.ShowDialog(Me) <> DialogResult.OK Then Return
            _folderWyniku = Path.GetDirectoryName(okno.FileName)
            _podstawaWyniku = NazwaPlikuEksportu.PodstawaZeSciezki(okno.FileName)
        End Using
        OdswiezPlikWyniku()
    End Sub

    ''' <summary>Czy plik (folder OruxMaps, tomy KMZ) wynikowy już istnieje - pytanie o zastąpienie przed eksportem.</summary>
    Private Shared Function WynikIstnieje(plik As String) As Boolean
        Return File.Exists(plik) OrElse Directory.Exists(plik) OrElse
               (plik.EndsWith(".kmz", StringComparison.OrdinalIgnoreCase) AndAlso EksportMapy.IstniejaceTomyKmz(plik).Any())
    End Function

    Private Function UtworzZadanie() As ZadanieEksportu
        Dim rodzaj As RodzajEksportu = WybranyRodzaj
        Dim formatArkusza = WybranyFormatArkusza
        _sesja.Zrodlo.BialePrzezroczyste = chkBialePodstawa.Checked
        Dim kOrder As Integer = 50
        If cboKolejnoscGarmin.SelectedIndex = 1 Then
            kOrder = 25
        ElseIf cboKolejnoscGarmin.SelectedIndex = 2 Then
            kOrder = 75
        End If
        Dim z As New ZadanieEksportu With {
            .Rodzaj = rodzaj, .Zrodlo = _sesja.Zrodlo, .Uklad = _sesja.Uklad, .Plik = SciezkaWyniku(),
            .JakoscJpeg = CInt(nudJakosc.Value), .MaksKafli = CInt(nudMaksKafli.Value), .PodzialNaTomy = chkPodzialNaTomy.Checked AndAlso rodzaj = RodzajEksportu.KmzGarmin,
            .KolejnoscRysowania = kOrder,
            .PoziomMin = CInt(Math.Min(nudPoziomMin.Value, nudPoziomMax.Value)), .PoziomMax = CInt(nudPoziomMax.Value), .KaflePng = chkPng.Checked,
            .Nakladka = chkNakladka.Checked AndAlso OpcjeEksportuUi.CzyObslugujeNakladke(rodzaj, formatArkusza), .Metadane = UtworzMetadane()}
        Dim mip = _opcjeMip.Kopia()
        mip.Wlaczona = chkKorekcjaMip.Checked
        z.KorekcjaMip = mip
        z.FormatArkusza = formatArkusza
        z.PiramidyGeoTiff = chkGeoTiffPiramidy.Checked
        z.Georeferencja = New OpcjeGeoreferencji With {.WorldFile = chkArkuszWorldFile.Checked, .Map = chkArkuszMap.Checked,
                                                       .Tab = chkArkuszTab.Checked, .Kml = chkArkuszKml.Checked}
        Dim czyArkusz As Boolean = rodzaj = RodzajEksportu.GeoTiff
        Dim czySiatki As Boolean = OpcjeEksportuUi.CzyObslugujeSiatki(rodzaj) AndAlso Not DlaCad
        If czySiatki Then z.SiatkaHeksagonalna = _heksy.Aktywna
        If czySiatki AndAlso chkSiatkaKilometrowa.Checked Then
            Dim km = If(_ustawieniaSiatkiKm, FormSiatkaKilometrowa.Domyslna(_sesja.Uklad)).Kopia()
            If Not OpcjeEksportuUi.CzyObslugujeRamkeArkusza(rodzaj) Then
                km.TylkoRamka = False
                km.BialyMarginesMm = 0
                km.Opisy = OpisySiatkiArkusza.Brak
            End If
            z.SiatkaKilometrowa = km
        End If
        If czyArkusz AndAlso Not String.IsNullOrEmpty(_plikSladuArkusza) Then
            z.PlikSladuWydruku = _plikSladuArkusza
        End If
        z.Nazwa = z.Metadane.Nazwa
        z.PlanObszaru = UtworzPlanSesji()
        z.NakladkiWektorowe = _nakladkiWektorowe
        For Each p In lstNakladki.Items.Cast(Of PozycjaNakladki)()
            z.Nakladki.Add(p.Warstwa)
        Next
        Return z
    End Function

    ''' <summary>Wybór użytkownika „piramidy w GeoTIFF” - pamiętany, gdy pole jest wyłączone dla JPEG i PNG.</summary>
    Private _piramidyWybrane As Boolean = True
    Private _ustawianiePiramid As Boolean

    Private Sub chkGeoTiffPiramidy_CheckedChanged(sender As Object, e As EventArgs) Handles chkGeoTiffPiramidy.CheckedChanged
        If Not _ustawianiePiramid AndAlso chkGeoTiffPiramidy.Enabled Then _piramidyWybrane = chkGeoTiffPiramidy.Checked
    End Sub

    Private Function WynikDoOtwarcia() As String
        If String.IsNullOrEmpty(_wyeksportowanyPlikSesji) Then Return ""
        If File.Exists(_wyeksportowanyPlikSesji) OrElse Directory.Exists(_wyeksportowanyPlikSesji) Then Return _wyeksportowanyPlikSesji
        If _wyeksportowanyPlikSesji.EndsWith(".kmz", StringComparison.OrdinalIgnoreCase) Then
            Dim pierwszyTom = EksportMapy.IstniejaceTomyKmz(_wyeksportowanyPlikSesji).FirstOrDefault()
            If Not String.IsNullOrEmpty(pierwszyTom) AndAlso File.Exists(pierwszyTom) Then Return pierwszyTom
        End If
        Dim folderWyniku = Path.GetDirectoryName(_wyeksportowanyPlikSesji)
        If Not String.IsNullOrEmpty(folderWyniku) AndAlso Directory.Exists(folderWyniku) Then Return folderWyniku
        Return ""
    End Function

    ''' <summary>Dostępność opcji, widoczność paneli wybranego formatu i podsumowanie planu eksportu.</summary>
    Private Sub UstawWidok()
        Dim wolny As Boolean = _przerwanie Is Nothing
        Dim celWyniku As String = If(wolny, WynikDoOtwarcia(), "")
        btnPokazPlik.Enabled = wolny AndAlso Not String.IsNullOrEmpty(celWyniku)
        btnWyslijNaTelefon.Enabled = wolny AndAlso File.Exists(celWyniku)
        _btnPodgladMbtiles.Visible = wolny AndAlso FormPodgladMbtiles.CzyMbtiles(celWyniku) AndAlso File.Exists(celWyniku)

        Dim rodzaj = WybranyRodzaj
        Dim opis = OpcjeEksportuUi.OpisFormatu(rodzaj)
        Dim piramida As Boolean = OpcjeEksportuUi.CzyPiramida(rodzaj)
        Dim obslugujePng As Boolean = OpcjeEksportuUi.CzyObslugujeKaflePng(rodzaj)
        Dim garmin As Boolean = rodzaj = RodzajEksportu.KmzGarmin OrElse rodzaj = RodzajEksportu.Jnx
        Dim geotiff As Boolean = rodzaj = RodzajEksportu.GeoTiff
        Dim formatArkusza = WybranyFormatArkusza

        _grpOpcjeFormatu.Text = "Opcje formatu: " & opis.Nazwa
        _lblWskazowkaFormatu.Text = opis.Wskazowka

        _pnlOpcjePiramidy.Visible = piramida
        _pnlKaflePng.Visible = obslugujePng
        _pnlOpcjeKmzGarmin.Visible = (rodzaj = RodzajEksportu.KmzGarmin)
        _pnlOpcjeGarminKolejnosc.Visible = garmin
        Dim maSiatki = OpcjeEksportuUi.CzyObslugujeSiatki(rodzaj) AndAlso Not DlaCad
        _pnlOpcjeArkusza.Visible = geotiff
        _pnlSiatkiMapy.Visible = maSiatki
        _pnlDopasujLimit.Visible = piramida

        'Opcje arkusza
        cmbFormatArkusza.Enabled = wolny AndAlso geotiff
        For Each c As CheckBox In {chkArkuszWorldFile, chkArkuszMap, chkArkuszTab, chkArkuszKml}
            c.Enabled = wolny AndAlso geotiff
        Next
        ' Piramidy są częścią pliku TIFF. Przy arkuszu JPEG lub PNG zaznaczone pole sugerowało, że powstanie GeoTIFF,
        ' więc jest wtedy odznaczone i wyłączone, a po powrocie do GeoTIFF wraca wybór użytkownika.
        Dim tiff = formatArkusza = FormatArkusza.GeoTiff OrElse formatArkusza = FormatArkusza.GeoTiffJpeg
        _ustawianiePiramid = True
        chkGeoTiffPiramidy.Checked = tiff AndAlso _piramidyWybrane
        _ustawianiePiramid = False
        chkGeoTiffPiramidy.Enabled = wolny AndAlso geotiff AndAlso tiff
        _heksy.Enabled = wolny AndAlso maSiatki AndAlso _sesja IsNot Nothing
        chkSiatkaKilometrowa.Enabled = wolny AndAlso maSiatki
        _btnSiatkaKm.Enabled = wolny AndAlso maSiatki AndAlso _sesja IsNot Nothing
        AktualizujOpisySiatek(rodzaj)
        btnSladWydruku.Enabled = wolny AndAlso geotiff
        btnUsunSlad.Enabled = wolny AndAlso geotiff AndAlso Not String.IsNullOrEmpty(_plikSladuArkusza)
        btnUsunSlad.Visible = Not String.IsNullOrEmpty(_plikSladuArkusza)
        If _btnAtlasZArkusza IsNot Nothing Then _btnAtlasZArkusza.Enabled = wolny AndAlso _sesja IsNot Nothing
        If _btnCadZArkusza IsNot Nothing Then
            _btnCadZArkusza.Visible = Not DlaCad
            _btnCadZArkusza.Enabled = wolny AndAlso _sesja IsNot Nothing
        End If

        'Opcje piramidy i Garmina
        nudPoziomMin.Enabled = wolny AndAlso piramida
        nudPoziomMax.Enabled = wolny AndAlso piramida
        nudMaksKafli.Enabled = wolny AndAlso (rodzaj = RodzajEksportu.KmzGarmin)
        chkPodzialNaTomy.Enabled = wolny AndAlso (rodzaj = RodzajEksportu.KmzGarmin)
        cboKolejnoscGarmin.Enabled = wolny AndAlso garmin
        nudLimit.Enabled = wolny AndAlso _sesja IsNot Nothing AndAlso piramida
        btnDopasuj.Enabled = wolny AndAlso _sesja IsNot Nothing AndAlso piramida

        'Przezroczystość i nakładki
        Dim obslugujeNakladke = OpcjeEksportuUi.CzyObslugujeNakladke(rodzaj, formatArkusza)
        chkNakladka.Visible = (rodzaj <> RodzajEksportu.Jnx AndAlso rodzaj <> RodzajEksportu.TrekBuddy)
        chkNakladka.Text = OpcjeEksportuUi.EtykietaNakladki(rodzaj)
        chkNakladka.Enabled = wolny AndAlso obslugujeNakladke
        chkPng.Enabled = wolny AndAlso obslugujePng AndAlso Not (chkNakladka.Checked AndAlso chkNakladka.Enabled)
        chkBialePodstawa.Enabled = wolny

        'Jakość JPEG
        Dim uzywaJpeg = OpcjeEksportuUi.CzyUzywaJpeg(rodzaj, formatArkusza, chkPng.Checked, chkNakladka.Checked AndAlso chkNakladka.Enabled)
        nudJakosc.Enabled = wolny AndAlso uzywaJpeg
        _lblHintJakosc.Visible = wolny AndAlso Not uzywaJpeg

        'Korekta obrazu
        chkKorekcjaMip.Enabled = wolny
        AktualizujPrzyciskMip()

        'Nakładki z innych folderów
        lstNakladki.Enabled = wolny
        btnDodajNakladke.Enabled = wolny AndAlso _sesja IsNot Nothing
        Dim zaznaczonyIdx = lstNakladki.SelectedIndex
        Dim zaznaczona = TryCast(lstNakladki.SelectedItem, PozycjaNakladki)
        btnUsunNakladke.Enabled = wolny AndAlso zaznaczona IsNot Nothing
        _btnNakladkaGora.Enabled = wolny AndAlso zaznaczonyIdx > 0
        _btnNakladkaDol.Enabled = wolny AndAlso zaznaczonyIdx >= 0 AndAlso zaznaczonyIdx < lstNakladki.Items.Count - 1
        nudKrycie.Enabled = wolny AndAlso zaznaczona IsNot Nothing
        chkBialeNakladka.Enabled = wolny AndAlso zaznaczona IsNot Nothing
        AktualizujNaglowekNakladek()
        If _btnNakladkiWektorowe IsNot Nothing Then _btnNakladkiWektorowe.Enabled = wolny
        AktualizujOpisNakladekWektorowych()

        'Panel formatów i główne akcje
        If _grpFormat IsNot Nothing Then _grpFormat.Enabled = wolny
        btnWielowarstwowyMbtiles.Enabled = wolny
        btnFolder.Enabled = wolny
        btnOszacuj.Enabled = wolny AndAlso _sesja IsNot Nothing
        btnPlikWyniku.Enabled = wolny AndAlso _sesja IsNot Nothing
        btnEksportuj.Enabled = wolny AndAlso _sesja IsNot Nothing
        If _btnDodajDoKolejki IsNot Nothing Then _btnDodajDoKolejki.Enabled = wolny AndAlso _sesja IsNot Nothing
        UstawStylPrzyciskuEksportuj(btnEksportuj.Enabled)
        btnPrzerwij.Visible = Not wolny
        btnPrzerwij.Enabled = Not wolny
        If _btnZamknij IsNot Nothing Then _btnZamknij.Visible = wolny

        Dim etykietaWysylki = If(Not String.IsNullOrEmpty(celWyniku),
                                 OpcjeEksportuUi.EtykietaWysylki(celWyniku),
                                 OpcjeEksportuUi.EtykietaWysylki(NazwaPlikuEksportu.Przyrostek(rodzaj, formatArkusza)))
        btnWyslijNaTelefon.Text = etykietaWysylki

        OdswiezStylFormatow()
        OdswiezPlikWyniku()
        UlozPrawaKolumne()

        lblPlan.Text = ""
        lblRozmiar.Visible = Not String.IsNullOrEmpty(lblRozmiar.Text)
        If _sesja Is Nothing Then Exit Sub

        Dim z = UtworzZadanie()
        If z.Rodzaj = RodzajEksportu.GeoTiff OrElse z.Rodzaj = RodzajEksportu.TrekBuddy Then
            Dim siatkaZMarginesem = z.SiatkaKilometrowa
            If z.Rodzaj = RodzajEksportu.GeoTiff AndAlso siatkaZMarginesem IsNot Nothing AndAlso
               (siatkaZMarginesem.TylkoRamka OrElse siatkaZMarginesem.StopkaRedakcyjna) AndAlso
               siatkaZMarginesem.BialyMarginesMm <= 0 Then
                siatkaZMarginesem = siatkaZMarginesem.Kopia()
                siatkaZMarginesem.BialyMarginesMm = RamkaArkusza.DomyslnyMarginesMm
            End If
            Dim margines = If(z.Rodzaj = RodzajEksportu.GeoTiff,
                              RamkaArkusza.MarginesPiksele(If(siatkaZMarginesem?.BialyMarginesMm, 0)),
                              0)
            Dim marginesDol = If(z.Rodzaj = RodzajEksportu.GeoTiff,
                                 RamkaArkusza.MarginesDolnyPiksele(siatkaZMarginesem),
                                 0)
            Dim sz As Long = _sesja.Siatka.SzerokoscPx + 2L * margines
            Dim wy As Long = _sesja.Siatka.WysokoscPx + CLng(margines) + CLng(marginesDol)
            Dim bokTb As Integer = MapaTrekBuddy.BokSegmentu
            Dim dopisekMarginesu = If(marginesDol > margines, " (z marginesem i stopką)", If(margines > 0, " (z marginesem)", ""))
            lblPlan.Text = If(z.Rodzaj = RodzajEksportu.GeoTiff,
                              "Arkusz " & sz.ToString("N0") & " × " & wy.ToString("N0") & " px, " & cmbFormatArkusza.Text & dopisekMarginesu,
                              "Kafle " & bokTb & " px: " & (((sz + bokTb - 1) \ bokTb) * ((wy + bokTb - 1) \ bokTb)).ToString("N0") & ", JPEG")
            Exit Sub
        End If
        If z.Piramida Then
            lblPlan.Text = "Kafle: do " & EksportMapy.LiczbaKafliMBTiles(z).ToString("N0") & " (poziomy " & z.PoziomMin & "–" & z.PoziomMax &
                           "), " & If(z.Png, "PNG", "JPEG")
        Else
            Dim plan = EksportMapy.PlanKmz(z)
            If z.PodzialNaTomy Then
                Dim tomy = plan.WyznaczTomy(z.MaksKafli)
                lblPlan.Text = "Kafle: " & plan.LiczbaKafli & " (podział na " & tomy.Count & " tomów po maks. " & z.MaksKafli & " kafli)" &
                               If(z.Png, ", PNG", ", JPEG")
            Else
                lblPlan.Text = "Kafle: " & plan.Kolumny & " × " & plan.Wiersze & " = " & plan.LiczbaKafli &
                               If(plan.Pomniejszenie > 1.001, ", zmniejszone " & plan.Pomniejszenie.ToString("0.0") & "× (limit)", ", pełna rozdzielczość") &
                               If(z.Png, ", PNG", ", JPEG")
            End If
        End If
    End Sub

    Private Sub OpcjeZmienione(sender As Object, e As EventArgs) Handles cmbFormatArkusza.SelectedIndexChanged, chkArkuszWorldFile.CheckedChanged, chkArkuszMap.CheckedChanged, chkArkuszTab.CheckedChanged, chkArkuszKml.CheckedChanged, chkKorekcjaMip.CheckedChanged,
                                                                    cboKolejnoscGarmin.SelectedIndexChanged, chkPodzialNaTomy.CheckedChanged, nudMaksKafli.ValueChanged,
                                                                    nudPoziomMin.ValueChanged, nudPoziomMax.ValueChanged, chkPng.CheckedChanged,
                                                                    chkNakladka.CheckedChanged, chkBialePodstawa.CheckedChanged, nudJakosc.ValueChanged,
                                                                    chkSiatkaKilometrowa.CheckedChanged
        If _ladowanie Then Exit Sub
        Dim rb = TryCast(sender, RadioButton)
        If rb IsNot Nothing AndAlso Not rb.Checked Then Exit Sub
        If chkKorekcjaMip.Checked <> _opcjeMip.Wlaczona Then
            _opcjeMip.Wlaczona = chkKorekcjaMip.Checked
            If chkKorekcjaMip.Checked AndAlso _opcjeMip.Profil = ProfilKorektyRastra.Brak Then
                _opcjeMip.UstawWgProfilu(ProfilKorektyRastra.GarminMip)
            End If
            AktualizujPrzyciskMip()
        End If
        lblRozmiar.Text = ""
        UstawWidok()
    End Sub

    Private Sub btnSladWydruku_Click(sender As Object, e As EventArgs) Handles btnSladWydruku.Click
        Using dlg As New OpenFileDialog()
            dlg.Filter = "Pliki tras (*.gpx;*.kml;*.kmz)|*.gpx;*.kml;*.kmz|Wszystkie pliki (*.*)|*.*"
            dlg.Title = "Wybierz plik śladu trasy dla arkusza"
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                _plikSladuArkusza = dlg.FileName
                lblSladInfo.Text = Path.GetFileName(_plikSladuArkusza)
                ToolTip1.SetToolTip(lblSladInfo, _plikSladuArkusza)
                UstawWidok()
            End If
        End Using
    End Sub

    Private Sub btnUsunSlad_Click(sender As Object, e As EventArgs) Handles btnUsunSlad.Click
        _plikSladuArkusza = ""
        lblSladInfo.Text = ""
        ToolTip1.SetToolTip(lblSladInfo, "")
        UstawWidok()
    End Sub

    Private Sub btnFolder_Click(sender As Object, e As EventArgs) Handles btnFolder.Click
        dlgFolder.SelectedPath = _folder
        If dlgFolder.ShowDialog = DialogResult.OK Then
            ZmienFolderSesji(dlgFolder.SelectedPath)
        End If
    End Sub

    Private Sub ZmienFolderSesji(sciezka As String)
        If String.IsNullOrWhiteSpace(sciezka) Then Return
        _folder = If(sciezka.EndsWith("\"), sciezka, sciezka & "\")
        'inna sesja - nazwa, folder wyniku i stan ostatniego eksportu znów domyślne
        _folderWyniku = ""
        _podstawaWyniku = ""
        _wyeksportowanyPlikSesji = ""
        WczytajSesje()
        UsunNiepasujaceNakladki()
        UstawWidok()
    End Sub

    Protected Overrides Sub OnDragEnter(drgevent As DragEventArgs)
        MyBase.OnDragEnter(drgevent)
        If _przerwanie Is Nothing AndAlso drgevent.Data.GetDataPresent(DataFormats.FileDrop) Then
            Dim elementy = TryCast(drgevent.Data.GetData(DataFormats.FileDrop), String())
            If elementy IsNot Nothing AndAlso elementy.Any(Function(p) Directory.Exists(p) AndAlso File.Exists(Path.Combine(p, "conf.txt"))) Then
                drgevent.Effect = DragDropEffects.Copy
                Exit Sub
            End If
        End If
        drgevent.Effect = DragDropEffects.None
    End Sub

    Protected Overrides Sub OnDragDrop(drgevent As DragEventArgs)
        MyBase.OnDragDrop(drgevent)
        If _przerwanie IsNot Nothing OrElse Not drgevent.Data.GetDataPresent(DataFormats.FileDrop) Then Exit Sub
        Dim elementy = TryCast(drgevent.Data.GetData(DataFormats.FileDrop), String())
        If elementy Is Nothing Then Exit Sub
        Dim folder = elementy.FirstOrDefault(Function(p) Directory.Exists(p) AndAlso File.Exists(Path.Combine(p, "conf.txt")))
        If Not String.IsNullOrEmpty(folder) Then
            ZmienFolderSesji(folder)
        End If
    End Sub

#Region "Warstwy nakładane"

    Private Sub AktualizujNaglowekNakladek()
        If _btnRozwinNakladki Is Nothing Then Return
        Dim strzalka = If(_pnlTrescNakladek.Visible, "▾", "▸")
        _btnRozwinNakladki.Text = $"{strzalka} Nakładki z innych folderów ({lstNakladki.Items.Count})"
    End Sub

    Private Sub btnRozwinNakladki_Click(sender As Object, e As EventArgs)
        _pnlTrescNakladek.Visible = Not _pnlTrescNakladek.Visible
        AktualizujNaglowekNakladek()
        UlozPrawaKolumne()
    End Sub

    Private Sub btnDodajNakladke_Click(sender As Object, e As EventArgs) Handles btnDodajNakladke.Click
        If _sesja Is Nothing Then Exit Sub
        dlgFolder.SelectedPath = _folder
        If dlgFolder.ShowDialog <> DialogResult.OK Then Exit Sub
        Dim folder As String = dlgFolder.SelectedPath & "\"
        If String.Equals(folder, _folder, StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show(Me, "Wskaż folder innej sesji pobierania niż folder mapy podstawowej.", "Eksport mapy", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Exit Sub
        End If
        Dim blad As String = ""
        Dim s = SesjaEksportu.Odczytaj(folder, blad)
        If s Is Nothing Then
            MessageBox.Show(Me, blad, "Eksport mapy", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Exit Sub
        End If
        If s.Zrodlo.LiczbaSegmentow = 0 Then
            MessageBox.Show(Me, "W folderze nie ma pobranych segmentów.", "Eksport mapy", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Exit Sub
        End If
        'warstwa musi pokrywać choć część mapy podstawowej
        If Not Pokrywa(_sesja, s) Then
            MessageBox.Show(Me, "Segmenty z tego folderu nie pokrywają obszaru mapy podstawowej.", "Eksport mapy", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Exit Sub
        End If
        'wypalanie białego tła tylko na wyraźne życzenie użytkownika (chkBialeNakladka), żeby nie niszczyć jasnych detali JPEG
        s.Zrodlo.BialePrzezroczyste = False
        Dim p As New PozycjaNakladki With {.Sesja = s, .Warstwa = New WarstwaEksportu With {
            .Zrodlo = s.Zrodlo, .Uklad = s.Uklad, .Krycie = 1, .Opis = s.Opis, .AdresSerwera = s.AdresSerwera}}
        lstNakladki.Items.Add(p)
        lstNakladki.SelectedItem = p
        _pnlTrescNakladek.Visible = True
        lblRozmiar.Text = ""
        UstawWidok()
    End Sub

    Private Sub btnUsunNakladke_Click(sender As Object, e As EventArgs) Handles btnUsunNakladke.Click
        If lstNakladki.SelectedIndex < 0 Then Exit Sub
        lstNakladki.Items.RemoveAt(lstNakladki.SelectedIndex)
        lblRozmiar.Text = ""
        UstawWidok()
    End Sub

    Private Sub btnNakladkaGora_Click(sender As Object, e As EventArgs)
        PrzesunNakladke(-1)
    End Sub

    Private Sub btnNakladkaDol_Click(sender As Object, e As EventArgs)
        PrzesunNakladke(1)
    End Sub

    Private Sub PrzesunNakladke(kierunek As Integer)
        Dim i = lstNakladki.SelectedIndex
        If i < 0 Then Exit Sub
        Dim cel = i + kierunek
        If cel < 0 OrElse cel >= lstNakladki.Items.Count Then Exit Sub
        Dim element = lstNakladki.Items(i)
        _ustawianie = True
        Try
            lstNakladki.Items.RemoveAt(i)
            lstNakladki.Items.Insert(cel, element)
            lstNakladki.SelectedIndex = cel
        Finally
            _ustawianie = False
        End Try
        lblRozmiar.Text = ""
        UstawWidok()
    End Sub

    Private Sub lstNakladki_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lstNakladki.SelectedIndexChanged
        Dim p = TryCast(lstNakladki.SelectedItem, PozycjaNakladki)
        If p IsNot Nothing Then
            _ustawianie = True
            Try
                nudKrycie.Value = Math.Max(nudKrycie.Minimum, Math.Min(nudKrycie.Maximum, CDec(Math.Round(p.Warstwa.Krycie * 100))))
                chkBialeNakladka.Checked = p.Warstwa.Zrodlo.BialePrzezroczyste
            Finally
                _ustawianie = False
            End Try
        End If
        UstawWidok()
    End Sub

    Private Sub WarstwaZmieniona(sender As Object, e As EventArgs) Handles nudKrycie.ValueChanged, chkBialeNakladka.CheckedChanged
        If _ustawianie Then Exit Sub
        Dim i As Integer = lstNakladki.SelectedIndex
        Dim p = TryCast(lstNakladki.SelectedItem, PozycjaNakladki)
        If p Is Nothing Then Exit Sub
        p.Warstwa.Krycie = nudKrycie.Value / 100D
        p.Warstwa.Zrodlo.BialePrzezroczyste = chkBialeNakladka.Checked
        'odświeżenie opisu pozycji listy
        _ustawianie = True
        Try
            lstNakladki.Items(i) = p
            lstNakladki.SelectedIndex = i
        Finally
            _ustawianie = False
        End Try
        lblRozmiar.Text = ""
    End Sub

#End Region

#Region "Rozmiar pliku"

    ''' <summary>Blokuje opcje na czas pracy w tle; zwraca token przerwania.</summary>
    Private Function RozpocznijPrace() As CancellationToken
        _przerwanie = New CancellationTokenSource()
        UstawWidok()
        Return _przerwanie.Token
    End Function

    Private Sub ZakonczPrace()
        If _przerwanie IsNot Nothing Then
            _przerwanie.Dispose()
            _przerwanie = Nothing
        End If
        If Not Me.IsDisposed AndAlso Not Me.Disposing Then
            UstawWidok()
        End If
    End Sub

    Private Async Sub btnOszacuj_Click(sender As Object, e As EventArgs) Handles btnOszacuj.Click
        If _sesja Is Nothing OrElse _przerwanie IsNot Nothing Then Exit Sub
        Dim z = UtworzZadanie()
        Dim token = RozpocznijPrace()
        Komunikat("Trwa szacowanie rozmiaru pliku (renderowanie próbnych kafli)...", Color.Black)
        Try
            Dim s = Await Task.Run(Function() EksportMapy.SzacujRozmiar(z, z.PoziomMax, token))
            If Me.IsDisposed OrElse Me.Disposing Then Exit Sub
            PokazSzacunek(s, z)
        Catch ex As OperationCanceledException
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then Komunikat("Przerwano szacowanie rozmiaru", Color.Red)
        Catch ex As Exception
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then Komunikat("Nie udało się oszacować rozmiaru: " & OpisBledu.Z(ex), Color.Red)
        Finally
            ZakonczPrace()
        End Try
    End Sub

    Private Sub PokazSzacunek(s As SzacunekRozmiaru, z As ZadanieEksportu)
        If s.Probki = 0 Then
            lblRozmiar.Text = "brak danych do oszacowania"
            Komunikat("W obszarze mapy nie znaleziono segmentów z danymi.", Color.Red)
            Exit Sub
        End If
        lblRozmiar.Text = "ok. " & SzacunekRozmiaru.Tekst(s.Bajty) & " (" & s.LiczbaKafli.ToString("N0") & " kafli)"
        If s.Poziomy.Count > 0 Then
            Komunikat("Szacowany rozmiar poziomów: " & String.Join("; ", s.Poziomy.Select(Function(p) p.Key & ": " & SzacunekRozmiaru.Tekst(p.Value))) &
                      ". Szacunek na podstawie " & s.Probki & " próbnych kafli — rzeczywisty rozmiar może się różnić o kilkadziesiąt procent.", Color.Black)
        Else
            Komunikat("Szacunek na podstawie " & s.Probki & " próbnych kafli — rzeczywisty rozmiar może się różnić o kilkadziesiąt procent.", Color.Black)
        End If
    End Sub

    ''' <summary>Najwyższy poziom powiększenia, przy którym mapa mieści się w limicie rozmiaru.</summary>
    Private Async Sub btnDopasuj_Click(sender As Object, e As EventArgs) Handles btnDopasuj.Click
        If _sesja Is Nothing OrElse _przerwanie IsNot Nothing Then Exit Sub
        Dim z = UtworzZadanie()
        If Not z.Piramida Then Exit Sub
        Dim gora As Integer = Math.Max(z.PoziomMin, Math.Min(CInt(nudPoziomMax.Maximum), PoziomNaturalny()))
        Dim limit As Long = CLng(nudLimit.Value) * 1024L * 1024L
        Dim token = RozpocznijPrace()
        Komunikat("Trwa szacowanie rozmiaru poziomów " & z.PoziomMin & "–" & gora & "...", Color.Black)
        Try
            Dim s = Await Task.Run(Function() EksportMapy.SzacujRozmiar(z, gora, token))
            If Me.IsDisposed OrElse Me.Disposing Then Exit Sub
            If s.Probki = 0 Then
                Komunikat("W obszarze mapy nie znaleziono segmentów z danymi.", Color.Red)
                Exit Sub
            End If
            Dim poziom As Integer = EksportMapy.PoziomDlaLimitu(s, limit)
            If poziom < 0 Then
                Komunikat("Już sam poziom " & z.PoziomMin & " przekracza limit (" & SzacunekRozmiaru.Tekst(s.Poziomy.First().Value) &
                          ") — zwiększ limit albo obniż najniższy poziom powiększenia.", Color.Red)
                Exit Sub
            End If
            nudPoziomMax.Value = Math.Max(nudPoziomMax.Minimum, Math.Min(nudPoziomMax.Maximum, CDec(poziom)))
            Dim bajty As Long = s.Poziomy.Where(Function(p) p.Key <= poziom).Sum(Function(p) p.Value)
            lblRozmiar.Text = "ok. " & SzacunekRozmiaru.Tekst(bajty)
            Komunikat("Najwyższy poziom powiększenia mieszczący się w limicie " & nudLimit.Value & " MB: " & poziom &
                      If(poziom >= gora, " (pełna szczegółowość segmentów)", " (pełna szczegółowość segmentów to poziom " & gora & ")") &
                      ". Szacowany rozmiar: " & SzacunekRozmiaru.Tekst(bajty) & ".", Color.Green)
        Catch ex As OperationCanceledException
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then Komunikat("Przerwano szacowanie rozmiaru", Color.Red)
        Catch ex As Exception
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then Komunikat("Nie udało się oszacować rozmiaru: " & OpisBledu.Z(ex), Color.Red)
        Finally
            ZakonczPrace()
        End Try
    End Sub

#End Region

    Private Sub DodajEksportDoKolejki(sender As Object, e As EventArgs)
        If _sesja Is Nothing Then Exit Sub
        Dim kolejka = KolejkaSesjiService.SprobujOtworzyc(Me)
        If kolejka Is Nothing Then Exit Sub
        Dim z = UtworzZadanie()
        Dim conf As KonfiguracjaSesji
        Try
            conf = KonfiguracjaSesji.Wczytaj(Path.Combine(_sesja.Folder, "conf.txt"), KodowanieSystemowe())
        Catch ex As Exception
            MessageBox.Show(Me, "Nie udało się odczytać pliku conf.txt sesji: " & OpisBledu.Z(ex),
                            "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Exit Sub
        End Try
        Dim odmowa = OpcjePozaKolejka.PowodOdmowy(z, conf.TrekBuddy)
        If odmowa <> "" Then
            MessageBox.Show(Me, odmowa, "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If
        'opis nie może wymieniać warstw, których kolejka nie narysuje (OpcjePozaKolejka.Pomijane)
        z.Metadane = UtworzMetadane(zNakladkami:=False)
        z.Nazwa = z.Metadane.Nazwa
        Dim eksport As ParametryEksportuKolejki
        Try
            eksport = PrzygotowanieZadania.UtworzParametryEksportu(z)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            MessageBox.Show(Me, "Nie udało się odczytać pliku śladu lub nakładki wektorowej: " & OpisBledu.Z(ex),
                            "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Exit Sub
        End Try
        Dim pomijane = OpcjePozaKolejka.Pomijane(z)
        If pomijane.Count > 0 AndAlso
           MessageBox.Show(Me, "Kolejka nie zapamiętuje tych ustawień i zapisze mapę bez nich:" & vbCrLf & "• " & String.Join(vbCrLf & "• ", pomijane) &
                           vbCrLf & vbCrLf & "Dodać zadanie mimo to? Mapę ze wszystkimi ustawieniami zapisze przycisk eksportu.",
                           "Kolejka zadań", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then
            Exit Sub
        End If
        Dim planSesji = UtworzPlanSesji()
        'bez obrysu kolejka wymagałaby wszystkich segmentów prostokąta, także tych celowo niepobranych
        Dim geometria = If(planSesji IsNot Nothing AndAlso planSesji.Obszar.Rodzaj <> RodzajObszaruPobierania.Prostokat,
                           GeometriaSesji.DoJson(planSesji.Obszar), "")
        Dim def As New DefinicjaZadaniaKolejki With {
            .Nazwa = If(String.IsNullOrWhiteSpace(z.Nazwa), Path.GetFileNameWithoutExtension(z.Plik), z.Nazwa),
            .RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje,
            .FolderSesji = _sesja.Folder,
            .Obszar = New ParametryObszaruKolejki With {
                .KodEpsg = _sesja.Uklad.Epsg,
                .XDol = _sesja.Siatka.Obszar.XDol,
                .XGora = _sesja.Siatka.Obszar.XGora,
                .YLewy = _sesja.Siatka.Obszar.YLewy,
                .YPrawy = _sesja.Siatka.Obszar.YPrawy,
                .PikselMetry = _sesja.Siatka.RozmiarPiksela,
                .BokSegmentuPiksele = _sesja.Siatka.BokSegmentuPx,
                .NumeracjaTekst = conf.Numeracja,
                .IdentyfikatorPlanu = If(planSesji?.IdentyfikatorPlanu, conf.IdentyfikatorPlanu),
                .GeometriaObszaru = geometria
            },
            .Pobieranie = New ParametryPobieraniaKolejki With {
                .FormatObrazu = If(String.IsNullOrWhiteSpace(conf.Format), "jpeg", conf.Format),
                .Prefiks = If(conf.Prefiks, "_")
            },
            .Eksport = eksport
        }
        Using dlg As New FormDodajZadanie(def, trybEdycjiNazwy:=False)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                kolejka.DodajZadanie(dlg.Zadanie)
                Komunikat("Dodano eksport do kolejki zadań: " & dlg.Zadanie.Nazwa, Color.DarkGreen)
            End If
        End Using
    End Sub

    Private Async Sub btnEksportuj_Click(sender As Object, e As EventArgs) Handles btnEksportuj.Click
        If _sesja Is Nothing OrElse _przerwanie IsNot Nothing Then Exit Sub
        If KolejkaSesjiService.CzyPracujeJesliUtworzona Then
            MessageBox.Show(Me, "Trwa wykonywanie kolejki zadań. W pierwszym wydaniu nie można uruchomić równoległego eksportu.",
                            "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Exit Sub
        End If
        'segmenty z pustym podkładem lub cieniowaniem w ramach aktywnego planu: ponowienie w oknie głównym albo eksport mimo to
        Dim planSesji = UtworzPlanSesji()
        If planSesji IsNot Nothing Then
            Dim confSesji As KonfiguracjaSesji = Nothing
            Try
                confSesji = KonfiguracjaSesji.Wczytaj(Path.Combine(_sesja.Folder, "conf.txt"), KodowanieSystemowe())
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się odczytać pliku conf.txt sesji: " & OpisBledu.Z(ex),
                                "Eksport mapy", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Exit Sub
            End Try
            Dim raportKompletnosci = KontrolaKompletnosciSesji.Sprawdz(_sesja.Folder, _sesja.Siatka, _sesja.Uklad,
                                                                       confSesji.Format, confSesji.Prefiks,
                                                                       Siatka.StylZTekstu(confSesji.Numeracja), confSesji.TrekBuddy, planSesji)
            If raportKompletnosci.Brakujace > 0 Then
                If MessageBox.Show(Me,
                                   $"W sesji brakuje {raportKompletnosci.Brakujace} z {raportKompletnosci.Wymagane} segmentów planu (m.in. {String.Join(", ", raportKompletnosci.NazwyBrakujacych.Take(5))})." &
                                   vbCrLf & vbCrLf & "Kontynuować eksport mimo braków?",
                                   "Niekompletna sesja", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then
                    Exit Sub
                End If
            End If
        End If
        Dim puste = StanSegmentowSesji.WczytajPusteWarstwy(_sesja.Folder, _sesja.Siatka, planSesji?.IdentyfikatorPlanu)
        If planSesji IsNot Nothing Then
            puste = puste.Where(Function(p) planSesji.CzyNalezyDoObszaru(p.Wiersz, p.Kolumna)).ToList()
        End If
        If puste.Count > 0 AndAlso Not String.Equals(_pusteZaakceptowane, _sesja.Folder, StringComparison.OrdinalIgnoreCase) Then
            If OknoPustychWarstw.CzyPonowic(Me, puste) Then
                _folderPonowieniaPustych = _sesja.Folder
                DialogResult = DialogResult.Retry
                Close()
                Exit Sub
            End If
            _pusteZaakceptowane = _sesja.Folder
        End If
        Dim z = UtworzZadanie()
        'ponowny eksport (np. po zmianie powiększeń) nadpisywał poprzedni plik bez pytania (audyt ER-10)
        If WynikIstnieje(z.Plik) Then
            If MessageBox.Show("Plik " & z.Plik & " już istnieje." & vbCrLf & vbCrLf &
                               "Zastąpić go? Wybierz Nie, aby zmienić nazwę przyciskiem 'Zmień…' przy polu Plik wynikowy.",
                               "Eksport mapy", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then
                btnPlikWyniku.Focus()
                Exit Sub
            End If
        End If
        If z.Piramida AndAlso EksportMapy.LiczbaKafliMBTiles(z) > 2000000 Then
            If MessageBox.Show("Eksport obejmie ponad 2 mln kafli i może trwać bardzo długo. Kontynuować?", "Eksport kafli",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Exit Sub
        End If

        Dim szacunekWynikuBajty = CLng(Math.Max(1, _sesja.Siatka.LiczbaSegmentow)) * 256L * 1024L
        Dim prognoza = PrognozaMiejsca.Oblicz(New ZadanieZapotrzebowaniaMiejsca With {
            .FolderSesji = _sesja.Folder,
            .SciezkaPlikuWynikowego = z.Plik,
            .PlikWynikowyBajty = szacunekWynikuBajty,
            .PlikiRoboczeBajty = szacunekWynikuBajty,
            .CzyPodmianaIstniejacego = WynikIstnieje(z.Plik),
            .KopiaPodmianyBajty = If(WynikIstnieje(z.Plik) AndAlso File.Exists(z.Plik), New FileInfo(z.Plik).Length, 0L)
        }, Function(korzen)
               Try
                   Return New DriveInfo(korzen).AvailableFreeSpace
               Catch
                   Return Nothing
               End Try
           End Function)
        Dim niedobory = prognoza.Where(Function(p) p.CzyNiedobor).ToList()
        If niedobory.Count > 0 Then
            Dim opisNiedoboru = String.Join(vbCrLf, niedobory.Select(Function(n) n.Opis))
            If MessageBox.Show(Me, "Na dysku może zabraknąć miejsca na eksport:" & vbCrLf & vbCrLf & opisNiedoboru & vbCrLf & vbCrLf & "Kontynuować mimo to?",
                               "Mało miejsca na dysku", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then
                Exit Sub
            End If
        End If

        Dim folderWyniku = Path.GetDirectoryName(Path.GetFullPath(z.Plik))
        Dim wymaganiaBlokad As New List(Of (Folder As String, Tryb As TrybBlokadyZasobu)) From {
            (_sesja.Folder, TrybBlokadyZasobu.Wspoldzielony)
        }
        If Not String.IsNullOrWhiteSpace(folderWyniku) AndAlso Directory.Exists(folderWyniku) Then
            wymaganiaBlokad.Add((folderWyniku, TrybBlokadyZasobu.Wylaczny))
        End If
        Dim blokady = BlokadyZasobow.SprobujUzyskacWiele(wymaganiaBlokad)
        If Not blokady.CzySukces Then
            Dim komunikatBlokady = If(blokady.Stan = StanUzyskaniaBlokady.ZasobZajety,
                                      "Folder sesji lub folder wynikowy jest używany przez inną operację.",
                                      "Nie można uzyskać blokady zasobu: " & blokady.Opis)
            blokady.Dispose()
            MessageBox.Show(Me, komunikatBlokady, "Blokada zasobu", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If

        Dim token = RozpocznijPrace()
        _trwaEksport = True
        prgEksport.Value = 0
        prgEksport.Visible = True
        UlozPrawaKolumne()
        Komunikat("Trwa eksport do " & Path.GetFileName(z.Plik) & "...", Color.Black)

        Dim postep As New Progress(Of Integer)(Sub(p)
                                                   If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                                                       prgEksport.Value = Math.Max(0, Math.Min(100, p))
                                                   End If
                                               End Sub)
        Try
            Dim zapisane = Await Task.Run(
                Function()
                    If z.Rodzaj <> RodzajEksportu.GeoTiff Then Return EksportMapy.EksportujBezpiecznie(z, postep, token)
                    EksportMapy.Eksportuj(z, postep, token)
                    Return {z.Plik}
                End Function)
            OstatnieWyniki.Zapamietaj(zapisane, dopuszczajKmzGarmin:=(z.Rodzaj = RodzajEksportu.KmzGarmin))
            For Each plikWynik In zapisane
                RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(plikWynik, z.Rodzaj.ToString(), z.Zrodlo?.Folder)
            Next
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                prgEksport.Value = 100
                _wyeksportowanyPlikSesji = z.Plik
                If z.Rodzaj = RodzajEksportu.MBTiles Then _wyeksportowanyPlikSesji = zapisane(0)
                Select Case z.Rodzaj
                    Case RodzajEksportu.GeoTiff
                        Dim rozmiar As Long = If(File.Exists(z.Plik), New FileInfo(z.Plik).Length, 0)
                        _PlikArkusza = z.Plik
                        Dim brakujace = BrakujaceSegmentyPozaKorytarzem(z)
                        If brakujace.Count > 0 Then
                            Komunikat("Zapisano arkusz " & z.Plik & " (" & SzacunekRozmiaru.Tekst(rozmiar) & "), ale brakowało " & brakujace.Count &
                                      If(brakujace.Count = 1, " segmentu", " segmentów") & " (białe pola), m.in.: " & String.Join(", ", brakujace.Take(5)), Color.Red)
                        Else
                            'W trybie dla CAD przycisk „Eksport do CAD…” jest ukryty - dawny tekst odsyłał do niego (IN-E03)
                            Komunikat("Zapisano arkusz " & z.Plik & " (" & SzacunekRozmiaru.Tekst(rozmiar) & "). " &
                                      If(DlaCad, "Zamknij to okno - arkusz zostanie wybrany w oknie Eksport do CAD.",
                                         "Plik z georeferencją gotowy dla QGIS, Avenza Maps i QField. Do rysunku CAD (DXF / SCR) kliknij ""Eksport do CAD…""."), Color.Green)
                        End If
                    Case RodzajEksportu.TrekBuddy
                        Dim rozmiar As Long = If(File.Exists(z.Plik), New FileInfo(z.Plik).Length, 0)
                        Komunikat("Zapisano mapę TrekBuddy / Locus Map: " & z.Plik & " (" & SzacunekRozmiaru.Tekst(rozmiar) & "). Locus Map: skopiuj plik .tar do Locus/maps.", Color.Green)
                    Case RodzajEksportu.Jnx
                        Dim rozmiar As Long = If(File.Exists(z.Plik), New FileInfo(z.Plik).Length, 0)
                        Komunikat("Zapisano mapę BirdsEye: " & z.Plik & " (" & SzacunekRozmiaru.Tekst(rozmiar) & "). Skopiuj plik .jnx do folderu Garmin/BirdsEye w urządzeniu lub na karcie SD.", Color.Green)
                    Case RodzajEksportu.KmzGarmin
                        If z.PodzialNaTomy AndAlso Not File.Exists(z.Plik) Then
                            Komunikat("Zapisano tomy mapy Garmin Custom Maps w folderze " & Path.GetDirectoryName(z.Plik) & ". W menu odbiornika włączaj pojedyncze tomy w zależności od rejonu wędrówki.", Color.Green)
                        Else
                            Dim rozmiar As Long = If(File.Exists(z.Plik), New FileInfo(z.Plik).Length, 0)
                            Komunikat("Zapisano mapę Garmin Custom Maps: " & z.Plik & " (" & SzacunekRozmiaru.Tekst(rozmiar) & "). Skopiuj plik .kmz do folderu Garmin/CustomMaps w urządzeniu lub na karcie SD.", Color.Green)
                        End If
                    Case RodzajEksportu.MBTiles
                        Dim rozmiar As Long = If(File.Exists(z.Plik), New FileInfo(z.Plik).Length, 0)
                        Komunikat("Zapisano plik MBTiles: " & z.Plik & " (" & SzacunekRozmiaru.Tekst(rozmiar) & "). Zaimportuj go w Locus Map albo dodaj w menedżerze map OruxMaps.", Color.Green)
                    Case RodzajEksportu.GeoPackage
                        Dim rozmiar As Long = If(File.Exists(z.Plik), New FileInfo(z.Plik).Length, 0)
                        Komunikat("Zapisano plik GeoPackage: " & z.Plik & " (" & SzacunekRozmiaru.Tekst(rozmiar) & "). Plik rastrowy OGC gotowy do użycia w QField, Mergin Maps lub QGIS.", Color.Green)
                    Case RodzajEksportu.SQLiteDB
                        Dim rozmiar As Long = If(File.Exists(z.Plik), New FileInfo(z.Plik).Length, 0)
                        Komunikat("Zapisano plik SQLiteDB: " & z.Plik & " (" & SzacunekRozmiaru.Tekst(rozmiar) & "). OsmAnd: skopiuj do osmand/tiles; Locus Map: do Locus/maps.", Color.Green)
                    Case RodzajEksportu.OruxMaps
                        Komunikat("Zapisano mapę OruxMaps w folderze " & z.Plik & ". Skopiuj cały ten folder do folderu oruxmaps/mapfiles w telefonie.", Color.Green)
                    Case Else
                        Dim rozmiar As Long = If(File.Exists(z.Plik), New FileInfo(z.Plik).Length, 0)
                        Komunikat("Zapisano plik " & z.Plik & " (" & SzacunekRozmiaru.Tekst(rozmiar) & ")", Color.Green)
                End Select
            End If
            If Not IsDisposed AndAlso Not Form1.IsDisposed Then
                Form1.Komunikat("Wyeksportowano mapę do " & Path.GetFileName(z.Plik), Color.Green)
            End If
        Catch ex As OperationCanceledException
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                prgEksport.Visible = False
                Komunikat("Przerwano eksport", Color.Red)
            End If
        Catch ex As Exception
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                prgEksport.Visible = False
                Komunikat("Błąd eksportu: " & OpisBledu.Z(ex), Color.Red)
            End If
        Finally
            blokady.Dispose()
            _trwaEksport = False
            ZakonczPrace()
        End Try
    End Sub

    Private Function UtworzPlanSesji() As PlanSegmentowObszaru
        If _sesja Is Nothing OrElse _sesja.Siatka Is Nothing OrElse Not _sesja.Siatka.Poprawna Then Return Nothing
        Try
            Dim obszar = GeometriaSesji.WczytajZFolderu(_sesja.Folder)
            If obszar Is Nothing Then
                obszar = ObszarPobierania.ZProstokata(_sesja.Siatka.Obszar, _sesja.Uklad)
            End If
            Return PlanSegmentowObszaru.Utworz(obszar, _sesja.Siatka, _sesja.Uklad)
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    ''' <summary>
    ''' Brakujące segmenty arkusza bez tych spoza planu obszaru (korytarza lub poligonu) - przy pobieraniu
    ''' wybiórczym brak segmentów poza obszarem jest zamierzony (jak dawniej w oknie scalania).
    ''' </summary>
    Private Function BrakujaceSegmentyPozaKorytarzem(z As ZadanieEksportu) As List(Of String)
        Dim lista = z.BrakujaceSegmenty.ToList()
        If lista.Count = 0 Then Return lista
        If z.PlanObszaru IsNot Nothing AndAlso z.PlanObszaru.Obszar.Rodzaj <> RodzajObszaruPobierania.Prostokat Then
            Dim s = _sesja.Siatka
            Dim wPlanie As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each poz In z.PlanObszaru.WymienSegmentyDoPobrania()
                wPlanie.Add(z.Zrodlo.NazwaPliku(poz.Wiersz, poz.Kolumna))
            Next
            lista.RemoveAll(Function(n) Not wPlanie.Contains(n))
            Return lista
        End If
        Dim korytarz = Core.Korytarz.ZFolderu(_folder)
        If korytarz Is Nothing Then Return lista
        Dim siatka = _sesja.Siatka
        Dim wKorytarzu As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each klucz In korytarz.Segmenty(siatka, _sesja.Uklad)
            wKorytarzu.Add(z.Zrodlo.NazwaPliku(klucz \ siatka.LiczbaKolumn + 1, klucz Mod siatka.LiczbaKolumn + 1))
        Next
        lista.RemoveAll(Function(n) Not wKorytarzu.Contains(n))
        Return lista
    End Function

    Private Sub btnPokazPlik_Click(sender As Object, e As EventArgs) Handles btnPokazPlik.Click
        Dim cel = WynikDoOtwarcia()
        If Not String.IsNullOrEmpty(cel) Then
            Try
                If Directory.Exists(cel) Then
                    Process.Start(New ProcessStartInfo("explorer.exe", """" & cel & """") With {.UseShellExecute = True})
                ElseIf File.Exists(cel) Then
                    Process.Start(New ProcessStartInfo("explorer.exe", "/select,""" & cel & """") With {.UseShellExecute = True})
                End If
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się otworzyć folderu: " & OpisBledu.Z(ex), "Eksport mapy", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            End Try
        End If
    End Sub

    Private Sub btnWyslijNaTelefon_Click(sender As Object, e As EventArgs) Handles btnWyslijNaTelefon.Click
        Dim cel = WynikDoOtwarcia()
        If Not String.IsNullOrEmpty(cel) AndAlso File.Exists(cel) Then
            Dim ext = Path.GetExtension(cel).ToLowerInvariant()
            If ext = ".jnx" Then
                FormKopiujNaGarmina.PokazDlaPliku(Me, cel)
                Return
            ElseIf ext = ".kmz" AndAlso MenadzerGarminUsb.WykryjDyskiGarmina().Any() Then
                Dim odp = MessageBox.Show(Me, "Wykryto odbiornik Garmin podłączony przez USB." & vbCrLf & vbCrLf &
                                          "Czy chcesz skopiować mapę bezpośrednio do pamięci Garmina?" & vbCrLf &
                                          "(Wybierz 'Nie', aby wyświetlić kod QR do pobrania przez Wi-Fi)",
                                          "Kopiowanie na urządzenie", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
                If odp = DialogResult.Yes Then
                    FormKopiujNaGarmina.PokazDlaPliku(Me, cel)
                    Return
                ElseIf odp = DialogResult.Cancel Then
                    Return
                End If
            End If
            FormWyslijNaTelefon.PokazDlaPliku(Me, cel)
        End If
    End Sub

    Private Sub btnPodgladMip_Click(sender As Object, e As EventArgs) Handles btnPodgladMip.Click
        Dim probka As String = ZnajdzProbkeDoPodgladu()
        Using dlg As New FormPodgladMip(_opcjeMip, probka)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                _opcjeMip = dlg.Opcje
                chkKorekcjaMip.Checked = _opcjeMip.Wlaczona
                AktualizujPrzyciskMip()
            End If
        End Using
    End Sub

    ''' <summary>Zwraca ścieżkę do próbki obrazu z załadowanych warstw do eksportu (nakładka, sesja bazowa lub plik z folderu).</summary>
    Private Function ZnajdzProbkeDoPodgladu() As String
        ' 1. Jeśli zaznaczono nakładkę na liście, spróbuj pobrać próbkę z jej sesji
        Dim p = TryCast(lstNakladki.SelectedItem, PozycjaNakladki)
        If p IsNot Nothing AndAlso p.Sesja IsNot Nothing Then
            Dim plik = ProbkaZSesji(p.Sesja)
            If Not String.IsNullOrEmpty(plik) Then Return plik
        End If

        ' 2. Spróbuj pobrać próbkę z sesji bazowej
        If _sesja IsNot Nothing Then
            Dim plik = ProbkaZSesji(_sesja)
            If Not String.IsNullOrEmpty(plik) Then Return plik
        End If

        ' 3. Spróbuj pobrać z którejkolwiek nakładki
        For Each nak In lstNakladki.Items.Cast(Of PozycjaNakladki)()
            If nak.Sesja IsNot Nothing Then
                Dim plik = ProbkaZSesji(nak.Sesja)
                If Not String.IsNullOrEmpty(plik) Then Return plik
            End If
        Next

        ' 4. Przeszukaj bieżący folder pod kątem jakichkolwiek plików rastrowych
        If Directory.Exists(_folder) Then
            Dim plik = SzukajObrazuWFolderze(_folder)
            If Not String.IsNullOrEmpty(plik) Then Return plik
        End If

        Return ""
    End Function

    Private Shared Function ProbkaZSesji(s As SesjaEksportu) As String
        If s Is Nothing Then Return ""
        If s.Zrodlo IsNot Nothing Then
            Dim segment = s.Zrodlo.ZnajdzIstniejacySegmentSrodkowy()
            If Not String.IsNullOrEmpty(segment) AndAlso File.Exists(segment) Then Return segment
        End If
        If Directory.Exists(s.Folder) Then
            Return SzukajObrazuWFolderze(s.Folder)
        End If
        Return ""
    End Function

    Private Shared Function SzukajObrazuWFolderze(folder As String) As String
        If Not Directory.Exists(folder) Then Return ""
        Dim rozszerzenia = {"*.jpg", "*.jpeg", "*.png", "*.tif", "*.tiff", "*.bmp"}
        Dim pliki As New List(Of String)()
        For Each ext In rozszerzenia
            Try
                pliki.AddRange(Directory.GetFiles(folder, ext))
            Catch
            End Try
        Next
        If pliki.Count > 0 Then
            Dim segmenty = pliki.Where(Function(f)
                                           Dim nazwa = Path.GetFileName(f).ToLowerInvariant()
                                           Return Not nazwa.StartsWith("_eksport_") AndAlso Not nazwa.StartsWith("arkusz_")
                                       End Function).ToList()
            If segmenty.Count > 0 Then
                Return segmenty.OrderBy(Function(p) p, StringComparer.OrdinalIgnoreCase).ElementAt(segmenty.Count \ 2)
            End If
            Return pliki.OrderBy(Function(p) p, StringComparer.OrdinalIgnoreCase).ElementAt(pliki.Count \ 2)
        End If
        Return ""
    End Function

    Private Sub AktualizujPrzyciskMip()
        btnPodgladMip.Text = "Korekta obrazu..."
        btnPodgladMip.Enabled = (_przerwanie Is Nothing) AndAlso chkKorekcjaMip.Checked
        If _lblProfilMip IsNot Nothing Then
            If chkKorekcjaMip.Checked Then
                _lblProfilMip.Text = "Profil: " & OpcjeKorekcjiMip.KrotkaNazwaProfilu(_opcjeMip.Profil)
                _lblProfilMip.ForeColor = KolorRozmiaru
            Else
                _lblProfilMip.Text = "Wyłączona"
                _lblProfilMip.ForeColor = SystemColors.ControlDarkDark
            End If
        End If
    End Sub

    Private Sub AktualizujOpisySiatek(rodzaj As RodzajEksportu)
        If _lblOpisSiatkiKm IsNot Nothing Then
            If _sesja IsNot Nothing AndAlso chkSiatkaKilometrowa.Checked Then
                Dim km = If(_ustawieniaSiatkiKm, FormSiatkaKilometrowa.Domyslna(_sesja.Uklad))
                Dim srodekWgs = _sesja.Uklad.DoWgs84(_sesja.Zrodlo.ZasiegMapy.Srodek)
                _lblOpisSiatkiKm.Text = FormSiatkaKilometrowa.OpisKrotki(km, Not OpcjeEksportuUi.CzyObslugujeRamkeArkusza(rodzaj), _sesja.Uklad, srodekWgs)
            Else
                _lblOpisSiatkiKm.Text = ""
            End If
        End If
        If _lblOpisHeksow IsNot Nothing Then
            _lblOpisHeksow.Text = PanelSiatkiHeksagonalnej.OpisKrotki(_heksy.Aktywna)
        End If
    End Sub

    Private Sub HeksyZmienione(sender As Object, e As EventArgs)
        If _ladowanie Then Return
        lblRozmiar.Text = ""
        UstawWidok()
    End Sub

    Private Sub UstawSiatkeKm(sender As Object, e As EventArgs)
        If _sesja Is Nothing OrElse _przerwanie IsNot Nothing Then Return
        Dim tryb = If(OpcjeEksportuUi.CzyObslugujeRamkeArkusza(WybranyRodzaj), TrybOknaSiatkiKm.Arkusz, TrybOknaSiatkiKm.KafleKmz)
        Using okno As New FormSiatkaKilometrowa(_sesja.Uklad, _sesja.Zrodlo.ZasiegMapy, _ustawieniaSiatkiKm,
                                               True, Nothing, UtworzZadanie(), wlaczenieWArkuszu:=Nothing, trybOkna:=tryb)
            If okno.ShowDialog(Me) <> DialogResult.OK Then Return
            _ustawieniaSiatkiKm = okno.Wynik
            Try
                FormSiatkaKilometrowa.ZapiszWSesji(_sesja.Folder, _ustawieniaSiatkiKm)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                MessageBox.Show(Me, "Siatka będzie użyta w bieżącym eksporcie. Nie udało się zapamiętać ustawień w folderze sesji." &
                                vbCrLf & OpisBledu.Z(ex), "Siatka kilometrowa", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
            chkSiatkaKilometrowa.Checked = True
            lblRozmiar.Text = ""
            UstawWidok()
        End Using
    End Sub

    Private Sub UstawHeksy(sender As Object, e As EventArgs)
        If _sesja Is Nothing OrElse _przerwanie IsNot Nothing Then Return
        _heksy.Konfiguruj(Me, UtworzZadanie())
    End Sub

    Private Sub OtworzAtlasZArkusza(sender As Object, e As EventArgs)
        If _sesja Is Nothing OrElse _przerwanie IsNot Nothing Then Return
        Dim warstwy As New List(Of WarstwaAtlasu)
        Dim podklad As New WarstwaAtlasu(_sesja) With {
            .Korekta = If(chkKorekcjaMip.Checked, _opcjeMip.Kopia(), New OpcjeKorekcjiMip()),
            .BialePrzezroczyste = chkBialePodstawa.Checked
        }
        warstwy.Add(podklad)
        For Each p In lstNakladki.Items.Cast(Of PozycjaNakladki)()
            warstwy.Add(New WarstwaAtlasu(p.Sesja) With {
                .Krycie = CInt(Math.Round(p.Warstwa.Krycie * 100)),
                .Tryb = p.Warstwa.TrybMieszania,
                .Korekta = If(p.Warstwa.Korekta IsNot Nothing, p.Warstwa.Korekta.Kopia(), New OpcjeKorekcjiMip()),
                .BialePrzezroczyste = p.Warstwa.Zrodlo.BialePrzezroczyste
            })
        Next
        Dim wstepnaKm = If(chkSiatkaKilometrowa.Checked, If(_ustawieniaSiatkiKm, FormSiatkaKilometrowa.Domyslna(_sesja.Uklad)), Nothing)
        Using atlas As New FormAtlasPdf(_folder, warstwy, _plikSladuArkusza, wstepneHeksy:=_heksy.Aktywna,
                                         wstepnaSiatkaKm:=wstepnaKm, wstepneWektory:=_nakladkiWektorowe)
            atlas.ShowDialog(Me)
            _heksy.Przejmij(atlas.UstawieniaHeksow(_sesja.Folder), _heksy.Aktywna IsNot Nothing)
            Dim zAtlasuKm = atlas.UstawieniaSiatkiKm(_sesja.Folder)
            If zAtlasuKm IsNot Nothing Then
                _ustawieniaSiatkiKm = zAtlasuKm
            End If
            If atlas.NakladkiWektorowe IsNot Nothing Then
                _nakladkiWektorowe = atlas.NakladkiWektorowe
            End If
            UstawWidok()
        End Using
    End Sub

    Private Sub EdytujNakladkiWektorowe(sender As Object, e As EventArgs)
        Using okno As New FormNakladkiWektorowe(_nakladkiWektorowe)
            If okno.ShowDialog(Me) <> DialogResult.OK Then Return
            _nakladkiWektorowe = okno.Zestaw
            AktualizujOpisNakladekWektorowych()
        End Using
    End Sub

    Private Sub AktualizujOpisNakladekWektorowych()
        If _lblNakladkiWektorowe Is Nothing Then Return
        Dim aktywne = _nakladkiWektorowe.Warstwy.Where(Function(w) w.Widoczna AndAlso w.LiczbaObiektow > 0).ToList()
        If aktywne.Count = 0 Then
            Dim wszystkie = _nakladkiWektorowe.Warstwy.Count
            _lblNakladkiWektorowe.Text = If(wszystkie = 0, "Brak", $"Wyłączone ({wszystkie})")
        Else
            Dim suma = aktywne.Sum(Function(w) w.LiczbaObiektow)
            _lblNakladkiWektorowe.Text = $"{aktywne.Count} {Odmiana(aktywne.Count, "warstwa", "warstwy", "warstw")} ({suma} {Odmiana(suma, "obiekt", "obiekty", "obiektów")})"
        End If
    End Sub

    Private Sub OtworzCadZArkusza(sender As Object, e As EventArgs)
        If _sesja Is Nothing OrElse _przerwanie IsNot Nothing Then Return
        Dim arkusz = If(Not String.IsNullOrEmpty(_PlikArkusza) AndAlso File.Exists(_PlikArkusza), _PlikArkusza, "")
        Using cad As New FormEksportCad() With {.FolderPoczatkowy = _folder, .ArkuszPoczatkowy = arkusz}
            cad.ShowDialog(Me)
        End Using
    End Sub

    Private Sub btnWielowarstwowyMbtiles_Click(sender As Object, e As EventArgs) Handles btnWielowarstwowyMbtiles.Click
        Using okno As New FormZaawansowanyMbtiles()
            okno.WybranyFormat = If(rbGeoPackage.Checked, RodzajEksportu.GeoPackage, RodzajEksportu.MBTiles)
            okno.ShowDialog(Me)
        End Using
    End Sub

    Private Sub btnPrzerwij_Click(sender As Object, e As EventArgs) Handles btnPrzerwij.Click
        btnPrzerwij.Enabled = False
        _przerwanie?.Cancel()
    End Sub

    Private Sub btnZamknij_Click(sender As Object, e As EventArgs)
        Me.Close()
    End Sub

    ''' <summary>Trwa eksport (nie szacowanie rozmiaru) - zamknięcie okna wymaga potwierdzenia.</summary>
    Private _trwaEksport As Boolean

    Private Sub FormEksport_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        'Esc albo krzyżyk przerywały dawniej bez pytania eksport trwający nawet godzinę (okna scalania i MBTiles pytają)
        If _trwaEksport AndAlso _przerwanie IsNot Nothing AndAlso e.CloseReason = CloseReason.UserClosing Then
            If MessageBox.Show("Trwa eksport mapy. Przerwać go i zamknąć okno? Niedokończony plik zostanie usunięty.", "Zamykanie okna",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then
                e.Cancel = True
                Exit Sub
            End If
        End If
        _przerwanie?.Cancel()
    End Sub

    Private Sub FormEksport_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
        Ustawienia.ZapamietajKorekte(_opcjeMip)
        Ustawienia.FormatArkusza = WybranyFormatArkusza
        If Not ArkuszDomyslnie Then Ustawienia.OstatniEksport = WybranyRodzaj
        Ustawienia.ScalanieWorldFile = chkArkuszWorldFile.Checked
        Ustawienia.ScalanieMap = chkArkuszMap.Checked
        Ustawienia.ScalanieTab = chkArkuszTab.Checked
        Ustawienia.ScalanieKml = chkArkuszKml.Checked
    End Sub

End Class

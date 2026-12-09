Imports System.Drawing
Imports System.IO
Imports System.Text
Imports System.Threading.Tasks
Imports MapoTero.Core

Friend Enum TrybOknaSiatkiKm
    Arkusz = 0
    Atlas = 1
    KafleKmz = 2
End Enum

Friend NotInheritable Class FormSiatkaKilometrowa
    Inherits Form

    Private NotInheritable Class PozycjaUkladuKm
        Public ReadOnly Property Kod As Integer
        Public Property Nazwa As String

        Public Sub New(kod As Integer, nazwa As String)
            Me.Kod = kod
            Me.Nazwa = nazwa
        End Sub

        Public Overrides Function ToString() As String
            Return Nazwa
        End Function
    End Class

    Private ReadOnly _wlacz As New CheckBox With {.Text = "Dodaj do arkusza", .AutoSize = True, .Margin = New Padding(6, 3, 3, 6)}
    Private ReadOnly _uklad As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _krok As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _rysowanie As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _wybierzKolor As New Button With {.AutoSize = True, .AccessibleName = "Kolor linii"}
    Private ReadOnly _grubosc As New NumericUpDown With {.Minimum = 0.5D, .Maximum = 6, .Increment = 0.1D, .DecimalPlaces = 1}
    Private ReadOnly _krycie As New NumericUpDown With {.Minimum = 0, .Maximum = 100, .Increment = 5, .DecimalPlaces = 0}
    Private ReadOnly _tryb As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _bialyMargines As New CheckBox With {.Text = "Biały margines", .AutoSize = True}
    Private ReadOnly _mm As New NumericUpDown With {.Minimum = 4, .Maximum = 20, .DecimalPlaces = 1, .Increment = 0.5D, .Value = CDec(RamkaArkusza.DomyslnyMarginesMm)}
    Private ReadOnly _stylRamki As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _stopkaRedakcyjna As New CheckBox With {.Text = "Stopka redakcyjna (podziałka, skala)", .AutoSize = True}
    Private ReadOnly _tytulStopki As New TextBox With {.PlaceholderText = "Opcjonalny tytuł arkusza"}
    Private ReadOnly _opisy As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _jednostka As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly _rozmiar As New NumericUpDown With {.Minimum = 6, .Maximum = 20, .Increment = 1}
    Private ReadOnly _widok As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 175, .AccessibleName = "Zasięg podglądu"}
    Private ReadOnly _panel As New PictureBox With {.Dock = DockStyle.Fill, .BackColor = StylOkien.TloObszaruPodgladu,
                                                    .SizeMode = PictureBoxSizeMode.Zoom, .Margin = Padding.Empty}
    Private ReadOnly _stan As New Label With {.Dock = DockStyle.Fill, .AutoEllipsis = True,
                                              .ForeColor = StylOkien.TekstPomocniczy, .Margin = New Padding(0, 6, 0, 0)}
    Private ReadOnly _ukladMapy As UkladWspolrzednych
    Private ReadOnly _zasieg As Zasieg
    Private ReadOnly _wstepne As ParametrySiatkiKilometrowej
    Private ReadOnly _podklad As (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?
    Private ReadOnly _zadanie As ZadanieEksportu
    Private ReadOnly _trybOkna As TrybOknaSiatkiKm
    Private ReadOnly _srodekWgs84 As PunktGeo
    Private ReadOnly _srodekProbki As PunktXY
    Private _wypelnianieKroku As Boolean
    Private _kolor As Color
    Private _zasiegWidoku As Zasieg
    Private _obrazBezSiatki As Bitmap

    Public Sub New(ukladMapy As UkladWspolrzednych, zasieg As Zasieg, wstepne As ParametrySiatkiKilometrowej,
                   wlaczona As Boolean, podklad As (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?,
                   Optional zadanie As ZadanieEksportu = Nothing,
                   Optional wlaczenieWArkuszu As Boolean? = Nothing,
                   Optional trybOkna As TrybOknaSiatkiKm = TrybOknaSiatkiKm.Arkusz)
        FormSiatkaHeksagonalna.UstawStylOkna(Me, "Siatka współrzędnych")
        ClientSize = New Size(892, 620)
        _ukladMapy = ukladMapy
        _zasieg = zasieg
        _trybOkna = trybOkna
        _wstepne = If(wstepne, If(trybOkna = TrybOknaSiatkiKm.Atlas, ParametrySiatkiKilometrowej.DomyslnaDlaAtlasu(), Domyslna(ukladMapy)))
        _podklad = podklad
        _zadanie = zadanie
        _srodekWgs84 = ukladMapy.DoWgs84(zasieg.Srodek)
        _srodekProbki = If(podklad.HasValue, ukladMapy.ZWgs84(podklad.Value.Uklad.DoWgs84(podklad.Value.Zasieg.Srodek)),
                           If(zadanie Is Nothing, zasieg.Srodek, AtlasPdf.SrodekProbkiSiatki(zadanie, ukladMapy, zasieg)))

        _wlacz.Checked = If(wlaczenieWArkuszu.HasValue, wlaczenieWArkuszu.Value, wlaczona)
        WypelnijUklady()
        Dim kodUkladu = CInt(_wstepne.UkladSiatki)
        Dim indeksUkladu = _uklad.Items.Cast(Of PozycjaUkladuKm)().ToList().FindIndex(Function(u) u.Kod = kodUkladu)
        _uklad.SelectedIndex = If(indeksUkladu >= 0, indeksUkladu, 0)

        Dim czyGeo = CzyWybranyUkladGeo()
        WypelnijKroki(czyGeo, If(czyGeo, _wstepne.KrokSekundy, _wstepne.KrokMetry))

        _rysowanie.Items.AddRange({"Pełna siatka", "Tylko ramka"})
        _rysowanie.SelectedIndex = If(trybOkna <> TrybOknaSiatkiKm.KafleKmz AndAlso _wstepne.TylkoRamka, 1, 0)

        _grubosc.Value = CDec(Math.Clamp(_wstepne.GruboscLiniiPx, 0.5F, 6.0F))
        _krycie.Value = CDec(Math.Clamp(CInt(Math.Round(_wstepne.KolorLinii.A * 100.0 / 255.0)), 0, 100))
        _tryb.Items.AddRange(TrybyMieszaniaSiatek.Nazwy)
        _tryb.SelectedIndex = Math.Clamp(CInt(_wstepne.TrybMieszania), 0, _tryb.Items.Count - 1)

        _opisy.Items.AddRange({"Góra i lewa", "Wszystkie krawędzie", "Bez opisów"})
        _opisy.SelectedIndex = Math.Clamp(CInt(_wstepne.Opisy), 0, _opisy.Items.Count - 1)
        _jednostka.Items.AddRange({"Kilometry (km)", "Pełne metry (m)"})
        _jednostka.SelectedIndex = If(_wstepne.OpisujPelneMetry, 1, 0)
        _rozmiar.Value = CDec(Math.Clamp(_wstepne.RozmiarCzcionkiPt, 6, 20))
        _stylRamki.Items.AddRange({"Cienka linia", "Zebra (topograficzna)"})
        _stylRamki.SelectedIndex = Math.Clamp(CInt(_wstepne.StylRamki), 0, _stylRamki.Items.Count - 1)

        _stopkaRedakcyjna.Checked = trybOkna = TrybOknaSiatkiKm.Arkusz AndAlso _wstepne.StopkaRedakcyjna
        _tytulStopki.Text = If(_wstepne.TytulStopki, "")
        _bialyMargines.Checked = trybOkna = TrybOknaSiatkiKm.Arkusz AndAlso (_wstepne.BialyMarginesMm > 0 OrElse _wstepne.TylkoRamka OrElse _stopkaRedakcyjna.Checked)
        If _wstepne.BialyMarginesMm > 0 Then _mm.Value = CDec(Math.Clamp(_wstepne.BialyMarginesMm, 4, 20))
        UstawPolaRamki()
        UstawPolaOpisow()

        Dim geometria = FormSiatkaHeksagonalna.TabelaPol()
        FormSiatkaHeksagonalna.DodajPole(geometria, 0, "Układ współrzędnych", _uklad)
        FormSiatkaHeksagonalna.DodajPole(geometria, 1, "Odstęp linii", _krok)
        If trybOkna <> TrybOknaSiatkiKm.KafleKmz Then
            FormSiatkaHeksagonalna.DodajPole(geometria, 2, "Rysowanie", _rysowanie)
        End If

        Dim wyglad = FormSiatkaHeksagonalna.TabelaPol()
        FormSiatkaHeksagonalna.DodajPole(wyglad, 0, "Kolor linii", _wybierzKolor)
        ' DodajPole ustawia domyślny kolor tekstu, więc kontrast próbki dobieramy po dodaniu przycisku.
        UstawKolor(Color.FromArgb(255, _wstepne.KolorLinii))
        FormSiatkaHeksagonalna.DodajPole(wyglad, 1, "Grubość linii (px)", _grubosc)
        FormSiatkaHeksagonalna.DodajPole(wyglad, 2, "Krycie linii (%)", _krycie)
        FormSiatkaHeksagonalna.DodajPole(wyglad, 3, "Mieszanie", _tryb)

        Dim etykiety = FormSiatkaHeksagonalna.TabelaPol()
        FormSiatkaHeksagonalna.DodajPole(etykiety, 0, "Krawędzie", _opisy)
        FormSiatkaHeksagonalna.DodajPole(etykiety, 1, "Zapis współrzędnych", _jednostka)
        FormSiatkaHeksagonalna.DodajPole(etykiety, 2, "Wielkość tekstu (pt)", _rozmiar)
        If trybOkna <> TrybOknaSiatkiKm.KafleKmz Then
            FormSiatkaHeksagonalna.DodajPole(etykiety, 3, "Styl ramki", _stylRamki)
        End If
        If trybOkna = TrybOknaSiatkiKm.Arkusz Then
            etykiety.RowCount = 5
            etykiety.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            etykiety.Controls.Add(_bialyMargines, 0, 4)
            etykiety.SetColumnSpan(_bialyMargines, 2)
            FormSiatkaHeksagonalna.DodajPole(etykiety, 5, "Margines (mm)", _mm)
            etykiety.RowCount = 7
            etykiety.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            etykiety.Controls.Add(_stopkaRedakcyjna, 0, 6)
            etykiety.SetColumnSpan(_stopkaRedakcyjna, 2)
            FormSiatkaHeksagonalna.DodajPole(etykiety, 7, "Tytuł w stopce", _tytulStopki)
        End If

        Dim podpowiedzi As New ToolTip()
        podpowiedzi.SetToolTip(_mm, "Szerokość z każdej strony przy wydruku w 100%. Plik z ramką zapisuje informację o 300 DPI.")
        podpowiedzi.SetToolTip(_stylRamki, "Zebra rysuje czarno-białe segmenty ramki co jedno oczko siatki z cienką obwódką.")
        podpowiedzi.SetToolTip(_stopkaRedakcyjna, "Dodaje dolny pasek z tytułem, opisem skali oraz podziałką liniową.")
        AddHandler Disposed, Sub() podpowiedzi.Dispose()

        Dim opcje = FormSiatkaHeksagonalna.KolumnaOpcji()
        If wlaczenieWArkuszu.HasValue Then opcje.Controls.Add(_wlacz)
        opcje.Controls.Add(FormSiatkaHeksagonalna.Grupa("Geometria", geometria))
        opcje.Controls.Add(FormSiatkaHeksagonalna.Grupa("Wygląd", wyglad))
        If trybOkna <> TrybOknaSiatkiKm.KafleKmz Then
            opcje.Controls.Add(FormSiatkaHeksagonalna.Grupa("Ramka, opisy i stopka", etykiety))
        Else
            opcje.Controls.Add(New Label With {
                .Text = "Na kafelkach KMZ rysowane są same linie siatki (bez ramki i opisów przy brzegach).",
                .AutoSize = True,
                .MaximumSize = New Size(300, 0),
                .ForeColor = StylOkien.TekstPomocniczy,
                .Margin = New Padding(4, 6, 4, 0)
            })
        End If

        Dim przewijaneOpcje As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .Margin = Padding.Empty}
        przewijaneOpcje.Controls.Add(opcje)

        Dim czyMalyPodklad = podklad.HasValue AndAlso
                             (podklad.Value.Zasieg.Szerokosc < zasieg.Szerokosc * 0.75 OrElse
                              podklad.Value.Zasieg.Wysokosc < zasieg.Wysokosc * 0.75)
        _widok.Items.AddRange({"Cały obszar", "Zbliżenie"})
        _widok.SelectedIndex = If(czyMalyPodklad, 1, 0)

        Dim pasekPodgladu As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill, .Margin = Padding.Empty}
        pasekPodgladu.Controls.Add(New Label With {.Text = "Podgląd", .AutoSize = True, .ForeColor = StylOkien.TekstNaglowka,
                                                   .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 3, 8, 3)})
        pasekPodgladu.Controls.Add(_widok)

        Dim podglad As New TableLayoutPanel With {.ColumnCount = 1, .RowCount = 3, .Dock = DockStyle.Fill, .Margin = New Padding(12, 0, 0, 0)}
        podglad.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        podglad.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        podglad.RowStyles.Add(New RowStyle(SizeType.Absolute, 26))
        podglad.Controls.Add(pasekPodgladu, 0, 0)
        podglad.Controls.Add(_panel, 0, 1)
        podglad.Controls.Add(_stan, 0, 2)
        FormSiatkaHeksagonalna.ZbudujUkladOkna(Me, przewijaneOpcje, podglad)

        AddHandler Shown, AddressOf WczytajPodklad
        AddHandler _wlacz.CheckedChanged, Sub() OdswiezPodglad()
        AddHandler _opisy.SelectedIndexChanged, AddressOf UstawPolaOpisow
        AddHandler _rozmiar.ValueChanged, Sub() OdswiezPodglad()
        AddHandler _grubosc.ValueChanged, Sub() OdswiezPodglad()
        AddHandler _krycie.ValueChanged, Sub() OdswiezPodglad()
        AddHandler _wybierzKolor.Click, AddressOf ZmienKolor
        AddHandler _mm.ValueChanged, Sub() OdswiezPodglad()
        AddHandler _tytulStopki.TextChanged, Sub() If _stopkaRedakcyjna.Checked Then OdswiezPodglad()
        AddHandler _rysowanie.SelectedIndexChanged, AddressOf ZmienRamke
        AddHandler _bialyMargines.CheckedChanged, AddressOf ZmienRamke
        AddHandler _stopkaRedakcyjna.CheckedChanged, AddressOf ZmienRamke
        AddHandler _stylRamki.SelectedIndexChanged, Sub() OdswiezPodglad()
        AddHandler _widok.SelectedIndexChanged, AddressOf WczytajPodklad
        AddHandler _uklad.SelectedIndexChanged, AddressOf ZmienUklad
        AddHandler _krok.SelectedIndexChanged, Sub() If Not _wypelnianieKroku Then OdswiezPodglad()
        For Each pole As ComboBox In {_tryb, _opisy, _jednostka}
            AddHandler pole.SelectedIndexChanged, Sub() OdswiezPodglad()
        Next
    End Sub

    Private Function CzyWybranyUkladGeo() As Boolean
        Dim p = TryCast(_uklad.SelectedItem, PozycjaUkladuKm)
        Return p IsNot Nothing AndAlso SiatkaKilometrowa.CzyGeograficzny(p.Kod)
    End Function

    Private Sub ZmienUklad(sender As Object, e As EventArgs)
        Dim czyGeo = CzyWybranyUkladGeo()
        WypelnijKroki(czyGeo, 0)
        OdswiezPodglad()
    End Sub

    Private Sub WypelnijKroki(czyGeo As Boolean, aktualnyKrok As Integer)
        _wypelnianieKroku = True
        Try
            _krok.Items.Clear()
            _krok.Items.Add("Automatyczny")
            If czyGeo Then
                For Each s In SiatkaKilometrowa.KrokiSekundy
                    _krok.Items.Add(SiatkaKilometrowa.FormatujKrokKatowy(s))
                Next
                Dim idx = SiatkaKilometrowa.KrokiSekundy.ToList().IndexOf(aktualnyKrok)
                _krok.SelectedIndex = If(idx >= 0, idx + 1, 0)
            Else
                For Each k In SiatkaKilometrowa.KrokiMetry
                    _krok.Items.Add(SiatkaKilometrowa.FormatujKrok(k))
                Next
                Dim idx = SiatkaKilometrowa.KrokiMetry.ToList().IndexOf(aktualnyKrok)
                _krok.SelectedIndex = If(idx >= 0, idx + 1, 0)
            End If
        Finally
            _wypelnianieKroku = False
        End Try
        UstawPolaOpisow()
    End Sub

    Private Sub WypelnijUklady()
        Dim pl2000 = UkladWspolrzednych.SugerujStrefaPl2000(_srodekWgs84.Dlugosc)
        Dim utm = UkladWspolrzednych.SugerujUtm(_srodekWgs84)
        _uklad.Items.Add(New PozycjaUkladuKm(2180, UkladWspolrzednych.PL1992.Nazwa))
        _uklad.Items.Add(New PozycjaUkladuKm(SiatkaKilometrowa.KodPl2000Auto, $"PL-2000 automatycznie (strefa {pl2000.Epsg - 2171})"))
        For Each u In {UkladWspolrzednych.PL2000Strefa5, UkladWspolrzednych.PL2000Strefa6,
                       UkladWspolrzednych.PL2000Strefa7, UkladWspolrzednych.PL2000Strefa8}
            _uklad.Items.Add(New PozycjaUkladuKm(u.Epsg, u.Nazwa))
        Next
        _uklad.Items.Add(New PozycjaUkladuKm(SiatkaKilometrowa.KodUtmAuto,
                                             If(utm IsNot Nothing, $"UTM automatycznie ({utm.OznaczenieStrefyUtm()})", "UTM automatycznie")))
        For Each u In {UkladWspolrzednych.Utm33N, UkladWspolrzednych.Utm34N, UkladWspolrzednych.Utm35N}
            _uklad.Items.Add(New PozycjaUkladuKm(u.Epsg, u.Nazwa))
        Next
        _uklad.Items.Add(New PozycjaUkladuKm(SiatkaKilometrowa.KodWgs84, "WGS84 (stopnie / minuty)"))
    End Sub

    Public ReadOnly Property Wlaczona As Boolean
        Get
            Return _wlacz.Checked
        End Get
    End Property

    Public ReadOnly Property Wynik As ParametrySiatkiKilometrowej
        Get
            Dim wybranyUklad = DirectCast(_uklad.SelectedItem, PozycjaUkladuKm)
            Dim czyGeo = SiatkaKilometrowa.CzyGeograficzny(wybranyUklad.Kod)
            Dim krok = If(Not czyGeo AndAlso _krok.SelectedIndex > 0, SiatkaKilometrowa.KrokiMetry(_krok.SelectedIndex - 1), 0)
            Dim krokSek = If(czyGeo AndAlso _krok.SelectedIndex > 0, SiatkaKilometrowa.KrokiSekundy(_krok.SelectedIndex - 1), 0)
            Dim alfa = CInt(Math.Round(CDbl(_krycie.Value) * 255.0 / 100.0))
            Dim czyKmz = (_trybOkna = TrybOknaSiatkiKm.KafleKmz)
            Dim czyArkusz = (_trybOkna = TrybOknaSiatkiKm.Arkusz)
            Return New ParametrySiatkiKilometrowej With {
                .UkladSiatki = CType(wybranyUklad.Kod, UkladSiatkiWydruku),
                .KrokMetry = krok,
                .KrokSekundy = krokSek,
                .TylkoRamka = Not czyKmz AndAlso _rysowanie.SelectedIndex = 1,
                .BialyMarginesMm = If(czyArkusz AndAlso _bialyMargines.Checked, CDbl(_mm.Value), 0),
                .StylRamki = If(czyKmz, StylRamkiSiatki.CienkaLinia, CType(Math.Max(0, _stylRamki.SelectedIndex), StylRamkiSiatki)),
                .StopkaRedakcyjna = czyArkusz AndAlso _stopkaRedakcyjna.Checked,
                .TytulStopki = If(czyArkusz AndAlso _stopkaRedakcyjna.Checked, _tytulStopki.Text.Trim(), ""),
                .TrybMieszania = CType(_tryb.SelectedIndex, TrybMieszania),
                .KolorLinii = Color.FromArgb(alfa, _kolor),
                .GruboscLiniiPx = CSng(_grubosc.Value),
                .Opisy = If(czyKmz, OpisySiatkiArkusza.Brak, CType(_opisy.SelectedIndex, OpisySiatkiArkusza)),
                .RozmiarCzcionkiPt = CSng(_rozmiar.Value),
                .OpisujPelneMetry = _jednostka.SelectedIndex = 1,
                .MarginesEtykietPx = _wstepne.MarginesEtykietPx}
        End Get
    End Property

    Friend Shared Function Domyslna(uklad As UkladWspolrzednych) As ParametrySiatkiKilometrowej
        Return New ParametrySiatkiKilometrowej With {.KrokMetry = 0,
            .UkladSiatki = If(uklad.Geograficzny, UkladSiatkiWydruku.Wgs84Geograficzna, CType(uklad.Epsg, UkladSiatkiWydruku))}
    End Function

    Friend Shared Function SciezkaWSesji(folder As String) As String
        Return Path.Combine(folder, "siatka_kilometrowa.txt")
    End Function

    Friend Shared Sub ZapiszWSesji(folder As String, parametry As ParametrySiatkiKilometrowej)
        If String.IsNullOrWhiteSpace(folder) OrElse parametry Is Nothing Then Return
        Dim plik As New PlikUstawien()
        plik.Ustaw("uklad_epsg", CInt(parametry.UkladSiatki))
        plik.Ustaw("krok_m", parametry.KrokMetry)
        plik.Ustaw("krok_sek", parametry.KrokSekundy)
        plik.Ustaw("tylko_ramka", parametry.TylkoRamka)
        plik.Ustaw("margines_mm", parametry.BialyMarginesMm)
        plik.Ustaw("styl_ramki", CInt(parametry.StylRamki))
        plik.Ustaw("stopka_redakcyjna", parametry.StopkaRedakcyjna)
        plik.Ustaw("tytul_stopki", If(parametry.TytulStopki, ""))
        plik.Ustaw("tryb_mieszania", CInt(parametry.TrybMieszania))
        plik.Ustaw("kolor_argb", parametry.KolorLinii.ToArgb())
        plik.Ustaw("grubosc", CDbl(parametry.GruboscLiniiPx))
        plik.Ustaw("opisy", CInt(parametry.Opisy))
        plik.Ustaw("pelne_metry", parametry.OpisujPelneMetry)
        plik.Ustaw("rozmiar_pt", CDbl(parametry.RozmiarCzcionkiPt))
        plik.Zapisz(SciezkaWSesji(folder), Encoding.UTF8)
    End Sub

    Friend Shared Function OdczytajZSesji(folder As String, ukladSesji As UkladWspolrzednych) As ParametrySiatkiKilometrowej
        If String.IsNullOrWhiteSpace(folder) Then Return Nothing
        Dim sciezka = SciezkaWSesji(folder)
        If Not File.Exists(sciezka) Then Return Nothing
        Try
            Dim plik = PlikUstawien.Wczytaj(sciezka, Encoding.UTF8)
            Dim domyslna = FormSiatkaKilometrowa.Domyslna(ukladSesji)
            Dim wynik As New ParametrySiatkiKilometrowej With {
                .UkladSiatki = CType(plik.Calkowita("uklad_epsg", CInt(domyslna.UkladSiatki)), UkladSiatkiWydruku),
                .KrokMetry = Math.Max(0, plik.Calkowita("krok_m", 0)),
                .KrokSekundy = Math.Max(0, plik.Calkowita("krok_sek", 0)),
                .TylkoRamka = plik.Logiczna("tylko_ramka", False),
                .BialyMarginesMm = Math.Max(0, plik.Liczba("margines_mm", 0)),
                .StylRamki = CType(Math.Clamp(plik.Calkowita("styl_ramki", 0), 0, 1), StylRamkiSiatki),
                .StopkaRedakcyjna = plik.Logiczna("stopka_redakcyjna", False),
                .TytulStopki = plik.Tekst("tytul_stopki", ""),
                .TrybMieszania = CType(Math.Clamp(plik.Calkowita("tryb_mieszania", 0), 0, TrybyMieszaniaSiatek.Nazwy.Length - 1), TrybMieszania),
                .KolorLinii = Color.FromArgb(plik.Calkowita("kolor_argb", domyslna.KolorLinii.ToArgb())),
                .GruboscLiniiPx = CSng(Math.Clamp(plik.Liczba("grubosc", domyslna.GruboscLiniiPx), 0.5, 6.0)),
                .Opisy = CType(Math.Clamp(plik.Calkowita("opisy", CInt(domyslna.Opisy)), 0, 2), OpisySiatkiArkusza),
                .OpisujPelneMetry = plik.Logiczna("pelne_metry", domyslna.OpisujPelneMetry),
                .RozmiarCzcionkiPt = CSng(Math.Clamp(plik.Liczba("rozmiar_pt", domyslna.RozmiarCzcionkiPt), 6.0, 20.0))
            }
            Return wynik
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            Return Nothing
        End Try
    End Function

    Friend Shared Function OpisKrotki(parametry As ParametrySiatkiKilometrowej, Optional trybKmz As Boolean = False,
                                      Optional ukladMapy As UkladWspolrzednych = Nothing, Optional srodekWgs84 As PunktGeo? = Nothing) As String
        If parametry Is Nothing Then Return ""
        Dim czyGeo = (parametry.UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna)
        Dim rozwiazany As UkladWspolrzednych = Nothing
        If Not czyGeo AndAlso ukladMapy IsNot Nothing AndAlso srodekWgs84.HasValue Then
            rozwiazany = SiatkaKilometrowa.RozwiazUklad(CInt(parametry.UkladSiatki), ukladMapy, srodekWgs84.Value)
        End If
        Dim ukladTekst = SiatkaKilometrowa.SkrotUkladu(CInt(parametry.UkladSiatki), rozwiazany)
        Dim krokTekst = If(czyGeo,
                           SiatkaKilometrowa.FormatujKrokKatowy(parametry.KrokSekundy),
                           SiatkaKilometrowa.FormatujKrok(parametry.KrokMetry))
        If trybKmz Then Return $"{ukladTekst} · {krokTekst} · same linie"
        Dim cechy As New List(Of String) From {ukladTekst, krokTekst}
        If parametry.TylkoRamka Then
            cechy.Add("tylko ramka")
        ElseIf parametry.BialyMarginesMm > 0 Then
            cechy.Add($"marg. {parametry.BialyMarginesMm:0.#} mm")
        End If
        If parametry.StylRamki = StylRamkiSiatki.NaprzemiennaZebra AndAlso (parametry.BialyMarginesMm > 0 OrElse parametry.TylkoRamka) Then
            cechy.Add("zebra")
        End If
        If parametry.StopkaRedakcyjna Then cechy.Add("stopka")
        Return String.Join(" · ", cechy)
    End Function

    Private Sub ZmienKolor(sender As Object, e As EventArgs)
        Using dialog As New ColorDialog With {.Color = _kolor, .FullOpen = True}
            If dialog.ShowDialog(Me) = DialogResult.OK Then
                UstawKolor(dialog.Color)
                OdswiezPodglad()
            End If
        End Using
    End Sub

    Private Sub UstawKolor(kolor As Color)
        _kolor = Color.FromArgb(255, kolor)
        _wybierzKolor.UseVisualStyleBackColor = False
        _wybierzKolor.BackColor = _kolor
        _wybierzKolor.ForeColor = If(0.299 * _kolor.R + 0.587 * _kolor.G + 0.114 * _kolor.B >= 150, Color.Black, Color.White)
        _wybierzKolor.Text = $"#{_kolor.R:X2}{_kolor.G:X2}{_kolor.B:X2}…"
    End Sub

    Private Sub UstawPolaOpisow(Optional sender As Object = Nothing, Optional e As EventArgs = Nothing)
        Dim maOpisy = (_opisy.SelectedIndex <> CInt(OpisySiatkiArkusza.Brak))
        _jednostka.Enabled = maOpisy AndAlso Not CzyWybranyUkladGeo()
        _rozmiar.Enabled = maOpisy
    End Sub

    Private Sub ZmienRamke(sender As Object, e As EventArgs)
        UstawPolaRamki()
        OdswiezPodglad()
    End Sub

    Private Sub UstawPolaRamki()
        Dim tylkoRamka = _trybOkna <> TrybOknaSiatkiKm.KafleKmz AndAlso _rysowanie.SelectedIndex = 1
        If _trybOkna = TrybOknaSiatkiKm.Arkusz Then
            If tylkoRamka OrElse _stopkaRedakcyjna.Checked Then _bialyMargines.Checked = True
            _bialyMargines.Enabled = Not tylkoRamka AndAlso Not _stopkaRedakcyjna.Checked
            _mm.Enabled = _bialyMargines.Checked
            _stylRamki.Enabled = _bialyMargines.Checked
            _tytulStopki.Enabled = _stopkaRedakcyjna.Checked
        ElseIf _trybOkna = TrybOknaSiatkiKm.Atlas Then
            _bialyMargines.Checked = False
            _bialyMargines.Enabled = False
            _mm.Enabled = False
            _stylRamki.Enabled = True
            _tytulStopki.Enabled = False
        Else
            _bialyMargines.Checked = False
            _bialyMargines.Enabled = False
            _mm.Enabled = False
            _stylRamki.Enabled = False
            _tytulStopki.Enabled = False
        End If
        _tryb.Enabled = Not tylkoRamka
    End Sub

    Private Function WyznaczZasiegWidoku(szerPanelu As Integer, wysPanelu As Integer) As Zasieg
        If _widok.SelectedIndex = 0 Then Return _zasieg
        Dim docelowaSzer = If(_podklad.HasValue,
                              Math.Min(_zasieg.Szerokosc * 0.45, _podklad.Value.Zasieg.Szerokosc),
                              Math.Min(_zasieg.Szerokosc * 0.45, 2500.0))
        Dim polSzer = Math.Max(100.0, docelowaSzer / 2.0)
        Dim polWys = polSzer * wysPanelu / Math.Max(1, szerPanelu)
        Return New Zasieg(_srodekProbki.X - polWys, _srodekProbki.Y - polSzer,
                          _srodekProbki.X + polWys, _srodekProbki.Y + polSzer)
    End Function

    Private Async Sub WczytajPodklad(Optional sender As Object = Nothing, Optional e As EventArgs = Nothing)
        If _panel.ClientSize.Width <= 0 OrElse _panel.ClientSize.Height <= 0 Then Return
        Dim widok = WyznaczZasiegWidoku(_panel.ClientSize.Width, _panel.ClientSize.Height)
        _zasiegWidoku = widok
        Dim skala = Math.Min(_panel.ClientSize.Width / widok.Szerokosc, _panel.ClientSize.Height / widok.Wysokosc)
        Dim szer = Math.Max(1, CInt(widok.Szerokosc * skala))
        Dim wys = Math.Max(1, CInt(widok.Wysokosc * skala))
        _stan.Text = "Wczytywanie podkładu…"
        Dim mapa As Bitmap = Nothing
        Try
            If _podklad.HasValue Then
                mapa = AtlasPdf.ProbkaPodkladu(Nothing, widok, _ukladMapy, szer, wys, _podklad)
            ElseIf _zadanie IsNot Nothing Then
                mapa = Await Task.Run(Function() AtlasPdf.ProbkaPodkladu(_zadanie, widok, _ukladMapy, szer, wys))
            End If
            If IsDisposed Then Return
            _stan.Text = If(mapa Is Nothing, "Brak podkładu dla tego obszaru.", "")
        Catch ex As Exception
            If IsDisposed Then Return
            _stan.Text = "Podkład niedostępny. " & OpisBledu.Z(ex)
        Finally
            If IsDisposed Then mapa?.Dispose()
        End Try
        _obrazBezSiatki?.Dispose()
        Using mapa
            _obrazBezSiatki = New Bitmap(szer, wys)
            Using g = Graphics.FromImage(_obrazBezSiatki)
                g.Clear(Color.White)
                If mapa IsNot Nothing Then g.DrawImageUnscaled(mapa, 0, 0)
            End Using
        End Using
        OdswiezPodglad()
    End Sub

    Private Sub OdswiezPodglad()
        If _obrazBezSiatki Is Nothing OrElse Not _zasiegWidoku.Poprawny Then Return
        Dim obraz = DirectCast(_obrazBezSiatki.Clone(), Bitmap)
        Try
            If Wlaczona Then
                Dim parametry = Wynik
                If parametry.UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna Then
                    If parametry.KrokSekundy <= 0 Then
                        Dim geomPelna = RendererNakladekWydruku.PrzygotujSiatkeKilometrowa(_ukladMapy, _zasieg, parametry)
                        Dim rozpietoscGeo = If(geomPelna.Zakres Is Nothing,
                                               Math.Max(_zasieg.Szerokosc, _zasieg.Wysokosc),
                                               Math.Max(Math.Abs(geomPelna.Zakres.Item2 - geomPelna.Zakres.Item1),
                                                        Math.Abs(geomPelna.Zakres.Item4 - geomPelna.Zakres.Item3)))
                        parametry.KrokSekundy = SiatkaKilometrowa.DobierzKrokKatowySekundy(rozpietoscGeo)
                    End If
                ElseIf parametry.KrokMetry <= 0 Then
                    Dim tymczasowyArkusz As New ZakresArkusza With {
                        .LewyEastingM = _zasieg.YLewy, .GornyNorthingM = _zasieg.XGora,
                        .SzerokoscPx = obraz.Width, .WysokoscPx = obraz.Height,
                        .RozmiarPikselaXM = _zasieg.Szerokosc / obraz.Width,
                        .RozmiarPikselaYM = _zasieg.Wysokosc / obraz.Height}
                    Dim geomPelna = RendererNakladekWydruku.PrzygotujSiatkeKilometrowa(_ukladMapy, _zasieg, parametry)
                    Dim rozpietosc = If(geomPelna.Zakres Is Nothing, _zasieg.Szerokosc, RendererNakladekWydruku.SzerokoscSiatkiBezZapasu(geomPelna.Zakres, parametry))
                    parametry.KrokMetry = RendererNakladekWydruku.DobierzKrokSiatki(tymczasowyArkusz, rozpietosc)
                End If
                Dim arkusz As New ZakresArkusza With {
                    .LewyEastingM = _zasiegWidoku.YLewy, .GornyNorthingM = _zasiegWidoku.XGora,
                    .SzerokoscPx = obraz.Width, .WysokoscPx = obraz.Height,
                    .RozmiarPikselaXM = _zasiegWidoku.Szerokosc / obraz.Width,
                    .RozmiarPikselaYM = _zasiegWidoku.Wysokosc / obraz.Height}
                Dim geometria = RendererNakladekWydruku.PrzygotujSiatkeKilometrowa(_ukladMapy, _zasiegWidoku, parametry)
                Const dpiPodgladu As Integer = 120
                Dim margines = If(_trybOkna = TrybOknaSiatkiKm.Arkusz,
                                  RamkaArkusza.MarginesPiksele(parametry.BialyMarginesMm, dpiPodgladu),
                                  If(_trybOkna = TrybOknaSiatkiKm.Atlas,
                                     RamkaArkusza.MarginesPiksele(PlanAtlasu.MarginesSiatkiMm, dpiPodgladu), 0))
                Dim marginesDol = If(_trybOkna = TrybOknaSiatkiKm.Arkusz,
                                     RamkaArkusza.MarginesDolnyPiksele(parametry, dpiPodgladu),
                                     margines)
                RendererNakladekWydruku.NalozSiatkeKilometrowa(obraz, arkusz, parametry,
                    przelicz:=geometria.Przelicz, zakres:=geometria.Zakres, rysujOpisy:=margines = 0, dpiOpisow:=dpiPodgladu)
                If margines > 0 Then
                    Dim ramka As New RamkaArkusza(arkusz, parametry, margines, dpiPodgladu, geometria.Przelicz, geometria.Zakres, _ukladMapy)
                    Dim zMarginesem As New Bitmap(obraz.Width + 2 * margines, obraz.Height + margines + marginesDol)
                    Try
                        Using g = Graphics.FromImage(zMarginesem)
                            g.Clear(Color.White)
                            ramka.Rysuj(g, New Rectangle(Point.Empty, zMarginesem.Size))
                            g.DrawImageUnscaled(obraz, margines, margines)
                        End Using
                    Catch
                        zMarginesem.Dispose()
                        Throw
                    End Try
                    obraz.Dispose()
                    obraz = zMarginesem
                End If
            End If
            Dim poprzedni = _panel.Image
            _panel.Image = obraz
            obraz = Nothing
            poprzedni?.Dispose()
        Finally
            obraz?.Dispose()
        End Try
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _obrazBezSiatki?.Dispose()
            Dim podglad = _panel.Image
            _panel.Image = Nothing
            podglad?.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class

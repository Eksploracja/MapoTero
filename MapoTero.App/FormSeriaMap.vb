'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>Okno przygotowania serii zadań dla kolejki (4D.1–4D.3).</summary>
Friend NotInheritable Class FormSeriaMap
    Inherits Form

    Private ReadOnly _biezaceZadanie As DefinicjaZadaniaKolejki
    Private ReadOnly _obszary As List(Of PozycjaObszaruSerii)
    Private ReadOnly _wariantyStylow As List(Of PozycjaStyluSerii)
    ''' <summary>Style pochodzą z wczytanej serii - wtedy zaznaczone są wszystkie, bo plik zawiera wybór użytkownika.</summary>
    Private _styleZPliku As Boolean

    Private ReadOnly _rbWieleStylow As New RadioButton() With {.Text = "Jeden obszar – wiele wariantów rozdzielczości/formatu", .AutoSize = True, .Checked = True}
    Private ReadOnly _rbWieleObszarow As New RadioButton() With {.Text = "Jeden styl – wiele obszarów", .AutoSize = True}
    Private ReadOnly _rbWieleFormatow As New RadioButton() With {.Text = "Jedno pobranie – wiele formatów wynikowych", .AutoSize = True}

    Private ReadOnly _clbPozycje As New CheckedListBox() With {.Dock = DockStyle.Fill, .CheckOnClick = True}
    Private ReadOnly _txtFolderWyniku As New TextBox() With {.Dock = DockStyle.Fill}
    Private ReadOnly _btnPrzegladaj As New Button() With {.Text = "…", .Dock = DockStyle.Fill}
    Private ReadOnly _lstPodglad As New ListView() With {
        .View = View.Details,
        .FullRowSelect = True,
        .GridLines = True,
        .Dock = DockStyle.Fill
    }
    Private ReadOnly _btnPodglad As New Button() With {.Text = "Odśwież podgląd", .AutoSize = True}
    Private ReadOnly _btnZapiszSerie As New Button() With {.Text = "Zapisz serię…", .AutoSize = True}
    Private ReadOnly _btnWczytajSerie As New Button() With {.Text = "Wczytaj serię…", .AutoSize = True}
    Private ReadOnly _btnDodaj As New Button() With {.Text = "Dodaj serię do kolejki", .AutoSize = True}
    Private ReadOnly _btnAnuluj As New Button() With {.Text = "Anuluj", .AutoSize = True, .DialogResult = DialogResult.Cancel}

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property PlanowaneZadania As New List(Of DefinicjaZadaniaKolejki)

    Friend Sub New(biezaceZadanie As DefinicjaZadaniaKolejki, zapisaneObszary As IEnumerable(Of ZapisanyObszar),
                   Optional zrodlaMap As IDictionary(Of String, PlikWarstw) = Nothing)
        If biezaceZadanie Is Nothing Then Throw New ArgumentNullException(NameOf(biezaceZadanie))
        _biezaceZadanie = biezaceZadanie.Kopia()

        _obszary = ZbudujListeObszarow(biezaceZadanie, zapisaneObszary)
        _wariantyStylow = ZbudujWariantyStylow(biezaceZadanie, zrodlaMap)

        Text = "Przygotuj serię map"
        StartPosition = FormStartPosition.CenterParent
        MinimumSize = New Size(680, 500)
        Size = New Size(780, 560)

        ZbudujUklad()
        StylOkien.StylDialogu(Me, _btnDodaj, pokazIkone:=True)
        PodlaczZdarzenia()
        WypelnijWyborPozycji()
        OdswiezPodglad()
    End Sub

    Private Shared Function ZbudujListeObszarow(biezace As DefinicjaZadaniaKolejki,
                                                zapisane As IEnumerable(Of ZapisanyObszar)) As List(Of PozycjaObszaruSerii)
        Dim lista As New List(Of PozycjaObszaruSerii) From {
            New PozycjaObszaruSerii With {
                .Nazwa = "Bieżący obszar",
                .Obszar = biezace.Obszar.Kopia()
            }
        }
        If zapisane IsNot Nothing Then
            For Each o In zapisane
                If o Is Nothing OrElse o.Zasieg.XGora <= o.Zasieg.XDol OrElse o.Zasieg.YPrawy <= o.Zasieg.YLewy Then Continue For
                lista.Add(New PozycjaObszaruSerii With {.Nazwa = o.Nazwa, .Obszar = PlanSeriiMap.ObszarZapisany(biezace.Obszar, o)})
            Next
        End If
        Return lista
    End Function

    Private Shared Function ZbudujWariantyStylow(biezace As DefinicjaZadaniaKolejki,
                                                 zrodlaMap As IDictionary(Of String, PlikWarstw)) As List(Of PozycjaStyluSerii)
        Dim warianty As New List(Of PozycjaStyluSerii)
        Dim biezacyStyl As New PozycjaStyluSerii With {
            .Nazwa = "Bieżąca kompozycja",
            .SkalaOpis = $"{biezace.Obszar.PikselMetry:0.##}m",
            .PikselMetry = biezace.Obszar.PikselMetry,
            .Pobieranie = biezace.Pobieranie.Kopia(),
            .Eksport = biezace.Eksport.Kopia()
        }
        biezacyStyl.Eksport.PlikDocelowy = ""
        biezacyStyl.Eksport.NazwaMapy = ""
        For Each w In biezace.Warstwy
            biezacyStyl.Warstwy.Add(w.Kopia())
        Next
        warianty.Add(biezacyStyl)

        ' 4D.1: Wbudowane szablony map (SzablonyMap) oraz style własne użytkownika (SzablonyWlasne).
        Try
            Dim szablony = ZarzadcaSzablonow.PobierzWszystkie()
            Dim wczytane As New Dictionary(Of String, PlikWarstw)(StringComparer.OrdinalIgnoreCase)
            Dim zrodlo = Function(zbior As String) As PlikWarstw
                             If String.IsNullOrWhiteSpace(zbior) Then Return Nothing
                             Dim plik As PlikWarstw = Nothing
                             If zrodlaMap IsNot Nothing AndAlso zrodlaMap.TryGetValue(zbior, plik) AndAlso plik IsNot Nothing Then Return plik
                             If Not wczytane.TryGetValue(zbior, plik) Then
                                 plik = ZarzadcaSzablonow.WczytajPlikZbioru(zbior)
                                 wczytane(zbior) = plik
                             End If
                             Return plik
                         End Function
            For Each szablon In szablony
                If szablon Is Nothing OrElse szablon.Warstwy Is Nothing OrElse szablon.Warstwy.Count = 0 Then Continue For
                'styl bez dostępnego zbioru map nie ma adresu serwera - kolejka nie mogłaby go pobrać
                Dim warstwyStylu = PlanSeriiMap.WarstwySzablonu(szablon, zrodlo)
                If warstwyStylu Is Nothing Then Continue For
                Dim piksel = If(szablon.DomyslnyPiksel > 0, szablon.DomyslnyPiksel, biezace.Obszar.PikselMetry)
                Dim styl As New PozycjaStyluSerii With {
                    .Nazwa = szablon.Nazwa,
                    .SkalaOpis = $"{piksel:0.##}m",
                    .PikselMetry = piksel,
                    .Pobieranie = biezace.Pobieranie.Kopia(),
                    .Eksport = biezace.Eksport.Kopia()
                }
                styl.Eksport.PlikDocelowy = ""
                styl.Eksport.NazwaMapy = ""
                styl.Warstwy.AddRange(warstwyStylu)
                warianty.Add(styl)
            Next
        Catch
            ' Jeśli brak szablonów, dodajemy klasyczne warianty zapasowe.
            Dim piksele = {
                ("Przeglądowa 1m", Math.Max(1.0, biezace.Obszar.PikselMetry * 2.0), RodzajEksportu.MBTiles),
                ("GeoTIFF GIS", biezace.Obszar.PikselMetry, RodzajEksportu.GeoTiff)
            }
            For Each p In piksele
                Dim styl As New PozycjaStyluSerii With {
                    .Nazwa = p.Item1,
                    .SkalaOpis = $"{p.Item2:0.##}m",
                    .PikselMetry = p.Item2,
                    .Pobieranie = biezace.Pobieranie.Kopia(),
                    .Eksport = biezace.Eksport.Kopia()
                }
                styl.Eksport.Rodzaj = p.Item3
                styl.Eksport.PlikDocelowy = ""
                styl.Eksport.NazwaMapy = ""
                For Each w In biezace.Warstwy
                    styl.Warstwy.Add(w.Kopia())
                Next
                warianty.Add(styl)
            Next
        End Try
        Return warianty
    End Function

    Private Sub ZbudujUklad()
        Dim uklad As New TableLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .Padding = New Padding(12),
            .ColumnCount = 1,
            .RowCount = 6
        }
        uklad.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        uklad.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        uklad.RowStyles.Add(New RowStyle(SizeType.Percent, 42.0F))
        uklad.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        uklad.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        uklad.RowStyles.Add(New RowStyle(SizeType.Percent, 58.0F))
        uklad.RowStyles.Add(New RowStyle(SizeType.AutoSize))

        Dim panelTrybu As New FlowLayoutPanel() With {.FlowDirection = FlowDirection.TopDown, .AutoSize = True, .WrapContents = False}
        panelTrybu.Controls.Add(_rbWieleStylow)
        panelTrybu.Controls.Add(_rbWieleObszarow)
        panelTrybu.Controls.Add(_rbWieleFormatow)
        uklad.Controls.Add(panelTrybu, 0, 0)

        uklad.Controls.Add(_clbPozycje, 0, 1)

        Dim panelFolder As New TableLayoutPanel() With {.Dock = DockStyle.Top, .ColumnCount = 3, .Height = 30, .Margin = New Padding(0, 6, 0, 6)}
        panelFolder.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        panelFolder.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        panelFolder.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 38.0F))
        panelFolder.Controls.Add(New Label() With {.Text = "Folder wynikowy:", .AutoSize = True, .Anchor = AnchorStyles.Left}, 0, 0)
        _txtFolderWyniku.Text = If(Not String.IsNullOrWhiteSpace(_biezaceZadanie.Eksport.PlikDocelowy),
                                   Path.GetDirectoryName(_biezaceZadanie.Eksport.PlikDocelowy),
                                   Program.FolderDownload())
        AddHandler _clbPozycje.ItemCheck, Sub()
                                              If IsHandleCreated AndAlso Not IsDisposed Then
                                                  BeginInvoke(New Action(Sub() If Not IsDisposed Then OdswiezPodglad()))
                                              End If
                                          End Sub
        panelFolder.Controls.Add(_txtFolderWyniku, 1, 0)
        panelFolder.Controls.Add(_btnPrzegladaj, 2, 0)
        uklad.Controls.Add(panelFolder, 0, 2)

        uklad.Controls.Add(New Label() With {.Text = "Planowane zadania w kolejce:", .AutoSize = True}, 0, 3)

        _lstPodglad.Columns.Add("Zadanie", 220)
        _lstPodglad.Columns.Add("Operacja", 140)
        _lstPodglad.Columns.Add("Format", 80)
        _lstPodglad.Columns.Add("Plik wynikowy", 260)
        uklad.Controls.Add(_lstPodglad, 0, 4)

        Dim pasekDolny As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .AutoSize = True}
        pasekDolny.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        pasekDolny.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        Dim btnPomoc As New Button() With {.Name = "btnPomoc", .Text = "Pomoc", .AutoSize = True, .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 3, 8, 3)}
        AddHandler btnPomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.Kolejka)
        KeyPreview = True
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.Kolejka)
                                End If
                            End Sub
        Dim panelPrzyciskow As New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.RightToLeft, .AutoSize = True}
        panelPrzyciskow.Controls.Add(_btnAnuluj)
        panelPrzyciskow.Controls.Add(_btnDodaj)
        panelPrzyciskow.Controls.Add(_btnWczytajSerie)
        panelPrzyciskow.Controls.Add(_btnZapiszSerie)
        panelPrzyciskow.Controls.Add(_btnPodglad)
        pasekDolny.Controls.Add(btnPomoc, 0, 0)
        pasekDolny.Controls.Add(panelPrzyciskow, 1, 0)
        uklad.Controls.Add(pasekDolny, 0, 5)

        Controls.Add(uklad)
        AcceptButton = _btnDodaj
        CancelButton = _btnAnuluj
    End Sub

    Private Sub PodlaczZdarzenia()
        AddHandler _rbWieleStylow.CheckedChanged, Sub()
                                                      If _rbWieleStylow.Checked Then
                                                          WypelnijWyborPozycji()
                                                          OdswiezPodglad()
                                                      End If
                                                  End Sub
        AddHandler _rbWieleObszarow.CheckedChanged, Sub()
                                                        If _rbWieleObszarow.Checked Then
                                                            WypelnijWyborPozycji()
                                                            OdswiezPodglad()
                                                        End If
                                                    End Sub
        AddHandler _rbWieleFormatow.CheckedChanged, Sub()
                                                        If _rbWieleFormatow.Checked Then
                                                            WypelnijWyborPozycji()
                                                            OdswiezPodglad()
                                                        End If
                                                    End Sub
        AddHandler _btnPodglad.Click, Sub() OdswiezPodglad()
        AddHandler _btnZapiszSerie.Click, AddressOf ZapiszSerieKlik
        AddHandler _btnWczytajSerie.Click, AddressOf WczytajSerieKlik
        AddHandler _btnPrzegladaj.Click, AddressOf WybierzFolderWyniku
        AddHandler _btnDodaj.Click, AddressOf ZatwierdzSerie
    End Sub

    Private Sub WypelnijWyborPozycji()
        _clbPozycje.Items.Clear()
        If _rbWieleStylow.Checked Then
            'Domyślnie tylko bieżąca kompozycja. Przy zaznaczonych wszystkich stylach jedno kliknięcie dodawało do kolejki
            'kilkadziesiąt map, których użytkownik nie wybierał.
            For i = 0 To _wariantyStylow.Count - 1
                Dim s = _wariantyStylow(i)
                _clbPozycje.Items.Add($"{s.Nazwa} ({s.SkalaOpis}, {s.Eksport.Rodzaj})", _styleZPliku OrElse i = 0)
            Next
        ElseIf _rbWieleObszarow.Checked Then
            For i = 0 To _obszary.Count - 1
                _clbPozycje.Items.Add(_obszary(i).Nazwa, i = 0)
            Next
        Else
            Dim formaty = {RodzajEksportu.MBTiles, RodzajEksportu.GeoTiff, RodzajEksportu.Kmz, RodzajEksportu.SQLiteDB}
            For i = 0 To formaty.Length - 1
                _clbPozycje.Items.Add(formaty(i).ToString(), i < 2)
            Next
        End If
    End Sub

    Private Sub WybierzFolderWyniku(sender As Object, e As EventArgs)
        Using dlg As New FolderBrowserDialog() With {.SelectedPath = _txtFolderWyniku.Text}
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                _txtFolderWyniku.Text = dlg.SelectedPath
                OdswiezPodglad()
            End If
        End Using
    End Sub

    Private Function ZbudujPlan() As List(Of DefinicjaZadaniaKolejki)
        Dim folderWyniku = If(String.IsNullOrWhiteSpace(_txtFolderWyniku.Text),
                              If(Not String.IsNullOrWhiteSpace(_biezaceZadanie.Eksport.PlikDocelowy), Path.GetDirectoryName(_biezaceZadanie.Eksport.PlikDocelowy), ""),
                              _txtFolderWyniku.Text.Trim())
        If String.IsNullOrWhiteSpace(folderWyniku) Then folderWyniku = Program.FolderDownload()
        Dim folderSesjiBazowy = Path.GetDirectoryName(_biezaceZadanie.FolderSesji.TrimEnd(Path.DirectorySeparatorChar))
        If String.IsNullOrWhiteSpace(folderSesjiBazowy) Then folderSesjiBazowy = _biezaceZadanie.FolderSesji

        If _rbWieleStylow.Checked Then
            Dim wybraneStyle As New List(Of PozycjaStyluSerii)
            For i = 0 To _wariantyStylow.Count - 1
                If _clbPozycje.GetItemChecked(i) Then wybraneStyle.Add(_wariantyStylow(i))
            Next
            Return PlanSeriiMap.BudujWieleStylowDlaObszaru(_obszary(0), wybraneStyle, folderSesjiBazowy, folderWyniku)
        ElseIf _rbWieleObszarow.Checked Then
            Dim wybraneObszary As New List(Of PozycjaObszaruSerii)
            For i = 0 To _obszary.Count - 1
                If _clbPozycje.GetItemChecked(i) Then wybraneObszary.Add(_obszary(i))
            Next
            Return PlanSeriiMap.BudujJedenStylDlaWieluObszarow(_wariantyStylow(0), wybraneObszary, folderSesjiBazowy, folderWyniku)
        Else
            Dim wszystkieFormaty = {RodzajEksportu.MBTiles, RodzajEksportu.GeoTiff, RodzajEksportu.Kmz, RodzajEksportu.SQLiteDB}
            Dim opcjeFormatow As New List(Of ParametryEksportuKolejki)
            For i = 0 To wszystkieFormaty.Length - 1
                If _clbPozycje.GetItemChecked(i) Then
                    Dim eks = _biezaceZadanie.Eksport.Kopia()
                    eks.Rodzaj = wszystkieFormaty(i)
                    eks.PlikDocelowy = ""
                    opcjeFormatow.Add(eks)
                End If
            Next
            Return PlanSeriiMap.BudujJednoPobranieWieleFormatow(_obszary(0), _wariantyStylow(0), opcjeFormatow, _biezaceZadanie.FolderSesji, folderWyniku)
        End If
    End Function

    Private Sub OdswiezPodglad()
        Dim plan = ZbudujPlan()
        _lstPodglad.BeginUpdate()
        Try
            _lstPodglad.Items.Clear()
            For Each z In plan
                Dim item As New ListViewItem(z.Nazwa)
                item.SubItems.Add(RegulyStanuKolejki.OpisOperacji(z.RodzajOperacji))
                item.SubItems.Add(If(z.RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty, "—", z.Eksport.Rodzaj.ToString()))
                item.SubItems.Add(If(z.RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty, z.FolderSesji, z.Eksport.PlikDocelowy))
                _lstPodglad.Items.Add(item)
            Next
        Finally
            _lstPodglad.EndUpdate()
        End Try
        _btnDodaj.Text = If(plan.Count = 0, "Dodaj serię do kolejki",
                            $"Dodaj do kolejki: {plan.Count} {Odmiana(plan.Count, "zadanie", "zadania", "zadań")}")
    End Sub

    ''' <summary>
    ''' Style zapisywane w pliku serii. Przy wielu stylach tylko zaznaczone, żeby wczytanie odtworzyło wybór;
    ''' w pozostałych trybach zaznacza się obszary lub formaty, a seria używa pierwszego stylu.
    ''' </summary>
    Friend Function StyleDoZapisu() As List(Of PozycjaStyluSerii)
        Dim wynik As New List(Of PozycjaStyluSerii)
        For i = 0 To _wariantyStylow.Count - 1
            If Not _rbWieleStylow.Checked OrElse _clbPozycje.GetItemChecked(i) Then wynik.Add(_wariantyStylow(i).Kopia())
        Next
        Return wynik
    End Function

    Private Sub ZapiszSerieKlik(sender As Object, e As EventArgs)
        If _rbWieleStylow.Checked AndAlso _clbPozycje.CheckedItems.Count = 0 Then
            MessageBox.Show(Me, "Wybierz co najmniej jedną pozycję serii.", "Zapisz serię", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Using dlg As New SaveFileDialog() With {
            .Title = "Zapisz serię map",
            .Filter = "Seria MapoTero (*.mapotero-seria.json)|*.mapotero-seria.json",
            .DefaultExt = "mapotero-seria.json",
            .FileName = "seria" & ZapisanaSeriaMap.RozszerzeniePliku
        }
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                Dim nazwa = Path.GetFileName(dlg.FileName)
                If nazwa.EndsWith(ZapisanaSeriaMap.RozszerzeniePliku, StringComparison.OrdinalIgnoreCase) Then
                    nazwa = nazwa.Substring(0, nazwa.Length - ZapisanaSeriaMap.RozszerzeniePliku.Length)
                Else
                    nazwa = Path.GetFileNameWithoutExtension(dlg.FileName)
                End If
                Dim wybraneFormaty As New List(Of ParametryEksportuKolejki)
                If _rbWieleFormatow.Checked Then
                    Dim wszystkieFormaty = {RodzajEksportu.MBTiles, RodzajEksportu.GeoTiff, RodzajEksportu.Kmz, RodzajEksportu.SQLiteDB}
                    For i = 0 To Math.Min(wszystkieFormaty.Length, _clbPozycje.Items.Count) - 1
                        If _clbPozycje.GetItemChecked(i) Then
                            Dim eks = _biezaceZadanie.Eksport.Kopia()
                            eks.Rodzaj = wszystkieFormaty(i)
                            eks.PlikDocelowy = ""
                            wybraneFormaty.Add(eks)
                        End If
                    Next
                End If
                Dim seria As New ZapisanaSeriaMap With {
                    .Nazwa = nazwa,
                    .TrybSerii = If(_rbWieleStylow.Checked, "WieleStylow", If(_rbWieleObszarow.Checked, "WieleObszarow", "WieleFormatow")),
                    .Style = StyleDoZapisu(),
                    .Formaty = wybraneFormaty
                }
                seria.ZapiszDoPliku(dlg.FileName)
                MessageBox.Show(Me, "Seria została zapisana.", "Zapisz serię", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się zapisać serii: " & OpisBledu.Z(ex), "Zapisz serię", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

    Private Sub WczytajSerieKlik(sender As Object, e As EventArgs)
        Using dlg As New OpenFileDialog() With {
            .Title = "Wczytaj serię map",
            .Filter = "Seria MapoTero (*.mapotero-seria.json)|*.mapotero-seria.json|Pliki JSON (*.json)|*.json"
        }
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                ZastosujSerie(ZapisanaSeriaMap.WczytajZPliku(dlg.FileName))
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się wczytać serii: " & OpisBledu.Z(ex), "Wczytaj serię", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

    ''' <summary>Odtwarza w oknie tryb, style i formaty zapisanej serii.</summary>
    Friend Sub ZastosujSerie(seria As ZapisanaSeriaMap)
        If seria.Style.Count > 0 Then
            _wariantyStylow.Clear()
            _wariantyStylow.AddRange(seria.Style)
            'w pozostałych trybach plik zawiera wszystkie style okna, a nie wybór użytkownika
            _styleZPliku = Not String.Equals(seria.TrybSerii, "WieleObszarow", StringComparison.OrdinalIgnoreCase) AndAlso
                           Not String.Equals(seria.TrybSerii, "WieleFormatow", StringComparison.OrdinalIgnoreCase)
        End If
        If String.Equals(seria.TrybSerii, "WieleObszarow", StringComparison.OrdinalIgnoreCase) Then
            _rbWieleObszarow.Checked = True
        ElseIf String.Equals(seria.TrybSerii, "WieleFormatow", StringComparison.OrdinalIgnoreCase) Then
            _rbWieleFormatow.Checked = True
        Else
            _rbWieleStylow.Checked = True
        End If
        WypelnijWyborPozycji()
        If _rbWieleFormatow.Checked AndAlso seria.Formaty IsNot Nothing AndAlso seria.Formaty.Count > 0 Then
            Dim wszystkieFormaty = {RodzajEksportu.MBTiles, RodzajEksportu.GeoTiff, RodzajEksportu.Kmz, RodzajEksportu.SQLiteDB}
            For i = 0 To Math.Min(wszystkieFormaty.Length, _clbPozycje.Items.Count) - 1
                Dim rodzaj = wszystkieFormaty(i)
                _clbPozycje.SetItemChecked(i, seria.Formaty.Any(Function(f) f IsNot Nothing AndAlso f.Rodzaj = rodzaj))
            Next
        End If
        OdswiezPodglad()
    End Sub

    Private Sub ZatwierdzSerie(sender As Object, e As EventArgs)
        Dim plan = ZbudujPlan()
        If plan.Count = 0 Then
            MessageBox.Show(Me, "Wybierz co najmniej jedną pozycję serii.", "Seria map", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        PlanowaneZadania.Clear()
        PlanowaneZadania.AddRange(plan)
        DialogResult = DialogResult.OK
        Close()
    End Sub

End Class

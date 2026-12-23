'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.ComponentModel
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>
''' Okno dodawania nowego zadania do kolejki lub zmiany nazwy i pliku docelowego w pierwszym wydaniu.
''' </summary>
Friend NotInheritable Class FormDodajZadanie
    Inherits Form

    Private ReadOnly _zadanie As DefinicjaZadaniaKolejki
    Private ReadOnly _trybEdycjiNazwy As Boolean

    Private ReadOnly _txtNazwa As New TextBox() With {.Dock = DockStyle.Fill}
    Private ReadOnly _rbPobierz As New RadioButton() With {.Text = "Pobierz segmenty", .AutoSize = True}
    Private ReadOnly _rbPobierzIEksportuj As New RadioButton() With {.AutoSize = True}
    Private ReadOnly _rbEksportuj As New RadioButton() With {.AutoSize = True}
    Private ReadOnly _lblPodsumowanie As New Label() With {.AutoSize = True, .MaximumSize = New Size(480, 0)}
    Private ReadOnly _lblPlikDocelowy As New Label() With {.AutoSize = True, .Margin = New Padding(0, 10, 0, 4)}
    Private ReadOnly _txtPlikDocelowy As New TextBox() With {.Dock = DockStyle.Fill}
    Private ReadOnly _btnPrzegladaj As New Button() With {.Text = "…", .Width = 34, .AutoSize = False}
    Private ReadOnly _btnZapisz As New Button() With {.Text = "Dodaj do kolejki", .AutoSize = True}
    Private ReadOnly _btnAnuluj As New Button() With {.Text = "Anuluj", .AutoSize = True, .DialogResult = DialogResult.Cancel}

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property Zadanie As DefinicjaZadaniaKolejki
        Get
            Return _zadanie
        End Get
    End Property

    Friend Sub New(zadanie As DefinicjaZadaniaKolejki, Optional trybEdycjiNazwy As Boolean = False)
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        _zadanie = zadanie.Kopia()
        _trybEdycjiNazwy = trybEdycjiNazwy

        Text = If(_trybEdycjiNazwy, "Zmień nazwę lub lokalizację zadania", "Dodaj zadanie do kolejki")
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        AutoScaleMode = AutoScaleMode.Font
        ClientSize = New Size(540, 360)

        Dim nazwaFormatu = NazwyWynikowSerii.NazwaFormatu(_zadanie.Eksport)
        _rbPobierzIEksportuj.Text = $"Pobierz segmenty i wyeksportuj mapę: {nazwaFormatu}"
        _rbEksportuj.Text = $"Eksportuj istniejącą sesję: {nazwaFormatu}"
        _lblPlikDocelowy.Text = $"Plik docelowy: {nazwaFormatu}"

        ZbudujUklad()
        StylOkien.StylDialogu(Me, _btnZapisz)
        WypelnijPola()
    End Sub

    Private Sub ZbudujUklad()
        Dim uklad As New TableLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .Padding = New Padding(12),
            .ColumnCount = 1,
            .RowCount = 8,
            .AutoSize = False
        }
        uklad.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))

        uklad.Controls.Add(New Label() With {.Text = "Nazwa zadania", .AutoSize = True, .Margin = New Padding(0, 0, 0, 4)}, 0, 0)
        uklad.Controls.Add(_txtNazwa, 0, 1)

        Dim panelRodzaju As New FlowLayoutPanel() With {.FlowDirection = FlowDirection.TopDown, .AutoSize = True, .WrapContents = False, .Margin = New Padding(0, 8, 0, 6)}
        panelRodzaju.Controls.Add(New Label() With {.Text = "Rodzaj operacji", .AutoSize = True})
        panelRodzaju.Controls.Add(_rbPobierz)
        panelRodzaju.Controls.Add(_rbPobierzIEksportuj)
        panelRodzaju.Controls.Add(_rbEksportuj)
        uklad.Controls.Add(panelRodzaju, 0, 2)

        uklad.Controls.Add(_lblPodsumowanie, 0, 3)

        uklad.Controls.Add(_lblPlikDocelowy, 0, 4)
        Dim panelPlik As New TableLayoutPanel() With {.Dock = DockStyle.Top, .ColumnCount = 2, .Height = 28}
        panelPlik.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        panelPlik.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 40.0F))
        panelPlik.Controls.Add(_txtPlikDocelowy, 0, 0)
        _btnPrzegladaj.Dock = DockStyle.Fill
        panelPlik.Controls.Add(_btnPrzegladaj, 1, 0)
        uklad.Controls.Add(panelPlik, 0, 5)

        Dim pasekDolny As New TableLayoutPanel() With {.Dock = DockStyle.Bottom, .ColumnCount = 2, .RowCount = 1, .AutoSize = True, .Padding = New Padding(0, 10, 0, 0)}
        pasekDolny.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        pasekDolny.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        Dim btnPomoc As New Button() With {.Name = "btnPomoc", .Text = "Pomoc", .AutoSize = True, .Anchor = AnchorStyles.Left}
        AddHandler btnPomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.Kolejka)
        KeyPreview = True
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.Kolejka)
                                End If
                            End Sub
        Dim panelPrzyciskow As New FlowLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.RightToLeft,
            .AutoSize = True
        }
        panelPrzyciskow.Controls.Add(_btnAnuluj)
        panelPrzyciskow.Controls.Add(_btnZapisz)
        pasekDolny.Controls.Add(btnPomoc, 0, 0)
        pasekDolny.Controls.Add(panelPrzyciskow, 1, 0)
        uklad.Controls.Add(pasekDolny, 0, 7)

        Controls.Add(uklad)
        AcceptButton = _btnZapisz
        CancelButton = _btnAnuluj

        AddHandler _rbPobierz.CheckedChanged, AddressOf OdswiezDostepnoscPol
        AddHandler _rbPobierzIEksportuj.CheckedChanged, AddressOf OdswiezDostepnoscPol
        AddHandler _rbEksportuj.CheckedChanged, AddressOf OdswiezDostepnoscPol
        AddHandler _btnPrzegladaj.Click, AddressOf WybierzPlikDocelowy
        AddHandler _btnZapisz.Click, AddressOf ZatwierdzOkno
    End Sub

    Private Sub WypelnijPola()
        _txtNazwa.Text = _zadanie.Nazwa
        _txtPlikDocelowy.Text = If(_zadanie.Eksport IsNot Nothing, _zadanie.Eksport.PlikDocelowy, "")

        Select Case _zadanie.RodzajOperacji
            Case RodzajOperacjiKolejki.PobierzSegmenty
                _rbPobierz.Checked = True
            Case RodzajOperacjiKolejki.EksportujSesje
                _rbEksportuj.Checked = True
            Case Else
                _rbPobierzIEksportuj.Checked = True
        End Select

        If _trybEdycjiNazwy Then
            _rbPobierz.Enabled = False
            _rbPobierzIEksportuj.Enabled = False
            _rbEksportuj.Enabled = False
            _btnZapisz.Text = "Zapisz zmiany"
        End If

        Dim warstwyOpis = If(_zadanie.Warstwy IsNot Nothing AndAlso _zadanie.Warstwy.Count > 0,
                             String.Join(", ", _zadanie.Warstwy.Select(Function(w) w.Nazwa)),
                             "Brak")
        Dim siatka = PrzygotowanieZadania.UtworzSiatke(_zadanie.Obszar)
        _lblPodsumowanie.Text = $"Układ: EPSG:{_zadanie.Obszar.KodEpsg}  •  Piksel: {_zadanie.Obszar.PikselMetry:0.##} m  •  Segmenty: {siatka.LiczbaKolumn * siatka.LiczbaWierszy}" &
                               Environment.NewLine & $"Warstwy: {warstwyOpis}" &
                               Environment.NewLine & $"Sesja: {_zadanie.FolderSesji}"

        OdswiezDostepnoscPol(Nothing, EventArgs.Empty)
    End Sub

    Private Sub OdswiezDostepnoscPol(sender As Object, e As EventArgs)
        Dim zEksportem = Not _rbPobierz.Checked
        _txtPlikDocelowy.Enabled = zEksportem
        _btnPrzegladaj.Enabled = zEksportem
    End Sub

    Private Sub WybierzPlikDocelowy(sender As Object, e As EventArgs)
        Dim koncowka = NazwyWynikowSerii.RozszerzenieDlaFormatu(_zadanie.Eksport)
        'mapa OruxMaps jest folderem z dopiskiem w nazwie, a nie plikiem z rozszerzeniem
        Dim maRozszerzenie = koncowka.StartsWith("."c)
        Dim nazwaFormatu = NazwyWynikowSerii.NazwaFormatu(_zadanie.Eksport)
        Using dlg As New SaveFileDialog() With {
            .Title = $"Plik wynikowy ({nazwaFormatu})",
            .Filter = $"{nazwaFormatu} (*{koncowka})|*{koncowka}|Wszystkie pliki (*.*)|*.*",
            .DefaultExt = If(maRozszerzenie, koncowka.TrimStart("."c), ""),
            .AddExtension = maRozszerzenie,
            .OverwritePrompt = False
        }
            If Not String.IsNullOrWhiteSpace(_txtPlikDocelowy.Text) Then
                dlg.InitialDirectory = Path.GetDirectoryName(_txtPlikDocelowy.Text)
                dlg.FileName = Path.GetFileName(_txtPlikDocelowy.Text)
            End If
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                _txtPlikDocelowy.Text = dlg.FileName
            End If
        End Using
    End Sub

    Private Sub ZatwierdzOkno(sender As Object, e As EventArgs)
        _zadanie.Nazwa = _txtNazwa.Text.Trim()
        If _rbPobierz.Checked Then
            _zadanie.RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty
        ElseIf _rbEksportuj.Checked Then
            _zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje
        Else
            _zadanie.RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj
        End If
        _zadanie.Eksport.PlikDocelowy = _txtPlikDocelowy.Text.Trim()
        If String.IsNullOrWhiteSpace(_zadanie.Eksport.NazwaMapy) Then
            _zadanie.Eksport.NazwaMapy = _zadanie.Nazwa
        End If

        Dim walidacja = WalidacjaZadaniaKolejki.Waliduj(_zadanie, tylkoWydaniePierwsze:=False)
        If Not walidacja.CzyPoprawne Then
            MessageBox.Show(Me, String.Join(Environment.NewLine, walidacja.Bledy),
                            "Nieprawidłowa konfiguracja zadania", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        DialogResult = DialogResult.OK
        Close()
    End Sub

End Class

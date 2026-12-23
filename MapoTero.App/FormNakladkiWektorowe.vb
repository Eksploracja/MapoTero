'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.ComponentModel
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>
''' Okno zarządzania własnymi nakładkami wektorowymi (GPX, KML, KMZ, GeoJSON, GeoPackage, notatki)
''' oraz konfiguracji ich stylu przed wypaleniem na eksportowanej mapie lub w Atlasie PDF.
''' </summary>
Friend NotInheritable Class FormNakladkiWektorowe
    Inherits Form

    Private Shared ReadOnly NazwyStylowLinii As String() = {"Ciągła", "Przerywana", "Kropkowana"}
    Private Shared ReadOnly NazwyIkonPoi As String() = {
        "Kropka", "Pinezka", "Flaga", "Namiot", "Parking",
        "Schronisko", "Szczyt", "Źródło", "Uwaga", "Notatka"
    }

    Private ReadOnly _lista As New CheckedListBox With {
        .Dock = DockStyle.Fill,
        .IntegralHeight = False,
        .HorizontalScrollbar = True,
        .CheckOnClick = False
    }
    Private ReadOnly _btnDodajPlik As New Button With {.Text = "Dodaj plik…", .AutoSize = True}
    Private ReadOnly _btnDodajNotatke As New Button With {.Text = "Dodaj notatkę…", .AutoSize = True}
    Private ReadOnly _btnZapiszNotatki As New Button With {.Text = "Zapisz notatki…", .AutoSize = True}
    Private ReadOnly _btnWyzej As New Button With {.Text = "▲", .AutoSize = True, .AccessibleName = "Przesuń warstwę wyżej"}
    Private ReadOnly _btnNizej As New Button With {.Text = "▼", .AutoSize = True, .AccessibleName = "Przesuń warstwę niżej"}
    Private ReadOnly _btnUsun As New Button With {.Text = "Usuń", .AutoSize = True}

    Private ReadOnly _panelStylu As New TableLayoutPanel With {
        .Dock = DockStyle.Top,
        .AutoSize = True,
        .AutoSizeMode = AutoSizeMode.GrowAndShrink,
        .ColumnCount = 2,
        .Padding = New Padding(8)
    }

    Private ReadOnly _lblBrakWarstwy As New Label With {
        .Text = "Dodaj plik GPX, KML, KMZ, GeoJSON, GeoPackage lub krótką notatkę, aby skonfigurować styl nakładki.",
        .AutoSize = True,
        .ForeColor = StylOkien.TekstPomocniczy,
        .Margin = New Padding(0, 4, 0, 8)
    }

    ' Linia / obrys
    Private ReadOnly _btnKolorLinii As New Button With {.Text = "Kolor…", .Width = 90, .Height = 26}
    Private ReadOnly _nudGruboscLinii As New NumericUpDown With {.Minimum = 0.5D, .Maximum = 10D, .DecimalPlaces = 1, .Increment = 0.5D, .Width = 70}
    Private ReadOnly _cmbStylLinii As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 135}
    Private ReadOnly _chkObwodkaLinii As New CheckBox With {.Text = "Obwódka dla czytelności", .AutoSize = True}
    Private ReadOnly _chkKoloryZPliku As New CheckBox With {.Text = "Użyj kolorów z pliku", .AutoSize = True}

    ' Poligony
    Private ReadOnly _grpPoligony As New GroupBox With {.Text = "Poligony / działki", .Dock = DockStyle.Top, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .Padding = New Padding(8)}
    Private ReadOnly _btnKolorWypelnienia As New Button With {.Text = "Kolor…", .Width = 90, .Height = 26}
    Private ReadOnly _nudKrycieWypelnienia As New NumericUpDown With {.Minimum = 0, .Maximum = 80, .Increment = 5, .Width = 70}

    ' Punkty POI
    Private ReadOnly _grpPunkty As New GroupBox With {.Text = "Punkty POI", .Dock = DockStyle.Top, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .Padding = New Padding(8)}
    Private ReadOnly _cmbIkonaPoi As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 135}
    Private ReadOnly _nudRozmiarIkony As New NumericUpDown With {.Minimum = 6, .Maximum = 36, .Increment = 1, .Width = 70}
    Private ReadOnly _btnKolorIkony As New Button With {.Text = "Kolor…", .Width = 90, .Height = 26}

    ' Etykiety
    Private ReadOnly _grpEtykiety As New GroupBox With {.Text = "Etykiety", .Dock = DockStyle.Top, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .Padding = New Padding(8)}
    Private ReadOnly _chkPokazujEtykiety As New CheckBox With {.Text = "Pokazuj etykiety", .AutoSize = True}
    Private ReadOnly _cmbKolumnaEtykiet As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 190}
    Private ReadOnly _nudRozmiarCzcionki As New NumericUpDown With {.Minimum = 6, .Maximum = 24, .DecimalPlaces = 1, .Increment = 0.5D, .Width = 70}
    Private ReadOnly _chkObwodkaTekstu As New CheckBox With {.Text = "Obwódka tekstu", .AutoSize = True}

    ' Podgląd próbki stylu
    Private ReadOnly _picPodglad As New PictureBox With {
        .Dock = DockStyle.Fill,
        .MinimumSize = New Size(240, 72),
        .Height = 76,
        .BorderStyle = BorderStyle.FixedSingle,
        .SizeMode = PictureBoxSizeMode.CenterImage,
        .BackColor = Color.White
    }

    Private ReadOnly _zestawRoboczy As New ZestawNakladekWektorowych()
    Private _ustawiamKontrolki As Boolean
    Private _obrazPodgladu As Bitmap

    ''' <summary>Zestaw nakładek wektorowych skonfigurowany w oknie.</summary>
    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Zestaw As ZestawNakladekWektorowych
        Get
            Return _zestawRoboczy
        End Get
        Set(value As ZestawNakladekWektorowych)
            KopiujZestawDoRoboczego(value)
            OdswiezListe(Math.Max(0, _zestawRoboczy.Warstwy.Count - 1))
        End Set
    End Property

    Public Sub New(Optional wstepnyZestaw As ZestawNakladekWektorowych = Nothing)
        Text = "Nakładki wektorowe"
        StartPosition = FormStartPosition.CenterParent
        AutoScaleMode = AutoScaleMode.Font
        Font = New Font("Segoe UI", 9.0F)
        ClientSize = New Size(860, 590)
        MinimumSize = New Size(760, 520)
        KeyPreview = True

        KopiujZestawDoRoboczego(wstepnyZestaw)

        _cmbStylLinii.Items.AddRange(NazwyStylowLinii)
        _cmbIkonaPoi.Items.AddRange(NazwyIkonPoi)

        Dim glowny As New TableLayoutPanel With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 2,
            .RowCount = 2,
            .Padding = New Padding(10)
        }
        glowny.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 42.0F))
        glowny.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 58.0F))
        glowny.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        glowny.RowStyles.Add(New RowStyle(SizeType.AutoSize))

        ' Lewy panel: lista warstw i przyciski
        Dim lewy As New TableLayoutPanel With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 1,
            .RowCount = 4,
            .Margin = New Padding(0, 0, 8, 0)
        }
        lewy.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        lewy.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        lewy.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        lewy.RowStyles.Add(New RowStyle(SizeType.AutoSize))

        lewy.Controls.Add(New Label With {
            .Text = "Warstwy wektorowe (najwyższa rysuje się na wierzchu):",
            .AutoSize = True,
            .Margin = New Padding(0, 0, 0, 4)
        }, 0, 0)
        lewy.Controls.Add(_lista, 0, 1)

        Dim pasekDodawania = Pasek(_btnDodajPlik, _btnDodajNotatke, _btnZapiszNotatki)
        pasekDodawania.Margin = New Padding(0, 6, 0, 2)
        lewy.Controls.Add(pasekDodawania, 0, 2)

        Dim pasekKolejnosci = Pasek(_btnWyzej, _btnNizej, _btnUsun)
        pasekKolejnosci.Margin = New Padding(0, 2, 0, 0)
        lewy.Controls.Add(pasekKolejnosci, 0, 3)

        ' Prawy panel: styl i podgląd
        Dim prawyKontener As New TableLayoutPanel With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 1,
            .RowCount = 2,
            .Margin = New Padding(4, 0, 0, 0)
        }
        prawyKontener.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        'Ramka z zawartością dokowaną do Fill nie zgłasza jej wysokości, więc w wierszu AutoSize podgląd miał kilka pikseli.
        'Wysokość liczona jest z czcionki: obraz (72 px przy 96 DPI), tytuł ramki i odstępy.
        prawyKontener.RowStyles.Add(New RowStyle(SizeType.Absolute, LogicalToDeviceUnits(92) + Font.Height))

        Dim przewijanyStyl As New Panel With {
            .Dock = DockStyle.Fill,
            .AutoScroll = True,
            .BackColor = StylOkien.TloPanelu,
            .BorderStyle = BorderStyle.FixedSingle
        }
        ZbudujPanelStylu()
        przewijanyStyl.Controls.Add(_panelStylu)
        prawyKontener.Controls.Add(przewijanyStyl, 0, 0)

        Dim grpPodglad As New GroupBox With {
            .Text = "Podgląd stylu",
            .Dock = DockStyle.Fill,
            .Padding = New Padding(8, 6, 8, 8),
            .Margin = New Padding(0, 6, 0, 0)
        }
        grpPodglad.Controls.Add(_picPodglad)
        prawyKontener.Controls.Add(grpPodglad, 0, 1)

        glowny.Controls.Add(lewy, 0, 0)
        glowny.Controls.Add(prawyKontener, 1, 0)

        ' Stopka
        Dim pomoc As New Button With {.Name = "btnPomoc", .Text = "Pomoc", .AutoSize = True}
        Dim ok As New Button With {.Text = "Zastosuj", .AutoSize = True, .DialogResult = DialogResult.OK}
        Dim anuluj As New Button With {.Text = "Anuluj", .AutoSize = True, .DialogResult = DialogResult.Cancel}

        Dim stopka As New TableLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill, .ColumnCount = 3, .RowCount = 1, .Margin = New Padding(0, 8, 0, 0)}
        stopka.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        stopka.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        stopka.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        stopka.Controls.Add(pomoc, 0, 0)

        Dim przyciskiStopki As New FlowLayoutPanel With {
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .WrapContents = False,
            .Anchor = AnchorStyles.Right,
            .Margin = New Padding(0)
        }
        przyciskiStopki.Controls.AddRange({ok, anuluj})
        stopka.Controls.Add(przyciskiStopki, 2, 0)
        glowny.Controls.Add(stopka, 0, 1)
        glowny.SetColumnSpan(stopka, 2)

        Controls.Add(glowny)
        AcceptButton = ok
        CancelButton = anuluj
        StylOkien.StylDialogu(Me, ok)

        PodlaczZdarzenia(pomoc)
        OdswiezListe(Math.Max(0, _zestawRoboczy.Warstwy.Count - 1))
    End Sub

    Private Sub ZbudujPanelStylu()
        _panelStylu.ColumnStyles.Clear()
        _panelStylu.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        _panelStylu.ColumnCount = 1

        _panelStylu.Controls.Add(_lblBrakWarstwy, 0, 0)

        ' Grupa: Linia / obrys
        Dim grpLinia As New GroupBox With {
            .Text = "Linia i obrys",
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .Padding = New Padding(8)
        }
        Dim tblLinia = SiatkaPol(2)
        DodajWiersz(tblLinia, 0, "Kolor linii:", _btnKolorLinii)
        DodajWiersz(tblLinia, 1, "Grubość [px]:", _nudGruboscLinii)
        DodajWiersz(tblLinia, 2, "Styl linii:", _cmbStylLinii)
        tblLinia.Controls.Add(_chkObwodkaLinii, 0, 3)
        tblLinia.SetColumnSpan(_chkObwodkaLinii, 2)
        tblLinia.Controls.Add(_chkKoloryZPliku, 0, 4)
        tblLinia.SetColumnSpan(_chkKoloryZPliku, 2)
        grpLinia.Controls.Add(tblLinia)
        _panelStylu.Controls.Add(grpLinia, 0, 1)

        ' Grupa: Poligony
        Dim tblPoligony = SiatkaPol(2)
        DodajWiersz(tblPoligony, 0, "Kolor wypełnienia:", _btnKolorWypelnienia)
        DodajWiersz(tblPoligony, 1, "Krycie [%]:", _nudKrycieWypelnienia)
        _grpPoligony.Controls.Add(tblPoligony)
        _panelStylu.Controls.Add(_grpPoligony, 0, 2)

        ' Grupa: Punkty POI
        Dim tblPunkty = SiatkaPol(2)
        DodajWiersz(tblPunkty, 0, "Domyślna ikona:", _cmbIkonaPoi)
        DodajWiersz(tblPunkty, 1, "Rozmiar ikony [px]:", _nudRozmiarIkony)
        DodajWiersz(tblPunkty, 2, "Kolor ikony:", _btnKolorIkony)
        _grpPunkty.Controls.Add(tblPunkty)
        _panelStylu.Controls.Add(_grpPunkty, 0, 3)

        ' Grupa: Etykiety
        Dim tblEtykiety = SiatkaPol(2)
        tblEtykiety.Controls.Add(_chkPokazujEtykiety, 0, 0)
        tblEtykiety.SetColumnSpan(_chkPokazujEtykiety, 2)
        DodajWiersz(tblEtykiety, 1, "Kolumna etykiet:", _cmbKolumnaEtykiet)
        DodajWiersz(tblEtykiety, 2, "Rozmiar czcionki [pt]:", _nudRozmiarCzcionki)
        tblEtykiety.Controls.Add(_chkObwodkaTekstu, 0, 3)
        tblEtykiety.SetColumnSpan(_chkObwodkaTekstu, 2)
        _grpEtykiety.Controls.Add(tblEtykiety)
        _panelStylu.Controls.Add(_grpEtykiety, 0, 4)
    End Sub

    Private Shared Function SiatkaPol(kolumny As Integer) As TableLayoutPanel
        Dim tbl As New TableLayoutPanel With {
            .Dock = DockStyle.Fill,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .ColumnCount = kolumny,
            .Margin = Padding.Empty
        }
        tbl.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        tbl.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        Return tbl
    End Function

    Private Shared Sub DodajWiersz(tbl As TableLayoutPanel, wiersz As Integer, etykieta As String, kontrolka As Control)
        tbl.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Dim lbl As New Label With {
            .Text = etykieta,
            .AutoSize = True,
            .Anchor = AnchorStyles.Left,
            .Margin = New Padding(0, 5, 8, 4)
        }
        kontrolka.Anchor = AnchorStyles.Left
        kontrolka.Margin = New Padding(0, 2, 0, 2)
        tbl.Controls.Add(lbl, 0, wiersz)
        tbl.Controls.Add(kontrolka, 1, wiersz)
    End Sub

    Private Shared Function Pasek(ParamArray kontrolki As Control()) As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel With {.AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .Dock = DockStyle.Fill, .Margin = Padding.Empty}
        panel.Controls.AddRange(kontrolki)
        Return panel
    End Function

    Private Sub PodlaczZdarzenia(pomoc As Button)
        AddHandler pomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.NakladkiWektorowe)
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.NakladkiWektorowe)
                                End If
                            End Sub

        AddHandler _btnDodajPlik.Click, AddressOf DodajPliki
        AddHandler _btnDodajNotatke.Click, AddressOf DodajNotatke
        AddHandler _btnZapiszNotatki.Click, AddressOf ZapiszNotatki
        AddHandler _btnWyzej.Click, Sub() PrzesunWModelu(1)
        AddHandler _btnNizej.Click, Sub() PrzesunWModelu(-1)
        AddHandler _btnUsun.Click, AddressOf UsunWybranaWarstwe

        AddHandler _lista.SelectedIndexChanged, Sub() UstawKontrolkiStylu()
        AddHandler _lista.ItemCheck, AddressOf ListaItemCheck
        AddHandler _picPodglad.Resize, Sub() OdswiezPodglad()

        AddHandler _btnKolorLinii.Click, Sub()
                                             Dim w = WybranaWarstwa()
                                             If w Is Nothing Then Return
                                             Dim c = WybierzKolor(Color.FromArgb(w.Styl.KolorLiniiArgb), zachowajAlfe:=True)
                                             If c.HasValue Then
                                                 w.Styl.KolorLiniiArgb = c.Value.ToArgb()
                                                 UstawPrzyciskKoloru(_btnKolorLinii, c.Value)
                                                 OdswiezPodglad()
                                             End If
                                         End Sub
        AddHandler _nudGruboscLinii.ValueChanged, Sub()
                                                      Dim w = WybranaWarstwa()
                                                      If _ustawiamKontrolki OrElse w Is Nothing Then Return
                                                      w.Styl.GruboscLiniiPx = CSng(_nudGruboscLinii.Value)
                                                      OdswiezPodglad()
                                                  End Sub
        AddHandler _cmbStylLinii.SelectedIndexChanged, Sub()
                                                           Dim w = WybranaWarstwa()
                                                           If _ustawiamKontrolki OrElse w Is Nothing OrElse _cmbStylLinii.SelectedIndex < 0 Then Return
                                                           w.Styl.StylLinii = CType(_cmbStylLinii.SelectedIndex, StylLiniiWektorowej)
                                                           OdswiezPodglad()
                                                       End Sub
        AddHandler _chkObwodkaLinii.CheckedChanged, Sub()
                                                        Dim w = WybranaWarstwa()
                                                        If _ustawiamKontrolki OrElse w Is Nothing Then Return
                                                        w.Styl.ObwodkaLinii = _chkObwodkaLinii.Checked
                                                        OdswiezPodglad()
                                                    End Sub
        AddHandler _chkKoloryZPliku.CheckedChanged, Sub()
                                                        Dim w = WybranaWarstwa()
                                                        If _ustawiamKontrolki OrElse w Is Nothing Then Return
                                                        w.Styl.UzyjKolorowZPliku = _chkKoloryZPliku.Checked
                                                        OdswiezPodglad()
                                                    End Sub

        AddHandler _btnKolorWypelnienia.Click, Sub()
                                                   Dim w = WybranaWarstwa()
                                                   If w Is Nothing Then Return
                                                   Dim bazowy = If(w.Styl.KolorWypelnieniaArgb <> 0, Color.FromArgb(w.Styl.KolorWypelnieniaArgb), Color.FromArgb(w.Styl.KolorLiniiArgb))
                                                   Dim c = WybierzKolor(bazowy, zachowajAlfe:=False)
                                                   If c.HasValue Then
                                                       Dim alfa = CInt(Math.Round(255.0 * w.Styl.KrycieWypelnieniaProcent / 100.0))
                                                       Dim nowy = Color.FromArgb(alfa, c.Value)
                                                       w.Styl.KolorWypelnieniaArgb = nowy.ToArgb()
                                                       UstawPrzyciskKoloru(_btnKolorWypelnienia, Color.FromArgb(255, nowy))
                                                       OdswiezPodglad()
                                                   End If
                                               End Sub
        AddHandler _nudKrycieWypelnienia.ValueChanged, Sub()
                                                           Dim w = WybranaWarstwa()
                                                           If _ustawiamKontrolki OrElse w Is Nothing Then Return
                                                           Dim procent = CInt(_nudKrycieWypelnienia.Value)
                                                           w.Styl.KrycieWypelnieniaProcent = procent
                                                           Dim bazowy = If(w.Styl.KolorWypelnieniaArgb <> 0, Color.FromArgb(w.Styl.KolorWypelnieniaArgb), Color.FromArgb(w.Styl.KolorLiniiArgb))
                                                           Dim alfa = CInt(Math.Round(255.0 * procent / 100.0))
                                                           w.Styl.KolorWypelnieniaArgb = If(procent = 0, 0, Color.FromArgb(alfa, bazowy).ToArgb())
                                                           OdswiezPodglad()
                                                       End Sub

        AddHandler _cmbIkonaPoi.SelectedIndexChanged, Sub()
                                                          Dim w = WybranaWarstwa()
                                                          If _ustawiamKontrolki OrElse w Is Nothing OrElse _cmbIkonaPoi.SelectedIndex < 0 Then Return
                                                          w.Styl.DomyslnaIkona = CType(_cmbIkonaPoi.SelectedIndex, IkonaPoi)
                                                          OdswiezPodglad()
                                                      End Sub
        AddHandler _nudRozmiarIkony.ValueChanged, Sub()
                                                      Dim w = WybranaWarstwa()
                                                      If _ustawiamKontrolki OrElse w Is Nothing Then Return
                                                      w.Styl.RozmiarIkonyPx = CSng(_nudRozmiarIkony.Value)
                                                      OdswiezPodglad()
                                                  End Sub
        AddHandler _btnKolorIkony.Click, Sub()
                                             Dim w = WybranaWarstwa()
                                             If w Is Nothing Then Return
                                             Dim c = WybierzKolor(Color.FromArgb(w.Styl.KolorIkonyArgb), zachowajAlfe:=False)
                                             If c.HasValue Then
                                                 w.Styl.KolorIkonyArgb = c.Value.ToArgb()
                                                 UstawPrzyciskKoloru(_btnKolorIkony, c.Value)
                                                 OdswiezPodglad()
                                             End If
                                         End Sub

        AddHandler _chkPokazujEtykiety.CheckedChanged, Sub()
                                                           Dim w = WybranaWarstwa()
                                                           If _ustawiamKontrolki OrElse w Is Nothing Then Return
                                                           w.Styl.PokazujEtykiety = _chkPokazujEtykiety.Checked
                                                           OdswiezStanKontrolekEtykiet(w)
                                                           OdswiezPodglad()
                                                       End Sub
        AddHandler _cmbKolumnaEtykiet.SelectedIndexChanged, Sub()
                                                                Dim w = WybranaWarstwa()
                                                                If _ustawiamKontrolki OrElse w Is Nothing Then Return
                                                                w.Styl.KolumnaEtykiety = If(_cmbKolumnaEtykiet.SelectedIndex <= 0, "", Convert.ToString(_cmbKolumnaEtykiet.SelectedItem))
                                                                OdswiezPodglad()
                                                            End Sub
        AddHandler _nudRozmiarCzcionki.ValueChanged, Sub()
                                                         Dim w = WybranaWarstwa()
                                                         If _ustawiamKontrolki OrElse w Is Nothing Then Return
                                                         w.Styl.RozmiarCzcionkiPt = CSng(_nudRozmiarCzcionki.Value)
                                                         OdswiezPodglad()
                                                     End Sub
        AddHandler _chkObwodkaTekstu.CheckedChanged, Sub()
                                                         Dim w = WybranaWarstwa()
                                                         If _ustawiamKontrolki OrElse w Is Nothing Then Return
                                                         w.Styl.ObwodkaTekstu = _chkObwodkaTekstu.Checked
                                                         OdswiezPodglad()
                                                     End Sub

        AddHandler FormClosed, Sub()
                                   If _obrazPodgladu IsNot Nothing Then
                                       _obrazPodgladu.Dispose()
                                       _obrazPodgladu = Nothing
                                   End If
                               End Sub
    End Sub

    Private Sub KopiujZestawDoRoboczego(zrodlo As ZestawNakladekWektorowych)
        _zestawRoboczy.Warstwy.Clear()
        If zrodlo Is Nothing Then Return
        For Each w In zrodlo.Warstwy
            Dim kopia As New WarstwaWektorowa With {
                .Nazwa = w.Nazwa,
                .SciezkaPliku = w.SciezkaPliku,
                .StanPliku = w.StanPliku,
                .NazwaWarstwyGpkg = w.NazwaWarstwyGpkg,
                .Widoczna = w.Widoczna,
                .JestNotatkami = w.JestNotatkami,
                .Aabb = w.Aabb,
                .Styl = If(w.Styl IsNot Nothing, w.Styl.Kopia(), New StylWarstwyWektorowej())
            }
            kopia.Punkty.AddRange(w.Punkty)
            kopia.Linie.AddRange(w.Linie)
            kopia.Poligony.AddRange(w.Poligony)
            kopia.DostepneKolumny.AddRange(w.DostepneKolumny)
            _zestawRoboczy.Warstwy.Add(kopia)
        Next
    End Sub

    Private Function IndeksModeluDlaWidoku(indeksWidoku As Integer) As Integer
        Dim n = _zestawRoboczy.Warstwy.Count
        If indeksWidoku < 0 OrElse indeksWidoku >= n Then Return -1
        Return n - 1 - indeksWidoku
    End Function

    Private Function IndeksWidokuDlaModelu(indeksModelu As Integer) As Integer
        Dim n = _zestawRoboczy.Warstwy.Count
        If indeksModelu < 0 OrElse indeksModelu >= n Then Return -1
        Return n - 1 - indeksModelu
    End Function

    Private Function WybranaWarstwa() As WarstwaWektorowa
        Dim mIdx = IndeksModeluDlaWidoku(_lista.SelectedIndex)
        If mIdx < 0 OrElse mIdx >= _zestawRoboczy.Warstwy.Count Then Return Nothing
        Return _zestawRoboczy.Warstwy(mIdx)
    End Function

    Private Shared Function PodsumowanieWarstwy(w As WarstwaWektorowa) As String
        Dim czesci As New List(Of String)
        If w.Poligony.Count > 0 Then czesci.Add($"{w.Poligony.Count} {OdmianaObiektu(w.Poligony.Count, "poligon", "poligony", "poligonów")}")
        If w.Linie.Count > 0 Then czesci.Add($"{w.Linie.Count} {OdmianaObiektu(w.Linie.Count, "linia", "linie", "linii")}")
        If w.Punkty.Count > 0 Then czesci.Add($"{w.Punkty.Count} {OdmianaObiektu(w.Punkty.Count, "punkt", "punkty", "punktów")}")
        If czesci.Count = 0 Then Return $"{w.Nazwa} (pusta)"
        Return $"{w.Nazwa} ({String.Join(", ", czesci)})"
    End Function

    Private Shared Function OdmianaObiektu(n As Integer, jeden As String, dwa As String, piec As String) As String
        If n = 1 Then Return jeden
        Dim mod100 = n Mod 100
        Dim mod10 = n Mod 10
        If mod10 >= 2 AndAlso mod10 <= 4 AndAlso (mod100 < 12 OrElse mod100 > 14) Then Return dwa
        Return piec
    End Function

    Private Sub OdswiezListe(indeksModelu As Integer)
        _ustawiamKontrolki = True
        Try
            _lista.Items.Clear()
            For i = _zestawRoboczy.Warstwy.Count - 1 To 0 Step -1
                Dim w = _zestawRoboczy.Warstwy(i)
                _lista.Items.Add(PodsumowanieWarstwy(w), w.Widoczna)
            Next
            Dim wIdx = IndeksWidokuDlaModelu(indeksModelu)
            If wIdx >= 0 AndAlso wIdx < _lista.Items.Count Then
                _lista.SelectedIndex = wIdx
            ElseIf _lista.Items.Count > 0 Then
                _lista.SelectedIndex = 0
            End If
        Finally
            _ustawiamKontrolki = False
        End Try
        UstawKontrolkiStylu()
    End Sub

    Private Sub ListaItemCheck(sender As Object, e As ItemCheckEventArgs)
        If _ustawiamKontrolki Then Return
        Dim mIdx = IndeksModeluDlaWidoku(e.Index)
        If mIdx < 0 OrElse mIdx >= _zestawRoboczy.Warstwy.Count Then Return
        _zestawRoboczy.Warstwy(mIdx).Widoczna = (e.NewValue = CheckState.Checked)
        OdswiezPodglad()
    End Sub

    Private Sub PrzesunWModelu(delta As Integer)
        Dim mIdx = IndeksModeluDlaWidoku(_lista.SelectedIndex)
        If mIdx < 0 Then Return
        Dim cel = mIdx + delta
        If cel < 0 OrElse cel >= _zestawRoboczy.Warstwy.Count Then Return
        Dim w = _zestawRoboczy.Warstwy(mIdx)
        _zestawRoboczy.Warstwy.RemoveAt(mIdx)
        _zestawRoboczy.Warstwy.Insert(cel, w)
        OdswiezListe(cel)
    End Sub

    Private Sub UsunWybranaWarstwe(sender As Object, e As EventArgs)
        Dim mIdx = IndeksModeluDlaWidoku(_lista.SelectedIndex)
        If mIdx < 0 Then Return
        _zestawRoboczy.Warstwy.RemoveAt(mIdx)
        OdswiezListe(Math.Min(mIdx, _zestawRoboczy.Warstwy.Count - 1))
    End Sub

    Private Sub DodajPliki(sender As Object, e As EventArgs)
        Using dlg As New OpenFileDialog With {
            .Title = "Dodaj nakładkę wektorową",
            .Filter = "Pliki wektorowe (*.gpx;*.kml;*.kmz;*.geojson;*.json;*.gpkg)|*.gpx;*.kml;*.kmz;*.geojson;*.json;*.gpkg|Wszystkie pliki (*.*)|*.*",
            .Multiselect = True
        }
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim ostatniIndeks = -1
            For Each plik In dlg.FileNames
                Try
                    Dim ext = Path.GetExtension(plik).ToLowerInvariant()
                    Dim warstwa As WarstwaWektorowa
                    If ext = ".gpkg" Then
                        warstwa = WyborWarstwyGeoPackage.WczytajNakladke(Me, plik)
                        If warstwa Is Nothing Then Continue For
                    Else
                        warstwa = CzytnikNakladekWektorowych.WczytajZPliku(plik)
                    End If
                    If warstwa.LiczbaObiektow = 0 Then
                        MessageBox.Show(Me, $"Plik {Path.GetFileName(plik)} nie zawiera żadnych punktów, linii ani poligonów.",
                                        "Nakładki wektorowe", MessageBoxButtons.OK, MessageBoxIcon.Information)
                        Continue For
                    End If
                    _zestawRoboczy.Warstwy.Add(warstwa)
                    ostatniIndeks = _zestawRoboczy.Warstwy.Count - 1
                    If warstwa.OstrzezenieUkladu <> "" Then
                        MessageBox.Show(Me, $"Sprawdź położenie nakładki {Path.GetFileName(plik)}." & Environment.NewLine & Environment.NewLine &
                                        warstwa.OstrzezenieUkladu, "Nakładki wektorowe", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End If
                Catch ex As Exception
                    MessageBox.Show(Me, $"Nie udało się wczytać pliku {Path.GetFileName(plik)}: {OpisBledu.Z(ex)}",
                                    "Nakładki wektorowe", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            Next
            If ostatniIndeks >= 0 Then OdswiezListe(ostatniIndeks)
        End Using
    End Sub

    Private Sub DodajNotatke(sender As Object, e As EventArgs)
        Using dlg As New Form With {
            .Text = "Dodaj notatkę na mapie",
            .FormBorderStyle = FormBorderStyle.FixedDialog,
            .MaximizeBox = False,
            .MinimizeBox = False,
            .ShowInTaskbar = False,
            .StartPosition = FormStartPosition.CenterParent,
            .ClientSize = New Size(430, 238),
            .AutoScaleMode = AutoScaleMode.Font,
            .Font = Font
        }
            Dim lblWsp As New Label With {.Text = "Współrzędne WGS84 (szerokość, długość):", .Location = New Point(14, 14), .AutoSize = True}
            Dim txtWsp As New TextBox With {.Location = New Point(14, 34), .Size = New Size(402, 23), .PlaceholderText = "np. 52.2297, 21.0122"}
            Dim lblTekst As New Label With {.Text = "Treść notatki (wyświetlana w dymku na mapie):", .Location = New Point(14, 66), .AutoSize = True}
            Dim txtTekst As New TextBox With {.Location = New Point(14, 86), .Size = New Size(402, 62), .Multiline = True, .ScrollBars = ScrollBars.Vertical}
            Dim lblKolor As New Label With {.Text = "Kolor dymka:", .Location = New Point(14, 160), .AutoSize = True}
            Dim kolor = Color.FromArgb(&HFFE67E22)
            Dim btnKolor As New Button With {.Text = "Wybierz…", .Location = New Point(100, 155), .Size = New Size(94, 26)}
            UstawPrzyciskKoloru(btnKolor, kolor)
            AddHandler btnKolor.Click, Sub()
                                           Dim c = WybierzKolor(kolor, zachowajAlfe:=False)
                                           If c.HasValue Then
                                               kolor = c.Value
                                               UstawPrzyciskKoloru(btnKolor, kolor)
                                           End If
                                       End Sub

            Dim btnOk As New Button With {.Text = "Dodaj", .Location = New Point(244, 194), .Size = New Size(82, 28)}
            Dim btnAnuluj As New Button With {.Text = "Anuluj", .DialogResult = DialogResult.Cancel, .Location = New Point(334, 194), .Size = New Size(82, 28), .UseVisualStyleBackColor = True}
            StylOkien.StylDialogu(dlg, btnOk)
            dlg.Controls.AddRange({lblWsp, txtWsp, lblTekst, txtTekst, lblKolor, btnKolor, btnOk, btnAnuluj})
            dlg.AcceptButton = btnOk
            dlg.CancelButton = btnAnuluj

            Dim pozycja As PunktGeo
            AddHandler btnOk.Click, Sub()
                                        Dim lat, lon As Double
                                        If Not ParsujWspolrzedneWgs84(txtWsp.Text, lat, lon) Then
                                            MessageBox.Show(dlg, "Podaj poprawne współrzędne WGS84 w stopniach dziesiętnych (np. 52.2297, 21.0122).",
                                                            "Niepoprawne współrzędne", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                            txtWsp.Focus()
                                            Return
                                        End If
                                        If String.IsNullOrWhiteSpace(txtTekst.Text) Then
                                            MessageBox.Show(dlg, "Wpisz krótki tekst notatki.", "Brak treści", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                            txtTekst.Focus()
                                            Return
                                        End If
                                        pozycja = New PunktGeo(lat, lon)
                                        dlg.DialogResult = DialogResult.OK
                                    End Sub

            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return

            Dim warstwaNotatek = _zestawRoboczy.Warstwy.FirstOrDefault(Function(w) w.JestNotatkami)
            If warstwaNotatek Is Nothing Then
                warstwaNotatek = New WarstwaWektorowa With {
                    .Nazwa = "Notatki",
                    .JestNotatkami = True,
                    .Widoczna = True
                }
                warstwaNotatek.Styl.DomyslnaIkona = IkonaPoi.Notatka
                warstwaNotatek.Styl.KolorIkonyArgb = kolor.ToArgb()
                _zestawRoboczy.Warstwy.Add(warstwaNotatek)
            End If
            Dim tresc = txtTekst.Text.Trim()
            warstwaNotatek.Punkty.Add(New PunktWektorowy(pozycja, tresc, tresc, IkonaPoi.Notatka, kolor.ToArgb(), Nothing))
            warstwaNotatek.PrzeliczAabb()
            OdswiezListe(_zestawRoboczy.Warstwy.IndexOf(warstwaNotatek))
        End Using
    End Sub

    Private Sub ZapiszNotatki(sender As Object, e As EventArgs)
        If Not _zestawRoboczy.Warstwy.Any(Function(w) w.JestNotatkami AndAlso w.Punkty.Count > 0) Then Return
        Using dlg As New SaveFileDialog With {
            .Title = "Zapisz notatki jako GeoJSON",
            .Filter = "GeoJSON (*.geojson)|*.geojson|Wszystkie pliki (*.*)|*.*",
            .FileName = "notatki.geojson"
        }
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                File.WriteAllText(dlg.FileName, _zestawRoboczy.ZapiszNotatkiGeoJson(), New UTF8Encoding(False))
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się zapisać notatek: " & OpisBledu.Z(ex), "Zapis notatek", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

    Friend Shared Function ParsujWspolrzedneWgs84(tekst As String, ByRef lat As Double, ByRef lon As Double) As Boolean
        If String.IsNullOrWhiteSpace(tekst) Then Return False
        Dim wyczyszczone = tekst.Trim()
        Dim czesci As String()
        If wyczyszczone.Contains(";"c) Then
            czesci = wyczyszczone.Split(";"c, StringSplitOptions.RemoveEmptyEntries)
        ElseIf wyczyszczone.Contains(","c) AndAlso wyczyszczone.Contains("."c) Then
            czesci = wyczyszczone.Split(","c, StringSplitOptions.RemoveEmptyEntries)
        ElseIf wyczyszczone.Count(Function(c) c = ","c) = 1 AndAlso Not wyczyszczone.Contains("."c) Then
            czesci = wyczyszczone.Split(","c, StringSplitOptions.RemoveEmptyEntries)
        Else
            czesci = wyczyszczone.Split({" "c, CChar(vbTab)}, StringSplitOptions.RemoveEmptyEntries)
        End If
        If czesci.Length <> 2 Then Return False
        Dim sLat = czesci(0).Trim().Replace(","c, "."c)
        Dim sLon = czesci(1).Trim().Replace(","c, "."c)
        If Not Double.TryParse(sLat, NumberStyles.Float, CultureInfo.InvariantCulture, lat) Then Return False
        If Not Double.TryParse(sLon, NumberStyles.Float, CultureInfo.InvariantCulture, lon) Then Return False
        If Not Double.IsFinite(lat) OrElse Not Double.IsFinite(lon) Then Return False
        Return lat >= -90.0 AndAlso lat <= 90.0 AndAlso lon >= -180.0 AndAlso lon <= 180.0
    End Function

    Private Sub UstawKontrolkiStylu()
        Dim w = WybranaWarstwa()
        Dim mIdx = IndeksModeluDlaWidoku(_lista.SelectedIndex)
        Dim maWarstwe = (w IsNot Nothing)

        _btnUsun.Enabled = maWarstwe
        _btnWyzej.Enabled = maWarstwe AndAlso mIdx < _zestawRoboczy.Warstwy.Count - 1
        _btnNizej.Enabled = maWarstwe AndAlso mIdx > 0
        _btnZapiszNotatki.Enabled = _zestawRoboczy.Warstwy.Any(Function(x) x.JestNotatkami AndAlso x.Punkty.Count > 0)

        _ustawiamKontrolki = True
        Try
            _lblBrakWarstwy.Visible = Not maWarstwe
            For i = 1 To _panelStylu.Controls.Count - 1
                _panelStylu.Controls(i).Enabled = maWarstwe
            Next
            If Not maWarstwe Then
                OdswiezPodglad()
                Return
            End If

            Dim styl = w.Styl
            UstawPrzyciskKoloru(_btnKolorLinii, Color.FromArgb(styl.KolorLiniiArgb))
            _nudGruboscLinii.Value = Math.Max(_nudGruboscLinii.Minimum, Math.Min(_nudGruboscLinii.Maximum, CDec(styl.GruboscLiniiPx)))
            _cmbStylLinii.SelectedIndex = Math.Max(0, Math.Min(_cmbStylLinii.Items.Count - 1, CInt(styl.StylLinii)))
            _chkObwodkaLinii.Checked = styl.ObwodkaLinii
            _chkKoloryZPliku.Checked = styl.UzyjKolorowZPliku

            _grpPoligony.Enabled = (w.Poligony.Count > 0)
            Dim kolorWyp = If(styl.KolorWypelnieniaArgb <> 0, Color.FromArgb(styl.KolorWypelnieniaArgb), Color.FromArgb(styl.KolorLiniiArgb))
            UstawPrzyciskKoloru(_btnKolorWypelnienia, Color.FromArgb(255, kolorWyp))
            _nudKrycieWypelnienia.Value = Math.Max(_nudKrycieWypelnienia.Minimum, Math.Min(_nudKrycieWypelnienia.Maximum, styl.KrycieWypelnieniaProcent))

            _grpPunkty.Enabled = (w.Punkty.Count > 0)
            _cmbIkonaPoi.SelectedIndex = Math.Max(0, Math.Min(_cmbIkonaPoi.Items.Count - 1, CInt(styl.DomyslnaIkona)))
            _nudRozmiarIkony.Value = Math.Max(_nudRozmiarIkony.Minimum, Math.Min(_nudRozmiarIkony.Maximum, CDec(styl.RozmiarIkonyPx)))
            UstawPrzyciskKoloru(_btnKolorIkony, Color.FromArgb(styl.KolorIkonyArgb))

            _chkPokazujEtykiety.Checked = styl.PokazujEtykiety
            _cmbKolumnaEtykiet.Items.Clear()
            _cmbKolumnaEtykiet.Items.Add("(domyślna nazwa)")
            For Each kol In w.DostepneKolumny
                _cmbKolumnaEtykiet.Items.Add(kol)
            Next
            Dim idxKol = 0
            If Not String.IsNullOrEmpty(styl.KolumnaEtykiety) Then
                For i = 1 To _cmbKolumnaEtykiet.Items.Count - 1
                    If String.Equals(Convert.ToString(_cmbKolumnaEtykiet.Items(i)), styl.KolumnaEtykiety, StringComparison.OrdinalIgnoreCase) Then
                        idxKol = i
                        Exit For
                    End If
                Next
            End If
            _cmbKolumnaEtykiet.SelectedIndex = idxKol
            _nudRozmiarCzcionki.Value = Math.Max(_nudRozmiarCzcionki.Minimum, Math.Min(_nudRozmiarCzcionki.Maximum, CDec(styl.RozmiarCzcionkiPt)))
            _chkObwodkaTekstu.Checked = styl.ObwodkaTekstu
            OdswiezStanKontrolekEtykiet(w)
        Finally
            _ustawiamKontrolki = False
        End Try
        OdswiezPodglad()
    End Sub

    Private Sub OdswiezStanKontrolekEtykiet(w As WarstwaWektorowa)
        Dim aktywne = (w IsNot Nothing AndAlso _chkPokazujEtykiety.Checked)
        _cmbKolumnaEtykiet.Enabled = aktywne
        _nudRozmiarCzcionki.Enabled = aktywne
        _chkObwodkaTekstu.Enabled = aktywne
    End Sub

    Private Function WybierzKolor(aktualny As Color, zachowajAlfe As Boolean) As Color?
        Using dlg As New ColorDialog With {.Color = Color.FromArgb(255, aktualny), .FullOpen = True}
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return Nothing
            Return If(zachowajAlfe, Color.FromArgb(aktualny.A, dlg.Color), Color.FromArgb(255, dlg.Color))
        End Using
    End Function

    Private Shared Sub UstawPrzyciskKoloru(btn As Button, kolor As Color)
        Dim kryjacy = Color.FromArgb(255, kolor)
        btn.BackColor = kryjacy
        Dim jasnosc = 0.299 * kryjacy.R + 0.587 * kryjacy.G + 0.114 * kryjacy.B
        btn.ForeColor = If(jasnosc > 140, Color.Black, Color.White)
        btn.FlatStyle = FlatStyle.Flat
        btn.FlatAppearance.BorderColor = StylOkien.RamkaKarty
    End Sub

    Private Sub OdswiezPodglad()
        Dim szer = Math.Max(240, _picPodglad.ClientSize.Width)
        Dim wys = Math.Max(70, _picPodglad.ClientSize.Height)
        Dim bmp As New Bitmap(szer, wys)
        Using g = Graphics.FromImage(bmp)
            g.Clear(Color.FromArgb(247, 249, 245))
            ' Delikatna siatka kartograficzna w tle podglądu
            Using pSiatka As New Pen(Color.FromArgb(224, 232, 224), 1.0F)
                For x = 24 To szer Step 32
                    g.DrawLine(pSiatka, x, 0, x, wys)
                Next
                For y = 18 To wys Step 24
                    g.DrawLine(pSiatka, 0, y, szer, y)
                Next
            End Using
        End Using

        Dim wybrana = WybranaWarstwa()
        If wybrana IsNot Nothing Then
            Dim zestawPodgladu As New ZestawNakladekWektorowych()
            Dim probka As New WarstwaWektorowa With {
                .Nazwa = wybrana.Nazwa,
                .Widoczna = True,
                .JestNotatkami = wybrana.JestNotatkami,
                .Styl = wybrana.Styl.Kopia()
            }
            Dim atrybuty As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            If Not String.IsNullOrEmpty(probka.Styl.KolumnaEtykiety) Then
                atrybuty(probka.Styl.KolumnaEtykiety) = "124/3"
            End If

            ' Syntetyczna próbka obiektów w układzie WGS84 odwzorowanym liniowo na bitmapę podglądu
            Dim minLon = 21.0, maxLon = 21.02, minLat = 52.0, maxLat = 52.01
            If wybrana.Poligony.Count > 0 OrElse (wybrana.Linie.Count = 0 AndAlso wybrana.Punkty.Count = 0) Then
                Dim obrys = {
                    New PunktGeo(52.002, 21.002),
                    New PunktGeo(52.0085, 21.002),
                    New PunktGeo(52.0085, 21.008),
                    New PunktGeo(52.002, 21.008),
                    New PunktGeo(52.002, 21.002)
                }
                probka.Poligony.Add(New PoligonWektorowy(obrys, Nothing, "124/3", Nothing, atrybuty))
            End If
            If wybrana.Linie.Count > 0 OrElse (wybrana.Poligony.Count = 0 AndAlso wybrana.Punkty.Count = 0) Then
                Dim trasa = {
                    New PunktGeo(52.0025, 21.0085),
                    New PunktGeo(52.007, 21.0115),
                    New PunktGeo(52.004, 21.0145),
                    New PunktGeo(52.008, 21.0175)
                }
                probka.Linie.Add(New LiniaWektorowa(trasa, "Szlak", Nothing, atrybuty))
            End If
            If wybrana.Punkty.Count > 0 OrElse (wybrana.Poligony.Count = 0 AndAlso wybrana.Linie.Count = 0) Then
                Dim tekstPoi = If(probka.JestNotatkami, "Notatka", "POI")
                Dim ikona = If(probka.JestNotatkami, IkonaPoi.Notatka, CType(Nothing, IkonaPoi?))
                probka.Punkty.Add(New PunktWektorowy(New PunktGeo(52.0055, 21.0155), tekstPoi, tekstPoi, ikona, Nothing, atrybuty))
            End If
            probka.PrzeliczAabb()
            zestawPodgladu.Warstwy.Add(probka)

            Dim zakres As New ZakresAABB(minLon, minLat, maxLon, maxLat)
            Dim naObraz As Func(Of PunktGeo, PointF) =
                Function(p As PunktGeo) As PointF
                    Dim px = CSng((p.Dlugosc - minLon) / (maxLon - minLon) * szer)
                    Dim py = CSng((maxLat - p.Szerokosc) / (maxLat - minLat) * wys)
                    Return New PointF(px, py)
                End Function
            RendererNakladekWektorowych.Naloz(bmp, zestawPodgladu, zakres, naObraz, skalaStylu:=1.0F, kontrolujKolizjeEtykiet:=True)
        End If

        Dim stary = _obrazPodgladu
        _obrazPodgladu = bmp
        _picPodglad.Image = bmp
        If stary IsNot Nothing Then stary.Dispose()
    End Sub
End Class

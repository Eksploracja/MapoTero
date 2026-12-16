'Copyright (C) <2015-2026>  pajakt, Kazimierz Niecikowski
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

Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>
''' Zunifikowany konwerter gotowych map z dysku (OziExplorer .map pojedynczo/hurtowo oraz GeoTIFF .tif/.tiff)
''' do formatów mobilnych (MBTiles, GeoPackage, SQLiteDB, OruxMaps) i urządzeń Garmin (KMZ, JNX),
''' z podglądem korekty obrazu i bezpośrednim przesłaniem wyniku.
''' </summary>
Public Class FormKonwerterMapy
    Inherits Form

    Private _typZrodla As TypZrodlaKonwertera = TypZrodlaKonwertera.Brak
    Private _ozi As PlikKalibracjiOzi
    Private ReadOnly _plikiWsadowe As New List(Of String)()
    Private _sciezkaTif As String = String.Empty
    Private _ostatniWynik As String = String.Empty
    Private _cts As CancellationTokenSource
    Private _zamknijPoZakonczeniu As Boolean
    Private _wTrakcieAktualizacji As Boolean
    Private _opcjeKorekty As OpcjeKorekcjiMip

    Private _fBold As Font
    Private _fMaly As Font
    Private _toolTip As ToolTip

    ' Sekcja 1: Źródło
    Private _grpZrodlo As GroupBox
    Private _txtZrodlo As TextBox
    Private _btnWybierzPlik As Button
    Private _btnWybierzFolder As Button
    Private _pnlPusteZrodlo As Panel
    Private _pnlOziObraz As Panel
    Private _txtObrazOzi As TextBox
    Private _btnWybierzObraz As Button
    Private _pnlGeoTiffCrs As Panel
    Private _cmbUkladCrs As ComboBox
    Private _lblCrsStatus As Label
    Private _lblInfo1 As Label
    Private _lblInfo2 As Label
    Private _lblInfo3 As Label
    Private _lblInfo4 As Label

    ' Sekcja 2: Format docelowy
    Private _grpFormat As GroupBox
    Private _rbMbtiles As RadioButton
    Private _rbGeoPackage As RadioButton
    Private _rbSqlitedb As RadioButton
    Private _rbKmz As RadioButton
    Private _rbJnx As RadioButton
    Private _rbOruxMaps As RadioButton
    Private _lblOpisFormatu As Label

    ' Sekcja 3: Opcje
    Private _grpOpcje As GroupBox
    Private _nudJakosc As NumericUpDown
    Private _pnlZoomGeoTiff As Panel
    Private _nudZoomOd As NumericUpDown
    Private _nudZoomDo As NumericUpDown
    Private _pnlOpcjeGarmin As Panel
    Private _lblKolejnosc As Label
    Private _nudKolejnosc As NumericUpDown
    Private _chkPodzialKmz As CheckBox
    Private _chkKorekta As CheckBox
    Private _btnKorekta As Button
    Private _lblProfilKorekty As Label

    ' Sekcja 4: Postęp i wynik
    Private _grpWynik As GroupBox
    Private _prgPostep As ProgressBar
    Private _lblStatus As Label
    Private _btnWyslij As Button
    Private _btnPokazWFolderze As Button

    ' Dolny pasek
    Private _btnKonwertuj As Button
    Private _btnZamknij As Button

    Public Sub New()
        ZbudujUklad()
        _opcjeKorekty = Ustawienia.OpcjeKorekty()
        _wTrakcieAktualizacji = True
        _chkKorekta.Checked = _opcjeKorekty.Wlaczona
        _wTrakcieAktualizacji = False
        OdswiezStanKorekty()
        OdswiezWidocznoscOpcji()
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        PomocProgramu.DodajPrzyciskPomocy(Me, TematPomocy.KonwerterMapy, 12, 522)
        PomocProgramu.DopasujDoEkranu(Me)
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If _cts IsNot Nothing Then
            _cts.Cancel()
            _zamknijPoZakonczeniu = True
            _btnZamknij.Enabled = False
            _lblStatus.ForeColor = SystemColors.ControlText
            _lblStatus.Text = "Trwa przerywanie operacji…"
            e.Cancel = True
            Return
        End If
        MyBase.OnFormClosing(e)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _fBold?.Dispose()
            _fMaly?.Dispose()
            _toolTip?.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    ''' <summary>Wczytuje pojedynczy plik kalibracji OziExplorer (.map) albo GeoTIFF (.tif).</summary>
    Public Sub OtworzZPlikiem(sciezka As String)
        If String.IsNullOrWhiteSpace(sciezka) Then Return
        WczytajZeSciezek({sciezka})
    End Sub

    ''' <summary>Wczytuje listę plików kalibracji OziExplorer (.map) w trybie wsadowym.</summary>
    Public Sub OtworzWsadowo(plikiMap As IEnumerable(Of String))
        If plikiMap Is Nothing Then Return
        WczytajZeSciezek(plikiMap)
    End Sub

    ''' <summary>Rozpoznaje przekazane pliki lub foldery (.map pojedynczo/hurtowo albo GeoTIFF) i wczytuje źródło.</summary>
    Public Sub WczytajZeSciezek(sciezki As IEnumerable(Of String))
        Dim wynik = OpcjeKonwerteraMapy.RozpoznajWejscie(
            sciezki,
            AddressOf KonwerterOzi.ZnajdzPlikiMapWFolderze,
            AddressOf KonwerterGeoTiff.ZnajdzPlikiGeoTiffWFolderze)

        Select Case wynik.Typ
            Case TypZrodlaKonwertera.OziWsadowy
                ZaladujOziWsadowo(wynik.Pliki)
            Case TypZrodlaKonwertera.OziPojedynczy
                ZaladujOziPojedynczy(wynik.Pliki(0))
            Case TypZrodlaKonwertera.GeoTiff
                ZaladujGeoTiff(wynik.Pliki(0), wynik.KomunikatBledu)
            Case Else
                _lblStatus.ForeColor = StylOkien.OstrzezenieTekst
                _lblStatus.Text = "Nie znaleziono obsługiwanych plików (.map ani .tif)."
        End Select
    End Sub

    Private Sub ZbudujUklad()
        SuspendLayout()

        Me.Text = "Konwertuj mapę z dysku (OziExplorer, GeoTIFF)"
        Me.FormBorderStyle = FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.StartPosition = FormStartPosition.CenterParent
        Me.BackColor = SystemColors.Control
        Me.ForeColor = SystemColors.ControlText
        Me.AllowDrop = True

        _fBold = New Font(Me.Font, FontStyle.Bold)
        _fMaly = New Font(Me.Font.FontFamily, Math.Max(7.0!, Me.Font.Size - 0.75!), FontStyle.Regular)
        _toolTip = New ToolTip() With {.InitialDelay = 450, .ReshowDelay = 300, .AutoPopDelay = 15000}

        ' --- Sekcja 1: Źródło ---
        _grpZrodlo = New GroupBox With {
            .Name = "grpZrodlo",
            .Text = "Mapa źródłowa",
            .Location = New Point(12, 8),
            .Size = New Size(596, 174)
        }
        _txtZrodlo = New TextBox With {
            .Name = "txtZrodlo",
            .Location = New Point(10, 22),
            .Size = New Size(376, 21),
            .ReadOnly = True,
            .PlaceholderText = "Wskaż plik .map lub .tif albo przeciągnij go na okno..."
        }
        _btnWybierzPlik = New Button With {
            .Name = "btnWybierzPlik",
            .Text = "Plik…",
            .Location = New Point(392, 20),
            .Size = New Size(86, 24),
            .UseVisualStyleBackColor = True
        }
        _btnWybierzFolder = New Button With {
            .Name = "btnWybierzFolder",
            .Text = "Folder .map…",
            .Location = New Point(484, 20),
            .Size = New Size(102, 24),
            .UseVisualStyleBackColor = True
        }
        _toolTip.SetToolTip(_btnWybierzPlik, "Wybierz plik kalibracji OziExplorer (.map), wiele plików .map lub plik GeoTIFF (.tif)")
        _toolTip.SetToolTip(_btnWybierzFolder, "Wyszukaj wszystkie pliki kalibracji .map w wybranym folderze (tryb hurtowy)")

        ' Wiersz 2 adaptacyjny (tylko jeden z paneli widoczny)
        _pnlPusteZrodlo = New Panel With {.Location = New Point(10, 50), .Size = New Size(576, 26), .Visible = True}
        Dim lblWskazowka As New Label With {
            .Location = New Point(0, 5),
            .Size = New Size(576, 17),
            .ForeColor = SystemColors.ControlDarkDark,
            .Text = "Obsługiwane formaty wejściowe: skany OziExplorer (.map + JPG/PNG, także hurtowo) oraz GeoTIFF (.tif)."
        }
        _pnlPusteZrodlo.Controls.Add(lblWskazowka)

        _pnlOziObraz = New Panel With {.Location = New Point(10, 50), .Size = New Size(576, 26), .Visible = False}
        Dim lblObraz As New Label With {.Text = "Obraz:", .AutoSize = True, .Location = New Point(0, 5)}
        _txtObrazOzi = New TextBox With {.Name = "txtObrazOzi", .Location = New Point(52, 2), .Size = New Size(430, 21), .ReadOnly = True}
        _btnWybierzObraz = New Button With {.Name = "btnWybierzObraz", .Text = "Zmień…", .Location = New Point(488, 0), .Size = New Size(88, 24), .UseVisualStyleBackColor = True}
        _pnlOziObraz.Controls.AddRange({lblObraz, _txtObrazOzi, _btnWybierzObraz})

        _pnlGeoTiffCrs = New Panel With {.Location = New Point(10, 50), .Size = New Size(576, 26), .Visible = False}
        Dim lblUklad As New Label With {.Text = "Układ:", .AutoSize = True, .Location = New Point(0, 5)}
        _cmbUkladCrs = New ComboBox With {.Name = "cmbUkladCrs", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(52, 2), .Size = New Size(210, 21)}
        _lblCrsStatus = New Label With {.Name = "lblCrsStatus", .Location = New Point(268, 5), .Size = New Size(308, 17), .AutoEllipsis = True}
        _pnlGeoTiffCrs.Controls.AddRange({lblUklad, _cmbUkladCrs, _lblCrsStatus})

        _lblInfo1 = New Label With {.Name = "lblInfo1", .Location = New Point(10, 82), .Size = New Size(576, 17), .AutoEllipsis = True, .Font = _fBold, .Text = "Nie wybrano mapy źródłowej"}
        _lblInfo2 = New Label With {.Name = "lblInfo2", .Location = New Point(10, 103), .Size = New Size(576, 17), .AutoEllipsis = True}
        _lblInfo3 = New Label With {.Name = "lblInfo3", .Location = New Point(10, 124), .Size = New Size(576, 17), .AutoEllipsis = True}
        _lblInfo4 = New Label With {.Name = "lblInfo4", .Location = New Point(10, 145), .Size = New Size(576, 17), .AutoEllipsis = True, .ForeColor = SystemColors.ControlDarkDark}

        _grpZrodlo.Controls.AddRange({_txtZrodlo, _btnWybierzPlik, _btnWybierzFolder,
                                     _pnlPusteZrodlo, _pnlOziObraz, _pnlGeoTiffCrs,
                                     _lblInfo1, _lblInfo2, _lblInfo3, _lblInfo4})

        ' --- Sekcja 2: Format docelowy ---
        _grpFormat = New GroupBox With {
            .Name = "grpFormat",
            .Text = "Format docelowy",
            .Location = New Point(12, 190),
            .Size = New Size(596, 98)
        }
        _rbMbtiles = New RadioButton With {.Name = "rbMbtiles", .Text = "MBTiles (.mbtiles)", .Location = New Point(12, 21), .Size = New Size(188, 20), .Checked = True}
        _rbGeoPackage = New RadioButton With {.Name = "rbGeoPackage", .Text = "GeoPackage (.gpkg)", .Location = New Point(208, 21), .Size = New Size(188, 20)}
        _rbSqlitedb = New RadioButton With {.Name = "rbSqlitedb", .Text = "SQLiteDB (.sqlitedb)", .Location = New Point(404, 21), .Size = New Size(180, 20)}
        _rbKmz = New RadioButton With {.Name = "rbKmz", .Text = "Garmin KMZ (.kmz)", .Location = New Point(12, 46), .Size = New Size(188, 20)}
        _rbJnx = New RadioButton With {.Name = "rbJnx", .Text = "Garmin JNX (.jnx)", .Location = New Point(208, 46), .Size = New Size(188, 20)}
        _rbOruxMaps = New RadioButton With {.Name = "rbOruxMaps", .Text = "OruxMaps (folder)", .Location = New Point(404, 46), .Size = New Size(180, 20)}
        _lblOpisFormatu = New Label With {
            .Name = "lblOpisFormatu",
            .Location = New Point(12, 72),
            .Size = New Size(572, 18),
            .Font = _fMaly,
            .ForeColor = SystemColors.ControlDarkDark,
            .AutoEllipsis = True
        }
        _grpFormat.Controls.AddRange({_rbMbtiles, _rbGeoPackage, _rbSqlitedb, _rbKmz, _rbJnx, _rbOruxMaps, _lblOpisFormatu})

        ' --- Sekcja 3: Opcje konwersji i wygląd ---
        _grpOpcje = New GroupBox With {
            .Name = "grpOpcje",
            .Text = "Opcje konwersji i wygląd",
            .Location = New Point(12, 296),
            .Size = New Size(596, 124)
        }
        Dim lblJakosc As New Label With {.Text = "Jakość JPEG:", .AutoSize = True, .Location = New Point(12, 25)}
        _nudJakosc = New NumericUpDown With {.Name = "nudJakosc", .Location = New Point(96, 22), .Size = New Size(54, 21), .Minimum = 50, .Maximum = 100, .Value = 85}
        Dim lblProcent As New Label With {.Text = "%", .AutoSize = True, .Location = New Point(155, 25)}

        _pnlZoomGeoTiff = New Panel With {.Location = New Point(220, 19), .Size = New Size(364, 26), .Visible = False}
        Dim lblZoomOd As New Label With {.Text = "Powiększenia: od", .AutoSize = True, .Location = New Point(0, 6)}
        _nudZoomOd = New NumericUpDown With {.Name = "nudZoomOd", .Location = New Point(108, 3), .Size = New Size(48, 21), .Minimum = 1, .Maximum = 20, .Value = 11}
        Dim lblZoomDo As New Label With {.Text = "do", .AutoSize = True, .Location = New Point(164, 6)}
        _nudZoomDo = New NumericUpDown With {.Name = "nudZoomDo", .Location = New Point(188, 3), .Size = New Size(48, 21), .Minimum = 1, .Maximum = 20, .Value = 16}
        _pnlZoomGeoTiff.Controls.AddRange({lblZoomOd, _nudZoomOd, lblZoomDo, _nudZoomDo})

        _pnlOpcjeGarmin = New Panel With {.Location = New Point(12, 51), .Size = New Size(572, 26), .Visible = False}
        _lblKolejnosc = New Label With {.Text = "Kolejność rysowania (0–100):", .AutoSize = True, .Location = New Point(0, 6)}
        _nudKolejnosc = New NumericUpDown With {.Name = "nudKolejnosc", .Location = New Point(166, 3), .Size = New Size(54, 21), .Minimum = 0, .Maximum = 100, .Value = 50}
        _toolTip.SetToolTip(_nudKolejnosc, "Kolejność wyświetlania (drawOrder) w odbiornikach Garmin: 0–49 pod mapą bazową/drogami, 50 domyślna, 51–100 nad innymi mapami.")
        _chkPodzialKmz = New CheckBox With {.Name = "chkPodzialKmz", .Text = "Podziel na tomy po 100 kafli", .AutoSize = True, .Location = New Point(244, 5), .Checked = True}
        _pnlOpcjeGarmin.Controls.AddRange({_lblKolejnosc, _nudKolejnosc, _chkPodzialKmz})

        _chkKorekta = New CheckBox With {.Name = "chkKorekta", .Text = "Korekta obrazu", .AutoSize = True, .Location = New Point(12, 87)}
        _btnKorekta = New Button With {.Name = "btnKorekta", .Text = "Korekta obrazu…", .Location = New Point(128, 83), .Size = New Size(146, 25), .UseVisualStyleBackColor = True}
        _lblProfilKorekty = New Label With {
            .Name = "lblProfilKorekty",
            .Location = New Point(284, 88),
            .Size = New Size(300, 17),
            .Font = _fMaly,
            .ForeColor = SystemColors.ControlDarkDark,
            .AutoEllipsis = True
        }
        _grpOpcje.Controls.AddRange({lblJakosc, _nudJakosc, lblProcent, _pnlZoomGeoTiff, _pnlOpcjeGarmin,
                                    _chkKorekta, _btnKorekta, _lblProfilKorekty})

        ' --- Sekcja 4: Postęp i wynik ---
        _grpWynik = New GroupBox With {
            .Name = "grpWynik",
            .Text = "Postęp i wynik",
            .Location = New Point(12, 428),
            .Size = New Size(596, 82)
        }
        _prgPostep = New ProgressBar With {.Name = "prgPostep", .Location = New Point(10, 20), .Size = New Size(576, 16)}
        _lblStatus = New Label With {
            .Name = "lblStatus",
            .Location = New Point(10, 44),
            .Size = New Size(316, 28),
            .AutoEllipsis = True,
            .Text = "Wybierz mapę lub przeciągnij ją na okno."
        }
        _btnWyslij = New Button With {
            .Name = "btnWyslij",
            .Text = "Wyślij na telefon…",
            .Location = New Point(332, 44),
            .Size = New Size(148, 26),
            .Enabled = False,
            .UseVisualStyleBackColor = True
        }
        _btnPokazWFolderze = New Button With {
            .Name = "btnPokazWFolderze",
            .Text = "Pokaż w folderze",
            .Location = New Point(486, 44),
            .Size = New Size(100, 26),
            .Enabled = False,
            .UseVisualStyleBackColor = True
        }
        _grpWynik.Controls.AddRange({_prgPostep, _lblStatus, _btnWyslij, _btnPokazWFolderze})

        ' --- Dolny pasek ---
        _btnKonwertuj = New Button With {
            .Name = "btnKonwertuj",
            .Text = "Konwertuj i zapisz…",
            .Location = New Point(350, 520),
            .Size = New Size(164, 30),
            .Enabled = False,
            .Font = _fBold
        }
        StylOkien.StylDialogu(Me, _btnKonwertuj)

        _btnZamknij = New Button With {
            .Name = "btnZamknij",
            .Text = "Zamknij",
            .Location = New Point(520, 520),
            .Size = New Size(88, 30),
            .UseVisualStyleBackColor = True
        }

        Me.Controls.AddRange({_grpZrodlo, _grpFormat, _grpOpcje, _grpWynik, _btnKonwertuj, _btnZamknij})
        Me.AcceptButton = _btnKonwertuj
        Me.CancelButton = _btnZamknij
        Me.AutoScaleDimensions = New SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = AutoScaleMode.Font
        Me.ClientSize = New Size(620, 562)
        ResumeLayout(False)

        PodepnijZdarzenia()
    End Sub

    Private Sub PodepnijZdarzenia()
        AddHandler _btnWybierzPlik.Click, AddressOf WybierzPliki_Click
        AddHandler _btnWybierzFolder.Click, AddressOf WybierzFolder_Click
        AddHandler _btnWybierzObraz.Click, AddressOf WybierzObraz_Click
        For Each rb In {_rbMbtiles, _rbGeoPackage, _rbSqlitedb, _rbKmz, _rbJnx, _rbOruxMaps}
            AddHandler rb.CheckedChanged, AddressOf FormatZmieniony
        Next
        AddHandler _chkKorekta.CheckedChanged, AddressOf KorektaZmieniona
        AddHandler _btnKorekta.Click, AddressOf DostosujKorekte_Click
        AddHandler _btnKonwertuj.Click, AddressOf Konwertuj_Click
        AddHandler _btnPokazWFolderze.Click, AddressOf PokazWFolderze_Click
        AddHandler _btnWyslij.Click, AddressOf Wyslij_Click
        AddHandler _btnZamknij.Click, AddressOf Zamknij_Click
    End Sub

    Protected Overrides Sub OnDragEnter(drgevent As DragEventArgs)
        MyBase.OnDragEnter(drgevent)
        If _cts Is Nothing AndAlso drgevent.Data IsNot Nothing AndAlso drgevent.Data.GetDataPresent(DataFormats.FileDrop) Then
            Dim pliki = TryCast(drgevent.Data.GetData(DataFormats.FileDrop), String())
            If pliki IsNot Nothing AndAlso pliki.Length > 0 Then
                drgevent.Effect = DragDropEffects.Copy
                Return
            End If
        End If
        drgevent.Effect = DragDropEffects.None
    End Sub

    Protected Overrides Sub OnDragDrop(drgevent As DragEventArgs)
        MyBase.OnDragDrop(drgevent)
        If _cts IsNot Nothing OrElse drgevent.Data Is Nothing OrElse Not drgevent.Data.GetDataPresent(DataFormats.FileDrop) Then Return
        Dim pliki = TryCast(drgevent.Data.GetData(DataFormats.FileDrop), String())
        If pliki Is Nothing OrElse pliki.Length = 0 Then Return

        Dim przed = OpcjeKonwerteraMapy.RozpoznajWejscie(
            pliki,
            AddressOf KonwerterOzi.ZnajdzPlikiMapWFolderze,
            AddressOf KonwerterGeoTiff.ZnajdzPlikiGeoTiffWFolderze)
        If przed.Typ <> TypZrodlaKonwertera.Brak Then
            WczytajZeSciezek(pliki)
        ElseIf _typZrodla = TypZrodlaKonwertera.OziPojedynczy AndAlso _ozi IsNot Nothing AndAlso
               OpcjeKonwerteraMapy.CzyRozszerzenieObrazu(pliki(0)) Then
            UstawObrazOzi(pliki(0))
        Else
            _lblStatus.ForeColor = StylOkien.OstrzezenieTekst
            _lblStatus.Text = "Upuść plik .map, .tif lub folder z mapami .map."
        End If
    End Sub

    Private Sub WybierzPliki_Click(sender As Object, e As EventArgs)
        Using dlg As New OpenFileDialog With {
            .Title = "Wybierz mapę do konwersji",
            .Filter = "Mapy OziExplorer i GeoTIFF (*.map;*.tif;*.tiff;*.geotiff)|*.map;*.tif;*.tiff;*.geotiff|Kalibracja OziExplorer (*.map)|*.map|GeoTIFF (*.tif;*.tiff;*.geotiff)|*.tif;*.tiff;*.geotiff|Wszystkie pliki (*.*)|*.*",
            .Multiselect = True
        }
            If dlg.ShowDialog(Me) = DialogResult.OK AndAlso dlg.FileNames.Length > 0 Then
                WczytajZeSciezek(dlg.FileNames)
            End If
        End Using
    End Sub

    Private Sub WybierzFolder_Click(sender As Object, e As EventArgs)
        Using dlg As New FolderBrowserDialog With {
            .Description = "Wybierz folder zawierający pliki kalibracji OziExplorer (*.map).",
            .ShowNewFolderButton = False
        }
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim pliki = KonwerterOzi.ZnajdzPlikiMapWFolderze(dlg.SelectedPath)
                If pliki.Count = 0 Then
                    MessageBox.Show(Me, "W wybranym folderze nie znaleziono żadnych plików kalibracji OziExplorer (*.map).",
                                    "Brak plików kalibracji", MessageBoxButtons.OK, MessageBoxIcon.Information)
                ElseIf pliki.Count = 1 Then
                    ZaladujOziPojedynczy(pliki(0))
                Else
                    ZaladujOziWsadowo(pliki)
                End If
            End If
        End Using
    End Sub

    Private Sub WybierzObraz_Click(sender As Object, e As EventArgs)
        If _typZrodla <> TypZrodlaKonwertera.OziPojedynczy OrElse _ozi Is Nothing Then Return
        Using dlg As New OpenFileDialog With {
            .Title = "Wybierz plik obrazu mapy",
            .Filter = "Pliki graficzne (*.jpg;*.jpeg;*.png;*.tif;*.tiff;*.bmp)|*.jpg;*.jpeg;*.png;*.tif;*.tiff;*.bmp|Wszystkie pliki (*.*)|*.*"
        }
            If Not String.IsNullOrEmpty(_ozi.SciezkaMap) Then
                dlg.InitialDirectory = Path.GetDirectoryName(_ozi.SciezkaMap)
            End If
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                UstawObrazOzi(dlg.FileName)
            End If
        End Using
    End Sub

    Private Sub ZaladujOziPojedynczy(sciezka As String)
        _typZrodla = TypZrodlaKonwertera.OziPojedynczy
        _sciezkaTif = String.Empty
        _plikiWsadowe.Clear()
        _plikiWsadowe.Add(sciezka)
        WyczyscPoprzedniWynik()

        Try
            _ozi = PlikKalibracjiOzi.Wczytaj(sciezka)
            _txtZrodlo.Text = sciezka
            _txtObrazOzi.Text = _ozi.PlikObrazu
            OdswiezInformacjeOzi()
        Catch ex As Exception
            _ozi = Nothing
            _typZrodla = TypZrodlaKonwertera.Brak
            _btnKonwertuj.Enabled = False
            _lblStatus.ForeColor = StylOkien.BladTekst
            _lblStatus.Text = "Błąd odczytu pliku .map."
            MessageBox.Show(Me, "Nie udało się odczytać pliku kalibracji: " & OpisBledu.Z(ex),
                            "Błąd pliku kalibracji", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
        OdswiezPaneleZrodla()
        OdswiezWidocznoscOpcji()
    End Sub

    Private Sub UstawObrazOzi(sciezkaObrazu As String)
        If _ozi Is Nothing Then Return
        Try
            _ozi = PlikKalibracjiOzi.Wczytaj(_ozi.SciezkaMap, sciezkaObrazu)
            _txtObrazOzi.Text = sciezkaObrazu
            OdswiezInformacjeOzi()
        Catch ex As Exception
            MessageBox.Show(Me, "Błąd odczytu pliku obrazu: " & OpisBledu.Z(ex),
                            "Błąd obrazu", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub OdswiezInformacjeOzi()
        If _ozi Is Nothing Then
            _lblInfo1.Text = "Nie wybrano mapy źródłowej"
            _lblInfo2.Text = ""
            _lblInfo3.Text = ""
            _lblInfo4.Text = ""
            _btnKonwertuj.Enabled = False
            Return
        End If

        Dim ci = CultureInfo.InvariantCulture
        Dim tytul = If(String.IsNullOrEmpty(_ozi.Tytul), Path.GetFileNameWithoutExtension(_ozi.SciezkaMap), _ozi.Tytul)
        Dim korektaTekst = ""
        If Not _ozi.DatumObslugiwane Then
            korektaTekst = " (UWAGA: nieznany układ — możliwy błąd położenia)"
        ElseIf Not _ozi.Datum.ToUpperInvariant().Contains("WGS") Then
            korektaTekst = " (automatyczna transformacja do WGS84)"
        End If
        _lblInfo1.ForeColor = If(_ozi.DatumObslugiwane, SystemColors.ControlText, StylOkien.BladTekst)
        _lblInfo1.Text = $"{tytul}  |  Datum: {_ozi.Datum}{korektaTekst}"

        If _ozi.PlikObrazuIstnieje Then
            _txtObrazOzi.ForeColor = SystemColors.WindowText
            _lblInfo2.ForeColor = SystemColors.ControlText
            _lblInfo2.Text = String.Format(ci, "Wymiary rastra: {0} × {1} px (~{2:0.##} m/px)",
                                           _ozi.SzerokoscPx, _ozi.WysokoscPx, _ozi.RozdzielczoscMetrowNaPiksel)
            _btnKonwertuj.Enabled = True
            _lblStatus.ForeColor = SystemColors.ControlText
            _lblStatus.Text = If(_ozi.DuzyBladKalibracji,
                                 "Uwaga: punkty kalibracyjne mają duży błąd RMS.",
                                 "Kalibracja poprawna. Gotowy do konwersji.")
        Else
            _txtObrazOzi.ForeColor = StylOkien.BladTekst
            _lblInfo2.ForeColor = StylOkien.BladTekst
            _lblInfo2.Text = "Brak pliku obrazu na dysku — wskaż go przyciskiem Zmień…"
            _btnKonwertuj.Enabled = False
            _lblStatus.ForeColor = StylOkien.BladTekst
            _lblStatus.Text = "Wskaż plik obrazu mapy (JPG, PNG, TIF)."
        End If

        _lblInfo3.ForeColor = If(_ozi.DuzyBladKalibracji, StylOkien.BladTekst, SystemColors.ControlText)
        _lblInfo3.Text = String.Format(ci, "Punkty: {0} pkt{1}, błąd RMS: {2:0.0} m ({3})",
                                       _ozi.Punkty.Count,
                                       If(_ozi.PunktyWSiatce > 0, " (w siatce: " & _ozi.PunktyWSiatce & ")", ""),
                                       _ozi.Transformacja.BladRmsMetry,
                                       OpisModeluOzi(_ozi.Transformacja.Model))
        _lblInfo4.Text = String.Format(ci, "Zasięg WGS84: N {0:0.0000}°..{1:0.0000}°, E {2:0.0000}°..{3:0.0000}°",
                                       _ozi.ZasiegWgs84.Poludnie, _ozi.ZasiegWgs84.Polnoc,
                                       _ozi.ZasiegWgs84.Zachod, _ozi.ZasiegWgs84.Wschod)
        _btnKonwertuj.Text = "Konwertuj i zapisz…"
    End Sub

    Private Shared Function OpisModeluOzi(m As ModelKalibracji) As String
        Select Case m
            Case ModelKalibracji.Rzutowy : Return "model rzutowy"
            Case ModelKalibracji.Wielomian2 : Return "wielomian 2. stopnia"
            Case Else : Return "model afiniczny"
        End Select
    End Function

    Private Sub ZaladujOziWsadowo(pliki As IEnumerable(Of String))
        _typZrodla = TypZrodlaKonwertera.OziWsadowy
        _ozi = Nothing
        _sciezkaTif = String.Empty
        _plikiWsadowe.Clear()
        _plikiWsadowe.AddRange(pliki.Where(Function(p) Not String.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase))
        WyczyscPoprzedniWynik()

        If _plikiWsadowe.Count <= 1 Then
            If _plikiWsadowe.Count = 1 Then ZaladujOziPojedynczy(_plikiWsadowe(0))
            Return
        End If

        Dim zObrazem = 0
        Dim datums As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each p In _plikiWsadowe
            Try
                Dim o = PlikKalibracjiOzi.Wczytaj(p)
                If o.PlikObrazuIstnieje Then zObrazem += 1
                If Not String.IsNullOrEmpty(o.Datum) Then datums.Add(o.Datum)
            Catch
            End Try
        Next

        Dim folderGlowny = Path.GetDirectoryName(_plikiWsadowe(0))
        _txtZrodlo.Text = $"Kolejka wsadowa: {_plikiWsadowe.Count} plików .map ({folderGlowny})"
        _lblInfo1.ForeColor = SystemColors.ControlText
        _lblInfo1.Text = $"Tryb hurtowy: wybrano {_plikiWsadowe.Count} plików kalibracji .map"
        _lblInfo2.ForeColor = If(zObrazem = _plikiWsadowe.Count, SystemColors.ControlText, StylOkien.OstrzezenieTekst)
        _lblInfo2.Text = $"Mapy z dopasowanym obrazem: {zObrazem} z {_plikiWsadowe.Count} (brak obrazu: {_plikiWsadowe.Count - zObrazem})"
        _lblInfo3.ForeColor = SystemColors.ControlText
        _lblInfo3.Text = $"Układy / datum: {If(datums.Count > 0, String.Join(", ", datums), "WGS 84")}"
        _lblInfo4.Text = "Folder docelowy wskażesz po kliknięciu przycisku konwersji."

        _btnKonwertuj.Text = $"Konwertuj hurtowo ({zObrazem})…"
        _btnKonwertuj.Enabled = (zObrazem > 0)
        _lblStatus.ForeColor = SystemColors.ControlText
        _lblStatus.Text = $"Gotowy do konwersji hurtowej {zObrazem} map."
        OdswiezPaneleZrodla()
        OdswiezWidocznoscOpcji()
    End Sub

    Private Sub ZaladujGeoTiff(sciezka As String, Optional uwaga As String = "")
        WyczyscPoprzedniWynik()
        Try
            Using czytnik As New CzytnikGeoTiff(sciezka)
                _typZrodla = TypZrodlaKonwertera.GeoTiff
                _ozi = Nothing
                _plikiWsadowe.Clear()
                _sciezkaTif = sciezka
                _txtZrodlo.Text = sciezka

                Dim geo = czytnik.Georeferencja
                Dim mPerPx = Math.Sqrt(geo.A * geo.A + geo.D * geo.D)
                WyborUkladuGeoTiff.WypelnijListeCrs(_cmbUkladCrs, geo.KodEpsg, _lblCrsStatus)
                Dim wybranyCrs = TryCast(_cmbUkladCrs.SelectedItem, WyborUkladuGeoTiff.PozycjaCrs)
                Dim epsg = If(wybranyCrs IsNot Nothing, wybranyCrs.Epsg, If(geo.KodEpsg > 0, geo.KodEpsg, 2180))

                Dim p0 = geo.PikselNaWspolrzedne(0, 0)
                Dim p1 = geo.PikselNaWspolrzedne(czytnik.Szerokosc, czytnik.Wysokosc)
                Dim mPerPxMetry = mPerPx
                If epsg = 4326 Then
                    Dim mSz As Double, mDl As Double
                    Georeferencja.MetrowNaStopien((p0.Y + p1.Y) / 2.0, mSz, mDl)
                    mPerPxMetry = Math.Sqrt((geo.A * mDl) ^ 2 + (geo.D * mSz) ^ 2)
                End If

                Dim zoom = OpcjeKonwerteraMapy.DomyslnyZakresZoomGeoTiff(mPerPxMetry)
                _nudZoomDo.Value = zoom.ZoomDo
                _nudZoomOd.Value = zoom.ZoomOd

                _lblInfo1.ForeColor = SystemColors.ControlText
                _lblInfo1.Text = $"GeoTIFF: {Path.GetFileName(sciezka)}  ({If(czytnik.CzyKafelkowany, "kafelkowany", "pasy")})"
                _lblInfo2.ForeColor = SystemColors.ControlText
                _lblInfo2.Text = String.Format(CultureInfo.InvariantCulture, "Wymiary rastra: {0} × {1} px ({2})",
                                               czytnik.Szerokosc, czytnik.Wysokosc,
                                               If(mPerPxMetry > 0, $"~{mPerPxMetry:0.##} m/px", "skala nieokreślona"))
                _lblInfo3.ForeColor = SystemColors.ControlText
                _lblInfo3.Text = $"Źródło georeferencji: {If(String.IsNullOrEmpty(geo.ZrodloGeoreferencji), "nagłówek TIFF / world file", geo.ZrodloGeoreferencji)}"
                _lblInfo4.Text = String.Format(CultureInfo.InvariantCulture, "Zasięg w układzie: ({0:0.0}, {1:0.0}) .. ({2:0.0}, {3:0.0})",
                                               p0.X, p0.Y, p1.X, p1.Y)

                _btnKonwertuj.Text = "Konwertuj i zapisz…"
                _btnKonwertuj.Enabled = True
                If Not String.IsNullOrEmpty(uwaga) Then
                    _lblStatus.ForeColor = StylOkien.OstrzezenieTekst
                    _lblStatus.Text = uwaga
                Else
                    _lblStatus.ForeColor = SystemColors.ControlText
                    _lblStatus.Text = "Plik GeoTIFF gotowy do konwersji."
                End If
            End Using
        Catch ex As GeoTiffWysokosciowyException
            _typZrodla = TypZrodlaKonwertera.Brak
            _sciezkaTif = String.Empty
            _btnKonwertuj.Enabled = False
            _lblStatus.ForeColor = StylOkien.OstrzezenieTekst
            _lblStatus.Text = "Plik NMT/DEM nie zawiera obrazu mapy."
            MessageBox.Show(Me, "Wskazany plik GeoTIFF to numeryczny model terenu (NMT/DEM), a nie mapa rastrowa." & vbCrLf & ex.Message,
                            "Plik NMT/DEM", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Catch ex As Exception
            _typZrodla = TypZrodlaKonwertera.Brak
            _sciezkaTif = String.Empty
            _btnKonwertuj.Enabled = False
            _lblStatus.ForeColor = StylOkien.BladTekst
            _lblStatus.Text = "Nie udało się odczytać pliku GeoTIFF."
            MessageBox.Show(Me, "Nie udało się odczytać pliku GeoTIFF:" & vbCrLf & OpisBledu.Z(ex),
                            "Błąd odczytu", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
        OdswiezPaneleZrodla()
        OdswiezWidocznoscOpcji()
    End Sub

    Private Sub OdswiezPaneleZrodla()
        _pnlPusteZrodlo.Visible = (_typZrodla = TypZrodlaKonwertera.Brak OrElse _typZrodla = TypZrodlaKonwertera.OziWsadowy)
        _pnlOziObraz.Visible = (_typZrodla = TypZrodlaKonwertera.OziPojedynczy)
        _pnlGeoTiffCrs.Visible = (_typZrodla = TypZrodlaKonwertera.GeoTiff)
    End Sub

    Private Function WybranyRodzaj() As RodzajEksportu
        If _rbGeoPackage.Checked Then Return RodzajEksportu.GeoPackage
        If _rbSqlitedb.Checked Then Return RodzajEksportu.SQLiteDB
        If _rbKmz.Checked Then Return RodzajEksportu.Kmz
        If _rbJnx.Checked Then Return RodzajEksportu.Jnx
        If _rbOruxMaps.Checked Then Return RodzajEksportu.OruxMaps
        Return RodzajEksportu.MBTiles
    End Function

    Private Shared Function NaFormatOzi(rodzaj As RodzajEksportu) As FormatKonwersjiOzi
        Select Case rodzaj
            Case RodzajEksportu.Jnx : Return FormatKonwersjiOzi.Jnx
            Case RodzajEksportu.Kmz, RodzajEksportu.KmzGarmin : Return FormatKonwersjiOzi.Kmz
            Case RodzajEksportu.SQLiteDB : Return FormatKonwersjiOzi.SQLiteDB
            Case RodzajEksportu.OruxMaps : Return FormatKonwersjiOzi.OruxMaps
            Case RodzajEksportu.GeoPackage : Return FormatKonwersjiOzi.GeoPackage
            Case Else : Return FormatKonwersjiOzi.Mbtiles
        End Select
    End Function

    Private Sub FormatZmieniony(sender As Object, e As EventArgs)
        OdswiezWidocznoscOpcji()
    End Sub

    Private Sub OdswiezWidocznoscOpcji()
        Dim rodzaj = WybranyRodzaj()
        Dim rodzajDoOpisu = If(rodzaj = RodzajEksportu.Kmz, RodzajEksportu.KmzGarmin, rodzaj)
        _lblOpisFormatu.Text = OpcjeEksportuUi.OpisFormatu(rodzajDoOpisu).Wskazowka

        _pnlZoomGeoTiff.Visible = OpcjeKonwerteraMapy.CzyPokazacZakresZoom(rodzaj, _typZrodla)
        Dim pokazKolejnosc = OpcjeKonwerteraMapy.CzyPokazacKolejnoscGarmin(rodzaj)
        Dim pokazPodzial = OpcjeKonwerteraMapy.CzyPokazacPodzialKmz(rodzaj)
        _pnlOpcjeGarmin.Visible = pokazKolejnosc OrElse pokazPodzial
        _lblKolejnosc.Visible = pokazKolejnosc
        _nudKolejnosc.Visible = pokazKolejnosc
        _chkPodzialKmz.Visible = pokazPodzial
    End Sub

    Private Sub KorektaZmieniona(sender As Object, e As EventArgs)
        If _wTrakcieAktualizacji Then Return
        _opcjeKorekty.Wlaczona = _chkKorekta.Checked
        If _chkKorekta.Checked AndAlso _opcjeKorekty.Profil = ProfilKorektyRastra.Brak Then
            _opcjeKorekty.UstawWgProfilu(ProfilKorektyRastra.GarminMip)
        End If
        OdswiezStanKorekty()
    End Sub

    Private Sub OdswiezStanKorekty()
        Dim wlaczona = _chkKorekta.Checked AndAlso _opcjeKorekty.Wlaczona
        _btnKorekta.Enabled = (_cts Is Nothing) AndAlso wlaczona
        If wlaczona Then
            _lblProfilKorekty.Text = "Profil: " & OpcjeKorekcjiMip.NazwaProfilu(_opcjeKorekty.Profil)
        Else
            _lblProfilKorekty.Text = "Brak zmian kolorów i ostrości"
        End If
    End Sub

    Private Sub DostosujKorekte_Click(sender As Object, e As EventArgs)
        If _typZrodla = TypZrodlaKonwertera.GeoTiff AndAlso File.Exists(_sciezkaTif) Then
            Using probka = KonwerterGeoTiff.PobierzProbkeGeoTiff(_sciezkaTif),
                  dlg As New FormPodgladMip(_opcjeKorekty, probka)
                ZastosujOknoKorekty(dlg)
            End Using
        Else
            Dim probkaSciezka = ZnajdzProbkeOzi()
            Using dlg As New FormPodgladMip(_opcjeKorekty, probkaSciezka)
                ZastosujOknoKorekty(dlg)
            End Using
        End If
    End Sub

    Private Sub ZastosujOknoKorekty(dlg As FormPodgladMip)
        If dlg.ShowDialog(Me) = DialogResult.OK Then
            _wTrakcieAktualizacji = True
            _opcjeKorekty = dlg.Opcje.Kopia()
            _chkKorekta.Checked = _opcjeKorekty.Wlaczona
            _wTrakcieAktualizacji = False
            OdswiezStanKorekty()
        End If
    End Sub

    Private Function ZnajdzProbkeOzi() As String
        If _typZrodla = TypZrodlaKonwertera.OziPojedynczy AndAlso _ozi IsNot Nothing AndAlso _ozi.PlikObrazuIstnieje Then
            Return _ozi.PlikObrazu
        End If
        If _typZrodla = TypZrodlaKonwertera.OziWsadowy Then
            For Each p In _plikiWsadowe
                Try
                    Dim o = PlikKalibracjiOzi.Wczytaj(p)
                    If o.PlikObrazuIstnieje Then Return o.PlikObrazu
                Catch
                End Try
            Next
        End If
        Return String.Empty
    End Function

    Private Function KorektaDoKonwersji() As OpcjeKorekcjiMip
        Return If(_chkKorekta.Checked AndAlso _opcjeKorekty.Wlaczona, _opcjeKorekty.Kopia(), Nothing)
    End Function

    Private Async Sub Konwertuj_Click(sender As Object, e As EventArgs)
        Select Case _typZrodla
            Case TypZrodlaKonwertera.OziPojedynczy
                Await KonwertujOziPojedynczyAsync()
            Case TypZrodlaKonwertera.OziWsadowy
                Await KonwertujOziWsadowoAsync()
            Case TypZrodlaKonwertera.GeoTiff
                Await KonwertujGeoTiffAsync()
        End Select
    End Sub

    Private Function WybierzCelZapisu(rodzaj As RodzajEksportu, domyslnyFolder As String, domyslnaNazwa As String) As String
        If rodzaj = RodzajEksportu.OruxMaps Then
            Using dlg As New FolderBrowserDialog With {
                .Description = "Wybierz folder docelowy dla mapy OruxMaps.",
                .SelectedPath = domyslnyFolder
            }
                If dlg.ShowDialog(Me) <> DialogResult.OK Then Return String.Empty
                Dim cel = Path.Combine(dlg.SelectedPath, domyslnaNazwa)
                If Directory.Exists(cel) AndAlso Directory.EnumerateFileSystemEntries(cel).Any() Then
                    Dim odp = MessageBox.Show(Me, "Folder mapy OruxMaps już istnieje i zawiera pliki:" & vbCrLf & cel & vbCrLf & vbCrLf &
                                              "Czy chcesz go nadpisać?", "Folder już istnieje",
                                              MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
                    If odp <> DialogResult.Yes Then Return String.Empty
                End If
                Return cel
            End Using
        End If

        Dim ext = OpcjeKonwerteraMapy.RozszerzenieWyjsciowe(rodzaj)
        Using dlg As New SaveFileDialog With {
            .InitialDirectory = domyslnyFolder,
            .Filter = OpcjeKonwerteraMapy.FiltrZapisu(rodzaj),
            .DefaultExt = ext.TrimStart("."c),
            .FileName = domyslnaNazwa & ext
        }
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return String.Empty
            Return dlg.FileName
        End Using
    End Function

    Private Sub WyczyscPoprzedniWynik()
        _ostatniWynik = String.Empty
        _btnPokazWFolderze.Enabled = False
        _btnWyslij.Enabled = False
        _btnWyslij.Text = OpcjeEksportuUi.EtykietaWysylki(String.Empty)
        _prgPostep.Value = 0
    End Sub

    Private Sub UstawStanPracy(trwa As Boolean)
        _grpZrodlo.Enabled = Not trwa
        _grpFormat.Enabled = Not trwa
        _grpOpcje.Enabled = Not trwa
        _btnKonwertuj.Enabled = Not trwa AndAlso (_typZrodla <> TypZrodlaKonwertera.Brak)
        _btnKorekta.Enabled = Not trwa AndAlso _chkKorekta.Checked AndAlso _opcjeKorekty.Wlaczona
        If trwa Then
            _btnPokazWFolderze.Enabled = False
            _btnWyslij.Enabled = False
            _btnZamknij.Text = "Przerwij"
            _btnZamknij.DialogResult = DialogResult.None
        Else
            _btnZamknij.Text = "Zamknij"
            ' po „Przerwij” przycisk był wyłączany i nic go nie włączało, więc „Zamknij” i Esc nie działały (MT-079)
            _btnZamknij.Enabled = True
            OdswiezPrzyciskiWyniku()
        End If
    End Sub

    Private Function RozwiazCelWyniku() As String
        If String.IsNullOrEmpty(_ostatniWynik) Then Return String.Empty
        If File.Exists(_ostatniWynik) OrElse Directory.Exists(_ostatniWynik) Then Return _ostatniWynik
        If _ostatniWynik.EndsWith(".kmz", StringComparison.OrdinalIgnoreCase) Then
            Dim pierwszyTom = EksportMapy.IstniejaceTomyKmz(_ostatniWynik).FirstOrDefault()
            If Not String.IsNullOrEmpty(pierwszyTom) AndAlso File.Exists(pierwszyTom) Then Return pierwszyTom
        End If
        Dim folder = Path.GetDirectoryName(_ostatniWynik)
        If Not String.IsNullOrEmpty(folder) AndAlso Directory.Exists(folder) Then Return folder
        Return String.Empty
    End Function

    Private Sub OdswiezPrzyciskiWyniku()
        Dim cel = RozwiazCelWyniku()
        _btnPokazWFolderze.Enabled = Not String.IsNullOrEmpty(cel)
        Dim czyPlik = Not String.IsNullOrEmpty(cel) AndAlso File.Exists(cel)
        _btnWyslij.Enabled = czyPlik
        _btnWyslij.Text = OpcjeEksportuUi.EtykietaWysylki(If(czyPlik, cel, String.Empty))
    End Sub

    Private Async Function KonwertujOziPojedynczyAsync() As Task
        If _ozi Is Nothing OrElse Not _ozi.PlikObrazuIstnieje Then Return
        Dim rodzaj = WybranyRodzaj()
        Dim sciezkaWyjscia = WybierzCelZapisu(rodzaj, Path.GetDirectoryName(_ozi.SciezkaMap), Path.GetFileNameWithoutExtension(_ozi.SciezkaMap))
        If String.IsNullOrEmpty(sciezkaWyjscia) Then Return

        Dim formatOzi = NaFormatOzi(rodzaj)
        Dim kolejnosc = CInt(_nudKolejnosc.Value)
        Dim jakosc = CInt(_nudJakosc.Value)
        Dim podzial = _chkPodzialKmz.Checked
        Dim korekta = KorektaDoKonwersji()

        _cts = New CancellationTokenSource()
        UstawStanPracy(True)
        _prgPostep.Value = 0
        _lblStatus.ForeColor = SystemColors.ControlText
        _lblStatus.Text = "Rozpoczynanie konwersji…"

        Dim postep As New Progress(Of Integer)(
            Sub(pct)
                If IsDisposed OrElse Disposing Then Return
                _prgPostep.Value = Math.Clamp(pct, 0, 100)
                _lblStatus.Text = $"Trwa konwersja kafli… {_prgPostep.Value}%"
            End Sub)

        Try
            Dim token = _cts.Token
            Await Task.Run(Sub() KonwerterOzi.Konwertuj(_ozi, formatOzi, sciezkaWyjscia, kolejnosc, jakosc, podzial, korekta, postep, token), token)
            If IsDisposed OrElse Disposing Then Return

            _ostatniWynik = sciezkaWyjscia
            Dim cel = RozwiazCelWyniku()
            FormEksport.OstatnieWyniki.Zapamietaj({cel})
            RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(cel, $"Konwerter ({rodzaj})")
            _prgPostep.Value = 100
            _lblStatus.ForeColor = StylOkien.SukcesTekst
            _lblStatus.Text = "Konwersja zakończona pomyślnie."
            If Not _zamknijPoZakonczeniu Then
                MessageBox.Show(Me, "Pomyślnie utworzono mapę:" & vbCrLf & If(String.IsNullOrEmpty(cel), sciezkaWyjscia, cel),
                                "Konwersja zakończona", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        Catch ex As OperationCanceledException
            If Not IsDisposed AndAlso Not Disposing Then
                _prgPostep.Value = 0
                _lblStatus.ForeColor = SystemColors.ControlText
                _lblStatus.Text = "Konwersja została anulowana."
            End If
        Catch ex As Exception
            If Not IsDisposed AndAlso Not Disposing Then
                _lblStatus.ForeColor = StylOkien.BladTekst
                _lblStatus.Text = "Błąd: " & OpisBledu.Z(ex)
                If Not _zamknijPoZakonczeniu Then
                    MessageBox.Show(Me, "Wystąpił błąd podczas konwersji:" & vbCrLf & OpisBledu.Z(ex),
                                    "Błąd konwersji", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            End If
        Finally
            _cts?.Dispose()
            _cts = Nothing
            If Not IsDisposed AndAlso Not Disposing Then
                UstawStanPracy(False)
                If _zamknijPoZakonczeniu Then Close()
            End If
        End Try
    End Function

    Private Async Function KonwertujOziWsadowoAsync() As Task
        If _plikiWsadowe.Count = 0 Then Return
        Dim folderWyjsciowy As String
        Using dlg As New FolderBrowserDialog With {
            .Description = "Wybierz folder docelowy dla skonwertowanych map.",
            .SelectedPath = Path.GetDirectoryName(_plikiWsadowe(0))
        }
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            folderWyjsciowy = dlg.SelectedPath
        End Using

        Dim formatOzi = NaFormatOzi(WybranyRodzaj())
        Dim kolejnosc = CInt(_nudKolejnosc.Value)
        Dim jakosc = CInt(_nudJakosc.Value)
        Dim podzial = _chkPodzialKmz.Checked
        Dim korekta = KorektaDoKonwersji()

        _cts = New CancellationTokenSource()
        UstawStanPracy(True)
        _prgPostep.Value = 0
        _lblStatus.ForeColor = SystemColors.ControlText
        _lblStatus.Text = "Rozpoczynanie konwersji hurtowej..."

        Dim postep As New Progress(Of RaportPostepuWsadowego)(
            Sub(r)
                If IsDisposed OrElse Disposing Then Return
                _prgPostep.Value = Math.Clamp(r.ProcentCalkowity, 0, 100)
                _lblStatus.Text = r.StatusTekst
            End Sub)

        Try
            Dim token = _cts.Token
            Dim wynik As WynikKonwersjiWsadowej = Nothing
            Await Task.Run(Function()
                               wynik = KonwerterOzi.KonwertujWsadowo(_plikiWsadowe, folderWyjsciowy, formatOzi, kolejnosc, jakosc, podzial, postep, token, korekta)
                               Return wynik
                           End Function, token)
            If IsDisposed OrElse Disposing Then Return

            _ostatniWynik = If(wynik.WygenerowanePliki.Count = 1, wynik.WygenerowanePliki(0), folderWyjsciowy)
            If wynik.WygenerowanePliki.Count = 1 AndAlso File.Exists(wynik.WygenerowanePliki(0)) Then
                FormEksport.OstatnieWyniki.Zapamietaj(wynik.WygenerowanePliki)
            End If
            RejestrPowiazanEksportow.ZarejestrujOperacjeGlobalnie(wynik.WygenerowanePliki, $"Konwerter ({formatOzi})", Guid.NewGuid().ToString("N"))
            _prgPostep.Value = 100
            _lblStatus.ForeColor = If(wynik.Bledy.Count = 0, StylOkien.SukcesTekst, StylOkien.OstrzezenieTekst)
            _lblStatus.Text = $"Zakończono: pomyślnie {wynik.Sukcesy} z {wynik.LaczniePlikow} map."

            Dim msg = $"Konwersja wsadowa zakończona!" & vbCrLf & vbCrLf &
                      $"Przetworzono pomyślnie: {wynik.Sukcesy} z {wynik.LaczniePlikow} map." & vbCrLf &
                      $"Folder docelowy:" & vbCrLf & folderWyjsciowy
            If wynik.Bledy.Count > 0 Then
                msg &= vbCrLf & vbCrLf & $"Uwagi i pominięte pliki ({wynik.Bledy.Count}):" & vbCrLf &
                       String.Join(vbCrLf, wynik.Bledy.Take(10))
                If wynik.Bledy.Count > 10 Then msg &= vbCrLf & $"…oraz {wynik.Bledy.Count - 10} kolejnych."
            End If
            If Not _zamknijPoZakonczeniu Then
                MessageBox.Show(Me, msg, "Konwersja wsadowa zakończona", MessageBoxButtons.OK,
                                If(wynik.Bledy.Count > 0, MessageBoxIcon.Warning, MessageBoxIcon.Information))
            End If
        Catch ex As OperationCanceledException
            If Not IsDisposed AndAlso Not Disposing Then
                _prgPostep.Value = 0
                _lblStatus.ForeColor = SystemColors.ControlText
                _lblStatus.Text = "Konwersja hurtowa została anulowana."
            End If
        Catch ex As Exception
            If Not IsDisposed AndAlso Not Disposing Then
                _lblStatus.ForeColor = StylOkien.BladTekst
                _lblStatus.Text = "Błąd: " & OpisBledu.Z(ex)
                If Not _zamknijPoZakonczeniu Then
                    MessageBox.Show(Me, "Wystąpił błąd podczas konwersji hurtowej:" & vbCrLf & OpisBledu.Z(ex),
                                    "Błąd konwersji", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            End If
        Finally
            _cts?.Dispose()
            _cts = Nothing
            If Not IsDisposed AndAlso Not Disposing Then
                UstawStanPracy(False)
                If _zamknijPoZakonczeniu Then Close()
            End If
        End Try
    End Function

    Private Async Function KonwertujGeoTiffAsync() As Task
        If String.IsNullOrEmpty(_sciezkaTif) OrElse Not File.Exists(_sciezkaTif) Then Return
        Dim rodzaj = WybranyRodzaj()
        Dim sciezkaWyjscia = WybierzCelZapisu(rodzaj, Path.GetDirectoryName(_sciezkaTif), Path.GetFileNameWithoutExtension(_sciezkaTif))
        If String.IsNullOrEmpty(sciezkaWyjscia) Then Return

        Dim wybranyCrs = TryCast(_cmbUkladCrs.SelectedItem, WyborUkladuGeoTiff.PozycjaCrs)
        Dim epsg = If(wybranyCrs IsNot Nothing, wybranyCrs.Epsg, 2180)
        Dim z1 = CInt(_nudZoomOd.Value)
        Dim z2 = CInt(_nudZoomDo.Value)
        Dim zOd = Math.Min(z1, z2)
        Dim zDo = Math.Max(z1, z2)
        Dim jakosc = CInt(_nudJakosc.Value)
        Dim podzial = _chkPodzialKmz.Checked
        Dim kolejnosc = CInt(_nudKolejnosc.Value)
        Dim korekta = KorektaDoKonwersji()

        _cts = New CancellationTokenSource()
        UstawStanPracy(True)
        _prgPostep.Value = 0
        _lblStatus.ForeColor = SystemColors.ControlText
        _lblStatus.Text = "Rozpoczynanie konwersji GeoTIFF..."

        Dim postep As New Progress(Of Integer)(
            Sub(p)
                If IsDisposed OrElse Disposing Then Return
                _prgPostep.Value = Math.Clamp(p, 0, 100)
                _lblStatus.Text = $"Trwa konwersja GeoTIFF… {_prgPostep.Value}%"
            End Sub)

        Try
            Dim token = _cts.Token
            Await Task.Run(
                Sub()
                    KonwerterGeoTiff.KonwertujPlikGeoTiff(_sciezkaTif, sciezkaWyjscia, rodzaj, epsg,
                                                          zOd, zDo, jakosc, podzial, postep, token,
                                                          korekta, kolejnosc)
                End Sub, token)
            If IsDisposed OrElse Disposing Then Return

            _ostatniWynik = sciezkaWyjscia
            Dim cel = RozwiazCelWyniku()
            FormEksport.OstatnieWyniki.Zapamietaj({cel})
            RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(cel, $"Konwerter GeoTIFF ({rodzaj})")
            _prgPostep.Value = 100
            _lblStatus.ForeColor = StylOkien.SukcesTekst
            _lblStatus.Text = "Konwersja zakończona pomyślnie."
            If Not _zamknijPoZakonczeniu Then
                MessageBox.Show(Me, "Konwersja pliku GeoTIFF została zakończona." & vbCrLf & vbCrLf &
                                "Wynik:" & vbCrLf & If(String.IsNullOrEmpty(cel), sciezkaWyjscia, cel),
                                "Konwersja zakończona", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        Catch ex As OperationCanceledException
            If Not IsDisposed AndAlso Not Disposing Then
                _prgPostep.Value = 0
                _lblStatus.ForeColor = SystemColors.ControlText
                _lblStatus.Text = "Konwersja została anulowana."
            End If
        Catch ex As Exception
            If Not IsDisposed AndAlso Not Disposing Then
                _lblStatus.ForeColor = StylOkien.BladTekst
                _lblStatus.Text = "Błąd: " & OpisBledu.Z(ex)
                If Not _zamknijPoZakonczeniu Then
                    MessageBox.Show(Me, "Wystąpił błąd podczas konwersji:" & vbCrLf & OpisBledu.Z(ex),
                                    "Błąd konwersji", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            End If
        Finally
            _cts?.Dispose()
            _cts = Nothing
            If Not IsDisposed AndAlso Not Disposing Then
                UstawStanPracy(False)
                If _zamknijPoZakonczeniu Then Close()
            End If
        End Try
    End Function

    Private Sub PokazWFolderze_Click(sender As Object, e As EventArgs)
        Dim cel = RozwiazCelWyniku()
        If String.IsNullOrEmpty(cel) Then Return
        Try
            If Directory.Exists(cel) Then
                Process.Start(New ProcessStartInfo("explorer.exe", """" & cel & """") With {.UseShellExecute = True})
            ElseIf File.Exists(cel) Then
                Process.Start(New ProcessStartInfo("explorer.exe", "/select,""" & cel & """") With {.UseShellExecute = True})
            End If
        Catch ex As Exception
            MessageBox.Show(Me, "Nie udało się otworzyć folderu:" & vbCrLf & OpisBledu.Z(ex),
                            "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub Wyslij_Click(sender As Object, e As EventArgs)
        Dim cel = RozwiazCelWyniku()
        If String.IsNullOrEmpty(cel) OrElse Not File.Exists(cel) Then Return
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
    End Sub

    Private Sub Zamknij_Click(sender As Object, e As EventArgs)
        If _cts IsNot Nothing Then
            _cts.Cancel()
            _btnZamknij.Enabled = False
            _lblStatus.ForeColor = SystemColors.ControlText
            _lblStatus.Text = "Trwa przerywanie operacji…"
        Else
            Close()
        End If
    End Sub

End Class

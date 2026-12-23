'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>
''' Okno sprawdzania działania pojedynczej warstwy w aktualnym miejscu i rozdzielczości,
''' z listą kroków, miniaturą pobranej próbki na szachownicy oraz kopiowaniem bezpiecznego raportu.
''' </summary>
Public NotInheritable Class FormDiagnostykaWarstwy
    Inherits Form

    Private ReadOnly _pobierzParametry As Func(Of Boolean, ParametryDiagnostykiWarstwy)
    Private ReadOnly _trybBezSieci As Boolean

    Private _lblNazwa As Label
    Private _lblPodtytul As Label
    Private _lblSsl As Label
    Private _lblStatus As Label
    Private _lstKroki As ListBox
    Private _lblZalecenie As Label
    Private _picProbka As PictureBox
    Private _lblInfoProbki As Label
    Private _btnPowieksz As Button
    Private _chkSrodekWidoku As CheckBox
    Private _btnAnuluj As Button
    Private _btnPonow As Button
    Private _btnKopiuj As Button
    Private _btnZamknij As Button

    Private _cts As CancellationTokenSource
    Private _zadanieId As Integer
    Private _ostatniWynik As WynikDiagnostykiWarstwy
    Private _obrazProbki As Bitmap

    Public Sub New(pobierzParametry As Func(Of Boolean, ParametryDiagnostykiWarstwy),
                   maZaznaczonyObszar As Boolean,
                   Optional trybBezSieci As Boolean = False)
        _pobierzParametry = pobierzParametry
        _trybBezSieci = trybBezSieci

        Text = "Sprawdź działanie warstwy"
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        BackColor = Color.White
        ClientSize = New Size(660, 460)
        Font = New Font("Segoe UI", 9.0F)

        ZbudujUklad(maZaznaczonyObszar)
        StylOkien.StylDialogu(Me)
        AddHandler Shown, Sub() RozpocznijTest()
        AddHandler FormClosed, AddressOf Okno_FormClosed
    End Sub

    Private Sub ZbudujUklad(maZaznaczonyObszar As Boolean)
        Dim glowny As New TableLayoutPanel With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 1,
            .RowCount = 5,
            .Padding = New Padding(14)
        }
        glowny.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        glowny.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        glowny.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        glowny.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        glowny.RowStyles.Add(New RowStyle(SizeType.AutoSize))

        Dim naglowek As New Panel With {.Dock = DockStyle.Top, .AutoSize = True, .Margin = New Padding(0, 0, 0, 8)}
        _lblNazwa = New Label With {
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .Font = New Font(Font.FontFamily, 11.0F, FontStyle.Bold),
            .ForeColor = StylOkien.TekstGlowny
        }
        _lblPodtytul = New Label With {
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .ForeColor = StylOkien.TekstPomocniczy,
            .Margin = New Padding(0, 2, 0, 0)
        }
        naglowek.Controls.Add(_lblPodtytul)
        naglowek.Controls.Add(_lblNazwa)
        glowny.Controls.Add(naglowek, 0, 0)

        _lblSsl = New Label With {
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .Visible = False,
            .BackColor = Color.FromArgb(255, 247, 230),
            .ForeColor = StylOkien.OstrzezenieTekst,
            .Padding = New Padding(8, 5, 8, 5),
            .Margin = New Padding(0, 0, 0, 8),
            .Text = "⚠ Dla tego źródła wyłączono weryfikację certyfikatu SSL. Tożsamość serwera nie została potwierdzona."
        }
        glowny.Controls.Add(_lblSsl, 0, 1)

        Dim srodek As New TableLayoutPanel With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 2,
            .RowCount = 1,
            .Margin = New Padding(0, 0, 0, 8)
        }
        srodek.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        srodek.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 210))
        srodek.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

        Dim lewa As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2, .Margin = New Padding(0, 0, 12, 0)}
        lewa.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        lewa.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

        _lblStatus = New Label With {
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .Font = New Font(Font.FontFamily, 9.5F, FontStyle.Bold),
            .Margin = New Padding(0, 0, 0, 6),
            .Text = "Trwa sprawdzanie warstwy…"
        }
        lewa.Controls.Add(_lblStatus, 0, 0)

        _lstKroki = New ListBox With {
            .Dock = DockStyle.Fill,
            .BorderStyle = BorderStyle.FixedSingle,
            .IntegralHeight = False,
            .SelectionMode = SelectionMode.None
        }
        lewa.Controls.Add(_lstKroki, 0, 1)
        srodek.Controls.Add(lewa, 0, 0)

        Dim prawa As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4}
        prawa.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        'obraz zajmuje resztę wysokości - przy stałych 180 px przycisk pod nim wychodził poza okno
        prawa.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        prawa.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        prawa.RowStyles.Add(New RowStyle(SizeType.AutoSize))

        prawa.Controls.Add(New Label With {
            .Text = "Pobrana próbka",
            .AutoSize = True,
            .ForeColor = StylOkien.TekstPomocniczy,
            .Margin = New Padding(0, 0, 0, 4)
        }, 0, 0)

        _picProbka = New PictureBox With {
            .Dock = DockStyle.Fill,
            .BorderStyle = BorderStyle.FixedSingle,
            .SizeMode = PictureBoxSizeMode.Zoom,
            .BackColor = Color.FromArgb(248, 250, 252)
        }
        AddHandler _picProbka.Paint, AddressOf PicProbka_Paint
        prawa.Controls.Add(_picProbka, 0, 1)

        _lblInfoProbki = New Label With {
            .AutoSize = True,
            .ForeColor = StylOkien.TekstPomocniczy,
            .Margin = New Padding(0, 4, 0, 4),
            .Text = "Brak obrazu"
        }
        prawa.Controls.Add(_lblInfoProbki, 0, 2)

        _btnPowieksz = New Button With {
            .Text = "Powiększ próbkę…",
            .AutoSize = True,
            .Enabled = False
        }
        AddHandler _btnPowieksz.Click, AddressOf BtnPowieksz_Click
        prawa.Controls.Add(_btnPowieksz, 0, 3)

        srodek.Controls.Add(prawa, 1, 0)
        glowny.Controls.Add(srodek, 0, 2)

        _lblZalecenie = New Label With {
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .MaximumSize = New Size(620, 0),
            .BackColor = Color.FromArgb(241, 245, 249),
            .ForeColor = StylOkien.TekstGlowny,
            .Padding = New Padding(10, 8, 10, 8),
            .Margin = New Padding(0, 0, 0, 10),
            .Text = "Trwa pobieranie opisu usługi i pojedynczej próbki…"
        }
        glowny.Controls.Add(_lblZalecenie, 0, 3)

        Dim dol As New TableLayoutPanel With {.Dock = DockStyle.Bottom, .ColumnCount = 6, .RowCount = 1, .AutoSize = True}
        dol.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        dol.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        dol.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        dol.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        dol.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        dol.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))

        _chkSrodekWidoku = New CheckBox With {
            .Text = "Testuj środek widoku mapy",
            .AutoSize = True,
            .Visible = maZaznaczonyObszar,
            .Anchor = AnchorStyles.Left
        }
        AddHandler _chkSrodekWidoku.CheckedChanged, Sub() RozpocznijTest()
        dol.Controls.Add(_chkSrodekWidoku, 0, 0)

        Dim btnPomoc As New Button With {.Name = "btnPomoc", .Text = "Pomoc", .AutoSize = True, .Margin = New Padding(0, 0, 6, 0)}
        AddHandler btnPomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.DiagnostykaWarstwy)
        KeyPreview = True
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.DiagnostykaWarstwy)
                                End If
                            End Sub
        dol.Controls.Add(btnPomoc, 1, 0)

        _btnKopiuj = New Button With {.Text = "Kopiuj raport", .AutoSize = True, .Enabled = False, .Margin = New Padding(0, 0, 6, 0)}
        AddHandler _btnKopiuj.Click, AddressOf BtnKopiuj_Click
        dol.Controls.Add(_btnKopiuj, 2, 0)

        _btnAnuluj = New Button With {.Text = "Anuluj", .AutoSize = True, .Enabled = False, .Margin = New Padding(0, 0, 6, 0)}
        AddHandler _btnAnuluj.Click, Sub() _cts?.Cancel()
        dol.Controls.Add(_btnAnuluj, 3, 0)

        _btnPonow = New Button With {.Text = "Sprawdź ponownie", .AutoSize = True, .Enabled = False, .Margin = New Padding(0, 0, 6, 0)}
        AddHandler _btnPonow.Click, Sub() RozpocznijTest()
        dol.Controls.Add(_btnPonow, 4, 0)

        _btnZamknij = New Button With {.Text = "Zamknij", .AutoSize = True, .DialogResult = DialogResult.Cancel, .Margin = New Padding(0)}
        AddHandler _btnZamknij.Click, Sub() Close()
        dol.Controls.Add(_btnZamknij, 5, 0)
        CancelButton = _btnZamknij

        glowny.Controls.Add(dol, 0, 4)
        Controls.Add(glowny)
    End Sub

    Private Async Sub RozpocznijTest()
        If IsDisposed Then Exit Sub
        _cts?.Cancel()
        _cts?.Dispose()
        _cts = New CancellationTokenSource()
        Dim ct = _cts.Token
        _zadanieId += 1
        Dim idProby = _zadanieId

        ZwolnijObrazProbki()
        _ostatniWynik = Nothing
        _btnKopiuj.Enabled = False
        _btnPonow.Enabled = False
        _btnAnuluj.Enabled = True

        Dim par As ParametryDiagnostykiWarstwy
        Try
            par = _pobierzParametry(_chkSrodekWidoku.Checked)
        Catch ex As Exception
            _btnAnuluj.Enabled = False
            _btnPonow.Enabled = True
            _lblStatus.Text = "Błąd przygotowania testu"
            _lblStatus.ForeColor = StylOkien.BladTekst
            _lblZalecenie.Text = OpisBledu.Z(ex)
            Exit Sub
        End Try
        Dim jednostkaSkali = If(par.Uklad IsNot Nothing AndAlso par.Uklad.Geograficzny, "°/px", " m/px")
        Dim formatSkali = If(par.Uklad IsNot Nothing AndAlso par.Uklad.Geograficzny, "0.######", "0.##")
        _lblNazwa.Text = If(Not String.IsNullOrWhiteSpace(par.NazwaWyswietlana), par.NazwaWyswietlana, par.NazwaWarstwy)
        _lblPodtytul.Text = KafleXyz.NazwaTypu(If(par.Plik IsNot Nothing, par.Plik.EfektywnyTyp, TypUslugiMapowej.Nieznana)) &
                            " • EPSG:" & par.Uklad.Epsg &
                            " • " & par.RozmiarPiksela.ToString(formatSkali) & jednostkaSkali &
                            If(par.OpisMiejsca <> "", " • " & par.OpisMiejsca, "")
        _lblSsl.Visible = (par.Plik IsNot Nothing AndAlso par.Plik.IgnorujSsl)
        _lblStatus.Text = "Trwa sprawdzanie warstwy…"
        _lblStatus.ForeColor = StylOkien.InfoTekst
        _lstKroki.Items.Clear()
        _lblZalecenie.Text = "Pobieranie opisu usługi i pojedynczej próbki (limit 15 s)…"
        _lblInfoProbki.Text = "Pobieranie…"

        Dim wynik As WynikDiagnostykiWarstwy
        Try
            If _trybBezSieci Then
                wynik = New WynikDiagnostykiWarstwy With {
                    .Status = StatusDiagnostykiWarstwy.NieRozstrzygnieto,
                    .RodzajUslugi = If(par.Plik IsNot Nothing, par.Plik.EfektywnyTyp, TypUslugiMapowej.Nieznana),
                    .NazwaWarstwy = par.NazwaWarstwy,
                    .NazwaWyswietlana = par.NazwaWyswietlana,
                    .Crs = "EPSG:" & par.Uklad.Epsg,
                    .SkalaOpis = par.RozmiarPiksela.ToString(formatSkali) & jednostkaSkali,
                    .WersjaProgramu = par.WersjaProgramu,
                    .Komunikat = "Tryb testowy bez sieci — nie wykonano połączenia z serwerem.",
                    .Zalecenie = "Uruchom sprawdzanie przy dostępnym połączeniu z internetem."
                }
            Else
                wynik = Await DiagnostykaWarstwy.SprawdzAsync(par, ct)
            End If
        Catch ex As Exception
            wynik = New WynikDiagnostykiWarstwy With {
                .Status = StatusDiagnostykiWarstwy.BladUslugi,
                .NazwaWarstwy = par.NazwaWarstwy,
                .NazwaWyswietlana = par.NazwaWyswietlana,
                .Komunikat = "Nieoczekiwany błąd diagnostyki: " & OpisBledu.Z(ex)
            }
        End Try

        If IsDisposed OrElse Disposing OrElse Not IsHandleCreated OrElse idProby <> _zadanieId Then Exit Sub

        _ostatniWynik = wynik
        _btnAnuluj.Enabled = False
        _btnPonow.Enabled = True
        _btnKopiuj.Enabled = True
        PokazWynik(wynik)
    End Sub

    Private Sub PokazWynik(wynik As WynikDiagnostykiWarstwy)
        _lblStatus.Text = wynik.EtykietaStatusu() & " (" & wynik.CzasOdpowiedziMs & " ms)"
        Select Case wynik.Status
            Case StatusDiagnostykiWarstwy.OtrzymanoObraz
                _lblStatus.ForeColor = StylOkien.SukcesTekst
            Case StatusDiagnostykiWarstwy.BrakWidocznychDanych
                _lblStatus.ForeColor = StylOkien.OstrzezenieTekst
            Case StatusDiagnostykiWarstwy.ProblemKonfiguracji, StatusDiagnostykiWarstwy.BladUslugi
                _lblStatus.ForeColor = StylOkien.BladTekst
            Case Else
                _lblStatus.ForeColor = StylOkien.TekstPomocniczy
        End Select

        _lstKroki.Items.Clear()
        For Each k In wynik.Kroki
            Dim pref As String
            Select Case k.Stan
                Case StanKrokuDiagnostyki.Ok : pref = "✓  "
                Case StanKrokuDiagnostyki.Ostrzezenie : pref = "⚠  "
                Case StanKrokuDiagnostyki.Blad : pref = "✗  "
                Case Else : pref = "•  "
            End Select
            _lstKroki.Items.Add(pref & k.Tytul)
        Next
        If _lstKroki.Items.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(wynik.Komunikat) Then
            _lstKroki.Items.Add("•  " & wynik.Komunikat)
        End If

        Dim tekstZal = wynik.Komunikat
        If Not String.IsNullOrWhiteSpace(wynik.Zalecenie) Then
            tekstZal &= If(tekstZal <> "", vbCrLf & vbCrLf, "") & wynik.Zalecenie
        End If
        _lblZalecenie.Text = tekstZal

        If wynik.BajtyObrazu IsNot Nothing AndAlso wynik.BajtyObrazu.Length > 0 Then
            Try
                Dim bladKodeka As Boolean = False
                _obrazProbki = DekoderWebp.DekodujZBajtow(wynik.BajtyObrazu, bladKodeka)
                If _obrazProbki Is Nothing Then Throw New InvalidDataException()
                ' Nie ustawiamy _picProbka.Image, bo zdarzenie Paint rysuje po Image i zakryłoby próbkę —
                ' szachownicę oraz skalowany obraz rysuje PicProbka_Paint w poprawnej kolejności.
                _btnPowieksz.Enabled = True
                _lblInfoProbki.Text = wynik.SzerokoscPx & " × " & wynik.WysokoscPx & " px" &
                                      If(wynik.FormatObrazu <> "", " (" & wynik.FormatObrazu & ")", "")
            Catch
                _lblInfoProbki.Text = "Nie udało się wyświetlić podglądu"
            End Try
        Else
            _lblInfoProbki.Text = "Brak pobranego obrazu"
        End If
        _picProbka.Invalidate()
    End Sub

    Private Sub PicProbka_Paint(sender As Object, e As PaintEventArgs)
        If _obrazProbki Is Nothing Then Exit Sub
        Const k As Integer = 10
        Using b1 As New SolidBrush(Color.FromArgb(236, 240, 245))
            Using b2 As New SolidBrush(Color.White)
                For y As Integer = 0 To _picProbka.ClientSize.Height Step k
                    For x As Integer = 0 To _picProbka.ClientSize.Width Step k
                        Dim parzyste = ((x \ k) + (y \ k)) Mod 2 = 0
                        e.Graphics.FillRectangle(If(parzyste, b1, b2), x, y, k, k)
                    Next
                Next
            End Using
        End Using
        Dim cw = _picProbka.ClientSize.Width
        Dim ch = _picProbka.ClientSize.Height
        If cw <= 0 OrElse ch <= 0 OrElse _obrazProbki.Width <= 0 OrElse _obrazProbki.Height <= 0 Then Exit Sub
        Dim skala = Math.Min(cw / CDbl(_obrazProbki.Width), ch / CDbl(_obrazProbki.Height))
        Dim w = Math.Max(1, CInt(Math.Round(_obrazProbki.Width * skala)))
        Dim h = Math.Max(1, CInt(Math.Round(_obrazProbki.Height * skala)))
        Dim ox = (cw - w) \ 2
        Dim oy = (ch - h) \ 2
        e.Graphics.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
        e.Graphics.DrawImage(_obrazProbki, New Rectangle(ox, oy, w, h))
    End Sub

    Private Sub BtnPowieksz_Click(sender As Object, e As EventArgs)
        If _obrazProbki Is Nothing Then Exit Sub
        Using okno As New Form With {
            .Text = "Powiększona próbka — " & _lblNazwa.Text,
            .StartPosition = FormStartPosition.CenterParent,
            .ClientSize = New Size(Math.Max(320, Math.Min(640, _obrazProbki.Width * 2)),
                                   Math.Max(320, Math.Min(640, _obrazProbki.Height * 2))),
            .BackColor = Color.White
        }
            Dim pic As New PictureBox With {.Dock = DockStyle.Fill, .SizeMode = PictureBoxSizeMode.Zoom, .Image = _obrazProbki}
            okno.Controls.Add(pic)
            StylOkien.StylDialogu(okno)
            okno.ShowDialog(Me)
        End Using
    End Sub

    Private Sub BtnKopiuj_Click(sender As Object, e As EventArgs)
        If _ostatniWynik Is Nothing Then Exit Sub
        Try
            Clipboard.SetText(_ostatniWynik.GenerujRaportBezpieczny())
            _lblZalecenie.Text = "Skopiowano raport diagnostyczny do schowka (bez adresów, tokenów i współrzędnych)."
        Catch ex As Exception
            _lblZalecenie.Text = "Nie udało się skopiować do schowka: " & OpisBledu.Z(ex)
        End Try
    End Sub

    Private Sub ZwolnijObrazProbki()
        _picProbka.Image = Nothing
        _btnPowieksz.Enabled = False
        _obrazProbki?.Dispose()
        _obrazProbki = Nothing
    End Sub

    Private Sub Okno_FormClosed(sender As Object, e As FormClosedEventArgs)
        _cts?.Cancel()
        _cts?.Dispose()
        _cts = Nothing
        ZwolnijObrazProbki()
    End Sub
End Class

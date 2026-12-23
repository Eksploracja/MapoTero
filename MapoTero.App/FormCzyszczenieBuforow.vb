'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>Okno podglądu planu czyszczenia i kontrolowanego usuwania odtwarzalnych buforów.</summary>
Friend NotInheritable Class FormCzyszczenieBuforow
    Inherits Form

    Private ReadOnly _raport As RaportSkanowaniaMap
    Private ReadOnly _folderMiniatur As String
    Private ReadOnly _folderGalerii As String
    Private ReadOnly _folderKonfBiblioteki As String
    Private ReadOnly _folderBuforaGMap As String
    Private ReadOnly _aktywnaSesja As String
    Private ReadOnly _korzenWoluminu As String
    Private ReadOnly _toolTip As New ToolTip()

    Private ReadOnly _chkMiniatury As New CheckBox() With {.AutoSize = True, .Checked = True}
    Private ReadOnly _chkGaleria As New CheckBox() With {.AutoSize = True, .Checked = True}
    Private ReadOnly _chkWmts As New CheckBox() With {.AutoSize = True, .Checked = False}
    Private ReadOnly _lblPodsumowanie As New Label() With {.AutoSize = True}
    Private ReadOnly _lstPliki As New ListView() With {
        .View = View.Details,
        .FullRowSelect = True,
        .GridLines = True,
        .Dock = DockStyle.Fill
    }
    Private ReadOnly _btnWyczysc As New Button() With {.Text = "Wyczyść wybrane", .AutoSize = True}
    Private ReadOnly _btnGMapPrzyStarcie As New Button() With {.Text = "Usuń zapamiętane mapy tła przy następnym starcie", .AutoSize = True}
    Private ReadOnly _btnZamknij As New Button() With {.Text = "Zamknij", .AutoSize = True}

    Private _biezacyPlan As List(Of KandydatDoCzyszczenia) = New List(Of KandydatDoCzyszczenia)()
    Private _cts As CancellationTokenSource

    Friend Sub New(raport As RaportSkanowaniaMap,
                   folderMiniatur As String,
                   folderGalerii As String,
                   folderKonfBiblioteki As String,
                   folderBuforaGMap As String,
                   aktywnaSesja As String,
                   Optional korzenWoluminu As String = "")
        _raport = raport
        _folderMiniatur = folderMiniatur
        _folderGalerii = folderGalerii
        _folderKonfBiblioteki = folderKonfBiblioteki
        _folderBuforaGMap = folderBuforaGMap
        _aktywnaSesja = aktywnaSesja
        _korzenWoluminu = CzyszczenieBuforow.NormalizujKorzenWoluminu(korzenWoluminu)

        Me.Text = If(_korzenWoluminu <> "", $"Zwalnianie miejsca — dysk {_korzenWoluminu}", "Zwalnianie miejsca")
        Me.StartPosition = FormStartPosition.CenterParent
        Me.Size = New Size(760, 520)
        Me.MinimumSize = New Size(560, 400)
        Me.AutoScaleMode = AutoScaleMode.Font

        ZbudujUklad()
        StylOkien.StylDialogu(Me, _btnWyczysc)
        OdswiezPlan()
    End Sub

    Private Sub ZbudujUklad()
        Dim gora As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top,
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .AutoSize = True,
            .Padding = New Padding(10)
        }
        _chkMiniatury.Text = "Miniatury w oknie ""Moje mapy"" (program utworzy je ponownie)"
        _chkGaleria.Text = "Obrazy podglądu w galerii warstw (program pobierze je ponownie)"
        _chkWmts.Text = "Kafle WMTS zakończonych sesji (gotowe segmenty map zostają)"

        _toolTip.SetToolTip(_chkGaleria, "Folder galeria_cache. Opisy warstw (warstwy.json) zostają.")
        _toolTip.SetToolTip(_chkWmts, "Foldery _kafle_wmts w folderach sesji.")

        Dim lblOchrona As New Label() With {
            .AutoSize = True,
            .ForeColor = StylOkien.SukcesTekst,
            .Text = "Gotowe mapy, segmenty sesji, georeferencja i pliki użytkownika pozostaną nietknięte."
        }

        gora.Controls.AddRange({_chkMiniatury, _chkGaleria, _chkWmts, _lblPodsumowanie, lblOchrona})

        AddHandler _chkMiniatury.CheckedChanged, Sub() OdswiezPlan()
        AddHandler _chkGaleria.CheckedChanged, Sub() OdswiezPlan()
        AddHandler _chkWmts.CheckedChanged, Sub() OdswiezPlan()

        _lstPliki.Columns.Add("Kategoria", 160)
        _lstPliki.Columns.Add("Rozmiar", 90, HorizontalAlignment.Right)
        _lstPliki.Columns.Add("Ścieżka", 450)

        Dim pasekDolny As New TableLayoutPanel() With {
            .Dock = DockStyle.Bottom,
            .ColumnCount = 2,
            .RowCount = 1,
            .AutoSize = True,
            .Padding = New Padding(10)
        }
        pasekDolny.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        pasekDolny.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        Dim btnPomoc As New Button() With {.Name = "btnPomoc", .Text = "Pomoc", .AutoSize = True, .Anchor = AnchorStyles.Left}
        AddHandler btnPomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.MojeMapy)
        KeyPreview = True
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.MojeMapy)
                                End If
                            End Sub

        Dim dol As New FlowLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.RightToLeft,
            .AutoSize = True
        }
        AddHandler _btnZamknij.Click, Sub() Me.Close()
        AddHandler _btnWyczysc.Click, Async Sub() Await WykonajCzyszczenieAsync()
        AddHandler _btnGMapPrzyStarcie.Click, Sub() ZaplanujGMap()

        Dim korzenGMap = CzyszczenieBuforow.NormalizujKorzenWoluminu(_folderBuforaGMap)
        Dim opisGMap = If(korzenGMap <> "", $"dysk {korzenGMap}", _folderBuforaGMap)
        If Not String.IsNullOrWhiteSpace(opisGMap) Then
            _btnGMapPrzyStarcie.Text = $"Usuń zapamiętane mapy tła przy starcie ({opisGMap})"
        End If
        If Not String.IsNullOrWhiteSpace(_folderBuforaGMap) Then
            _toolTip.SetToolTip(_btnGMapPrzyStarcie, $"Kafle map tła okna głównego, zapamiętane w folderze: {_folderBuforaGMap}")
        End If

        dol.Controls.Add(_btnZamknij)
        dol.Controls.Add(_btnWyczysc)
        dol.Controls.Add(_btnGMapPrzyStarcie)
        pasekDolny.Controls.Add(btnPomoc, 0, 0)
        pasekDolny.Controls.Add(dol, 1, 0)

        Me.Controls.Add(_lstPliki)
        Me.Controls.Add(gora)
        Me.Controls.Add(pasekDolny)
    End Sub

    Private Sub OdswiezPlan()
        If _raport Is Nothing Then
            _biezacyPlan = New List(Of KandydatDoCzyszczenia)()
            _lblPodsumowanie.Text = "Najpierw wykonaj analizę miejsca na dysku."
            _btnWyczysc.Enabled = False
            Return
        End If

        _biezacyPlan = CzyszczenieBuforow.PrzygotujPlan(
            _raport,
            _folderMiniatur,
            _folderGalerii,
            _chkMiniatury.Checked,
            _chkGaleria.Checked,
            _chkWmts.Checked,
            korzenWoluminu:=_korzenWoluminu)

        Dim suma = _biezacyPlan.Sum(Function(p) p.RozmiarBajty)
        _lblPodsumowanie.Text = $"Wybrano do usunięcia: {_biezacyPlan.Count} plików ({FormatujRozmiar(suma)})"
        _btnWyczysc.Enabled = _biezacyPlan.Count > 0

        _lstPliki.BeginUpdate()
        _lstPliki.Items.Clear()
        For Each p In _biezacyPlan.Take(500)
            Dim item As New ListViewItem(LogikaStanuBiblioteki.OpisKategoriiCzyszczeniaBufora(p.Kategoria))
            item.SubItems.Add(FormatujRozmiar(p.RozmiarBajty))
            item.SubItems.Add(p.PelnaSciezka)
            _lstPliki.Items.Add(item)
        Next
        _lstPliki.EndUpdate()
    End Sub

    Private Async Function WykonajCzyszczenieAsync() As Task
        If _biezacyPlan.Count = 0 Then Return
        Dim suma = _biezacyPlan.Sum(Function(p) p.RozmiarBajty)
        Dim odp = MessageBox.Show(
            Me,
            $"Usunąć {_biezacyPlan.Count} rozpoznanych plików pomocniczych ({FormatujRozmiar(suma)})?{Environment.NewLine}" &
            "Przed usunięciem każdego pliku program ponownie sprawdzi jego tożsamość i blokady.",
            "Potwierdź czyszczenie",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question)
        If odp <> DialogResult.Yes Then Return

        UstawTrwaCzyszczenie(True)
        _cts = New CancellationTokenSource()
        Dim token = _cts.Token
        Try
            Dim aktywne As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If Not String.IsNullOrWhiteSpace(_aktywnaSesja) Then
                aktywne.Add(_aktywnaSesja)
            End If

            Dim planKopia = _biezacyPlan.ToList()
            Dim wynik = Await Task.Run(Function() CzyszczenieBuforow.WykonajPlan(planKopia, aktywne, token))
            If Me.IsDisposed OrElse Me.Disposing Then Return

            MessageBox.Show(
                Me,
                $"Usunięto: {wynik.UsunietePliki} ({FormatujRozmiar(wynik.UsunieteBajty)}){Environment.NewLine}" &
                $"Pominięto: {wynik.PominietePliki}{Environment.NewLine}" &
                $"Błędy: {wynik.BlednePliki}{SzczegolyWyniku(wynik)}",
                "Wynik czyszczenia",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
            Me.DialogResult = DialogResult.OK
            Me.Close()
        Catch ex As Exception
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                MessageBox.Show(Me, OpisBledu.Z(ex), "Błąd czyszczenia buforów", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                UstawTrwaCzyszczenie(False)
            End If
        Finally
            _cts?.Dispose()
            _cts = Nothing
        End Try
    End Function

    ''' <summary>
    ''' Na czas usuwania blokuje także pola wyboru: ich zmiana budowała nowy plan i odblokowywała „Wyczyść wybrane”,
    ''' więc można było uruchomić drugie czyszczenie równolegle z pierwszym.
    ''' </summary>
    Private Sub UstawTrwaCzyszczenie(trwa As Boolean)
        _chkMiniatury.Enabled = Not trwa
        _chkGaleria.Enabled = Not trwa
        _chkWmts.Enabled = Not trwa
        _btnWyczysc.Enabled = Not trwa AndAlso _biezacyPlan.Count > 0
    End Sub

    ''' <summary>Pierwsze powody pominięcia plików i błędów (np. folder zajęty przez pobieranie).</summary>
    Private Shared Function SzczegolyWyniku(wynik As WynikCzyszczeniaBuforow) As String
        If wynik.Komunikaty.Count = 0 Then Return ""
        Const Najwiecej As Integer = 5
        Dim opisy = wynik.Komunikaty.Distinct().ToList()
        Return Environment.NewLine & Environment.NewLine & String.Join(Environment.NewLine, opisy.Take(Najwiecej)) &
            If(opisy.Count > Najwiecej, Environment.NewLine & $"… i {opisy.Count - Najwiecej} innych.", "")
    End Function

    Private Sub ZaplanujGMap()
        Try
            CzyszczenieBuforow.ZaplanujCzyszczenieGMapPrzyStarcie(_folderKonfBiblioteki, _folderBuforaGMap)
        Catch ex As Exception
            MessageBox.Show(Me, "Nie udało się zapisać zlecenia: " & OpisBledu.Z(ex), "Mapy tła", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End Try
        MessageBox.Show(
            Me,
            "Przy następnym uruchomieniu program usunie zapamiętane mapy tła. Pobierze je ponownie podczas przeglądania mapy.",
            "Mapy tła",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)
    End Sub

    Private Shared Function FormatujRozmiar(bajty As Long) As String
        If bajty < 1024L Then Return $"{bajty} B"
        If bajty < 1024L * 1024L Then Return $"{(bajty / 1024.0).ToString("F1", CultureInfo.CurrentCulture)} KB"
        If bajty < 1024L * 1024L * 1024L Then Return $"{(bajty / (1024.0 * 1024.0)).ToString("F1", CultureInfo.CurrentCulture)} MB"
        Return $"{(bajty / (1024.0 * 1024.0 * 1024.0)).ToString("F2", CultureInfo.CurrentCulture)} GB"
    End Function

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        If _cts IsNot Nothing Then _cts.Cancel()
        _toolTip.Dispose()
        MyBase.OnFormClosed(e)
    End Sub

End Class

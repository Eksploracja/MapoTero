'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core

Friend NotInheritable Class FormPodgladMbtiles
    Inherits Form

    Private Const Bok As Integer = WebMercator.RozmiarKafla
    Private ReadOnly _plik As String
    Private ReadOnly _mapa As New PanelMapy With {.Dock = DockStyle.Fill, .BackColor = StylOkien.TloObszaruPodgladu}
    Private ReadOnly _poziom As New ToolStripComboBox With {
        .AccessibleName = "Poziom powiększenia", .DropDownStyle = ComboBoxStyle.DropDownList, .Enabled = False
    }
    Private ReadOnly _dopasuj As New ToolStripButton("Pokaż cały zasięg") With {.Enabled = False}
    Private ReadOnly _status As New ToolStripStatusLabel("Otwieranie pliku…") With {
        .Spring = True, .TextAlign = ContentAlignment.MiddleLeft
    }
    Private ReadOnly _anulowanie As New CancellationTokenSource
    Private ReadOnly _obrazy As New Dictionary(Of KafelXYZ, (Obraz As Image, Nieczytelny As Boolean))
    Private _widoczne As New HashSet(Of KafelXYZ)
    Private _czytnik As CzytnikMbtiles
    Private _otwiera As Boolean
    Private _wczytuje As Boolean
    Private _bladOdczytu As String = ""
    Private _zasiegNieMiesciSie As Boolean
    Private _pozycjaMyszy As Point
    ' Środek w pikselach świata na poziomie 0 pozostaje wspólny dla wszystkich skal.
    Private _srodekX As Double
    Private _srodekY As Double

    Private Sub New(plik As String)
        _plik = plik
        Text = "Podgląd zapisanej mapy — " & Path.GetFileName(plik)
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(860, 550)
        MinimumSize = New Size(480, 300)
        MinimizeBox = False
        ShowInTaskbar = False
        StylOkien.StylDialogu(Me)

        SuspendLayout()
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        Dim pasek As New ToolStrip With {.GripStyle = ToolStripGripStyle.Hidden, .BackColor = StylOkien.TloNaglowka}
        Dim btnPomoc As New ToolStripButton("Pomoc") With {.Alignment = ToolStripItemAlignment.Right}
        AddHandler btnPomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.PodgladMbtiles)
        KeyPreview = True
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.PodgladMbtiles)
                                End If
                            End Sub
        pasek.Items.AddRange({New ToolStripLabel("Poziom z"), _poziom, New ToolStripSeparator(), _dopasuj, btnPomoc})
        Dim stopka As New StatusStrip With {.BackColor = StylOkien.TloStopki}
        stopka.Items.Add(_status)
        Controls.AddRange({_mapa, pasek, stopka})

        AddHandler _dopasuj.Click, Sub() DopasujZasieg()
        AddHandler _poziom.SelectedIndexChanged, Sub()
                                                   _zasiegNieMiesciSie = False
                                                   OdswiezWidok()
                                               End Sub
        AddHandler _mapa.Resize, Sub() OdswiezWidok()
        AddHandler _mapa.Paint, AddressOf RysujKafle
        AddHandler _mapa.MouseDown, AddressOf ZacznijPrzesuwanie
        AddHandler _mapa.MouseMove, AddressOf Przesun
        AddHandler _mapa.MouseUp, Sub(s, e)
                                      If e.Button = MouseButtons.Left Then _mapa.Capture = False
                                  End Sub
        AddHandler _mapa.MouseCaptureChanged, Sub() _mapa.Cursor = Cursors.Hand
        AddHandler _mapa.MouseWheel, AddressOf ZmienPoziomKolkiem
        ResumeLayout(True)
    End Sub

    Friend Shared Function CzyMbtiles(plik As String) As Boolean
        Return String.Equals(Path.GetExtension(plik), ".mbtiles", StringComparison.OrdinalIgnoreCase)
    End Function

    Friend Shared Sub Pokaz(rodzic As IWin32Window, plik As String)
        Using okno As New FormPodgladMbtiles(plik)
            okno.ShowDialog(rodzic)
        End Using
    End Sub

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        Bounds = OknaNaEkranie.DopasujDoEkranu(Bounds, Screen.FromControl(Me).WorkingArea, True)
        _otwiera = True
        Dim token = _anulowanie.Token
        Try
            Dim czytnik = Await Task.Run(Function() New CzytnikMbtiles(_plik), token)
            If token.IsCancellationRequested Then Return
            _czytnik = czytnik
            For z = _czytnik.Poziomy(0) To _czytnik.Poziomy.Last()
                _poziom.Items.Add(If(_czytnik.Poziomy.Contains(z), z.ToString(), $"{z} (brak kafli)"))
            Next
            _poziom.Enabled = True
            _dopasuj.Enabled = True
            DopasujZasieg()
            _mapa.Focus()
        Catch ex As Exception
            If Not token.IsCancellationRequested Then
                _status.ForeColor = StylOkien.BladTekst
                _status.Text = "Nie udało się otworzyć MBTiles — " & OpisBledu.Z(ex)
            End If
        Finally
            _otwiera = False
            ZamknijPoOdczycie(token)
        End Try
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        MyBase.OnFormClosing(e)
        If e.Cancel OrElse e.CloseReason = CloseReason.WindowsShutDown OrElse Not (_otwiera OrElse _wczytuje) Then Return
        ' Ostatnie połączenie z SQLite ma się zamknąć przed powrotem do okna eksportu.
        e.Cancel = True
        _anulowanie.Cancel()
        _dopasuj.Enabled = False
        _poziom.Enabled = False
        _status.Text = "Zamykanie pliku…"
    End Sub

    Private Sub ZamknijPoOdczycie(token As CancellationToken)
        If token.IsCancellationRequested AndAlso Not _otwiera AndAlso Not _wczytuje AndAlso
           Not IsDisposed AndAlso Not Disposing Then Close()
    End Sub

    Protected Overrides Function ProcessDialogKey(keyData As Keys) As Boolean
        If keyData = Keys.Escape Then
            Close()
            Return True
        End If
        Return MyBase.ProcessDialogKey(keyData)
    End Function

    Private Sub DopasujZasieg()
        Dim z = _czytnik.Obszar
        Dim lewo = WebMercator.PikselX(z.Zachod, 0)
        Dim prawo = WebMercator.PikselX(z.Wschod, 0)
        Dim gora = WebMercator.PikselY(z.Polnoc, 0)
        Dim dol = WebMercator.PikselY(z.Poludnie, 0)
        _srodekX = (lewo + prawo) / 2
        _srodekY = (gora + dol) / 2
        Dim skala = Math.Min(Math.Max(1, _mapa.Width - 24) / (prawo - lewo),
                             Math.Max(1, _mapa.Height - 24) / (dol - gora))
        Dim poziomDopasowany = Math.Log2(skala)
        Dim wybrany = _czytnik.Poziomy.Where(Function(p) p <= poziomDopasowany).DefaultIfEmpty(_czytnik.Poziomy(0)).Last()
        _poziom.SelectedIndex = wybrany - _czytnik.Poziomy(0)
        _zasiegNieMiesciSie = wybrany > poziomDopasowany
        OdswiezWidok()
    End Sub

    Private Sub ZacznijPrzesuwanie(sender As Object, e As MouseEventArgs)
        If e.Button <> MouseButtons.Left OrElse _poziom.SelectedIndex < 0 Then Return
        _mapa.Focus()
        _mapa.Capture = True
        _mapa.Cursor = Cursors.SizeAll
        _pozycjaMyszy = e.Location
    End Sub

    Private Sub Przesun(sender As Object, e As MouseEventArgs)
        If Not _mapa.Capture OrElse _poziom.SelectedIndex < 0 Then Return
        Dim skala = 1 << (_czytnik.Poziomy(0) + _poziom.SelectedIndex)
        _srodekX = Math.Clamp(_srodekX - (e.X - _pozycjaMyszy.X) / skala, 0.0, CDbl(Bok))
        _srodekY = Math.Clamp(_srodekY - (e.Y - _pozycjaMyszy.Y) / skala, 0.0, CDbl(Bok))
        _pozycjaMyszy = e.Location
        _zasiegNieMiesciSie = False
        OdswiezWidok()
    End Sub

    Private Sub ZmienPoziomKolkiem(sender As Object, e As MouseEventArgs)
        If _poziom.SelectedIndex < 0 Then Return
        _poziom.SelectedIndex = Math.Clamp(_poziom.SelectedIndex + Math.Sign(e.Delta), 0, _poziom.Items.Count - 1)
    End Sub

    Private Function RogWidoku(z As Integer) As Point
        Dim skala = 1 << z
        Return New Point(CInt(Math.Floor(_srodekX * skala - _mapa.Width / 2.0)),
                         CInt(Math.Floor(_srodekY * skala - _mapa.Height / 2.0)))
    End Function

    Private Sub OdswiezWidok()
        If IsDisposed OrElse Disposing OrElse _anulowanie.IsCancellationRequested OrElse
           _czytnik Is Nothing OrElse _poziom.SelectedIndex < 0 OrElse
           _mapa.Width = 0 OrElse _mapa.Height = 0 Then Return
        Dim z = _czytnik.Poziomy(0) + _poziom.SelectedIndex
        Dim widoczne As New HashSet(Of KafelXYZ)
        If _czytnik.Poziomy.Contains(z) Then
            Dim rog = RogWidoku(z)
            Dim maks = (1 << z) - 1
            For y = Math.Max(0, CInt(Math.Floor(rog.Y / CDbl(Bok)))) To Math.Min(maks, (rog.Y + _mapa.Height - 1) \ Bok)
                For x = Math.Max(0, CInt(Math.Floor(rog.X / CDbl(Bok)))) To Math.Min(maks, (rog.X + _mapa.Width - 1) \ Bok)
                    widoczne.Add(New KafelXYZ(x, y, z))
                Next
            Next
        End If
        If Not _widoczne.SetEquals(widoczne) Then _bladOdczytu = ""
        _widoczne = widoczne
        For Each k In _obrazy.Keys.Where(Function(p) Not _widoczne.Contains(p)).ToArray()
            _obrazy(k).Obraz?.Dispose()
            _obrazy.Remove(k)
        Next
        _mapa.Invalidate()
        OdswiezStatus()
        If Not _wczytuje AndAlso _obrazy.Count < _widoczne.Count Then WczytajWidoczneKafle()
    End Sub

    Private Async Sub WczytajWidoczneKafle()
        _wczytuje = True
        Dim token = _anulowanie.Token
        Try
            ' Tylko jeden odczyt naraz. Po jego zakończeniu bieżący widok może już wymagać innych kafli.
            While _obrazy.Count < _widoczne.Count
                Dim potrzebne = _widoczne.Where(Function(k) Not _obrazy.ContainsKey(k)).ToArray()
                Dim wynik = Await Task.Run(Function() _czytnik.WczytajKafle(potrzebne, token), token)
                For Each para In wynik
                    If Not token.IsCancellationRequested AndAlso _widoczne.Contains(para.Key) Then
                        _obrazy.Add(para.Key, para.Value)
                    Else
                        para.Value.Obraz?.Dispose()
                    End If
                Next
                If token.IsCancellationRequested Then Return
                _mapa.Invalidate()
                OdswiezStatus()
            End While
        Catch ex As OperationCanceledException When token.IsCancellationRequested
        Catch ex As Exception
            If token.IsCancellationRequested Then Return
            _bladOdczytu = "Błąd odczytu kafli — " & OpisBledu.Z(ex)
            OdswiezStatus()
        Finally
            _wczytuje = False
            ZamknijPoOdczycie(token)
        End Try
    End Sub

    Private Sub OdswiezStatus()
        Dim z = _czytnik.Poziomy(0) + _poziom.SelectedIndex
        Dim nieczytelne = Enumerable.Count(_obrazy.Values, Function(k) k.Nieczytelny)
        Dim opis As String = $"Poziom {z}  |  Zapisane poziomy: {String.Join(", ", _czytnik.Poziomy)}"
        If _bladOdczytu <> "" Then
            opis = $"Poziom {z}  |  {_bladOdczytu}"
        ElseIf Not _czytnik.Poziomy.Contains(z) Then
            opis &= "  |  Brak kafli na tym poziomie"
        ElseIf nieczytelne > 0 Then
            opis &= $"  |  Kafle nieczytelne w widoku: {nieczytelne}"
        ElseIf _obrazy.Count < _widoczne.Count Then
            opis &= "  |  Wczytywanie…"
        ElseIf _obrazy.Values.All(Function(k) k.Obraz Is Nothing) Then
            opis &= "  |  Brak kafli w widoku"
        ElseIf _zasiegNieMiesciSie Then
            opis = $"Poziom {z}  |  Cały zasięg nie mieści się na najniższym zapisanym poziomie"
        End If
        _status.ForeColor = If(_bladOdczytu <> "", StylOkien.BladTekst, StylOkien.TekstGlowny)
        _status.Text = opis
    End Sub

    Private Sub RysujKafle(sender As Object, e As PaintEventArgs)
        If _obrazy.Count = 0 Then Return
        Dim rog = RogWidoku(_czytnik.Poziomy(0) + _poziom.SelectedIndex)
        For Each para In _obrazy
            Dim obraz = para.Value.Obraz
            If obraz Is Nothing Then Continue For
            Dim cel As New Rectangle(para.Key.X * Bok - rog.X, para.Key.Y * Bok - rog.Y, Bok, Bok)
            If obraz.Width = Bok AndAlso obraz.Height = Bok Then
                e.Graphics.DrawImageUnscaled(obraz, cel.Location)
            Else
                e.Graphics.DrawImage(obraz, cel)
            End If
        Next
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing AndAlso Not IsDisposed AndAlso Not Disposing Then
            _anulowanie.Cancel()
            _anulowanie.Dispose()
            For Each dane In _obrazy.Values
                dane.Obraz?.Dispose()
            Next
            _obrazy.Clear()
        End If
        MyBase.Dispose(disposing)
    End Sub

    Private NotInheritable Class PanelMapy
        Inherits Control

        Public Sub New()
            DoubleBuffered = True
            ResizeRedraw = True
            SetStyle(ControlStyles.Selectable, True)
            TabStop = True
            Cursor = Cursors.Hand
            AccessibleName = "Mapa zapisana w MBTiles"
        End Sub
    End Class
End Class

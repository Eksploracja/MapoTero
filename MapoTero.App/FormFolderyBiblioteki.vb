'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.Globalization
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>Modalny dialog zarządzania obserwowanymi folderami biblioteki map.</summary>
Friend NotInheritable Class FormFolderyBiblioteki
    Inherits Form

    Private ReadOnly _lokalizacje As List(Of LokalizacjaBiblioteki)
    Private ReadOnly _zarzadcaLokalizacji As ZarzadcaLokalizacji
    Private ReadOnly _indeks As IndeksBiblioteki
    Private ReadOnly _skanujLokalizacje As Func(Of LokalizacjaBiblioteki, Task)

    Private ReadOnly _lstFoldery As New ListView() With {
        .View = View.Details,
        .FullRowSelect = True,
        .MultiSelect = False,
        .GridLines = True,
        .HideSelection = False,
        .Dock = DockStyle.Fill
    }
    Private ReadOnly _btnDodaj As New Button() With {.Text = "Dodaj folder…", .AutoSize = True}
    Private ReadOnly _btnZmien As New Button() With {.Text = "Zmień lokalizację…", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnOdlacz As New Button() With {.Text = "Odłącz", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnSkanuj As New Button() With {.Text = "Skanuj wybrany folder", .AutoSize = True, .Enabled = False}
    Private ReadOnly _btnZamknij As New Button() With {.Text = "Zamknij", .AutoSize = True}
    Private ReadOnly _lblUwaga As New Label() With {
        .Text = "Odłączenie folderu nie usuwa zapisanych w nim plików.",
        .AutoSize = True,
        .ForeColor = SystemColors.GrayText,
        .Padding = New Padding(0, 4, 0, 4)
    }

    Private _trwaSkan As Boolean
    Private _sprawdzaDostepnosc As Boolean

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Friend Property CzyZmienionoLokalizacje As Boolean
    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Friend Property CzyWykonanoSkan As Boolean

    Friend Sub New(lokalizacje As List(Of LokalizacjaBiblioteki),
                   zarzadcaLokalizacji As ZarzadcaLokalizacji,
                   indeks As IndeksBiblioteki,
                   Optional skanujLokalizacje As Func(Of LokalizacjaBiblioteki, Task) = Nothing)
        _lokalizacje = If(lokalizacje, New List(Of LokalizacjaBiblioteki)())
        _zarzadcaLokalizacji = If(zarzadcaLokalizacji, New ZarzadcaLokalizacji())
        _indeks = indeks
        _skanujLokalizacje = skanujLokalizacje

        Me.Text = "Foldery biblioteki"
        Me.StartPosition = FormStartPosition.CenterParent
        Me.FormBorderStyle = FormBorderStyle.Sizable
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.Size = New Size(720, 420)
        Me.MinimumSize = New Size(560, 320)
        Me.AutoScaleMode = AutoScaleMode.Font
        Me.CancelButton = _btnZamknij

        ZbudujOkno()
        StylOkien.StylDialogu(Me)
        OdswiezListe()
    End Sub

    Private Sub ZbudujOkno()
        _lstFoldery.Columns.Add("Folder", 360)
        _lstFoldery.Columns.Add("Stan", 140)
        _lstFoldery.Columns.Add("Ostatni skan", 140)
        AddHandler _lstFoldery.SelectedIndexChanged, Sub() OdswiezPrzyciski()

        AddHandler _btnDodaj.Click, Sub() DodajFolder()
        AddHandler _btnZmien.Click, Async Sub() Await ZmienLokalizacjeAsync()
        AddHandler _btnOdlacz.Click, Sub() OdlaczFolder()
        AddHandler _btnSkanuj.Click, Async Sub() Await SkanujWybranyAsync()
        AddHandler _btnZamknij.Click, Sub() Me.Close()

        Dim polecenia As New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .AutoSize = True, .Margin = Padding.Empty}
        polecenia.Controls.AddRange({_btnDodaj, _btnZmien, _btnOdlacz, _btnSkanuj})
        Dim panelPrzyciskow As New TableLayoutPanel() With {
            .Dock = DockStyle.Bottom,
            .AutoSize = True,
            .Padding = New Padding(8, 4, 8, 8),
            .ColumnCount = 2,
            .RowCount = 1
        }
        panelPrzyciskow.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        panelPrzyciskow.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        panelPrzyciskow.Controls.Add(polecenia, 0, 0)
        panelPrzyciskow.Controls.Add(_btnZamknij, 1, 0)

        Dim panelUwagi As New Panel() With {
            .Dock = DockStyle.Bottom,
            .AutoSize = True,
            .Padding = New Padding(10, 4, 10, 0)
        }
        panelUwagi.Controls.Add(_lblUwaga)

        Dim panelListy As New Panel() With {
            .Dock = DockStyle.Fill,
            .Padding = New Padding(10, 10, 10, 4)
        }
        panelListy.Controls.Add(_lstFoldery)

        Me.Controls.Add(panelListy)
        Me.Controls.Add(panelUwagi)
        Me.Controls.Add(panelPrzyciskow)
    End Sub

    Private Sub OdswiezListe()
        Dim poprzednieId = WybranaLokalizacja()?.IdLokalizacji
        _lstFoldery.BeginUpdate()
        _lstFoldery.Items.Clear()
        For Each l In _lokalizacje
            Dim ostatniSkan = If(l.OstatniSkanUtc.HasValue,
                                 l.OstatniSkanUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture),
                                 "Nigdy")
            Dim it As New ListViewItem(l.OstatniaSciezka) With {.Tag = l}
            it.SubItems.Add(LogikaStanuBiblioteki.OpisStanuLokalizacji(l.Stan))
            it.SubItems.Add(ostatniSkan)
            _lstFoldery.Items.Add(it)
            If Not String.IsNullOrEmpty(poprzednieId) AndAlso String.Equals(l.IdLokalizacji, poprzednieId, StringComparison.OrdinalIgnoreCase) Then
                it.Selected = True
                it.Focused = True
            End If
        Next
        _lstFoldery.EndUpdate()
        OdswiezPrzyciski()
    End Sub

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        Await SprawdzDostepnoscAsync()
    End Sub

    ''' <summary>Sprawdza foldery w tle, na kopiach: odłączony dysk sieciowy odpowiada nawet po kilkudziesięciu sekundach.</summary>
    Private Async Function SprawdzDostepnoscAsync() As Task
        If _sprawdzaDostepnosc Then Return
        _sprawdzaDostepnosc = True
        Try
            Dim kopie = _lokalizacje.Select(
                Function(l) New LokalizacjaBiblioteki With {
                    .IdLokalizacji = l.IdLokalizacji, .IdWoluminu = l.IdWoluminu, .NumerSeryjny = l.NumerSeryjny,
                    .NazwaWoluminu = l.NazwaWoluminu, .SciezkaWzgledna = l.SciezkaWzgledna, .OstatniaSciezka = l.OstatniaSciezka,
                    .Stan = l.Stan}).ToList()
            Await Task.Run(
                Sub()
                    For Each k In kopie
                        _zarzadcaLokalizacji.OdswiezStanLokalizacji(k)
                    Next
                End Sub)
            If Me.IsDisposed OrElse Me.Disposing OrElse _trwaSkan Then Return
            For Each k In kopie
                Dim l = _lokalizacje.FirstOrDefault(Function(x) String.Equals(x.IdLokalizacji, k.IdLokalizacji, StringComparison.OrdinalIgnoreCase))
                'Użytkownik mógł w tym czasie wskazać inną ścieżkę.
                If l Is Nothing OrElse l.IdWoluminu <> k.IdWoluminu OrElse l.SciezkaWzgledna <> k.SciezkaWzgledna Then Continue For
                l.OstatniaSciezka = k.OstatniaSciezka
                l.NazwaWoluminu = k.NazwaWoluminu
                l.Stan = k.Stan
            Next
            OdswiezListe()
        Catch
            'Zostaje ostatni znany stan folderów.
        Finally
            _sprawdzaDostepnosc = False
        End Try
    End Function

    Private Function WybranaLokalizacja() As LokalizacjaBiblioteki
        If _lstFoldery.SelectedItems.Count = 0 Then Return Nothing
        Return TryCast(_lstFoldery.SelectedItems(0).Tag, LokalizacjaBiblioteki)
    End Function

    Private Sub OdswiezPrzyciski()
        Dim wybrana = WybranaLokalizacja()
        Dim maWybor = wybrana IsNot Nothing
        _btnDodaj.Enabled = Not _trwaSkan
        _btnZmien.Enabled = Not _trwaSkan AndAlso maWybor
        _btnOdlacz.Enabled = Not _trwaSkan AndAlso maWybor
        _btnSkanuj.Enabled = Not _trwaSkan AndAlso maWybor AndAlso
                             _skanujLokalizacje IsNot Nothing AndAlso
                             wybrana.Stan = StanLokalizacji.Dostepna
        _btnZamknij.Enabled = Not _trwaSkan
    End Sub

    Private Sub DodajFolder()
        Using fbd As New FolderBrowserDialog() With {.Description = "Wskaż folder z mapami lub sesjami MapoTero"}
            If fbd.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim nowa = _zarzadcaLokalizacji.UtworzLokalizacje(fbd.SelectedPath)
            If _lokalizacje.Any(Function(l) String.Equals(l.OstatniaSciezka, nowa.OstatniaSciezka, StringComparison.OrdinalIgnoreCase)) Then
                MessageBox.Show(Me, "Ten folder jest już na liście obserwowanych lokalizacji.",
                                "Dodaj folder", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Try
                _indeks?.DodajLokalizacje(nowa)
            Catch ex As Exception
                PokazBladZapisu(Me, ex)
                Return
            End Try
            _lokalizacje.Add(nowa)
            CzyZmienionoLokalizacje = True
            OdswiezListe()
        End Using
    End Sub

    Private Async Function ZmienLokalizacjeAsync() As Task
        Dim wybrana = WybranaLokalizacja()
        If wybrana Is Nothing Then Return
        If Not WskazNowaLokalizacje(Me, wybrana, _zarzadcaLokalizacji, _indeks, _lokalizacje) Then Return

        CzyZmienionoLokalizacje = True
        OdswiezListe()

        If _skanujLokalizacje IsNot Nothing Then
            Await WykonajSkanLokalizacjiAsync(wybrana)
        End If
    End Function

    Friend Shared Function WskazNowaLokalizacje(wlasciciel As IWin32Window,
                                                 wybrana As LokalizacjaBiblioteki,
                                                 zarzadca As ZarzadcaLokalizacji,
                                                 indeks As IndeksBiblioteki,
                                                 lokalizacje As List(Of LokalizacjaBiblioteki)) As Boolean
        If wybrana Is Nothing Then Return False
        Using fbd As New FolderBrowserDialog() With {.Description = $"Wskaż nową ścieżkę dla lokalizacji: {wybrana.OstatniaSciezka}"}
            If fbd.ShowDialog(wlasciciel) <> DialogResult.OK Then Return False
            Dim kandydat = zarzadca.UtworzLokalizacje(fbd.SelectedPath)
            If lokalizacje.Any(Function(l) l IsNot wybrana AndAlso String.Equals(l.OstatniaSciezka, kandydat.OstatniaSciezka, StringComparison.OrdinalIgnoreCase)) Then
                MessageBox.Show(wlasciciel, "Ten folder jest już na liście obserwowanych lokalizacji.",
                                "Zmień lokalizację", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return False
            End If
            Dim zgodnyWolumin = Not String.IsNullOrEmpty(wybrana.IdWoluminu) AndAlso
                                String.Equals(wybrana.IdWoluminu, kandydat.IdWoluminu, StringComparison.OrdinalIgnoreCase)
            Dim opisPotwierdzenia = If(zgodnyWolumin,
                                       $"Potwierdzono ten sam wolumin ({kandydat.NazwaWoluminu}). Zaktualizować ścieżkę na:{vbCrLf}{kandydat.OstatniaSciezka}?",
                                       $"Wskazany folder ma inny lub niezweryfikowany wolumin.{vbCrLf}Stara ścieżka: {wybrana.OstatniaSciezka}{vbCrLf}Nowa ścieżka: {kandydat.OstatniaSciezka}{vbCrLf}{vbCrLf}Czy na pewno przypisać nową lokalizację?")
            If MessageBox.Show(wlasciciel, opisPotwierdzenia, "Zmień lokalizację",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return False

            kandydat.IdLokalizacji = wybrana.IdLokalizacji
            kandydat.OstatniSkanUtc = wybrana.OstatniSkanUtc
            kandydat.CzyGlownyFolderPobierania = wybrana.CzyGlownyFolderPobierania
            Try
                indeks?.ZapiszZmienionaLokalizacje(kandydat)
            Catch ex As Exception
                PokazBladZapisu(wlasciciel, ex)
                Return False
            End Try
            wybrana.OstatniaSciezka = kandydat.OstatniaSciezka
            wybrana.SciezkaWzgledna = kandydat.SciezkaWzgledna
            wybrana.IdWoluminu = kandydat.IdWoluminu
            wybrana.NumerSeryjny = kandydat.NumerSeryjny
            wybrana.NazwaWoluminu = kandydat.NazwaWoluminu
            wybrana.Stan = StanLokalizacji.Dostepna
            Return True
        End Using
    End Function

    Private Sub OdlaczFolder()
        Dim wybrana = WybranaLokalizacja()
        If wybrana Is Nothing Then Return
        Try
            'Najpierw trwała lista: wpisy, które zostaną w indeksie, program usunie przy następnym otwarciu biblioteki.
            _indeks?.UsunLokalizacjeZListy(wybrana.IdLokalizacji)
            _lokalizacje.Remove(wybrana)
            _indeks?.UsunLokalizacje(wybrana.IdLokalizacji)
        Catch ex As Exception
            PokazBladZapisu(Me, ex)
        End Try
        CzyZmienionoLokalizacje = True
        OdswiezListe()
    End Sub

    Private Shared Sub PokazBladZapisu(wlasciciel As IWin32Window, ex As Exception)
        MessageBox.Show(wlasciciel, "Nie udało się zapisać listy folderów: " & OpisBledu.Z(ex),
                        "Foldery biblioteki", MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

    Private Async Function SkanujWybranyAsync() As Task
        Dim wybrana = WybranaLokalizacja()
        If wybrana Is Nothing OrElse _skanujLokalizacje Is Nothing Then Return
        Await WykonajSkanLokalizacjiAsync(wybrana)
    End Function

    Private Async Function WykonajSkanLokalizacjiAsync(lokalizacja As LokalizacjaBiblioteki) As Task
        _trwaSkan = True
        OdswiezPrzyciski()
        Try
            Await _skanujLokalizacje(lokalizacja)
            CzyWykonanoSkan = True
        Finally
            _trwaSkan = False
            If Not Me.IsDisposed AndAlso Not Me.Disposing Then
                OdswiezListe()
            End If
        End Try
    End Function

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If _trwaSkan Then
            e.Cancel = True
            Return
        End If
        MyBase.OnFormClosing(e)
    End Sub

End Class

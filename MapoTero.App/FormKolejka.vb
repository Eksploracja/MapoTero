'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>Główne okno zarządzania kolejką zadań MapoTero.</summary>
Friend NotInheritable Class FormKolejka
    Inherits Form

    Private ReadOnly _serwis As KolejkaSesjiService
    Private ReadOnly _dodajZBiezacegoWidoku As Func(Of DefinicjaZadaniaKolejki)

    Private ReadOnly _btnUruchom As New Button() With {.Text = "▶ Uruchom", .AutoSize = True}
    Private ReadOnly _btnWstrzymajPo As New Button() With {.Text = "⏸ Wstrzymaj po zadaniu", .AutoSize = True}
    Private ReadOnly _btnPrzerwij As New Button() With {.Text = "■ Przerwij i wstrzymaj", .AutoSize = True}
    Private ReadOnly _btnDodaj As New Button() With {.Text = "+ Dodaj z okna głównego", .AutoSize = True}
    Private ReadOnly _btnRaport As New Button() With {.Text = "Raport", .AutoSize = True}
    Private ReadOnly _btnPracujWTle As New Button() With {.Text = "Pracuj w tle", .AutoSize = True}
    Private ReadOnly _chkZatrzymajPoProblemie As New CheckBox() With {.Text = "Zatrzymaj po pierwszym problemie", .AutoSize = True, .Margin = New Padding(8, 6, 4, 0)}
    Private _pomiarPostepu As PomiarPostepu
    Private _ostatnieZadaniePostepu As String = ""

    Private ReadOnly _lstZadania As New ListView() With {
        .View = View.Details,
        .FullRowSelect = True,
        .GridLines = True,
        .MultiSelect = False,
        .Dock = DockStyle.Fill
    }

    Private ReadOnly _lblBiezace As New Label() With {.AutoSize = True}
    Private ReadOnly _pasekPostepu As New ProgressBar() With {.Dock = DockStyle.Top, .Minimum = 0, .Maximum = 100}
    Private ReadOnly _lblPodsumowanie As New Label() With {.AutoSize = True}

    'Te same polecenia co w menu pod prawym przyciskiem - bez przycisków nic nie wskazywało, że zadania można zmieniać
    Private ReadOnly _btnEdytuj As New Button() With {.Name = "btnEdytujZadanie", .Text = "Edytuj…", .AutoSize = True}
    Private ReadOnly _btnWyzej As New Button() With {.Name = "btnZadanieWyzej", .Text = "Wyżej", .AutoSize = True}
    Private ReadOnly _btnNizej As New Button() With {.Name = "btnZadanieNizej", .Text = "Niżej", .AutoSize = True}
    Private ReadOnly _btnWznow As New Button() With {.Name = "btnWznowZadanie", .Text = "Wznów / ponów", .AutoSize = True}
    Private ReadOnly _btnUsun As New Button() With {.Name = "btnUsunZadanie", .Text = "Usuń z listy", .AutoSize = True}
    Private ReadOnly _lblPusta As New Label() With {
        .Name = "lblPustaKolejka",
        .TextAlign = ContentAlignment.TopCenter,
        .ForeColor = StylOkien.TekstPomocniczy,
        .BackColor = Color.Transparent,
        .Visible = False
    }
    Private ReadOnly _podpowiedzi As New ToolTip()
    ''' <summary>Ostatnio znane stany zadań. Dzięki nim przyciski odświeżają się przy postępie bez czytania bazy.</summary>
    Private ReadOnly _stany As New Dictionary(Of String, StanZadaniaKolejki)(StringComparer.Ordinal)

    Private ReadOnly _menuKontekstowe As New ContextMenuStrip()
    Private ReadOnly _miEdytuj As New ToolStripMenuItem("Zmień nazwę lub lokalizację…")
    Private ReadOnly _miWyzej As New ToolStripMenuItem("Przesuń wyżej")
    Private ReadOnly _miNizej As New ToolStripMenuItem("Przesuń niżej")
    Private ReadOnly _miWznow As New ToolStripMenuItem("Wznów / Ponów")
    Private ReadOnly _miPowiel As New ToolStripMenuItem("Powiel zadanie")
    Private ReadOnly _miAnuluj As New ToolStripMenuItem("Anuluj zadanie")
    Private ReadOnly _miFolderSesji As New ToolStripMenuItem("Otwórz folder sesji")
    Private ReadOnly _miFolderWyniku As New ToolStripMenuItem("Pokaż folder wyniku")
    Private ReadOnly _miUsun As New ToolStripMenuItem("Usuń z listy")

    Friend Sub New(serwis As KolejkaSesjiService, Optional dodajZBiezacegoWidoku As Func(Of DefinicjaZadaniaKolejki) = Nothing)
        If serwis Is Nothing Then Throw New ArgumentNullException(NameOf(serwis))
        _serwis = serwis
        _dodajZBiezacegoWidoku = dodajZBiezacegoWidoku

        Text = "Kolejka zadań"
        StartPosition = FormStartPosition.CenterParent
        MinimumSize = New Size(720, 440)
        Size = New Size(860, 520)

        ZbudujUklad()
        StylOkien.StylDialogu(Me, _btnUruchom, pokazIkone:=True)
        PodlaczZdarzenia()
        OdswiezListe()
    End Sub

    Private Sub ZbudujUklad()
        Dim pasekGorny As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .Padding = New Padding(8)
        }
        pasekGorny.Controls.Add(_btnUruchom)
        pasekGorny.Controls.Add(_btnWstrzymajPo)
        pasekGorny.Controls.Add(_btnPrzerwij)
        pasekGorny.Controls.Add(_btnDodaj)
        pasekGorny.Controls.Add(_btnRaport)
        _chkZatrzymajPoProblemie.Checked = Not _serwis.Wykonawca.KontynuujPoBledzie
        pasekGorny.Controls.Add(_chkZatrzymajPoProblemie)
        _btnDodaj.Visible = (_dodajZBiezacegoWidoku IsNot Nothing)

        _lstZadania.Columns.Add("Nazwa", 240)
        _lstZadania.Columns.Add("Operacja", 145)
        _lstZadania.Columns.Add("Format", 80)
        _lstZadania.Columns.Add("Stan", 145)
        _lstZadania.Columns.Add("Postęp", 70)
        _lstZadania.Columns.Add("Szczegóły", 240)

        _menuKontekstowe.Items.AddRange(New ToolStripItem() {
            _miEdytuj,
            New ToolStripSeparator(),
            _miWyzej,
            _miNizej,
            New ToolStripSeparator(),
            _miWznow,
            _miPowiel,
            _miAnuluj,
            New ToolStripSeparator(),
            _miFolderSesji,
            _miFolderWyniku,
            New ToolStripSeparator(),
            _miUsun
        })
        _lstZadania.ContextMenuStrip = _menuKontekstowe

        Dim panelDolny As New TableLayoutPanel() With {
            .Dock = DockStyle.Bottom,
            .AutoSize = True,
            .Padding = New Padding(10),
            .ColumnCount = 3,
            .RowCount = 3
        }
        panelDolny.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        panelDolny.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        panelDolny.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))

        panelDolny.Controls.Add(_lblBiezace, 0, 0)
        panelDolny.SetColumnSpan(_lblBiezace, 3)
        panelDolny.Controls.Add(_pasekPostepu, 0, 1)
        panelDolny.SetColumnSpan(_pasekPostepu, 3)
        Dim btnPomoc As New Button() With {.Name = "btnPomoc", .Text = "Pomoc", .AutoSize = True, .Margin = New Padding(0, 0, 10, 0), .Anchor = AnchorStyles.Left}
        AddHandler btnPomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.Kolejka)
        KeyPreview = True
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.Kolejka)
                                End If
                            End Sub
        panelDolny.Controls.Add(btnPomoc, 0, 2)
        _lblPodsumowanie.Anchor = AnchorStyles.Left
        panelDolny.Controls.Add(_lblPodsumowanie, 1, 2)
        panelDolny.Controls.Add(_btnPracujWTle, 2, 2)

        Dim pasekZadania As New FlowLayoutPanel() With {
            .Dock = DockStyle.Bottom,
            .AutoSize = True,
            .Padding = New Padding(8, 4, 8, 0)
        }
        pasekZadania.Controls.AddRange({_btnEdytuj, _btnWyzej, _btnNizej, _btnWznow, _btnUsun})
        _podpowiedzi.SetToolTip(_btnEdytuj, "Zmień nazwę lub lokalizację zaznaczonego zadania (dwuklik na liście).")
        _podpowiedzi.SetToolTip(_btnWyzej, "Wykonaj zaznaczone zadanie wcześniej.")
        _podpowiedzi.SetToolTip(_btnNizej, "Wykonaj zaznaczone zadanie później.")
        _podpowiedzi.SetToolTip(_btnWznow, "Wznów wstrzymane zadanie albo ponów zadanie z błędem.")
        _podpowiedzi.SetToolTip(_btnUsun, "Usuń zaznaczone zadanie z listy (klawisz Delete). Pobrane segmenty i mapy zostają na dysku.")

        _lblPusta.Text = "Brak zadań." & Environment.NewLine &
                         If(_dodajZBiezacegoWidoku IsNot Nothing,
                            "Przycisk ""+ Dodaj z okna głównego"" dodaje mapę z bieżącymi warstwami i obszarem.",
                            "Dodaj mapę poleceniem ""Dodaj do kolejki…"" w menu Sesja pobierania.")
        _lstZadania.Controls.Add(_lblPusta)

        Controls.Add(_lstZadania)
        Controls.Add(pasekZadania)
        Controls.Add(panelDolny)
        Controls.Add(pasekGorny)
    End Sub

    Private Sub PodlaczZdarzenia()
        AddHandler _serwis.KolejkaZmieniona, AddressOf NaKolejkeZmieniona
        AddHandler _serwis.PostepZmieniony, AddressOf NaPostepZmieniony
        AddHandler _serwis.PrzebiegZakonczony, AddressOf NaPrzebiegZakonczony

        AddHandler _btnUruchom.Click, AddressOf UruchomKlik
        AddHandler _btnWstrzymajPo.Click, Sub() _serwis.Wstrzymaj(TrybZatrzymaniaKolejki.PoZadaniu)
        AddHandler _btnPrzerwij.Click, Sub() _serwis.Wstrzymaj(TrybZatrzymaniaKolejki.PrzerwijIWstrzymaj)
        AddHandler _btnDodaj.Click, AddressOf DodajZBiezacegoKlik
        AddHandler _btnRaport.Click, AddressOf PokazOstatniRaport
        AddHandler _btnPracujWTle.Click, Sub() Hide()
        AddHandler _chkZatrzymajPoProblemie.CheckedChanged, Sub() _serwis.Wykonawca.KontynuujPoBledzie = Not _chkZatrzymajPoProblemie.Checked

        AddHandler _menuKontekstowe.Opening, AddressOf PrzygotujMenuKontekstowe
        AddHandler _btnEdytuj.Click, AddressOf EdytujWybrane
        AddHandler _btnWyzej.Click, Sub() PrzesunWybrane(-1)
        AddHandler _btnNizej.Click, Sub() PrzesunWybrane(1)
        AddHandler _btnWznow.Click, AddressOf WznowWybrane
        AddHandler _btnUsun.Click, AddressOf UsunWybrane
        AddHandler _lstZadania.SelectedIndexChanged, Sub() OdswiezPoleceniaZadania()
        AddHandler _lstZadania.DoubleClick, AddressOf EdytujWybrane
        AddHandler _lstZadania.KeyDown, AddressOf ListaKlawisz
        AddHandler _lstZadania.Resize, Sub() UlozOpisPustejKolejki()
        AddHandler _miEdytuj.Click, AddressOf EdytujWybrane
        AddHandler _miWyzej.Click, Sub() PrzesunWybrane(-1)
        AddHandler _miNizej.Click, Sub() PrzesunWybrane(1)
        AddHandler _miWznow.Click, AddressOf WznowWybrane
        AddHandler _miPowiel.Click, AddressOf PowielWybrane
        AddHandler _miAnuluj.Click, AddressOf AnulujWybrane
        AddHandler _miFolderSesji.Click, Sub() OtworzFolderWybranego(czyWynik:=False)
        AddHandler _miFolderWyniku.Click, Sub() OtworzFolderWybranego(czyWynik:=True)
        AddHandler _miUsun.Click, AddressOf UsunWybrane

        AddHandler FormClosing, Sub(s, e)
                                    If e.CloseReason = CloseReason.UserClosing AndAlso _serwis.CzyPracuje Then
                                        e.Cancel = True
                                        Hide()
                                    End If
                                End Sub
        AddHandler Disposed, Sub()
                                 _podpowiedzi.Dispose()
                                 RemoveHandler _serwis.KolejkaZmieniona, AddressOf NaKolejkeZmieniona
                                 RemoveHandler _serwis.PostepZmieniony, AddressOf NaPostepZmieniony
                                 RemoveHandler _serwis.PrzebiegZakonczony, AddressOf NaPrzebiegZakonczony
                             End Sub
    End Sub

    Private Sub NaKolejkeZmieniona(sender As Object, e As EventArgs)
        WykonajWUI(AddressOf OdswiezListe)
    End Sub

    Private Sub NaPostepZmieniony(sender As Object, e As PostepKolejkiEventArgs)
        WykonajWUI(Sub()
                       If _pomiarPostepu Is Nothing OrElse Not String.Equals(_ostatnieZadaniePostepu, e.IdZadania, StringComparison.Ordinal) Then
                           _ostatnieZadaniePostepu = e.IdZadania
                           _pomiarPostepu = New PomiarPostepu(100)
                       End If
                       _stany(e.IdZadania) = e.Stan
                       Dim pct = Math.Max(0, Math.Min(100, e.ProcentZadania))
                       _pasekPostepu.Value = pct
                       Dim szacunek = If(pct > 0 AndAlso pct < 100 AndAlso RegulyStanuKolejki.CzyAktywne(e.Stan),
                                         PomiarPostepu.OpisZProcentu(pct, _pomiarPostepu.Uplynelo), "")
                       _lblBiezace.Text = $"{RegulyStanuKolejki.OpisStanu(e.Stan)}: {e.Komunikat}" &
                                          If(Not String.IsNullOrEmpty(szacunek), szacunek, "")
                       For Each item As ListViewItem In _lstZadania.Items
                           If String.Equals(CStr(item.Tag), e.IdZadania, StringComparison.Ordinal) Then
                               item.SubItems(3).Text = RegulyStanuKolejki.OpisStanu(e.Stan)
                               item.SubItems(4).Text = $"{e.ProcentZadania}%"
                               item.SubItems(5).Text = e.Komunikat
                               Exit For
                           End If
                       Next
                       OdswiezPrzyciski()
                   End Sub)
    End Sub

    Private Sub NaPrzebiegZakonczony(sender As Object, raport As RaportZbiorczyKolejki)
        WykonajWUI(Sub()
                       OdswiezListe()
                       If Visible Then
                           PokazOknoRaportu(raport)
                       End If
                   End Sub)
    End Sub

    Private Sub PokazOknoRaportu(raport As RaportZbiorczyKolejki)
        If raport Is Nothing Then Return
        Using f As New FormRaportKolejki(raport)
            AddHandler f.PonowNieudaneKlikniete, Async Sub()
                                                      Try
                                                          If _serwis.PonowNieudane() > 0 Then
                                                              Await _serwis.UruchomKolejkeAsync()
                                                          End If
                                                      Catch ex As Exception
                                                          If Not IsDisposed AndAlso Not Disposing Then
                                                              MessageBox.Show(Me, OpisBledu.Z(ex), "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                                          End If
                                                      End Try
                                                  End Sub
            f.ShowDialog(Me)
        End Using
    End Sub

    Private Sub WykonajWUI(akcja As Action)
        If IsDisposed OrElse Disposing Then Return
        If InvokeRequired Then
            If IsHandleCreated Then
                Try
                    BeginInvoke(New Action(Sub()
                                               If IsDisposed OrElse Disposing Then Return
                                               akcja()
                                           End Sub))
                Catch ex As ObjectDisposedException
                Catch ex As InvalidOperationException
                End Try
            End If
        Else
            akcja()
        End If
    End Sub

    Private Sub OdswiezListe()
        Dim wybraneId = WybraneIdZadania()
        Dim zadania = _serwis.PobierzZadania()
        _lstZadania.BeginUpdate()
        Try
            _lstZadania.Items.Clear()
            _stany.Clear()
            For Each z In zadania
                _stany(z.Id) = z.Stan
                Dim item As New ListViewItem(z.Nazwa) With {.Tag = z.Id}
                item.SubItems.Add(RegulyStanuKolejki.OpisOperacji(z.RodzajOperacji))
                item.SubItems.Add(If(z.RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty, "—",
                                     If(z.Eksport.Rodzaj = RodzajEksportu.GeoTiff, NazwyWynikowSerii.NazwaFormatu(z.Eksport), z.Eksport.Rodzaj.ToString())))
                item.SubItems.Add(RegulyStanuKolejki.OpisStanu(z.Stan))
                item.SubItems.Add(If(z.Stan = StanZadaniaKolejki.Gotowe OrElse z.Stan = StanZadaniaKolejki.GotoweZOstrzezeniem, "100%", "0%"))
                item.SubItems.Add(If(z.KomunikatStanu, ""))
                If String.Equals(z.Id, wybraneId, StringComparison.Ordinal) Then item.Selected = True
                _lstZadania.Items.Add(item)
            Next
        Finally
            _lstZadania.EndUpdate()
        End Try

        Dim gotowe = zadania.AsEnumerable().Count(Function(z) z.Stan = StanZadaniaKolejki.Gotowe OrElse z.Stan = StanZadaniaKolejki.GotoweZOstrzezeniem)
        Dim oczekujace = zadania.AsEnumerable().Count(Function(z) z.Stan = StanZadaniaKolejki.Oczekuje)
        Dim uwaga = zadania.AsEnumerable().Count(Function(z) z.Stan = StanZadaniaKolejki.WymagaDecyzji OrElse z.Stan = StanZadaniaKolejki.Blad)
        _lblPodsumowanie.Text = $"Gotowe: {gotowe} z {zadania.Count}   •   Oczekujące: {oczekujace}   •   Wymagają uwagi: {uwaga}"
        _lblPusta.Visible = zadania.Count = 0
        UlozOpisPustejKolejki()
        If Not _serwis.CzyPracuje Then _lblBiezace.Text = RegulyStanuKolejki.OpisSpoczynku(_stany.Values)
        OdswiezPrzyciski()
    End Sub

    ''' <summary>Opis pustej listy leży pod nagłówkami kolumn.</summary>
    Private Sub UlozOpisPustejKolejki()
        _lblPusta.SetBounds(8, Font.Height * 4, Math.Max(0, _lstZadania.ClientSize.Width - 16), Font.Height * 4)
    End Sub

    Private Sub OdswiezPrzyciski()
        Dim pracuje = _serwis.CzyPracuje
        'metoda działa przy każdym zdarzeniu postępu, więc w trakcie pracy nie czyta bazy
        _btnUruchom.Enabled = Not pracuje AndAlso _serwis.PobierzZadania().Any(Function(z) z.Stan = StanZadaniaKolejki.Oczekuje)
        _btnWstrzymajPo.Enabled = pracuje
        _btnPrzerwij.Enabled = pracuje
        _btnRaport.Enabled = (_serwis.OstatniRaport IsNot Nothing)
        _btnPracujWTle.Text = If(pracuje, "Pracuj w tle", "Zamknij")
        OdswiezPoleceniaZadania()
    End Sub

    ''' <summary>Udostępnia przyciski pod listą według stanu zaznaczonego zadania.</summary>
    Private Sub OdswiezPoleceniaZadania()
        Dim id = WybraneIdZadania()
        Dim stan As StanZadaniaKolejki
        Dim jest = id IsNot Nothing AndAlso _stany.TryGetValue(id, stan)
        _btnEdytuj.Enabled = jest AndAlso RegulyStanuKolejki.CzyMoznaEdytowac(stan)
        _btnWyzej.Enabled = jest AndAlso RegulyStanuKolejki.CzyMoznaZmienicKolejnosc(stan)
        _btnNizej.Enabled = _btnWyzej.Enabled
        _btnWznow.Enabled = jest AndAlso (RegulyStanuKolejki.CzyMoznaWznowic(stan) OrElse RegulyStanuKolejki.CzyMoznaPonowic(stan))
        _btnUsun.Enabled = jest AndAlso Not RegulyStanuKolejki.CzyAktywne(stan)
    End Sub

    Private Sub ListaKlawisz(sender As Object, e As KeyEventArgs)
        If e.KeyCode <> Keys.Delete OrElse e.Modifiers <> Keys.None Then Return
        e.Handled = True
        If Not _btnUsun.Enabled Then Return
        UsunWybrane(sender, e)
    End Sub

    Private Async Sub UruchomKlik(sender As Object, e As EventArgs)
        If _serwis.CzyPracuje Then Return
        Try
            Await _serwis.UruchomKolejkeAsync()
        Catch ex As Exception
            If Not IsDisposed AndAlso Not Disposing Then
                MessageBox.Show(Me, OpisBledu.Z(ex), "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        End Try
    End Sub

    Private Sub DodajZBiezacegoKlik(sender As Object, e As EventArgs)
        If _dodajZBiezacegoWidoku Is Nothing Then Return
        Dim propozycja = _dodajZBiezacegoWidoku()
        If propozycja Is Nothing Then Return
        Using dlg As New FormDodajZadanie(propozycja, trybEdycjiNazwy:=False)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                _serwis.DodajZadanie(dlg.Zadanie)
            End If
        End Using
    End Sub

    Private Sub PokazOstatniRaport(sender As Object, e As EventArgs)
        PokazOknoRaportu(_serwis.OstatniRaport)
    End Sub

    Private Function WybraneIdZadania() As String
        If _lstZadania.SelectedItems.Count = 0 Then Return Nothing
        Return TryCast(_lstZadania.SelectedItems(0).Tag, String)
    End Function

    Private Sub PrzygotujMenuKontekstowe(sender As Object, e As System.ComponentModel.CancelEventArgs)
        Dim id = WybraneIdZadania()
        Dim z = If(id IsNot Nothing, _serwis.Magazyn.Pobierz(id), Nothing)
        If z Is Nothing Then
            e.Cancel = True
            Return
        End If
        _miEdytuj.Enabled = RegulyStanuKolejki.CzyMoznaEdytowac(z.Stan)
        _miWyzej.Enabled = RegulyStanuKolejki.CzyMoznaZmienicKolejnosc(z.Stan)
        _miNizej.Enabled = RegulyStanuKolejki.CzyMoznaZmienicKolejnosc(z.Stan)
        _miWznow.Enabled = RegulyStanuKolejki.CzyMoznaWznowic(z.Stan) OrElse RegulyStanuKolejki.CzyMoznaPonowic(z.Stan)
        _miPowiel.Enabled = Not RegulyStanuKolejki.CzyAktywne(z.Stan)
        _miAnuluj.Enabled = RegulyStanuKolejki.CzyMoznaAnulowac(z.Stan)
        _miFolderWyniku.Enabled = (z.RodzajOperacji <> RodzajOperacjiKolejki.PobierzSegmenty AndAlso
                                   Not String.IsNullOrWhiteSpace(z.Eksport.PlikDocelowy))
        _miUsun.Enabled = Not RegulyStanuKolejki.CzyAktywne(z.Stan)
    End Sub

    Private Sub EdytujWybrane(sender As Object, e As EventArgs)
        Dim id = WybraneIdZadania()
        Dim z = If(id IsNot Nothing, _serwis.Magazyn.Pobierz(id), Nothing)
        If z Is Nothing OrElse Not RegulyStanuKolejki.CzyMoznaEdytowac(z.Stan) Then Return
        Using dlg As New FormDodajZadanie(z, trybEdycjiNazwy:=True)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                If Not _serwis.ZaktualizujZadanie(dlg.Zadanie) Then
                    PokazUwage("Zmian nie zapisano, bo zadanie zostało w międzyczasie uruchomione, ukończone lub usunięte.")
                End If
            End If
        End Using
    End Sub

    Private Sub PrzesunWybrane(krok As Integer)
        Dim id = WybraneIdZadania()
        If id IsNot Nothing Then _serwis.PrzesunZadanie(id, krok)
    End Sub

    Private Sub WznowWybrane(sender As Object, e As EventArgs)
        Dim id = WybraneIdZadania()
        If id IsNot Nothing Then _serwis.WznowZadanie(id)
    End Sub

    Private Sub PokazUwage(tekst As String)
        MessageBox.Show(Me, tekst, "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub PowielWybrane(sender As Object, e As EventArgs)
        Dim id = WybraneIdZadania()
        If id Is Nothing Then Return
        Dim z = _serwis.Magazyn.Pobierz(id)
        If z Is Nothing Then Return
        Dim kopia = z.Kopia()
        kopia.Id = Guid.NewGuid().ToString("N")
        kopia.Nazwa = z.Nazwa & " (kopia)"
        kopia.Stan = StanZadaniaKolejki.Oczekuje
        kopia.KomunikatStanu = ""
        kopia.IdZadaniaNadrzednego = ""
        kopia.Kolejnosc = 0 'nowy numer na końcu listy; z numerem oryginału zadań nie dało się przesuwać
        kopia.UtworzonoUtc = DateTime.UtcNow
        Using dlg As New FormDodajZadanie(kopia, trybEdycjiNazwy:=False)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                _serwis.DodajZadanie(dlg.Zadanie)
            End If
        End Using
    End Sub

    Private Sub AnulujWybrane(sender As Object, e As EventArgs)
        Dim id = WybraneIdZadania()
        If id Is Nothing OrElse _serwis.AnulujZadanie(id) Then Return
        Dim z = _serwis.Magazyn.Pobierz(id)
        If z IsNot Nothing AndAlso RegulyStanuKolejki.CzyAktywne(z.Stan) Then
            PokazUwage("To zadanie wykonuje inna uruchomiona kopia programu. Anuluj je w tamtym oknie.")
        End If
    End Sub

    Private Sub UsunWybrane(sender As Object, e As EventArgs)
        Dim id = WybraneIdZadania()
        If id Is Nothing Then Return
        'usuniętego zadania nie da się przywrócić, więc przycisk, menu i klawisz Delete pytają tak samo
        If MessageBox.Show(Me, $"Usunąć z listy zadanie ""{_lstZadania.SelectedItems(0).Text}""?", "Kolejka zadań",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            _serwis.UsunZadanie(id)
        Catch ex As InvalidOperationException
            PokazUwage(OpisBledu.Z(ex))
        End Try
    End Sub

    Private Sub OtworzFolderWybranego(czyWynik As Boolean)
        Dim id = WybraneIdZadania()
        Dim z = If(id IsNot Nothing, _serwis.Magazyn.Pobierz(id), Nothing)
        If z Is Nothing Then Return
        Dim folder = If(czyWynik, Path.GetDirectoryName(z.Eksport.PlikDocelowy), z.FolderSesji)
        If String.IsNullOrWhiteSpace(folder) OrElse Not Directory.Exists(folder) Then
            MessageBox.Show(Me, "Folder nie istnieje jeszcze na dysku.", "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        Process.Start(New ProcessStartInfo("explorer.exe", $"""{folder}""") With {.UseShellExecute = True})
    End Sub

End Class

'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports MapoTero.Core

Partial Public Class Form1

    Private Enum WidokKatalogu
        Wszystkie = 0
        Ulubione = 1
        Ostatnie = 2
    End Enum

    Private NotInheritable Class NiedostepnaWarstwaWDrzewie
        Public Property Odnosnik As OdnosnikWarstwy
        Public Property Etykieta As String = ""
    End Class

    Private NotInheritable Class CelMenuKatalogu
        Public Property Warstwa As WarstwaWDrzewie
        Public Property Niedostepna As NiedostepnaWarstwaWDrzewie
        Public Property Odnosnik As OdnosnikWarstwy
        Public Property Etykieta As String = ""
        Public Property WGrupieUlubionych As Boolean
    End Class

    Private Const GrupaUlubionych As String = "★ Ulubione"
    Private Const KluczGrupyUlubionych As String = "/__ulubione__"

    Private _widokKatalogu As WidokKatalogu = WidokKatalogu.Wszystkie
    Private _ulubione As New UlubioneWarstwy()
    Private _historia As New HistoriaWarstw()
    Private _indeksWarstw As New IndeksWarstwZbiorow()
    Private _ostrzezenieUlubionychPokazane As Boolean
    Private _ostrzezenieHistoriiPokazane As Boolean
    Private _katalogZainicjalizowany As Boolean
    Private _odtwarzanieSesji As Boolean

    Private _menuWidokuKatalogu As ContextMenuStrip
    Private _menuKataloguWarstw As ContextMenuStrip
    Private _celMenuKatalogu As CelMenuKatalogu
    Private ReadOnly _ostatniWyborWidoku As New Dictionary(Of WidokKatalogu, String)()
    Private ReadOnly _ostatniGornyWidoku As New Dictionary(Of WidokKatalogu, String)()

    Private Function SciezkaUlubionych() As String
        Return Program.SciezkaPlikuStanu(UlubioneWarstwy.NazwaPliku)
    End Function

    Private Function SciezkaHistorii() As String
        Return Program.SciezkaPlikuStanu(HistoriaWarstw.NazwaPliku)
    End Function

    Private Sub InicjalizujKatalogWarstwUklad()
        If _btnWidokKatalogu IsNot Nothing Then
            AddHandler _btnWidokKatalogu.Click, AddressOf BtnWidokKatalogu_Click
        End If
        If _pustyKatalogEtykieta IsNot Nothing AndAlso tvWarstwy.Parent IsNot Nothing Then
            Dim uklad = tvWarstwy.Parent
            If TypeOf uklad Is TableLayoutPanel Then
                Dim tlp = DirectCast(uklad, TableLayoutPanel)
                Dim kontener As New Panel With {.Dock = DockStyle.Fill, .Margin = Padding.Empty, .Padding = Padding.Empty}
                Dim poz = tlp.GetPositionFromControl(tvWarstwy)
                tlp.Controls.Remove(tvWarstwy)
                _pustyKatalogEtykieta.Parent?.Controls.Remove(_pustyKatalogEtykieta)
                tvWarstwy.Dock = DockStyle.Fill
                _pustyKatalogEtykieta.Dock = DockStyle.Fill
                kontener.Controls.Add(tvWarstwy)
                kontener.Controls.Add(_pustyKatalogEtykieta)
                tlp.Controls.Add(kontener, poz.Column, poz.Row)
                _pustyKatalogEtykieta.BringToFront()
            End If
        End If

        InicjalizujMenuKatalogu()
        AddHandler tvWarstwy.MouseDown, AddressOf TvWarstwy_MouseDownDlaMenu
        AddHandler tvWarstwy.KeyDown, AddressOf TvWarstwy_KeyDownDlaMenu
        AddHandler tvWarstwy.AfterExpand, AddressOf TvWarstwy_PoZmianieRozwiniecia
        AddHandler tvWarstwy.AfterCollapse, AddressOf TvWarstwy_PoZmianieRozwiniecia
        AddHandler Me.FormClosed, Sub()
                                      _menuWidokuKatalogu?.Dispose()
                                      _menuKataloguWarstw?.Dispose()
                                  End Sub
        OdswiezNaglowekWidokuKatalogu()
    End Sub

    Private Sub WczytajUlubioneIHistorieJesliTrzeba()
        If _katalogZainicjalizowany Then Exit Sub
        _katalogZainicjalizowany = True

        Dim odczytU = UlubioneWarstwy.Wczytaj(SciezkaUlubionych())
        _ulubione = odczytU.Lista
        UstawDomyslneRozwiniecieUlubionych()
        If odczytU.Lista.CzyZablokowanyZapis AndAlso Not _ostrzezenieUlubionychPokazane Then
            _ostrzezenieUlubionychPokazane = True
            'Color.Red: tylko ten kolor chroni komunikat przed zastąpieniem przy starcie programu
            Komunikat("Uwaga: " & odczytU.Blad & " Plik ulubionych pozostał nienaruszony.", Color.Red)
        End If

        Dim odczytH = HistoriaWarstw.Wczytaj(SciezkaHistorii())
        _historia = odczytH.Historia
        If odczytH.Historia.CzyZablokowanyZapis AndAlso Not _ostrzezenieHistoriiPokazane Then
            _ostrzezenieHistoriiPokazane = True
            Komunikat("Uwaga: " & odczytH.Blad & " Plik historii pozostał nienaruszony.", Color.Red)
        End If
    End Sub

    Private Sub OdbudujIndeksWarstw()
        Dim nowy As New IndeksWarstwZbiorow()
        For Each z In _zbiory
            If z IsNot Nothing AndAlso z.Plik IsNot Nothing Then
                nowy.DodajZbior(z.Nazwa, z.Plik)
            End If
        Next
        _indeksWarstw = nowy
    End Sub

    Private Function OdnosnikDlaWarstwy(w As WarstwaWDrzewie) As OdnosnikWarstwy
        If w Is Nothing OrElse w.Zbior Is Nothing OrElse w.Zbior.Plik Is Nothing Then Return Nothing
        Return New OdnosnikWarstwy(w.Zbior.Nazwa, w.Warstwa, w.Zbior.Plik.EfektywnyTyp, w.Nazwa)
    End Function

    Private Function OdnosnikDlaWarstwyKompozycji(w As WarstwaWybrana) As OdnosnikWarstwy
        If w Is Nothing OrElse String.IsNullOrWhiteSpace(w.Zbior) OrElse String.IsNullOrWhiteSpace(w.Nazwa) Then Return Nothing
        Dim z = ZnajdzZbior(w.Zbior)
        Dim typ = If(z?.Plik IsNot Nothing, z.Plik.EfektywnyTyp, w.TypZrodla)
        Dim etykieta = NazwaWarstwy(w)
        Return New OdnosnikWarstwy(w.Zbior, w.Nazwa, typ, etykieta)
    End Function

    Private Function TekstPodpowiedziSzukaniaKatalogu() As String
        Select Case _widokKatalogu
            Case WidokKatalogu.Ulubione : Return "Szukaj w ulubionych…"
            Case WidokKatalogu.Ostatnie : Return "Szukaj w ostatnich…"
            Case Else : Return "Szukaj warstwy…"
        End Select
    End Function

    Private Sub OdswiezNaglowekWidokuKatalogu()
        Dim czyPlaski = (_widokKatalogu <> WidokKatalogu.Wszystkie)
        If _btnWidokKatalogu IsNot Nothing Then
            Dim napis As String
            Select Case _widokKatalogu
                Case WidokKatalogu.Ulubione
                    napis = "★ Ulubione (" & _ulubione.Liczba & ") ▾"
                Case WidokKatalogu.Ostatnie
                    napis = "◷ Ostatnie (" & _historia.Liczba & ") ▾"
                Case Else
                    napis = "Katalog warstw ▾"
            End Select
            If _btnWidokKatalogu.Text <> napis Then _btnWidokKatalogu.Text = napis
        End If
        If _ukladFiltraKatalogu IsNot Nothing AndAlso _ukladFiltraKatalogu.ColumnStyles.Count >= 2 Then
            btnZwinRozwin.Visible = Not czyPlaski
            _ukladFiltraKatalogu.ColumnStyles(1).Width = If(czyPlaski, 0, Px(62))
        End If
        If _podpowiedzSzukajWarstwy IsNot Nothing AndAlso _podpowiedzSzukajWarstwy.Parent IsNot Nothing Then
            _podpowiedzSzukajWarstwy.Parent.PerformLayout()
        End If
    End Sub

    Private Sub UstawWidokKatalogu(nowy As WidokKatalogu)
        If _widokKatalogu = nowy Then Exit Sub
        If tvWarstwy.SelectedNode IsNot Nothing Then
            _ostatniWyborWidoku(_widokKatalogu) = tvWarstwy.SelectedNode.Name
        End If
        If tvWarstwy.TopNode IsNot Nothing Then
            _ostatniGornyWidoku(_widokKatalogu) = tvWarstwy.TopNode.Name
        End If

        _widokKatalogu = nowy
        PonowOdczytNiedostepnychList()
        OdswiezNaglowekWidokuKatalogu()
        BudujDrzewo()

        Dim zapisanyWybor As String = Nothing
        If _ostatniWyborWidoku.TryGetValue(_widokKatalogu, zapisanyWybor) AndAlso Not String.IsNullOrEmpty(zapisanyWybor) Then
            Dim znalezione = tvWarstwy.Nodes.Find(zapisanyWybor, True)
            If znalezione.Length > 0 Then tvWarstwy.SelectedNode = znalezione(0)
        End If
        Dim zapisanyGorny As String = Nothing
        If _ostatniGornyWidoku.TryGetValue(_widokKatalogu, zapisanyGorny) AndAlso Not String.IsNullOrEmpty(zapisanyGorny) AndAlso tvWarstwy.IsHandleCreated Then
            Dim gorny = tvWarstwy.Nodes.Find(zapisanyGorny, True)
            If gorny.Length > 0 Then tvWarstwy.TopNode = gorny(0)
        End If
    End Sub

    Private Sub BtnWidokKatalogu_Click(sender As Object, e As EventArgs)
        If _menuWidokuKatalogu Is Nothing Then
            _menuWidokuKatalogu = MenuBudowanePrzyOtwarciu.Utworz(AddressOf MenuWidokuKatalogu_Opening)
        End If
        _menuWidokuKatalogu.Show(_btnWidokKatalogu, New Point(0, _btnWidokKatalogu.Height))
    End Sub

    Private Sub MenuWidokuKatalogu_Opening(sender As Object, e As CancelEventArgs)
        _menuWidokuKatalogu.Items.Clear()
        Dim mWszystkie As New ToolStripMenuItem("Wszystkie warstwy") With {.Checked = (_widokKatalogu = WidokKatalogu.Wszystkie)}
        AddHandler mWszystkie.Click, Sub() UstawWidokKatalogu(WidokKatalogu.Wszystkie)

        Dim mUlubione As New ToolStripMenuItem("★ Ulubione (" & _ulubione.Liczba & ")") With {.Checked = (_widokKatalogu = WidokKatalogu.Ulubione)}
        AddHandler mUlubione.Click, Sub() UstawWidokKatalogu(WidokKatalogu.Ulubione)

        Dim mOstatnie As New ToolStripMenuItem("◷ Ostatnie (" & _historia.Liczba & ")") With {.Checked = (_widokKatalogu = WidokKatalogu.Ostatnie)}
        AddHandler mOstatnie.Click, Sub() UstawWidokKatalogu(WidokKatalogu.Ostatnie)

        _menuWidokuKatalogu.Items.AddRange({mWszystkie, mUlubione, mOstatnie})
    End Sub

    Private Sub BudujWidokPlaski(fraza As String, szukanie As Boolean)
        Dim wpisy As New List(Of Tuple(Of OdnosnikWarstwy, DateTime?))()
        If _widokKatalogu = WidokKatalogu.Ulubione Then
            For Each u In _ulubione.Pozycje
                wpisy.Add(Tuple.Create(u, CType(Nothing, DateTime?)))
            Next
        ElseIf _widokKatalogu = WidokKatalogu.Ostatnie Then
            For Each h In _historia.Wpisy
                wpisy.Add(Tuple.Create(h.Odnosnik, CType(h.OstatnieUzycieUtc, DateTime?)))
            Next
        End If

        ' Policz zbieżne etykiety, aby dopisać nazwę zbioru tylko tam, gdzie potrzeba (lub gdy warstwa niedostępna)
        Dim dopasowania As New List(Of Tuple(Of OdnosnikWarstwy, DopasowanaWarstwa, DateTime?))()
        Dim licznikiNazw As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
        For Each item In wpisy
            Dim etykietaKat = ZnajdzEtykieteWKatalogu(item.Item1)
            Dim dop = _indeksWarstw.Dopasuj(item.Item1, etykietaKat)
            dopasowania.Add(Tuple.Create(item.Item1, dop, item.Item2))
            Dim kluczNazwy = If(dop.EtykietaWyswietlana, "")
            licznikiNazw(kluczNazwy) = If(licznikiNazw.ContainsKey(kluczNazwy), licznikiNazw(kluczNazwy) + 1, 1)
        Next

        For Each d In dopasowania
            Dim odn = d.Item1
            Dim dop = d.Item2
            Dim czasUtc = d.Item3
            Dim nazwaBazowa = dop.EtykietaWyswietlana
            Dim pokazZbior = Not dop.Dostepna OrElse licznikiNazw(nazwaBazowa) > 1
            Dim tekstWezla = If(pokazZbior, nazwaBazowa & " (" & odn.Zbior & ")", nazwaBazowa)
            If _ulubione.Zawiera(odn) Then
                tekstWezla = "★ " & tekstWezla
            End If

            If szukanie AndAlso Not FiltrWarstw.Pasuje(odn.Zbior, nazwaBazowa & " " & odn.Warstwa, fraza) Then
                Continue For
            End If

            If dop.Dostepna Then
                Dim z = ZnajdzZbior(dop.NazwaZbioru)
                If z Is Nothing OrElse z.Plik Is Nothing Then Continue For
                Dim wezel = WezelWarstwy(z, dop.Warstwa.Nazwa, nazwaBazowa, "/" & _widokKatalogu.ToString())
                wezel.Text = tekstWezla
                If czasUtc.HasValue Then
                    Dim lokalny = czasUtc.Value.ToLocalTime()
                    Dim opisCzasu = "Ostatnio użyta: " & lokalny.ToString("yyyy-MM-dd HH:mm")
                    wezel.ToolTipText = If(wezel.ToolTipText <> "", wezel.ToolTipText & vbCrLf & opisCzasu, opisCzasu)
                    Dim wd = DrzewoWarstw.WarstwaWezla(wezel)
                    If wd IsNot Nothing Then wd.OpisBazowy = wezel.ToolTipText
                End If
                tvWarstwy.Nodes.Add(wezel)
            Else
                Dim wezelNiedostepny As New TreeNode(tekstWezla & " — niedostępna") With {
                    .Name = "/" & _widokKatalogu.ToString() & "/niedostepna/" & odn.Zbior & "|" & odn.Warstwa & "|" & CInt(odn.Typ),
                    .ForeColor = SystemColors.GrayText,
                    .ToolTipText = "Warstwa nie została znaleziona w bieżących zbiorach map (" & odn.Zbior & " / " & odn.Warstwa & "). Możesz ją usunąć z listy.",
                    .Tag = New NiedostepnaWarstwaWDrzewie With {.Odnosnik = odn, .Etykieta = nazwaBazowa}
                }
                tvWarstwy.Nodes.Add(wezelNiedostepny)
            End If
        Next
    End Sub

    Private Function ZnajdzEtykieteWKatalogu(odn As OdnosnikWarstwy) As String
        If _katalog Is Nothing OrElse odn Is Nothing Then Return ""
        For Each g In _katalog.Grupy
            For Each w In g.WszystkieWarstwy()
                If String.Equals(w.Zbior, odn.Zbior, StringComparison.OrdinalIgnoreCase) AndAlso
                   String.Equals(w.Warstwa, odn.Warstwa, StringComparison.Ordinal) Then
                    Return w.Nazwa
                End If
            Next
        Next
        Return ""
    End Function

    Private Sub OdswiezPustyStanKatalogu(szukanie As Boolean)
        If _pustyKatalogEtykieta Is Nothing Then Exit Sub
        If tvWarstwy.Nodes.Count > 0 Then
            _pustyKatalogEtykieta.Visible = False
            Exit Sub
        End If

        Dim tekst As String
        If szukanie Then
            tekst = "Brak warstw pasujących do wpisanej frazy."
        ElseIf _widokKatalogu = WidokKatalogu.Ulubione Then
            tekst = "Brak ulubionych warstw." & vbCrLf & "Kliknij prawym przyciskiem myszy dowolną warstwę w katalogu i wybierz ""Dodaj do ulubionych""."
        ElseIf _widokKatalogu = WidokKatalogu.Ostatnie Then
            tekst = If(_historia.Wlaczona,
                       "Brak ostatnio używanych warstw." & vbCrLf & "Pojawią się tu warstwy wybrane do mapy lub otwarte w podglądzie próbki.",
                       "Zapamiętywanie używanych warstw jest wyłączone." & vbCrLf & "Możesz je włączyć w menu pod prawym przyciskiem myszy.")
        Else
            tekst = "Brak warstw w katalogu."
        End If
        _pustyKatalogEtykieta.Text = tekst
        _pustyKatalogEtykieta.Visible = True
        _pustyKatalogEtykieta.BringToFront()
    End Sub

    Private Sub UstawDomyslneRozwiniecieUlubionych()
        If _ulubione.Liczba > 0 Then
            _rozwinieteZbiory.Add(KluczGrupyUlubionych)
        Else
            _rozwinieteZbiory.Remove(KluczGrupyUlubionych)
        End If
    End Sub

    Private Shared Function CzyWezelWGrupieUlubionych(wezel As TreeNode) As Boolean
        Return wezel IsNot Nothing AndAlso wezel.Name.StartsWith(KluczGrupyUlubionych & "/", StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>
    ''' Gałąź „★ Ulubione” na początku pełnego katalogu: bez wyszukiwania zawsze widoczna (pusta pozostaje zwinięta),
    ''' przy wyszukiwaniu pokazywana tylko wtedy, gdy zawiera pasujące warstwy.
    ''' </summary>
    Private Function WezelGrupyUlubionych(fraza As String, szukanie As Boolean) As TreeNode
        If _ulubione.Liczba = 0 Then
            If szukanie Then Return Nothing
            Return New TreeNode(GrupaUlubionych) With {
                .Name = KluczGrupyUlubionych,
                .Tag = GrupaUlubionych,
                .ToolTipText = "Brak ulubionych warstw." & vbCrLf & "Kliknij gwiazdkę przy warstwie lub prawym przyciskiem myszy wybierz ""Dodaj do ulubionych""."
            }
        End If

        Dim grupa As New TreeNode(GrupaUlubionych) With {
            .Name = KluczGrupyUlubionych,
            .Tag = GrupaUlubionych,
            .ToolTipText = "Ulubione warstwy (" & _ulubione.Liczba & "). Kliknij prawym przyciskiem myszy na warstwie, aby zmienić kolejność lub usunąć z ulubionych."
        }

        Dim dopasowania As New List(Of Tuple(Of OdnosnikWarstwy, DopasowanaWarstwa))()
        Dim licznikiNazw As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
        For Each u In _ulubione.Pozycje
            Dim etykietaKat = ZnajdzEtykieteWKatalogu(u)
            Dim dop = _indeksWarstw.Dopasuj(u, etykietaKat)
            dopasowania.Add(Tuple.Create(u, dop))
            Dim kluczNazwy = If(dop.EtykietaWyswietlana, "")
            licznikiNazw(kluczNazwy) = If(licznikiNazw.ContainsKey(kluczNazwy), licznikiNazw(kluczNazwy) + 1, 1)
        Next

        For Each d In dopasowania
            Dim odn = d.Item1
            Dim dop = d.Item2
            Dim nazwaBazowa = dop.EtykietaWyswietlana
            If szukanie AndAlso Not FiltrWarstw.Pasuje(GrupaUlubionych & " " & odn.Zbior, nazwaBazowa & " " & odn.Warstwa, fraza) Then
                Continue For
            End If

            Dim pokazZbior = Not dop.Dostepna OrElse licznikiNazw(nazwaBazowa) > 1
            Dim tekstWezla = If(pokazZbior, nazwaBazowa & " (" & odn.Zbior & ")", nazwaBazowa)

            If dop.Dostepna Then
                Dim z = ZnajdzZbior(dop.NazwaZbioru)
                If z Is Nothing OrElse z.Plik Is Nothing Then Continue For
                Dim wezel = WezelWarstwy(z, dop.Warstwa.Nazwa, nazwaBazowa, KluczGrupyUlubionych)
                wezel.Text = tekstWezla
                grupa.Nodes.Add(wezel)
            Else
                Dim wezelNiedostepny As New TreeNode(tekstWezla & " — niedostępna") With {
                    .Name = KluczGrupyUlubionych & "/niedostepna/" & odn.Zbior & "|" & odn.Warstwa & "|" & CInt(odn.Typ),
                    .ForeColor = SystemColors.GrayText,
                    .ToolTipText = "Warstwa nie została znaleziona w bieżących zbiorach map (" & odn.Zbior & " / " & odn.Warstwa & "). Możesz ją usunąć z ulubionych.",
                    .Tag = New NiedostepnaWarstwaWDrzewie With {.Odnosnik = odn, .Etykieta = nazwaBazowa}
                }
                grupa.Nodes.Add(wezelNiedostepny)
            End If
        Next

        If szukanie AndAlso grupa.Nodes.Count = 0 Then Return Nothing
        Return grupa
    End Function

    Private Sub ZastosujOznaczenieUlubionejNaWezle(wezel As TreeNode, w As WarstwaWDrzewie)
        If wezel Is Nothing OrElse w Is Nothing Then Exit Sub
        If CzyWezelWGrupieUlubionych(wezel) Then Exit Sub
        Dim odn = OdnosnikDlaWarstwy(w)
        If odn Is Nothing Then Exit Sub
        Dim czyUlubiona = _ulubione.Zawiera(odn)
        If _widokKatalogu = WidokKatalogu.Wszystkie Then
            Dim docelowy = If(czyUlubiona, "★ " & w.Nazwa, w.Nazwa)
            If wezel.Text <> docelowy Then wezel.Text = docelowy
        End If
    End Sub

    Private Sub TvWarstwy_PoZmianieRozwiniecia(sender As Object, e As TreeViewEventArgs)
        If _synchronizacjaDrzewa OrElse _widokKatalogu <> WidokKatalogu.Wszystkie OrElse SzukanieWarstw Then Exit Sub
        If e.Node Is Nothing OrElse Not DrzewoWarstw.CzyGrupa(e.Node) Then Exit Sub
        If e.Node.IsExpanded Then
            _rozwinieteZbiory.Add(e.Node.Name)
        Else
            _rozwinieteZbiory.Remove(e.Node.Name)
        End If
    End Sub

    Private Sub InicjalizujMenuKatalogu()
        _menuKataloguWarstw = MenuBudowanePrzyOtwarciu.Utworz(AddressOf MenuKataloguWarstw_Opening)
    End Sub

    Private Sub TvWarstwy_MouseDownDlaMenu(sender As Object, e As MouseEventArgs)
        If e.Button <> MouseButtons.Right Then Exit Sub
        Dim hit = tvWarstwy.HitTest(e.Location)
        Dim wezel = If(hit.Node IsNot Nothing AndAlso e.Y >= hit.Node.Bounds.Top AndAlso e.Y < hit.Node.Bounds.Bottom, hit.Node, Nothing)
        If wezel IsNot Nothing Then tvWarstwy.SelectedNode = wezel
        PokazMenuKontekstoweKatalogu(wezel, e.Location)
    End Sub

    Private Sub TvWarstwy_KeyDownDlaMenu(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Apps OrElse (e.Shift AndAlso e.KeyCode = Keys.F10) Then
            Dim wezel = tvWarstwy.SelectedNode
            Dim punkt As Point
            If wezel IsNot Nothing AndAlso wezel.IsVisible Then
                punkt = New Point(Math.Min(tvWarstwy.ClientSize.Width - 10, wezel.Bounds.Left + Px(20)), wezel.Bounds.Bottom)
            Else
                punkt = New Point(Px(16), Px(16))
            End If
            PokazMenuKontekstoweKatalogu(wezel, punkt)
            e.Handled = True
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub PokazMenuKontekstoweKatalogu(wezel As TreeNode, punkt As Point)
        If _menuKataloguWarstw Is Nothing Then InicjalizujMenuKatalogu()
        _celMenuKatalogu = UtworzCelMenuKatalogu(wezel)
        If _celMenuKatalogu Is Nothing AndAlso _widokKatalogu <> WidokKatalogu.Ostatnie Then Exit Sub
        _menuKataloguWarstw.Show(tvWarstwy, punkt)
    End Sub

    Private Function UtworzCelMenuKatalogu(wezel As TreeNode) As CelMenuKatalogu
        If wezel Is Nothing Then Return Nothing
        Dim w = DrzewoWarstw.WarstwaWezla(wezel)
        If w IsNot Nothing Then
            Return New CelMenuKatalogu With {
                .Warstwa = w,
                .Odnosnik = OdnosnikDlaWarstwy(w),
                .Etykieta = w.Nazwa,
                .WGrupieUlubionych = CzyWezelWGrupieUlubionych(wezel)
            }
        End If
        Dim niedost = TryCast(wezel.Tag, NiedostepnaWarstwaWDrzewie)
        If niedost IsNot Nothing Then
            Return New CelMenuKatalogu With {
                .Niedostepna = niedost,
                .Odnosnik = niedost.Odnosnik,
                .Etykieta = niedost.Etykieta,
                .WGrupieUlubionych = CzyWezelWGrupieUlubionych(wezel)
            }
        End If
        Return Nothing
    End Function

    Private Sub MenuKataloguWarstw_Opening(sender As Object, e As CancelEventArgs)
        _menuKataloguWarstw.Items.Clear()
        Dim cel = _celMenuKatalogu
        If cel Is Nothing AndAlso _widokKatalogu <> WidokKatalogu.Ostatnie Then
            e.Cancel = True
            Exit Sub
        End If

        If cel IsNot Nothing AndAlso cel.Warstwa IsNot Nothing Then
            Dim w = cel.Warstwa
            Dim wybrana = _zestaw.Zawiera(w.Zbior.Plik.Adres, w.Warstwa)
            Dim zablokowane = (_przerwanie IsNot Nothing) OrElse PasekKreatoraAktywny()
            Dim mWybor As New ToolStripMenuItem(If(wybrana, "Usuń z wybranych warstw", "Dodaj do wybranych warstw")) With {
                .Enabled = Not zablokowane
            }
            AddHandler mWybor.Click, Sub()
                                         If PobieranieTrwa("Zmiana listy warstw") Then Exit Sub
                                         If wybrana Then UsunWarstweZbioru(w) Else DodajWarstwe(w)
                                         OdswiezZaznaczeniaDrzewa()
                                     End Sub
            _menuKataloguWarstw.Items.Add(mWybor)
        End If

        If cel IsNot Nothing AndAlso cel.Odnosnik IsNot Nothing Then
            Dim odn = cel.Odnosnik
            Dim czyUlubiona = _ulubione.Zawiera(odn)
            If cel.Warstwa IsNot Nothing OrElse czyUlubiona Then
                Dim mUlub As New ToolStripMenuItem(If(czyUlubiona, "Usuń z ulubionych", "★ Dodaj do ulubionych"))
                AddHandler mUlub.Click, Sub() PrzelaczUlubiona(odn, Not czyUlubiona)
                _menuKataloguWarstw.Items.Add(mUlub)
            End If

            If (_widokKatalogu = WidokKatalogu.Ulubione OrElse cel.WGrupieUlubionych) AndAlso Not SzukanieWarstw AndAlso czyUlubiona Then
                Dim ix = _ulubione.Indeks(odn)
                If ix >= 0 Then
                    Dim mWyzej As New ToolStripMenuItem("Przesuń wyżej") With {.Enabled = (ix > 0)}
                    AddHandler mWyzej.Click, Sub() PrzesunUlubiona(odn, -1)
                    Dim mNizej As New ToolStripMenuItem("Przesuń niżej") With {.Enabled = (ix < _ulubione.Liczba - 1)}
                    AddHandler mNizej.Click, Sub() PrzesunUlubiona(odn, 1)
                    _menuKataloguWarstw.Items.Add(mWyzej)
                    _menuKataloguWarstw.Items.Add(mNizej)
                End If
            End If

            If (_widokKatalogu <> WidokKatalogu.Wszystkie OrElse cel.WGrupieUlubionych) AndAlso cel.Warstwa IsNot Nothing Then
                _menuKataloguWarstw.Items.Add(New ToolStripSeparator())
                Dim mPokaz As New ToolStripMenuItem("Pokaż w katalogu")
                AddHandler mPokaz.Click, Sub() PokazWarstweWPełnymKatalogu(odn)
                _menuKataloguWarstw.Items.Add(mPokaz)
            End If

            If cel.Warstwa IsNot Nothing Then
                _menuKataloguWarstw.Items.Add(New ToolStripSeparator())
                Dim mDiag As New ToolStripMenuItem("Sprawdź działanie warstwy…")
                AddHandler mDiag.Click, Sub() UruchomDiagnostykeWarstwy(cel.Warstwa)
                _menuKataloguWarstw.Items.Add(mDiag)
            End If
        End If

        If _widokKatalogu = WidokKatalogu.Ostatnie Then
            If _menuKataloguWarstw.Items.Count > 0 Then _menuKataloguWarstw.Items.Add(New ToolStripSeparator())
            If cel IsNot Nothing AndAlso cel.Odnosnik IsNot Nothing Then
                Dim odn = cel.Odnosnik
                Dim mUsunHist As New ToolStripMenuItem("Usuń z historii")
                AddHandler mUsunHist.Click, Sub()
                                                If ZmienHistorieZMenu(Function(h) h.Usun(odn)) Then BeginInvoke(Sub() BudujDrzewo())
                                            End Sub
                _menuKataloguWarstw.Items.Add(mUsunHist)
            End If

            Dim mWyczysc As New ToolStripMenuItem("Wyczyść historię…") With {.Enabled = (_historia.Liczba > 0)}
            AddHandler mWyczysc.Click, Sub()
                                           If MessageBox.Show(Me, "Czy wyczyścić listę ostatnio używanych warstw? Ulubione warstwy pozostaną bez zmian.",
                                                              "Historia warstw", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
                                               If ZmienHistorieZMenu(Function(h) h.Wyczysc()) Then BudujDrzewo()
                                           End If
                                       End Sub
            _menuKataloguWarstw.Items.Add(mWyczysc)

            Dim mZapamietuj As New ToolStripMenuItem("Zapamiętuj używane warstwy") With {.Checked = _historia.Wlaczona}
            AddHandler mZapamietuj.Click, Sub()
                                              Dim wlacz = Not _historia.Wlaczona
                                              Dim zapisano = ZmienHistorieZMenu(
                                                  Function(h)
                                                      If h.Wlaczona = wlacz Then Return False
                                                      h.Wlaczona = wlacz
                                                      Return True
                                                  End Function)
                                              If zapisano AndAlso _widokKatalogu = WidokKatalogu.Ostatnie Then BudujDrzewo()
                                          End Sub
            _menuKataloguWarstw.Items.Add(mZapamietuj)
        End If

        If _menuKataloguWarstw.Items.Count = 0 Then e.Cancel = True
    End Sub

    Private Function PasekKreatoraAktywny() As Boolean
        Return PasekKreatoraOtwarty()
    End Function

    Private Sub PrzelaczUlubiona(odn As OdnosnikWarstwy, dodac As Boolean)
        If odn Is Nothing Then Exit Sub
        ' Ochronę uszkodzonego pliku sprawdza ZastosujZmianeNaPliku na aktualnej treści - plik zajęty tylko przy starcie
        ' nie może blokować ulubionych do końca pracy programu
        Dim byloPusto = (_ulubione.Liczba = 0)
        Dim wynik = UlubioneWarstwy.ZastosujZmianeNaPliku(SciezkaUlubionych(),
            Function(lista) If(dodac, lista.Dodaj(odn), lista.Usun(odn)))
        If Not String.IsNullOrEmpty(wynik.Blad) Then
            Komunikat("Nie udało się zapisać ulubionych warstw: " & wynik.Blad, Color.Red)
            Exit Sub
        End If
        _ulubione = wynik.Lista
        If dodac AndAlso byloPusto AndAlso _ulubione.Liczba > 0 Then
            _rozwinieteZbiory.Add(KluczGrupyUlubionych)
        ElseIf _ulubione.Liczba = 0 Then
            _rozwinieteZbiory.Remove(KluczGrupyUlubionych)
        End If
        OdswiezNaglowekWidokuKatalogu()
        If _widokKatalogu = WidokKatalogu.Ulubione OrElse _widokKatalogu = WidokKatalogu.Wszystkie Then
            BudujDrzewo()
        Else
            OdswiezZaznaczeniaDrzewa()
        End If
    End Sub

    Private Sub PrzesunUlubiona(odn As OdnosnikWarstwy, kierunek As Integer)
        If odn Is Nothing OrElse _ulubione.CzyZablokowanyZapis Then Exit Sub
        Dim wynik = UlubioneWarstwy.ZastosujZmianeNaPliku(SciezkaUlubionych(),
            Function(lista) lista.Przesun(odn, kierunek))
        If Not String.IsNullOrEmpty(wynik.Blad) Then
            Komunikat("Nie udało się zapisać kolejności ulubionych: " & wynik.Blad, Color.Red)
            Exit Sub
        End If
        _ulubione = wynik.Lista
        BudujDrzewo()
    End Sub

    Private Sub PokazWarstweWPełnymKatalogu(odn As OdnosnikWarstwy)
        If odn Is Nothing Then Exit Sub
        _widokKatalogu = WidokKatalogu.Wszystkie
        OdswiezNaglowekWidokuKatalogu()
        If txtSzukajWarstwy.TextLength > 0 Then
            txtSzukajWarstwy.Clear()
        Else
            BudujDrzewo()
        End If
        For Each wezel In tvWarstwy.WszystkieWezly().ToList()
            If CzyWezelWGrupieUlubionych(wezel) Then Continue For
            Dim w = DrzewoWarstw.WarstwaWezla(wezel)
            If w Is Nothing OrElse w.Zbior Is Nothing OrElse w.Zbior.Plik Is Nothing Then Continue For
            If String.Equals(w.Zbior.Nazwa, odn.Zbior, StringComparison.OrdinalIgnoreCase) AndAlso
               String.Equals(w.Warstwa, odn.Warstwa, StringComparison.Ordinal) AndAlso
               w.Zbior.Plik.EfektywnyTyp = odn.Typ Then
                RozwinNadrzedne(wezel)
                tvWarstwy.SelectedNode = wezel
                tvWarstwy.PokazWezel(wezel)
                tvWarstwy.Focus()
                Exit For
            End If
        Next
    End Sub

    Private Sub ZarejestrujUzycieWarstwyWHistorii(w As WarstwaWDrzewie)
        If _odtwarzanieSesji OrElse w Is Nothing Then Exit Sub
        Dim odn = OdnosnikDlaWarstwy(w)
        If odn Is Nothing Then Exit Sub
        ZarejestrujWHistorii(Function(h) h.Zarejestruj(odn))
    End Sub

    Private Sub ZarejestrujZestawWHistorii(warstwy As IEnumerable(Of WarstwaWybrana))
        If _odtwarzanieSesji OrElse warstwy Is Nothing Then Exit Sub
        Dim lista = warstwy.ToList()
        If lista.Count = 0 Then Exit Sub
        ZarejestrujWHistorii(Function(h) h.ZarejestrujZestaw(lista, AddressOf OdnosnikDlaWarstwyKompozycji))
    End Sub

    Private Sub ZarejestrujWHistorii(akcja As Func(Of HistoriaWarstw, Boolean))
        Dim wynik = HistoriaWarstw.ZastosujZmianeNaPliku(SciezkaHistorii(), akcja)
        If wynik.Blad = "" Then
            _historia = wynik.Historia
        Else
            ' Awaria zapisu historii nie może cofnąć udanej operacji na mapie - wpis zostaje na liście w pamięci.
            akcja(_historia)
        End If
        OdswiezNaglowekWidokuKatalogu()
    End Sub

    ''' <summary>Polecenie z menu historii. Nieudany zapis jest zgłaszany, bo po restarcie wróciłaby stara lista.</summary>
    Private Function ZmienHistorieZMenu(akcja As Func(Of HistoriaWarstw, Boolean)) As Boolean
        Dim wynik = HistoriaWarstw.ZastosujZmianeNaPliku(SciezkaHistorii(), akcja)
        If wynik.Blad <> "" Then
            Komunikat("Nie udało się zapisać historii warstw: " & wynik.Blad, Color.Red)
            Return False
        End If
        _historia = wynik.Historia
        OdswiezNaglowekWidokuKatalogu()
        Return True
    End Function

    ''' <summary>Plik zajęty przy starcie dawał pustą listę do końca pracy programu - przy zmianie widoku czytany jest ponownie.</summary>
    Private Sub PonowOdczytNiedostepnychList()
        If _ulubione.CzyZablokowanyZapis Then
            Dim odczyt = UlubioneWarstwy.Wczytaj(SciezkaUlubionych())
            If odczyt.Stan = StanOdczytuListyWarstw.Ok Then _ulubione = odczyt.Lista
        End If
        If _historia.CzyZablokowanyZapis Then
            Dim odczyt = HistoriaWarstw.Wczytaj(SciezkaHistorii())
            If odczyt.Stan = StanOdczytuListyWarstw.Ok Then _historia = odczyt.Historia
        End If
    End Sub

    Private Function CzyWezelUlubiony(wezel As TreeNode) As Boolean
        Dim w = DrzewoWarstw.WarstwaWezla(wezel)
        If w Is Nothing Then Return False
        Dim odn = OdnosnikDlaWarstwy(w)
        Return odn IsNot Nothing AndAlso _ulubione.Zawiera(odn)
    End Function

    Private Sub ObsluzKlikniecieGwiazdki(wezel As TreeNode)
        Dim w = DrzewoWarstw.WarstwaWezla(wezel)
        If w Is Nothing Then Exit Sub
        Dim odn = OdnosnikDlaWarstwy(w)
        If odn Is Nothing Then Exit Sub
        PrzelaczUlubiona(odn, Not _ulubione.Zawiera(odn))
    End Sub

    Private Sub ObsluzKlikniecieProbkiWHistorii(wezel As TreeNode)
        Dim w = DrzewoWarstw.WarstwaWezla(wezel)
        If w Is Nothing Then Exit Sub
        ZarejestrujUzycieWarstwyWHistorii(w)
    End Sub

    Private Sub UruchomDiagnostykeWarstwy(w As WarstwaWDrzewie)
        If w Is Nothing OrElse w.Zbior Is Nothing OrElse w.Zbior.Plik Is Nothing Then Exit Sub
        Dim maObszar = MaAktywnyObszarDlaGalerii() AndAlso BiezacaSiatka().Poprawna
        Dim pobierzParametry As Func(Of Boolean, ParametryDiagnostykiWarstwy) =
            Function(wymusSrodekWidoku As Boolean)
                Dim punkt As PunktXY, piksel As Double
                Dim opisMiejsca As String
                If maObszar AndAlso Not wymusSrodekWidoku Then
                    ParametryProbki(punkt, piksel)
                    Dim punktWewn = PunktWewnatrzAktywnegoObszaru()
                    If punktWewn.HasValue Then punkt = punktWewn.Value
                    opisMiejsca = If(_korytarz IsNot Nothing, "Obszar wzdłuż trasy", "Zaznaczony obszar")
                Else
                    punkt = Ustawienia.Uklad.ZWgs84(mapa.Position.Lat, mapa.Position.Lng)
                    piksel = PikselPodgladuBezSiatki()
                    opisMiejsca = "Środek widoku mapy"
                End If
                Return New ParametryDiagnostykiWarstwy With {
                    .NazwaWyswietlana = w.Nazwa,
                    .NazwaZbioru = w.Zbior.Nazwa,
                    .NazwaWarstwy = w.Warstwa,
                    .Plik = w.Zbior.Plik,
                    .Uklad = Ustawienia.Uklad,
                    .PunktTestowy = punkt,
                    .RozmiarPiksela = If(piksel > 0, piksel, 1.0),
                    .FormatObrazu = If(String.IsNullOrWhiteSpace(Ustawienia.Format), "png", Ustawienia.Format),
                    .OpisMiejsca = opisMiejsca,
                    .JestWewnatrzObszaru = (maObszar AndAlso Not wymusSrodekWidoku),
                    .WersjaProgramu = WersjaProgramu.Z(GetType(Form1).Assembly)
                }
            End Function

        Using okno As New FormDiagnostykaWarstwy(pobierzParametry, maObszar, TrybTestowyBezSieci)
            okno.ShowDialog(Me)
        End Using
    End Sub

    Private Function PunktWewnatrzAktywnegoObszaru() As PunktXY?
        If _aktywnyObszarGeometryczny IsNot Nothing Then
            Select Case _aktywnyObszarGeometryczny.Rodzaj
                Case RodzajObszaruPobierania.Kolo
                    If _aktywnyObszarGeometryczny.SrodekKola.HasValue Then
                        Dim s = _aktywnyObszarGeometryczny.SrodekKola.Value
                        Return Ustawienia.Uklad.ZWgs84(s.Szerokosc, s.Dlugosc)
                    End If
                Case RodzajObszaruPobierania.Punkty
                    If _aktywnyObszarGeometryczny.PunktyWgs84 IsNot Nothing AndAlso _aktywnyObszarGeometryczny.PunktyWgs84.Count > 0 Then
                        Dim p = _aktywnyObszarGeometryczny.PunktyWgs84(0)
                        Return Ustawienia.Uklad.ZWgs84(p.Szerokosc, p.Dlugosc)
                    End If
            End Select
        End If
        If _poligonObszaru IsNot Nothing AndAlso _poligonObszaru.Wielokaty.Count > 0 Then
            Dim wlk = _poligonObszaru.Wielokaty(0)
            Dim zew = wlk.ObrysZewnetrzny.Wierzcholki.Select(Function(p) New PunktGeo(p.Polnoc, p.Wschod)).ToArray()
            Dim otwory = wlk.Dziury.Select(Function(d) d.Wierzcholki.Select(Function(p) New PunktGeo(p.Polnoc, p.Wschod)).ToArray()).ToList()
            Dim pt = PoligonWektorowy.WyznaczPunktEtykiety(zew, otwory)
            Return Ustawienia.Uklad.ZWgs84(pt.Szerokosc, pt.Dlugosc)
        End If
        Return Nothing
    End Function

End Class

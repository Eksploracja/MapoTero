'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports GMap.NET
Imports GMap.NET.MapProviders
Imports GMap.NET.WindowsForms
Imports MapoTero.Core

Partial Friend NotInheritable Class FormBibliotekaMap

    ' Zakładka Mapa zasięgów
    Private Const TolerancjaKliknieciaPx As Integer = 9
    Private Shared ReadOnly KolorGotowejMapy As Color = Color.FromArgb(24, 90, 219)
    Private Shared ReadOnly KolorSesji As Color = Color.FromArgb(22, 138, 62)
    Private Shared ReadOnly KolorNiedostepnej As Color = Color.FromArgb(110, 110, 110)
    Private Shared ReadOnly KolorZaznaczonej As Color = Color.FromArgb(230, 92, 0)

    Private ReadOnly _mapaZasiegow As New GMapControl() With {.Dock = DockStyle.Fill}
    Private ReadOnly _chkPodkladOnline As New CheckBox() With {.Text = "Podkład OpenStreetMap", .AutoSize = True, .Checked = True}
    Private ReadOnly _btnPokazWszystkieZasiegi As New Button() With {.Text = "Pokaż wszystkie zasięgi", .AutoSize = True}
    Private ReadOnly _btnPokazNaLiscie As New Button() With {.Text = "Pokaż na liście", .AutoSize = True}
    Private ReadOnly _lblInfoZasiegow As New Label() With {.AutoSize = True, .Margin = New Padding(8, 6, 4, 0)}
    Private ReadOnly _lblBrakPodkladu As New Label() With {
        .Text = "Podkład online wyłączony (widok lokalny) — zaznacz ""Podkład OpenStreetMap"", aby wyświetlić mapę w tle.",
        .AutoSize = True,
        .ForeColor = SystemColors.GrayText,
        .Padding = New Padding(8, 2, 8, 4),
        .Dock = DockStyle.Top,
        .Visible = False
    }
    Private ReadOnly _menuWyboruZasiegow As New ContextMenuStrip()
    Private ReadOnly _tooltipZasiegow As New ToolTip() With {.ShowAlways = True, .InitialDelay = 120, .ReshowDelay = 80}
    Private _warstwaZasiegow As GMapOverlay
    Private _timerOdswiezaniaZasiegow As System.Windows.Forms.Timer
    Private _punktKliknieciaMapy As Point?
    Private _zakladkaZasiegowAktywowana As Boolean
    Private _dopasowanoPoczatkowyWidokZasiegow As Boolean
    Private _uzytkownikPoruszylMapeZasiegow As Boolean
    Private _ostatniTekstTooltipaZasiegow As String = ""

    Private Sub ZbudujZakladkeZasiegow()
        _chkPodkladOnline.Font = UtworzCzcionke(Me.Font.FontFamily, Me.Font.Size, FontStyle.Bold)
        Dim gora As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(8, 6, 8, 4), .WrapContents = True}
        AddHandler _btnPokazNaLiscie.Click, Sub() PokazWybranyNaLiscie()
        AddHandler _btnPokazWszystkieZasiegi.Click, Sub() DopasujWidokDoWszystkichZasiegow()

        Dim domyslnyPodklad = If(Program.Ustawienia IsNot Nothing, Program.Ustawienia.BibliotekaPodkladOnline, True)
        If Form1.TrybTestowyBezSieci Then
            _chkPodkladOnline.Checked = False
            _chkPodkladOnline.Enabled = False
            _lblBrakPodkladu.Visible = True
        Else
            _chkPodkladOnline.Checked = domyslnyPodklad
            _lblBrakPodkladu.Visible = Not domyslnyPodklad
        End If
        AddHandler _chkPodkladOnline.CheckedChanged, Sub()
                                                         If _zakladkaZasiegowAktywowana Then
                                                             ZastosujPodkladZasiegow()
                                                         Else
                                                             _lblBrakPodkladu.Visible = Not (_chkPodkladOnline.Checked AndAlso Not Form1.TrybTestowyBezSieci)
                                                         End If
                                                     End Sub
        gora.Controls.AddRange({_chkPodkladOnline, _btnPokazWszystkieZasiegi, _btnPokazNaLiscie, _lblInfoZasiegow})

        Dim legenda As New FlowLayoutPanel() With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(8, 2, 8, 4), .WrapContents = True}
        legenda.Controls.Add(UtworzPozycjeLegendy(KolorGotowejMapy, "Gotowa mapa"))
        legenda.Controls.Add(UtworzPozycjeLegendy(KolorSesji, "Sesja"))
        legenda.Controls.Add(UtworzPozycjeLegendy(KolorNiedostepnej, "Niedostępne"))
        legenda.Controls.Add(UtworzPozycjeLegendy(KolorZaznaczonej, "Zaznaczone"))
        legenda.Controls.Add(New Label() With {.Text = "Linia przerywana = zasięg szacowany • Kliknij obrys, dwuklik otwiera", .AutoSize = True, .ForeColor = SystemColors.GrayText, .Margin = New Padding(8, 3, 4, 0)})

        ' Podkład OSM włączany jest leniwie dopiero przy wejściu na zakładkę Mapa zasięgów (zero ruchu sieciowego przy samym otwarciu listy).
        _mapaZasiegow.MapProvider = GMapProviders.EmptyProvider
        _mapaZasiegow.Position = New PointLatLng(52.0, 19.0)
        _mapaZasiegow.MinZoom = 4
        _mapaZasiegow.MaxZoom = 17
        _mapaZasiegow.Zoom = 6
        _mapaZasiegow.ShowCenter = False
        _mapaZasiegow.DragButton = MouseButtons.Left

        ' Najpierw dodaj warstwę do mapy, dopiero potem obiekty (pułapka GMap.NET 2.1.7)
        _warstwaZasiegow = New GMapOverlay("zasiegi_biblioteki")
        _mapaZasiegow.Overlays.Add(_warstwaZasiegow)

        _timerOdswiezaniaZasiegow = New System.Windows.Forms.Timer() With {.Interval = 180}
        AddHandler _timerOdswiezaniaZasiegow.Tick, Sub()
                                                       _timerOdswiezaniaZasiegow.Stop()
                                                       If Me.IsDisposed OrElse Me.Disposing Then Return
                                                       If _cmbPrzestrzen.SelectedIndex = 2 Then
                                                           ZastosujFiltry()
                                                       Else
                                                           OdswiezMapeZasiegow()
                                                       End If
                                                   End Sub

        AddHandler _mapaZasiegow.OnMapDrag, Sub()
                                                _uzytkownikPoruszylMapeZasiegow = True
                                                ZaplanujOdswiezenieZasiegow()
                                            End Sub
        AddHandler _mapaZasiegow.OnMapZoomChanged, Sub()
                                                       If _zakladkaZasiegowAktywowana Then _uzytkownikPoruszylMapeZasiegow = True
                                                       ZaplanujOdswiezenieZasiegow()
                                                   End Sub
        AddHandler _mapaZasiegow.MouseDown, Sub(s, e)
                                                If e.Button = MouseButtons.Left Then
                                                    _punktKliknieciaMapy = e.Location
                                                Else
                                                    _punktKliknieciaMapy = Nothing
                                                End If
                                            End Sub
        AddHandler _mapaZasiegow.MouseMove, AddressOf MapaZasiegow_MouseMove
        AddHandler _mapaZasiegow.MouseLeave, Sub()
                                                 If Not String.IsNullOrEmpty(_ostatniTekstTooltipaZasiegow) Then
                                                     _ostatniTekstTooltipaZasiegow = ""
                                                     _tooltipZasiegow.SetToolTip(_mapaZasiegow, "")
                                                 End If
                                                 _mapaZasiegow.Cursor = Cursors.Default
                                             End Sub
        AddHandler _mapaZasiegow.MouseClick, AddressOf MapaZasiegow_MouseClick
        AddHandler _mapaZasiegow.MouseDoubleClick, AddressOf MapaZasiegow_MouseDoubleClick

        _tabZasiegi.Controls.Add(_mapaZasiegow)
        _tabZasiegi.Controls.Add(_lblBrakPodkladu)
        _tabZasiegi.Controls.Add(legenda)
        _tabZasiegi.Controls.Add(gora)
    End Sub

    Private Sub ZastosujPodkladZasiegow()
        Dim online = _chkPodkladOnline.Checked AndAlso Not Form1.TrybTestowyBezSieci
        Dim docelowy As GMapProvider = If(online,
                                          DirectCast(GMapProviders.OpenStreetMap, GMapProvider),
                                          GMapProviders.EmptyProvider)
        If _mapaZasiegow.MapProvider IsNot docelowy Then
            _mapaZasiegow.MapProvider = docelowy
        End If
        _lblBrakPodkladu.Visible = Not online
        _mapaZasiegow.Refresh()
    End Sub

    Private Sub AktywujZakladkeZasiegow()
        Dim pierwszeWejscie = Not _zakladkaZasiegowAktywowana
        _zakladkaZasiegowAktywowana = True
        ZastosujPodkladZasiegow()
        If (pierwszeWejscie OrElse Not _dopasowanoPoczatkowyWidokZasiegow) AndAlso Not _uzytkownikPoruszylMapeZasiegow Then
            Dim maZasiegi = _widoczneRekordy.Any(Function(r) r.ZasiegWgs84.Poprawny)
            If maZasiegi Then
                _dopasowanoPoczatkowyWidokZasiegow = True
                DopasujWidokDoWszystkichZasiegow()
                Return
            End If
        End If
        OdswiezMapeZasiegow()
    End Sub

    Private Shared Function UtworzPozycjeLegendy(kolor As Color, opis As String) As Control
        Dim panel As New FlowLayoutPanel() With {.AutoSize = True, .WrapContents = False, .Margin = New Padding(0, 0, 10, 0)}
        Dim probka As New Panel() With {.Size = New Size(12, 12), .BackColor = kolor, .Margin = New Padding(0, 4, 4, 0), .BorderStyle = BorderStyle.FixedSingle}
        Dim etykieta As New Label() With {.Text = opis, .AutoSize = True, .Margin = New Padding(0, 2, 0, 0)}
        panel.Controls.AddRange({probka, etykieta})
        Return panel
    End Function

    Private Sub ZaplanujOdswiezenieZasiegow()
        If _timerOdswiezaniaZasiegow Is Nothing OrElse _zakladki.SelectedTab IsNot _tabZasiegi Then Return
        _timerOdswiezaniaZasiegow.Stop()
        _timerOdswiezaniaZasiegow.Start()
    End Sub

    Private Sub WyczyscWarstweZasiegow()
        If _warstwaZasiegow Is Nothing Then Return
        For Each p In _warstwaZasiegow.Polygons
            p.Stroke?.Dispose()
            p.Stroke = Nothing
            p.Fill?.Dispose()
            p.Fill = Nothing
            p.Dispose()
        Next
        _warstwaZasiegow.Polygons.Clear()

        For Each m In _warstwaZasiegow.Markers
            m.Dispose()
        Next
        _warstwaZasiegow.Markers.Clear()
    End Sub

    Private Sub ZwolnijZasobyZasiegow()
        If _timerOdswiezaniaZasiegow IsNot Nothing Then
            _timerOdswiezaniaZasiegow.Stop()
            _timerOdswiezaniaZasiegow.Dispose()
            _timerOdswiezaniaZasiegow = Nothing
        End If
        WyczyscWarstweZasiegow()
        _menuWyboruZasiegow.Dispose()
        _tooltipZasiegow.Dispose()
    End Sub

    Private Shared Function UtworzPozycjeZasiegu(r As RekordOpracowaniaBiblioteki) As PozycjaZasieguMapy
        Return New PozycjaZasieguMapy With {
            .IdOpracowania = r.IdOpracowania,
            .CzyDostepna = (r.StanDostepnosci = StanLokalizacji.Dostepna),
            .ModyfikacjaUtc = r.ModyfikacjaUtc,
            .ZasiegWgs84 = r.ZasiegWgs84
        }
    End Function

    Private Sub OdswiezMapeZasiegow()
        If _warstwaZasiegow Is Nothing Then Return
        WyczyscWarstweZasiegow()

        Dim zZasiegiem = _widoczneRekordy.Where(Function(r) r.ZasiegWgs84.Poprawny).ToList()
        Dim mapaRekordow = zZasiegiem.ToDictionary(Function(r) r.IdOpracowania, StringComparer.Ordinal)

        Dim widok As ProstokatGeo? = Nothing
        If _mapaZasiegow IsNot Nothing AndAlso Not _mapaZasiegow.ViewArea.IsEmpty Then
            Dim va = _mapaZasiegow.ViewArea
            widok = New ProstokatGeo(va.Top, va.Bottom, va.Right, va.Left)
        End If

        Dim wybrany = WybranyRekord()
        Dim idWybranego = If(wybrany IsNot Nothing, wybrany.IdOpracowania, "")
        Dim pozycje = zZasiegiem.Select(AddressOf UtworzPozycjeZasiegu).ToList()
        Dim wynik = WyborZasiegowMapy.WybierzDoNarysowania(pozycje, widok, idWybranego, WyborZasiegowMapy.DomyslnyLimitRysowania)

        For Each poz In wynik.DoNarysowania
            Dim r As RekordOpracowaniaBiblioteki = Nothing
            If Not mapaRekordow.TryGetValue(poz.IdOpracowania, r) Then Continue For

            Dim z = r.ZasiegWgs84
            Dim punkty As New List(Of PointLatLng) From {
                New PointLatLng(z.Polnoc, z.Zachod),
                New PointLatLng(z.Polnoc, z.Wschod),
                New PointLatLng(z.Poludnie, z.Wschod),
                New PointLatLng(z.Poludnie, z.Zachod)
            }

            Dim czyWybrany = (Not String.IsNullOrEmpty(idWybranego) AndAlso String.Equals(r.IdOpracowania, idWybranego, StringComparison.Ordinal))
            Dim dostepna = (r.StanDostepnosci = StanLokalizacji.Dostepna)
            Dim kolor As Color
            If czyWybrany Then
                kolor = KolorZaznaczonej
            ElseIf Not dostepna Then
                kolor = KolorNiedostepnej
            ElseIf r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja Then
                kolor = KolorSesji
            Else
                kolor = KolorGotowejMapy
            End If

            Dim pioro As New Pen(kolor, If(czyWybrany, 3.5F, 2.4F))
            If r.ZrodloZasiegu = ZrodloZasieguBiblioteki.OszacowanyZKafli OrElse
               r.ZrodloZasiegu = ZrodloZasieguBiblioteki.ObszarPlanowanySesji Then
                pioro.DashStyle = DashStyle.Dash
            End If

            Dim poli As New GMapPolygon(punkty, r.Nazwa) With {
                .Stroke = pioro,
                .Fill = New SolidBrush(Color.FromArgb(If(czyWybrany, 85, 48), kolor))
            }
            _warstwaZasiegow.Polygons.Add(poli)

            Dim srodek As New PointLatLng((z.Polnoc + z.Poludnie) / 2.0, (z.Zachod + z.Wschod) / 2.0)
            Dim lewyGornyPx = _mapaZasiegow.FromLatLngToLocal(New PointLatLng(z.Polnoc, z.Zachod))
            Dim prawyDolnyPx = _mapaZasiegow.FromLatLngToLocal(New PointLatLng(z.Poludnie, z.Wschod))
            Dim szerPx = CSng(Math.Abs(prawyDolnyPx.X - lewyGornyPx.X))
            Dim wysPx = CSng(Math.Abs(prawyDolnyPx.Y - lewyGornyPx.Y))
            Dim malyNaEkranie = WyborZasiegowMapy.CzyMalyNaEkranie(szerPx, wysPx)

            If malyNaEkranie Then
                _warstwaZasiegow.Markers.Add(New PunktZasieguMarker(srodek, kolor, czyWybrany))
            End If

            If czyWybrany Then
                Dim przesuniecieY = If(malyNaEkranie, -20.0F, 0.0F)
                _warstwaZasiegow.Markers.Add(New EtykietaZasieguMarker(srodek, r.Nazwa, przesuniecieY))
            End If
        Next

        Dim pozaAnaliza = _widoczneRekordy.Count - zZasiegiem.Count
        Dim infoBezPolozenia = If(pozaAnaliza > 0, $" • bez ustalonego położenia: {pozaAnaliza}", "")
        Dim podpowiedz = If(wynik.LiczbaWWidoku > WyborZasiegowMapy.DomyslnyLimitRysowania, " — przybliż mapę, aby zobaczyć wszystkie", "")
        _lblInfoZasiegow.Text = $"W widoku: {wynik.LiczbaWWidoku} (wyświetlono: {wynik.DoNarysowania.Count}){infoBezPolozenia}{podpowiedz}"
        _btnPokazNaLiscie.Enabled = (wybrany IsNot Nothing)
        _btnPokazWszystkieZasiegi.Enabled = (zZasiegiem.Count > 0)
        _mapaZasiegow.Refresh()
    End Sub

    Private Sub MapaZasiegow_MouseMove(sender As Object, e As MouseEventArgs)
        If e.Button <> MouseButtons.None OrElse _zakladki.SelectedTab IsNot _tabZasiegi Then Return
        Dim wyniki = ZnajdzRekordyWPunkcieEkranu(e.Location)
        Dim nowyTekst As String = ""
        If wyniki.Count = 1 Then
            Dim r = wyniki(0)
            nowyTekst = $"{r.Nazwa} ({FormatDoTabeli(r)}, {FormatujRozmiar(r.RozmiarBajty)})"
        ElseIf wyniki.Count > 1 Then
            Dim r = wyniki(0)
            nowyTekst = $"{r.Nazwa} (+{wyniki.Count - 1} kolejnych — kliknij, aby wybrać)"
        End If

        _mapaZasiegow.Cursor = If(wyniki.Count > 0, Cursors.Hand, Cursors.Default)
        If Not String.Equals(_ostatniTekstTooltipaZasiegow, nowyTekst, StringComparison.Ordinal) Then
            _ostatniTekstTooltipaZasiegow = nowyTekst
            _tooltipZasiegow.SetToolTip(_mapaZasiegow, nowyTekst)
        End If
    End Sub

    Private Sub MapaZasiegow_MouseClick(sender As Object, e As MouseEventArgs)
        If e.Button <> MouseButtons.Left OrElse Not _punktKliknieciaMapy.HasValue Then Return
        Dim dx = e.X - _punktKliknieciaMapy.Value.X
        Dim dy = e.Y - _punktKliknieciaMapy.Value.Y
        _punktKliknieciaMapy = Nothing
        ' Rozróżnienie kliknięcia od przeciągnięcia mapy
        If dx * dx + dy * dy > 25 Then Return

        Dim wyniki = ZnajdzRekordyWPunkcieEkranu(e.Location)
        If wyniki.Count = 0 Then Return

        If wyniki.Count = 1 Then
            ZaznaczRekordZMapy(wyniki(0))
            Return
        End If

        _menuWyboruZasiegow.Items.Clear()
        For Each r In wyniki
            Dim pozycja = r
            Dim dataTekst = r.ModyfikacjaUtc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.CurrentCulture)
            Dim stanTekst = LogikaStanuBiblioteki.OpisStanuLokalizacji(r.StanDostepnosci)
            Dim opis = $"{r.Nazwa} ({FormatDoTabeli(r)}, {dataTekst}, {FormatujRozmiar(r.RozmiarBajty)}, {stanTekst})"
            _menuWyboruZasiegow.Items.Add(opis, Nothing, Sub() ZaznaczRekordZMapy(pozycja))
        Next
        _menuWyboruZasiegow.Show(_mapaZasiegow, e.Location)
    End Sub

    Private Sub MapaZasiegow_MouseDoubleClick(sender As Object, e As MouseEventArgs)
        If e.Button <> MouseButtons.Left Then Return
        Dim wyniki = ZnajdzRekordyWPunkcieEkranu(e.Location)
        If wyniki.Count = 0 Then Return

        Dim wybrany = WybranyRekord()
        Dim cel As RekordOpracowaniaBiblioteki = Nothing
        If wybrany IsNot Nothing Then
            cel = wyniki.FirstOrDefault(Function(r) String.Equals(r.IdOpracowania, wybrany.IdOpracowania, StringComparison.Ordinal))
        End If
        If cel Is Nothing Then cel = wyniki(0)

        ZaznaczRekordZMapy(cel)
        UruchomDomyslnaAkcjeRekordu(cel)
    End Sub

    Private Function ZnajdzRekordyWPunkcieEkranu(punktEkranu As Point) As List(Of RekordOpracowaniaBiblioteki)
        Dim geo = _mapaZasiegow.FromLocalToLatLng(punktEkranu.X, punktEkranu.Y)
        Dim geoBok = _mapaZasiegow.FromLocalToLatLng(punktEkranu.X + TolerancjaKliknieciaPx, punktEkranu.Y + TolerancjaKliknieciaPx)
        Dim tolLat = Math.Abs(geo.Lat - geoBok.Lat)
        Dim tolLng = Math.Abs(geo.Lng - geoBok.Lng)

        Dim zZasiegiem = _widoczneRekordy.Where(Function(r) r.ZasiegWgs84.Poprawny).ToList()
        Dim mapaRekordow = zZasiegiem.ToDictionary(Function(r) r.IdOpracowania, StringComparer.Ordinal)
        Dim pozycje = zZasiegiem.Select(AddressOf UtworzPozycjeZasiegu).ToList()

        Dim dopasowane = WyborZasiegowMapy.ZnajdzWTolerancji(pozycje, New PunktGeo(geo.Lat, geo.Lng), tolLat, tolLng)
        Dim wyniki As New List(Of RekordOpracowaniaBiblioteki)(dopasowane.Count)
        For Each p In dopasowane
            Dim r As RekordOpracowaniaBiblioteki = Nothing
            If mapaRekordow.TryGetValue(p.IdOpracowania, r) Then
                wyniki.Add(r)
            End If
        Next
        Return wyniki
    End Function

    Private Sub ZaznaczRekordZMapy(r As RekordOpracowaniaBiblioteki)
        If r Is Nothing Then Return
        ZaznaczRekordPoId(r.IdOpracowania, przewinDoWidoku:=False)
        OdswiezMapeZasiegow()
        _lblStatusStopka.Text = $"Wybrano na mapie: {r.Nazwa} ({FormatDoTabeli(r)}, {FormatujRozmiar(r.RozmiarBajty)})"
    End Sub

    Private Sub UruchomDomyslnaAkcjeRekordu(r As RekordOpracowaniaBiblioteki)
        If r Is Nothing Then Return
        If r.StanDostepnosci <> StanLokalizacji.Dostepna Then
            Dim unused = ZmienLokalizacjeWybranejAsync()
            Return
        End If
        If r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja Then
            OtworzSesjeWybranej()
        ElseIf r.Format.Equals("MBTiles", StringComparison.OrdinalIgnoreCase) AndAlso File.Exists(r.PelnaSciezka) Then
            OtworzPodgladWybranej()
        Else
            PokazFolderWybranej()
        End If
    End Sub

    Private Sub PokazWybranyNaLiscie()
        Dim r = WybranyRekord()
        _zakladki.SelectedTab = _tabBiblioteka
        If r IsNot Nothing Then
            ZaznaczRekordPoId(r.IdOpracowania, przewinDoWidoku:=True)
        End If
    End Sub

    Private Sub DopasujWidokDoWszystkichZasiegow()
        Dim zZasiegiem = _widoczneRekordy.Where(Function(r) r.ZasiegWgs84.Poprawny).ToList()
        If zZasiegiem.Count = 0 Then Return

        Dim polnoc = zZasiegiem.Max(Function(r) r.ZasiegWgs84.Polnoc)
        Dim poludnie = zZasiegiem.Min(Function(r) r.ZasiegWgs84.Poludnie)
        Dim wschod = zZasiegiem.Max(Function(r) r.ZasiegWgs84.Wschod)
        Dim zachod = zZasiegiem.Min(Function(r) r.ZasiegWgs84.Zachod)
        DopasujWidokDoProstokata(New ProstokatGeo(polnoc, poludnie, wschod, zachod))
        OdswiezMapeZasiegow()
    End Sub

    Private Sub DopasujWidokDoProstokata(z As ProstokatGeo)
        If Not z.Poprawny Then Return
        Dim margLat = Math.Max(0.005, (z.Polnoc - z.Poludnie) * 0.1)
        Dim margLng = Math.Max(0.005, (z.Wschod - z.Zachod) * 0.1)
        Dim rect = RectLatLng.FromLTRB(z.Zachod - margLng, z.Polnoc + margLat, z.Wschod + margLng, z.Poludnie - margLat)
        _mapaZasiegow.SetZoomToFitRect(rect)
        If _mapaZasiegow.Zoom > 15 Then _mapaZasiegow.Zoom = 15
    End Sub

    Private Sub PokazZasiegWybranej()
        Dim r = WybranyRekord()
        If r Is Nothing OrElse Not r.ZasiegWgs84.Poprawny Then Return
        _uzytkownikPoruszylMapeZasiegow = True
        _zakladki.SelectedTab = _tabZasiegi
        DopasujWidokDoProstokata(r.ZasiegWgs84)
        OdswiezMapeZasiegow()
    End Sub

    ''' <summary>Wyraźny znacznik punktowy dla małych zasięgów na dużym oddaleniu (bez własnego hit-testu).</summary>
    Private NotInheritable Class PunktZasieguMarker
        Inherits GMapMarker

        Private ReadOnly _kolor As Color
        Private ReadOnly _wybrany As Boolean

        Public Sub New(polozenie As PointLatLng, kolor As Color, wybrany As Boolean)
            MyBase.New(polozenie)
            _kolor = kolor
            _wybrany = wybrany
            IsHitTestVisible = False
            Size = New Size(1, 1)
            Offset = Point.Empty
        End Sub

        Public Overrides Sub OnRender(g As Graphics)
            Dim staryTryb = g.SmoothingMode
            g.SmoothingMode = SmoothingMode.AntiAlias
            Try
                Dim srednica = If(_wybrany, 14.0F, 11.0F)
                Dim r = srednica / 2.0F
                Dim rect As New RectangleF(LocalPosition.X - r, LocalPosition.Y - r, srednica, srednica)
                Using pedzel As New SolidBrush(_kolor)
                    g.FillEllipse(pedzel, rect)
                End Using
                Using obwodka As New Pen(Color.White, 2.0F)
                    g.DrawEllipse(obwodka, rect)
                End Using
                Using ramka As New Pen(Color.FromArgb(160, Color.Black), 1.0F)
                    g.DrawEllipse(ramka, rect.X - 0.5F, rect.Y - 0.5F, rect.Width + 1.0F, rect.Height + 1.0F)
                End Using
            Finally
                g.SmoothingMode = staryTryb
            End Try
        End Sub
    End Class

    ''' <summary>Lekki znacznik z podpisem nazwy aktualnie wybranego zasięgu (bez obsługi kliknięć).</summary>
    Private NotInheritable Class EtykietaZasieguMarker
        Inherits GMapMarker

        Private ReadOnly _tekst As String
        Private ReadOnly _przesuniecieY As Single

        Public Sub New(polozenie As PointLatLng, tekst As String, Optional przesuniecieY As Single = 0.0F)
            MyBase.New(polozenie)
            _tekst = If(tekst, "")
            _przesuniecieY = przesuniecieY
            IsHitTestVisible = False
            Size = New Size(1, 1)
            Offset = Point.Empty
        End Sub

        Public Overrides Sub OnRender(g As Graphics)
            If String.IsNullOrWhiteSpace(_tekst) Then Return
            Using czcionka As New Font("Segoe UI", 8.5F, FontStyle.Bold)
                Dim rozmiar = g.MeasureString(_tekst, czcionka)
                Dim prostokat As New RectangleF(
                    LocalPosition.X - rozmiar.Width / 2.0F - 5.0F,
                    LocalPosition.Y - rozmiar.Height / 2.0F - 2.0F + _przesuniecieY,
                    rozmiar.Width + 10.0F,
                    rozmiar.Height + 4.0F)
                Using tlo As New SolidBrush(Color.FromArgb(235, Color.White))
                    g.FillRectangle(tlo, prostokat)
                End Using
                Using ramka As New Pen(KolorZaznaczonej, 1.5F)
                    g.DrawRectangle(ramka, prostokat.X, prostokat.Y, prostokat.Width, prostokat.Height)
                End Using
                Using pedzelTekstu As New SolidBrush(Color.Black)
                    g.DrawString(_tekst, czcionka, pedzelTekstu, prostokat.X + 5.0F, prostokat.Y + 2.0F)
                End Using
            End Using
        End Sub
    End Class

End Class

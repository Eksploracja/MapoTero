Option Strict On
Option Explicit On
Option Infer On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports GMap.NET
Imports GMap.NET.WindowsForms
Imports GMap.NET.WindowsForms.Markers
Imports MapoTero.Core

Partial Public Class Form1

    Private _szkic As SzkicObszaru
    Private _aktywnyObszarGeometryczny As ObszarPobierania
    Private _pasekSzkicu As Panel
    Private _cmbNarzedzieSzkicu As ComboBox
    Private _numPromienSzkicu As NumericUpDown
    Private _lblPromienSzkicu As Label
    Private _lblStanSzkicu As Label
    Private _btnCofnijSzkic As Button
    Private _btnNowaCzescSzkic As Button
    Private _btnNowyOtworSzkic As Button
    Private _btnZastosujSzkic As Button
    Private _btnAnulujSzkic As Button
    Private _szkicOverlay As GMapOverlay
    Private _indeksPrzeciaganegoWierzcholka As Integer = -1
    Private _blokujZmianeNarzedziaSzkicu As Boolean
    Private _menuSzkicu As ContextMenuStrip
    Private _ostatniPunktSzkicuMenu As Point

    Friend ReadOnly Property CzyTrybSzkicuObszaru As Boolean
        Get
            Return _szkic IsNot Nothing
        End Get
    End Property

    Friend Function UstawieniaUkladu() As UkladWspolrzednych
        Return Ustawienia.Uklad
    End Function

    Friend Function SrodekMapyWgs84() As PointLatLng
        Return mapa.Position
    End Function

    Friend Sub RozpocznijRysowanieObszaru(typ As TypSzkicuObszaru, Optional istniejacy As ObszarPobierania = Nothing)
        If PobieranieTrwa("Rysowanie obszaru") Then Return
        ZakonczWyborNaroznikow()
        If _pasekSzkicu Is Nothing Then ZbudujPasekSzkicu()

        If istniejacy IsNot Nothing Then
            _szkic = SzkicObszaru.ZObszaru(istniejacy)
        Else
            _szkic = Nothing
        End If
        If _szkic Is Nothing Then
            _szkic = New SzkicObszaru(typ, If(typ = TypSzkicuObszaru.Korytarz, 500.0, 1000.0))
        End If

        _blokujZmianeNarzedziaSzkicu = True
        Try
            _cmbNarzedzieSzkicu.SelectedIndex = CInt(_szkic.Typ)
            _numPromienSzkicu.Value = CDec(Math.Max(_numPromienSzkicu.Minimum, Math.Min(_numPromienSzkicu.Maximum, CDec(_szkic.PromienMetry))))
        Finally
            _blokujZmianeNarzedziaSzkicu = False
        End Try

        _indeksPrzeciaganegoWierzcholka = -1
        mapa.DisableFocusOnMouseEnter = True
        mapa.CanDragMap = True
        _pasekSzkicu.Visible = True
        _pasekSzkicu.BringToFront()
        OdswiezStanPaskaSzkicu()
        OdswiezWarstweSzkicu()
    End Sub

    Private Sub ZbudujPasekSzkicu()
        _pasekSzkicu = New Panel With {
            .Dock = DockStyle.Top,
            .Height = Px(38),
            .BackColor = StylOkien.InfoTlo,
            .Padding = New Padding(Px(8), Px(4), Px(8), Px(4)),
            .Visible = False
        }

        Dim uklad As New FlowLayoutPanel With {
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.LeftToRight,
            .WrapContents = False,
            .AutoSize = False,
            .Margin = Padding.Empty,
            .Padding = Padding.Empty
        }

        _cmbNarzedzieSzkicu = New ComboBox With {
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Width = Px(115),
            .Margin = New Padding(0, Px(2), Px(8), 0)
        }
        _cmbNarzedzieSzkicu.Items.AddRange({"Wielobok", "Korytarz", "Koło", "Punkty"})
        AddHandler _cmbNarzedzieSzkicu.SelectedIndexChanged,
            Sub()
                If _blokujZmianeNarzedziaSzkicu OrElse _szkic Is Nothing Then Return
                Dim nowyTyp = CType(Math.Max(0, _cmbNarzedzieSzkicu.SelectedIndex), TypSzkicuObszaru)
                If nowyTyp <> _szkic.Typ Then
                    RozpocznijRysowanieObszaru(nowyTyp)
                End If
            End Sub

        _lblPromienSzkicu = New Label With {
            .AutoSize = True,
            .Text = "Promień / pas (m):",
            .Margin = New Padding(0, Px(6), Px(4), 0)
        }
        _numPromienSzkicu = New NumericUpDown With {
            .Minimum = 10,
            .Maximum = 50000,
            .Increment = 50,
            .Value = 500,
            .Width = Px(75),
            .Margin = New Padding(0, Px(3), Px(8), 0)
        }
        AddHandler _numPromienSzkicu.ValueChanged,
            Sub()
                If _blokujZmianeNarzedziaSzkicu OrElse _szkic Is Nothing Then Return
                _szkic.PromienMetry = CDbl(_numPromienSzkicu.Value)
                OdswiezStanPaskaSzkicu()
                OdswiezWarstweSzkicu()
            End Sub

        _btnCofnijSzkic = New Button With {.Text = "Cofnij", .AutoSize = True, .Margin = New Padding(0, Px(1), Px(4), 0)}
        AddHandler _btnCofnijSzkic.Click,
            Sub()
                If _szkic IsNot Nothing AndAlso _szkic.Cofnij() Then
                    OdswiezStanPaskaSzkicu()
                    OdswiezWarstweSzkicu()
                End If
            End Sub

        _btnNowaCzescSzkic = New Button With {.Text = "+ Część", .AutoSize = True, .Margin = New Padding(0, Px(1), Px(4), 0)}
        AddHandler _btnNowaCzescSzkic.Click,
            Sub()
                If _szkic IsNot Nothing AndAlso _szkic.RozpocznijNowaCzesc() Then
                    OdswiezStanPaskaSzkicu()
                    OdswiezWarstweSzkicu()
                End If
            End Sub

        _btnNowyOtworSzkic = New Button With {.Text = "+ Wykluczenie", .AutoSize = True, .Margin = New Padding(0, Px(1), Px(4), 0)}
        AddHandler _btnNowyOtworSzkic.Click,
            Sub()
                If _szkic IsNot Nothing AndAlso _szkic.RozpocznijNowyOtwor() Then
                    OdswiezStanPaskaSzkicu()
                    OdswiezWarstweSzkicu()
                End If
            End Sub

        _btnZastosujSzkic = New Button With {.Text = "Zastosuj", .AutoSize = True, .Margin = New Padding(0, Px(1), Px(4), 0)}
        AddHandler _btnZastosujSzkic.Click, Sub() ZakonczSzkicObszaru(zastosuj:=True)

        _btnAnulujSzkic = New Button With {.Text = "Anuluj", .AutoSize = True, .Margin = New Padding(0, Px(1), Px(8), 0)}
        AddHandler _btnAnulujSzkic.Click, Sub() ZakonczSzkicObszaru(zastosuj:=False)

        _lblStanSzkicu = New Label With {
            .AutoSize = True,
            .Margin = New Padding(Px(4), Px(6), 0, 0)
        }

        uklad.Controls.AddRange({_cmbNarzedzieSzkicu, _lblPromienSzkicu, _numPromienSzkicu, _btnNowaCzescSzkic, _btnNowyOtworSzkic, _btnCofnijSzkic, _btnZastosujSzkic, _btnAnulujSzkic, _lblStanSzkicu})
        _pasekSzkicu.Controls.Add(uklad)
        mapa.Parent.Controls.Add(_pasekSzkicu)

        _menuSzkicu = New ContextMenuStrip(components)
        _menuSzkicu.Items.Add("Zakończ obrys", Nothing,
                              Sub()
                                  If _szkic IsNot Nothing AndAlso _szkic.Zakoncz() Then
                                      OdswiezStanPaskaSzkicu()
                                      OdswiezWarstweSzkicu()
                                  End If
                              End Sub)
        _menuSzkicu.Items.Add("Cofnij", Nothing,
                              Sub()
                                  If _szkic IsNot Nothing AndAlso _szkic.Cofnij() Then
                                      OdswiezStanPaskaSzkicu()
                                      OdswiezWarstweSzkicu()
                                  End If
                              End Sub)
        _menuSzkicu.Items.Add("Usuń najbliższy wierzchołek", Nothing,
                              Sub()
                                  If _szkic Is Nothing Then Return
                                  Dim idx = ZnajdzWierzcholekPodKursorem(_ostatniPunktSzkicuMenu)
                                  If idx >= 0 AndAlso _szkic.UsunWierzcholek(idx) Then
                                      OdswiezStanPaskaSzkicu()
                                      OdswiezWarstweSzkicu()
                                  End If
                              End Sub)
        _menuSzkicu.Items.Add(New ToolStripSeparator())
        _menuSzkicu.Items.Add("Anuluj szkic", Nothing, Sub() ZakonczSzkicObszaru(zastosuj:=False))
    End Sub

    Private Sub OdswiezStanPaskaSzkicu()
        If _szkic Is Nothing OrElse _pasekSzkicu Is Nothing Then Return
        Dim potrzebujePromienia = (_szkic.Typ <> TypSzkicuObszaru.Wielobok)
        Dim jestWielobok = (_szkic.Typ = TypSzkicuObszaru.Wielobok)
        _lblPromienSzkicu.Visible = potrzebujePromienia
        _numPromienSzkicu.Visible = potrzebujePromienia
        _btnNowaCzescSzkic.Visible = jestWielobok
        _btnNowyOtworSzkic.Visible = jestWielobok
        _btnNowaCzescSzkic.Enabled = jestWielobok AndAlso _szkic.Zakonczony AndAlso _szkic.Punkty.Count >= 3
        _btnNowyOtworSzkic.Enabled = jestWielobok AndAlso _szkic.Zakonczony AndAlso _szkic.Punkty.Count >= 3
        _lblPromienSzkicu.Text = If(_szkic.Typ = TypSzkicuObszaru.Korytarz, "Szerokość pasa (m):", "Promień (m):")
        _btnCofnijSzkic.Enabled = _szkic.CzyMoznaCofnac

        Select Case _szkic.Stan
            Case StanSzkicuObszaru.Poprawny
                _btnZastosujSzkic.Enabled = True
                _lblStanSzkicu.ForeColor = StylOkien.SukcesTekst
                Dim infoCzesci = If(jestWielobok AndAlso _szkic.CzesciWieloboku.Count > 1, $" ({_szkic.CzesciWieloboku.Count} części)", "")
                _lblStanSzkicu.Text = $"Szkic gotowy{infoCzesci} — kliknij Zastosuj."
            Case StanSzkicuObszaru.Niepoprawny
                _btnZastosujSzkic.Enabled = False
                _lblStanSzkicu.ForeColor = StylOkien.BladTekst
                _lblStanSzkicu.Text = If(_szkic.CzyEdycjaOtworu,
                                         "Wykluczenie musi leżeć wewnątrz wieloboku bez przecięć — popraw wierzchołki.",
                                         "Przecinające się boki (zaznaczone na czerwono) — popraw wierzchołki.")
            Case Else
                _btnZastosujSzkic.Enabled = False
                _lblStanSzkicu.ForeColor = SystemColors.ControlText
                Select Case _szkic.Typ
                    Case TypSzkicuObszaru.Wielobok
                        Dim cel = If(_szkic.CzyEdycjaOtworu, "wykluczenia", "wieloboku")
                        _lblStanSzkicu.Text = $"Klikaj punkty {cel} ({_szkic.Punkty.Count}/3+); dwuklik kończy."
                    Case TypSzkicuObszaru.Korytarz
                        _lblStanSzkicu.Text = $"Klikaj punkty trasy ({_szkic.Punkty.Count}/2+); dwuklik kończy."
                    Case TypSzkicuObszaru.Kolo
                        _lblStanSzkicu.Text = "Kliknij środek koła na mapie."
                    Case TypSzkicuObszaru.Punkty
                        _lblStanSzkicu.Text = $"Klikaj kolejne punkty buforowe ({_szkic.Punkty.Count})."
                End Select
        End Select
    End Sub

    Private Sub ZakonczSzkicObszaru(zastosuj As Boolean)
        If _szkic Is Nothing Then Return
        Dim wynikowyObszar As ObszarPobierania = Nothing
        If zastosuj Then
            If _szkic.Stan <> StanSzkicuObszaru.Poprawny Then Return
            wynikowyObszar = _szkic.BudujObszar()
        End If

        _szkic = Nothing
        _indeksPrzeciaganegoWierzcholka = -1
        mapa.CanDragMap = True
        If _pasekSzkicu IsNot Nothing Then _pasekSzkicu.Visible = False
        WyczyscWarstweSzkicu()

        If wynikowyObszar IsNot Nothing Then
            ZastosujObszarPobierania(wynikowyObszar)
        End If
    End Sub

    Friend Sub ZastosujObszarPobierania(obszar As ObszarPobierania)
        If obszar Is Nothing OrElse Not obszar.Poprawny Then Return
        _dzialkaKatastralna = Nothing
        _korytarz = Nothing
        _poligonObszaru = Nothing
        _zasiegPoligonu = New Zasieg()
        _aktywnyObszarGeometryczny = Nothing
        UsunKorytarzToolStripMenuItem.Enabled = False

        Select Case obszar.Rodzaj
            Case RodzajObszaruPobierania.Prostokat
                Dim z = obszar.ZasiegWUkladzie(Ustawienia.Uklad)
                UstawPolaZasiegu(z)
                _zasiegZaznaczonyMysza = ZasiegPolXY()
            Case RodzajObszaruPobierania.Poligon
                _aktywnyObszarGeometryczny = obszar
                UstawObszarPoligonu(obszar.Poligon, obszar.Nazwa)
                Return
            Case RodzajObszaruPobierania.Korytarz
                _korytarz = obszar.Korytarz
                _aktywnyObszarGeometryczny = obszar
                UsunKorytarzToolStripMenuItem.Enabled = True
                UstawPolaZasiegu(obszar.ZasiegWUkladzie(Ustawienia.Uklad))
                PokazKorytarz()
                Return
            Case RodzajObszaruPobierania.Kolo, RodzajObszaruPobierania.Punkty
                _aktywnyObszarGeometryczny = obszar
                UstawPolaZasiegu(obszar.ZasiegWUkladzie(Ustawienia.Uklad))
                _zasiegObszaruGeometrycznego = ZasiegPolXY()
        End Select
        PokazObszarNaMapie()
    End Sub

    Private Function ObsluzMyszSzkicuDown(e As MouseEventArgs) As Boolean
        If _szkic Is Nothing Then Return False
        If e.Button = MouseButtons.Right Then
            _ostatniPunktSzkicuMenu = e.Location
            mapa.SelectedArea = RectLatLng.Empty
            _menuSzkicu?.Show(mapa, e.Location)
            Return True
        End If
        If e.Button <> MouseButtons.Left Then Return False
        ' Dwuklik kończący obrys nie powinien dodawać nadmiarowego wierzchołka ani uruchamiać przeciągania.
        If e.Clicks >= 2 Then Return True

        Dim idx = ZnajdzWierzcholekPodKursorem(e.Location)
        If idx >= 0 Then
            _indeksPrzeciaganegoWierzcholka = idx
            ' Zapisujemy migawkę do historii Cofnij przed rozpoczęciem przeciągania wierzchołka.
            _szkic.PrzesunWierzcholek(idx, _szkic.Punkty(idx), zapiszHistorie:=True)
            mapa.CanDragMap = False
            Return True
        End If

        If Not _szkic.Zakonczony OrElse _szkic.Typ = TypSzkicuObszaru.Kolo OrElse _szkic.Typ = TypSzkicuObszaru.Punkty Then
            Dim geo = mapa.FromLocalToLatLng(e.X, e.Y)
            _szkic.DodajPunkt(New PunktGeo(geo.Lat, geo.Lng))
            OdswiezStanPaskaSzkicu()
            OdswiezWarstweSzkicu()
            Return True
        End If
        Return False
    End Function

    Private Function ObsluzMyszSzkicuMove(e As MouseEventArgs) As Boolean
        If _szkic Is Nothing Then Return False
        If e.Button = MouseButtons.Right Then
            If Not mapa.SelectedArea.IsEmpty Then mapa.SelectedArea = RectLatLng.Empty
            Return True
        End If
        If _indeksPrzeciaganegoWierzcholka < 0 Then Return False
        If e.Button = MouseButtons.Left Then
            Dim geo = mapa.FromLocalToLatLng(e.X, e.Y)
            _szkic.PrzesunWierzcholek(_indeksPrzeciaganegoWierzcholka, New PunktGeo(geo.Lat, geo.Lng), zapiszHistorie:=False)
            OdswiezStanPaskaSzkicu()
            OdswiezWarstweSzkicu()
            Return True
        End If
        ' Przycisk puszczony poza oknem mapy — przywracamy możliwość przesuwania mapy.
        _indeksPrzeciaganegoWierzcholka = -1
        mapa.CanDragMap = True
        Return False
    End Function

    Private Function ObsluzMyszSzkicuUp(e As MouseEventArgs) As Boolean
        If _szkic Is Nothing Then Return False
        If e.Button = MouseButtons.Right Then
            If Not mapa.SelectedArea.IsEmpty Then mapa.SelectedArea = RectLatLng.Empty
            Return True
        End If
        If _indeksPrzeciaganegoWierzcholka >= 0 Then
            _indeksPrzeciaganegoWierzcholka = -1
            mapa.CanDragMap = True
            OdswiezStanPaskaSzkicu()
            OdswiezWarstweSzkicu()
            Return True
        End If
        Return False
    End Function

    Private Function ObsluzMyszSzkicuDoubleClick(e As MouseEventArgs) As Boolean
        If _szkic Is Nothing Then Return False
        If e.Button = MouseButtons.Left Then
            If _szkic.Zakoncz() Then
                OdswiezStanPaskaSzkicu()
                OdswiezWarstweSzkicu()
            End If
        End If
        Return True
    End Function

    Private Function ZnajdzWierzcholekPodKursorem(punktEkranu As Point) As Integer
        If _szkic Is Nothing Then Return -1
        Dim progPx = Px(10)
        Dim najlepszy = -1
        Dim najlepszyDystans = Double.MaxValue
        For i = 0 To _szkic.Punkty.Count - 1
            Dim p = _szkic.Punkty(i)
            Dim loc = mapa.FromLatLngToLocal(New PointLatLng(p.Szerokosc, p.Dlugosc))
            Dim d = Math.Sqrt((loc.X - punktEkranu.X) ^ 2 + (loc.Y - punktEkranu.Y) ^ 2)
            If d <= progPx AndAlso d < najlepszyDystans Then
                najlepszyDystans = d
                najlepszy = i
            End If
        Next
        Return najlepszy
    End Function

    Private Sub WyczyscWarstweSzkicu()
        If _szkicOverlay Is Nothing Then Return
        For Each m In _szkicOverlay.Markers
            m.Dispose()
        Next
        _szkicOverlay.Markers.Clear()
        For Each r In _szkicOverlay.Routes
            r.Stroke?.Dispose()
            r.Stroke = Nothing
            r.Dispose()
        Next
        _szkicOverlay.Routes.Clear()
        For Each p In _szkicOverlay.Polygons
            p.Stroke?.Dispose()
            p.Stroke = Nothing
            p.Fill?.Dispose()
            p.Fill = Nothing
            p.Dispose()
        Next
        _szkicOverlay.Polygons.Clear()
        mapa.Overlays.Remove(_szkicOverlay)
        _szkicOverlay.Dispose()
        _szkicOverlay = Nothing
    End Sub

    Private Sub OdswiezWarstweSzkicu()
        WyczyscWarstweSzkicu()
        If _szkic Is Nothing Then Return
        ' Pułapka GMap.NET 2.1.7: warstwa musi zostać podpięta przed dodaniem obiektów.
        _szkicOverlay = New GMapOverlay("szkicObszaru")
        mapa.Overlays.Add(_szkicOverlay)

        Dim punkty = _szkic.Punkty

        If _szkic.Typ = TypSzkicuObszaru.Wielobok Then
            For ic = 0 To _szkic.CzesciWieloboku.Count - 1
                Dim cz = _szkic.CzesciWieloboku(ic)
                Dim aktywna = (ic = _szkic.IndeksAktywnejCzesci AndAlso Not _szkic.CzyEdycjaOtworu)
                If cz.Zewnetrzny.Count >= 3 AndAlso (Not aktywna OrElse _szkic.Zakonczony) Then
                    Dim lista = cz.Zewnetrzny.Select(Function(p) New PointLatLng(p.Szerokosc, p.Dlugosc)).ToList()
                    Dim poli As New GMapPolygon(lista, $"szkic_wielobok_{ic}") With {
                        .Fill = New SolidBrush(Color.FromArgb(If(aktywna, 45, 25), Color.RoyalBlue)),
                        .Stroke = New Pen(If(aktywna, Color.RoyalBlue, Color.SteelBlue), If(aktywna, 2.0F, 1.5F))
                    }
                    _szkicOverlay.Polygons.Add(poli)
                End If
                For idxOtw = 0 To cz.Otwory.Count - 1
                    Dim otw = cz.Otwory(idxOtw)
                    Dim aktywnyOtw = (ic = _szkic.IndeksAktywnejCzesci AndAlso idxOtw = _szkic.IndeksAktywnegoOtworu)
                    If otw.Count >= 3 AndAlso (Not aktywnyOtw OrElse _szkic.Zakonczony) Then
                        Dim listaOtw = otw.Select(Function(p) New PointLatLng(p.Szerokosc, p.Dlugosc)).ToList()
                        Dim poliOtw As New GMapPolygon(listaOtw, $"szkic_otwor_{ic}_{idxOtw}") With {
                            .Fill = New SolidBrush(Color.FromArgb(55, Color.OrangeRed)),
                            .Stroke = New Pen(Color.DarkOrange, 2.0F) With {.DashStyle = DashStyle.Dash}
                        }
                        _szkicOverlay.Polygons.Add(poliOtw)
                    End If
                Next
            Next
        End If

        If punkty.Count = 0 Then Return

        Dim przeciete = New HashSet(Of Integer)(_szkic.PrzecinajaceBoki())
        Dim liczbaOdcinkow = If(_szkic.Typ = TypSzkicuObszaru.Wielobok AndAlso _szkic.Zakonczony, punkty.Count,
                                If(_szkic.Typ = TypSzkicuObszaru.Punkty, 0, Math.Max(0, punkty.Count - 1)))
        For i = 0 To liczbaOdcinkow - 1
            Dim a = punkty(i)
            Dim b = punkty((i + 1) Mod punkty.Count)
            Dim zly = przeciete.Contains(i)
            Dim kolorBoku = If(zly, Color.Red, If(_szkic.CzyEdycjaOtworu, Color.DarkOrange, Color.RoyalBlue))
            Dim trasa As New GMapRoute({New PointLatLng(a.Szerokosc, a.Dlugosc), New PointLatLng(b.Szerokosc, b.Dlugosc)}, "bok_" & i) With {
                .Stroke = New Pen(kolorBoku, If(zly, 3.0F, 2.0F))
            }
            _szkicOverlay.Routes.Add(trasa)
        Next

        If (_szkic.Typ = TypSzkicuObszaru.Kolo OrElse _szkic.Typ = TypSzkicuObszaru.Punkty) AndAlso punkty.Count >= 1 Then
            Dim r = _szkic.PromienMetry
            For ip = 0 To punkty.Count - 1
                Dim srodek = punkty(ip)
                Dim obwod As New List(Of PointLatLng)(36)
                Dim dLat = (r / 6371000.0) * (180.0 / Math.PI)
                Dim dLon = dLat / Math.Max(0.05, Math.Cos(srodek.Szerokosc * Math.PI / 180.0))
                For kat = 0 To 35
                    Dim rad = kat * 10.0 * Math.PI / 180.0
                    obwod.Add(New PointLatLng(srodek.Szerokosc + dLat * Math.Sin(rad), srodek.Dlugosc + dLon * Math.Cos(rad)))
                Next
                Dim kolo As New GMapPolygon(obwod, $"szkic_kolo_{ip}") With {
                    .Fill = New SolidBrush(Color.FromArgb(45, Color.RoyalBlue)),
                    .Stroke = New Pen(Color.RoyalBlue, 2.0F)
                }
                _szkicOverlay.Polygons.Add(kolo)
            Next
        End If

        For i = 0 To punkty.Count - 1
            Dim p = punkty(i)
            Dim m As New GMarkerGoogle(New PointLatLng(p.Szerokosc, p.Dlugosc), GMarkerGoogleType.blue_small) With {
                .ToolTipText = $"Wierzchołek {i + 1}"
            }
            _szkicOverlay.Markers.Add(m)
        Next
    End Sub

    Friend Sub ImportujPunktyGpxJakoBufory()
        If PobieranieTrwa("Import punktów GPX") Then Return
        Using dlg As New OpenFileDialog With {
            .Title = "Wybierz plik GPX z punktami (wpt)",
            .Filter = "Pliki GPX (*.gpx)|*.gpx|Wszystkie pliki (*.*)|*.*"
        }
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                Dim warstwa = CzytnikNakladekWektorowych.WczytajZPliku(dlg.FileName)
                If warstwa Is Nothing OrElse warstwa.Punkty.Count = 0 Then
                    MessageBox.Show(Me, "W wybranym pliku GPX nie znaleziono żadnych punktów (<wpt>).",
                                    "Punkty GPX", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Return
                End If
                Dim promienTxt = Microsoft.VisualBasic.Interaction.InputBox(
                    $"Znaleziono {warstwa.Punkty.Count} punktów. Podaj promień bufora wokół każdego punktu (w metrach):",
                    "Bufory punktów GPX", "500")
                If String.IsNullOrWhiteSpace(promienTxt) Then Return
                Dim promien As Double
                If Not Double.TryParse(promienTxt.Trim().Replace(","c, "."c), Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, promien) OrElse promien < 10 OrElse promien > 50000 Then
                    MessageBox.Show(Me, "Podaj poprawny promień z zakresu 10–50000 m.", "Bufory punktów GPX", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If
                Dim punkty = warstwa.Punkty.Select(Function(p) p.Pozycja).ToList()
                Dim obszar = ObszarPobierania.ZPunktow(punkty, promien, System.IO.Path.GetFileNameWithoutExtension(dlg.FileName))
                ZastosujObszarPobierania(obszar)
            Catch ex As Exception
                MessageBox.Show(Me, "Nie udało się wczytać punktów GPX: " & OpisBledu.Z(ex), "Punkty GPX", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

End Class

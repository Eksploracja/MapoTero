'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On

Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Net
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Xml.Linq

''' <summary>
''' Odczyt własnych nakładek wektorowych z plików GPX, KML, KMZ i GeoJSON (punkty POI, ślady, poligony/działki
''' z atrybutami i kolorami z pliku). Wszystkie obiekty są zwracane w WGS84. Pliki .gpkg czyta
''' <c>CzytnikGeoPackage.WczytajJakoNakladke</c> w projekcie Silnik.
''' </summary>
Public NotInheritable Class CzytnikNakladekWektorowych

    Private Sub New()
    End Sub

    Public Shared Function WczytajZPliku(sciezka As String) As WarstwaWektorowa
        If Not File.Exists(sciezka) Then Throw New FileNotFoundException("Nie znaleziono pliku nakładki.", sciezka)
        'stan sprzed odczytu: zmiana w trakcie czytania ma być widoczna jako różnica
        Dim stan = OdwolanieDoPlikuKolejki.ZPliku(sciezka)
        Dim nazwa = Path.GetFileNameWithoutExtension(sciezka)
        Dim ext = Path.GetExtension(sciezka).ToLowerInvariant()
        Dim w As WarstwaWektorowa
        Select Case ext
            Case ".gpx"
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)
                Using fs = File.OpenRead(sciezka)
                    w = ParsujGpx(XDocument.Load(fs), nazwa)
                End Using
            Case ".kml"
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)
                Using fs = File.OpenRead(sciezka)
                    w = ParsujKml(XDocument.Load(fs), nazwa)
                End Using
            Case ".kmz"
                w = ParsujKmz(sciezka, nazwa)
            Case ".geojson", ".json"
                w = ParsujGeoJson(File.ReadAllText(sciezka, Encoding.UTF8), nazwa)
            Case ".gpkg"
                Throw New NotSupportedException("Pliki .gpkg wczytuje CzytnikGeoPackage.WczytajJakoNakladke (projekt Silnik).")
            Case Else
                Throw New NotSupportedException($"Nieobsługiwane rozszerzenie nakładki: {ext} (obsługiwane: .gpx, .kml, .kmz, .geojson, .json, .gpkg).")
        End Select
        w.SciezkaPliku = sciezka
        w.StanPliku = stan
        Return w
    End Function

    ''' <summary>Uzupełnia kolumny atrybutów, kolumnę etykiet i zasięg warstwy (wspólne dla wszystkich czytników).</summary>
    Public Shared Sub Zakoncz(w As WarstwaWektorowa)
        Dim klucze As New List(Of String)
        Dim widziane As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim dodaj = Sub(a As IReadOnlyDictionary(Of String, String))
                        For Each k In a.Keys
                            If widziane.Add(k) Then klucze.Add(k)
                        Next
                    End Sub
        For Each p In w.Punkty : dodaj(p.Atrybuty) : Next
        For Each l In w.Linie : dodaj(l.Atrybuty) : Next
        For Each g In w.Poligony : dodaj(g.Atrybuty) : Next
        w.DostepneKolumny.Clear()
        w.DostepneKolumny.AddRange(klucze)
        w.Styl.KolumnaEtykiety = WarstwaWektorowa.DomyslnaKolumnaEtykiety(klucze)
        w.PrzeliczAabb()
    End Sub

    Private Shared Function NowySlownik() As Dictionary(Of String, String)
        Return New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    End Function

    Private Shared Function Dziecko(e As XElement, nazwa As String) As XElement
        Return e.Elements().FirstOrDefault(Function(x) x.Name.LocalName = nazwa)
    End Function

    Private Shared Function TekstDziecka(e As XElement, nazwa As String) As String
        Dim d = Dziecko(e, nazwa)
        Return If(d Is Nothing, String.Empty, d.Value.Trim())
    End Function

    Private Shared Function Liczba(tekst As String, ByRef wartosc As Double) As Boolean
        Return Double.TryParse(tekst, NumberStyles.Float, CultureInfo.InvariantCulture, wartosc) AndAlso Double.IsFinite(wartosc)
    End Function

#Region "GPX"

    Public Shared Function ParsujGpx(trescXml As String, Optional nazwa As String = "GPX") As WarstwaWektorowa
        Return ParsujGpx(XDocument.Parse(trescXml), nazwa)
    End Function

    Private Shared Function ParsujGpx(doc As XDocument, nazwa As String) As WarstwaWektorowa
        Dim w As New WarstwaWektorowa With {.Nazwa = nazwa}
        For Each wpt In doc.Descendants().Where(Function(e) e.Name.LocalName = "wpt")
            Dim lat, lon As Double
            If Not Liczba(If(CStr(wpt.Attribute("lat")), ""), lat) OrElse Not Liczba(If(CStr(wpt.Attribute("lon")), ""), lon) Then Continue For
            Dim at = NowySlownik()
            Dim nm = TekstDziecka(wpt, "name"), desc = TekstDziecka(wpt, "desc"), sym = TekstDziecka(wpt, "sym")
            If nm <> "" Then at("name") = nm
            If desc <> "" Then at("desc") = desc
            If sym <> "" Then at("sym") = sym
            w.Punkty.Add(New PunktWektorowy(New PunktGeo(lat, lon), nm, desc, IkonaZSymbolu(sym), Nothing, at))
        Next
        For Each trk In doc.Descendants().Where(Function(e) e.Name.LocalName = "trk")
            Dim nm = TekstDziecka(trk, "name")
            Dim kolor = KolorZRozszerzenGarmin(trk)
            For Each seg In trk.Elements().Where(Function(e) e.Name.LocalName = "trkseg")
                DodajLinieGpx(w, seg, "trkpt", nm, kolor)
            Next
        Next
        For Each rte In doc.Descendants().Where(Function(e) e.Name.LocalName = "rte")
            DodajLinieGpx(w, rte, "rtept", TekstDziecka(rte, "name"), KolorZRozszerzenGarmin(rte))
        Next
        Zakoncz(w)
        Return w
    End Function

    Private Shared Sub DodajLinieGpx(w As WarstwaWektorowa, rodzic As XElement, nazwaPunktu As String, nm As String, kolor As Integer?)
        Dim punkty As New List(Of PunktGeo)
        For Each pt In rodzic.Elements().Where(Function(e) e.Name.LocalName = nazwaPunktu)
            Dim lat, lon As Double
            If Liczba(If(CStr(pt.Attribute("lat")), ""), lat) AndAlso Liczba(If(CStr(pt.Attribute("lon")), ""), lon) Then punkty.Add(New PunktGeo(lat, lon))
        Next
        If punkty.Count < 2 Then Return
        Dim at = NowySlownik()
        If nm <> "" Then at("name") = nm
        w.Linie.Add(New LiniaWektorowa(punkty, nm, kolor, at))
    End Sub

    Private Shared Function KolorZRozszerzenGarmin(e As XElement) As Integer?
        Dim d = e.Descendants().FirstOrDefault(Function(x) x.Name.LocalName = "DisplayColor")
        If d Is Nothing Then Return Nothing
        Return KolorGarmin(d.Value.Trim())
    End Function

    ''' <summary>Kolor z nazwy Garmin (gpxx:DisplayColor) jako ARGB; Nothing dla nieznanej nazwy.</summary>
    Public Shared Function KolorGarmin(nazwa As String) As Integer?
        Select Case If(nazwa, "").Trim().ToLowerInvariant()
            Case "black" : Return &HFF000000
            Case "darkred" : Return &HFF8B0000
            Case "darkgreen" : Return &HFF006400
            Case "darkyellow" : Return &HFF808000
            Case "darkblue" : Return &HFF00008B
            Case "darkmagenta" : Return &HFF8B008B
            Case "darkcyan" : Return &HFF008B8B
            Case "lightgray", "lightgrey" : Return &HFFD3D3D3
            Case "darkgray", "darkgrey" : Return &HFF696969
            Case "red" : Return &HFFFF0000
            Case "green" : Return &HFF00C800
            Case "yellow" : Return &HFFFFFF00
            Case "blue" : Return &HFF0000FF
            Case "magenta" : Return &HFFFF00FF
            Case "cyan" : Return &HFF00FFFF
            Case "white" : Return &HFFFFFFFF
            Case Else : Return Nothing
        End Select
    End Function

    ''' <summary>Mapowanie popularnych nazw symboli Garmin/Locus na ikonę; Nothing - ikona domyślna warstwy.</summary>
    Public Shared Function IkonaZSymbolu(symbol As String) As IkonaPoi?
        Dim s = If(symbol, "").Trim().ToLowerInvariant()
        If s = "" Then Return Nothing
        If s.Contains("parking") Then Return IkonaPoi.Parking
        If s.Contains("campground") OrElse s.Contains("tent") OrElse s.Contains("camp") Then Return IkonaPoi.Namiot
        If s.Contains("summit") OrElse s.Contains("peak") OrElse s.Contains("mountain") Then Return IkonaPoi.Szczyt
        If s.Contains("water") OrElse s.Contains("spring") OrElse s.Contains("drinking") Then Return IkonaPoi.Zrodlo
        If s.Contains("shelter") OrElse s.Contains("hut") OrElse s.Contains("lodging") Then Return IkonaPoi.Schronisko
        If s.Contains("flag") Then Return IkonaPoi.Flaga
        If s.Contains("danger") OrElse s.Contains("warning") OrElse s.Contains("skull") Then Return IkonaPoi.Uwaga
        Return Nothing
    End Function

#End Region

#Region "KML / KMZ"

    Private Class StylKml
        Public Linia As Integer?
        Public Wypelnienie As Integer?
        Public Ikona As Integer?
    End Class

    ''' <summary>
    ''' Kolor KML (aabbggrr: alfa, niebieski, zielony, czerwony) jako ARGB programu (aarrggbb); Nothing dla błędnego zapisu.
    ''' Zapis 6-znakowy (bbggrr) dostaje pełną nieprzezroczystość.
    ''' </summary>
    Public Shared Function ParsujKolorKml(hex As String) As Integer?
        If hex Is Nothing Then Return Nothing
        Dim t = hex.Trim().TrimStart("#"c)
        Dim a = 255
        If t.Length = 8 Then
            If Not Integer.TryParse(t.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, a) Then Return Nothing
            t = t.Substring(2)
        ElseIf t.Length <> 6 Then
            Return Nothing
        End If
        Dim b, g, r As Integer
        If Not Integer.TryParse(t.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, b) OrElse
           Not Integer.TryParse(t.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, g) OrElse
           Not Integer.TryParse(t.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, r) Then Return Nothing
        Return (a << 24) Or (r << 16) Or (g << 8) Or b
    End Function

    Public Shared Function ParsujKml(trescXml As String, Optional nazwa As String = "KML") As WarstwaWektorowa
        Return ParsujKml(XDocument.Parse(trescXml), nazwa)
    End Function

    Private Shared Function ParsujKmz(sciezka As String, nazwa As String) As WarstwaWektorowa
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)
        Using zip = ZipFile.OpenRead(sciezka)
            Dim wpis = If(zip.Entries.FirstOrDefault(Function(e) e.FullName.Equals("doc.kml", StringComparison.OrdinalIgnoreCase)),
                          zip.Entries.FirstOrDefault(Function(e) e.FullName.EndsWith(".kml", StringComparison.OrdinalIgnoreCase)))
            If wpis Is Nothing Then Throw New InvalidDataException("Archiwum KMZ nie zawiera pliku KML.")
            Using s = wpis.Open()
                Return ParsujKml(XDocument.Load(s), nazwa)
            End Using
        End Using
    End Function

    Private Shared Function StylZElementu(st As XElement) As StylKml
        Dim wynik As New StylKml
        Dim kolor = Function(nazwaPodstylu As String) As Integer?
                        Dim p = st.Elements().FirstOrDefault(Function(x) x.Name.LocalName = nazwaPodstylu)
                        Return If(p Is Nothing, CType(Nothing, Integer?), ParsujKolorKml(TekstDziecka(p, "color")))
                    End Function
        wynik.Linia = kolor("LineStyle")
        wynik.Wypelnienie = kolor("PolyStyle")
        wynik.Ikona = kolor("IconStyle")
        Return wynik
    End Function

    Private Shared Function ParsujKml(doc As XDocument, nazwa As String) As WarstwaWektorowa
        Dim w As New WarstwaWektorowa With {.Nazwa = nazwa}
        Dim style As New Dictionary(Of String, StylKml)
        Dim mapy As New Dictionary(Of String, String)
        For Each st In doc.Descendants().Where(Function(e) e.Name.LocalName = "Style")
            Dim id = CStr(st.Attribute("id"))
            If Not String.IsNullOrEmpty(id) Then style(id) = StylZElementu(st)
        Next
        For Each sm In doc.Descendants().Where(Function(e) e.Name.LocalName = "StyleMap")
            Dim id = CStr(sm.Attribute("id"))
            If String.IsNullOrEmpty(id) Then Continue For
            Dim para = sm.Elements().Where(Function(e) e.Name.LocalName = "Pair").
                FirstOrDefault(Function(e) TekstDziecka(e, "key") = "normal")
            If para Is Nothing Then Continue For
            Dim url = TekstDziecka(para, "styleUrl")
            If url <> "" Then
                mapy(id) = url.TrimStart("#"c)
            Else
                Dim inline = Dziecko(para, "Style")
                If inline IsNot Nothing Then style(id) = StylZElementu(inline)
            End If
        Next

        For Each pm In doc.Descendants().Where(Function(e) e.Name.LocalName = "Placemark")
            Dim stylPm As StylKml = Nothing
            Dim inl = Dziecko(pm, "Style")
            If inl IsNot Nothing Then
                stylPm = StylZElementu(inl)
            Else
                Dim id = TekstDziecka(pm, "styleUrl").TrimStart("#"c)
                Dim glebokosc = 0
                While mapy.ContainsKey(id) AndAlso glebokosc < 5
                    id = mapy(id) : glebokosc += 1
                End While
                If id <> "" Then style.TryGetValue(id, stylPm)
            End If
            Dim nm = TekstDziecka(pm, "name")
            Dim opis = OczyscOpisHtml(TekstDziecka(pm, "description"))
            Dim at = NowySlownik()
            If nm <> "" Then at("name") = nm
            If opis <> "" Then at("description") = opis
            For Each d In pm.Descendants().Where(Function(e) e.Name.LocalName = "Data" OrElse e.Name.LocalName = "SimpleData")
                Dim klucz = CStr(d.Attribute("name"))
                If String.IsNullOrEmpty(klucz) Then Continue For
                at(klucz) = If(d.Name.LocalName = "Data", TekstDziecka(d, "value"), d.Value.Trim())
            Next

            Dim kolorLinii = If(stylPm IsNot Nothing, If(stylPm.Linia, stylPm.Wypelnienie), Nothing)
            For Each pt In pm.Descendants().Where(Function(e) e.Name.LocalName = "Point")
                Dim pkt = ParsujWspolrzedne(TekstDziecka(pt, "coordinates"))
                If pkt.Count > 0 Then
                    w.Punkty.Add(New PunktWektorowy(pkt(0), nm, opis, Nothing, If(stylPm IsNot Nothing, stylPm.Ikona, Nothing), at))
                End If
            Next
            For Each ls In pm.Descendants().Where(Function(e) e.Name.LocalName = "LineString")
                Dim pkt = ParsujWspolrzedne(TekstDziecka(ls, "coordinates"))
                If pkt.Count >= 2 Then w.Linie.Add(New LiniaWektorowa(pkt, nm, If(stylPm IsNot Nothing, stylPm.Linia, Nothing), at))
            Next
            ' gx:Track (także w gx:MultiTrack) - ten sam czytnik co korytarz i ślad na wydruku
            For Each slad In pm.Descendants().Where(Function(e) e.Name.LocalName = "Track")
                Dim pkt = Korytarz.WspolrzedneSladuKml(slad)
                If pkt.Count >= 2 Then w.Linie.Add(New LiniaWektorowa(pkt, nm, If(stylPm IsNot Nothing, stylPm.Linia, Nothing), at))
            Next
            For Each pg In pm.Descendants().Where(Function(e) e.Name.LocalName = "Polygon")
                Dim zewn = pg.Descendants().FirstOrDefault(Function(e) e.Name.LocalName = "outerBoundaryIs")
                If zewn Is Nothing Then Continue For
                Dim obrys = ParsujWspolrzedne(WspolrzedneWewnatrz(zewn))
                If obrys.Count < 3 Then Continue For
                Dim otwory As New List(Of IEnumerable(Of PunktGeo))
                For Each wew In pg.Descendants().Where(Function(e) e.Name.LocalName = "innerBoundaryIs")
                    Dim o = ParsujWspolrzedne(WspolrzedneWewnatrz(wew))
                    If o.Count >= 3 Then otwory.Add(o)
                Next
                w.Poligony.Add(New PoligonWektorowy(obrys, otwory, nm, kolorLinii, at))
            Next
        Next
        Zakoncz(w)
        Return w
    End Function

    Private Shared Function WspolrzedneWewnatrz(e As XElement) As String
        Dim c = e.Descendants().FirstOrDefault(Function(x) x.Name.LocalName = "coordinates")
        Return If(c Is Nothing, String.Empty, c.Value)
    End Function

    Private Shared Function ParsujWspolrzedne(tekst As String) As List(Of PunktGeo)
        Dim wynik As New List(Of PunktGeo)
        If tekst Is Nothing Then Return wynik
        For Each token In tekst.Split({" "c, ControlChars.Tab, ControlChars.Cr, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
            Dim cz = token.Split(","c)
            Dim lon, lat As Double
            If cz.Length >= 2 AndAlso Liczba(cz(0), lon) AndAlso Liczba(cz(1), lat) Then wynik.Add(New PunktGeo(lat, lon))
        Next
        Return wynik
    End Function

    ''' <summary>Opis KML bez znaczników HTML (z zachowaniem podziałów wierszy jako spacji).</summary>
    Public Shared Function OczyscOpisHtml(html As String) As String
        If String.IsNullOrWhiteSpace(html) Then Return String.Empty
        Dim t = Regex.Replace(html, "<\s*(br|/p|/div|/tr|/li)\s*/?>", " ", RegexOptions.IgnoreCase)
        t = Regex.Replace(t, "<[^>]*>", String.Empty)
        t = WebUtility.HtmlDecode(t)
        Return Regex.Replace(t, "\s+", " ").Trim()
    End Function

#End Region

#Region "GeoJSON"

    Private Class CechaGeoJson
        Public ReadOnly Atrybuty As Dictionary(Of String, String) = NowySlownik()
        Public ReadOnly Punkty As New List(Of Punkt2D)
        Public ReadOnly Linie As New List(Of List(Of Punkt2D))
        Public ReadOnly Poligony As New List(Of List(Of List(Of Punkt2D)))
        Public Stroke As Integer?
        Public Fill As Integer?
        Public Marker As Integer?
        Public Ikona As IkonaPoi?
    End Class

    ''' <summary>
    ''' GeoJSON z poligonami/liniami/punktami. Układ współrzędnych rozpoznaje ten sam mechanizm co poligony obszaru
    ''' (nagłówek crs albo heurystyka: WGS84, PL-1992, PL-2000, UTM, Web Mercator).
    ''' </summary>
    Public Shared Function ParsujGeoJson(trescJson As String, Optional nazwa As String = "GeoJSON") As WarstwaWektorowa
        Dim w As New WarstwaWektorowa With {.Nazwa = nazwa}
        Dim cechy As New List(Of CechaGeoJson)
        Dim crsTekst As String = Nothing
        Using doc = JsonDocument.Parse(trescJson)
            Dim root = doc.RootElement
            Dim crs As JsonElement
            If root.ValueKind = JsonValueKind.Object AndAlso root.TryGetProperty("crs", crs) Then crsTekst = crs.GetRawText()
            ZbierzCechy(root, Nothing, cechy)
        End Using

        Dim minX = Double.MaxValue, minY = Double.MaxValue, maxX = Double.MinValue, maxY = Double.MinValue
        Dim liczPunkt = Sub(p As Punkt2D)
                            minX = Math.Min(minX, p.Wschod) : maxX = Math.Max(maxX, p.Wschod)
                            minY = Math.Min(minY, p.Polnoc) : maxY = Math.Max(maxY, p.Polnoc)
                        End Sub
        For Each c In cechy
            For Each p In c.Punkty : liczPunkt(p) : Next
            For Each l In c.Linie : For Each p In l : liczPunkt(p) : Next : Next
            For Each pg In c.Poligony : For Each r In pg : For Each p In r : liczPunkt(p) : Next : Next : Next
        Next
        If minX > maxX Then
            Zakoncz(w)
            Return w
        End If

        Dim rodzina As RodzinaUkladuPoligonu
        Dim zamien As Boolean
        Dim zgadywany As Boolean
        RozpoznajUklad(crsTekst, minX, minY, maxX, maxY, rodzina, zamien, zgadywany)
        Dim doWgs = Function(p As Punkt2D) As PunktGeo
                        Dim q = If(zamien, New Punkt2D(p.Polnoc, p.Wschod), p)
                        Dim g = ZestawPoligonow.PunktDoWgs84(rodzina, q)
                        Return New PunktGeo(g.Polnoc, g.Wschod)
                    End Function

        Dim srodek As New Punkt2D((minX + maxX) / 2.0, (minY + maxY) / 2.0)
        If zgadywany AndAlso rodzina = RodzinaUkladuPoligonu.Utm34N Then
            w.OstrzezenieUkladu = "Plik nie podaje strefy UTM, więc program przyjął strefę 34N. Jeśli dane są w strefie 33N lub 35N, " &
                                  "obiekty trafią kilkaset kilometrów obok. Zapisz wtedy plik w WGS84 (EPSG:4326)."
        ElseIf (Not WOkolicyPolski(doWgs(srodek)) AndAlso WOkolicyPolski(doWgs(New Punkt2D(srodek.Polnoc, srodek.Wschod)))) OrElse
               (rodzina = RodzinaUkladuPoligonu.Pl2000Strefa5 AndAlso
                Math.Abs(srodek.Wschod - 5500000.0) > 150000.0 AndAlso Math.Abs(srodek.Polnoc - 5500000.0) <= 150000.0) Then
            ' w strefie 5 wschód i północ mają podobne wartości; właściwy wschód leży do ok. 110 km od południka 15°
            w.OstrzezenieUkladu = "Położenie obiektów z tego pliku jest nietypowe, a po zamianie kolejności współrzędnych byłoby zwykłe dla Polski. " &
                                  "Plik ma prawdopodobnie odwróconą kolejność osi. Zapisz go ponownie w WGS84 (EPSG:4326), długość przed szerokością."
        End If

        For Each c In cechy
            Dim kol = DomyslnaWartoscEtykiety(c.Atrybuty)
            Dim opis As String = Nothing
            If Not c.Atrybuty.TryGetValue("description", opis) AndAlso Not c.Atrybuty.TryGetValue("desc", opis) Then opis = ""
            For Each p In c.Punkty
                w.Punkty.Add(New PunktWektorowy(doWgs(p), kol, opis, c.Ikona, c.Marker, c.Atrybuty))
            Next
            For Each l In c.Linie
                If l.Count >= 2 Then w.Linie.Add(New LiniaWektorowa(l.Select(doWgs), kol, c.Stroke, c.Atrybuty))
            Next
            For Each pg In c.Poligony
                If pg.Count = 0 OrElse pg(0).Count < 3 Then Continue For
                Dim otwory As New List(Of IEnumerable(Of PunktGeo))
                For i = 1 To pg.Count - 1
                    If pg(i).Count >= 3 Then otwory.Add(pg(i).Select(doWgs).ToList())
                Next
                w.Poligony.Add(New PoligonWektorowy(pg(0).Select(doWgs), otwory, kol, If(c.Stroke, c.Fill), c.Atrybuty))
            Next
        Next
        Zakoncz(w)
        Return w
    End Function

    Private Shared Function WOkolicyPolski(p As PunktGeo) As Boolean
        Return p.Szerokosc >= 48.5 AndAlso p.Szerokosc <= 55.5 AndAlso p.Dlugosc >= 13.5 AndAlso p.Dlugosc <= 24.6
    End Function

    Private Shared Function DomyslnaWartoscEtykiety(at As Dictionary(Of String, String)) As String
        Dim k = WarstwaWektorowa.DomyslnaKolumnaEtykiety(at.Keys)
        If k = "" Then Return String.Empty
        Return at(k)
    End Function

    ''' <summary>
    ''' Układ pliku wykrywa <see cref="ParserPoligonu"/> na zastępczym poligonie z obrysu wszystkich współrzędnych
    ''' i nagłówka crs - bez duplikowania heurystyki. Niewspierany układ z nagłówka zgłasza InvalidDataException.
    ''' </summary>
    Private Shared Sub RozpoznajUklad(crsTekst As String, minX As Double, minY As Double, maxX As Double, maxY As Double,
                                      ByRef rodzina As RodzinaUkladuPoligonu, ByRef zamien As Boolean, ByRef zgadywany As Boolean)
        Const eps As Double = 0.000001
        Dim f = Function(d As Double) As String
                    Return d.ToString("R", CultureInfo.InvariantCulture)
                End Function
        Dim x0 = minX - eps, y0 = minY - eps, x1 = maxX + eps, y1 = maxY + eps
        ' powiększenie nie może wyprowadzić stopni poza ±180, bo wtedy plik z całym światem uchodził za PL-1992
        If minX >= -180.0 AndAlso maxX <= 180.0 Then
            x0 = Math.Max(x0, -180.0) : x1 = Math.Min(x1, 180.0)
        End If
        Dim sb As New StringBuilder()
        sb.Append("{""type"":""Polygon"",")
        If crsTekst IsNot Nothing Then sb.Append("""crs"":").Append(crsTekst).Append(","c)
        sb.Append("""coordinates"":[[")
        sb.Append($"[{f(x0)},{f(y0)}],[{f(x1)},{f(y0)}],[{f(x1)},{f(y1)}],[{f(x0)},{f(y1)}],[{f(x0)},{f(y0)}]")
        sb.Append("]]}")
        Dim zestaw = ParserPoligonu.ParsujGeoJson(sb.ToString())
        rodzina = zestaw.WykrytyUklad
        zgadywany = zestaw.ZrodloWykryciaUkladu.StartsWith("Heurystyka", StringComparison.Ordinal)
        Dim srX = (minX + maxX) / 2.0, srY = (minY + maxY) / 2.0
        Select Case rodzina
            Case RodzinaUkladuPoligonu.Pl2000Strefa6, RodzinaUkladuPoligonu.Pl2000Strefa7, RodzinaUkladuPoligonu.Pl2000Strefa8
                zamien = srX < srY ' wschód z prefiksem strefy (miliony) jest większy niż północ
            Case RodzinaUkladuPoligonu.WebMercator
                ' tylko zakres Polski: wschód 1,4-2,8 mln, północ 6,1-7,6 mln; gdzie indziej wschód bywa większy od północy
                zamien = srX >= 6100000.0 AndAlso srX <= 7600000.0 AndAlso srY >= 1400000.0 AndAlso srY <= 2800000.0
            Case RodzinaUkladuPoligonu.Utm33N, RodzinaUkladuPoligonu.Utm34N, RodzinaUkladuPoligonu.Utm35N
                zamien = srX > srY ' wschód (100-900 tys.) < północ (5,3-6,2 mln)
            Case Else
                zamien = False
        End Select
    End Sub

    Private Shared Sub ZbierzCechy(elem As JsonElement, nadrzedna As CechaGeoJson, wynik As List(Of CechaGeoJson))
        If elem.ValueKind <> JsonValueKind.Object Then Return
        Dim typElem As JsonElement
        If Not elem.TryGetProperty("type", typElem) OrElse typElem.ValueKind <> JsonValueKind.String Then Return
        Dim typ = typElem.GetString()
        Select Case typ
            Case "FeatureCollection"
                Dim f As JsonElement
                If elem.TryGetProperty("features", f) AndAlso f.ValueKind = JsonValueKind.Array Then
                    For Each x In f.EnumerateArray() : ZbierzCechy(x, Nothing, wynik) : Next
                End If
            Case "Feature"
                Dim c As New CechaGeoJson
                Dim props As JsonElement
                If elem.TryGetProperty("properties", props) AndAlso props.ValueKind = JsonValueKind.Object Then OdczytajWlasciwosci(props, c)
                Dim g As JsonElement
                If elem.TryGetProperty("geometry", g) Then ZbierzCechy(g, c, wynik)
                wynik.Add(c)
            Case "GeometryCollection"
                Dim c = If(nadrzedna, New CechaGeoJson)
                Dim gs As JsonElement
                If elem.TryGetProperty("geometries", gs) AndAlso gs.ValueKind = JsonValueKind.Array Then
                    For Each g In gs.EnumerateArray() : ZbierzCechy(g, c, wynik) : Next
                End If
                If nadrzedna Is Nothing Then wynik.Add(c)
            Case "Point", "MultiPoint", "LineString", "MultiLineString", "Polygon", "MultiPolygon"
                Dim c = If(nadrzedna, New CechaGeoJson)
                Dim coords As JsonElement
                If elem.TryGetProperty("coordinates", coords) Then DodajGeometrie(typ, coords, c)
                If nadrzedna Is Nothing Then wynik.Add(c)
        End Select
    End Sub

    Private Shared Sub OdczytajWlasciwosci(props As JsonElement, c As CechaGeoJson)
        For Each p In props.EnumerateObject()
            Dim v As String
            Select Case p.Value.ValueKind
                Case JsonValueKind.String : v = p.Value.GetString()
                Case JsonValueKind.Number : v = p.Value.GetRawText()
                Case JsonValueKind.True : v = "true"
                Case JsonValueKind.False : v = "false"
                Case JsonValueKind.Null, JsonValueKind.Undefined : Continue For
                Case Else : v = p.Value.GetRawText()
            End Select
            c.Atrybuty(p.Name) = If(v, String.Empty)
            Select Case p.Name
                Case "stroke" : c.Stroke = KolorHex(v)
                Case "fill" : c.Fill = KolorHex(v)
                Case "marker-color" : c.Marker = KolorHex(v)
                Case "ikona"
                    Dim ik As IkonaPoi
                    If [Enum].TryParse(Of IkonaPoi)(v, True, ik) Then c.Ikona = ik
            End Select
        Next
    End Sub

    ''' <summary>Kolor simplestyle-spec #RRGGBB (lub #RGB) jako nieprzezroczysty ARGB.</summary>
    Public Shared Function KolorHex(tekst As String) As Integer?
        If tekst Is Nothing Then Return Nothing
        Dim t = tekst.Trim().TrimStart("#"c)
        If t.Length = 3 Then t = String.Concat(t.Select(Function(ch) New String(ch, 2)))
        Dim rgb As Integer
        If t.Length <> 6 OrElse Not Integer.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, rgb) Then Return Nothing
        Return (255 << 24) Or rgb
    End Function

    Private Shared Sub DodajGeometrie(typ As String, coords As JsonElement, c As CechaGeoJson)
        If coords.ValueKind <> JsonValueKind.Array Then Return
        Select Case typ
            Case "Point"
                Dim p As Punkt2D
                If PunktZJson(coords, p) Then c.Punkty.Add(p)
            Case "MultiPoint"
                For Each e In coords.EnumerateArray()
                    Dim p As Punkt2D
                    If PunktZJson(e, p) Then c.Punkty.Add(p)
                Next
            Case "LineString"
                c.Linie.Add(CiagZJson(coords))
            Case "MultiLineString"
                For Each e In coords.EnumerateArray() : c.Linie.Add(CiagZJson(e)) : Next
            Case "Polygon"
                c.Poligony.Add(PoligonZJson(coords))
            Case "MultiPolygon"
                For Each e In coords.EnumerateArray() : c.Poligony.Add(PoligonZJson(e)) : Next
        End Select
    End Sub

    Private Shared Function PunktZJson(e As JsonElement, ByRef p As Punkt2D) As Boolean
        If e.ValueKind <> JsonValueKind.Array OrElse e.GetArrayLength() < 2 Then Return False
        Dim x, y As Double
        If e(0).ValueKind = JsonValueKind.Number AndAlso e(1).ValueKind = JsonValueKind.Number AndAlso
           e(0).TryGetDouble(x) AndAlso e(1).TryGetDouble(y) AndAlso Double.IsFinite(x) AndAlso Double.IsFinite(y) Then
            p = New Punkt2D(x, y)
            Return True
        End If
        Return False
    End Function

    Private Shared Function CiagZJson(e As JsonElement) As List(Of Punkt2D)
        Dim l As New List(Of Punkt2D)
        If e.ValueKind <> JsonValueKind.Array Then Return l
        For Each x In e.EnumerateArray()
            Dim p As Punkt2D
            If PunktZJson(x, p) Then l.Add(p)
        Next
        Return l
    End Function

    Private Shared Function PoligonZJson(e As JsonElement) As List(Of List(Of Punkt2D))
        Dim l As New List(Of List(Of Punkt2D))
        If e.ValueKind <> JsonValueKind.Array Then Return l
        For Each r In e.EnumerateArray() : l.Add(CiagZJson(r)) : Next
        Return l
    End Function

#End Region

End Class

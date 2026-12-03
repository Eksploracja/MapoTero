'Copyright (C) <2015>  pajakt

'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.

'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports System.Text.RegularExpressions
Imports System.Xml.Linq

''' <summary>
''' Układ współrzędnych zestawu kafli WMTS: jeden z układów programu albo Web Mercator (EPSG:3857).
''' Współrzędne w konwencji programu: X - północna (szerokość), Y - wschodnia (długość).
''' </summary>
Public NotInheritable Class UkladKafliWmts

    Private Const R As Double = 6378137.0

    ''' <summary>Kod EPSG (dla CRS84 - 4326).</summary>
    Public ReadOnly Property Epsg As Integer
    ''' <summary>Układ programu; Nothing dla Web Mercator.</summary>
    Public ReadOnly Property Uklad As UkladWspolrzednych
    ''' <summary>Kolejność współrzędnych narożnika macierzy (TopLeftCorner) wg definicji układu: True - najpierw północna.</summary>
    Public ReadOnly Property NajpierwPolnoc As Boolean

    Private Sub New(epsg As Integer, uklad As UkladWspolrzednych, najpierwPolnoc As Boolean)
        Me.Epsg = epsg
        Me.Uklad = uklad
        Me.NajpierwPolnoc = najpierwPolnoc
    End Sub

    Public ReadOnly Property JestWebMercator As Boolean
        Get
            Return Uklad Is Nothing
        End Get
    End Property

    Public ReadOnly Property Geograficzny As Boolean
        Get
            Return Uklad IsNot Nothing AndAlso Uklad.Geograficzny
        End Get
    End Property

    ''' <summary>Liczba metrów w jednostce układu - do przeliczenia mianownika skali na rozmiar piksela (WMTS 1.0.0, 6.1).</summary>
    Public ReadOnly Property MetrowNaJednostke As Double
        Get
            Return If(Geograficzny, 2 * Math.PI * R / 360, 1.0)
        End Get
    End Property

    Public Function ZWgs84(p As PunktGeo) As PunktXY
        If Uklad IsNot Nothing Then Return Uklad.ZWgs84(p)
        Dim fi As Double = Math.Max(-85.0511287798, Math.Min(85.0511287798, p.Szerokosc)) * Math.PI / 180
        Return New PunktXY(R * Math.Log(Math.Tan(Math.PI / 4 + fi / 2)), R * p.Dlugosc * Math.PI / 180)
    End Function

    Public Function DoWgs84(p As PunktXY) As PunktGeo
        If Uklad IsNot Nothing Then Return Uklad.DoWgs84(p)
        Return New PunktGeo((2 * Math.Atan(Math.Exp(p.X / R)) - Math.PI / 2) * 180 / Math.PI, p.Y / R * 180 / Math.PI)
    End Function

    ''' <summary>
    ''' Układ z oznaczenia CRS zestawu kafli ("EPSG:2180", "urn:ogc:def:crs:EPSG::2180",
    ''' "http://www.opengis.net/def/crs/EPSG/0/3857", "urn:ogc:def:crs:OGC:1.3:CRS84").
    ''' Zwraca Nothing dla układu nieobsługiwanego przez program.
    ''' </summary>
    Public Shared Function ZOznaczenia(crs As String) As UkladKafliWmts
        If String.IsNullOrEmpty(crs) Then Return Nothing
        If crs.IndexOf("CRS84", StringComparison.OrdinalIgnoreCase) >= 0 Then
            Return New UkladKafliWmts(4326, UkladWspolrzednych.Wgs84, False)
        End If
        Dim m = Regex.Match(crs.Trim(), "(\d+)$")
        If Not m.Success Then Return Nothing
        Dim kod As Integer
        If Not Integer.TryParse(m.Groups(1).Value, NumberStyles.None, CultureInfo.InvariantCulture, kod) Then Return Nothing
        Select Case kod
            Case 3857, 900913, 102100, 102113, 3785
                Return New UkladKafliWmts(3857, Nothing, False)
        End Select
        Dim u = UkladWspolrzednych.ZKodu(kod)
        If u.Epsg <> kod Then Return Nothing
        Return New UkladKafliWmts(kod, u, u.NajpierwPolnoc)
    End Function

End Class

''' <summary>Macierz kafli (TileMatrix) - jeden poziom szczegółowości zestawu kafli.</summary>
Public Class MacierzKafliWmts
    Public Property Identyfikator As String = ""
    Public Property MianownikSkali As Double
    ''' <summary>Pierwsza i druga liczba TopLeftCorner (kolejność osi zależy od układu).</summary>
    Public Property NarozA As Double
    Public Property NarozB As Double
    Public Property SzerokoscKafla As Integer = 256
    Public Property WysokoscKafla As Integer = 256
    Public Property LiczbaKolumn As Integer
    Public Property LiczbaWierszy As Integer

    ''' <summary>Rozmiar piksela w jednostkach układu (piksel standardowy 0,28 mm).</summary>
    Public Function Rozdzielczosc(metrowNaJednostke As Double) As Double
        Return MianownikSkali * 0.00028 / metrowNaJednostke
    End Function

    ''' <summary>Lewy górny narożnik macierzy (X - północna, Y - wschodnia).</summary>
    Public Function LewyGorny(najpierwPolnoc As Boolean) As PunktXY
        Return If(najpierwPolnoc, New PunktXY(NarozA, NarozB), New PunktXY(NarozB, NarozA))
    End Function
End Class

''' <summary>Zestaw macierzy kafli (TileMatrixSet).</summary>
Public Class ZestawMacierzyWmts
    Public Property Identyfikator As String = ""
    Public Property Crs As String = ""
    Public ReadOnly Property Macierze As New List(Of MacierzKafliWmts)

    Public ReadOnly Property Uklad As UkladKafliWmts
        Get
            Return UkladKafliWmts.ZOznaczenia(Crs)
        End Get
    End Property
End Class

''' <summary>Powiązanie warstwy z zestawem macierzy, z opcjonalnymi ograniczeniami zakresu kafli (TileMatrixSetLimits).</summary>
Public Class PowiazanieZestawu
    Public Property Zestaw As String = ""
    ''' <summary>Identyfikator macierzy - {MinTileRow, MaxTileRow, MinTileCol, MaxTileCol}; pusty - bez ograniczeń.</summary>
    Public ReadOnly Property Limity As New Dictionary(Of String, Integer())
End Class

''' <summary>Szablon adresu kafla w trybie REST (ResourceURL resourceType="tile") lub XYZ/TMS.</summary>
Public Class SzablonKafla
    Public Property Format As String = ""
    Public Property Szablon As String = ""
    ''' <summary>Lista subdomen podstawianych pod {s} (np. a, b, c).</summary>
    Public ReadOnly Property Subdomeny As New List(Of String)
    ''' <summary>Schemat TMS: numer wiersza liczony od południa (2^z - 1 - wiersz).</summary>
    Public Property OdwroconeY As Boolean
End Class

''' <summary>Kafel poziomu mniej szczegółowego obejmujący brakujący kafel (wynik <see cref="PlanWmts.KafelNadrzedny"/>).</summary>
Public Class KafelNadrzednyWmts
    Public Property Adres As String = ""
    ''' <summary>Klucz kafla do pamięci podręcznej (bez podstawionej subdomeny).</summary>
    Public Property Klucz As String = ""
    ''' <summary>O ile poziomów wyżej leży kafel; jego bok dzieli się na 2^Poziomy części.</summary>
    Public Property Poziomy As Integer
    ''' <summary>Numer części (od 0, od północy) kafla nadrzędnego, która odpowiada brakującemu kaflowi.</summary>
    Public Property CzescWiersz As Integer
    ''' <summary>Numer części (od 0, od zachodu) kafla nadrzędnego, która odpowiada brakującemu kaflowi.</summary>
    Public Property CzescKolumna As Integer
End Class

''' <summary>Warstwa usługi WMTS.</summary>
Public Class WarstwaWmts
    Public Property Identyfikator As String = ""
    Public Property Tytul As String = ""
    ''' <summary>Nazwa typu usługi w opisach planu (domyślnie "WMTS"; dla kafelków z/x/y - "XYZ" lub "TMS").</summary>
    Public Property TypUslugiOpis As String = "WMTS"
    Public ReadOnly Property Formaty As New List(Of String)
    Public Property Styl As String = "default"
    Public ReadOnly Property Powiazania As New List(Of PowiazanieZestawu)
    Public ReadOnly Property Szablony As New List(Of SzablonKafla)
    ''' <summary>Wymiary (np. czas) z wartościami domyślnymi - do szablonów REST.</summary>
    Public ReadOnly Property Wymiary As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

    Public Overrides Function ToString() As String
        Return Identyfikator
    End Function
End Class

''' <summary>Opis usługi WMTS odczytany z dokumentu GetCapabilities (WMTS 1.0.0).</summary>
Public Class UslugaWmts

    Public ReadOnly Property Warstwy As New List(Of WarstwaWmts)
    Public ReadOnly Property Zestawy As New List(Of ZestawMacierzyWmts)
    ''' <summary>Adres operacji GetTile w trybie KVP; pusty, gdy usługa udostępnia kafle tylko w trybie REST.</summary>
    Public Property AdresKvp As String = ""
    Friend Property AdresKvpZDokumentu As Boolean

    ''' <summary>
    ''' Wyszukuje warstwę według identyfikatora, z tolerancją na wielkość liter, tytuł
    ''' oraz znane aliasy serwerów (np. Geoportal ShadedRelief: ISOK_Cien vs Cieniowanie między węzłami klastra).
    ''' </summary>
    Public Function Warstwa(identyfikator As String) As WarstwaWmts
        If Warstwy.Count = 0 OrElse String.IsNullOrEmpty(identyfikator) Then Return Nothing

        '1. Dokładny identyfikator
        Dim w = Warstwy.FirstOrDefault(Function(x) String.Equals(x.Identyfikator, identyfikator, StringComparison.Ordinal))
        If w IsNot Nothing Then Return w

        '2. Identyfikator bez uwzględniania wielkości liter
        w = Warstwy.FirstOrDefault(Function(x) String.Equals(x.Identyfikator, identyfikator, StringComparison.OrdinalIgnoreCase))
        If w IsNot Nothing Then Return w

        '3. Dopasowanie po tytule warstwy
        w = Warstwy.FirstOrDefault(Function(x) String.Equals(x.Tytul, identyfikator, StringComparison.OrdinalIgnoreCase))
        If w IsNot Nothing Then Return w

        '4. Znane aliasy serwerów (np. ISOK_Cien <-> Cieniowanie w usłudze ShadedRelief Geoportalu)
        For Each aliasNazwy In ZnaneAliasy(identyfikator)
            w = Warstwy.FirstOrDefault(Function(x) String.Equals(x.Identyfikator, aliasNazwy, StringComparison.OrdinalIgnoreCase) OrElse
                                                   String.Equals(x.Tytul, aliasNazwy, StringComparison.OrdinalIgnoreCase))
            If w IsNot Nothing Then Return w
        Next

        Return Nothing
    End Function

    Private Shared Function ZnaneAliasy(identyfikator As String) As IEnumerable(Of String)
        Dim lista As New List(Of String)
        If String.IsNullOrEmpty(identyfikator) Then Return lista

        'Geoportal NMT GRID1 ShadedRelief: różne węzły klastra zwracają ISOK_Cien albo Cieniowanie
        If identyfikator.Equals("ISOK_Cien", StringComparison.OrdinalIgnoreCase) OrElse
           identyfikator.Equals("ISOK-Cien", StringComparison.OrdinalIgnoreCase) OrElse
           identyfikator.Equals("ISOK_Cieniowanie", StringComparison.OrdinalIgnoreCase) Then
            lista.Add("Cieniowanie")
        ElseIf identyfikator.Equals("Cieniowanie", StringComparison.OrdinalIgnoreCase) Then
            lista.Add("ISOK_Cien")
        End If

        Return lista
    End Function

    Public Function Zestaw(identyfikator As String) As ZestawMacierzyWmts
        Return Zestawy.FirstOrDefault(Function(z) String.Equals(z.Identyfikator, identyfikator, StringComparison.Ordinal))
    End Function

    'elementy wyszukiwane po nazwie lokalnej - serwery różnie deklarują przestrzenie nazw (wmts, ows 1.1, bez prefiksów)
    Private Shared Function Dzieci(e As XElement, nazwa As String) As IEnumerable(Of XElement)
        Return e.Elements().Where(Function(x) x.Name.LocalName = nazwa)
    End Function

    Private Shared Function Dziecko(e As XElement, nazwa As String) As XElement
        Return Dzieci(e, nazwa).FirstOrDefault()
    End Function

    Private Shared Function Tekst(e As XElement, nazwa As String) As String
        Dim d = Dziecko(e, nazwa)
        Return If(d Is Nothing, "", d.Value.Trim())
    End Function

    Private Shared Function Atrybut(e As XElement, nazwa As String) As String
        Dim a = e.Attributes().FirstOrDefault(Function(x) x.Name.LocalName = nazwa)
        Return If(a Is Nothing, "", a.Value.Trim())
    End Function

    Private Shared Function LiczbaD(tekst As String) As Double
        Dim w As Double
        If Double.TryParse(tekst, NumberStyles.Float, CultureInfo.InvariantCulture, w) Then Return w
        Return 0
    End Function

    Private Shared Function LiczbaC(tekst As String, domyslna As Integer) As Integer
        Dim w As Integer
        If Integer.TryParse(tekst, NumberStyles.Integer, CultureInfo.InvariantCulture, w) Then Return w
        Return domyslna
    End Function

    ''' <summary>Odczyt dokumentu GetCapabilities. Adres dokumentu służy za adres KVP, gdy dokument go nie podaje.</summary>
    Public Shared Function Wczytaj(xml As String, adresCapabilities As String) As UslugaWmts
        Return Wczytaj(XDocument.Parse(xml), adresCapabilities)
    End Function

    ''' <summary>Odczyt dokumentu GetCapabilities z gotowego obiektu XML bez ponownej serializacji i parsowania.</summary>
    Public Shared Function Wczytaj(doc As XDocument, adresCapabilities As String) As UslugaWmts
        Dim korzen = If(doc Is Nothing, Nothing, doc.Root)
        If korzen Is Nothing OrElse korzen.Name.LocalName <> "Capabilities" Then
            Dim opis As String = If(korzen Is Nothing, "", korzen.Value.Trim())
            If opis.Length > 300 Then opis = opis.Substring(0, 300)
            Throw New FormatException("serwer nie zwrócił dokumentu WMTS Capabilities" & If(opis = "", "", ": " & opis))
        End If
        Dim u As New UslugaWmts()

        Dim zawartosc = Dziecko(korzen, "Contents")
        If zawartosc Is Nothing Then Throw New FormatException("dokument WMTS Capabilities nie zawiera sekcji Contents")

        For Each ez In Dzieci(zawartosc, "TileMatrixSet")
            Dim z As New ZestawMacierzyWmts With {.Identyfikator = Tekst(ez, "Identifier"), .Crs = Tekst(ez, "SupportedCRS")}
            For Each em In Dzieci(ez, "TileMatrix")
                Dim naroz = Tekst(em, "TopLeftCorner").Split({" "c, ChrW(9), ChrW(10), ChrW(13)}, StringSplitOptions.RemoveEmptyEntries)
                If naroz.Length < 2 Then Continue For
                Dim mianownik As Double = LiczbaD(Tekst(em, "ScaleDenominator"))
                Dim szerKafla As Integer = LiczbaC(Tekst(em, "TileWidth"), 256)
                Dim wysKafla As Integer = LiczbaC(Tekst(em, "TileHeight"), 256)
                If mianownik <= 0 OrElse szerKafla <= 0 OrElse wysKafla <= 0 Then Continue For
                z.Macierze.Add(New MacierzKafliWmts With {
                    .Identyfikator = Tekst(em, "Identifier"), .MianownikSkali = mianownik,
                    .NarozA = LiczbaD(naroz(0)), .NarozB = LiczbaD(naroz(1)),
                    .SzerokoscKafla = szerKafla, .WysokoscKafla = wysKafla,
                    .LiczbaKolumn = LiczbaC(Tekst(em, "MatrixWidth"), 0), .LiczbaWierszy = LiczbaC(Tekst(em, "MatrixHeight"), 0)})
            Next
            u.Zestawy.Add(z)
        Next

        For Each ew In Dzieci(zawartosc, "Layer")
            Dim w As New WarstwaWmts With {.Identyfikator = Tekst(ew, "Identifier"), .Tytul = Tekst(ew, "Title")}
            For Each ef In Dzieci(ew, "Format")
                w.Formaty.Add(ef.Value.Trim())
            Next
            Dim style = Dzieci(ew, "Style").ToList()
            Dim domyslny = style.FirstOrDefault(Function(s) Atrybut(s, "isDefault").Equals("true", StringComparison.OrdinalIgnoreCase))
            If domyslny Is Nothing Then domyslny = style.FirstOrDefault()
            If domyslny IsNot Nothing AndAlso Tekst(domyslny, "Identifier") <> "" Then w.Styl = Tekst(domyslny, "Identifier")
            For Each el In Dzieci(ew, "TileMatrixSetLink")
                Dim p As New PowiazanieZestawu With {.Zestaw = Tekst(el, "TileMatrixSet")}
                Dim limity = Dziecko(el, "TileMatrixSetLimits")
                If limity IsNot Nothing Then
                    For Each lim In Dzieci(limity, "TileMatrixLimits")
                        p.Limity(Tekst(lim, "TileMatrix")) = {LiczbaC(Tekst(lim, "MinTileRow"), 0), LiczbaC(Tekst(lim, "MaxTileRow"), Integer.MaxValue),
                                                              LiczbaC(Tekst(lim, "MinTileCol"), 0), LiczbaC(Tekst(lim, "MaxTileCol"), Integer.MaxValue)}
                    Next
                End If
                w.Powiazania.Add(p)
            Next
            For Each er In Dzieci(ew, "ResourceURL")
                ' pusty szablon albo adres wewnętrzny serwera (localhost, 10.x, 192.168.x) nie zadziała u użytkownika,
                ' a byłby wybrany przed działającym adresem KVP (MT-BUG-043)
                Dim szablonRest = Atrybut(er, "template")
                If Atrybut(er, "resourceType").Equals("tile", StringComparison.OrdinalIgnoreCase) AndAlso
                   Not String.IsNullOrWhiteSpace(szablonRest) AndAlso Not WmsCapabilities.JestAdresemLokalnym(szablonRest) Then
                    w.Szablony.Add(New SzablonKafla With {.Format = Atrybut(er, "format"), .Szablon = szablonRest})
                End If
            Next
            For Each ed In Dzieci(ew, "Dimension")
                w.Wymiary(Tekst(ed, "Identifier")) = Tekst(ed, "Default")
            Next
            u.Warstwy.Add(w)
        Next

        'adres GetTile w trybie KVP z sekcji OperationsMetadata
        Dim operacje = Dziecko(korzen, "OperationsMetadata")
        If operacje IsNot Nothing Then
            For Each op In Dzieci(operacje, "Operation")
                If Atrybut(op, "name") <> "GetTile" Then Continue For
                For Each eg In op.Descendants().Where(Function(x) x.Name.LocalName = "Get")
                    Dim kodowania = eg.Descendants().Where(Function(x) x.Name.LocalName = "Value").Select(Function(x) x.Value.Trim()).ToList()
                    If kodowania.Count = 0 OrElse kodowania.Any(Function(k) k.Equals("KVP", StringComparison.OrdinalIgnoreCase)) Then
                        Dim href = Atrybut(eg, "href")
                        If String.IsNullOrEmpty(href) OrElse WmsCapabilities.JestAdresemLokalnym(href) Then
                            u.AdresKvpZDokumentu = True
                            u.AdresKvp = If(adresCapabilities, "")
                            Continue For
                        End If
                        u.AdresKvpZDokumentu = False
                        u.AdresKvp = href
                        Exit For
                    End If
                Next
                If Not u.AdresKvpZDokumentu AndAlso u.AdresKvp <> "" Then Exit For
            Next
        End If
        'usługa bez szablonów REST lub z brakującym KVP - próba KVP pod adresem dokumentu
        If u.AdresKvp = "" AndAlso u.Warstwy.Any(Function(w) w.Szablony.Count = 0) Then
            u.AdresKvp = If(adresCapabilities, "")
            u.AdresKvpZDokumentu = True
        End If
        Return u
    End Function

End Class

''' <summary>Pomocnicze funkcje adresów usług WMTS w plikach warstw.</summary>
Public NotInheritable Class Wmts

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Czy adres z pliku warstw wskazuje usługę WMTS (zamiast WMS): parametr SERVICE=WMTS,
    ''' dokument WMTSCapabilities.xml albo segment ścieżki "/WMTS".
    ''' </summary>
    Public Shared Function CzyAdresWmts(adres As String) As Boolean
        If String.IsNullOrEmpty(adres) Then Return False
        Return Regex.IsMatch(adres, "[?&]service=wmts(&|$)", RegexOptions.IgnoreCase) OrElse
               adres.IndexOf("WMTSCapabilities", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               Regex.IsMatch(adres, "/wmts(/|\?|$)", RegexOptions.IgnoreCase)
    End Function

    ''' <summary>Adres dokumentu GetCapabilities: plik XML bez zmian, dla adresu KVP - uzupełnienie parametrów.</summary>
    Public Shared Function AdresCapabilities(adres As String) As String
        Dim a As String = adres.Trim()
        If Regex.IsMatch(a, "\.xml(\?|$)", RegexOptions.IgnoreCase) Then Return a
        a = AdresBazowy(a)
        Return a & "SERVICE=WMTS&REQUEST=GetCapabilities"
    End Function

    ''' <summary>Adres bez parametrów SERVICE, REQUEST i VERSION, zakończony znakiem "?" lub "&amp;" (do dopisania parametrów).</summary>
    Public Shared Function AdresBazowy(adres As String) As String
        Dim a As String = Regex.Replace(adres.Trim(), "(?<=[?&])(service|request|version)=[^&]*&?", "", RegexOptions.IgnoreCase)
        If a.IndexOf("?"c) < 0 Then Return a & "?"
        If a.EndsWith("?", StringComparison.Ordinal) OrElse a.EndsWith("&", StringComparison.Ordinal) Then Return a
        Return a & "&"
    End Function

    ''' <summary>Typ MIME kafli: zgodny z formatem segmentów, jeśli warstwa go udostępnia, inaczej pierwszy dostępny.</summary>
    Public Shared Function WybierzFormat(dostepne As IList(Of String), formatSegmentow As String) As String
        If dostepne Is Nothing OrElse dostepne.Count = 0 Then Return "image/png"
        Dim f As String = If(formatSegmentow, "").Trim().ToLowerInvariant()
        If f.StartsWith("image/", StringComparison.Ordinal) Then f = f.Substring(6).Trim()
        Dim szukany As String = If(f.StartsWith("png", StringComparison.Ordinal), "image/png", If(f = "jpeg" OrElse f = "jpg", "image/jpeg", "image/" & f))
        For Each d In dostepne
            If d.Equals(szukany, StringComparison.OrdinalIgnoreCase) Then Return d
        Next
        For Each d In dostepne
            If d.StartsWith(szukany, StringComparison.OrdinalIgnoreCase) Then Return d
        Next
        Return dostepne(0)
    End Function

End Class

''' <summary>
''' Plan pobierania jednej warstwy WMTS dla siatki segmentów: wybór zestawu macierzy (najlepiej w układzie segmentów -
''' bez przeliczania), wybór poziomu szczegółowości odpowiadającego rozmiarowi piksela segmentów, ustalenie kolejności
''' osi narożnika macierzy i budowa adresów kafli.
''' </summary>
Public Class PlanWmts

    ''' <summary>Dopuszczalny nadmiar rozmiaru piksela kafli względem piksela segmentów przy wyborze poziomu (10%).</summary>
    Public Const TolerancjaRozdzielczosci As Double = 1.1

    Public ReadOnly Property Warstwa As WarstwaWmts
    Public ReadOnly Property Zestaw As ZestawMacierzyWmts
    Public ReadOnly Property Macierz As MacierzKafliWmts
    Public ReadOnly Property UkladKafli As UkladKafliWmts
    Public ReadOnly Property UkladSegmentow As UkladWspolrzednych
    Public ReadOnly Property Format As String
    ''' <summary>Rozmiar piksela kafli w jednostkach układu kafli.</summary>
    Public ReadOnly Property Rozdzielczosc As Double
    ''' <summary>Lewy górny narożnik macierzy w układzie kafli.</summary>
    Public ReadOnly Property Naroznik As PunktXY
    ''' <summary>Narożnik podany w kolejności odwrotnej niż w definicji układu (serwer niezgodny ze standardem).</summary>
    Public ReadOnly Property OsieZamienione As Boolean
    ''' <summary>Liczba próbek na bok piksela segmentu (gdy kafle są wyraźnie dokładniejsze niż segmenty).</summary>
    Public ReadOnly Property Nadprobkowanie As Integer
    ''' <summary>Układ kafli zgodny z układem segmentów - bez przeliczania współrzędnych.</summary>
    Public ReadOnly Property BezPrzeliczania As Boolean

    Private ReadOnly _usluga As UslugaWmts
    Private ReadOnly _szablon As String = ""
    Private ReadOnly _szablonObiekt As SzablonKafla
    Private _limity As Integer()
    Private _powiazanie As PowiazanieZestawu

    ''' <param name="zasieg">Zasięg całej siatki segmentów.</param>
    ''' <param name="rozmiarPiksela">Rozmiar piksela segmentów w jednostkach układu segmentów.</param>
    ''' <param name="formatSegmentow">Format zapisu segmentów (jpeg, png...) - decyduje o preferowanym formacie kafli.</param>
    Public Sub New(usluga As UslugaWmts, identyfikatorWarstwy As String, uklad As UkladWspolrzednych, zasieg As Zasieg,
                   rozmiarPiksela As Double, formatSegmentow As String)
        _usluga = usluga
        _UkladSegmentow = uklad
        Warstwa = usluga.Warstwa(identyfikatorWarstwy)
        If Warstwa Is Nothing Then
            Dim lista As String = String.Join(", ", usluga.Warstwy.Select(Function(w) w.Identyfikator).Take(30))
            Throw New InvalidOperationException("usługa WMTS nie udostępnia warstwy """ & identyfikatorWarstwy & """ (dostępne: " & lista & ")")
        End If

        'kandydaci: zestawy w obsługiwanych układach - najpierw układ segmentów, potem Web Mercator, potem pozostałe
        Dim kandydaci = Warstwa.Powiazania.
            Select(Function(p) Tuple.Create(p, usluga.Zestaw(p.Zestaw))).
            Where(Function(t) t.Item2 IsNot Nothing AndAlso t.Item2.Uklad IsNot Nothing AndAlso t.Item2.Macierze.Count > 0).
            OrderBy(Function(t) If(t.Item2.Uklad.Epsg = uklad.Epsg, 0, If(t.Item2.Uklad.JestWebMercator, 1, 2))).ToList()
        If kandydaci.Count = 0 Then
            Dim uklady As String = String.Join(", ", Warstwa.Powiazania.Select(Function(p) usluga.Zestaw(p.Zestaw)).
                                               Where(Function(z) z IsNot Nothing).Select(Function(z) z.Crs).Distinct())
            Throw New InvalidOperationException("warstwa WMTS """ & identyfikatorWarstwy & """ nie ma kafli w układzie obsługiwanym przez program (" & uklady & ")")
        End If

        Dim srodekSegmentow As PunktXY = zasieg.Srodek
        For Each k In kandydaci
            Dim uk = k.Item2.Uklad
            Dim przelicz As Func(Of PunktXY, PunktXY) = Przeliczenie(uklad, uk)
            Dim srodek = przelicz(srodekSegmentow)
            Dim najgrubsza = k.Item2.Macierze.OrderByDescending(Function(m) m.MianownikSkali).First()

            'kolejność osi narożnika: wg definicji układu, a gdy obszar nie mieści się w macierzy - odwrotna
            Dim najpierwPolnoc As Boolean = uk.NajpierwPolnoc
            If Not WMacierzy(najgrubsza, uk, najpierwPolnoc, srodek) Then
                If WMacierzy(najgrubsza, uk, Not najpierwPolnoc, srodek) Then
                    najpierwPolnoc = Not najpierwPolnoc
                Else
                    Continue For
                End If
            End If

            'potrzebny rozmiar piksela w układzie kafli: przesunięcie o piksel segmentu na wschód i na północ
            Dim pe = przelicz(New PunktXY(srodekSegmentow.X, srodekSegmentow.Y + rozmiarPiksela))
            Dim pn = przelicz(New PunktXY(srodekSegmentow.X + rozmiarPiksela, srodekSegmentow.Y))
            Dim de As Double = Math.Sqrt((pe.X - srodek.X) ^ 2 + (pe.Y - srodek.Y) ^ 2)
            Dim dn As Double = Math.Sqrt((pn.X - srodek.X) ^ 2 + (pn.Y - srodek.Y) ^ 2)
            Dim potrzebny As Double = Math.Min(de, dn)

            'poziom: najmniej szczegółowy spośród wystarczająco dokładnych (dostępnych dla warstwy); brak takiego - najdokładniejszy
            Dim powiazanie = k.Item1
            Dim dostepne = k.Item2.Macierze.Where(Function(m) powiazanie.Limity.Count = 0 OrElse powiazanie.Limity.ContainsKey(m.Identyfikator)).
                           OrderByDescending(Function(m) m.MianownikSkali).ToList()
            If dostepne.Count = 0 Then Continue For
            Dim wybrana As MacierzKafliWmts = Nothing
            For Each m In dostepne
                If m.Rozdzielczosc(uk.MetrowNaJednostke) <= potrzebny * TolerancjaRozdzielczosci Then
                    wybrana = m
                    Exit For
                End If
            Next
            If wybrana Is Nothing Then wybrana = dostepne.Last()

            _Zestaw = k.Item2
            _Macierz = wybrana
            _UkladKafli = uk
            _Rozdzielczosc = wybrana.Rozdzielczosc(uk.MetrowNaJednostke)
            _Naroznik = wybrana.LewyGorny(najpierwPolnoc)
            _OsieZamienione = najpierwPolnoc <> uk.NajpierwPolnoc
            _BezPrzeliczania = uk.Uklad IsNot Nothing AndAlso uk.Uklad.Epsg = uklad.Epsg
            _Nadprobkowanie = Math.Max(1, Math.Min(4, CInt(Math.Ceiling(Math.Max(de, dn) / _Rozdzielczosc - 0.01))))
            If Not powiazanie.Limity.TryGetValue(wybrana.Identyfikator, _limity) Then _limity = Nothing
            _powiazanie = powiazanie
            Exit For
        Next
        If _Zestaw Is Nothing Then
            Throw New InvalidOperationException("obszar segmentów leży poza zasięgiem kafli warstwy WMTS """ & identyfikatorWarstwy & """")
        End If

        'Zapasowy adres dokumentu jest tylko dla warstw bez szablonu REST.
        If (usluga.AdresKvp <> "" AndAlso Not usluga.AdresKvpZDokumentu) OrElse Warstwa.Szablony.Count = 0 Then
            Format = Wmts.WybierzFormat(Warstwa.Formaty, formatSegmentow)
        Else
            Format = Wmts.WybierzFormat(Warstwa.Szablony.Select(Function(s) s.Format).ToList(), formatSegmentow)
            _szablonObiekt = Warstwa.Szablony.First(Function(s) String.Equals(s.Format, Format, StringComparison.OrdinalIgnoreCase))
            _szablon = _szablonObiekt.Szablon
        End If
    End Sub

    ''' <summary>Przeliczenie z układu segmentów do układu kafli.</summary>
    Private Shared Function Przeliczenie(z As UkladWspolrzednych, doUkladu As UkladKafliWmts) As Func(Of PunktXY, PunktXY)
        If doUkladu.Uklad IsNot Nothing AndAlso doUkladu.Uklad.Epsg = z.Epsg Then Return Function(p) p
        Return Function(p) doUkladu.ZWgs84(z.DoWgs84(p))
    End Function

    Private Shared Function WMacierzy(m As MacierzKafliWmts, uk As UkladKafliWmts, najpierwPolnoc As Boolean, p As PunktXY) As Boolean
        Dim n = m.LewyGorny(najpierwPolnoc)
        Dim res = m.Rozdzielczosc(uk.MetrowNaJednostke)
        Dim kol As Double = (p.Y - n.Y) / res / m.SzerokoscKafla
        Dim wie As Double = (n.X - p.X) / res / m.WysokoscKafla
        Return kol >= 0 AndAlso wie >= 0 AndAlso kol <= m.LiczbaKolumn AndAlso wie <= m.LiczbaWierszy
    End Function

    ''' <summary>Punkt układu segmentów w układzie kafli.</summary>
    Public Function DoUkladuKafli(p As PunktXY) As PunktXY
        If BezPrzeliczania Then Return p
        Return UkladKafli.ZWgs84(UkladSegmentow.DoWgs84(p))
    End Function

    ''' <summary>Położenie punktu (w układzie kafli) w pikselach całej macierzy: (0, 0) - lewy górny narożnik macierzy.</summary>
    Public Sub PikselMacierzy(p As PunktXY, ByRef kolumna As Double, ByRef wiersz As Double)
        kolumna = (p.Y - Naroznik.Y) / Rozdzielczosc
        wiersz = (Naroznik.X - p.X) / Rozdzielczosc
    End Sub

    ''' <summary>Czy kafel istnieje w macierzy (i w zakresie ograniczeń warstwy).</summary>
    Public Function KafelDostepny(wiersz As Integer, kolumna As Integer) As Boolean
        If wiersz < 0 OrElse kolumna < 0 OrElse wiersz >= Macierz.LiczbaWierszy OrElse kolumna >= Macierz.LiczbaKolumn Then Return False
        If _limity Is Nothing Then Return True
        Return wiersz >= _limity(0) AndAlso wiersz <= _limity(1) AndAlso kolumna >= _limity(2) AndAlso kolumna <= _limity(3)
    End Function

    ''' <summary>Adres kafla (KVP GetTile albo szablon REST / XYZ / TMS).</summary>
    Public Function AdresKafla(wiersz As Integer, kolumna As Integer) As String
        Return ZbudujAdresKafla(Macierz, wiersz, kolumna, rozwinSubdomeny:=True)
    End Function

    ''' <summary>
    ''' Kafel poziomu mniej szczegółowego o <paramref name="poziomyWyzej"/>, który obejmuje kafel (wiersz, kolumna).
    ''' Służy do zastąpienia kafla brakującego na serwerze (HTTP 404) powiększonym fragmentem kafla nadrzędnego.
    ''' Nothing - zestaw nie ma takiego poziomu (o skali dokładnie 2^n razy mniejszej i tym samym narożniku) albo kafel leży poza limitami warstwy.
    ''' </summary>
    Public Function KafelNadrzedny(wiersz As Integer, kolumna As Integer, poziomyWyzej As Integer) As KafelNadrzednyWmts
        If poziomyWyzej < 1 OrElse poziomyWyzej > 10 OrElse wiersz < 0 OrElse kolumna < 0 Then Return Nothing
        Dim mnoznik As Integer = 1 << poziomyWyzej
        Dim cel = Zestaw.Macierze.FirstOrDefault(
            Function(m) m.SzerokoscKafla = Macierz.SzerokoscKafla AndAlso m.WysokoscKafla = Macierz.WysokoscKafla AndAlso
                        Math.Abs(m.MianownikSkali / (Macierz.MianownikSkali * mnoznik) - 1.0) < 0.001 AndAlso
                        Math.Abs(m.NarozA - Macierz.NarozA) < 0.001 AndAlso Math.Abs(m.NarozB - Macierz.NarozB) < 0.001)
        If cel Is Nothing Then Return Nothing
        Dim w As Integer = wiersz \ mnoznik
        Dim k As Integer = kolumna \ mnoznik
        If w >= cel.LiczbaWierszy OrElse k >= cel.LiczbaKolumn Then Return Nothing
        If _powiazanie IsNot Nothing AndAlso _powiazanie.Limity.Count > 0 Then
            Dim lim As Integer() = Nothing
            If Not _powiazanie.Limity.TryGetValue(cel.Identyfikator, lim) Then Return Nothing
            If w < lim(0) OrElse w > lim(1) OrElse k < lim(2) OrElse k > lim(3) Then Return Nothing
        End If
        Return New KafelNadrzednyWmts With {
            .Adres = ZbudujAdresKafla(cel, w, k, rozwinSubdomeny:=True),
            .Klucz = ZbudujAdresKafla(cel, w, k, rozwinSubdomeny:=False),
            .Poziomy = poziomyWyzej,
            .CzescWiersz = wiersz Mod mnoznik,
            .CzescKolumna = kolumna Mod mnoznik}
    End Function

    ''' <summary>
    ''' Kanoniczny klucz kafla do pamięci podręcznej (bez podstawiania losowanej/rotowanej subdomeny {s},
    ''' dzięki czemu zmiana listy subdomen nie unieważnia zapisanych kafli).
    ''' </summary>
    Public Function KluczKafla(wiersz As Integer, kolumna As Integer) As String
        Return ZbudujAdresKafla(Macierz, wiersz, kolumna, rozwinSubdomeny:=False)
    End Function

    Private Function ZbudujAdresKafla(mc As MacierzKafliWmts, wiersz As Integer, kolumna As Integer, rozwinSubdomeny As Boolean) As String
        Dim wierszSzablonu As Integer = If(_szablonObiekt IsNot Nothing AndAlso _szablonObiekt.OdwroconeY AndAlso mc.LiczbaWierszy > 0,
                                           mc.LiczbaWierszy - 1 - wiersz,
                                           wiersz)
        Dim w As String = wierszSzablonu.ToString(CultureInfo.InvariantCulture)
        Dim k As String = kolumna.ToString(CultureInfo.InvariantCulture)
        If _szablon <> "" Then
            Dim a As String = _szablon
            a = Zamien(a, "TileMatrixSet", Zestaw.Identyfikator)
            a = Zamien(a, "TileMatrix", mc.Identyfikator)
            a = Zamien(a, "TileRow", w)
            a = Zamien(a, "TileCol", k)
            If a.IndexOf("{QuadKey}", StringComparison.OrdinalIgnoreCase) >= 0 Then
                'Bing: klucz liczony z numeru poziomu i wiersza od północy (bez odwracania osi TMS)
                Dim poziom As Integer = CInt(Math.Round(Math.Log(Math.Max(1, mc.LiczbaKolumn), 2)))
                a = Zamien(a, "QuadKey", KafleXyz.QuadKey(poziom, kolumna, wiersz))
            End If
            If a.IndexOf("{-y}", StringComparison.OrdinalIgnoreCase) >= 0 AndAlso mc.LiczbaWierszy > 0 Then
                Dim wTms As String = (mc.LiczbaWierszy - 1 - wiersz).ToString(CultureInfo.InvariantCulture)
                a = Zamien(a, "-y", wTms)
            End If
            a = Zamien(a, "Style", Warstwa.Styl)
            For Each wym In Warstwa.Wymiary
                a = Zamien(a, wym.Key, wym.Value)
            Next
            If rozwinSubdomeny AndAlso _szablonObiekt IsNot Nothing AndAlso _szablonObiekt.Subdomeny.Count > 0 Then
                Dim idx As Integer = CInt(Math.Abs(CLng(wiersz) + CLng(kolumna)) Mod _szablonObiekt.Subdomeny.Count)
                a = Zamien(a, "s", _szablonObiekt.Subdomeny(idx))
            End If
            Return a
        End If
        Return Wmts.AdresBazowy(_usluga.AdresKvp) & "SERVICE=WMTS&REQUEST=GetTile&VERSION=1.0.0" &
               "&LAYER=" & Uri.EscapeDataString(Warstwa.Identyfikator) & "&STYLE=" & Uri.EscapeDataString(Warstwa.Styl) &
               "&FORMAT=" & Uri.EscapeDataString(Format) & "&TILEMATRIXSET=" & Uri.EscapeDataString(Zestaw.Identyfikator) &
               "&TILEMATRIX=" & Uri.EscapeDataString(mc.Identyfikator) & "&TILEROW=" & w & "&TILECOL=" & k
    End Function

    Private Shared Function Zamien(tekst As String, nazwa As String, wartosc As String) As String
        Return tekst.Replace("{" & nazwa & "}", If(wartosc, ""), StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>Opis planu do komunikatów i plików z wykazem segmentów.</summary>
    Public ReadOnly Property Opis As String
        Get
            Return Warstwa.TypUslugiOpis & " " & Warstwa.Identyfikator & ", zestaw " & Zestaw.Identyfikator & ", poziom " & Macierz.Identyfikator &
                   ", piksel " & Rozdzielczosc.ToString("0.######", CultureInfo.InvariantCulture) & If(UkladKafli.Geograficzny, "°", " m") &
                   If(BezPrzeliczania, "", ", przeliczane z " & Zestaw.Crs)
        End Get
    End Property

End Class

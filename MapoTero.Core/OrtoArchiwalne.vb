'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.
'
'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.
'
'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports System.Net
Imports System.Net.Http
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Xml.Linq

''' <summary>Pojedynczy arkusz historycznej ortofotomapy odczytany ze skorowidza WFS GUGiK.</summary>
Public Class ArkuszOrtoArchiwalnej
    Public Property Godlo As String = ""
    Public Property Rok As Integer
    Public Property DataAktualnosci As String = ""
    Public Property PikselMetry As Double
    Public Property Kolor As String = ""
    Public Property ZrodloDanych As String = ""
    Public Property UkladXy As String = ""
    Public Property CzyWypelniony As Boolean = True
    Public Property UrlDoPobrania As String = ""
    Public Property WielkoscPlikuMb As Double
    Public Property Zasieg1992 As Zasieg
    ''' <summary>Zewnętrzny obrys arkusza w układzie PL-1992 (X - północ, Y - wschód).</summary>
    Public ReadOnly Property Obrys1992 As New List(Of PunktXY)()
    ''' <summary>Wszystkie obrysy wieloczęściowego arkusza w układzie PL-1992 (gdy geometria ma więcej niż jedną część).</summary>
    Public ReadOnly Property DodatkoweObrysy1992 As New List(Of List(Of PunktXY))()
    Friend ReadOnly Property OtworyWedlugObrysu As New Dictionary(Of List(Of PunktXY), List(Of List(Of PunktXY)))()
End Class

''' <summary>
''' Zgrupowany wariant nalotu ortofotomapy (rok, rozmiar piksela, barwa) wyznaczony dla badanego obszaru.
''' </summary>
Public Class WariantOrtoArchiwalnej
    Public Property Rok As Integer
    Public Property PikselMetry As Double
    Public Property Kolor As String = ""
    Public Property ZrodloDanych As String = ""
    Public Property DataAktualnosci As String = ""
    Public Property PokrycieProcent As Integer
    Public Property ObslugiwaneWms As Boolean
    Public Property WysokaRozdzielczoscWms As Boolean
    Public Property ParametrTime As String = ""
    Public ReadOnly Property Arkusze As New List(Of ArkuszOrtoArchiwalnej)()

    Public ReadOnly Property LiczbaArkuszy As Integer
        Get
            Return Arkusze.Count
        End Get
    End Property

    Public ReadOnly Property SumaRozmiaruMb As Double
        Get
            Return Arkusze.Sum(Function(a) Math.Max(0.0, a.WielkoscPlikuMb))
        End Get
    End Property

    Public ReadOnly Property OpisPiksela As String
        Get
            Return OrtoArchiwalne.FormatujPiksel(PikselMetry)
        End Get
    End Property

    Public ReadOnly Property OpisDostepnosci As String
        Get
            If ObslugiwaneWms Then
                Return If(WysokaRozdzielczoscWms, "WMS (wys. rozdz.)", "WMS (standard)")
            End If
            If String.Equals(Kolor, "CIR", StringComparison.OrdinalIgnoreCase) Then
                Return "Tylko GeoTIFF (CIR)"
            End If
            Return "Tylko GeoTIFF (sprzed 1995)"
        End Get
    End Property

    Public ReadOnly Property NazwaWyswietlana As String
        Get
            Return OrtoArchiwalne.ZbudujNazweWyswietlana(Rok, PikselMetry, WysokaRozdzielczoscWms, Kolor)
        End Get
    End Property
End Class

''' <summary>Wynik badania dostępnych historycznych ortofotomap dla zadanego obszaru.</summary>
Public Class WynikBadaniaOrtoArchiwalnych
    Public ReadOnly Property Warianty As New List(Of WariantOrtoArchiwalnej)()
    Public Property BadanyZasieg1992 As Zasieg
    Public Property CzyPrzycietyObszar As Boolean
    Public ReadOnly Property Ostrzezenia As New List(Of String)()
End Class

''' <summary>Sposób doboru skali podglądu wycinka w oknie historycznych ortofotomap.</summary>
Public Enum TrybZakresuPodgladu
    CalyObszar = 0
    Metry300 = 1
    Metry150 = 2
    Metry75 = 3
    Natywny = 4
End Enum

''' <summary>
''' Logika wykrywania, parsowania i dopasowania historycznych ortofotomap Geoportalu (GUGiK):
''' odpytywanie wektorowego skorowidza WFS o dostępne roczniki i budowanie zapytań do usług WMS-T.
''' </summary>
Public NotInheritable Class OrtoArchiwalne

    Public Const UrlWfsSkorowidze As String = "https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WFS/Skorowidze"
    Public Const UrlWmsStandardTime As String = "https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WMS/StandardResolutionTime"
    Public Const UrlWmsHighTime As String = "https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WMS/HighResolutionTime"
    Public Const WarstwaStandardTime As String = "Raster"
    Public Const WarstwaHighTime As String = "Image"
    Public Const MinRokWmsStandard As Integer = 1995
    Public Const MinRokWmsHigh As Integer = 2012
    Public Const MaksBokBadaniaMetry As Double = 20000.0
    Public Const MaksBokWidokuBezZaznaczeniaMetry As Double = 3000.0
    Public Const DomyslnyMaksSegmentTime As Integer = 1024

    Private Const LiczbaProbekPokrycia As Integer = 20

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Ogranicza obszar badania do najwyżej 20 × 20 km wokół środka, aby jedno zapytanie WFS nie zwracało
    ''' tysięcy arkuszy dla połowy województwa.
    ''' </summary>
    Public Shared Function OgraniczZasiegDoBadania(zasieg1992 As Zasieg) As (Zasieg As Zasieg, CzyPrzyciety As Boolean)
        Return OgraniczZasiegDoMaksBoku(zasieg1992, MaksBokBadaniaMetry)
    End Function

    ''' <summary>
    ''' Ogranicza widok mapy (gdy użytkownik nie zaznaczył siatki) do najwyżej 3 × 3 km wokół środka,
    ''' aby otwarcie narzędzia na oddalonej mapie nie pobierało arkuszy dla dużego obszaru.
    ''' </summary>
    Public Shared Function OgraniczZasiegWidokuBezZaznaczenia(zasieg1992 As Zasieg) As (Zasieg As Zasieg, CzyPrzyciety As Boolean)
        Return OgraniczZasiegDoMaksBoku(zasieg1992, MaksBokWidokuBezZaznaczeniaMetry)
    End Function

    Private Shared Function OgraniczZasiegDoMaksBoku(zasieg1992 As Zasieg, maksBokMetry As Double) As (Zasieg As Zasieg, CzyPrzyciety As Boolean)
        If Not zasieg1992.Poprawny Then Return (zasieg1992, False)
        If zasieg1992.Szerokosc <= maksBokMetry AndAlso zasieg1992.Wysokosc <= maksBokMetry Then
            Return (zasieg1992, False)
        End If
        Dim srodek = zasieg1992.Srodek
        Dim polX = Math.Min(zasieg1992.Wysokosc, maksBokMetry) / 2.0
        Dim polY = Math.Min(zasieg1992.Szerokosc, maksBokMetry) / 2.0
        Return (New Zasieg(srodek.X - polX, srodek.Y - polY, srodek.X + polX, srodek.Y + polY), True)
    End Function

    ''' <summary>Dobiera początkowy tryb zakresu podglądu: cały obszar dla małych wycinków (&lt;= 500 m), inaczej ~150 m.</summary>
    Public Shared Function DomyslnyTrybPodgladu(badanyZasieg1992 As Zasieg) As TrybZakresuPodgladu
        If badanyZasieg1992.Poprawny AndAlso Math.Max(badanyZasieg1992.Szerokosc, badanyZasieg1992.Wysokosc) <= 500.0 Then
            Return TrybZakresuPodgladu.CalyObszar
        End If
        Return TrybZakresuPodgladu.Metry150
    End Function

    ''' <summary>
    ''' Wylicza rozmiar piksela próbki podglądu [m/px] dla zadanego trybu zakresu.
    ''' Stałe skale (~300 m, ~150 m, ~75 m, Cały obszar) nie zmieniają się przy przełączaniu roczników,
    ''' dzięki czemu bufor podglądu jest zachowany między latami.
    ''' </summary>
    Public Shared Function ObliczPikselPodgladu(tryb As TrybZakresuPodgladu, badanyZasieg1992 As Zasieg,
                                                pikselWariantu As Double, bokPx As Integer) As Double
        Dim bok = Math.Max(1, bokPx)
        Select Case tryb
            Case TrybZakresuPodgladu.CalyObszar
                If badanyZasieg1992.Poprawny Then
                    Return Math.Round(Math.Max(0.1, Math.Max(badanyZasieg1992.Szerokosc, badanyZasieg1992.Wysokosc) * 1.05 / bok), 4)
                End If
                Return 150.0 / bok
            Case TrybZakresuPodgladu.Metry300
                Return 300.0 / bok
            Case TrybZakresuPodgladu.Metry150
                Return 150.0 / bok
            Case TrybZakresuPodgladu.Metry75
                Return 75.0 / bok
            Case TrybZakresuPodgladu.Natywny
                Return If(pikselWariantu > 0, pikselWariantu, 0.25)
            Case Else
                Return 150.0 / bok
        End Select
    End Function

    ''' <summary>Przesuwa środek próbki podglądu po przeciągnięciu obrazu myszą o (dxPx, dyPx) przy zadanym zoomie lupy.</summary>
    Public Shared Function PrzesunPunktPodgladu(srodek As PunktXY, dxPx As Integer, dyPx As Integer,
                                                pikselMetry As Double, zoom As Double) As PunktXY
        Dim effPiksel = Math.Max(0.001, pikselMetry) / Math.Max(0.001, zoom)
        Return New PunktXY(srodek.X + dyPx * effPiksel, srodek.Y - dxPx * effPiksel)
    End Function

    ''' <summary>
    ''' Odczytuje listę warstw rocznikowych (SkorowidzOrtofomapy*) z dokumentu GetCapabilities usługi WFS
    ''' i sortuje je malejąco według roku.
    ''' </summary>
    Public Shared Function ParsujWarstwyCapabilities(xml As String) As List(Of String)
        Dim wynik As New List(Of String)()
        If String.IsNullOrWhiteSpace(xml) Then Return wynik
        Dim doc = XDocument.Parse(xml)
        Dim widziane As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each el In doc.Descendants()
            If Not String.Equals(el.Name.LocalName, "Name", StringComparison.OrdinalIgnoreCase) Then Continue For
            Dim nazwa = If(el.Value, "").Trim()
            If nazwa.IndexOf("SkorowidzOrtofomapy", StringComparison.OrdinalIgnoreCase) < 0 Then Continue For
            If widziane.Add(nazwa) Then wynik.Add(nazwa)
        Next
        Return wynik.OrderByDescending(Function(n) RokZNazwy(n)).ThenBy(Function(n) n, StringComparer.OrdinalIgnoreCase).ToList()
    End Function

    Private Shared Function RokZNazwy(nazwa As String) As Integer
        Dim m = Regex.Match(If(nazwa, ""), "(\d{4})$")
        Dim r As Integer
        If m.Success AndAlso Integer.TryParse(m.Groups(1).Value, NumberStyles.Integer, CultureInfo.InvariantCulture, r) Then
            Return r
        End If
        Return 0
    End Function

    ''' <summary>
    ''' Buduje zapytanie WFS 2.0.0 GetFeature dla podanych warstw skorowidza i zasięgu w EPSG:2180.
    ''' W EPSG:2180 kolejność współrzędnych BBOX to północ, wschód (XDol, YLewy, XGora, YPrawy).
    ''' </summary>
    Public Shared Function BudujZapytanieWfs(warstwy As IEnumerable(Of String), zasieg1992 As Zasieg,
                                             Optional adresBazowy As String = UrlWfsSkorowidze) As String
        Dim lista = If(warstwy, Enumerable.Empty(Of String)()).Where(Function(w) Not String.IsNullOrWhiteSpace(w)).Select(Function(w) w.Trim()).ToList()
        If lista.Count = 0 Then Throw New ArgumentException("Brak warstw skorowidza do zapytania WFS.", NameOf(warstwy))
        If Not zasieg1992.Poprawny Then Throw New ArgumentException("Zasięg badania WFS musi być poprawny.", NameOf(zasieg1992))

        Dim baza = If(String.IsNullOrWhiteSpace(adresBazowy), UrlWfsSkorowidze, adresBazowy.Trim()).TrimEnd("?"c, "&"c)
        Dim ci = CultureInfo.InvariantCulture
        Dim bbox = String.Format(ci, "{0:0.###},{1:0.###},{2:0.###},{3:0.###},urn:ogc:def:crs:EPSG::2180",
                                 zasieg1992.XDol, zasieg1992.YLewy, zasieg1992.XGora, zasieg1992.YPrawy)
        Return baza & "?SERVICE=WFS&VERSION=2.0.0&REQUEST=GetFeature&TYPENAMES=" &
               String.Join(",", lista.Select(AddressOf Uri.EscapeDataString)) & "&BBOX=" & bbox
    End Function

    ''' <summary>
    ''' Parsuje odpowiedź GML/WFS 2.0.0 ze skorowidza GUGiK (w tym zagnieżdżone elementy FeatureCollection
    ''' zwracane przez MapServer przy zapytaniu o wiele warstw naraz).
    ''' </summary>
    Public Shared Function ParsujOdpowiedzWfs(xml As String) As List(Of ArkuszOrtoArchiwalnej)
        If String.IsNullOrWhiteSpace(xml) Then Throw New InvalidOperationException("Usługa WFS zwróciła pustą odpowiedź.")

        Dim doc = XDocument.Parse(xml)
        Dim korzen = doc.Root
        ' Serwer może przesłać raport błędu OWS ze statusem HTTP 200.
        If korzen.Name.LocalName = "ExceptionReport" OrElse korzen.Name.LocalName = "ServiceExceptionReport" Then
            Dim szczegoly = korzen.Descendants().FirstOrDefault(Function(e) e.Name.LocalName = "ExceptionText" OrElse e.Name.LocalName = "ServiceException")?.Value.Trim()
            Throw New InvalidOperationException(If(String.IsNullOrEmpty(szczegoly), "Usługa WFS zwróciła raport błędu.", szczegoly))
        End If
        If korzen.Name.LocalName <> "FeatureCollection" Then
            Throw New InvalidOperationException("Usługa WFS zwróciła dokument w nieoczekiwanym formacie.")
        End If

        Dim wynik As New List(Of ArkuszOrtoArchiwalnej)()
        For Each el In doc.Descendants()
            Dim lokalnaNazwa = el.Name.LocalName
            If Not lokalnaNazwa.StartsWith("SkorowidzOrtofomapy", StringComparison.OrdinalIgnoreCase) Then Continue For

            Dim ark As New ArkuszOrtoArchiwalnej With {
                .Godlo = PobierzPole(el, "godlo"),
                .DataAktualnosci = NormalizujDate(PobierzPole(el, "akt_data")),
                .PikselMetry = ParsujLiczbe(PobierzPole(el, "piksel")),
                .Kolor = NormalizujKolor(PobierzPole(el, "kolor")),
                .ZrodloDanych = PobierzPole(el, "zrodlo_danych"),
                .UkladXy = PobierzPole(el, "uklad_xy"),
                .UrlDoPobrania = PobierzPole(el, "url_do_pobrania"),
                .WielkoscPlikuMb = ParsujLiczbe(PobierzPole(el, "wlk_pliku_mb"))
            }

            Dim rokTxt = PobierzPole(el, "akt_rok")
            Dim rok As Integer
            If Not Integer.TryParse(rokTxt, NumberStyles.Integer, CultureInfo.InvariantCulture, rok) OrElse rok <= 0 Then
                rok = RokZNazwy(lokalnaNazwa)
            End If
            ark.Rok = rok

            Dim wypelnionyTxt = PobierzPole(el, "czy_ark_wypelniony")
            If Not String.IsNullOrEmpty(wypelnionyTxt) Then
                ark.CzyWypelniony = Not wypelnionyTxt.Equals("NIE", StringComparison.OrdinalIgnoreCase) AndAlso
                                    Not wypelnionyTxt.Equals("FALSE", StringComparison.OrdinalIgnoreCase) AndAlso
                                    Not wypelnionyTxt.Equals("0", StringComparison.OrdinalIgnoreCase)
            End If

            OdczytajGeometrieWfs(el, ark)
            If ark.Rok > 0 AndAlso ark.Zasieg1992.Poprawny Then
                wynik.Add(ark)
            End If
        Next
        Return wynik
    End Function

    Public Shared Function CzyBezpiecznyUrlHttp(adres As String) As Boolean
        Dim uri As Uri = Nothing
        Return Uri.IsWellFormedUriString(adres, UriKind.Absolute) AndAlso
            Uri.TryCreate(adres, UriKind.Absolute, uri) AndAlso uri.Host.Length > 0 AndAlso
            (uri.Scheme = Uri.UriSchemeHttp OrElse uri.Scheme = Uri.UriSchemeHttps)
    End Function

    Private Shared Function PobierzPole(rodzic As XElement, nazwaPola As String) As String
        For Each c In rodzic.Elements()
            If String.Equals(c.Name.LocalName, nazwaPola, StringComparison.OrdinalIgnoreCase) Then
                Return If(c.Value, "").Trim()
            End If
        Next
        Return ""
    End Function

    Private Shared Function ParsujLiczbe(tekst As String) As Double
        If String.IsNullOrWhiteSpace(tekst) Then Return 0.0
        Dim v As Double
        If Double.TryParse(tekst.Trim().Replace(","c, "."c), NumberStyles.Float, CultureInfo.InvariantCulture, v) AndAlso
           Double.IsFinite(v) Then
            Return v
        End If
        Return 0.0
    End Function

    Private Shared Sub OdczytajGeometrieWfs(el As XElement, ark As ArkuszOrtoArchiwalnej)
        Dim posListy = el.Descendants().Where(Function(d) String.Equals(d.Name.LocalName, "posList", StringComparison.OrdinalIgnoreCase)).ToList()
        Dim obrysy As New Dictionary(Of XElement, List(Of PunktXY))()
        Dim otwory As New List(Of (Czesc As XElement, Punkty As List(Of PunktXY)))()
        Dim minX = Double.PositiveInfinity
        Dim minY = Double.PositiveInfinity
        Dim maxX = Double.NegativeInfinity
        Dim maxY = Double.NegativeInfinity

        For Each pl In posListy
            Dim punkty = ParsujParyWspolrzednych(pl.Value)
            If punkty.Count < 3 Then Continue For
            Dim czesc = pl.Ancestors().FirstOrDefault(Function(d) d.Name.LocalName = "Polygon" OrElse d.Name.LocalName = "PolygonPatch")
            If pl.Ancestors().Any(Function(d) d.Name.LocalName = "interior" OrElse d.Name.LocalName = "innerBoundaryIs") Then
                If czesc IsNot Nothing Then otwory.Add((czesc, punkty))
                Continue For
            End If
            If ark.Obrys1992.Count = 0 Then
                ark.Obrys1992.AddRange(punkty)
                punkty = ark.Obrys1992
            Else
                ark.DodatkoweObrysy1992.Add(punkty)
            End If
            If czesc IsNot Nothing Then obrysy.TryAdd(czesc, punkty)
            For Each p In punkty
                If p.X < minX Then minX = p.X
                If p.X > maxX Then maxX = p.X
                If p.Y < minY Then minY = p.Y
                If p.Y > maxY Then maxY = p.Y
            Next
        Next

        If ark.Obrys1992.Count >= 3 AndAlso maxX > minX AndAlso maxY > minY Then
            ark.Zasieg1992 = New Zasieg(minX, minY, maxX, maxY)
            For Each otwor In otwory
                Dim obrys As List(Of PunktXY) = Nothing
                If Not obrysy.TryGetValue(otwor.Czesc, obrys) Then Continue For
                Dim lista As List(Of List(Of PunktXY)) = Nothing
                If Not ark.OtworyWedlugObrysu.TryGetValue(obrys, lista) Then
                    lista = New List(Of List(Of PunktXY))()
                    ark.OtworyWedlugObrysu.Add(obrys, lista)
                End If
                lista.Add(otwor.Punkty)
            Next
            Exit Sub
        End If

        ' Fallback na obwiednię gml:Envelope (lowerCorner / upperCorner)
        Dim env = el.Descendants().FirstOrDefault(Function(d) String.Equals(d.Name.LocalName, "Envelope", StringComparison.OrdinalIgnoreCase))
        If env Is Nothing Then Exit Sub
        Dim lowTxt = PobierzPole(env, "lowerCorner")
        Dim upTxt = PobierzPole(env, "upperCorner")
        Dim low = ParsujParyWspolrzednych(lowTxt)
        Dim up = ParsujParyWspolrzednych(upTxt)
        If low.Count = 0 OrElse up.Count = 0 Then Exit Sub

        Dim z As New Zasieg(Math.Min(low(0).X, up(0).X), Math.Min(low(0).Y, up(0).Y),
                            Math.Max(low(0).X, up(0).X), Math.Max(low(0).Y, up(0).Y))
        If Not z.Poprawny Then Exit Sub
        ark.Zasieg1992 = z
        ark.Obrys1992.Clear()
        ark.DodatkoweObrysy1992.Clear()
        ark.Obrys1992.Add(New PunktXY(z.XDol, z.YLewy))
        ark.Obrys1992.Add(New PunktXY(z.XGora, z.YLewy))
        ark.Obrys1992.Add(New PunktXY(z.XGora, z.YPrawy))
        ark.Obrys1992.Add(New PunktXY(z.XDol, z.YPrawy))
        ark.Obrys1992.Add(New PunktXY(z.XDol, z.YLewy))
    End Sub

    Private Shared Function ParsujParyWspolrzednych(tekst As String) As List(Of PunktXY)
        Dim lista As New List(Of PunktXY)()
        If String.IsNullOrWhiteSpace(tekst) Then Return lista
        Dim czesci = tekst.Split(New Char() {" "c, ChrW(9), ChrW(10), ChrW(13)}, StringSplitOptions.RemoveEmptyEntries)
        Dim i As Integer = 0
        While i + 1 < czesci.Length
            Dim x = ParsujLiczbe(czesci(i))
            Dim y = ParsujLiczbe(czesci(i + 1))
            If x <> 0.0 OrElse y <> 0.0 Then
                lista.Add(New PunktXY(x, y))
            End If
            i += 2
        End While
        Return lista
    End Function

    ''' <summary>
    ''' Szacuje procent pokrycia badanego prostokąta <paramref name="zasieg1992"/> przez zbiór arkuszy
    ''' na regularnej siatce 20 × 20 próbek.
    ''' </summary>
    Public Shared Function ObliczPokrycieProcent(arkusze As IEnumerable(Of ArkuszOrtoArchiwalnej), zasieg1992 As Zasieg) As Integer
        If arkusze Is Nothing OrElse Not zasieg1992.Poprawny Then Return 0
        Dim kolidujace = arkusze.Where(Function(a) a IsNot Nothing AndAlso PrzecinaZasieg(a.Zasieg1992, zasieg1992)).ToList()
        If kolidujace.Count = 0 Then Return 0

        Dim trafienia As Integer = 0
        Dim razem As Integer = LiczbaProbekPokrycia * LiczbaProbekPokrycia
        For ix = 0 To LiczbaProbekPokrycia - 1
            Dim x = zasieg1992.XDol + ((ix + 0.5) / LiczbaProbekPokrycia) * zasieg1992.Wysokosc
            For iy = 0 To LiczbaProbekPokrycia - 1
                Dim y = zasieg1992.YLewy + ((iy + 0.5) / LiczbaProbekPokrycia) * zasieg1992.Szerokosc
                Dim p As New PunktXY(x, y)
                For Each a In kolidujace
                    If CzyPunktWArkuszu(p, a) Then
                        trafienia += 1
                        Exit For
                    End If
                Next
            Next
        Next

        If trafienia <= 0 Then Return 0
        If trafienia >= razem Then Return 100
        Return Math.Clamp(CInt(Math.Round(trafienia * 100.0 / razem)), 1, 99)
    End Function

    Private Shared Function PrzecinaZasieg(a As Zasieg, b As Zasieg) As Boolean
        If Not a.Poprawny OrElse Not b.Poprawny Then Return False
        Return Not (a.XGora < b.XDol OrElse a.XDol > b.XGora OrElse a.YPrawy < b.YLewy OrElse a.YLewy > b.YPrawy)
    End Function

    Private Shared Function CzyPunktWArkuszu(p As PunktXY, ark As ArkuszOrtoArchiwalnej) As Boolean
        If p.X < ark.Zasieg1992.XDol OrElse p.X > ark.Zasieg1992.XGora OrElse
           p.Y < ark.Zasieg1992.YLewy OrElse p.Y > ark.Zasieg1992.YPrawy Then
            Return False
        End If
        If ark.Obrys1992.Count < 3 Then Return True
        If CzyPunktWCzesciArkusza(p, ark, ark.Obrys1992) Then Return True
        For Each dodatkowy In ark.DodatkoweObrysy1992
            If dodatkowy.Count >= 3 AndAlso CzyPunktWCzesciArkusza(p, ark, dodatkowy) Then Return True
        Next
        Return False
    End Function

    Private Shared Function CzyPunktWCzesciArkusza(p As PunktXY, ark As ArkuszOrtoArchiwalnej, obrys As List(Of PunktXY)) As Boolean
        If Not CzyPunktWPierscieniu(p, obrys) Then Return False
        Dim otwory As List(Of List(Of PunktXY)) = Nothing
        Return Not ark.OtworyWedlugObrysu.TryGetValue(obrys, otwory) OrElse Not otwory.Any(Function(o) CzyPunktWPierscieniu(p, o))
    End Function

    Private Shared Function CzyPunktWPierscieniu(p As PunktXY, obrys As IList(Of PunktXY)) As Boolean
        Dim wewnatrz As Boolean = False
        Dim j As Integer = obrys.Count - 1
        For i = 0 To obrys.Count - 1
            Dim pi = obrys(i)
            Dim pj = obrys(j)
            If ((pi.Y > p.Y) <> (pj.Y > p.Y)) AndAlso
               (p.X < (pj.X - pi.X) * (p.Y - pi.Y) / (pj.Y - pi.Y) + pi.X) Then
                wewnatrz = Not wewnatrz
            End If
            j = i
        Next
        Return wewnatrz
    End Function

    ''' <summary>
    ''' Grupuje arkusze WFS w warianty (rok, rozdzielczość, barwa), oblicza pokrycie badanego obszaru
    ''' i określa odpowiednią usługę WMS-T (standardową lub wysokiej rozdzielczości).
    ''' </summary>
    Public Shared Function GrupujWarianty(arkusze As IEnumerable(Of ArkuszOrtoArchiwalnej), zasieg1992 As Zasieg) As List(Of WariantOrtoArchiwalnej)
        Dim wynik As New List(Of WariantOrtoArchiwalnej)()
        If arkusze Is Nothing OrElse Not zasieg1992.Poprawny Then Return wynik

        Dim grupy = arkusze.Where(Function(a) a IsNot Nothing AndAlso a.Rok > 0 AndAlso PrzecinaZasieg(a.Zasieg1992, zasieg1992)).
            GroupBy(Function(a) (Rok:=a.Rok, Piksel:=Math.Round(Math.Max(0.0, a.PikselMetry), 3), Kolor:=NormalizujKolor(a.Kolor)))

        For Each g In grupy
            Dim listaArkuszy = g.ToList()
            Dim pokrycie = ObliczPokrycieProcent(listaArkuszy, zasieg1992)
            If pokrycie <= 0 Then Continue For

            Dim rok = g.Key.Rok
            Dim piksel = g.Key.Piksel
            Dim kolor = g.Key.Kolor
            Dim jestCir = String.Equals(kolor, "CIR", StringComparison.OrdinalIgnoreCase)

            Dim obslugaWms As Boolean = False
            Dim wysokaRozdz As Boolean = False
            If Not jestCir AndAlso piksel > 0 AndAlso piksel <= 0.12 AndAlso rok >= MinRokWmsHigh Then
                obslugaWms = True
                wysokaRozdz = True
            ElseIf Not jestCir AndAlso rok >= MinRokWmsStandard Then
                obslugaWms = True
                wysokaRozdz = False
            End If

            Dim zrodlo = String.Join(", ", listaArkuszy.Select(Function(a) a.ZrodloDanych).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase))
            Dim daty = listaArkuszy.Select(Function(a) a.DataAktualnosci).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            Dim dataAktualnosci = If(daty.Count = 1, daty(0), "")

            Dim wariant As New WariantOrtoArchiwalnej With {
                .Rok = rok,
                .PikselMetry = piksel,
                .Kolor = kolor,
                .ZrodloDanych = zrodlo,
                .DataAktualnosci = dataAktualnosci,
                .PokrycieProcent = pokrycie,
                .ObslugiwaneWms = obslugaWms,
                .WysokaRozdzielczoscWms = wysokaRozdz,
                .ParametrTime = rok.ToString("0000", CultureInfo.InvariantCulture) & "-12-31"
            }
            wariant.Arkusze.AddRange(listaArkuszy.OrderBy(Function(a) a.Godlo, StringComparer.OrdinalIgnoreCase))
            wynik.Add(wariant)
        Next

        Return wynik.OrderByDescending(Function(v) v.Rok).
            ThenByDescending(Function(v) v.ObslugiwaneWms).
            ThenBy(Function(v) PriorytetKoloru(v.Kolor)).
            ThenBy(Function(v) If(v.PikselMetry > 0, v.PikselMetry, 999.0)).
            ToList()
    End Function

    Private Shared Function PriorytetKoloru(kolor As String) As Integer
        If String.Equals(kolor, "RGB", StringComparison.OrdinalIgnoreCase) Then Return 0
        If String.Equals(kolor, "B/W", StringComparison.OrdinalIgnoreCase) Then Return 1
        If String.Equals(kolor, "CIR", StringComparison.OrdinalIgnoreCase) Then Return 2
        Return 3
    End Function

    Public Shared Function NormalizujKolor(kolor As String) As String
        Dim k = If(kolor, "").Trim().ToUpperInvariant()
        Select Case k
            Case "", "RGB" : Return If(k = "", "RGB", "RGB")
            Case "CIR" : Return "CIR"
            Case "B/W", "BW", "CZ-B", "CZB", "PAN", "MONO", "GRAY", "GREY" : Return "B/W"
            Case Else : Return If(kolor, "").Trim()
        End Select
    End Function

    ''' <summary>Normalizuje datę do postaci dd.MM.yyyy (lub zwraca pusty tekst przy braku).</summary>
    Public Shared Function NormalizujDate(tekst As String) As String
        If String.IsNullOrWhiteSpace(tekst) Then Return ""
        Dim t = tekst.Trim()
        Dim dt As DateTime
        Dim formaty = {"dd.MM.yyyy", "yyyy-MM-dd", "yyyy-MM-ddTHH:mm:ssZ", "yyyy-MM-ddTHH:mm:ss.fffZ", "dd-MM-yyyy", "yyyy/MM/dd"}
        If DateTime.TryParseExact(t, formaty, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal Or DateTimeStyles.AdjustToUniversal, dt) Then
            Return dt.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
        End If
        If DateTime.TryParse(t, CultureInfo.GetCultureInfo("pl-PL"), DateTimeStyles.None, dt) Then
            Return dt.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
        End If
        Return t
    End Function

    ''' <summary>Odczytuje datę aktualności (kolumna aktualnosc) z odpowiedzi GetFeatureInfo text/plain WMS-T.</summary>
    Public Shared Function ParsujDateZGetFeatureInfo(tekst As String) As String
        If String.IsNullOrWhiteSpace(tekst) Then Return ""
        Dim linie = tekst.Split(New Char() {ChrW(10), ChrW(13)}, StringSplitOptions.RemoveEmptyEntries)
        For Each linia In linie
            Dim t = linia.Trim()
            If Not t.StartsWith("@", StringComparison.Ordinal) Then Continue For
            ' MapServer text/plain: "@Raster col1;col2;...;aktualnosc;... val1;val2;...;24.07.2020;..."
            Dim pierwszaSpacja = t.IndexOf(" "c)
            If pierwszaSpacja <= 0 Then Continue For
            Dim naglowki = t.Substring(pierwszaSpacja + 1).Trim()
            Dim granica = Regex.Match(naglowki, ";\s+(?=\S)")
            If Not granica.Success Then Continue For
            Dim kolumny = naglowki.Substring(0, granica.Index + 1).Split(";"c).Select(Function(s) s.Trim()).ToArray()
            Dim wartosci = naglowki.Substring(granica.Index + granica.Length).Split(";"c).Select(Function(s) s.Trim()).ToArray()
            For i = 0 To Math.Min(kolumny.Length, wartosci.Length) - 1
                If String.Equals(kolumny(i), "aktualnosc", StringComparison.OrdinalIgnoreCase) Then
                    Dim znormalizowana = NormalizujDate(wartosci(i))
                    If znormalizowana <> "" AndAlso Not znormalizowana.Equals("Null", StringComparison.OrdinalIgnoreCase) Then
                        Return znormalizowana
                    End If
                End If
            Next
        Next
        ' Awaryjnie: pierwsza data dd.MM.yyyy w tekście odpowiedzi
        Dim m = Regex.Match(tekst, "\b(\d{2}\.\d{2}\.\d{4})\b")
        If m.Success Then Return m.Groups(1).Value
        Return ""
    End Function

    ''' <summary>Formatuje rozmiar piksela (np. 0,25 m lub 5 cm -> zawsze w metrach dla spójności z programem).</summary>
    Public Shared Function FormatujPiksel(pikselMetry As Double) As String
        If pikselMetry <= 0 OrElse Not Double.IsFinite(pikselMetry) Then Return "—"
        Return pikselMetry.ToString("0.###", CultureInfo.GetCultureInfo("pl-PL")) & " m"
    End Function

    ''' <summary>Adres zapytania WMS-T z wbudowanym parametrem TIME (zgodny z Wms.ZapytanieGetMap).</summary>
    Public Shared Function BudujAdresWms(wariant As WariantOrtoArchiwalnej) As String
        If wariant Is Nothing Then Throw New ArgumentNullException(NameOf(wariant))
        If Not wariant.ObslugiwaneWms Then Throw New InvalidOperationException("Wybrany wariant nie jest dostępny w usłudze WMS-T.")
        Dim baza = If(wariant.WysokaRozdzielczoscWms, UrlWmsHighTime, UrlWmsStandardTime)
        Dim czas = If(String.IsNullOrWhiteSpace(wariant.ParametrTime),
                      wariant.Rok.ToString("0000", CultureInfo.InvariantCulture) & "-12-31",
                      wariant.ParametrTime.Trim())
        Return baza & "?request=GetMap&version=1.3.0&CRS=EPSG:2180&TIME=" & Uri.EscapeDataString(czas) & "&layers="
    End Function

    ''' <summary>Zwięzła nazwa zbioru zapisywana w sesji i wykorzystywana do odtworzenia zalecanego piksela po wczytaniu conf.txt.</summary>
    Public Shared Function KodZbioru(wariant As WariantOrtoArchiwalnej) As String
        If wariant Is Nothing Then Return ""
        Dim pref = If(wariant.WysokaRozdzielczoscWms, "Orto_Hist_HR_", "Orto_Hist_")
        Dim px = If(wariant.PikselMetry > 0, "_" & wariant.PikselMetry.ToString("0.###", CultureInfo.InvariantCulture) & "m", "")
        Return pref & wariant.Rok.ToString("0000", CultureInfo.InvariantCulture) & px
    End Function

    ''' <summary>Tworzy obiekt warstwy gotowy do dodania do zestawu warstw okna głównego.</summary>
    Public Shared Function UtworzWarstwe(wariant As WariantOrtoArchiwalnej) As WarstwaWybrana
        If wariant Is Nothing Then Throw New ArgumentNullException(NameOf(wariant))
        Dim piksel = If(wariant.PikselMetry > 0, wariant.PikselMetry, If(wariant.WysokaRozdzielczoscWms, 0.1, 0.25))
        Return New WarstwaWybrana With {
            .Nazwa = If(wariant.WysokaRozdzielczoscWms, WarstwaHighTime, WarstwaStandardTime),
            .Zbior = KodZbioru(wariant),
            .Adres = BudujAdresWms(wariant),
            .Krycie = ZestawWarstw.PelneKrycie,
            .ZalecanyPiksel = piksel,
            .TypZrodla = TypUslugiMapowej.Wms,
            .Nakladka = False,
            .IgnorujSsl = False,
            .TrybMieszania = TrybMieszania.Zwykly,
            .MaksRozmiarSegmentu = DomyslnyMaksSegmentTime
        }
    End Function

    ''' <summary>Czy adres warstwy wskazuje na usługę archiwalnych ortofotomap WMS-T Geoportalu z parametrem TIME.</summary>
    Public Shared Function CzyAdresArchiwalny(adres As String) As Boolean
        If String.IsNullOrWhiteSpace(adres) Then Return False
        Dim maUsluge = adres.IndexOf("/PZGIK/ORTO/WMS/StandardResolutionTime", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                       adres.IndexOf("/PZGIK/ORTO/WMS/HighResolutionTime", StringComparison.OrdinalIgnoreCase) >= 0
        Return maUsluge AndAlso Regex.IsMatch(adres, "[?&]TIME=\d{4}", RegexOptions.IgnoreCase)
    End Function

    ''' <summary>Czy adres dotyczy usługi wysokiej rozdzielczości (HighResolutionTime).</summary>
    Public Shared Function CzyAdresWysokiejRozdzielczosci(adres As String) As Boolean
        If String.IsNullOrWhiteSpace(adres) Then Return False
        Return adres.IndexOf("/PZGIK/ORTO/WMS/HighResolutionTime", StringComparison.OrdinalIgnoreCase) >= 0
    End Function

    ''' <summary>
    ''' Czy dana usługa WMS-T obsługuje wybrany układ współrzędnych sesji:
    ''' HighResolutionTime obsługuje wyłącznie EPSG:2180 (PL-1992) i EPSG:4326 (WGS84),
    ''' StandardResolutionTime dodatkowo PL-2000 (EPSG:2176..2179).
    ''' </summary>
    Public Shared Function ObslugujeUklad(adres As String, uklad As UkladWspolrzednych) As Boolean
        If uklad Is Nothing Then Return False
        If CzyAdresWysokiejRozdzielczosci(adres) Then
            Return uklad.Epsg = 2180 OrElse uklad.Epsg = 4326
        End If
        If CzyAdresArchiwalny(adres) Then
            Return uklad.Epsg = 2180 OrElse uklad.Epsg = 4326 OrElse (uklad.Epsg >= 2176 AndAlso uklad.Epsg <= 2179)
        End If
        Return True
    End Function

    ''' <summary>Czytelna nazwa warstwy archiwalnej na liście wybranych warstw i w komunikatach.</summary>
    Public Shared Function NazwaWyswietlana(adres As String, nazwa As String, zbior As String) As String
        Dim rok = WyciagnijRokZAdresu(adres)
        If rok <= 0 Then Return nazwa
        Dim piksel = WyciagnijPikselZeZbioru(zbior)
        Dim hr = CzyAdresWysokiejRozdzielczosci(adres)
        Return ZbudujNazweWyswietlana(rok, piksel, hr, "")
    End Function

    Public Shared Function ZbudujNazweWyswietlana(rok As Integer, pikselMetry As Double, wysokaRozdz As Boolean, kolor As String) As String
        Dim szczegoly As New List(Of String)()
        If pikselMetry > 0 Then
            szczegoly.Add(FormatujPiksel(pikselMetry))
        ElseIf wysokaRozdz Then
            szczegoly.Add("wys. rozdz.")
        End If
        If String.Equals(kolor, "CIR", StringComparison.OrdinalIgnoreCase) OrElse
           String.Equals(kolor, "B/W", StringComparison.OrdinalIgnoreCase) Then
            szczegoly.Add(kolor)
        End If
        Dim dopisek = If(szczegoly.Count > 0, " (" & String.Join(", ", szczegoly) & ")", "")
        Return "Ortofotomapa archiwalna " & rok.ToString("0000", CultureInfo.InvariantCulture) & dopisek
    End Function

    ''' <summary>Opis źródła warstwy archiwalnej na liście warstw.</summary>
    Public Shared Function ZrodloWyswietlane(adres As String) As String
        If CzyAdresArchiwalny(adres) Then Return "Geoportal – archiwum"
        Return ""
    End Function

    ''' <summary>Zwięzły identyfikator sesji dla warstwy archiwalnej (maks. 20 znaków, bezpieczny w nazwach folderów).</summary>
    Public Shared Function Identyfikator(adres As String, zbior As String) As String
        Dim rok = WyciagnijRokZAdresu(adres)
        If rok <= 0 Then Return If(zbior, "")
        Dim hr = CzyAdresWysokiejRozdzielczosci(adres)
        Return If(hr, "Orto_HR_", "Orto_") & rok.ToString("0000", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Odczytuje zalecany rozmiar piksela z nazwy zbioru (lub domyślny dla danej usługi WMS-T) po wczytaniu conf.txt.</summary>
    Public Shared Function ZalecanyPikselZMetadanych(adres As String, zbior As String) As Double
        Dim zZbioru = WyciagnijPikselZeZbioru(zbior)
        If zZbioru > 0 Then Return zZbioru
        If CzyAdresWysokiejRozdzielczosci(adres) Then Return 0.1
        If CzyAdresArchiwalny(adres) Then Return 0.25
        Return 0.0
    End Function

    Private Shared Function WyciagnijRokZAdresu(adres As String) As Integer
        If String.IsNullOrWhiteSpace(adres) Then Return 0
        Dim m = Regex.Match(adres, "[?&]TIME=(\d{4})", RegexOptions.IgnoreCase)
        Dim rok As Integer
        If m.Success AndAlso Integer.TryParse(m.Groups(1).Value, NumberStyles.Integer, CultureInfo.InvariantCulture, rok) Then
            Return rok
        End If
        Return 0
    End Function

    Private Shared Function WyciagnijPikselZeZbioru(zbior As String) As Double
        If String.IsNullOrWhiteSpace(zbior) Then Return 0.0
        Dim m = Regex.Match(zbior.Trim(), "_(\d+(?:[.,]\d+)?)m$", RegexOptions.IgnoreCase)
        If Not m.Success Then Return 0.0
        Return ParsujLiczbe(m.Groups(1).Value)
    End Function

End Class

''' <summary>
''' Asynchroniczny klient pobierający listę roczników WFS skorowidzów ortofotomap GUGiK oraz dokładną datę nalotu z GetFeatureInfo.
''' </summary>
Public NotInheritable Class KlientOrtoArchiwalnych

    Private Const RozmiarPaczkiWfs As Integer = 15
    Private Const MaksRownoleglychPaczekWfs As Integer = 3

    Private Shared ReadOnly _zamekCapabilities As New SemaphoreSlim(1, 1)
    Private Shared _buforWarstw As List(Of String) = Nothing
    Private Shared _klient As HttpClient = UtworzKlienta(Nothing)

    Private Sub New()
    End Sub

    Public Shared Sub WyczyscBuforCapabilities()
        _buforWarstw = Nothing
    End Sub

    Private Shared Function UtworzKlienta(handler As HttpMessageHandler) As HttpClient
        Dim obsluga As HttpMessageHandler = handler
        If obsluga Is Nothing Then
            obsluga = New HttpClientHandler() With {.AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate}
        End If
        Dim k As New HttpClient(obsluga, disposeHandler:=handler Is Nothing) With {.Timeout = Timeout.InfiniteTimeSpan}
        k.DefaultRequestHeaders.UserAgent.ParseAdd(WersjaProgramu.UserAgent(GetType(KlientOrtoArchiwalnych).Assembly))
        Return k
    End Function

    Private Shared Async Function PobierzListeWarstwWfsAsync(klientHttp As HttpClient, token As CancellationToken, limitCzasuSekundy As Integer) As Task(Of List(Of String))
        If _buforWarstw IsNot Nothing AndAlso _buforWarstw.Count > 0 Then
            Return New List(Of String)(_buforWarstw)
        End If

        Await _zamekCapabilities.WaitAsync(token).ConfigureAwait(False)
        Try
            If _buforWarstw IsNot Nothing AndAlso _buforWarstw.Count > 0 Then
                Return New List(Of String)(_buforWarstw)
            End If
            Dim url = OrtoArchiwalne.UrlWfsSkorowidze & "?SERVICE=WFS&REQUEST=GetCapabilities"
            Using cts = CancellationTokenSource.CreateLinkedTokenSource(token)
                cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, limitCzasuSekundy)))
                Using odp = Await klientHttp.GetAsync(url, cts.Token).ConfigureAwait(False)
                    odp.EnsureSuccessStatusCode()
                    Dim xml = Await odp.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(False)
                    Dim warstwy = OrtoArchiwalne.ParsujWarstwyCapabilities(xml)
                    If warstwy.Count = 0 Then
                        Throw New InvalidOperationException("Usługa WFS skorowidzów nie zwróciła żadnych warstw rocznikowych.")
                    End If
                    _buforWarstw = warstwy
                    Return New List(Of String)(warstwy)
                End Using
            End Using
        Finally
            _zamekCapabilities.Release()
        End Try
    End Function

    ''' <summary>
    ''' Odpytuje usługę WFS skorowidzów GUGiK o wszystkie dostępne naloty dla obszaru w układzie PL-1992.
    ''' Zbyt duży obszar jest automatycznie ograniczany do 20 × 20 km wokół środka.
    ''' </summary>
    Public Shared Async Function PobierzWariantyAsync(zasieg1992 As Zasieg, token As CancellationToken,
                                                      Optional postep As IProgress(Of String) = Nothing,
                                                      Optional limitCzasuSekundy As Integer = 30,
                                                      Optional handler As HttpMessageHandler = Nothing) As Task(Of WynikBadaniaOrtoArchiwalnych)
        If Not zasieg1992.Poprawny Then
            Throw New ArgumentException("Zasięg badania musi mieć dodatnią szerokość i wysokość.", NameOf(zasieg1992))
        End If

        Dim ograniczony = OrtoArchiwalne.OgraniczZasiegDoBadania(zasieg1992)
        Dim wynik As New WynikBadaniaOrtoArchiwalnych With {
            .BadanyZasieg1992 = ograniczony.Zasieg,
            .CzyPrzycietyObszar = ograniczony.CzyPrzyciety
        }
        If ograniczony.CzyPrzyciety Then
            wynik.Ostrzezenia.Add("Obszar jest większy niż 20 × 20 km — badanie ograniczono do wycinka 20 × 20 km wokół środka.")
        End If

        Dim klientTymczasowy As HttpClient = Nothing
        Dim klientHttp As HttpClient = _klient
        If handler IsNot Nothing Then
            klientTymczasowy = UtworzKlienta(handler)
            klientHttp = klientTymczasowy
        End If

        Try
            postep?.Report("Pobieranie listy roczników ze skorowidza Geoportalu…")
            Dim wszystkieWarstwy As List(Of String)
            Try
                wszystkieWarstwy = Await PobierzListeWarstwWfsAsync(klientHttp, token, limitCzasuSekundy).ConfigureAwait(False)
            Catch ex As OperationCanceledException When token.IsCancellationRequested
                Throw
            Catch ex As TaskCanceledException When Not token.IsCancellationRequested
                Throw New TimeoutException("Przekroczono czas oczekiwania na listę warstw WFS Geoportalu.", ex)
            End Try

            Dim paczki As New List(Of List(Of String))()
            For i = 0 To wszystkieWarstwy.Count - 1 Step RozmiarPaczkiWfs
                paczki.Add(wszystkieWarstwy.Skip(i).Take(RozmiarPaczkiWfs).ToList())
            Next

            postep?.Report("Wyszukiwanie nalotów dla obszaru (" & wszystkieWarstwy.Count & " roczników)…")
            Dim wszystkieArkusze As New List(Of ArkuszOrtoArchiwalnej)()
            Dim bledyPaczek As New List(Of String)()
            Dim udanePaczki As Integer = 0
            Dim zamekRownoleglosci As New SemaphoreSlim(MaksRownoleglychPaczekWfs, MaksRownoleglychPaczekWfs)
            Dim zamekWynikow As New Object()

            Dim zadania = paczki.Select(
                Function(paczka)
                    Return Task.Run(Async Function() As Task
                                        Await zamekRownoleglosci.WaitAsync(token).ConfigureAwait(False)
                                        Try
                                            Dim url = OrtoArchiwalne.BudujZapytanieWfs(paczka, ograniczony.Zasieg)
                                            Using cts = CancellationTokenSource.CreateLinkedTokenSource(token)
                                                cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, limitCzasuSekundy)))
                                                Using odp = Await klientHttp.GetAsync(url, cts.Token).ConfigureAwait(False)
                                                    odp.EnsureSuccessStatusCode()
                                                    Dim xml = Await odp.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(False)
                                                    Dim arkusze = OrtoArchiwalne.ParsujOdpowiedzWfs(xml)
                                                    SyncLock zamekWynikow
                                                        wszystkieArkusze.AddRange(arkusze)
                                                        udanePaczki += 1
                                                    End SyncLock
                                                End Using
                                            End Using
                                        Catch ex As OperationCanceledException When token.IsCancellationRequested
                                            Throw
                                        Catch ex As Exception
                                            SyncLock zamekWynikow
                                                bledyPaczek.Add(OpisBledu.Z(ex))
                                            End SyncLock
                                        Finally
                                            zamekRownoleglosci.Release()
                                        End Try
                                    End Function, token)
                End Function).ToList()

            Await Task.WhenAll(zadania).ConfigureAwait(False)
            token.ThrowIfCancellationRequested()

            If udanePaczki = 0 AndAlso bledyPaczek.Count > 0 Then
                Throw New HttpRequestException("Nie udało się pobrać skorowidza WFS Geoportalu: " & bledyPaczek(0))
            End If
            If bledyPaczek.Count > 0 Then
                wynik.Ostrzezenia.Add("Część roczników nie odpowiedziała (" & bledyPaczek.Count & " z " & paczki.Count & " zapytań): " & bledyPaczek(0))
            End If

            wynik.Warianty.AddRange(OrtoArchiwalne.GrupujWarianty(wszystkieArkusze, ograniczony.Zasieg))
            Return wynik
        Finally
            klientTymczasowy?.Dispose()
        End Try
    End Function

    ''' <summary>
    ''' Odczytuje dokładną datę dzienną wykonania nalotu z GetFeatureInfo usługi StandardResolutionTime
    ''' dla środka obszaru. Błędy są pomijane (zwracany jest pusty tekst).
    ''' </summary>
    Public Shared Async Function PobierzDatePunktuAsync(punkt1992 As PunktXY, wariant As WariantOrtoArchiwalnej,
                                                        token As CancellationToken) As Task(Of String)
        If wariant Is Nothing OrElse Not wariant.ObslugiwaneWms OrElse wariant.WysokaRozdzielczoscWms Then
            Return ""
        End If
        Try
            Dim z As New Zasieg(punkt1992.X - 50.0, punkt1992.Y - 50.0, punkt1992.X + 50.0, punkt1992.Y + 50.0)
            Dim czas = If(String.IsNullOrWhiteSpace(wariant.ParametrTime),
                          wariant.Rok.ToString("0000", CultureInfo.InvariantCulture) & "-12-31",
                          wariant.ParametrTime.Trim())
            Dim ci = CultureInfo.InvariantCulture
            Dim url = String.Format(ci,
                                    "{0}?SERVICE=WMS&VERSION=1.3.0&REQUEST=GetFeatureInfo&LAYERS={1}&QUERY_LAYERS={1}&CRS=EPSG:2180&BBOX={2:0.###},{3:0.###},{4:0.###},{5:0.###}&WIDTH=100&HEIGHT=100&I=50&J=50&INFO_FORMAT=text/plain&TIME={6}",
                                    OrtoArchiwalne.UrlWmsStandardTime,
                                    OrtoArchiwalne.WarstwaStandardTime,
                                    z.XDol, z.YLewy, z.XGora, z.YPrawy,
                                    Uri.EscapeDataString(czas))
            Using cts = CancellationTokenSource.CreateLinkedTokenSource(token)
                cts.CancelAfter(TimeSpan.FromSeconds(10))
                Using odp = Await _klient.GetAsync(url, cts.Token).ConfigureAwait(False)
                    If Not odp.IsSuccessStatusCode Then Return ""
                    Dim tekst = Await odp.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(False)
                    Return OrtoArchiwalne.ParsujDateZGetFeatureInfo(tekst)
                End Using
            End Using
        Catch
            Return ""
        End Try
    End Function

End Class

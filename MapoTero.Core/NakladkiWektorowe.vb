'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On

Imports System.Globalization
Imports System.Linq
Imports System.Text
Imports System.Text.Json

''' <summary>Ikona punktu własnej nakładki wektorowej (POI, notatka).</summary>
Public Enum IkonaPoi
    Kropka = 0
    Pinezka = 1
    Flaga = 2
    Namiot = 3
    Parking = 4
    Schronisko = 5
    Szczyt = 6
    Zrodlo = 7
    Uwaga = 8
    Notatka = 9
End Enum

''' <summary>Styl kreskowania linii nakładki wektorowej.</summary>
Public Enum StylLiniiWektorowej
    Ciagla = 0
    Przerywana = 1
    Kropkowana = 2
End Enum

''' <summary>Punkt nakładki (POI, notatka, punkt z GPX/KML/GeoJSON/GeoPackage). Pozycja w WGS84.</summary>
Public NotInheritable Class PunktWektorowy
    Public ReadOnly Property Pozycja As PunktGeo
    Public ReadOnly Property Etykieta As String
    Public ReadOnly Property Opis As String
    Public ReadOnly Property Ikona As IkonaPoi?
    ''' <summary>Kolor ARGB własny dla obiektu (Nothing - kolor ze stylu warstwy).</summary>
    Public ReadOnly Property KolorArgb As Integer?
    Public ReadOnly Property Atrybuty As IReadOnlyDictionary(Of String, String)

    Public Sub New(pozycja As PunktGeo, etykieta As String, opis As String, ikona As IkonaPoi?, kolorArgb As Integer?,
                   atrybuty As IReadOnlyDictionary(Of String, String))
        Me.Pozycja = pozycja
        Me.Etykieta = If(etykieta, String.Empty)
        Me.Opis = If(opis, String.Empty)
        Me.Ikona = ikona
        Me.KolorArgb = kolorArgb
        Me.Atrybuty = If(atrybuty, New Dictionary(Of String, String)())
    End Sub
End Class

''' <summary>Linia nakładki (ślad, trasa). Punkty w WGS84.</summary>
Public NotInheritable Class LiniaWektorowa
    Public ReadOnly Property Punkty As PunktGeo()
    Public ReadOnly Property Aabb As ZakresAABB
    Public ReadOnly Property Etykieta As String
    Public ReadOnly Property KolorArgb As Integer?
    Public ReadOnly Property Atrybuty As IReadOnlyDictionary(Of String, String)

    Public Sub New(punkty As IEnumerable(Of PunktGeo), etykieta As String, kolorArgb As Integer?,
                   atrybuty As IReadOnlyDictionary(Of String, String))
        Me.Punkty = punkty.ToArray()
        Me.Aabb = ObliczAabb(Me.Punkty)
        Me.Etykieta = If(etykieta, String.Empty)
        Me.KolorArgb = kolorArgb
        Me.Atrybuty = If(atrybuty, New Dictionary(Of String, String)())
    End Sub

    Friend Shared Function ObliczAabb(punkty As IEnumerable(Of PunktGeo)) As ZakresAABB
        Dim minX = Double.MaxValue, minY = Double.MaxValue, maxX = Double.MinValue, maxY = Double.MinValue
        For Each p In punkty
            minX = Math.Min(minX, p.Dlugosc) : maxX = Math.Max(maxX, p.Dlugosc)
            minY = Math.Min(minY, p.Szerokosc) : maxY = Math.Max(maxY, p.Szerokosc)
        Next
        If minX > maxX Then Return New ZakresAABB(0, 0, 0, 0)
        Return New ZakresAABB(minX, minY, maxX, maxY)
    End Function
End Class

''' <summary>Poligon nakładki (np. działka) z otworami. Punkty w WGS84.</summary>
Public NotInheritable Class PoligonWektorowy
    Public ReadOnly Property Zewnetrzny As PunktGeo()
    Public ReadOnly Property Otwory As IReadOnlyList(Of PunktGeo())
    Public ReadOnly Property Aabb As ZakresAABB
    ''' <summary>Punkt, w którym umieszcza się etykietę - zawsze wewnątrz poligonu (poza otworami).</summary>
    Public ReadOnly Property PunktEtykiety As PunktGeo
    Public ReadOnly Property Etykieta As String
    Public ReadOnly Property KolorArgb As Integer?
    Public ReadOnly Property Atrybuty As IReadOnlyDictionary(Of String, String)

    Public Sub New(zewnetrzny As IEnumerable(Of PunktGeo), otwory As IEnumerable(Of IEnumerable(Of PunktGeo)),
                   etykieta As String, kolorArgb As Integer?, atrybuty As IReadOnlyDictionary(Of String, String))
        Me.Zewnetrzny = zewnetrzny.ToArray()
        Me.Otwory = If(otwory Is Nothing, New List(Of PunktGeo()), otwory.Select(Function(o) o.ToArray()).ToList())
        Me.Aabb = LiniaWektorowa.ObliczAabb(Me.Zewnetrzny)
        Me.PunktEtykiety = WyznaczPunktEtykiety(Me.Zewnetrzny, Me.Otwory)
        Me.Etykieta = If(etykieta, String.Empty)
        Me.KolorArgb = kolorArgb
        Me.Atrybuty = If(atrybuty, New Dictionary(Of String, String)())
    End Sub

    ''' <summary>
    ''' Punkt etykiety wewnątrz poligonu: centroid, a gdy wypada poza poligonem (kształt L/U, otwór), środek najdłuższego
    ''' poziomego odcinka wewnątrz poligonu na wysokości środka zasięgu (potem na kolejnych wysokościach).
    ''' </summary>
    Public Shared Function WyznaczPunktEtykiety(zewnetrzny As IReadOnlyList(Of PunktGeo), otwory As IReadOnlyList(Of PunktGeo())) As PunktGeo
        If zewnetrzny Is Nothing OrElse zewnetrzny.Count = 0 Then Return New PunktGeo(0, 0)
        Dim pierscienie As New List(Of IReadOnlyList(Of PunktGeo))
        pierscienie.Add(zewnetrzny)
        If otwory IsNot Nothing Then
            For Each o In otwory
                If o IsNot Nothing AndAlso o.Length >= 3 Then pierscienie.Add(o)
            Next
        End If
        If zewnetrzny.Count < 3 Then Return zewnetrzny(0)

        Dim srodekCiezkosci = Centroid(zewnetrzny)
        If WewnatrzPoligonu(pierscienie, srodekCiezkosci.Dlugosc, srodekCiezkosci.Szerokosc) Then Return srodekCiezkosci

        Dim minLat = zewnetrzny.Min(Function(p) p.Szerokosc), maxLat = zewnetrzny.Max(Function(p) p.Szerokosc)
        Dim ulamki() As Double = {0.5, 0.45, 0.55, 0.4, 0.6, 0.35, 0.65, 0.3, 0.7, 0.25, 0.75, 0.2, 0.8, 0.15, 0.85, 0.1, 0.9, 0.05, 0.95}
        For Each u In ulamki
            Dim lat = minLat + (maxLat - minLat) * u
            Dim lon As Double
            If NajdluzszyOdcinek(pierscienie, lat, lon) Then Return New PunktGeo(lat, lon)
        Next
        Return zewnetrzny(0)
    End Function

    Private Shared Function Centroid(pierscien As IReadOnlyList(Of PunktGeo)) As PunktGeo
        Dim a As Double = 0, cx As Double = 0, cy As Double = 0
        Dim n = pierscien.Count
        ' współrzędne względem pierwszego wierzchołka - mniejszy błąd numeryczny dla dużych wartości
        Dim x0 = pierscien(0).Dlugosc, y0 = pierscien(0).Szerokosc
        For i = 0 To n - 1
            Dim p = pierscien(i), q = pierscien((i + 1) Mod n)
            Dim x1 = p.Dlugosc - x0, y1 = p.Szerokosc - y0, x2 = q.Dlugosc - x0, y2 = q.Szerokosc - y0
            Dim c = x1 * y2 - x2 * y1
            a += c : cx += (x1 + x2) * c : cy += (y1 + y2) * c
        Next
        If Math.Abs(a) < 1.0E-18 Then
            Return New PunktGeo(pierscien.Average(Function(p) p.Szerokosc), pierscien.Average(Function(p) p.Dlugosc))
        End If
        Return New PunktGeo(y0 + cy / (3.0 * a), x0 + cx / (3.0 * a))
    End Function

    ''' <summary>Parzysto-nieparzysty test przecięć promienia: punkt wewnątrz obrysu i poza otworami.</summary>
    Private Shared Function WewnatrzPoligonu(pierscienie As List(Of IReadOnlyList(Of PunktGeo)), x As Double, y As Double) As Boolean
        Dim wewnatrz = False
        For Each r In pierscienie
            Dim n = r.Count
            Dim j = n - 1
            For i = 0 To n - 1
                Dim pi = r(i), pj = r(j)
                If (pi.Szerokosc > y) <> (pj.Szerokosc > y) Then
                    Dim xPrzeciecia = (pj.Dlugosc - pi.Dlugosc) * (y - pi.Szerokosc) / (pj.Szerokosc - pi.Szerokosc) + pi.Dlugosc
                    If x < xPrzeciecia Then wewnatrz = Not wewnatrz
                End If
                j = i
            Next
        Next
        Return wewnatrz
    End Function

    Private Shared Function NajdluzszyOdcinek(pierscienie As List(Of IReadOnlyList(Of PunktGeo)), lat As Double, ByRef srodekLon As Double) As Boolean
        Dim przeciecia As New List(Of Double)
        For Each r In pierscienie
            Dim n = r.Count
            Dim j = n - 1
            For i = 0 To n - 1
                Dim pi = r(i), pj = r(j)
                If (pi.Szerokosc > lat) <> (pj.Szerokosc > lat) Then
                    przeciecia.Add((pj.Dlugosc - pi.Dlugosc) * (lat - pi.Szerokosc) / (pj.Szerokosc - pi.Szerokosc) + pi.Dlugosc)
                End If
                j = i
            Next
        Next
        przeciecia.Sort()
        Dim najdl As Double = 0
        Dim znaleziono = False
        For k = 0 To przeciecia.Count - 2 Step 2
            Dim d = przeciecia(k + 1) - przeciecia(k)
            If d > najdl Then
                najdl = d
                srodekLon = (przeciecia(k) + przeciecia(k + 1)) / 2.0
                znaleziono = True
            End If
        Next
        Return znaleziono
    End Function
End Class

''' <summary>Styl rysowania warstwy nakładki wektorowej.</summary>
Public NotInheritable Class StylWarstwyWektorowej
    Public Property KolorLiniiArgb As Integer = &HE6D71928
    Public Property GruboscLiniiPx As Single = 2.5F
    Public Property StylLinii As StylLiniiWektorowej = StylLiniiWektorowej.Ciagla
    ''' <summary>Białe halo pod linią.</summary>
    Public Property ObwodkaLinii As Boolean = True
    ''' <summary>Półprzezroczyste wypełnienie poligonu (0 - brak wypełnienia).</summary>
    Public Property KolorWypelnieniaArgb As Integer = &H33D71928
    Public Property KrycieWypelnieniaProcent As Integer = 15
    Public Property DomyslnaIkona As IkonaPoi = IkonaPoi.Pinezka
    Public Property RozmiarIkonyPx As Single = 14.0F
    Public Property KolorIkonyArgb As Integer = &HFF1D5B96
    ''' <summary>Kolory z pliku (KML/GPX/GeoJSON) mają pierwszeństwo przed kolorem warstwy.</summary>
    Public Property UzyjKolorowZPliku As Boolean = True
    Public Property PokazujEtykiety As Boolean = True
    Public Property KolumnaEtykiety As String = ""
    Public Property RozmiarCzcionkiPt As Single = 9.0F
    Public Property KolorTekstuArgb As Integer = &HFF1A1A1A
    Public Property ObwodkaTekstu As Boolean = True
    ''' <summary>Najmniejsze powiększenie, od którego rysuje się etykiety w piramidach kafli.</summary>
    Public Property MinZoomEtykiet As Integer = 12

    Public Function Kopia() As StylWarstwyWektorowej
        Return DirectCast(MemberwiseClone(), StylWarstwyWektorowej)
    End Function
End Class

''' <summary>Warstwa nakładki: obiekty jednego pliku (lub notatki użytkownika) wraz ze stylem.</summary>
Public NotInheritable Class WarstwaWektorowa
    Public Property Nazwa As String = ""
    Public Property SciezkaPliku As String = ""
    ''' <summary>Rozmiar i data pliku z chwili wczytania. Kolejka wczytuje plik ponownie, więc musi wiedzieć, czy to ta sama treść.</summary>
    Public Property StanPliku As OdwolanieDoPlikuKolejki
    Public Property NazwaWarstwyGpkg As String = ""
    Public Property Widoczna As Boolean = True
    Public Property JestNotatkami As Boolean = False
    Public ReadOnly Property Punkty As New List(Of PunktWektorowy)
    Public ReadOnly Property Linie As New List(Of LiniaWektorowa)
    Public ReadOnly Property Poligony As New List(Of PoligonWektorowy)
    ''' <summary>Nazwy atrybutów wykryte w pliku.</summary>
    Public ReadOnly Property DostepneKolumny As New List(Of String)
    Public Property Styl As New StylWarstwyWektorowej()
    ''' <summary>Zasięg wszystkich obiektów (Wschod = długość, Polnoc = szerokość); Nothing - warstwa pusta.</summary>
    Public Property Aabb As ZakresAABB?
    ''' <summary>Uwaga dla użytkownika, gdy położenie obiektów wynika ze zgadywania układu lub kolejności osi; pusta, gdy nie ma wątpliwości.</summary>
    Public Property OstrzezenieUkladu As String = ""

    Private Shared ReadOnly KolumnyEtykiet() As String = {"numer_dzialki", "nr_dzialki", "id_dzialki", "numer", "name", "nazwa", "label", "title", "etykieta", "opis"}

    Public ReadOnly Property LiczbaObiektow As Integer
        Get
            Return Punkty.Count + Linie.Count + Poligony.Count
        End Get
    End Property

    Public Sub PrzeliczAabb()
        Dim ma = False
        Dim minX = Double.MaxValue, minY = Double.MaxValue, maxX = Double.MinValue, maxY = Double.MinValue
        Dim dodaj = Sub(minLon As Double, minLat As Double, maxLon As Double, maxLat As Double)
                        ma = True
                        minX = Math.Min(minX, minLon) : maxX = Math.Max(maxX, maxLon)
                        minY = Math.Min(minY, minLat) : maxY = Math.Max(maxY, maxLat)
                    End Sub
        For Each p In Punkty
            dodaj(p.Pozycja.Dlugosc, p.Pozycja.Szerokosc, p.Pozycja.Dlugosc, p.Pozycja.Szerokosc)
        Next
        For Each l In Linie
            If l.Punkty.Length > 0 Then dodaj(l.Aabb.MinWschod, l.Aabb.MinPolnoc, l.Aabb.MaxWschod, l.Aabb.MaxPolnoc)
        Next
        For Each g In Poligony
            If g.Zewnetrzny.Length > 0 Then dodaj(g.Aabb.MinWschod, g.Aabb.MinPolnoc, g.Aabb.MaxWschod, g.Aabb.MaxPolnoc)
        Next
        Aabb = If(ma, New ZakresAABB(minX, minY, maxX, maxY), CType(Nothing, ZakresAABB?))
    End Sub

    ''' <summary>Tekst etykiety obiektu: wartość kolumny ze stylu, a gdy jej brak - etykieta domyślna.</summary>
    Public Function TekstEtykiety(etykietaDomyslna As String, atrybuty As IReadOnlyDictionary(Of String, String)) As String
        Dim kolumna = Styl.KolumnaEtykiety
        If Not String.IsNullOrEmpty(kolumna) AndAlso atrybuty IsNot Nothing Then
            Dim wartosc As String = Nothing
            If atrybuty.TryGetValue(kolumna, wartosc) Then Return If(wartosc, String.Empty)
            For Each kv In atrybuty
                If String.Equals(kv.Key, kolumna, StringComparison.OrdinalIgnoreCase) Then Return If(kv.Value, String.Empty)
            Next
        End If
        Return If(etykietaDomyslna, String.Empty)
    End Function

    ''' <summary>Kolumna etykiet dobrana po nazwie (bez wielkości liter); pusty tekst, gdy żadna nie pasuje.</summary>
    Public Shared Function DomyslnaKolumnaEtykiety(kolumny As IEnumerable(Of String)) As String
        If kolumny Is Nothing Then Return String.Empty
        Dim lista = kolumny.ToList()
        For Each kandydat In KolumnyEtykiet
            Dim znaleziona = lista.FirstOrDefault(Function(k) String.Equals(k, kandydat, StringComparison.OrdinalIgnoreCase))
            If znaleziona IsNot Nothing Then Return znaleziona
        Next
        Return String.Empty
    End Function
End Class

''' <summary>Zestaw warstw nakładek wektorowych wypalanych na eksportowanej mapie.</summary>
Public NotInheritable Class ZestawNakladekWektorowych
    Public ReadOnly Property Warstwy As New List(Of WarstwaWektorowa)

    ''' <summary>Czy istnieje co najmniej jedna widoczna warstwa z obiektami.</summary>
    Public ReadOnly Property MaAktywne As Boolean
        Get
            Return Warstwy.Any(Function(w) w.Widoczna AndAlso w.LiczbaObiektow > 0)
        End Get
    End Property

    ''' <summary>Notatki (punkty warstw oznaczonych jako notatki) jako GeoJSON w WGS84 [długość, szerokość].</summary>
    Public Function ZapiszNotatkiGeoJson() As String
        Using ms As New IO.MemoryStream()
            Using w As New Utf8JsonWriter(ms, New JsonWriterOptions With {.Indented = True,
                  .Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping})
                w.WriteStartObject()
                w.WriteString("type", "FeatureCollection")
                w.WriteStartArray("features")
                For Each warstwa In Warstwy.Where(Function(x) x.JestNotatkami)
                    For Each p In warstwa.Punkty
                        w.WriteStartObject()
                        w.WriteString("type", "Feature")
                        w.WriteStartObject("geometry")
                        w.WriteString("type", "Point")
                        w.WriteStartArray("coordinates")
                        w.WriteNumberValue(p.Pozycja.Dlugosc)
                        w.WriteNumberValue(p.Pozycja.Szerokosc)
                        w.WriteEndArray()
                        w.WriteEndObject()
                        w.WriteStartObject("properties")
                        w.WriteString("name", p.Etykieta)
                        w.WriteString("description", p.Opis)
                        w.WriteString("ikona", If(p.Ikona.HasValue, p.Ikona.Value, IkonaPoi.Notatka).ToString())
                        If p.KolorArgb.HasValue Then
                            w.WriteString("marker-color", "#" & (p.KolorArgb.Value And &HFFFFFF).ToString("X6", CultureInfo.InvariantCulture))
                        End If
                        w.WriteEndObject()
                        w.WriteEndObject()
                    Next
                Next
                w.WriteEndArray()
                w.WriteEndObject()
            End Using
            Return Encoding.UTF8.GetString(ms.ToArray())
        End Using
    End Function

    ''' <summary>Warstwa notatek odczytana z GeoJSON zapisanego przez <see cref="ZapiszNotatkiGeoJson"/>.</summary>
    Public Shared Function WczytajNotatkiGeoJson(json As String) As WarstwaWektorowa
        Dim w = CzytnikNakladekWektorowych.ParsujGeoJson(json, "Notatki")
        w.JestNotatkami = True
        Return w
    End Function
End Class

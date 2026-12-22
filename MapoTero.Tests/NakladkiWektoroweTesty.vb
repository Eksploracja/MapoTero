'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Text
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

''' <summary>Model i parsery nakładek wektorowych: GPX, KML, KMZ, GeoJSON, punkt etykiety poligonu, WKB Point/MultiPoint.</summary>
Public Class NakladkiWektoroweTesty

    Private Shared Function Inv(d As Double) As String
        Return d.ToString("R", CultureInfo.InvariantCulture)
    End Function

#Region "GPX"

    Private Const Gpx As String =
        "<?xml version=""1.0"" encoding=""UTF-8""?>" &
        "<gpx version=""1.1"" xmlns=""http://www.topografix.com/GPX/1/1"" xmlns:gpxx=""http://www.garmin.com/xmlschemas/GpxExtensions/v3"">" &
        "<wpt lat=""50.47"" lon=""17.33""><name>Biwak</name><desc>Za lasem</desc><sym>Campground</sym></wpt>" &
        "<wpt lat=""50.48"" lon=""17.34""><name>Parking</name><sym>Parking Area</sym></wpt>" &
        "<wpt lat=""50.49"" lon=""17.35""><name>Bez symbolu</name></wpt>" &
        "<trk><name>Ślad</name><extensions><gpxx:TrackExtension><gpxx:DisplayColor>Red</gpxx:DisplayColor></gpxx:TrackExtension></extensions>" &
        "<trkseg><trkpt lat=""50.1"" lon=""17.1""/><trkpt lat=""50.2"" lon=""17.2""/><trkpt lat=""50.3"" lon=""17.25""/></trkseg></trk>" &
        "<rte><name>Trasa</name><rtept lat=""50.0"" lon=""17.0""/><rtept lat=""50.05"" lon=""17.05""/></rte>" &
        "</gpx>"

    <Fact>
    Public Sub Gpx_Waypointy_Symbole()
        Dim w = CzytnikNakladekWektorowych.ParsujGpx(Gpx, "test")
        Assert.Equal(3, w.Punkty.Count)
        Assert.Equal(50.47, w.Punkty(0).Pozycja.Szerokosc, 6)
        Assert.Equal(17.33, w.Punkty(0).Pozycja.Dlugosc, 6)
        Assert.Equal("Biwak", w.Punkty(0).Etykieta)
        Assert.Equal("Za lasem", w.Punkty(0).Opis)
        Assert.Equal(IkonaPoi.Namiot, w.Punkty(0).Ikona)
        Assert.Equal(IkonaPoi.Parking, w.Punkty(1).Ikona)
        Assert.False(w.Punkty(2).Ikona.HasValue)
    End Sub

    <Fact>
    Public Sub Gpx_SladIKolorGarmin_Oraz_Trasa()
        Dim w = CzytnikNakladekWektorowych.ParsujGpx(Gpx, "test")
        Assert.Equal(2, w.Linie.Count)
        Dim slad = w.Linie(0)
        Assert.Equal("Ślad", slad.Etykieta)
        Assert.Equal(3, slad.Punkty.Length)
        Assert.Equal(&HFFFF0000, slad.KolorArgb.Value)
        Dim trasa = w.Linie(1)
        Assert.Equal(2, trasa.Punkty.Length)
        Assert.False(trasa.KolorArgb.HasValue)
        Assert.NotNull(w.Aabb)
        Assert.Equal(17.0, w.Aabb.Value.MinWschod, 6)
        Assert.Equal(50.49, w.Aabb.Value.MaxPolnoc, 6)
    End Sub

    <Fact>
    Public Sub Symbole_Mapowanie()
        Assert.Equal(IkonaPoi.Szczyt, CzytnikNakladekWektorowych.IkonaZSymbolu("Summit"))
        Assert.Equal(IkonaPoi.Zrodlo, CzytnikNakladekWektorowych.IkonaZSymbolu("Drinking Water"))
        Assert.Equal(IkonaPoi.Schronisko, CzytnikNakladekWektorowych.IkonaZSymbolu("hut"))
        Assert.Equal(IkonaPoi.Flaga, CzytnikNakladekWektorowych.IkonaZSymbolu("Flag, Blue"))
        Assert.Equal(IkonaPoi.Uwaga, CzytnikNakladekWektorowych.IkonaZSymbolu("Danger"))
        Assert.False(CzytnikNakladekWektorowych.IkonaZSymbolu("coś").HasValue)
    End Sub

#End Region

#Region "KML / KMZ"

    <Fact>
    Public Sub ParsujKolorKml_KolejnoscBajtow()
        ' KML: aabbggrr; program: aarrggbb
        Assert.Equal(&HFFFF0000, CzytnikNakladekWektorowych.ParsujKolorKml("ff0000ff").Value) ' czerwony
        Assert.Equal(&HFF0000FF, CzytnikNakladekWektorowych.ParsujKolorKml("ffff0000").Value) ' niebieski
        Assert.Equal(&H8000FF00, CzytnikNakladekWektorowych.ParsujKolorKml("8000ff00").Value) ' zielony, alfa 50%
        Assert.Equal(&HFF123456, CzytnikNakladekWektorowych.ParsujKolorKml("#ff563412").Value)
        Assert.False(CzytnikNakladekWektorowych.ParsujKolorKml("xyz").HasValue)
        Assert.False(CzytnikNakladekWektorowych.ParsujKolorKml(Nothing).HasValue)
    End Sub

    Private Const Kml As String =
        "<?xml version=""1.0"" encoding=""UTF-8""?>" &
        "<kml xmlns=""http://www.opengis.net/kml/2.2""><Document>" &
        "<Style id=""czerwony""><LineStyle><color>ff0000ff</color></LineStyle><PolyStyle><color>7f0000ff</color></PolyStyle></Style>" &
        "<Style id=""ikona""><IconStyle><color>ffff0000</color></IconStyle></Style>" &
        "<StyleMap id=""mapa""><Pair><key>normal</key><styleUrl>#czerwony</styleUrl></Pair><Pair><key>highlight</key><styleUrl>#ikona</styleUrl></Pair></StyleMap>" &
        "<Placemark><name>Punkt</name><description><![CDATA[<b>Opis</b><br/>z &amp; tagami]]></description><styleUrl>#ikona</styleUrl>" &
        "<Point><coordinates>17.33,50.47,0</coordinates></Point></Placemark>" &
        "<Placemark><name>Linia</name><styleUrl>#mapa</styleUrl><LineString><coordinates>17.0,50.0,0 17.1,50.1,0 17.2,50.15,0</coordinates></LineString></Placemark>" &
        "<Placemark><name>Działka</name><styleUrl>#czerwony</styleUrl>" &
        "<ExtendedData><SchemaData schemaUrl=""#s""><SimpleData name=""nr_dzialki"">12/3</SimpleData></SchemaData><Data name=""wlasciciel""><value>Gmina</value></Data></ExtendedData>" &
        "<Polygon><outerBoundaryIs><LinearRing><coordinates>17,50 17.1,50 17.1,50.1 17,50.1 17,50</coordinates></LinearRing></outerBoundaryIs>" &
        "<innerBoundaryIs><LinearRing><coordinates>17.02,50.02 17.04,50.02 17.04,50.04 17.02,50.04 17.02,50.02</coordinates></LinearRing></innerBoundaryIs></Polygon></Placemark>" &
        "</Document></kml>"

    <Fact>
    Public Sub Kml_Styl_Punkt_Linia_Poligon_Rozszerzone()
        Dim w = CzytnikNakladekWektorowych.ParsujKml(Kml, "kml")
        Assert.Single(w.Punkty)
        Assert.Single(w.Linie)
        Assert.Single(w.Poligony)

        Dim p = w.Punkty(0)
        Assert.Equal("Punkt", p.Etykieta)
        Assert.Equal("Opis z & tagami", p.Opis)
        Assert.Equal(50.47, p.Pozycja.Szerokosc, 6)
        Assert.Equal(17.33, p.Pozycja.Dlugosc, 6)
        Assert.Equal(&HFF0000FF, p.KolorArgb.Value) ' KML ffff0000 (niebieski) -> ARGB niebieski

        Assert.Equal(&HFFFF0000, w.Linie(0).KolorArgb.Value) ' przez StyleMap: czerwony
        Assert.Equal(3, w.Linie(0).Punkty.Length)

        Dim g = w.Poligony(0)
        Assert.Equal(&HFFFF0000, g.KolorArgb.Value)
        Assert.Single(g.Otwory)
        Assert.Equal("12/3", g.Atrybuty("nr_dzialki"))
        Assert.Equal("Gmina", g.Atrybuty("wlasciciel"))
        Assert.Contains("nr_dzialki", w.DostepneKolumny)
        Assert.Equal("nr_dzialki", w.Styl.KolumnaEtykiety)
        Assert.Equal("12/3", w.TekstEtykiety(g.Etykieta, g.Atrybuty))
    End Sub

    <Fact>
    Public Sub Kmz_OdczytDocKml()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTero_nakl_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim plik = Path.Combine(folder, "mapa.kmz")
            Using fs = File.Create(plik), zip As New ZipArchive(fs, ZipArchiveMode.Create)
                Using s = zip.CreateEntry("doc.kml").Open(), sw As New StreamWriter(s, New UTF8Encoding(False))
                    sw.Write(Kml)
                End Using
            End Using
            Dim w = CzytnikNakladekWektorowych.WczytajZPliku(plik)
            Assert.Equal("mapa", w.Nazwa)
            Assert.Equal(plik, w.SciezkaPliku)
            Assert.Equal(1, w.Punkty.Count)
            Assert.Equal(1, w.Poligony.Count)
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

#End Region

#Region "GeoJSON"

    <Fact>
    Public Sub GeoJson_Dzialki_Pl1992_Atrybuty_Simplestyle()
        Dim doc = UkladWspolrzednych.PL1992
        Dim a = doc.ZWgs84(New PunktGeo(50.470, 17.330))
        Dim b = doc.ZWgs84(New PunktGeo(50.471, 17.332))
        ' GeoJSON: [wschód (Y), północ (X)]
        Dim json = "{""type"":""FeatureCollection"",""crs"":{""type"":""name"",""properties"":{""name"":""urn:ogc:def:crs:EPSG::2180""}},""features"":[" &
            "{""type"":""Feature"",""properties"":{""numer_dzialki"":""15/2"",""stroke"":""#00ff00"",""fill"":""#0000ff""},""geometry"":{""type"":""Polygon"",""coordinates"":[[" &
            $"[{Inv(a.Y)},{Inv(a.X)}],[{Inv(b.Y)},{Inv(a.X)}],[{Inv(b.Y)},{Inv(b.X)}],[{Inv(a.Y)},{Inv(b.X)}],[{Inv(a.Y)},{Inv(a.X)}]]]}}}}," &
            $"{{""type"":""Feature"",""properties"":{{""nazwa"":""Studnia"",""marker-color"":""#ff0000""}},""geometry"":{{""type"":""Point"",""coordinates"":[{Inv(a.Y)},{Inv(a.X)}]}}}}," &
            $"{{""type"":""Feature"",""properties"":{{}},""geometry"":{{""type"":""LineString"",""coordinates"":[[{Inv(a.Y)},{Inv(a.X)}],[{Inv(b.Y)},{Inv(b.X)}]]}}}}" &
            "]}"
        Dim w = CzytnikNakladekWektorowych.ParsujGeoJson(json, "dzialki")
        Assert.Single(w.Poligony)
        Assert.Single(w.Punkty)
        Assert.Single(w.Linie)

        Dim pol = w.Poligony(0)
        Assert.Equal(50.470, pol.Aabb.MinPolnoc, 4)
        Assert.Equal(17.330, pol.Aabb.MinWschod, 4)
        Assert.Equal(50.471, pol.Aabb.MaxPolnoc, 4)
        Assert.Equal(17.332, pol.Aabb.MaxWschod, 4)
        Assert.Equal("15/2", pol.Etykieta)
        Assert.Equal(&HFF00FF00, pol.KolorArgb.Value) ' stroke ma pierwszeństwo przed fill
        Assert.Equal("Studnia", w.Punkty(0).Etykieta)
        Assert.Equal(&HFFFF0000, w.Punkty(0).KolorArgb.Value)
        Assert.Equal(50.470, w.Punkty(0).Pozycja.Szerokosc, 4)
        Assert.Equal("numer_dzialki", w.Styl.KolumnaEtykiety)
    End Sub

    <Fact>
    Public Sub GeoJson_Wgs84_Punkty_MultiPoint_GeometryCollection()
        Dim json = "{""type"":""FeatureCollection"",""features"":[" &
            "{""type"":""Feature"",""properties"":{""name"":""A"",""description"":""opis A""},""geometry"":{""type"":""MultiPoint"",""coordinates"":[[17.1,50.1],[17.2,50.2]]}}," &
            "{""type"":""Feature"",""properties"":{""name"":""B""},""geometry"":{""type"":""GeometryCollection"",""geometries"":[" &
            "{""type"":""Point"",""coordinates"":[17.3,50.3]},{""type"":""MultiLineString"",""coordinates"":[[[17,50],[17.1,50.1]],[[17.2,50.2],[17.3,50.3]]]}]}}," &
            "{""type"":""Feature"",""properties"":{""name"":""C""},""geometry"":{""type"":""MultiPolygon"",""coordinates"":[[[[17,50],[17.1,50],[17.1,50.1],[17,50]]],[[[17.5,50.5],[17.6,50.5],[17.6,50.6],[17.5,50.5]]]]}}" &
            "]}"
        Dim w = CzytnikNakladekWektorowych.ParsujGeoJson(json)
        Assert.Equal(3, w.Punkty.Count)
        Assert.Equal(2, w.Linie.Count)
        Assert.Equal(2, w.Poligony.Count)
        Assert.Equal(50.1, w.Punkty(0).Pozycja.Szerokosc, 6)
        Assert.Equal(17.1, w.Punkty(0).Pozycja.Dlugosc, 6)
        Assert.Equal("opis A", w.Punkty(0).Opis)
        Assert.Equal("name", w.Styl.KolumnaEtykiety)
    End Sub

    ''' <summary>Osie [północ, wschód] są jednoznaczne w każdej strefie UTM, nie tylko w 34N.</summary>
    <Theory>
    <InlineData(32633, 15.5)>
    <InlineData(32634, 20.5)>
    <InlineData(32635, 26.0)>
    <InlineData(25833, 15.5)>
    Public Sub GeoJson_UtmZNaglowkiem_ObieKolejnosciOsi(epsg As Integer, dlugosc As Double)
        Dim uklad = UkladWspolrzednych.ZKodu(If(epsg < 32600, epsg - 25833 + 32633, epsg))
        Dim p = uklad.ZWgs84(New PunktGeo(52.0, dlugosc))
        For Each wsp In {$"[{Inv(p.Y)},{Inv(p.X)}]", $"[{Inv(p.X)},{Inv(p.Y)}]"}
            Dim json = "{""type"":""Point"",""crs"":{""type"":""name"",""properties"":{""name"":""urn:ogc:def:crs:EPSG::" &
                epsg.ToString(CultureInfo.InvariantCulture) & """}},""coordinates"":" & wsp & "}"
            Dim w = CzytnikNakladekWektorowych.ParsujGeoJson(json)
            Assert.Equal(52.0, w.Punkty(0).Pozycja.Szerokosc, 6)
            Assert.Equal(dlugosc, w.Punkty(0).Pozycja.Dlugosc, 6)
        Next
    End Sub

    ''' <summary>Ostrzeżenie tylko wtedy, gdy położenie jest zgadywane albo wskazuje na odwrócone osie (PE-07, PE-08).</summary>
    <Theory>
    <InlineData("[52.2,21.0]", 0, "osi")>
    <InlineData("[21.0,52.2]", 0, "")>
    <InlineData("[5700000,5560000]", 2176, "osi")>
    <InlineData("[5560000,5700000]", 2176, "")>
    <InlineData("[5900000,5450000]", 2176, "osi")>
    <InlineData("[5450000,5900000]", 2176, "")>
    <InlineData("[500000,5800000]", 0, "UTM")>
    <InlineData("[500000,5800000]", 32633, "")>
    <InlineData("[637000,486000]", 0, "")>
    <InlineData("[637000,486000]", 2180, "")>
    <InlineData("[2.35,48.85]", 0, "")>
    Public Sub GeoJson_OstrzezenieOUkladzie(wsp As String, epsg As Integer, fragment As String)
        Dim crs = If(epsg = 0, "", """crs"":{""type"":""name"",""properties"":{""name"":""EPSG:" & epsg.ToString(CultureInfo.InvariantCulture) & """}},")
        Dim w = CzytnikNakladekWektorowych.ParsujGeoJson("{""type"":""Point""," & crs & """coordinates"":" & wsp & "}")
        If fragment = "" Then
            Assert.Equal("", w.OstrzezenieUkladu)
        Else
            Assert.Contains(fragment, w.OstrzezenieUkladu)
        End If
    End Sub

    ''' <summary>Poza Polską wschód Web Mercator bywa większy niż północ - to nie jest zamiana osi.</summary>
    <Fact>
    Public Sub GeoJson_WebMercatorZNaglowkiem_PozaPolska_BezZamianyOsi()
        Dim json = "{""type"":""Point"",""crs"":{""type"":""name"",""properties"":{""name"":""EPSG:3857""}},""coordinates"":[5700000,4200000]}"
        Dim w = CzytnikNakladekWektorowych.ParsujGeoJson(json)
        Assert.Equal(51.204, w.Punkty(0).Pozycja.Dlugosc, 3)
        Assert.InRange(w.Punkty(0).Pozycja.Szerokosc, 35.0, 36.0)
    End Sub

    ''' <summary>Plik z całym światem (-180..180) bez nagłówka crs to nadal WGS84, a nie PL-1992.</summary>
    <Fact>
    Public Sub GeoJson_ZasiegDoPoludnika180_ZostajeWgs84()
        Dim json = "{""type"":""MultiPoint"",""coordinates"":[[-180,-90],[21.0,52.2],[180,83.6]]}"
        Dim w = CzytnikNakladekWektorowych.ParsujGeoJson(json)
        Assert.Equal(52.2, w.Punkty(1).Pozycja.Szerokosc, 6)
        Assert.Equal(21.0, w.Punkty(1).Pozycja.Dlugosc, 6)
        Dim jeden = CzytnikNakladekWektorowych.ParsujGeoJson("{""type"":""Point"",""coordinates"":[180,10]}")
        Assert.Equal(180.0, jeden.Punkty(0).Pozycja.Dlugosc, 6)
    End Sub

    ''' <summary>Ślady gx:Track (Google Earth, Locus) są liniami nakładki, także wewnątrz gx:MultiTrack.</summary>
    <Fact>
    Public Sub Kml_GxTrack_TworzyLinie()
        Dim kml = "<kml xmlns=""http://www.opengis.net/kml/2.2"" xmlns:gx=""http://www.google.com/kml/ext/2.2""><Placemark><name>Ślad</name>" &
            "<Style><LineStyle><color>ff0000ff</color></LineStyle></Style><gx:MultiTrack>" &
            "<gx:Track><when>2026-05-01T10:00:00Z</when><gx:coord>17.1 50.1 200</gx:coord><gx:coord>17.2 50.2 210</gx:coord></gx:Track>" &
            "<gx:Track><gx:coord>17.3 50.3 0</gx:coord><gx:coord>17.4 50.4 0</gx:coord><gx:coord>17.5 50.5 0</gx:coord></gx:Track>" &
            "<gx:Track><gx:coord>17.3 50.3 0</gx:coord></gx:Track></gx:MultiTrack></Placemark></kml>"
        Dim w = CzytnikNakladekWektorowych.ParsujKml(kml)
        Assert.Equal(2, w.Linie.Count)
        Assert.Equal(50.2, w.Linie(0).Punkty(1).Szerokosc, 6)
        Assert.Equal(17.2, w.Linie(0).Punkty(1).Dlugosc, 6)
        Assert.Equal("Ślad", w.Linie(0).Etykieta)
        Assert.Equal(&HFFFF0000, w.Linie(0).KolorArgb.Value)
    End Sub

    <Fact>
    Public Sub GeoJson_NieobslugiwanyUkladZNaglowka_RzucaWyjatek()
        Dim json = "{""type"":""Point"",""crs"":{""type"":""name"",""properties"":{""name"":""EPSG:4230""}},""coordinates"":[1,2]}"
        Assert.Throws(Of InvalidDataException)(Function() CzytnikNakladekWektorowych.ParsujGeoJson(json))
    End Sub

    <Fact>
    Public Sub Notatki_ZapisIOdczytGeoJson()
        Dim zestaw As New ZestawNakladekWektorowych()
        Dim n As New WarstwaWektorowa With {.Nazwa = "Notatki", .JestNotatkami = True}
        n.Punkty.Add(New PunktWektorowy(New PunktGeo(50.5, 17.5), "Brama", "Zamknięta", IkonaPoi.Uwaga, &HFFFF8800, Nothing))
        zestaw.Warstwy.Add(n)
        Assert.True(zestaw.MaAktywne)
        Dim w = ZestawNakladekWektorowych.WczytajNotatkiGeoJson(zestaw.ZapiszNotatkiGeoJson())
        Assert.True(w.JestNotatkami)
        Assert.Single(w.Punkty)
        Assert.Equal("Brama", w.Punkty(0).Etykieta)
        Assert.Equal("Zamknięta", w.Punkty(0).Opis)
        Assert.Equal(IkonaPoi.Uwaga, w.Punkty(0).Ikona)
        Assert.Equal(&HFFFF8800, w.Punkty(0).KolorArgb.Value)
        Assert.Equal(50.5, w.Punkty(0).Pozycja.Szerokosc, 6)
        n.Widoczna = False
        Assert.False(zestaw.MaAktywne)
    End Sub

#End Region

#Region "Etykiety i styl"

    <Fact>
    Public Sub PunktEtykiety_PoligonWklesly_U_LezyWewnatrz()
        ' U: 30x30, wcięcie x 10..20 od y=10 do 30 - centroid (15; 11,4) wypada we wcięciu
        Dim ksztalt = {New PunktGeo(0, 0), New PunktGeo(30, 0), New PunktGeo(30, 10), New PunktGeo(10, 10),
                       New PunktGeo(10, 20), New PunktGeo(30, 20), New PunktGeo(30, 30), New PunktGeo(0, 30)}
        Dim p = PoligonWektorowy.WyznaczPunktEtykiety(ksztalt, New List(Of PunktGeo()))
        Assert.True(Wewnatrz(ksztalt, p), $"Punkt ({p.Dlugosc}, {p.Szerokosc}) leży poza poligonem")
    End Sub

    <Fact>
    Public Sub PunktEtykiety_Kwadrat_ToCentroid_IOtworPoza()
        Dim kw = {New PunktGeo(0, 0), New PunktGeo(0, 10), New PunktGeo(10, 10), New PunktGeo(10, 0)}
        Dim p = PoligonWektorowy.WyznaczPunktEtykiety(kw, New List(Of PunktGeo()))
        Assert.Equal(5.0, p.Szerokosc, 6)
        Assert.Equal(5.0, p.Dlugosc, 6)
        ' otwór w środku - etykieta nie może wpaść do otworu
        Dim otwor = {New PunktGeo(3, 3), New PunktGeo(3, 7), New PunktGeo(7, 7), New PunktGeo(7, 3)}
        Dim p2 = PoligonWektorowy.WyznaczPunktEtykiety(kw, New List(Of PunktGeo()) From {otwor})
        Assert.True(Wewnatrz(kw, p2))
        Assert.False(Wewnatrz(otwor, p2))
    End Sub

    Private Shared Function Wewnatrz(pierscien As PunktGeo(), p As PunktGeo) As Boolean
        Dim w = False
        Dim j = pierscien.Length - 1
        For i = 0 To pierscien.Length - 1
            If (pierscien(i).Szerokosc > p.Szerokosc) <> (pierscien(j).Szerokosc > p.Szerokosc) AndAlso
               p.Dlugosc < (pierscien(j).Dlugosc - pierscien(i).Dlugosc) * (p.Szerokosc - pierscien(i).Szerokosc) /
               (pierscien(j).Szerokosc - pierscien(i).Szerokosc) + pierscien(i).Dlugosc Then w = Not w
            j = i
        Next
        Return w
    End Function

    <Fact>
    Public Sub DomyslnaKolumnaEtykiety_KolejnoscIBrak()
        Assert.Equal("NR_Dzialki", WarstwaWektorowa.DomyslnaKolumnaEtykiety({"fid", "Nazwa", "NR_Dzialki"}))
        Assert.Equal("Nazwa", WarstwaWektorowa.DomyslnaKolumnaEtykiety({"fid", "Nazwa", "opis"}))
        Assert.Equal("NUMER", WarstwaWektorowa.DomyslnaKolumnaEtykiety({"x", "opis", "NUMER"}))
        Assert.Equal("", WarstwaWektorowa.DomyslnaKolumnaEtykiety({"x", "y"}))
    End Sub

    <Fact>
    Public Sub TekstEtykiety_KolumnaLubDomyslna_IKopiaStylu()
        Dim w As New WarstwaWektorowa()
        w.Styl.KolumnaEtykiety = "numer"
        Dim at As New Dictionary(Of String, String) From {{"numer", "7"}}
        Assert.Equal("7", w.TekstEtykiety("x", at))
        w.Styl.KolumnaEtykiety = "brak"
        Assert.Equal("x", w.TekstEtykiety("x", at))
        w.Styl.GruboscLiniiPx = 4.0F
        Dim k = w.Styl.Kopia()
        k.GruboscLiniiPx = 1.0F
        Assert.Equal(4.0F, w.Styl.GruboscLiniiPx)
        Assert.Equal(&HE6D71928, New StylWarstwyWektorowej().KolorLiniiArgb)
        Assert.Equal(12, New StylWarstwyWektorowej().MinZoomEtykiet)
    End Sub

#End Region

#Region "WKB Point i MultiPoint"

    Private Shared Function Naglowek(maly As Boolean, typ As UInteger) As Byte()
        Dim b = BitConverter.GetBytes(typ)
        If BitConverter.IsLittleEndian <> maly Then Array.Reverse(b)
        Return {If(maly, CByte(1), CByte(0))}.Concat(b).ToArray()
    End Function

    Private Shared Function Liczby(maly As Boolean, ParamArray v() As Double) As Byte()
        Dim wynik As New List(Of Byte)
        For Each d In v
            Dim b = BitConverter.GetBytes(d)
            If BitConverter.IsLittleEndian <> maly Then Array.Reverse(b)
            wynik.AddRange(b)
        Next
        Return wynik.ToArray()
    End Function

    Private Shared Function Uint32(maly As Boolean, n As UInteger) As Byte()
        Dim b = BitConverter.GetBytes(n)
        If BitConverter.IsLittleEndian <> maly Then Array.Reverse(b)
        Return b
    End Function

    <Fact>
    Public Sub Wkb_Point2D_IPointZ()
        Dim p2 = Naglowek(True, 1).Concat(Liczby(True, 17.5, 50.5)).ToArray()
        Dim g2 = CzytnikGeometriiGpkg.ZWkb(p2)
        Assert.Single(g2.Punkty)
        Assert.Equal(17.5, g2.Punkty(0).Wschod, 9)
        Assert.Equal(50.5, g2.Punkty(0).Polnoc, 9)

        Dim pz = Naglowek(True, 1001).Concat(Liczby(True, 18.0, 51.0, 123.0)).ToArray()
        Dim gz = CzytnikGeometriiGpkg.ZWkb(pz)
        Assert.Single(gz.Punkty)
        Assert.Equal(18.0, gz.Punkty(0).Wschod, 9)
        Assert.Equal(51.0, gz.Punkty(0).Polnoc, 9)

        ' EWKB (flaga Z 0x80000000), duży endian
        Dim ez = Naglowek(False, &H80000001UI).Concat(Liczby(False, 19.0, 52.0, 1.0)).ToArray()
        Dim ge = CzytnikGeometriiGpkg.ZWkb(ez)
        Assert.Single(ge.Punkty)
        Assert.Equal(52.0, ge.Punkty(0).Polnoc, 9)
    End Sub

    <Fact>
    Public Sub Wkb_MultiPoint_DolaczIZachowanieLinii()
        Dim pkt = Function(x As Double, y As Double) Naglowek(True, 1).Concat(Liczby(True, x, y)).ToArray()
        Dim mp = Naglowek(True, 4).Concat(Uint32(True, 2)).Concat(pkt(1, 2)).Concat(pkt(3, 4)).ToArray()
        Dim g = CzytnikGeometriiGpkg.ZWkb(mp)
        Assert.Equal(2, g.Punkty.Count)
        Assert.Equal(3.0, g.Punkty(1).Wschod, 9)
        Assert.Equal(4.0, g.Punkty(1).Polnoc, 9)
        Assert.Empty(g.Linie)
        Assert.Empty(g.Poligony)

        Dim inna = CzytnikGeometriiGpkg.ZWkb(pkt(9, 9))
        g.Dolacz(inna)
        Assert.Equal(3, g.Punkty.Count)

        Dim linia = Naglowek(True, 2).Concat(Uint32(True, 2)).Concat(Liczby(True, 0, 0, 1, 1)).ToArray()
        Dim gl = CzytnikGeometriiGpkg.ZWkb(linia)
        Assert.Single(gl.Linie)
        Assert.Empty(gl.Punkty)
    End Sub

#End Region

End Class

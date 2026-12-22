'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Data.SQLite
Imports System.Globalization
Imports MapoTero.Core

''' <summary>Warstwa wektorowa pliku GeoPackage (tabela z kolumną geometrii).</summary>
Public NotInheritable Class WarstwaGeoPackage
    Public Property Tabela As String = ""
    Public Property Kolumna As String = ""
    Public Property Nazwa As String = ""
    ''' <summary>Typ geometrii z gpkg_geometry_columns, np. MULTIPOLYGON, LINESTRING, GEOMETRY.</summary>
    Public Property TypGeometrii As String = ""
    Public Property Epsg As Integer
    Public Property LiczbaObiektow As Long

    ''' <summary>Czy warstwa może zawierać poligony (typ ogólny GEOMETRY też).</summary>
    Public ReadOnly Property MozePoligony As Boolean
        Get
            Return Not TypGeometrii.Contains("CURVE") AndAlso (TypGeometrii.Contains("POLYGON") OrElse TypGeometrii.Contains("GEOMETRY"))
        End Get
    End Property

    ''' <summary>Czy warstwa może zawierać punkty (typ ogólny GEOMETRY też).</summary>
    Public ReadOnly Property MozePunkty As Boolean
        Get
            Return TypGeometrii.Contains("POINT") OrElse TypGeometrii.Contains("GEOMETRY")
        End Get
    End Property

    ''' <summary>Czy warstwa może zawierać linie.</summary>
    Public ReadOnly Property MozeLinie As Boolean
        Get
            Return TypGeometrii.Contains("LINESTRING") OrElse TypGeometrii.Contains("GEOMETRY")
        End Get
    End Property

    Public Overrides Function ToString() As String
        Dim opisTypu = If(TypGeometrii.Contains("POLYGON"), "poligony", If(TypGeometrii.Contains("LINESTRING"), "linie",
                          If(TypGeometrii.Contains("POINT"), "punkty", TypGeometrii.ToLowerInvariant())))
        Return $"{Nazwa} ({opisTypu}, {LiczbaObiektow} obiektów, EPSG:{Epsg})"
    End Function
End Class

''' <summary>
''' Odczyt warstw wektorowych z pliku GeoPackage (.gpkg, np. z QGIS) - poligony i linie do wyznaczenia obszaru
''' pobierania. Plik otwierany tylko do odczytu; geometrię rozkłada <see cref="CzytnikGeometriiGpkg"/>.
''' </summary>
Public NotInheritable Class CzytnikGeoPackage

    Private Shared Function Polacz(plik As String) As SQLiteConnection
        ' Bez puli połączeń - inaczej plik zostawałby zablokowany po zamknięciu okna i nie dałoby się go zmienić w QGIS.
        Dim b As New SQLiteConnectionStringBuilder With {.DataSource = plik, .Version = 3, .ReadOnly = True, .Pooling = False}
        Dim p As New SQLiteConnection(b.ToString())
        p.Open()
        Return p
    End Function

    ''' <summary>Warstwy wektorowe pliku (bez warstw kafli rastrowych). Pusta lista - plik bez warstw wektorowych.</summary>
    Public Shared Function Warstwy(plik As String) As List(Of WarstwaGeoPackage)
        Dim wynik As New List(Of WarstwaGeoPackage)
        Using p = Polacz(plik)
            If Not TabelaIstnieje(p, "gpkg_geometry_columns") Then Return wynik
            Using k As New SQLiteCommand(
                "SELECT g.table_name, g.column_name, g.geometry_type_name, COALESCE(NULLIF(c.identifier, ''), g.table_name), " &
                "s.organization, s.organization_coordsys_id " &
                "FROM gpkg_geometry_columns g LEFT JOIN gpkg_contents c ON c.table_name = g.table_name " &
                "LEFT JOIN gpkg_spatial_ref_sys s ON s.srs_id = g.srs_id ORDER BY g.table_name", p)
                Using r = k.ExecuteReader()
                    While r.Read()
                        Dim organizacja = If(r.IsDBNull(4), "", Convert.ToString(r.GetValue(4)))
                        ' Lokalny srs_id może pokrywać się z kodem EPSG mimo zupełnie innego układu.
                        Dim epsg = If(organizacja.Equals("EPSG", StringComparison.OrdinalIgnoreCase) AndAlso Not r.IsDBNull(5),
                                      Convert.ToInt32(r.GetValue(5)), 0)
                        ' OGC:CRS84 (GeoPackage 1.4) to WGS84 z kolejnością długość, szerokość - jak w WKB (MT-050)
                        If organizacja.Equals("OGC", StringComparison.OrdinalIgnoreCase) AndAlso Not r.IsDBNull(5) AndAlso
                           Convert.ToInt32(r.GetValue(5)) = 84 Then epsg = 4326
                        wynik.Add(New WarstwaGeoPackage With {
                            .Tabela = r.GetString(0), .Kolumna = r.GetString(1),
                            .TypGeometrii = Convert.ToString(r.GetValue(2)).ToUpperInvariant(), .Epsg = epsg,
                            .Nazwa = Convert.ToString(r.GetValue(3))})
                    End While
                End Using
            End Using
            For i = wynik.Count - 1 To 0 Step -1
                Dim w = wynik(i)
                Try
                    Using k As New SQLiteCommand($"SELECT COUNT(*) FROM {Cytuj(w.Tabela)}", p)
                        w.LiczbaObiektow = Convert.ToInt64(k.ExecuteScalar())
                    End Using
                Catch
                    wynik.RemoveAt(i)
                End Try
            Next
        End Using
        Return wynik
    End Function

    ''' <summary>Poligony i linie warstwy we współrzędnych pliku (z kodem EPSG warstwy).</summary>
    Public Shared Function Wczytaj(plik As String, warstwa As WarstwaGeoPackage) As GeometriaWektorowa
        Dim wynik As New GeometriaWektorowa With {.Epsg = warstwa.Epsg}
        Using p = Polacz(plik), k As New SQLiteCommand($"SELECT {Cytuj(warstwa.Kolumna)} FROM {Cytuj(warstwa.Tabela)}", p),
              r = k.ExecuteReader()
            While r.Read()
                If r.IsDBNull(0) Then Continue While
                Dim blob = TryCast(r.GetValue(0), Byte())
                If blob IsNot Nothing Then wynik.Dolacz(CzytnikGeometriiGpkg.ZBlobu(blob))
            End While
        End Using
        Return wynik
    End Function

    ''' <summary>Nazwy kolumn atrybutów tabeli (bez kolumny geometrii i kolumn BLOB), w kolejności tabeli.</summary>
    Public Shared Function KolumnyAtrybutow(plik As String, tabela As String) As List(Of String)
        Dim wynik As New List(Of String)
        Using p = Polacz(plik)
            Dim kolumnaGeometrii As String = Nothing
            If TabelaIstnieje(p, "gpkg_geometry_columns") Then
                Using k As New SQLiteCommand("SELECT column_name FROM gpkg_geometry_columns WHERE table_name = @t", p)
                    k.Parameters.AddWithValue("@t", tabela)
                    Dim o = k.ExecuteScalar()
                    If o IsNot Nothing AndAlso o IsNot DBNull.Value Then kolumnaGeometrii = Convert.ToString(o)
                End Using
            End If
            Using k As New SQLiteCommand($"PRAGMA table_info({Cytuj(tabela)})", p)
                Using r = k.ExecuteReader()
                    While r.Read()
                        Dim nazwa = Convert.ToString(r.GetValue(1))
                        Dim typ = If(r.IsDBNull(2), "", Convert.ToString(r.GetValue(2))).Trim().ToUpperInvariant()
                        If kolumnaGeometrii IsNot Nothing AndAlso nazwa.Equals(kolumnaGeometrii, StringComparison.OrdinalIgnoreCase) Then Continue While
                        ' kolumna geometrii ma w GeoPackage typ geometrii (np. MULTIPOLYGON), a nie BLOB
                        If typ.Contains("BLOB") OrElse typ.Contains("POINT") OrElse typ.Contains("LINESTRING") OrElse typ.Contains("POLYGON") OrElse
                           typ.Contains("GEOMETRY") OrElse typ.Contains("CURVE") OrElse typ.Contains("SURFACE") Then Continue While
                        wynik.Add(nazwa)
                    End While
                End Using
            End Using
        End Using
        Return wynik
    End Function

    Private Const MaksKolumnAtrybutow As Integer = 20

    ''' <summary>
    ''' Obiekty warstwy (punkty, linie, poligony) przeliczone na WGS84 z atrybutami tekstowymi jako nakładka wektorowa.
    ''' Kolumna etykiet dobierana automatycznie (np. nr_dzialki, numer, nazwa).
    ''' </summary>
    Public Shared Function WczytajJakoNakladke(plik As String, warstwa As WarstwaGeoPackage) As WarstwaWektorowa
        If Not GeometriaWektorowa.ObslugiwanyUklad(warstwa.Epsg) Then
            Throw New NotSupportedException(GeometriaWektorowa.OpisNieobslugiwanegoUkladu(warstwa.Epsg))
        End If
        Dim stan = OdwolanieDoPlikuKolejki.ZPliku(plik)
        Dim wszystkie = KolumnyAtrybutow(plik, warstwa.Tabela)
        Dim etykieta = WarstwaWektorowa.DomyslnaKolumnaEtykiety(wszystkie)
        Dim kolumny = wszystkie.Take(MaksKolumnAtrybutow).ToList()
        If etykieta <> "" AndAlso Not kolumny.Contains(etykieta) Then kolumny(kolumny.Count - 1) = etykieta

        Dim wynik As New WarstwaWektorowa With {.Nazwa = warstwa.Nazwa, .SciezkaPliku = plik, .StanPliku = stan, .NazwaWarstwyGpkg = warstwa.Tabela}
        Dim sql = "SELECT " & Cytuj(warstwa.Kolumna) & String.Concat(kolumny.Select(Function(c) ", " & Cytuj(c))) & $" FROM {Cytuj(warstwa.Tabela)}"
        Using p = Polacz(plik), k As New SQLiteCommand(sql, p), r = k.ExecuteReader()
            While r.Read()
                If r.IsDBNull(0) Then Continue While
                Dim blob = TryCast(r.GetValue(0), Byte())
                If blob Is Nothing Then Continue While
                Dim atrybuty As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                For i = 0 To kolumny.Count - 1
                    If r.IsDBNull(i + 1) Then Continue For
                    Dim v = WartoscAtrybutu(r, i + 1)
                    If TypeOf v Is Byte() Then Continue For
                    atrybuty(kolumny(i)) = Convert.ToString(v, CultureInfo.InvariantCulture)
                Next
                Dim tekst As String = ""
                If etykieta <> "" Then atrybuty.TryGetValue(etykieta, tekst)
                Dim g = CzytnikGeometriiGpkg.ZBlobu(blob)
                For Each pt In g.Punkty
                    wynik.Punkty.Add(New PunktWektorowy(DoGeo(warstwa.Epsg, pt), tekst, "", Nothing, Nothing, atrybuty))
                Next
                For Each l In g.Linie
                    If l.Count >= 2 Then wynik.Linie.Add(New LiniaWektorowa(l.Select(Function(x) DoGeo(warstwa.Epsg, x)).ToList(), tekst, Nothing, atrybuty))
                Next
                For Each pg In g.Poligony
                    If pg.Count = 0 OrElse pg(0).Count < 3 Then Continue For
                    Dim otwory As New List(Of IEnumerable(Of PunktGeo))
                    For i = 1 To pg.Count - 1
                        If pg(i).Count >= 3 Then otwory.Add(pg(i).Select(Function(x) DoGeo(warstwa.Epsg, x)).ToList())
                    Next
                    wynik.Poligony.Add(New PoligonWektorowy(pg(0).Select(Function(x) DoGeo(warstwa.Epsg, x)).ToList(), otwory, tekst, Nothing, atrybuty))
                Next
            End While
        End Using
        wynik.DostepneKolumny.AddRange(kolumny)
        wynik.Styl.KolumnaEtykiety = etykieta
        wynik.PrzeliczAabb()
        Return wynik
    End Function

    ''' <summary>
    ''' Wartość atrybutu taka jak w pliku. <c>GetValue</c> zamienia kolumny DATE/DATETIME (i GUID) na obiekt .NET, więc jeden
    ''' niepoprawny zapis przerywał odczyt całej warstwy, a poprawna data dostawała na etykiecie godzinę 00:00:00.
    ''' </summary>
    Private Shared Function WartoscAtrybutu(r As SQLiteDataReader, i As Integer) As Object
        Dim typ = r.GetFieldType(i)
        If typ Is GetType(Date) OrElse typ Is GetType(Guid) Then
            Select Case r.GetFieldAffinity(i)
                Case TypeAffinity.Text : Return r.GetString(i)
                Case TypeAffinity.Int64 : Return r.GetInt64(i)
                Case TypeAffinity.Double : Return r.GetDouble(i)
            End Select
        End If
        Return r.GetValue(i)
    End Function

    Private Shared Function DoGeo(epsg As Integer, p As Punkt2D) As PunktGeo
        Dim g = GeometriaWektorowa.DoWgs84(epsg, p)
        Return New PunktGeo(g.Polnoc, g.Wschod)
    End Function

    Private Shared Function TabelaIstnieje(p As SQLiteConnection, nazwa As String) As Boolean
        Using k As New SQLiteCommand("SELECT COUNT(*) FROM sqlite_master WHERE type IN ('table','view') AND name = @n", p)
            k.Parameters.AddWithValue("@n", nazwa)
            Return Convert.ToInt64(k.ExecuteScalar()) > 0
        End Using
    End Function

    ''' <summary>Nazwa tabeli lub kolumny w cudzysłowie SQL (nazwy pochodzą z pliku, więc mogą zawierać spacje i cudzysłowy).</summary>
    Private Shared Function Cytuj(nazwa As String) As String
        Return """" & nazwa.Replace("""", """""") & """"
    End Function
End Class

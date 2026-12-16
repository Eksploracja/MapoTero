'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Data.SQLite
Imports System.Globalization
Imports System.IO
Imports System.Threading
Imports MapoTero.Core

''' <summary>Odczyt gotowej rastrowej mapy MBTiles w siatce Web Mercator.</summary>
Public NotInheritable Class CzytnikMbtiles
    Private Const MaksPoziom As Integer = 22
    Private ReadOnly _plik As String

    Public ReadOnly Property Poziomy As IReadOnlyList(Of Integer)
    Public ReadOnly Property Obszar As ProstokatGeo
    Public ReadOnly Property CzyZasiegZMetadanych As Boolean

    Public Sub New(plik As String)
        _plik = Path.GetFullPath(plik)
        If Not File.Exists(_plik) Then Throw New FileNotFoundException(Nothing, _plik)

        Using p = Polacz()
            Dim zakres As String = Nothing
            Using k As New SQLiteCommand("SELECT name, value FROM metadata WHERE name IN ('format', 'bounds')", p)
                Using r = k.ExecuteReader()
                    While r.Read()
                        Dim wartosc = Convert.ToString(r.GetValue(1)).Trim()
                        If r.GetString(0) = "bounds" Then
                            zakres = wartosc
                        ElseIf wartosc.Equals("pbf", StringComparison.OrdinalIgnoreCase) OrElse
                               wartosc.Equals("mvt", StringComparison.OrdinalIgnoreCase) Then
                            Throw New InvalidDataException("Plik zawiera kafle wektorowe. Podgląd obsługuje rastrowe mapy MBTiles.")
                        End If
                    End While
                End Using
            End Using

            Dim znalezione As New List(Of Integer)
            ' Kolejne wyszukania po indeksie poziomu zamiast skanowania wszystkich kafli przez DISTINCT.
            Using k As New SQLiteCommand("SELECT zoom_level FROM tiles WHERE zoom_level > @poprzedni ORDER BY zoom_level LIMIT 1", p)
                Dim poprzedni = k.Parameters.AddWithValue("@poprzedni", -1)
                Do
                    Dim wynik = k.ExecuteScalar()
                    If wynik Is Nothing Then Exit Do
                    Dim z = Convert.ToInt64(wynik, CultureInfo.InvariantCulture)
                    If z > MaksPoziom Then Exit Do
                    znalezione.Add(CInt(z))
                    poprzedni.Value = z
                Loop
            End Using
            If znalezione.Count = 0 Then Throw New InvalidDataException("Plik nie zawiera kafli na obsługiwanych poziomach 0–22.")
            Poziomy = znalezione.AsReadOnly()
            Obszar = ZMetadanych(zakres)
            CzyZasiegZMetadanych = Obszar.Poprawny
            If Not Obszar.Poprawny Then Obszar = ZKafli(p, Poziomy(0))
        End Using
    End Sub

    Private Function Polacz() As SQLiteConnection
        Dim ustawienia As New SQLiteConnectionStringBuilder With {
            .DataSource = _plik, .ReadOnly = True, .FailIfMissing = True, .Pooling = False, .DefaultTimeout = 1
        }
        Dim p As New SQLiteConnection(ustawienia.ToString())
        Try
            p.Open()
            Return p
        Catch
            p.Dispose()
            Throw
        End Try
    End Function

    Private Shared Function ZMetadanych(tekst As String) As ProstokatGeo
        If String.IsNullOrEmpty(tekst) Then Return Nothing
        Dim pola = tekst.Split(","c)
        If pola.Length <> 4 Then Return Nothing
        Dim liczby(3) As Double
        For i As Integer = 0 To 3
            If Not Double.TryParse(pola(i), NumberStyles.Float, CultureInfo.InvariantCulture, liczby(i)) OrElse
               Not Double.IsFinite(liczby(i)) Then Return Nothing
        Next
        If liczby(0) < -180 OrElse liczby(2) > 180 OrElse liczby(1) < -90 OrElse liczby(3) > 90 Then Return Nothing
        Return New ProstokatGeo(Math.Min(liczby(3), WebMercator.MaksSzerokosc), Math.Max(liczby(1), -WebMercator.MaksSzerokosc),
                                liczby(2), liczby(0))
    End Function

    Private Shared Function ZKafli(p As SQLiteConnection, z As Integer) As ProstokatGeo
        ' Przy braku bounds najniższy poziom daje zasięg przeglądowy bez odczytu wszystkich poziomów.
        Using k As New SQLiteCommand("SELECT MIN(tile_column), MIN(tile_row), MAX(tile_column), MAX(tile_row) FROM tiles WHERE zoom_level = @z", p)
            k.Parameters.AddWithValue("@z", z)
            Using r = k.ExecuteReader()
                r.Read()
                Dim bok = 1 << z
                Dim xMin = r.GetInt64(0)
                Dim tmsMin = r.GetInt64(1)
                Dim xMax = r.GetInt64(2)
                Dim tmsMax = r.GetInt64(3)
                If xMin < 0 OrElse tmsMin < 0 OrElse xMax >= bok OrElse tmsMax >= bok Then
                    Throw New InvalidDataException("Położenie kafli wykracza poza siatkę MBTiles.")
                End If
                Return New ProstokatGeo(WebMercator.Szerokosc((bok - 1 - tmsMax) * WebMercator.RozmiarKafla, z),
                                        WebMercator.Szerokosc((bok - tmsMin) * WebMercator.RozmiarKafla, z),
                                        WebMercator.Dlugosc((xMax + 1) * WebMercator.RozmiarKafla, z),
                                        WebMercator.Dlugosc(xMin * WebMercator.RozmiarKafla, z))
            End Using
        End Using
    End Function

    ''' <summary>Czyta wyłącznie żądane kafle. Wywołujący przejmuje zwalnianie zwróconych obrazów.</summary>
    Public Function WczytajKafle(kafle As IEnumerable(Of KafelXYZ), token As CancellationToken) As Dictionary(Of KafelXYZ, (Obraz As Image, Nieczytelny As Boolean))
        Dim wynik As New Dictionary(Of KafelXYZ, (Obraz As Image, Nieczytelny As Boolean))
        Try
            token.ThrowIfCancellationRequested()
            Using p = Polacz()
                Using k As New SQLiteCommand("SELECT tile_data FROM tiles WHERE zoom_level = @z AND tile_column = @x AND tile_row = @y", p)
                    Dim poziom = k.Parameters.AddWithValue("@z", 0)
                    Dim kolumna = k.Parameters.AddWithValue("@x", 0)
                    Dim wiersz = k.Parameters.AddWithValue("@y", 0)
                    For Each kafel In kafle
                        token.ThrowIfCancellationRequested()
                        If wynik.ContainsKey(kafel) Then Continue For
                        poziom.Value = kafel.Z
                        kolumna.Value = kafel.X
                        wiersz.Value = kafel.WierszTms
                        Dim dane = TryCast(k.ExecuteScalar(), Byte())
                        ' SmartHybrid miesza PNG i JPEG, więc format rozpoznajemy z zawartości kafla.
                        If dane Is Nothing Then
                            wynik.Add(kafel, (Nothing, False))
                        Else
                            Try
                                wynik.Add(kafel, (DekoderWebp.OtworzObraz(dane), False))
                            Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is InvalidDataException
                                wynik.Add(kafel, (Nothing, True))
                            End Try
                        End If
                    Next
                End Using
            End Using
            Return wynik
        Catch
            For Each kafel In wynik.Values
                kafel.Obraz?.Dispose()
            Next
            Throw
        End Try
    End Function
End Class

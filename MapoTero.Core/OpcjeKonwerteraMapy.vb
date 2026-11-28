'Copyright (C) <2015-2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.IO
Imports System.Linq

''' <summary>Rozpoznany typ źródła w oknie konwertera map z dysku.</summary>
Public Enum TypZrodlaKonwertera
    Brak = 0
    OziPojedynczy = 1
    OziWsadowy = 2
    GeoTiff = 3
End Enum

''' <summary>Wynik rozpoznania upuszczonych lub wybranych plików/folderów w konwerterze map.</summary>
Public NotInheritable Class WynikRozpoznaniaWejscia
    Public Property Typ As TypZrodlaKonwertera = TypZrodlaKonwertera.Brak
    Public Property Pliki As New List(Of String)()
    Public Property KomunikatBledu As String = String.Empty
End Class

''' <summary>Reguły rozpoznawania wejścia, widoczności opcji i formatów wyjściowych konwertera map z dysku.</summary>
Public Module OpcjeKonwerteraMapy

    Private ReadOnly _rozszerzeniaGeoTiff As String() = {".tif", ".tiff", ".geotiff"}
    Private ReadOnly _rozszerzeniaObrazu As String() = {".jpg", ".jpeg", ".png", ".tif", ".tiff", ".bmp"}

    ''' <summary>Czy ścieżka wskazuje na plik GeoTIFF według rozszerzenia.</summary>
    Public Function CzyRozszerzenieGeoTiff(sciezka As String) As Boolean
        If String.IsNullOrWhiteSpace(sciezka) Then Return False
        Dim ext = Path.GetExtension(sciezka).ToLowerInvariant()
        Return _rozszerzeniaGeoTiff.Contains(ext)
    End Function

    ''' <summary>Czy ścieżka wskazuje na plik kalibracji OziExplorer (.map).</summary>
    Public Function CzyRozszerzenieOzi(sciezka As String) As Boolean
        If String.IsNullOrWhiteSpace(sciezka) Then Return False
        Return String.Equals(Path.GetExtension(sciezka), ".map", StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>Czy ścieżka wskazuje na obsługiwany plik obrazu skanu mapy.</summary>
    Public Function CzyRozszerzenieObrazu(sciezka As String) As Boolean
        If String.IsNullOrWhiteSpace(sciezka) Then Return False
        Dim ext = Path.GetExtension(sciezka).ToLowerInvariant()
        Return _rozszerzeniaObrazu.Contains(ext)
    End Function

    ''' <summary>
    ''' Rozpoznaje pliki i foldery przekazane do konwertera (OziExplorer pojedynczy/wsadowy lub GeoTIFF).
    ''' Pliki kalibracji .map mają pierwszeństwo przed ewentualnymi rastrami towarzyszącymi w tym samym folderze.
    ''' </summary>
    Public Function RozpoznajWejscie(sciezki As IEnumerable(Of String),
                                     szukajMapWFolderze As Func(Of String, List(Of String)),
                                     Optional szukajTifWFolderze As Func(Of String, List(Of String)) = Nothing) As WynikRozpoznaniaWejscia
        Dim wynik As New WynikRozpoznaniaWejscia()
        If sciezki Is Nothing Then Return wynik

        Dim plikiMap As New List(Of String)()
        Dim uzyteMap As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim plikiTif As New List(Of String)()
        Dim uzyteTif As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        For Each p In sciezki
            If String.IsNullOrWhiteSpace(p) Then Continue For
            If Directory.Exists(p) Then
                If szukajMapWFolderze IsNot Nothing Then
                    Dim znalezione = szukajMapWFolderze(p)
                    If znalezione IsNot Nothing Then
                        For Each m In znalezione
                            If Not String.IsNullOrWhiteSpace(m) AndAlso uzyteMap.Add(m) Then plikiMap.Add(m)
                        Next
                    End If
                End If
                If szukajTifWFolderze IsNot Nothing Then
                    Dim znalezioneTif = szukajTifWFolderze(p)
                    If znalezioneTif IsNot Nothing Then
                        For Each t In znalezioneTif
                            If Not String.IsNullOrWhiteSpace(t) AndAlso uzyteTif.Add(t) Then plikiTif.Add(t)
                        Next
                    End If
                End If
            ElseIf CzyRozszerzenieOzi(p) Then
                If uzyteMap.Add(p) Then plikiMap.Add(p)
            ElseIf CzyRozszerzenieGeoTiff(p) Then
                If uzyteTif.Add(p) Then plikiTif.Add(p)
            End If
        Next

        If plikiMap.Count > 1 Then
            wynik.Typ = TypZrodlaKonwertera.OziWsadowy
            wynik.Pliki = plikiMap
        ElseIf plikiMap.Count = 1 Then
            wynik.Typ = TypZrodlaKonwertera.OziPojedynczy
            wynik.Pliki = plikiMap
        ElseIf plikiTif.Count >= 1 Then
            wynik.Typ = TypZrodlaKonwertera.GeoTiff
            wynik.Pliki = New List(Of String) From {plikiTif(0)}
            If plikiTif.Count > 1 Then
                wynik.KomunikatBledu = $"Wczytano pierwszy plik GeoTIFF ({Path.GetFileName(plikiTif(0))}). Tryb hurtowy obsługuje pliki .map."
            End If
        End If

        Return wynik
    End Function

    ''' <summary>Wyznacza domyślny zakres poziomów powiększenia Web Mercator dla pliku GeoTIFF na podstawie rozdzielczości piksela.</summary>
    Public Function DomyslnyZakresZoomGeoTiff(metryNaPiksel As Double) As (ZoomOd As Integer, ZoomDo As Integer)
        Dim mPerPx = metryNaPiksel
        If Double.IsNaN(mPerPx) OrElse Double.IsInfinity(mPerPx) OrElse mPerPx <= 0.01 OrElse mPerPx >= 50000.0 Then
            mPerPx = 2.5
        End If
        Dim zMax = Math.Clamp(CInt(Math.Round(Math.Log(156543.03392 / mPerPx) / Math.Log(2))), 1, 20)
        Dim zMin = Math.Clamp(zMax - 4, 1, zMax)
        Return (zMin, zMax)
    End Function

    ''' <summary>Rozszerzenie pliku wynikowego dla wybranego formatu (dla OruxMaps pusty - wynikiem jest folder).</summary>
    Public Function RozszerzenieWyjsciowe(rodzaj As RodzajEksportu) As String
        Select Case rodzaj
            Case RodzajEksportu.Jnx : Return ".jnx"
            Case RodzajEksportu.Kmz, RodzajEksportu.KmzGarmin : Return ".kmz"
            Case RodzajEksportu.SQLiteDB : Return ".sqlitedb"
            Case RodzajEksportu.OruxMaps : Return String.Empty
            Case RodzajEksportu.GeoPackage : Return ".gpkg"
            Case Else : Return ".mbtiles"
        End Select
    End Function

    ''' <summary>Filtr okna dialogowego zapisu dla wybranego formatu wyjściowego.</summary>
    Public Function FiltrZapisu(rodzaj As RodzajEksportu) As String
        Select Case rodzaj
            Case RodzajEksportu.Jnx : Return "Garmin BirdsEye (*.jnx)|*.jnx"
            Case RodzajEksportu.Kmz, RodzajEksportu.KmzGarmin : Return "Garmin Custom Maps (*.kmz)|*.kmz"
            Case RodzajEksportu.SQLiteDB : Return "Baza SQLiteDB (*.sqlitedb)|*.sqlitedb"
            Case RodzajEksportu.GeoPackage : Return "GeoPackage (*.gpkg)|*.gpkg"
            Case Else : Return "Baza MBTiles (*.mbtiles)|*.mbtiles"
        End Select
    End Function

    ''' <summary>Czy należy pokazać wybór zakresu powiększeń od/do (tylko dla GeoTIFF i formatów kafelkowych piramidy).</summary>
    Public Function CzyPokazacZakresZoom(rodzaj As RodzajEksportu, typ As TypZrodlaKonwertera) As Boolean
        Return typ = TypZrodlaKonwertera.GeoTiff AndAlso
               rodzaj <> RodzajEksportu.Kmz AndAlso
               rodzaj <> RodzajEksportu.KmzGarmin
    End Function

    ''' <summary>Czy należy pokazać opcję podziału dużego KMZ na tomy po 100 kafli.</summary>
    Public Function CzyPokazacPodzialKmz(rodzaj As RodzajEksportu) As Boolean
        Return rodzaj = RodzajEksportu.Kmz OrElse rodzaj = RodzajEksportu.KmzGarmin
    End Function

    ''' <summary>Czy należy pokazać kolejność rysowania Garmin (KMZ i JNX).</summary>
    Public Function CzyPokazacKolejnoscGarmin(rodzaj As RodzajEksportu) As Boolean
        Return rodzaj = RodzajEksportu.Kmz OrElse
               rodzaj = RodzajEksportu.KmzGarmin OrElse
               rodzaj = RodzajEksportu.Jnx
    End Function

    ''' <summary>Czy wynik w tym formacie jest pojedynczym plikiem możliwym do wysłania na telefon lub Garmina.</summary>
    Public Function CzyMoznaWyslacNaUrzadzenie(rodzaj As RodzajEksportu) As Boolean
        Return rodzaj <> RodzajEksportu.OruxMaps
    End Function

End Module

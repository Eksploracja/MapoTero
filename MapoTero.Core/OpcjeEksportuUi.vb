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

''' <summary>Kategoria urządzenia lub zastosowania dla formatów eksportu mapy.</summary>
Public Enum KategoriaFormatuEksportu
    TelefonITablet = 0
    Garmin = 1
    GisCadDruk = 2
End Enum

''' <summary>Opis pojedynczego formatu eksportu prezentowanego w oknie Eksport mapy.</summary>
Public NotInheritable Class OpisFormatuEksportu
    Public ReadOnly Property Rodzaj As RodzajEksportu
    Public ReadOnly Property Kategoria As KategoriaFormatuEksportu
    Public ReadOnly Property Nazwa As String
    Public ReadOnly Property Podtytul As String
    Public ReadOnly Property Wskazowka As String
    Public ReadOnly Property Tooltip As String

    Public Sub New(rodzaj As RodzajEksportu, kategoria As KategoriaFormatuEksportu,
                   nazwa As String, podtytul As String, wskazowka As String, tooltip As String)
        Me.Rodzaj = rodzaj
        Me.Kategoria = kategoria
        Me.Nazwa = nazwa
        Me.Podtytul = podtytul
        Me.Wskazowka = wskazowka
        Me.Tooltip = tooltip
    End Sub
End Class

''' <summary>Metadane formatów eksportu oraz reguły dostępności opcji w interfejsie okna eksportu.</summary>
Public Module OpcjeEksportuUi

    Private ReadOnly _opisy As IReadOnlyList(Of OpisFormatuEksportu) = New List(Of OpisFormatuEksportu) From {
        New OpisFormatuEksportu(
            RodzajEksportu.MBTiles,
            KategoriaFormatuEksportu.TelefonITablet,
            "MBTiles",
            "Locus Map, OruxMaps",
            "Zaimportuj plik w Locus Map lub dodaj go w OruxMaps. Dla OsmAnd wybierz SQLiteDB.",
            "Kafle Web Mercator w jednym pliku .mbtiles (np. Locus Map i OruxMaps). Dla OsmAnd wybierz SQLiteDB."
        ),
        New OpisFormatuEksportu(
            RodzajEksportu.GeoPackage,
            KategoriaFormatuEksportu.TelefonITablet,
            "GeoPackage (.gpkg)",
            "QField, Mergin Maps, QGIS",
            "Standard OGC: mapa kafelkowa gotowa dla QField, Mergin Maps, SW Maps i QGIS.",
            "Standard OGC: kafelkowa mapa rastrowa dla mobilnego GIS (QField, Mergin Maps, SW Maps) i QGIS."
        ),
        New OpisFormatuEksportu(
            RodzajEksportu.SQLiteDB,
            KategoriaFormatuEksportu.TelefonITablet,
            "SQLiteDB",
            "OsmAnd, Locus Map (RMaps)",
            "OsmAnd: skopiuj do osmand/tiles. Locus Map: skopiuj do Locus/maps.",
            "Baza kafli RMaps (.sqlitedb) dla OsmAnd (osmand/tiles) oraz Locus Map (Locus/maps)."
        ),
        New OpisFormatuEksportu(
            RodzajEksportu.OruxMaps,
            KategoriaFormatuEksportu.TelefonITablet,
            "OruxMaps (offline)",
            "Folder z bazą .db i .otrk2.xml",
            "Cały wyeksportowany folder skopiuj do oruxmaps/mapfiles w telefonie.",
            "Mapa offline OruxMaps: folder z bazą OruxMapsImages.db i kalibracją .otrk2.xml (skopiuj do oruxmaps/mapfiles)."
        ),
        New OpisFormatuEksportu(
            RodzajEksportu.Kmz,
            KategoriaFormatuEksportu.TelefonITablet,
            "KMZ (bez limitu)",
            "Locus Map, OruxMaps, Google Earth",
            "Archiwum KMZ bez limitu 100 kafli dla aplikacji mobilnych i Google Earth.",
            "Archiwum KMZ bez limitu liczby kafli dla Locus Map, OruxMaps i Google Earth."
        ),
        New OpisFormatuEksportu(
            RodzajEksportu.TrekBuddy,
            KategoriaFormatuEksportu.TelefonITablet,
            "TrekBuddy (.tar)",
            "Kafle 512 px z kalibracją .map",
            "Archiwum .tar z kaflami 512 × 512 px, kalibracją .map i listą .set (TrekBuddy, Locus Map).",
            "Mapa TrekBuddy i Locus Map: archiwum .tar z kaflami 512 × 512 px, plikiem .map całego obszaru i listą kafli .set."
        ),
        New OpisFormatuEksportu(
            RodzajEksportu.KmzGarmin,
            KategoriaFormatuEksportu.Garmin,
            "KMZ: Garmin Custom Maps",
            "Kafle do 1024 px, limit lub tomy",
            "Plik .kmz skopiuj do folderu Garmin/CustomMaps w pamięci odbiornika lub na karcie SD.",
            "Format Garmin Custom Maps. Plik .kmz skopiuj do folderu Garmin/CustomMaps w pamięci urządzenia lub na karcie."
        ),
        New OpisFormatuEksportu(
            RodzajEksportu.Jnx,
            KategoriaFormatuEksportu.Garmin,
            "JNX: Garmin BirdsEye",
            "Wiele powiększeń, bez limitu kafli",
            "Plik .jnx skopiuj do Garmin/BirdsEye (wymaga odbiornika z obsługą JNX).",
            "Format Garmin BirdsEye z piramidą powiększeń dla urządzeń z odblokowanym oprogramowaniem. Plik .jnx skopiuj do Garmin/BirdsEye."
        ),
        New OpisFormatuEksportu(
            RodzajEksportu.GeoTiff,
            KategoriaFormatuEksportu.GisCadDruk,
            "Arkusz (GeoTIFF, JPEG, PNG)",
            "Jeden raster z georeferencją",
            "Scalony raster. Rysunki i wydruki przygotujesz w Eksporcie do CAD i Atlasie PDF.",
            "Scalanie segmentów w jeden raster (GeoTIFF, JPEG, PNG) z georeferencją — QGIS, Avenza Maps, druk lub podkład do CAD."
        )
    }.AsReadOnly()

    ''' <summary>Pełna lista opisów wszystkich formatów eksportu pogrupowanych według zastosowania.</summary>
    Public Function OpisyFormatow() As IReadOnlyList(Of OpisFormatuEksportu)
        Return _opisy
    End Function

    ''' <summary>Zwraca metadane dla podanego rodzaju eksportu.</summary>
    Public Function OpisFormatu(rodzaj As RodzajEksportu) As OpisFormatuEksportu
        Dim dopasowany = _opisy.FirstOrDefault(Function(o) o.Rodzaj = rodzaj)
        Return If(dopasowany, _opisy(0))
    End Function

    ''' <summary>Czytelny nagłówek kategorii formatów w lewym panelu okna eksportu.</summary>
    Public Function NazwaKategorii(kat As KategoriaFormatuEksportu) As String
        Select Case kat
            Case KategoriaFormatuEksportu.TelefonITablet : Return "TELEFON I TABLET"
            Case KategoriaFormatuEksportu.Garmin : Return "ODBIORNIK GARMIN"
            Case Else : Return "GIS, CAD I DRUK"
        End Select
    End Function

    ''' <summary>Czy wybrany format zapisuje piramidę kafli Web Mercator (poziomy od/do).</summary>
    Public Function CzyPiramida(rodzaj As RodzajEksportu) As Boolean
        Return rodzaj = RodzajEksportu.MBTiles OrElse
               rodzaj = RodzajEksportu.GeoPackage OrElse
               rodzaj = RodzajEksportu.SQLiteDB OrElse
               rodzaj = RodzajEksportu.OruxMaps OrElse
               rodzaj = RodzajEksportu.Jnx
    End Function

    ''' <summary>Czy wybrany format jednoskalowy obsługuje nakładanie siatki kilometrowej i heksagonalnej.</summary>
    Public Function CzyObslugujeSiatki(rodzaj As RodzajEksportu) As Boolean
        Return rodzaj = RodzajEksportu.GeoTiff OrElse
               rodzaj = RodzajEksportu.KmzGarmin OrElse
               rodzaj = RodzajEksportu.Kmz
    End Function

    ''' <summary>Czy wybrany format obsługuje zewnętrzną ramkę arkusza z opisami współrzędnych i białym marginesem.</summary>
    Public Function CzyObslugujeRamkeArkusza(rodzaj As RodzajEksportu) As Boolean
        Return rodzaj = RodzajEksportu.GeoTiff
    End Function

    ''' <summary>Czy wybrany format pozwala na przełączenie kafli Web Mercator na bezstratny PNG z przezroczystymi brzegami.</summary>
    Public Function CzyObslugujeKaflePng(rodzaj As RodzajEksportu) As Boolean
        Return rodzaj = RodzajEksportu.MBTiles OrElse
               rodzaj = RodzajEksportu.GeoPackage OrElse
               rodzaj = RodzajEksportu.SQLiteDB OrElse
               rodzaj = RodzajEksportu.OruxMaps
    End Function

    ''' <summary>Czy wybrany format i format arkusza obsługują eksport z kanałem przezroczystości (nakładka / RGBA).</summary>
    Public Function CzyObslugujeNakladke(rodzaj As RodzajEksportu, formatArkusza As FormatArkusza) As Boolean
        If rodzaj = RodzajEksportu.Jnx OrElse rodzaj = RodzajEksportu.TrekBuddy Then Return False
        If rodzaj = RodzajEksportu.GeoTiff Then
            Return formatArkusza = FormatArkusza.GeoTiff OrElse formatArkusza = FormatArkusza.Png
        End If
        Return True
    End Function

    ''' <summary>Czy w wybranej konfiguracji faktycznie używana jest kompresja JPEG (czy pole jakości JPEG ma znaczenie).</summary>
    Public Function CzyUzywaJpeg(rodzaj As RodzajEksportu, formatArkusza As FormatArkusza,
                                 kaflePng As Boolean, nakladka As Boolean) As Boolean
        Select Case rodzaj
            Case RodzajEksportu.GeoTiff
                Return formatArkusza = FormatArkusza.GeoTiffJpeg OrElse
                       formatArkusza = FormatArkusza.Jpeg OrElse
                       formatArkusza = FormatArkusza.GeoPdf
            Case RodzajEksportu.TrekBuddy, RodzajEksportu.Jnx
                Return True
            Case RodzajEksportu.KmzGarmin, RodzajEksportu.Kmz
                Return Not nakladka
            Case Else
                Return Not kaflePng AndAlso Not nakladka
        End Select
    End Function

    ''' <summary>Opis pola wyboru przezroczystości dopasowany do wybranego formatu.</summary>
    Public Function EtykietaNakladki(rodzaj As RodzajEksportu) As String
        If rodzaj = RodzajEksportu.GeoTiff Then
            Return "Zachowaj przezroczyste tło (kanał alfa RGBA)"
        End If
        Return "Nakładka: przezroczysta warstwa nad mapą podkładową (kafle PNG)"
    End Function

    ''' <summary>Opis przycisku wysyłki wyeksportowanego pliku na urządzenie docelowe.</summary>
    Public Function EtykietaWysylki(sciezkaPliku As String) As String
        Dim ext = If(String.IsNullOrWhiteSpace(sciezkaPliku), "", Path.GetExtension(sciezkaPliku).ToLowerInvariant())
        Select Case ext
            Case ".jnx" : Return "Wyślij na Garmina…"
            Case ".kmz" : Return "Wyślij na urządzenie…"
            Case Else : Return "Wyślij na telefon…"
        End Select
    End Function

End Module

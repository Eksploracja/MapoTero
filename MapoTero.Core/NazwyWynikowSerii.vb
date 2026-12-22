'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq

''' <summary>Generowanie bezpiecznych i unikalnych nazw plików oraz folderów dla serii map.</summary>
Public NotInheritable Class NazwyWynikowSerii

    Private Sub New()
    End Sub

    Private Shared ReadOnly ZarezerwowaneNazwyWindows As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    }

    Public Shared Function BezpiecznaNazwa(tekst As String, Optional domyslna As String = "Mapa") As String
        If String.IsNullOrWhiteSpace(tekst) Then Return domyslna
        Dim niedozwolone = Path.GetInvalidFileNameChars()
        Dim oczyszczona = String.Concat(tekst.Trim().Select(Function(c) If(niedozwolone.Contains(c) OrElse Char.IsWhiteSpace(c), "_"c, c)))
        While oczyszczona.Contains("__")
            oczyszczona = oczyszczona.Replace("__", "_")
        End While
        oczyszczona = oczyszczona.Trim("_"c, "."c)
        If String.IsNullOrWhiteSpace(oczyszczona) Then Return domyslna
        If oczyszczona.Length > 80 Then oczyszczona = oczyszczona.Substring(0, 80).TrimEnd("_"c, "."c)
        If String.IsNullOrWhiteSpace(oczyszczona) Then Return domyslna
        If ZarezerwowaneNazwyWindows.Contains(oczyszczona) Then oczyszczona = "_" & oczyszczona
        Return oczyszczona
    End Function

    Public Shared Function RozszerzenieDlaFormatu(rodzaj As RodzajEksportu) As String
        Select Case rodzaj
            Case RodzajEksportu.MBTiles : Return ".mbtiles"
            Case RodzajEksportu.GeoTiff : Return ".tif"
            Case RodzajEksportu.Kmz, RodzajEksportu.KmzGarmin : Return ".kmz"
            Case RodzajEksportu.Jnx : Return ".jnx"
            Case RodzajEksportu.SQLiteDB : Return ".sqlitedb"
            Case RodzajEksportu.TrekBuddy : Return ".tar"
            Case RodzajEksportu.GeoPackage : Return ".gpkg"
            Case RodzajEksportu.OruxMaps : Return "_oruxmaps"
            Case Else : Return ".mbtiles"
        End Select
    End Function

    ''' <summary>Rozszerzenie pliku z parametrów eksportu: arkusz ma je według swojego formatu (PNG, JPEG, PDF), a nie zawsze .tif.</summary>
    Public Shared Function RozszerzenieDlaFormatu(eksport As ParametryEksportuKolejki) As String
        If eksport Is Nothing Then Throw New ArgumentNullException(NameOf(eksport))
        If eksport.Rodzaj = RodzajEksportu.GeoTiff Then Return "." & ZapisRastra.Rozszerzenie(eksport.FormatArkusza)
        Return RozszerzenieDlaFormatu(eksport.Rodzaj)
    End Function

    ''' <summary>Nazwa formatu wyniku dla użytkownika.</summary>
    Public Shared Function NazwaFormatu(eksport As ParametryEksportuKolejki) As String
        If eksport Is Nothing Then Throw New ArgumentNullException(NameOf(eksport))
        If eksport.Rodzaj = RodzajEksportu.GeoTiff Then
            Select Case eksport.FormatArkusza
                Case FormatArkusza.Jpeg : Return "JPEG"
                Case FormatArkusza.Png : Return "PNG"
                Case FormatArkusza.GeoPdf : Return "GeoPDF"
            End Select
        End If
        Return ZarzadcaSzablonow.NazwaFormatu(eksport.Rodzaj)
    End Function

    Public Shared Function ProponujNazweWyniku(obszarNazwa As String, stylNazwa As String, Optional skalaOpis As String = "") As String
        Dim czlony As New List(Of String)
        If Not String.IsNullOrWhiteSpace(obszarNazwa) Then czlony.Add(BezpiecznaNazwa(obszarNazwa))
        If Not String.IsNullOrWhiteSpace(stylNazwa) Then czlony.Add(BezpiecznaNazwa(stylNazwa))
        If Not String.IsNullOrWhiteSpace(skalaOpis) Then czlony.Add(BezpiecznaNazwa(skalaOpis))
        If czlony.Count = 0 Then Return "Mapa_MapoTero"
        Return String.Join("_", czlony)
    End Function

    ''' <summary>
    ''' Ścieżka różna od już zajętych w serii i - gdy wyniki nie mają zastępować starych (<paramref name="zastepujIstniejace"/>) -
    ''' od plików i folderów na dysku. Kolejne nazwy dostają numer _02, _03…
    ''' </summary>
    Public Shared Function UnikalnaSciezka(folderDocelowy As String,
                                           bazaNazwy As String,
                                           rozszerzenie As String,
                                           zajeteSciezki As ISet(Of String),
                                           Optional zastepujIstniejace As Boolean = False) As String
        Dim bezpiecznaBaza = BezpiecznaNazwa(bazaNazwy)
        Dim pelnyFolder = Path.GetFullPath(folderDocelowy)
        Dim indeks = 1
        While True
            Dim sufiks = If(indeks = 1, "", $"_{indeks:00}")
            Dim kandydat = Path.Combine(pelnyFolder, $"{bezpiecznaBaza}{sufiks}{rozszerzenie}")
            Dim zajeta = (zajeteSciezki IsNot Nothing AndAlso zajeteSciezki.Contains(kandydat)) OrElse
                         (Not zastepujIstniejace AndAlso (File.Exists(kandydat) OrElse Directory.Exists(kandydat)))
            If Not zajeta Then
                zajeteSciezki?.Add(kandydat)
                Return kandydat
            End If
            indeks += 1
        End While
        Return Path.Combine(pelnyFolder, $"{bezpiecznaBaza}{rozszerzenie}")
    End Function

End Class

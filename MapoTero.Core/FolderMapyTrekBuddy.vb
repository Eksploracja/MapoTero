'Copyright (C) <2026>  pajakt
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Option Strict On
Option Explicit On

Imports System.Collections.Generic
Imports System.IO
Imports System.Linq

''' <summary>
''' Folder mapy TrekBuddy w sesji pobierania (z podfolderem set\). Przeniesione z MapaTrekBuddy (Silnik), bo folder
''' segmentów sesji TrekBuddy musi znać także eksport do CAD w Core (MT-BUG-034).
''' </summary>
Public Module FolderMapyTrekBuddy

    ''' <summary>Nazwa mapy i jej plików, gdy przedrostek sesji jest pusty.</summary>
    Public Const NazwaDomyslnaMapy As String = "mapa"

    ''' <summary>
    ''' Folder mapy (sam folder sesji albo jego podfolder) z podfolderem set\ i plikami .map/.set albo segmentami tej siatki;
    ''' Nothing, gdy go nie ma. IOException, gdy pasuje kilka folderów.
    ''' </summary>
    Public Function Znajdz(folder As String, prefiks As String, rozszerzenie As String, siatka As Siatka) As String
        If Not Directory.Exists(folder) Then Return Nothing
        Dim pref As String = If(prefiks, "")
        Dim nazwa = If(pref = "", NazwaDomyslnaMapy, pref)
        Dim rozsz = If(rozszerzenie, "").Trim().TrimStart("."c)
        Dim sprawdzSegmenty = (rozsz <> "" AndAlso siatka IsNot Nothing AndAlso siatka.Poprawna AndAlso siatka.BokSegmentuPx > 0)
        Dim wzorzec As New System.Text.RegularExpressions.Regex(
            "^" & System.Text.RegularExpressions.Regex.Escape(pref) & "_([0-9]+)_([0-9]+)$")
        Dim pasujace As New List(Of String)
        For Each kandydat In Directory.EnumerateDirectories(folder).Prepend(folder)
            Dim setFolder = Path.Combine(kandydat, "set")
            If Not Directory.Exists(setFolder) Then Continue For
            Dim maPliki = File.Exists(Path.Combine(kandydat, nazwa & ".map")) OrElse
                          File.Exists(Path.Combine(kandydat, nazwa & ".set"))
            If Not maPliki AndAlso sprawdzSegmenty Then
                maPliki = Directory.EnumerateFiles(setFolder, "*." & rozsz).Any(
                    Function(plik)
                        Dim m = wzorzec.Match(Path.GetFileNameWithoutExtension(plik))
                        Dim x As Long, y As Long
                        Return m.Success AndAlso Long.TryParse(m.Groups(1).Value, x) AndAlso Long.TryParse(m.Groups(2).Value, y) AndAlso
                            x < siatka.SzerokoscPx AndAlso y < siatka.WysokoscPx AndAlso x Mod siatka.BokSegmentuPx = 0 AndAlso y Mod siatka.BokSegmentuPx = 0
                    End Function)
            End If
            If maPliki Then pasujace.Add(kandydat)
        Next
        If pasujace.Count > 1 Then
            Throw New IOException("W folderze sesji znaleziono kilka folderów pasujących do mapy TrekBuddy: " & String.Join(", ", pasujace))
        End If
        Return pasujace.SingleOrDefault()
    End Function

End Module
